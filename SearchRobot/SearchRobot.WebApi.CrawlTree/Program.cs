using Microsoft.OpenApi;
using SearchRobot.Infrastructure.Persistence;
using SearchRobot.Infrastructure.Storage;
using SearchRobot.WebApi.CrawlTree.RabbitMq;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.MaxDepth = 256;
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "CrawlTree API",
        Version = "v1",
        Description = "API для просмотра дерева обхода ссылок"
    });
});

builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddHtmlStorage(builder.Configuration);
builder.Services.AddHttpClient();
builder.Services.AddScoped<RabbitMqManagementService>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "CrawlTree API v1");
    options.RoutePrefix = string.Empty;
});

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
