using System.Net;
using System.Net.Http.Json;
using CrossApp.Contracts;

namespace Api.Tests;

// lab11, пункт 8: дані живуть між запусками. Два окремі екземпляри Api — один і той самий файл БД.
public class PersistenceTests
{
    [Fact]
    public async Task Order_SurvivesApiRestart()
    {
        string databasePath = ApiFactory.NewDatabasePath();
        var request = new SaveOrderRequest("T-RESTART",
            [new SaveOrderLineRequest("P-002", "Миша бездротова", 649.50m, 2),
             new SaveOrderLineRequest("P-010", "Кабель HDMI 2м", 189.50m, 1)]);

        // Перший запуск: створюємо замовлення.
        string id;
        using (var first = new ApiFactory { DatabasePath = databasePath })
        {
            HttpResponseMessage created = await first.CreateClient().PostAsJsonAsync("/api/orders", request);
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            id = (await created.Content.ReadFromJsonAsync<OrderResponse>())!.Id;
        }

        // Другий запуск з тим самим файлом: замовлення на місці, рядки в тому самому порядку.
        var second = new ApiFactory { DatabasePath = databasePath };
        try
        {
            OrderResponse? order = await second.CreateClient().GetFromJsonAsync<OrderResponse>($"/api/orders/{id}");

            Assert.NotNull(order);
            Assert.Equal("T-RESTART", order.CustomerId);
            Assert.Equal(new[] { "P-002", "P-010" }, order.Lines.Select(l => l.ProductId));
            Assert.Equal(1488.50m, order.Total);
        }
        finally
        {
            second.Dispose();
            second.DeleteDatabase();
        }
    }
}