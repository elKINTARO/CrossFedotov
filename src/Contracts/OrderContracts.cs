namespace CrossApp.Contracts;

// lab12 [дод 3]: HTTP-контракт /api/orders в окремому проєкті, спільному для Api і Web.
// Api серіалізує ці типи у відповіді, Web — читає їх і надсилає запити. Жодних залежностей:
// ні Core, ні EF, ні ASP.NET — лише форма JSON.

// Вихідні DTO (відповіді сервера). JSON — camelCase: id, customerId, createdAt, lines, total.
public sealed record OrderLineResponse(string ProductId, string ProductName, decimal Price, int Quantity, decimal Sum);

public sealed record OrderResponse(
    string Id,
    string CustomerId,
    DateTimeOffset CreatedAt,
    string Status,
    IReadOnlyList<OrderLineResponse> Lines,
    decimal Total);

// Варіант «Замовлення»: GET /api/orders/{id}/total.
public sealed record OrderTotalResponse(string Id, int Lines, decimal Total, string Currency);

// Сторінка результатів: GET /api/orders?page=&pageSize=&search=&sort=
public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

// Вхідні DTO (тіло POST і PUT). Id і дату задає сервер, статус змінюється окремим маршрутом.
public sealed record SaveOrderLineRequest(string ProductId, string ProductName, decimal Price, int Quantity);

public sealed record SaveOrderRequest(string CustomerId, IReadOnlyList<SaveOrderLineRequest>? Lines);

// [дод 2] Допустимі значення query-параметра sort. Спільні константи: Web не може надіслати те,
// чого Api не розуміє, а Api перевіряє значення і на невідоме відповідає 400.
public static class OrderSortKeys
{
    public const string DateAsc = "date";
    public const string DateDesc = "-date";
    public const string TotalAsc = "total";
    public const string TotalDesc = "-total";
    public const string CustomerAsc = "customer";
    public const string CustomerDesc = "-customer";

    public static readonly IReadOnlyList<string> All =
        [DateAsc, DateDesc, TotalAsc, TotalDesc, CustomerAsc, CustomerDesc];
}