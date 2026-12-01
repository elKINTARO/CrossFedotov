namespace Api.Contracts;

// HTTP-контракт для /api/orders. Окремі типи, а не доменний Order і не Core.Dto.OrderDto:
// Order має приватні сетери й інваріанти, OrderDto — формат файлу сховища.
// Контракт API змінюється лише свідомо, разом з клієнтами (curl, Scalar, Blazor на тижні 12).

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

// [дод 1] Сторінка результатів.
public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

// Вхідні DTO (тіло POST і PUT). Id і дату задає сервер, статус змінюється окремим маршрутом.
public sealed record SaveOrderLineRequest(string ProductId, string ProductName, decimal Price, int Quantity);

public sealed record SaveOrderRequest(string CustomerId, IReadOnlyList<SaveOrderLineRequest>? Lines);