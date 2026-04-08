using Microsoft.OpenApi;
using SearchRobot.Core.Common.Entities;
using SearchRobot.Core.UrlFrontier.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "UrlFrontier API",
        Version = "v1",
        Description = "API для управления границей сканирования (URL Frontier)"
    });
});

builder.Services.AddUrlFrontier<UrlObject>(builder.Configuration);
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "UrlFrontier API v1");
    options.RoutePrefix = string.Empty;
});

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");

// Seed URLs
var seedUrls = app.Configuration.GetSection("Frontier:SeedUrls").Get<string[]>() ?? [];
if (seedUrls.Length > 0)
{
    var lifetime = app.Services.GetRequiredService<IHostApplicationLifetime>();
    lifetime.ApplicationStarted.Register(async () =>
    {
        var frontier = app.Services.GetRequiredService<ScanFrontier>();
        var logger = app.Services.GetRequiredService<ILogger<Program>>();

        await frontier.Initialized;
        await frontier.AddUrlsAsync(seedUrls, parentUrl: null, CancellationToken.None);

        logger.LogInformation("Added {Count} seed URLs to frontier", seedUrls.Length);
    });
}

app.Run();
