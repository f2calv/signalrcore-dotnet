using CasCap.Hosting;
using Microsoft.AspNetCore.SignalR.Client;
using System.Security.Cryptography;

namespace CasCap;

internal sealed class Program : ProgramBase
{
    private static Task<int> Main(string[] args) =>
        AppHost.RunAsync(args, typeof(Program).Assembly, RunAsync);

    private static async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            await DelayStartup(cancellationToken);
            await Connect2Hub(cancellationToken);

            while (!cancellationToken.IsCancellationRequested)
            {
                var message = $"{AppDomain.CurrentDomain.FriendlyName} message sent @ {DateTime.UtcNow:HH:mm:ss.fff} (echo'd back)...";
                await connection.InvokeAsync(
                    nameof(serverMethod.SendMessage),
                    $"{message} (InvokeAsync)",
                    cancellationToken);
                await connection.SendAsync(
                    nameof(serverMethod.SendMessage),
                    $"{message} (SendAsync)",
                    cancellationToken);
                await Task.Delay(RandomNumberGenerator.GetInt32(0, 5) * 1000, cancellationToken);
            }
        }
        finally
        {
            if (connection is not null)
                await connection.DisposeAsync();
        }
    }
}
