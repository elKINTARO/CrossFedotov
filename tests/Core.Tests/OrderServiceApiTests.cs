using Core.Domain;
using Core.Dto;
using Core.Services;
using Core.Storage;

namespace Core.Tests;

// lab10: операції сервісу, які викликає HTTP API.
public class OrderServiceApiTests
{
    private static readonly OrderLineDto Cable = new("P-1", "Кабель", 100m, 3);
    private static readonly OrderLineDto Mouse = new("P-2", "Миша", 250m, 2);

    private static (OrderService Service, InMemoryOrderStore Store) Create()
    {
        var store = new InMemoryOrderStore(TestData.Orders());
        return (new OrderService(store, new FixedTimeProvider(TestData.At)), store);
    }

    [Fact] // POST: у сховище потрапляє повністю зібраний агрегат
    public void PlaceOrder_WithLines_SavesWholeAggregate()
    {
        var (service, store) = Create();

        Order order = service.PlaceOrder("C-9", [Cable, Mouse]);

        Order saved = store.GetById(order.Id)!;
        Assert.Equal(2, saved.Lines.Count);
        Assert.Equal(800m, saved.Total);
        Assert.Equal(OrderStatus.Draft, saved.Status);
    }

    [Fact] // варіант «Замовлення»: lines не може бути порожнім
    public void PlaceOrder_WithoutLines_ThrowsDomainException()
    {
        var (service, store) = Create();
        int before = store.List().Count;

        Assert.Throws<DomainException>(() => service.PlaceOrder("C-9", []));

        Assert.Equal(before, store.List().Count);
    }

    [Fact] // поганий рядок — нічого не збережено (атомарність створення)
    public void PlaceOrder_WithInvalidLine_SavesNothing()
    {
        var (service, store) = Create();
        int before = store.List().Count;

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            service.PlaceOrder("C-9", [Cable, Mouse with { Quantity = 0 }]));

        Assert.Equal(before, store.List().Count);
    }

    [Fact] // PUT: id і дата створення зберігаються, рядки замінюються повністю
    public void ReplaceOrder_KeepsIdAndCreatedAt_ReplacesLines()
    {
        var (service, _) = Create();
        Order original = service.PlaceOrder("C-9", [Cable]);

        Order replaced = service.ReplaceOrder(original.Id, "C-9", [Mouse]);

        Assert.Equal(original.Id, replaced.Id);
        Assert.Equal(original.CreatedAt, replaced.CreatedAt);
        Assert.Equal(500m, replaced.Total);
        Assert.Equal("P-2", Assert.Single(replaced.Lines).ProductId);
    }

    [Fact] // PUT підтвердженого: DomainException (у API — 409), дані не змінились
    public void ReplaceOrder_Confirmed_ThrowsDomainException_AndKeepsOriginal()
    {
        var (service, store) = Create();

        Assert.Throws<DomainException>(() => service.ReplaceOrder("ORD-A", "C-1", [Cable]));

        Assert.Equal(30_000m, store.GetById("ORD-A")!.Total);
    }

    [Fact]
    public void DeleteOrder_Existing_ReturnsTrue_Unknown_ReturnsFalse()
    {
        var (service, store) = Create();

        Assert.True(service.DeleteOrder("ORD-B"));
        Assert.Null(store.GetById("ORD-B"));
        Assert.False(service.DeleteOrder("ORD-B"));
    }

    [Theory] // [дод 1] сторінки: у TestData 6 замовлень
    [InlineData(1, 4, 4)]
    [InlineData(2, 4, 2)]
    [InlineData(3, 4, 0)]
    public void FindPage_ReturnsSliceAndTotal(int page, int pageSize, int expectedOnPage)
    {
        var (service, _) = Create();

        var (items, total) = service.FindPage(null, page, pageSize);

        Assert.Equal(6, total);
        Assert.Equal(expectedOnPage, items.Count);
    }

    [Fact] // пошук за назвою товару, без урахування регістру
    public void FindPage_SearchByProductName_IgnoresCase()
    {
        var (service, _) = Create();

        var (items, total) = service.FindPage("НОУТБУК", 1, 20);

        Assert.Equal(2, total);                        // ORD-A і ORD-E
        Assert.All(items, o => Assert.Contains(o.Lines, l => l.Name == "Ноутбук"));
    }
}