using Core.Domain;
using Core.Dto;
using CrossApp.Contracts;

namespace Api.Contracts;

// Перетворення між доменом і HTTP-контрактом — в одному місці.
public static class OrderMapping
{
    public static OrderResponse ToResponse(this Order order) => new(
        order.Id,
        order.CustomerId,
        order.CreatedAt,
        order.Status.ToString(),
        order.Lines.Select(l => new OrderLineResponse(l.ProductId, l.Name, l.Price, l.Quantity, l.Sum)).ToList(),
        order.Total);

    // Вхідні рядки → формат, який приймає OrderService.
    public static IReadOnlyList<OrderLineDto> ToLines(this SaveOrderRequest request) =>
        (request.Lines ?? [])
            .Select(l => new OrderLineDto(l.ProductId, l.ProductName, l.Price, l.Quantity))
            .ToList();
}