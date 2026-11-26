using System.Runtime.Versioning;
using HaxelTimer.Core.Audio;
using HaxelTimer.Core.Configs;
using HaxelTimer.Core.Focus;
using HaxelTimer.Infrastructure.Audio;
using HaxelTimer.Infrastructure.Focus;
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

        if (OperatingSystem.IsWindows())
        {
            AddWindowsAudio(services);
            AddWindowsFocusMonitor(services);
        }

        return services;
    }

    [SupportedOSPlatform("windows")]
    private static void AddWindowsAudio(IServiceCollection services)
    {
        services.AddSingleton<ISoundPlayer, MediaSoundPlayer>();
    }

    [SupportedOSPlatform("windows")]
    private static void AddWindowsFocusMonitor(IServiceCollection services)
    {
        services.AddSingleton<IFocusMonitor, Win32FocusMonitor>();
        services.AddSingleton<IOpenWindowEnumerator, Win32OpenWindowEnumerator>();
    }
}
