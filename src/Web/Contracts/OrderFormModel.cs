using System.ComponentModel.DataAnnotations;
using CrossApp.Contracts;

namespace Web.Contracts;

// Модель форми: змінювані властивості для @bind і атрибути DataAnnotations для підказок користувачу.
// Це зручність, а не захист: остаточні правила перевіряють Api (FluentValidation) і домен (Core).
public sealed class OrderFormModel
{
    [Required(ErrorMessage = "Клієнт обов'язковий.")]
    [StringLength(20, ErrorMessage = "Id клієнта — до 20 символів.")]
    public string CustomerId { get; set; } = "";

    [MinLength(1, ErrorMessage = "Додайте хоча б один рядок.")]
    public List<OrderLineFormModel> Lines { get; set; } = [new()];

    public SaveOrderRequest ToRequest() => new(
        CustomerId.Trim(),
        Lines.Select(l => new SaveOrderLineRequest(l.ProductId.Trim(), l.ProductName.Trim(), l.Price, l.Quantity))
             .ToList());

    public static OrderFormModel FromResponse(OrderResponse order) => new()
    {
        CustomerId = order.CustomerId,
        Lines = order.Lines.Select(l => new OrderLineFormModel
        {
            ProductId = l.ProductId,
            ProductName = l.ProductName,
            Price = l.Price,
            Quantity = l.Quantity
        }).ToList()
    };
}

public sealed class OrderLineFormModel
{
    [Required(ErrorMessage = "Id товару обов'язковий.")]
    [StringLength(20, ErrorMessage = "Id товару — до 20 символів.")]
    public string ProductId { get; set; } = "";

    [Required(ErrorMessage = "Назва товару обов'язкова.")]
    [StringLength(200, ErrorMessage = "Назва товару — до 200 символів.")]
    public string ProductName { get; set; } = "";

    [Range(0.01, 1_000_000, ErrorMessage = "Ціна має бути додатною.")]
    public decimal Price { get; set; }

    [Range(1, 1000, ErrorMessage = "Кількість — від 1 до 1000.")]
    public int Quantity { get; set; } = 1;
}