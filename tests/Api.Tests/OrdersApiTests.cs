using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Api.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Api.Tests;

// [дод 4] Інтеграційні тести: справжній конвеєр ASP.NET Core у пам'яті, без мережі й без --urls.
// IClassFixture — одна фабрика (один застосунок) на весь клас тестів.
public class OrdersApiTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    // Унікальний клієнт у кожному тесті: ліміт трьох чернеток на клієнта не заважає іншим тестам.
    private static SaveOrderRequest NewRequest(int quantity = 2) => new(
        $"T-{Guid.NewGuid().ToString("N")[..6]}",
        [new SaveOrderLineRequest("P-002", "Миша бездротова", 649.50m, quantity)]);

    private async Task<OrderResponse> CreateAsync()
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync("/api/orders", NewRequest());
        return (await response.Content.ReadFromJsonAsync<OrderResponse>())!;
    }

    [Fact] // POST → 201 + Location; GET за Location → 200 з тими самими даними
    public async Task Post_Returns201_AndGetByLocationReturns200()
    {
        HttpResponseMessage created = await _client.PostAsJsonAsync("/api/orders", NewRequest());

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.NotNull(created.Headers.Location);

        HttpResponseMessage fetched = await _client.GetAsync(created.Headers.Location);
        OrderResponse? body = await fetched.Content.ReadFromJsonAsync<OrderResponse>();

        Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);
        Assert.Equal(1299.00m, body!.Total);
        Assert.Equal("Draft", body.Status);
    }

    [Fact] // порожні lines → 400 з переліком полів
    public async Task Post_WithEmptyLines_Returns400WithFieldErrors()
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync(
            "/api/orders", new SaveOrderRequest("C-1", []));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using JsonDocument problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty("Lines", out _));
    }

    [Fact] // PUT з порожньою назвою → 400 з ключем Lines[0].ProductName
    public async Task Put_WithEmptyProductName_Returns400()
    {
        OrderResponse order = await CreateAsync();
        var bad = new SaveOrderRequest(order.CustomerId, [new SaveOrderLineRequest("P-1", "", 10m, 1)]);

        HttpResponseMessage response = await _client.PutAsJsonAsync($"/api/orders/{order.Id}", bad);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Lines[0].ProductName", await response.Content.ReadAsStringAsync());
    }

    [Fact] // кривий JSON → 400, а не 500, і без деталей винятку
    public async Task Post_WithInvalidJson_Returns400_WithoutExceptionDetails()
    {
        var content = new StringContent("{\"customerId\": oops", Encoding.UTF8, "application/json");

        HttpResponseMessage response = await _client.PostAsync("/api/orders", content);
        string body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain("Exception", body);
    }

    [Fact] // DELETE → 204, після нього GET → 404
    public async Task Delete_ThenGet_Returns404()
    {
        OrderResponse order = await CreateAsync();

        HttpResponseMessage deleted = await _client.DeleteAsync($"/api/orders/{order.Id}");
        HttpResponseMessage fetched = await _client.GetAsync($"/api/orders/{order.Id}");

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, fetched.StatusCode);
    }

    [Fact] // [дод 3] повторне підтвердження → 409 Conflict
    public async Task Confirm_Twice_Returns409()
    {
        OrderResponse order = await CreateAsync();

        HttpResponseMessage first = await _client.PostAsync($"/api/orders/{order.Id}/confirm", null);
        HttpResponseMessage second = await _client.PostAsync($"/api/orders/{order.Id}/confirm", null);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Contains("вже підтверджено", await second.Content.ReadAsStringAsync());
    }

    [Fact] // [дод 1] пагінація: не більше pageSize елементів і загальна кількість
    public async Task List_WithPaging_ReturnsItemsAndTotal()
    {
        var page = await _client.GetFromJsonAsync<PagedResponse<OrderResponse>>("/api/orders?page=1&pageSize=5");

        Assert.Equal(5, page!.Items.Count);
        Assert.True(page.Total >= 20);   // 20 замовлень SampleData + створені тестами
    }

    [Fact] // варіант «Замовлення»: GET /{id}/total з валютою з конфігурації
    public async Task Total_ReturnsSumAndCurrency()
    {
        OrderResponse order = await CreateAsync();

        var total = await _client.GetFromJsonAsync<OrderTotalResponse>($"/api/orders/{order.Id}/total");

        Assert.Equal(1299.00m, total!.Total);
        Assert.Equal("UAH", total.Currency);
    }
}