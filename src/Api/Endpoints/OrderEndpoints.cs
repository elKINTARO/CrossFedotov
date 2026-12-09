using Api.Contracts;
using CrossApp.Contracts;
using Api.Validation;
using Core.Configuration;
using Core.Domain;
using Core.Services;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints;

// Маршрути /api/orders. Обробники — статичні методи: тип результату видно в сигнатурі,
// і OpenAPI/Scalar бере з нього всі можливі коди відповіді.
// Залежності (OrderService, OrdersOptions) приходять параметрами з контейнера DI.
public static class OrderEndpoints
{
    public const int MaxPageSize = 100;

    public static RouteGroupBuilder MapOrders(this IEndpointRouteBuilder app)
    {
        RouteGroupBuilder group = app.MapGroup("/api/orders").WithTags("Orders");

        group.MapGet("/", List).WithName("ListOrders");
        group.MapGet("/{id}", GetById).WithName("GetOrder");
        group.MapGet("/{id}/total", GetTotal).WithName("GetOrderTotal");

        group.MapPost("/", Create).WithName("CreateOrder")
             .AddEndpointFilter<ValidationFilter<SaveOrderRequest>>();
        group.MapPut("/{id}", Replace).WithName("ReplaceOrder")
             .AddEndpointFilter<ValidationFilter<SaveOrderRequest>>();
        group.MapDelete("/{id}", Delete).WithName("DeleteOrder");

        // Зміна стану — POST на під-ресурс, а не GET (GET не має змінювати дані).
        group.MapPost("/{id}/confirm", Confirm).WithName("ConfirmOrder");

        return group;
    }

       // GET /api/orders?page=1&pageSize=20&search=...&sort=-date → { items, total, page, pageSize }
    // [дод 1 lab10] пагінація і пошук, [дод 2 lab12] сортування — усе на боці Api, а не в UI.
    private static Results<Ok<PagedResponse<OrderResponse>>, ValidationProblem> List(
        OrderService service, int page = 1, int pageSize = 20, string? search = null, string? sort = null)
    {
        var errors = new Dictionary<string, string[]>();
        if (page < 1)
            errors[nameof(page)] = ["Номер сторінки починається з 1."];
        if (pageSize is < 1 or > MaxPageSize)
            errors[nameof(pageSize)] = [$"Розмір сторінки — від 1 до {MaxPageSize}."];

        OrderSort orderBy = OrderSort.DateAsc;
        if (!string.IsNullOrWhiteSpace(sort) && !SortKeys.TryGetValue(sort.Trim(), out orderBy))
            errors[nameof(sort)] = [$"Невідоме сортування «{sort}». Допустимі: {string.Join(", ", OrderSortKeys.All)}."];

        if (errors.Count > 0)
            return TypedResults.ValidationProblem(errors);

        (IReadOnlyList<Order> items, int total) = service.FindPage(search, page, pageSize, orderBy);
        return TypedResults.Ok(new PagedResponse<OrderResponse>(
            items.Select(o => o.ToResponse()).ToList(), total, page, pageSize));
    }

    // Значення query-параметра sort (спільні з Web через CrossApp.Contracts) → порядок у Core.
    private static readonly Dictionary<string, OrderSort> SortKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        [OrderSortKeys.DateAsc] = OrderSort.DateAsc,
        [OrderSortKeys.DateDesc] = OrderSort.DateDesc,
        [OrderSortKeys.TotalAsc] = OrderSort.TotalAsc,
        [OrderSortKeys.TotalDesc] = OrderSort.TotalDesc,
        [OrderSortKeys.CustomerAsc] = OrderSort.CustomerAsc,
        [OrderSortKeys.CustomerDesc] = OrderSort.CustomerDesc
    };

    // GET /api/orders/{id}
    private static Results<Ok<OrderResponse>, NotFound> GetById(string id, OrderService service) =>
        service.Find(id) is { } order
            ? TypedResults.Ok(order.ToResponse())
            : TypedResults.NotFound();

    // GET /api/orders/{id}/total — варіант «Замовлення». Валюта з конфігурації (Orders:Currency, lab09).
    private static Results<Ok<OrderTotalResponse>, NotFound> GetTotal(
        string id, OrderService service, OrdersOptions orders) =>
        service.Find(id) is { } order
            ? TypedResults.Ok(new OrderTotalResponse(order.Id, order.Lines.Count, order.Total, orders.Currency))
            : TypedResults.NotFound();

    // POST /api/orders → 201 Created + Location. Валідацію вже зробив ValidationFilter.
    private static Results<Created<OrderResponse>, ValidationProblem> Create(
        SaveOrderRequest request, OrderService service)
    {
        Order created = service.PlaceOrder(request.CustomerId, request.ToLines());
        return TypedResults.Created($"/api/orders/{created.Id}", created.ToResponse());
    }

    // PUT /api/orders/{id} — повна заміна клієнта і рядків. Не чернетка → DomainException → 409.
    private static Results<Ok<OrderResponse>, NotFound, ValidationProblem> Replace(
        string id, SaveOrderRequest request, OrderService service)
    {
        if (service.Find(id) is null)
            return TypedResults.NotFound();

        Order replaced = service.ReplaceOrder(id, request.CustomerId, request.ToLines());
        return TypedResults.Ok(replaced.ToResponse());
    }

    // DELETE /api/orders/{id} → 204 або 404.
    private static Results<NoContent, NotFound> Delete(string id, OrderService service) =>
        service.DeleteOrder(id) ? TypedResults.NoContent() : TypedResults.NotFound();

    // POST /api/orders/{id}/confirm → 200; повторне підтвердження → DomainException → 409.
    private static Results<Ok<OrderResponse>, NotFound> Confirm(string id, OrderService service)
    {
        if (service.Find(id) is null)
            return TypedResults.NotFound();

        service.Confirm(id);
        return TypedResults.Ok(service.Find(id)!.ToResponse());
    }
}