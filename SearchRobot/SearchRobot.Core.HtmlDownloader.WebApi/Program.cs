using Microsoft.OpenApi;
using RabbitMQ.Client;
using SearchRobot.Core.HtmlDownloader;
using SearchRobot.Core.HtmlDownloader.WebApi.Options;
using SearchRobot.Core.HtmlDownloader.WebApi.Workers;
using SearchRobot.Core.UrlFrontier.Infrastructure.Options;
using SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq.MessageBroker.Abstractions;
using SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq.MessageBroker.Realizations;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "HtmlDownloader API",
        Version = "v1",
        Description = "Сервис загрузки HTML страниц"
    });
});

// HtmlDownloader
builder.Services.AddHtmlDownloader(builder.Configuration);

// Downloader options
builder.Services.AddOptions<DownloaderOptions>()
    .Bind(builder.Configuration.GetSection(DownloaderOptions.SectionName))
    .ValidateOnStart();

// RabbitMQ
var rabbitSection = builder.Configuration.GetSection("RabbitMQ");
var rabbitOptions = rabbitSection.Get<RabbitMqOptions>() ?? new RabbitMqOptions();

builder.Services.AddOptions<RabbitMqOptions>()
    .Bind(rabbitSection)
    .ValidateOnStart();

var connectionString = $"amqp://{rabbitOptions.User}:{rabbitOptions.Password}@{rabbitOptions.Host}:{rabbitOptions.Port}";

builder.Services.AddSingleton<IConnection>(_ =>
{
    var factory = new ConnectionFactory { Uri = new Uri(connectionString) };
    return factory.CreateConnectionAsync().GetAwaiter().GetResult();
});

builder.Services.AddSingleton<RabbitMqConnectionManager>();
builder.Services.AddSingleton<IQueueProducer, RabbitMqProducer>();
builder.Services.AddSingleton<IQueueConsumer, RabbitMqConsumer>();

// Worker
builder.Services.AddHostedService<DownloaderWorker>();

// Health checks
builder.Services
    .AddHealthChecks()
    .AddRabbitMQ();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "HtmlDownloader API v1");
    options.RoutePrefix = string.Empty;
});

app.UseHttpsRedirection();
app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
