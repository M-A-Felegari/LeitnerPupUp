using Microsoft.Extensions.DependencyInjection; // نیاز به نصب پکیج
using Microsoft.Extensions.Configuration; // نیاز به نصب پکیج
using System.IO;
using static Guna.UI2.Native.WinApi;

namespace LeitnerPopUp
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // --- Configuration Setup (appsettings.json) ---
            var configuration = new ConfigurationBuilder()
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                .Build();

            // --- DI Setup ---
            var services = new ServiceCollection();
            ConfigureServices(services, configuration);
            var serviceProvider = services.BuildServiceProvider();

            ApplicationConfiguration.Initialize();
            // Resolve MainForm from DI
            System.Windows.Forms.Application.Run(serviceProvider.GetRequiredService<MainForm>());
        }

        private static void ConfigureServices(IServiceCollection services, IConfiguration configuration)
        {
            // Register configuration
            services.AddSingleton(configuration);

            // Register forms
            services.AddTransient<MainForm>();

            // Register your services here
            // services.AddScoped<IMyService, MyService>();
        }
    }
}