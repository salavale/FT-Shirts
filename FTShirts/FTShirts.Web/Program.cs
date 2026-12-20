using FTShirts.Web.Data;
using FTShirts.Web.Monitoring;
using FTShirts.Web.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Localization;
using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("FTShirtsConnection")
    ?? throw new InvalidOperationException("Connection string 'FTShirtsConnection' is not found.");

builder.Services.AddDbContext<FTShirtsContext>(options =>
    options.UseNpgsql(connectionString)
           .UseSnakeCaseNamingConvention());

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:5500", "http://127.0.0.1:5500")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddScoped<ICatalogueService, CatalogueService>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IUserService, UserService>();

// Lab 3 - point 8: live metrics and health monitoring.
// Metrics are collected with OpenTelemetry and exposed in Prometheus format at /metrics:
//  - HTTP requests (count, duration, status codes, active requests)  -> performance
//  - .NET runtime (GC, memory, thread pool, exceptions)                -> health of the process
//  - Entity Framework Core and Npgsql (queries, connections)           -> database performance
//  - Business metrics of the shop (logins, carts, shirts listed...)    -> FTShirtsMetrics
builder.Services.AddSingleton<FTShirtsMetrics>();

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService(
        serviceName: "FTShirts.Web",
        serviceVersion: typeof(Program).Assembly.GetName().Version?.ToString()))
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddRuntimeInstrumentation()
        .AddMeter("Microsoft.EntityFrameworkCore")
        .AddMeter("Npgsql")
        .AddMeter(FTShirtsMetrics.MeterName)
        .AddPrometheusExporter());

// Health checks exposed at /health (everything, as JSON) and /health/live (only "the app is running").
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database", tags: new[] { "ready" });

var app = builder.Build();

// Lab 3 - point 6: Entity Framework migrations are applied automatically on startup.
await app.ApplyMigrationsAsync();

var cultureInfo = new CultureInfo("en-US");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(cultureInfo),
    SupportedCultures = new[] { cultureInfo },
    SupportedUICultures = new[] { cultureInfo }
});

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseCors("AllowFrontend");

app.UseAuthorization();

app.MapControllers();

app.MapPrometheusScrapingEndpoint("/metrics");

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = HealthResponseWriter.WriteJsonAsync
});

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false,
    ResponseWriter = HealthResponseWriter.WriteJsonAsync
});

await app.RunAsync();