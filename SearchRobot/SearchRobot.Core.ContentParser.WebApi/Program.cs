using Microsoft.OpenApi;
using RabbitMQ.Client;
using SearchRobot.Core.ContentParser;
using SearchRobot.Core.ContentParser.WebApi.Options;
using SearchRobot.Core.ContentParser.WebApi.Services;
using SearchRobot.Core.ContentParser.WebApi.Workers;
using SearchRobot.Core.ContentSeen;
using SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq.MessageBroker.Abstractions;
using SearchRobot.Core.UrlFrontier.Infrastructure.Queues.RabbitMq.MessageBroker.Realizations;
using SearchRobot.Infrastructure.Persistence;
using SearchRobot.Infrastructure.Storage;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "ContentParser API",
        Version = "v1",
        Description = "Сервис парсинга HTML и извлечения ссылок"
    });
});

// ContentParser
builder.Services.AddContentParser();

// ContentSeen (Redis)
builder.Services.AddContentSeenService(builder.Configuration);

// Persistence (Postgres)
builder.Services.AddPersistence(builder.Configuration);

// Parser options
builder.Services.AddOptions<ParserOptions>()
    .Bind(builder.Configuration.GetSection(ParserOptions.SectionName))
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
builder.Services.AddSingleton<IQueueConsumer, RabbitMqConsumer>();

// S3 Storage
builder.Services.AddHtmlStorage(builder.Configuration);

// FrontierClient
var parserOptions = builder.Configuration.GetSection(ParserOptions.SectionName).Get<ParserOptions>() ?? new ParserOptions();
builder.Services.AddHttpClient<FrontierClient>(client =>
{
    client.BaseAddress = new Uri(parserOptions.FrontierUrl);
});

// Worker
builder.Services.AddHostedService<ParserWorker>();

// Health checks
builder.Services
    .AddHealthChecks()
    .AddRabbitMQ();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "ContentParser API v1");
    options.RoutePrefix = string.Empty;
});

app.UseHttpsRedirection();
app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
