using System.Text.Encodings.Web;
using System.Text.Unicode;
using Api;
using Api.Contracts;
using Api.Endpoints;
using Api.Validation;
using Core;
using Core.Abstractions;
using Core.Configuration;
using Core.Services;
using Core.Storage;
using FluentValidation;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// OpenAPI-документ і формат помилок RFC 9457.
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();          // [дод 3] DomainException → 409

// Кирилиця у відповідях як є, але <, >, & усе одно екрануються.
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All));

// ===== DI: та сама логіка Core, що й у Cli =====
// Singleton: одне сховище на весь застосунок, інакше кожен запит бачив би порожні дані.
// На тижні 11 тут з'явиться EF Core (Scoped) — маршрути й DTO не зміняться.
builder.Services.AddSingleton<IOrderStore>(_ => new InMemoryOrderStore(SampleData.Orders()));
builder.Services.AddSingleton(TimeProvider.System);
// Scoped: новий сервіс на кожен HTTP-запит; він легкий і бере спільне сховище з контейнера.
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<IValidator<SaveOrderRequest>, SaveOrderRequestValidator>();   // [дод 2]
// Налаштування з appsettings.json (Orders:Currency) — як у Cli на тижні 9.
builder.Services.AddSingleton(builder.Configuration.GetSection("Orders").Get<OrdersOptions>() ?? new OrdersOptions());

var app = builder.Build();

// Будь-який необроблений виняток → ProblemDetails без stack trace.
app.UseExceptionHandler();
// Порожні 404/405 теж отримують тіло ProblemDetails.
app.UseStatusCodePages();

// Документація лише в Development: у Production не розкриваємо структуру API.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();                 // /openapi/v1.json
    app.MapScalarApiReference();      // /scalar/v1
}

app.MapGet("/health", () => TypedResults.Ok(new { status = "ok" })).WithTags("Health");
app.MapOrders();

app.Run();

// [дод 4] Робить Program видимим для WebApplicationFactory<Program> у tests/Api.Tests.
public partial class Program { }