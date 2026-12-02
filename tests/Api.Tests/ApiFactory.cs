using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace Api.Tests;

// lab11: Api у тестах працює з окремим тимчасовим файлом SQLite, а не з data/app.db розробника.
// Профіль Development: на старті застосовуються міграції і додаються 20 демо-замовлень.
// Один публічний конструктор (вимога xUnit до фікстур); інший файл БД — через init: new ApiFactory { DatabasePath = ... }.
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public string DatabasePath { get; init; } = NewDatabasePath();

    public static string NewDatabasePath() =>
        Path.Combine(Path.GetTempPath(), $"crossapp-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:AppDb", $"Data Source={DatabasePath}");

    // Файл видаляє той, хто його створив; тест перезапуску керує ним сам.
    public void DeleteDatabase()
    {
        SqliteConnection.ClearAllPools();
        File.Delete(DatabasePath);
    }
}