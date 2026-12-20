namespace JordiAragonZaragoza.Cinema.ServiceDefaults
{
    using System;
    using System.Diagnostics;
    using JordiAragonZaragoza.SharedKernel.Application.Contracts;
    using JordiAragonZaragoza.SharedKernel.Infrastructure.Contracts;
    using JordiAragonZaragoza.SharedKernel.Presentation.HttpRestfulApi;
    using Microsoft.AspNetCore.Builder;
    using Microsoft.AspNetCore.Diagnostics.HealthChecks;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Diagnostics.HealthChecks;
    using Microsoft.Extensions.Hosting;
    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.ServiceDiscovery;
    using OpenTelemetry;
    using OpenTelemetry.Metrics;
    using OpenTelemetry.Trace;

    // Adds common .NET Aspire services: service discovery, resilience, health checks, and OpenTelemetry.
    // This project should be referenced by each service project in your solution.
    // To learn more about using this project, see https://aka.ms/dotnet/aspire/service-defaults
    public static class Extensions
    {
        public const string HealthChecksPolicy = "HealthChecksPolicy";

        // Set it to true only behind a gateway that you control and that overwrites the trace headers of the callers.
        private const string TrustIncomingTraceContextKey = "Telemetry:TrustIncomingTraceContext";

        public static IHostApplicationBuilder AddServiceDefaults(this IHostApplicationBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder, nameof(builder));

            builder.ConfigureOpenTelemetry();

            builder.AddDefaultHealthChecks();

            builder.Services.AddServiceDiscovery();

            builder.Services.ConfigureHttpClientDefaults(http =>
            {
                // Turn on resilience by default
                http.AddStandardResilienceHandler();

                // Turn on service discovery by default
                http.AddServiceDiscovery();
            });

            //// Uncomment the following to restrict the allowed schemes for service discovery.
            //// builder.Services.Configure<ServiceDiscoveryOptions>(options =>
            //// {
            ////     options.AllowedSchemes = ["https"];
            //// });

            return builder;
        }

        public static IHostApplicationBuilder ConfigureOpenTelemetry(this IHostApplicationBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder, nameof(builder));

            // A caller must not choose the trace of its request: the trace id goes into the metadata of the events
            // and the workers restore it. ASP.NET Core takes the propagator from the container, the HTTP client
            // instrumentation takes the static one for the outgoing calls, and OpenTelemetry has its own one.
            if (!builder.Configuration.GetValue<bool>(TrustIncomingTraceContextKey))
            {
                var propagator = new IgnoreIncomingTraceContextPropagator();

                DistributedContextPropagator.Current = propagator;
                builder.Services.AddSingleton<DistributedContextPropagator>(propagator);

                // The ASP.NET Core instrumentation of OpenTelemetry extracts the incoming context again with its own
                // propagator and would start a sibling span with the caller's trace id: it needs the same treatment.
                Sdk.SetDefaultTextMapPropagator(new IgnoreIncomingTextMapPropagator());
            }

            builder.Logging.AddOpenTelemetry(logging =>
            {
                logging.IncludeFormattedMessage = true;
                logging.IncludeScopes = true;
            });

            builder.Services.AddOpenTelemetry()
                .WithMetrics(metrics =>
                {
                    metrics.AddAspNetCoreInstrumentation()
                        .AddHttpClientInstrumentation()
                        .AddRuntimeInstrumentation();
                })
                .WithTracing(tracing =>
                {
                    /*/if (builder.Environment.IsDevelopment())
                    {
                        // We want to view all traces in development
                        tracing.SetSampler(new AlwaysOnSampler());
                    }*/

                    tracing.AddSource(builder.Environment.ApplicationName)
                        .AddSource(InfrastructureActivitySources.EventStore)
                        .AddSource(ApplicationActivitySources.Handlers)
                        .AddAspNetCoreInstrumentation()
                        //// Uncomment the following line to enable gRPC instrumentation (requires the OpenTelemetry.Instrumentation.GrpcNetClient package)
                        ////.AddGrpcClientInstrumentation()
                        .AddHttpClientInstrumentation();
                });

            _ = builder.AddOpenTelemetryExporters();

            return builder;
        }

        public static IHostApplicationBuilder AddDefaultHealthChecks(this IHostApplicationBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder, nameof(builder));

            builder.Services.AddRequestTimeouts(
                configure: static timeouts =>
                    timeouts.AddPolicy(HealthChecksPolicy, TimeSpan.FromSeconds(5)));

            builder.Services.AddOutputCache(
                configureOptions: static caching =>
                    caching.AddPolicy(
                        HealthChecksPolicy,
                        build: static policy => policy.Expire(TimeSpan.FromSeconds(10))));

            builder.Services.AddHealthChecks()
                //// Add a default liveness check to ensure app is responsive
                .AddCheck("self", () => HealthCheckResult.Healthy(), ["live"]);

            return builder;
        }

        public static WebApplication MapDefaultEndpoints(this WebApplication app)
        {
            ArgumentNullException.ThrowIfNull(app, nameof(app));

            //// Uncomment the following line to enable the Prometheus endpoint
            //// (requires the OpenTelemetry.Exporter.Prometheus.AspNetCore package)
            //// app.MapPrometheusScrapingEndpoint();

            // Adding health checks endpoints to applications in non-development environments has security implications.
            // See https://aka.ms/dotnet/aspire/healthchecks for details before enabling these endpoints in non-development environments.
            if (app.Environment.IsDevelopment())
            {
                var healthChecks = app.MapGroup(string.Empty);

                healthChecks
                    .CacheOutput(HealthChecksPolicy)
                    .WithRequestTimeout(HealthChecksPolicy);

                // All health checks must pass for app to be considered ready to accept traffic after starting
                healthChecks.MapHealthChecks("/health")
                   .WithMetadata(new InfrastructureEndpointAttribute());

                // Only health checks tagged with the "live" tag must pass for app to be considered alive
                healthChecks.MapHealthChecks("/alive", new HealthCheckOptions
                {
                    Predicate = r => r.Tags.Contains("live"),
                })
                .WithMetadata(new InfrastructureEndpointAttribute());

                app.UseOutputCache()
                   .UseRequestTimeouts();
            }

            return app;
        }

        private static IHostApplicationBuilder AddOpenTelemetryExporters(this IHostApplicationBuilder builder)
        {
            var useOtlpExporter = !string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]);

            if (useOtlpExporter)
            {
                builder.Services.AddOpenTelemetry().UseOtlpExporter();
            }

            //// Uncomment the following lines to enable the Prometheus exporter
            //// (requires the OpenTelemetry.Exporter.Prometheus.AspNetCore package)
            //// builder.Services.AddOpenTelemetry()
            ////    .WithMetrics(metrics => metrics.AddPrometheusExporter());

            //// Uncomment the following lines to enable the Azure Monitor exporter (requires the Azure.Monitor.OpenTelemetry.AspNetCore package)
            ////if (!string.IsNullOrEmpty(builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]))
            ////{
            ////    builder.Services.AddOpenTelemetry()
            ////       .UseAzureMonitor();
            ////}

            return builder;
        }
    }
}
