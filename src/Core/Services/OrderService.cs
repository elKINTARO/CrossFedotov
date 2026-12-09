using Core.Abstractions;
using Core.Domain;
using Core.Events;
using Core.Dto;

namespace Core.Services;

// Бізнес-операції над замовленнями. Сервіс працює лише з контрактом IOrderStore
// і повідомляє про зміни подією Changed. Як обробити повідомлення — вирішує зовнішній код.
public sealed class OrderService(
    IOrderStore store,
    TimeProvider? clock = null,
    IReadOnlyList<INotificationSink>? sinks = null)
{
    private readonly IOrderStore _store = store ?? throw new ArgumentNullException(nameof(store));
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private readonly IReadOnlyList<INotificationSink> _sinks = sinks ?? [];

    // Подія: ззовні можна лише підписатися (+=) або відписатися (-=).
    // Викликати її може тільки OrderService.
    public event EventHandler<OrderChangedEventArgs>? Changed;

    // Єдина точка підняття. Викликається лише ПІСЛЯ успішної зміни і збереження.
    private void OnChanged(Order order, OrderChangeKind kind, decimal delta = 0m)
    {
        var args = new OrderChangedEventArgs(
            order.Id, order.CustomerId, kind, order.Lines.Count, order.Total, delta, _clock.GetLocalNow());

        Changed?.Invoke(this, args);

        foreach (INotificationSink sink in _sinks)   // [дод 1]
            sink.Notify(args);
    }

    public Order CreateOrder(string customerId)
    {
        // Правило двох сутностей з лабораторної 4: лише сервіс бачить усі замовлення клієнта.
        CustomerOrderPolicy.EnsureCanOpenNewOrder(customerId, _store.List());

        Order order = Order.Create(NewId(), customerId, _clock.GetUtcNow());
        _store.Add(order);
        OnChanged(order, OrderChangeKind.OrderCreated); // після зміни, не до
        return order;
    }

    public void AddLine(string orderId, Product product, int quantity)
    {
        Order order = Require(orderId);
        decimal before = order.Total;
        order.AddLine(product, quantity); // кине виняток на інваріанті → до OnChanged не дійде
        _store.Update(order);
        OnChanged(order, OrderChangeKind.LineAdded, order.Total - before);
    }

    public void Confirm(string orderId)
    {
        Order order = Require(orderId);
        order.Confirm();
        _store.Update(order);
        OnChanged(order, OrderChangeKind.OrderConfirmed);
    }

    public void Cancel(string orderId)
    {
        Order order = Require(orderId);
        order.Cancel();
        _store.Update(order);
        OnChanged(order, OrderChangeKind.OrderCancelled);
    }

    public IReadOnlyList<Order> All() => _store.List();

    public Order? Find(string id) => _store.GetById(id);

    // Func, а не подія: тут потрібне значення у відповідь, критерій задає викликач.
    public IReadOnlyList<Order> FindAll(Func<Order, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        return _store.List().Where(predicate).ToList();
    }

        // ===== lab08: асинхронний імпорт =====

    // Імпорт усього файлу. Імпортер приходить параметром (ручний DI), токен передається далі.
    // Файл спершу перевіряється повністю: якщо хоч один запис поганий, у сховище не потрапить нічого.
    public async Task<int> ImportAsync(
        IOrderImporter importer,
        string path,
        IProgress<int>? progress = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(importer);
        ct.ThrowIfCancellationRequested();

        IReadOnlyList<Order> items = await importer.LoadAsync(path, ct);

        int added = 0;
        for (int i = 0; i < items.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            if (TryAddImported(items[i]))
                added++;

            progress?.Report((i + 1) * 100 / items.Count); // [дод 3]
        }

        return added;
    }

    // [дод 1] Потоковий імпорт: await foreach по IAsyncEnumerable.
    // Не атомарний: записи до зіпсованого вже додані — це ціна потокової обробки.
    public async Task<int> ImportStreamAsync(
        IOrderImporter importer,
        string path,
        IProgress<int>? progress = null,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(importer);

        int added = 0;
        await foreach (Order order in importer.StreamAsync(path, progress, ct))
        {
            if (TryAddImported(order))
                added++;
        }

        return added;
    }

    // [дод 2] Зв'язані токени: скасування користувача АБО тайм-аут.
    // Якщо спрацював саме тайм-аут — кидаємо TimeoutException, щоб викликач розрізнив причини.
    public async Task<int> ImportWithTimeoutAsync(
        IOrderImporter importer,
        string path,
        TimeSpan timeout,
        IProgress<int>? progress = null,
        CancellationToken ct = default)
    {
        using var timeoutCts = new CancellationTokenSource(timeout);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, timeoutCts.Token);

        try
        {
            return await ImportAsync(importer, path, progress, linked.Token);
        }
        catch (OperationCanceledException ex) when (timeoutCts.IsCancellationRequested && !ct.IsCancellationRequested)
        {
            throw new TimeoutException($"Імпорт не завершився за {timeout.TotalSeconds:F1} с.", ex);
        }
    }

    // Ідемпотентність: повторний імпорт того самого файлу нічого не дублює.
    private bool TryAddImported(Order order)
    {
        if (_store.GetById(order.Id) is not null)
            return false;

        _store.Add(order);
        OnChanged(order, OrderChangeKind.OrderImported, order.Total);
        return true;
    }

        // ===== lab10: операції для HTTP API =====

    // Створення замовлення одразу з рядками: у сховище потрапляє лише повністю зібраний агрегат.
    // Якщо будь-який рядок порушить інваріант, нічого не збережеться.
    public Order PlaceOrder(string customerId, IReadOnlyList<OrderLineDto> lines)
    {
        EnsureHasLines(lines);
        CustomerOrderPolicy.EnsureCanOpenNewOrder(customerId, _store.List());

        Order order = Order.Create(NewId(), customerId, _clock.GetUtcNow());
        foreach (OrderLineDto line in lines)
            order.AddLine(line.ProductId, line.ProductName, line.Price, line.Quantity);

        _store.Add(order);
        OnChanged(order, OrderChangeKind.OrderCreated, order.Total);
        return order;
    }

    // PUT: повна заміна клієнта і рядків. Id і дата створення зберігаються.
    // Змінювати можна лише чернетку — підтверджене чи скасоване замовлення дає DomainException (у API це 409).
    public Order ReplaceOrder(string id, string customerId, IReadOnlyList<OrderLineDto> lines)
    {
        EnsureHasLines(lines);
        Order existing = Require(id);
        if (existing.Status != OrderStatus.Draft)
            throw new DomainException($"Замовлення {existing.Id} у статусі {existing.Status}, змінювати можна лише чернетку.");

        if (!string.Equals(existing.CustomerId, customerId.Trim(), StringComparison.OrdinalIgnoreCase))
            CustomerOrderPolicy.EnsureCanOpenNewOrder(customerId, _store.List());

        Order replacement = Order.Create(existing.Id, customerId, existing.CreatedAt);
        foreach (OrderLineDto line in lines)
            replacement.AddLine(line.ProductId, line.ProductName, line.Price, line.Quantity);

        _store.Update(replacement);
        OnChanged(replacement, OrderChangeKind.OrderReplaced, replacement.Total - existing.Total);
        return replacement;
    }

    // DELETE: false, якщо такого замовлення немає (у API це 404).
    public bool DeleteOrder(string id)
    {
        Order? order = _store.GetById(id);
        if (order is null || !_store.Remove(id))
            return false;

        OnChanged(order, OrderChangeKind.OrderDeleted, -order.Total);
        return true;
    }

    // [дод 1 lab10] Сторінка результатів з пошуком за id, клієнтом або назвою товару.
    // Порядок стабільний (дата, потім id), тож сторінки не «перемішуються» між запитами.
        // [дод 1 lab10] Сторінка результатів з пошуком за id, клієнтом або назвою товару.
    // [дод 2 lab12] Сортування за датою, сумою або клієнтом — тут, на сервері, а не в UI.
    // Після основного ключа завжди id, тож порядок стабільний і сторінки не «перемішуються» між запитами.
    public (IReadOnlyList<Order> Items, int Total) FindPage(
        string? search, int page, int pageSize, OrderSort sort = OrderSort.DateAsc)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);

        IEnumerable<Order> query = _store.List();
        if (!string.IsNullOrWhiteSpace(search))
        {
            string term = search.Trim();
            query = query.Where(o =>
                o.Id.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                o.CustomerId.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                o.Lines.Any(l => l.Name.Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        IOrderedEnumerable<Order> ordered = sort switch
        {
            OrderSort.DateAsc => query.OrderBy(o => o.CreatedAt),
            OrderSort.DateDesc => query.OrderByDescending(o => o.CreatedAt),
            OrderSort.TotalAsc => query.OrderBy(o => o.Total),
            OrderSort.TotalDesc => query.OrderByDescending(o => o.Total),
            OrderSort.CustomerAsc => query.OrderBy(o => o.CustomerId, StringComparer.Ordinal),
            OrderSort.CustomerDesc => query.OrderByDescending(o => o.CustomerId, StringComparer.Ordinal),
            _ => throw new ArgumentOutOfRangeException(nameof(sort), sort, "Невідомий порядок сортування.")
        };

        List<Order> matched = ordered.ThenBy(o => o.Id, StringComparer.Ordinal).ToList();

        return (matched.Skip((page - 1) * pageSize).Take(pageSize).ToList(), matched.Count);
    }
    
    // Варіант «Замовлення»: lines не може бути порожнім.
    private static void EnsureHasLines(IReadOnlyList<OrderLineDto> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        if (lines.Count == 0)
            throw new DomainException("Замовлення має містити хоча б один рядок.");
    }

    private static string NewId() => $"ORD-{Guid.NewGuid().ToString("N")[..8]}";

    private Order Require(string id) =>
        _store.GetById(id) ?? throw new DomainException($"Немає замовлення з id={id}.");
}