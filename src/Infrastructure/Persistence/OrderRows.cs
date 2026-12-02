namespace Infrastructure.Persistence;

// Моделі зберігання (persistence-моделі), а не доменні сутності.
// Публічні сетери й навігації потрібні EF Core; доменний Order про них нічого не знає.
// Варіант «Замовлення»: OrderRow 1:N OrderLineRow, сума не зберігається — рахується з рядків.
public sealed class OrderRow
{
    public string Id { get; set; } = "";
    public string CustomerId { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string Status { get; set; } = "";

    public List<OrderLineRow> Lines { get; set; } = [];
}

public sealed class OrderLineRow
{
    public int Id { get; set; }                 // сурогатний ключ, генерує SQLite
    public string OrderId { get; set; } = "";   // зовнішній ключ → Orders.Id
    public int Position { get; set; }           // порядок рядка в замовленні (Lines[0], Lines[1], ...)
    public string ProductId { get; set; } = "";
    public string ProductName { get; set; } = "";
    public decimal Price { get; set; }
    public int Quantity { get; set; }

    public OrderRow Order { get; set; } = null!;
}