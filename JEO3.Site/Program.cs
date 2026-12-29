using System.Diagnostics;
using JEO3.Charts.Monitoring;
using JEO3.Contracts;
using JEO3.Core;
using JEO3.Monitor;
using JEO3.Schema;
using JEO3.Site.Components;
using JEO3.Site.Dashboard;
using JEO3.Site.Extensions;
using JEO3.Site.Infrastructure;
using JEO3.Site.Services;
using JEO3.Wmi;
using Microsoft.Extensions.Caching.Hybrid;
using Radzen;

namespace JEO3.Site
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services
                .AddRazorComponents()
                .AddInteractiveServerComponents()
                .AddCircuitOptions(options =>
                 {
                     options.DetailedErrors = builder.Environment.IsDevelopment();
                 });

            builder.Services.AddServerSideBlazor()
                .AddHubOptions(options =>
                {
                    options.MaximumParallelInvocationsPerClient = 10;
                    options.StreamBufferCapacity = 50;
                    options.MaximumReceiveMessageSize = 2140000000;
                    options.EnableDetailedErrors = true;
                })
               .AddCircuitOptions(options =>
               {
                   // Give heavy JS interactions (like loading huge SQL text or complex diagrams) more breathing room
                   options.JSInteropDefaultCallTimeout = TimeSpan.FromSeconds(60);
               });

            var connectionSettingsList = builder.PopulateConnectionStrings();
            var connStr = builder.Configuration.GetSection(MonitorSettings.MonitoringSectionName)[MonitorSettings.ConnectionStringName];

            builder.Services.AddSingleton<IMonitorChartDataService, MonitorChartDataService>();
            builder.Services.AddSingleton<MonitorSnapshotService>();
            builder.Services.AddSingleton(connectionSettingsList);
            builder.Services.AddSingleton<ConnectionService>();
            builder.Services.AddSingleton<RuntimeInitialization>();
            builder.Services.AddHttpClient();

            // Caching
            builder.Services.AddScoped<ICacheService, CacheService>();
            builder.Services.AddHybridCache(options =>
            {
                options.MaximumPayloadBytes = 1024 * 1024 * 1000; // Headroom for complex metadata cross-references
                options.DefaultEntryOptions = new HybridCacheEntryOptions
                {
                    Expiration = TimeSpan.FromHours(4),
                    LocalCacheExpiration = TimeSpan.FromHours(4)
                };
            })
            .AddSerializer<DatabaseContext, PayloadSerializer>();

            builder.Services.AddScoped<WSWorkspace>();
            builder.Services.AddScoped<IMonitorStateConsumer, WSWorkspace>();
            builder.Services.AddScoped<IServerMonitorService, SqlServerMonitorService>();

            // Loading Screen Progress Service
            builder.Services.AddScoped<LoadProgress>();

            // Visit Logging
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddScoped<IVisitorLogService, VisitorLogService>();

            // Rest
            builder.Services.AddScoped<DialogService>();
            builder.Services.AddScoped<NotificationService>();
            builder.Services.AddScoped<TooltipService>();
            builder.Services.AddScoped<ContextMenuService>();
            builder.Services.AddScoped<ThemeService>();
            builder.Services.AddScoped<QueryStringThemeService>();
            builder.Services.AddLocalization();
            builder.Services.Configure<MonitorSettings>(builder.Configuration.GetSection(MonitorSettings.MonitoringSectionName));
            builder.Services.PostConfigure<MonitorSettings>(options =>
            {
                options.Load(builder.Configuration);
            });

            // Register typed HttpClient pointing to JEO3.Api
            const string apiKeyName = "JEO3_API_KEY";
            const string apiHeaderName = "X-JEO3-Api-Key";
            var baseUrl = builder.Configuration.GetSection(MonitorSettings.MonitoringSectionName)[MonitorSettings.ApiBaseUrlName];
            var apiKey = builder.Configuration[apiKeyName];

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new InvalidOperationException($"{apiKeyName} must be configured.");
            }

            builder.Services.AddHttpClient<IMonitorApiClient, MonitorApiClient>(
                client =>
                {
                    var environmentType = baseUrl == "https://api.jeo3.com" 
                        ? EnvironmentType.Production
                        : EnvironmentResolver.ResolveEnvironment(builder.Configuration);

                    client.BaseAddress = new Uri(baseUrl);
                    client.DefaultRequestHeaders.Add(apiHeaderName, apiKey);
                });

            try
            {
                // WMI
                builder.Services.AddSingleton<WmiMonitorStore>();
                builder.Services.AddSingleton<IWmiMonitorStore>(sp => sp.GetRequiredService<WmiMonitorStore>());
                builder.Services.AddHostedService<WmiMonitorService>();

                // App
                var app = builder.Build();

                // Configure the HTTP request pipeline.
                if (!app.Environment.IsDevelopment())
                {
                    app.UseExceptionHandler("/Error");
                }

                app.RegisterExceptionHandling(connStr);

                app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
                app.UseAntiforgery();
                app.UseStaticFiles();
                app.MapStaticAssets();
                app.MapRazorComponents<App>()
                    .AddInteractiveServerRenderMode();

                // Kick off the monitor poller after a delay
                _ = Task.Run(async () =>
                {
                    await Task.Delay(20000); // second warm-up
                    using var scope = app.Services.CreateScope();
                    var data = scope.ServiceProvider.GetRequiredService<IMonitorChartDataService>();
                    await data.EnsureStartedAsync();
                    Trace.WriteLine($"MonitorChartDataService Initialized...");
                });

                app.Run();
            }
            catch (Exception ex)
            {

            }
        }
    }
}