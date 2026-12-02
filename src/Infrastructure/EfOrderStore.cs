using Core;
using Core.Abstractions;
using Core.Domain;
using Core.Dto;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

// IOrderStore з Core без жодної зміни контракту: OrderService і маршрути не знають, що тепер це SQLite.
// Синхронні виклики БД — свідоме спрощення методички для сумісності з контрактом тижня 5.
public sealed class EfOrderStore(AppDbContext db) : IOrderStore
{
    // Читання: AsNoTracking — контекст не тримає знімків рядків, які ми однаково перетворимо на Order.
    public IReadOnlyList<Order> List() =>
        db.Orders.AsNoTracking()
            .Include(o => o.Lines.OrderBy(l => l.Position))
            .OrderBy(o => o.Id)
            .AsEnumerable()          // далі — LINQ to Objects: ToDomain у SQL не перекладається
            .Select(ToDomain)
            .ToList();

    public Order? GetById(string id) =>
        db.Orders.AsNoTracking()
            .Include(o => o.Lines.OrderBy(l => l.Position))
            .SingleOrDefault(o => o.Id == Normalize(id)) is { } row
            ? ToDomain(row)
            : null;

    // Запис: SaveChanges. Повторний id — керована DomainException (у API 409), а не 500 з UNIQUE.
    public void Add(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        if (db.Orders.Any(o => o.Id == order.Id))
            throw new DomainException($"Замовлення з id={order.Id} уже існує.");

        db.Orders.Add(ToRow(order));
        Save();
    }

    public void Update(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        OrderRow row = db.Orders.Include(o => o.Lines)
                           .SingleOrDefault(o => o.Id == order.Id)
                       ?? throw new InvalidOperationException($"Замовлення з id={order.Id} не знайдено, оновлювати нічого.");

        row.CustomerId = order.CustomerId;
        row.Status = order.Status.ToString();

        // Рядки оновлюються на місці за позицією: зайві видаляються, нові додаються.
        List<OrderLineRow> current = row.Lines.OrderBy(l => l.Position).ToList();
        for (int i = 0; i < order.Lines.Count; i++)
        {
            OrderLine line = order.Lines[i];
            if (i < current.Count)
            {
                current[i].ProductId = line.ProductId;
                current[i].ProductName = line.Name;
                current[i].Price = line.Price;
                current[i].Quantity = line.Quantity;
            }
            else
            {
                row.Lines.Add(ToLineRow(line, i));
            }
        }

        foreach (OrderLineRow extra in current.Skip(order.Lines.Count))
            row.Lines.Remove(extra);   // обов'язковий зв'язок: «осиротілий» рядок EF видалить сам

        Save();
    }

    // Рядки замовлення видаляє сама база: зовнішній ключ з ON DELETE CASCADE.
    public bool Remove(string id)
    {
        OrderRow? row = db.Orders.SingleOrDefault(o => o.Id == Normalize(id));
        if (row is null)
            return false;

        db.Orders.Remove(row);
        Save();
        return true;
    }

    // Row → Order лише через фабрики домену: Order.FromDto викликає Order.Create і AddLine,
    // тож кожен рядок з бази проходить ті самі інваріанти, що й новий.
    private static Order ToDomain(OrderRow row) => Order.FromDto(new OrderDto(
        row.Id,
        row.CustomerId,
        row.CreatedAt,
        row.Status,
        row.Lines.OrderBy(l => l.Position)
                 .Select(l => new OrderLineDto(l.ProductId, l.ProductName, l.Price, l.Quantity))
                 .ToList()));

    private static OrderRow ToRow(Order order) => new()
    {
        Id = order.Id,
        CustomerId = order.CustomerId,
        CreatedAt = order.CreatedAt,
        Status = order.Status.ToString(),
        Lines = order.Lines.Select(ToLineRow).ToList()
    };

    private static OrderLineRow ToLineRow(OrderLine line, int position) => new()
    {
        Position = position,
        ProductId = line.ProductId,
        ProductName = line.Name,
        Price = line.Price,
        Quantity = line.Quantity
    };

    // Домен зберігає id у верхньому регістрі; SQLite порівнює рядки з урахуванням регістру.
    private static string Normalize(string id) => id.Trim().ToUpperInvariant();

    private void Save()
    {
        try
        {
            db.SaveChanges();
        }
        catch (DbUpdateException ex)
        {
            // Помилку бази, яку не перехопила перевірка вище (наприклад, паралельна вставка того самого id),
            // перетворюємо на керовану помилку домену.
            throw new DomainException($"Не вдалося зберегти замовлення: {ex.InnerException?.Message ?? ex.Message}", ex);
        }
    }
}