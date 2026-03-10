using LongRunningJob.Core.Configuration;
using LongRunningJob.Core.Services;
using LongRunningJob.Core.Validation;
using LongRunningJob.Infrastructure.Jobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LongRunningJob.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddLongRunningJobServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Configuration
        services.Configure<ProcessingOptions>(
            configuration.GetSection(ProcessingOptions.SectionName));

        // Core services
        services.AddSingleton<IStringProcessor, StringProcessor>();
        services.AddSingleton<IInputValidator, InputValidator>();

        // Infrastructure services
        services.AddSingleton<IJobOrchestrator, JobOrchestrator>();
        services.AddSingleton<IDelayStrategy, RandomDelayStrategy>();
        services.AddSingleton(TimeProvider.System);

        // Background worker
        services.AddHostedService<JobProcessingWorker>();

        return services;
    }
}
