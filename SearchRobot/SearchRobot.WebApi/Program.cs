using Microsoft.OpenApi;
using SearchRobot.Application.RobotExtensions;
using SearchRobot.WebApi;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// Swagger Integration: Настройка Swagger UI для тестирования API
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Search Robot API",
        Version = "v1",
        Description = "API для тестирования конвейера обработки ссылок"
    });
});

// DI Integration: Регистрация инфраструктурных компонентов (RabbitMQ)
builder.Services.AddInfrastructure(builder.Configuration);

// DI Integration: Регистрация компонентов конвейера обработки ссылок
// Автоматически запустит ScanFrontier (BackgroundService) при старте приложения
builder.Services.AddRobotExtensions();

var app = builder.Build();

// Configure the HTTP request pipeline.
// Swagger Integration: Включаем Swagger UI
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Search Robot API v1");
    options.RoutePrefix = string.Empty; // Swagger UI на корневом URL (http://localhost:5000/)
});

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

// Health Check endpoint
app.MapHealthChecks("/health");

app.Run();
