using LeitnerPopUp.Core.Data;
using LeitnerPopUp.Core.DependencyInjection;
using LeitnerPopUp.WinForms.Configuration;
using LeitnerPopUp.WinForms.Forms;
using LeitnerPopUp.WinForms.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace LeitnerPopUp.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        var userSettingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "LeitnerPopUp",
            "usersettings.json");

        using var host = Host.CreateDefaultBuilder(args)
            .ConfigureAppConfiguration((_, config) =>
            {
                config.SetBasePath(AppContext.BaseDirectory);
                config.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
                config.AddJsonFile(userSettingsPath, optional: true, reloadOnChange: true);
            })
            .ConfigureServices((context, services) =>
            {
                services.AddLeitnerCore(context.Configuration);

                var winFormsSettings = context.Configuration.GetSection("WinForms").Get<WinFormsSettings>() ?? new WinFormsSettings();
                services.AddSingleton(winFormsSettings);
                services.AddSingleton<IWinFormsSettingsStore>(_ => new WinFormsSettingsStore(userSettingsPath));
                services.AddSingleton<MainForm>();
            })
            .Build();

        using (var scope = host.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<LeitnerDbContext>();
            dbContext.Database.EnsureCreated();
        }

        Application.Run(host.Services.GetRequiredService<MainForm>());
    }
}
