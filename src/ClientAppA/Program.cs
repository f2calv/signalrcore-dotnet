using CasCap.Hosting;
using CasCap.Models;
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
                var obj = new MyObject
                {
                    str = Environment.MachineName,
                    myenum = MyEnum.ABC,
                    val1 = DateTime.UtcNow.Second,
                    val2 = DateTime.UtcNow.Hour * DateTime.UtcNow.Second
                };
                await connection.SendAsync(
                    nameof(serverMethod.SendObject),
                    obj,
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
