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
using Core.Domain;
using FluentValidation;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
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
// lab11: замість InMemoryOrderStore (Singleton) — SQLite через EF Core.
// Рядок підключення — ConnectionStrings:AppDb; відносний шлях стає абсолютним (SqliteConnectionString).
// Лямбда виконується під час створення контексту, тож бачить і перевизначення конфігурації в тестах.
builder.Services.AddDbContext<AppDbContext>((sp, options) =>
    options.UseSqlite(SqliteConnectionString.Resolve(
        sp.GetRequiredService<IConfiguration>().GetConnectionString("AppDb"),
        sp.GetRequiredService<IHostEnvironment>().ContentRootPath)));
// Scoped, як і DbContext: один контекст і одне сховище на HTTP-запит.
builder.Services.AddScoped<IOrderStore, EfOrderStore>();
builder.Services.AddSingleton(TimeProvider.System);
// Scoped: новий сервіс на кожен HTTP-запит; він легкий і бере спільне сховище з контейнера.
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<IValidator<SaveOrderRequest>, SaveOrderRequestValidator>();   // [дод 2]
// Налаштування з appsettings.json (Orders:Currency) — як у Cli на тижні 9.
builder.Services.AddSingleton(builder.Configuration.GetSection("Orders").Get<OrdersOptions>() ?? new OrdersOptions());

var app = builder.Build();

// Development: застосувати міграції і заповнити порожню базу демо-даними.
// У Production схему оновлюють командою `dotnet ef database update`, а не під час старту.
if (app.Environment.IsDevelopment())
{
    using IServiceScope scope = app.Services.CreateScope();
    AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    if (!db.Orders.Any())
    {
        IOrderStore store = scope.ServiceProvider.GetRequiredService<IOrderStore>();
        foreach (Order order in SampleData.Orders())
            store.Add(order);
    }
}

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