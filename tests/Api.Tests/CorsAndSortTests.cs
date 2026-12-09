using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CrossApp.Contracts;

namespace Api.Tests;

// lab12: те, що потрібно браузерному клієнту від Api, — CORS для origin Web і сортування на сервері.
public class CorsAndSortTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string WebOrigin = "http://localhost:5090";   // Cors:WebOrigin з appsettings.json Api

    private readonly HttpClient _client = factory.CreateClient();

    [Fact] // [дод 2] sort=-total: сторінка вже відсортована сервером від більшої суми до меншої
    public async Task List_SortByTotalDesc_ReturnsDescendingTotals()
    {
        var page = await _client.GetFromJsonAsync<PagedResponse<OrderResponse>>(
            $"/api/orders?pageSize=100&sort={Uri.EscapeDataString(OrderSortKeys.TotalDesc)}");

        decimal[] totals = page!.Items.Select(o => o.Total).ToArray();
        Assert.True(totals.Length >= 20);
        Assert.Equal(totals.OrderByDescending(t => t), totals);
    }

    [Fact] // невідоме значення sort — 400 з ключем sort, а не мовчазне ігнорування
    public async Task List_UnknownSort_Returns400()
    {
        HttpResponseMessage response = await _client.GetAsync("/api/orders?sort=price");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using JsonDocument problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty("sort", out _));
    }

    [Fact] // браузер з origin Web отримує дозвіл читати відповідь
    public async Task Cors_WebOrigin_GetsAllowOriginHeader()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/orders?pageSize=1");
        request.Headers.Add("Origin", WebOrigin);

        HttpResponseMessage response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(WebOrigin, Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    }

    [Fact] // чужий origin: сервер відповідає, але без заголовка — браузер не віддасть відповідь скрипту
    public async Task Cors_OtherOrigin_HasNoAllowOriginHeader()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/orders?pageSize=1");
        request.Headers.Add("Origin", "http://evil.example");

        HttpResponseMessage response = await _client.SendAsync(request);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact] // preflight перед PUT з JSON: браузер спершу питає OPTIONS, чи можна
    public async Task Cors_PreflightForPut_IsAllowed()
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/orders/ORD-S006");
        request.Headers.Add("Origin", WebOrigin);
        request.Headers.Add("Access-Control-Request-Method", "PUT");
        request.Headers.Add("Access-Control-Request-Headers", "content-type");

        HttpResponseMessage response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Contains("PUT", response.Headers.GetValues("Access-Control-Allow-Methods"));
    }
}