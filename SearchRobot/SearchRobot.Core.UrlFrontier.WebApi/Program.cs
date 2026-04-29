using Microsoft.OpenApi;
using SearchRobot.Core.Common.Entities;
using SearchRobot.Core.UrlFrontier.Infrastructure;
using SearchRobot.Core.UrlFrontier.WebApi.Workers;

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
builder.Services.AddHostedService<SeedUrlsWorker>();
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

app.Run();
