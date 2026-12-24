using System.Reflection;
using CasCap.Hubs;
using Microsoft.Extensions.Logging;

namespace CasCap;

/// <summary>Composes and runs the SignalR web application.</summary>
public static class AppHost
{
    /// <summary>Starts the SignalR web host.</summary>
    /// <param name="args">Command-line arguments.</param>
    /// <param name="entryAssembly">Assembly that owns this application host.</param>
    /// <returns>Zero after normal shutdown; otherwise, one.</returns>
    public static async Task<int> RunAsync(string[] args, Assembly entryAssembly)
    {
        using var loggerFactory = LoggerFactory.Create(logging => logging.AddConsole());
        var logger = loggerFactory.CreateLogger(nameof(AppHost));

        try
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                Args = args,
                ApplicationName = entryAssembly.GetName().Name
            });
            builder.Services.AddSignalR().AddMessagePackProtocol();
            builder.Services.AddRazorPages();

            await using var app = builder.Build();
            if (app.Environment.IsDevelopment())
                app.UseDeveloperExceptionPage();
            else
            {
                app.UseExceptionHandler("/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();
            app.UseRouting();
            app.UseAuthorization();
            app.MapHub<MyHub>("/myhub");
            app.MapRazorPages();

            await app.RunAsync();
            return 0;
        }
        catch (Exception exception)
        {
            if (logger.IsEnabled(LogLevel.Critical))
                logger.LogCritical(exception, "{ClassName} terminated unexpectedly", nameof(AppHost));
            return 1;
        }
    }
}
