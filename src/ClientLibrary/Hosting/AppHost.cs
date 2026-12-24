using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Reflection;

namespace CasCap.Hosting;

/// <summary>Composes and runs a SignalR client worker host.</summary>
public static class AppHost
{
    /// <summary>Starts the client worker host.</summary>
    /// <param name="args">Command-line arguments.</param>
    /// <param name="entryAssembly">Assembly that owns this application host.</param>
    /// <param name="executeAsync">Client workflow to run until host shutdown.</param>
    /// <returns>Zero after normal shutdown; otherwise, one.</returns>
    public static async Task<int> RunAsync(
        string[] args,
        Assembly entryAssembly,
        Func<CancellationToken, Task> executeAsync)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            Args = args,
            ApplicationName = entryAssembly.GetName().Name
        });
        builder.Services.AddHostedService<ClientWorkflowService>(_ =>
            new ClientWorkflowService(executeAsync));
        using var host = builder.Build();
        var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(AppHost));

        try
        {
            await host.RunAsync();
            return 0;
        }
        catch (Exception exception)
        {
            if (logger.IsEnabled(LogLevel.Critical))
                logger.LogCritical(exception, "{ClassName} terminated unexpectedly", nameof(AppHost));
            return 1;
        }
    }

    private sealed class ClientWorkflowService(Func<CancellationToken, Task> executeAsync)
        : BackgroundService
    {
        protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
            executeAsync(stoppingToken);
    }
}
