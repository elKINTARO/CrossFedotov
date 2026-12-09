using Core.Domain;
using Core.Services;
using Core.Storage;

namespace Core.Tests;

// lab12 [дод 2]: сортування сторінки замовлень виконує Core, а не UI.
// Суми в TestData: A 30 000, B 1 000, C 500, D 1 000, E 60 000, F 100; дата в усіх однакова.
public class OrderSortTests
{
    private static OrderService Create() =>
        new(new InMemoryOrderStore(TestData.Orders()), new FixedTimeProvider(TestData.At));

    [Theory]
    [InlineData(OrderSort.TotalDesc, "E,A,B,D,C,F")]       // B і D мають однакову суму — далі за id
    [InlineData(OrderSort.TotalAsc, "F,C,B,D,A,E")]
    [InlineData(OrderSort.CustomerAsc, "A,C,B,E,D,F")]     // C-1, C-2, C-3, усередині клієнта — за id
    [InlineData(OrderSort.CustomerDesc, "D,F,B,E,A,C")]
    [InlineData(OrderSort.DateAsc, "A,B,C,D,E,F")]         // однакова дата — стабільний порядок за id
    public void FindPage_SortsOnServer(OrderSort sort, string expected)
    {
        var (items, _) = Create().FindPage(null, 1, 10, sort);

        Assert.Equal(expected, string.Join(",", items.Select(o => o.Id.Replace("ORD-", ""))));
    }

    [Fact] // сортування застосовується до всього результату, а сторінка береться вже з відсортованого
    public void FindPage_SortThenPage()
    {
        var (items, total) = Create().FindPage(null, 2, 2, OrderSort.TotalDesc);

        Assert.Equal(6, total);
        Assert.Equal(new[] { "ORD-B", "ORD-D" }, items.Select(o => o.Id));
    }
}