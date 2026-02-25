using LeitnerPopUp.Core.Configuration;
using LeitnerPopUp.Core.Contracts;
using LeitnerPopUp.Core.Data;
using LeitnerPopUp.Core.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LeitnerPopUp.Core.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLeitnerCore(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = configuration.GetSection("Leitner").Get<LeitnerSettings>() ?? new LeitnerSettings();

        if (string.IsNullOrWhiteSpace(settings.ConnectionString))
        {
            throw new InvalidOperationException("Leitner:ConnectionString is required in appsettings.");
        }

        if (settings.LevelIntervalsDays.Count == 0)
        {
            throw new InvalidOperationException("Leitner:LevelIntervalsDays must have at least one level.");
        }

        services.AddSingleton(settings);
        services.AddDbContext<LeitnerDbContext>(options => options.UseSqlite(settings.ConnectionString));
        services.AddScoped<ILeitnerService, LeitnerService>();

        return services;
    }
}
