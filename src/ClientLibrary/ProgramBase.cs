using CasCap.Interfaces;
using CasCap.Models;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Security.Cryptography;

namespace CasCap;

public abstract class ProgramBase
{
    protected static IMyHubClient clientMethod { get; } = null;//only used for the strongly typed names it provides
    protected static IMyHubServer serverMethod { get; } = null;//only used for the strongly typed names it provides

    protected static bool IsConnected = false;
    protected static HubConnection connection = null;

    protected static async Task Connect2Hub(
        CancellationToken cancellationToken,
        string url = null)
    {
        url ??= "https://localhost:5001/myhub";
        connection = new HubConnectionBuilder()
            .WithUrl(url)
            .ConfigureLogging(logging =>
            {
                logging.SetMinimumLevel(LogLevel.Information);
                logging.AddConsole();
            })
            .AddMessagePackProtocol()
            .WithAutomaticReconnect()
            .Build();

        connection.On<MyObject>(nameof(clientMethod.ReceiveObject), obj =>
        {
            Console.WriteLine($"incoming object: {obj}");
            return Task.CompletedTask;
        });
        connection.On<string>(nameof(clientMethod.ReceiveMessage), (message) =>
        {
            var newMessage = $"incoming message: {message}";
            Console.WriteLine(newMessage);
        });
        connection.Closed += async _ =>
        {
            Debug.Assert(connection.State == HubConnectionState.Disconnected);
            if (cancellationToken.IsCancellationRequested)
                return;

            try
            {
                await Task.Delay(RandomNumberGenerator.GetInt32(0, 5) * 1000, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            IsConnected = await ConnectWithRetryAsync(cancellationToken);
        };
        connection.Reconnecting += error =>
        {
            Debug.Assert(connection.State == HubConnectionState.Reconnecting);
            return Task.CompletedTask;
        };
        connection.Reconnected += connectionId =>
        {
            Debug.Assert(connection.State == HubConnectionState.Connected);
            return Task.CompletedTask;
        };

        IsConnected = await ConnectWithRetryAsync(cancellationToken);
        if (IsConnected)
        {
            var msg = $"{AppDomain.CurrentDomain.FriendlyName} now connected to hub @ {url}";
            //_logger.LogInformation(msg);
            await connection.InvokeAsync(
                nameof(serverMethod.SendMessage),
                $"{msg}, sent via InvokeAsync",
                cancellationToken);
            await connection.SendAsync(
                nameof(serverMethod.SendMessage),
                $"{msg}, sent via SendAsync",
                cancellationToken);
        }

        static async Task<bool> ConnectWithRetryAsync(CancellationToken token)
        {
            // Keep trying to until we can start or the token is canceled.
            while (true)
            {
                try
                {
                    await connection.StartAsync(token);
                    Debug.Assert(connection.State == HubConnectionState.Connected);
                    return true;
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    return false;
                }
                catch
                {
                    Debug.Assert(connection.State == HubConnectionState.Disconnected);
                    try
                    {
                        await Task.Delay(5000, token);
                    }
                    catch (OperationCanceledException) when (token.IsCancellationRequested)
                    {
                        return false;
                    }
                }
            }
        }
    }


    protected static async Task DelayStartup(CancellationToken cancellationToken)
    {
        for (var i = 10; i > 0; i--)
        {
            Console.WriteLine($"{AppDomain.CurrentDomain.FriendlyName} starting in {i} ...");
            await Task.Delay(500, cancellationToken);
        }
    }
}
