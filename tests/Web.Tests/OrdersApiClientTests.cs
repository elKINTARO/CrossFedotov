using System.Net;
using System.Text;
using CrossApp.Contracts;
using Web.Services;

namespace Web.Tests;

// lab12: як клієнт Web перетворює відповіді Api на те, що бачить користувач.
// Справжній Api не потрібен: HttpMessageHandler-заглушка повертає потрібну відповідь.
public class OrdersApiClientTests
{
    private static readonly SaveOrderRequest Request =
        new("C-1", [new SaveOrderLineRequest("P-1", "Кабель", 100m, 1)]);

    private static OrdersApiClient Client(StubHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("http://api.test/") });

    private static HttpResponseMessage Json(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/problem+json") };

    [Fact] // 400 зі словником errors → помилки полів для форми
    public async Task Create_400_ReturnsFieldErrors()
    {
        var handler = new StubHandler(_ => Json(HttpStatusCode.BadRequest,
            """{"title":"One or more validation errors occurred.","status":400,"errors":{"CustomerId":["Клієнт обов'язковий."],"Lines[0].ProductName":["Назва товару обов'язкова."]}}"""));

        var result = await Client(handler).CreateAsync(Request);

        Assert.False(result.Ok);
        Assert.Equal("Дані не пройшли перевірку.", result.Message);
        Assert.Equal(new[] { "Назва товару обов'язкова." }, result.Errors!["Lines[0].ProductName"]);
    }

    [Fact] // 409 → загальне повідомлення з detail від домену
    public async Task Update_409_ReturnsDomainMessage()
    {
        var handler = new StubHandler(_ => Json(HttpStatusCode.Conflict,
            """{"title":"Конфлікт зі станом ресурсу","status":409,"detail":"Замовлення ORD-1 вже підтверджено"}"""));

        var result = await Client(handler).UpdateAsync("ORD-1", Request);

        Assert.False(result.Ok);
        Assert.Equal("Замовлення ORD-1 вже підтверджено", result.Message);
        Assert.Null(result.Errors);
    }

    [Fact] // 404 при читанні — не виняток, а null («такого замовлення немає»)
    public async Task Find_404_ReturnsNull()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound));

        Assert.Null(await Client(handler).FindAsync("ORD-NOPE"));
    }

    [Fact] // Api не запущений → зрозуміле повідомлення замість винятку
    public async Task Create_ApiDown_ReturnsUnavailable()
    {
        var handler = new StubHandler(_ => throw new HttpRequestException("Connection refused"));

        var result = await Client(handler).CreateAsync(Request);

        Assert.False(result.Ok);
        Assert.Equal(OrdersApiClient.Unavailable, result.Message);
    }

    [Fact] // [дод 2] пошук і сортування йдуть у query до Api, а не фільтруються в UI
    public async Task List_SendsSearchAndSortInQuery()
    {
        Uri? sent = null;
        var handler = new StubHandler(request =>
        {
            sent = request.RequestUri;
            return Json(HttpStatusCode.OK, """{"items":[],"total":0,"page":2,"pageSize":10}""");
        });

        await Client(handler).ListAsync("миша", OrderSortKeys.TotalDesc, 2, 10);

        Assert.Equal("/api/orders", sent!.AbsolutePath);
        string query = Uri.UnescapeDataString(sent.Query);
        Assert.Contains("page=2", query);
        Assert.Contains("sort=-total", query);
        Assert.Contains("search=миша", query);
    }

    [Fact] // [дод 4] скасований токен зупиняє запит — сторінка, з якої пішли, не чекає відповіді
    public async Task List_CanceledToken_Throws()
    {
        var handler = new StubHandler(_ => Json(HttpStatusCode.OK, """{"items":[],"total":0,"page":1,"pageSize":10}"""));
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Client(handler).ListAsync(null, OrderSortKeys.DateDesc, 1, 10, cts.Token));
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            return Task.FromResult(respond(request));
        }
    }
}