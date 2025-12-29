using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using Serilog.Events;
using System;
using System.Threading.Tasks;

namespace Acme.BookStore;

public class Program
{
    public async static Task<int> Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration()
            .WriteTo.Async(c =>
                c.File(
                    path: "Logs/logs.json",
                    formatter: new Serilog.Formatting.Json.JsonFormatter()
                )
            )
            .WriteTo.Async(c => c.Console())
            .CreateBootstrapLogger();

        try
        {
            Log.Information("Starting Acme.BookStore.HttpApi.Host.");
            var builder = WebApplication.CreateBuilder(args);
            builder.Host
                .AddAppSettingsSecretsJson()
                .UseAutofac()
                .UseSerilog((context, services, loggerConfiguration) =>
                {
                    loggerConfiguration
                    #if DEBUG
                        .MinimumLevel.Debug()
                    #else
                        .MinimumLevel.Information()
                    #endif
                        .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
                        .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
                        .Enrich.FromLogContext()
                        .WriteTo.Async(c =>
                            c.File(
                                path: "Logs/logs.json",
                                formatter: new Serilog.Formatting.Json.JsonFormatter()
                            )
                        )
                        .WriteTo.Async(c => c.Console())
                        .WriteTo.Async(c => c.AbpStudio(services));
                });

            await builder.AddApplicationAsync<BookStoreHttpApiHostModule>();

            // ============================
            // OpenTelemetry Metrics (Prometheus)
            // ============================
            builder.Services.AddOpenTelemetry()
            .WithMetrics(metrics =>
            {
                metrics
                    .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("Acme.BookStore"))
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddPrometheusExporter(); // from OpenTelemetry.Exporter.Prometheus.AspNetCore
            })
            .WithTracing(tracing =>
            {
                tracing
                    .SetSampler(new AlwaysOnSampler()) // 🔥 REQUIRED for tempo to work properly
                    .SetResourceBuilder(
                        ResourceBuilder.CreateDefault()
                                .AddService("Acme.BookStore")
                    )
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddOtlpExporter(o =>
                    {
                        o.Endpoint = new Uri("http://tempo:4317"); // Tempo OTLP gRPC
                        //o.Endpoint = new Uri("http://tempo:4318"); // Tempo OTLP gRPC
                    });
            });

            var app = builder.Build();

            // Expose Prometheus metrics at /metrics
            app.MapPrometheusScrapingEndpoint("/metrics"); // from OpenTelemetry.Exporter.Prometheus.AspNetCore


            await app.InitializeApplicationAsync();
            await app.RunAsync();

            return 0;
        }
        catch (Exception ex)
        {
            if (ex is HostAbortedException)
            {
                throw;
            }

            Log.Fatal(ex, "Host terminated unexpectedly!");
            return 1;
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }
}
