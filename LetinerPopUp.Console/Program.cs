using LeitnerPopUp.Core.Configuration;
using LeitnerPopUp.Core.Contracts;
using LeitnerPopUp.Core.Data;
using LeitnerPopUp.Core.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureAppConfiguration((_, config) =>
    {
        config.SetBasePath(AppContext.BaseDirectory);
        config.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
    })
    .ConfigureServices((context, services) =>
    {
        services.AddLeitnerCore(context.Configuration);
    })
    .Build();

using (var scope = host.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<LeitnerDbContext>();
    await dbContext.Database.EnsureCreatedAsync();
}

await RunMenuAsync(host.Services);

static async Task RunMenuAsync(IServiceProvider rootProvider)
{
    while (true)
    {
        using var scope = rootProvider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ILeitnerService>();

        SafeClear();
        Console.WriteLine("=== Leitner PopUp ===");
        Console.WriteLine($"Total Words: {await service.GetTotalWordsAsync()}");
        Console.WriteLine();
        Console.WriteLine("1) Add New Word");
        Console.WriteLine("2) Start Review Loop");
        Console.WriteLine("3) Show Due Words Now");
        Console.WriteLine("0) Exit");
        Console.Write("Select: ");

        var input = Console.ReadLine()?.Trim();

        if (input == "0")
        {
            return;
        }

        if (input == "1")
        {
            await AddWordAsync(service);
            continue;
        }

        if (input == "2")
        {
            await StartReviewLoopAsync(rootProvider);
            continue;
        }

        if (input == "3")
        {
            await ShowDueWordsAsync(service);
            continue;
        }

        Console.WriteLine("Invalid option.");
        Pause();
    }
}

static async Task AddWordAsync(ILeitnerService service)
{
    Console.Write("Word: ");
    var word = Console.ReadLine();

    Console.Write("Translation (optional): ");
    var translation = Console.ReadLine();

    try
    {
        await service.AddWordAsync(word ?? string.Empty, translation, DateTime.UtcNow);
        Console.WriteLine("Word added successfully.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error: {ex.Message}");
    }

    Pause();
}

static async Task ShowDueWordsAsync(ILeitnerService service)
{
    var dueWords = await service.GetDueWordsAsync(DateTime.UtcNow, 100);
    if (dueWords.Count == 0)
    {
        Console.WriteLine("No due words at the moment.");
        Pause();
        return;
    }

    Console.WriteLine();
    foreach (var word in dueWords)
    {
        Console.WriteLine($"- {word.Text} | level={word.Level} | next={word.NextReviewAtUtc:u}");
    }

    Pause();
}

static async Task StartReviewLoopAsync(IServiceProvider rootProvider)
{
    SafeClear();
    Console.WriteLine("Review loop started.");
    Console.WriteLine("Type q then Enter whenever asked to exit.");
    Console.WriteLine();

    while (true)
    {
        using var scope = rootProvider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ILeitnerService>();
        var settings = scope.ServiceProvider.GetRequiredService<LeitnerSettings>();

        var dueWords = await service.GetDueWordsAsync(DateTime.UtcNow, settings.DueBatchSize);

        if (dueWords.Count == 0)
        {
            Console.WriteLine($"No due words. Next check in {settings.PollIntervalSeconds} seconds.");
            Console.WriteLine("Press q and Enter to stop waiting, or just wait.");

            var readLineTask = Task.Run(Console.ReadLine);
            var delayTask = Task.Delay(TimeSpan.FromSeconds(settings.PollIntervalSeconds));
            var completed = await Task.WhenAny(readLineTask, delayTask);

            if (completed == readLineTask && string.Equals(readLineTask.Result?.Trim(), "q", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            continue;
        }

        foreach (var word in dueWords)
        {
            Console.WriteLine();
            Console.WriteLine($"Word: {word.Text}");
            if (!string.IsNullOrWhiteSpace(word.Translation))
            {
                Console.WriteLine($"Hint: {word.Translation}");
            }

            Console.Write("Remembered? [y] yes, [n] no, [q] exit: ");
            var answer = Console.ReadLine()?.Trim().ToLowerInvariant();

            if (answer == "q")
            {
                return;
            }

            if (answer != "y" && answer != "n")
            {
                Console.WriteLine("Skipped.");
                continue;
            }

            await service.ReviewWordAsync(word.Id, answer == "y", DateTime.UtcNow);
            Console.WriteLine("Saved.");
        }
    }
}

static void Pause()
{
    Console.WriteLine();
    Console.Write("Press Enter to continue...");
    Console.ReadLine();
}

static void SafeClear()
{
    if (!Console.IsOutputRedirected)
    {
        Console.Clear();
    }
}
