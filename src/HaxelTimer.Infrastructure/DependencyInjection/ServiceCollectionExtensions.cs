using HaxelTimer.Core.Audio;
using HaxelTimer.Core.Configs;
using HaxelTimer.Infrastructure.Audio;
using HaxelTimer.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace HaxelTimer.Infrastructure.DependencyInjection;

/// <summary>
/// Extensões de DI. O registro de serviços da Infrastructure vai aqui.
/// </summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddHaxelTimerInfrastructure(
        this IServiceCollection services,
        string? configFilePath = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var path = string.IsNullOrWhiteSpace(configFilePath)
            ? JsonConfigRepository.DefaultFilePath
            : configFilePath;

        services.AddSingleton<IConfigRepository>(_ => new JsonConfigRepository(path));
        services.AddSingleton<ISoundPlayer, BeepSoundPlayer>();
        return services;
    }
}
