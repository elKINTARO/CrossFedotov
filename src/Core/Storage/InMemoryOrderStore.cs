using Core.Abstractions;
using Core.Domain;

namespace Core.Storage;

// Реалізація в пам'яті: словник + початкові дані через конструктор.
// Після завершення процесу дані зникають.
// lab10: в Api сховище — Singleton, і HTTP-запити йдуть паралельно з різних потоків.
// Dictionary сам по собі не потокобезпечний, тому кожна операція — під lock.
public sealed class InMemoryOrderStore(IEnumerable<Order>? seed = null) : IOrderStore
{
    private readonly object _gate = new();
    private readonly Dictionary<string, Order> _items =
        (seed ?? []).ToDictionary(o => o.Id, StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<Order> List()
    {
        lock (_gate)
            return _items.Values.ToList(); // копія: перебір іде вже поза lock
    }

    public Order? GetById(string id)
    {
        lock (_gate)
            return _items.GetValueOrDefault(id);
    }

    public void Add(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        lock (_gate)
        {
            if (_items.ContainsKey(order.Id))
                throw new InvalidOperationException($"Замовлення з id={order.Id} уже існує.");

            _items.Add(order.Id, order);
        }
    }

    public void Update(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        lock (_gate)
        {
            if (!_items.ContainsKey(order.Id))
                throw new InvalidOperationException($"Замовлення з id={order.Id} не знайдено, оновлювати нічого.");

            _items[order.Id] = order;
        }
    }

    public bool Remove(string id)
    {
        lock (_gate)
            return _items.Remove(id);
    }
}