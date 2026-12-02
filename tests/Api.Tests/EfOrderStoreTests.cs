using Core;
using Core.Domain;
using Infrastructure;
using Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Api.Tests;

// lab11: EfOrderStore на SQLite у пам'яті. Схема — з тих самих міграцій, що й data/app.db.
public sealed class EfOrderStoreTests : IDisposable
{
    private static readonly DateTimeOffset At = new(2026, 12, 1, 10, 0, 0, TimeSpan.FromHours(2));

    // База :memory: живе, поки відкрите з'єднання, тому воно спільне для всіх контекстів тесту.
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public EfOrderStoreTests()
    {
        _connection.Open();
        using AppDbContext db = NewContext();
        db.Database.Migrate();
    }

    public void Dispose() => _connection.Dispose();

    // Кожна операція — новий контекст, як окремий HTTP-запит: так перевіряємо саме те, що лежить у базі.
    private AppDbContext NewContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    private EfOrderStore NewStore() => new(NewContext());

    private static Order NewOrder(string id = "ORD-T1")
    {
        Order order = Order.Create(id, "C-1", At);
        order.AddLine("P-1", "Кабель", 100m, 3);
        order.AddLine("P-2", "Миша", 250m, 2);
        return order;
    }

    [Fact] // Row → Order: рядки в тому самому порядку, сума з рядків, статус відновлено
    public void Add_ThenGetById_RestoresAggregate()
    {
        Order order = NewOrder();
        order.Confirm();
        NewStore().Add(order);

        Order loaded = NewStore().GetById("ord-t1")!;   // id без урахування регістру, як у домені

        Assert.Equal("ORD-T1", loaded.Id);
        Assert.Equal(At, loaded.CreatedAt);
        Assert.Equal(OrderStatus.Confirmed, loaded.Status);
        Assert.Equal(new[] { "P-1", "P-2" }, loaded.Lines.Select(l => l.ProductId));
        Assert.Equal(800m, loaded.Total);
    }

    [Fact] // повторний id → керована DomainException (у API 409), а не 500 з UNIQUE constraint
    public void Add_DuplicateId_ThrowsDomainException()
    {
        NewStore().Add(NewOrder());

        Assert.Throws<DomainException>(() => NewStore().Add(NewOrder()));
    }

    [Fact] // PUT: рядків стало менше — зайвий видалено з таблиці OrderLines
    public void Update_FewerLines_RemovesExtraRows()
    {
        NewStore().Add(NewOrder());
        Order replacement = Order.Create("ORD-T1", "C-1", At);
        replacement.AddLine("P-3", "Монітор", 9000m, 1);

        NewStore().Update(replacement);

        Order loaded = NewStore().GetById("ORD-T1")!;
        Assert.Equal("P-3", Assert.Single(loaded.Lines).ProductId);
        using AppDbContext db = NewContext();
        Assert.Equal(1, db.OrderLines.Count(l => l.OrderId == "ORD-T1"));
    }

    [Fact] // зв'язок 1:N з DeleteBehavior.Cascade: разом із замовленням зникають його рядки
    public void Remove_DeletesOrderAndItsLines()
    {
        NewStore().Add(NewOrder());

        Assert.True(NewStore().Remove("ORD-T1"));

        using AppDbContext db = NewContext();
        Assert.False(db.Orders.Any());
        Assert.False(db.OrderLines.Any());
        Assert.False(NewStore().Remove("ORD-T1"));
    }

    [Fact] // List повертає всі замовлення, кожне — через доменну фабрику
    public void List_ReturnsAllOrders()
    {
        NewStore().Add(NewOrder("ORD-T1"));
        NewStore().Add(NewOrder("ORD-T2"));

        IReadOnlyList<Order> all = NewStore().List();

        Assert.Equal(new[] { "ORD-T1", "ORD-T2" }, all.Select(o => o.Id));
        Assert.All(all, o => Assert.Equal(2, o.Lines.Count));
    }
}