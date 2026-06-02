using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NetDaemon.Extensions.Logging.Internal;
using MMP.Herald.Addons.MelAdapter;
using MMP.Herald.Serilog;

namespace NetDaemon.Extensions.Logging;

/// <summary>
///     Adds extension to the IHostBuilder to add default NetDaemon logging capabilities
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    ///     Adds default logging capabilities for NetDaemon
    /// </summary>
    /// <param name="builder"></param>
    public static IHostBuilder UseNetDaemonDefaultLogging(this IHostBuilder builder)
    {
        // HERALD-MIGRATION GAP (REAL): real Serilog ships
        // IHostBuilder.UseSerilog(Action<HostBuilderContext, LoggerConfiguration>) — the
        // 2-arg configure delegate this call originally used. The MMP.Herald.Serilog
        // facade only offers UseSerilog(StructuredLogger) and the 3-arg
        // UseSerilog(Action<HostBuilderContext, IServiceProvider, LoggerConfiguration>).
        // So the lambda gains an unused IServiceProvider parameter. Call intent is
        // unchanged; the signature is not source-identical.
        return builder.UseSerilog((context, _, loggerConfiguration) =>
            SerilogConfigurator.Configure(loggerConfiguration, context.HostingEnvironment));
    }

    /// <summary>
    ///    Adds default logging capabilities for NetDaemon
    /// </summary>
    /// <param name="services"></param>
    public static IServiceCollection AddNetDaemonDefaultLogging(this IServiceCollection services)
    {
        // HERALD-MIGRATION GAP (REAL): real Serilog ships
        // IServiceCollection.AddSerilog((IServiceProvider, LoggerConfiguration) => ...).
        // The Herald facade ships NO IServiceCollection.AddSerilog at all — only
        // ILoggingBuilder.AddSerilog(LoggerConfiguration). It also has no
        // provider-aware configure overload, so the original
        // context.GetRequiredService<IHostEnvironment>() inside the callback has
        // nowhere to read the live provider from at registration time.
        //
        // Workaround: register a custom ILoggerProvider through a factory that DOES
        // receive the built IServiceProvider, resolve IHostEnvironment there, build
        // the LoggerConfiguration, and hand its Herald logger to the MEL bridge. This
        // preserves the original behaviour (environment-aware config) but is a
        // materially different registration shape than the one-line AddSerilog call.
        services.AddLogging();
        services.AddSingleton<ILoggerProvider>(sp =>
        {
            var environment = sp.GetRequiredService<IHostEnvironment>();
            var config = SerilogConfigurator.Configure(new LoggerConfiguration(), environment);
            return new HeraldLoggerProvider(config.CreateHeraldLogger());
        });
        return services;
    }
}
