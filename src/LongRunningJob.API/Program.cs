using LongRunningJob.API.Hubs;
using LongRunningJob.API.Middleware;
using LongRunningJob.API.Notifications;
using LongRunningJob.Core.Services;
using LongRunningJob.Infrastructure;
using Microsoft.AspNetCore.SignalR;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(outputTemplate:
        "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Serilog
    builder.Host.UseSerilog((context, services, configuration) =>
        configuration.ReadFrom.Configuration(context.Configuration));

    // Core + Infrastructure services
    builder.Services.AddLongRunningJobServices(builder.Configuration);

    // SignalR client notifier (API layer implementation of IClientNotifier)
    builder.Services.AddSingleton<IClientNotifier, SignalRClientNotifier>();

    // SignalR
    builder.Services.AddSignalR(options =>
    {
        options.MaximumParallelInvocationsPerClient = 1;
        options.EnableDetailedErrors = builder.Environment.IsDevelopment();
        options.AddFilter<LoggingHubFilter>();
    });

    // Health checks
    builder.Services.AddHealthChecks();

    // CORS (Nginx proxies everything — permissive for container setup)
    builder.Services.AddCors(options =>
    {
        options.AddDefaultPolicy(policy =>
        {
            policy.AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials()
                  .SetIsOriginAllowed(_ => true);
        });
    });

    var app = builder.Build();

    // Middleware pipeline
    app.UseMiddleware<GlobalExceptionMiddleware>();
    app.UseCors();

    // Endpoints
    app.MapHealthChecks("/health");
    app.MapHub<ProcessingHub>("/hubs/processing");

    Log.Information("Long-Running Job API starting on {Urls}", app.Urls);
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly.");
}
finally
{
    Log.CloseAndFlush();
}
