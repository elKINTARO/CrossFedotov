# CrossApp

Наскрізний проєкт з крос-платформного програмування.

## Предметна область

**Замовлення.** Сутності: `Customer` (клієнт), `Product` (товар),
`Order` (замовлення), `OrderLine` (рядок замовлення).

Призначення: оформлення замовлень клієнтів і підрахунок їх вартості.

## Запуск

```
dotnet build
dotnet run --project src/Cli                                     # lab05: сховище в пам'яті
dotnet run --project src/Cli -- --file                           # lab05: сховище у файлі
dotnet run --project src/Cli -- --cache                          # lab05: пам'ять + декоратор кешу
dotnet run --project src/Cli -- --file --cache                   # lab05: файл + декоратор кешу
dotnet run --project src/Cli -- --domain                         # lab04: доменна модель, інваріанти
dotnet run --project src/Cli -- --import                         # lab03: імпорт data/sample.csv
dotnet run --project src/Cli -- --import data/sample.json        # lab03: імпорт JSON
dotnet run --project src/Cli -- --mixed data/mixed.csv           # lab03: товари і клієнти в одному файлі
dotnet run --project src/Cli -- --env                            # lab02: інформація про середовище
dotnet run --project src/Cli -- --env --json                     # lab02: те саме у JSON
dotnet run --project src/Cli -- --events                         # lab06: події, два підписники, відписка
dotnet run --project src/Cli -- --sink                           # lab06: INotificationSink через конструктор
dotnet run --project src/Cli -- report-top                       # lab07: топ-5 клієнтів за сумою
dotnet run --project src/Cli -- report-expensive                 # lab07: замовлення дорожчі за 10 000
dotnet run --project src/Cli -- report-groups                    # lab07: групи за статусом і місяцем
dotnet run --project src/Cli -- report-sum                       # lab07: середній чек, максимальне
dotnet run --project src/Cli -- report-products                  # lab07: топ-5 товарів (SelectMany)
dotnet run --project src/Cli -- report-customers                 # lab07: GroupJoin клієнтів і замовлень
dotnet run --project src/Cli -- report-groups-query              # lab07: синтаксис запитів
dotnet run --project src/Cli -- demo-deferred                    # lab07: відкладене виконання
dotnet run --project src/Cli -- bench                            # lab07: Stopwatch, 100 000 записів
dotnet run --project src/Cli -- report-sum --empty               # lab07: порожнє джерело
dotnet test                                                      # lab08: unit-тести Core
dotnet run --project src/Cli -- import data/orders-import.json   # lab08: async-імпорт замовлень
dotnet run --project src/Cli -- import data/orders-broken.json   # lab08: DomainException з номером запису
dotnet run --project src/Cli -- gen-import out/big-orders.json 500000
dotnet run --project src/Cli -- import out/big-orders.json --timeout 300    # тайм-аут
dotnet run --project src/Cli -- import out/big-orders.json                  # Ctrl+C під час імпорту
dotnet run --project src/Cli -- import-stream out/big-orders.json           # потоковий, Ctrl+C
dotnet run --project src/Cli -- config                           # lab09: профіль, файл даних, ApiKey
dotnet run --project src/Cli -- export                           # lab09: експорт колекції у файл даних
dotnet run --project src/Cli -- export out/all.json              # lab09: експорт в інший файл
```

Коди завершення: `0` успіх, `1` файл не знайдено, `2` непідтримуваний формат.

## Формат даних

`data/sample.csv` — товари (`ProductDto`):

- кодування UTF-8
- роздільник `;` (кома може бути в назвах)
- заголовок `id;name;price` необов'язковий, рядки з `#` ігноруються
- ціна — додатне число з крапкою (`649.50`), розбір через `CultureInfo.InvariantCulture`

Рядки 12–14 навмисно пошкоджені (тестові дані): бракує колонки, кома в ціні, порожня назва.

`data/mixed.csv` — записи різних типів за префіксом:
`P;id;name;price` — товар, `C;id;fullName;email[;phone]` — клієнт.

## Середовище

- .NET SDK 10.0.11
- RID: osx-arm64
- ОС: macOS 26.6.2
- Редактор: VS Code + C# Dev Kit

## Self-contained публікація

```bash
dotnet publish src/Cli -c Release -r win-x64 --self-contained true
dotnet publish src/Cli -c Release -r linux-x64 --self-contained true
```

## Порівняння розмірів каталогів 

```bash
du -sh src/Cli/bin/Release/net10.0/linux-x64/publish
# 79M    src/Cli/bin/Release/net10.0/linux-x64/publish

du -sh src/Cli/bin/Release/net10.0/win-x64/publish
# 77M    src/Cli/bin/Release/net10.0/win-x64/publish

du -sh src/Cli/bin/Release/net10.0/osx-arm64/publish   
# 83M    src/Cli/bin/Release/net10.0/osx-arm64/publish  
```

## Структура solution

```text
CrossApp.slnx
└── src/
    ├── Core/        # class library, без точки входу
    │   ├── EnvironmentInfo.cs
    │   ├── Dto/       # ProductDto, CustomerDto, ImportResult<T>, MixedImportResult
    │   ├── Import/    # ProductCsvImporter, ProductJsonImporter, MixedCsvImporter
    │   ├── Domain/    # сутності з поведінкою (тиждень 4)
    │    ├── Reports/       # ReportDtos, ReportService,      EnumerableExtensions, ReportVariants
    │   ├── Events/        # OrderChangeKind, OrderChangedEventArgs
    │   ├── Abstractions/  # IOrderStore — контракт сховища
    │   ├── Services/      # OrderService
    │   ├── DomainException.cs
    │   ├── Storage/       # InMemoryOrderStore, FileOrderStore, CachingOrderStore
    │   └── SampleData.cs
    │   └── Storage/   # сховища (тиждень 5)
    └── Cli/         # консольний застосунок, ProjectReference → Core
    ├── data/
    tests/
    └── Core.Tests/    # xUnit, посилання лише на Core
    ├── sample.csv
    ├── sample.json
    ├── mixed.csv
    └── Notifications/ # OrderLogFormat, ConsoleSink, FileSink
```

Залежність одностороння: Cli → Core.

## Публікація

| RID | Режим | Розмір publish | Потрібен runtime |
|---|---|---|---|
| osx-arm64 | self-contained | 83 МБ | ні |
| osx-arm64 | framework-dependent | 0.2 МБ | так (.NET 10) |
| osx-arm64 | self-contained + trimmed | 18 МБ | ні |

**Self-contained** — у каталог publish копіюється .NET runtime.
Застосунок працює на машині без встановленого .NET, але каталог великий
і прив'язаний до конкретної RID.

**Framework-dependent** — лише код застосунку і його залежності.
Каталог маленький, але на цільовій машині має бути .NET 10.

## Доменна модель (lab04)

`Order` — агрегат: володіє своїми `OrderLine` і є єдиною точкою їх зміни.
`Product` — товар каталогу. Створення лише через фабричні методи `Create`,
конструктори приватні, стан змінюється тільки методами з бізнес-іменами.

### Інваріанти

| Правило | Тип винятку | Де перевіряється |
|---|---|---|
| Номер замовлення не порожній | `ArgumentException` | `Order.Create` |
| Замовлення має клієнта | `ArgumentException` | `Order.Create` |
| Id і назва товару в рядку не порожні | `ArgumentException` | `OrderLine.Create` |
| Кількість у рядку > 0 | `ArgumentOutOfRangeException` | `OrderLine.Create` |
| Ціна в рядку ≥ 0 | `ArgumentOutOfRangeException` | `OrderLine.Create` |
| Ціна товару каталогу > 0 | `ArgumentOutOfRangeException` | `Product.Create`, `Product.ChangePrice` |
| Рядки можна додавати лише в чернетку | `InvalidOperationException` | `Order.AddLine` |
| Порожнє замовлення не підтверджується | `InvalidOperationException` | `Order.Confirm` |
| Допустимі переходи статусів (Draft→Confirmed, Draft→Cancelled, Confirmed→Cancelled) | `InvalidOperationException` | `Order.TransitionTo` |
| Клієнт має не більше 3 чернеток | `InvalidOperationException` | `CustomerOrderPolicy` |

`Argument*` — некоректний вхідний аргумент; `InvalidOperationException` — аргументи
коректні, але операція неможлива в поточному стані. На тижні 10 Api перетворить їх
на 400 і 409 відповідно.

### DTO і сутність

`ProductDto` / `OrderDto` переносять дані (формат файлу і сховища тижня 5),
сутності захищають правила. Зв'язок — `ToDto()` і `FromDto()`; `FromDto`
проходить ті самі перевірки, що й `Create`, тому пошкоджений файл не створить
некоректний об'єкт.

## Сервісний шар і сховища (lab05)

| Роль | Тип |
|---|---|
| Контракт сховища | `Core.Abstractions.IOrderStore` |
| Реалізація в пам'яті | `Core.Storage.InMemoryOrderStore` — `Dictionary`, дані зникають після виходу |
| Файлова реалізація | `Core.Storage.FileOrderStore` — кеш у пам'яті, запис JSON після кожної зміни |
| Декоратор | `Core.Storage.CachingOrderStore` — кешує читання будь-якого `IOrderStore` |
| Сервіс | `Core.Services.OrderService` — `CreateOrder`, `AddLine`, `Confirm`, `Cancel`, `All`, `Find`, `Where` |
| Composition root | `src/Cli/Program.cs` + `src/Cli/StoreFactory.cs` |

Схема залежностей:

```
Cli (Program.cs, StoreFactory) → OrderService → IOrderStore ← InMemoryOrderStore | FileOrderStore | CachingOrderStore(IOrderStore)
```

Файл даних у режимі `--file`: `<каталог збірки>/data/orders.json`
(для `dotnet run` це `src/Cli/bin/Debug/net10.0/data/orders.json`).
Формат — масив `OrderDto` з вкладеними `OrderLineDto`; агрегат зберігається як одне ціле.
Якщо формат змінився і запуск падає з `JsonException`, файл треба видалити.

DI-контейнер не використовується: залежності передаються через конструктор вручну.

### Фабрика проти «усе в Program.cs»

Без фабрики вибір реалізації виглядав би так, прямо в `Program.cs`:

```csharp
IOrderStore store = args.Contains("--file")
    ? new FileOrderStore(dataPath)
    : new InMemoryOrderStore(SampleData.Orders());
if (args.Contains("--cache")) store = new CachingOrderStore(store);
```

`StoreFactory` містить той самий код, але `Program.cs` лишається коротким, а правила
вибору сховища можна змінювати й тестувати окремо. Обидва варіанти — composition root:
конкретні класи сховищ живуть лише в проєкті Cli, а `OrderService` про них не знає.

## Доменні події (lab06)

`OrderService` оголошує `event EventHandler<OrderChangedEventArgs>? Changed`
і піднімає її в одному методі `OnChanged` — лише після успішної зміни і збереження.

| Подія | Коли | Delta |
|---|---|---|
| `OrderCreated` | `CreateOrder` | 0 |
| `LineAdded` | `AddLine` | сума доданого рядка |
| `OrderConfirmed` | `Confirm` | 0 |
| `OrderCancelled` | `Cancel` | 0 |

Дані події: `OrderId`, `CustomerId`, `Kind`, `LinesCount`, `Total` (після зміни), `Delta`, `At`.

Підписники в Cli (`EventsDemo`): лямбда-лічильник із замиканням і локальна функція,
що пише в консоль та в `logs/app.log`. Після `-=` операції виконуються без запису в журнал.

Журнал: `<каталог збірки>/logs/app.log` (для `dotnet run` — `src/Cli/bin/Debug/net10.0/logs/app.log`).

Core не звертається до консолі і не пише журнал. Перевірка: `grep -rn "Console" src/Core` — порожньо.

Майбутні підписники: тиждень 10 — логер Api, тиждень 12 — компонент Blazor, що оновлює таблицю.

### Делегати

- `FindAll(Func<Order, bool>)` — пошук, критерій задає викликач, потрібне значення у відповідь.
- `ProductCsvImporter.Load(path, Action<string>? onSkipped)` — звіт про пропущені рядки в момент читання.

### Подія проти INotificationSink (додаткове 1)

| | `event Changed` | `INotificationSink` через конструктор |
|---|---|---|
| Хто вирішує про одержувачів | підписник сам, у будь-який момент | composition root, один раз |
| Відписка під час роботи | `-=` | неможлива |
| Залежність сервісу | ні від чого | від інтерфейсу в конструкторі |
| Що видно з сигнатури | нічого | конструктор явно показує одержувачів |
| Тест тижня 8 | підписатись лямбдою | передати фейковий sink |

Подія зручніша, коли підписники з'являються і зникають (компонент Blazor).
Sink — коли набір одержувачів фіксований і має бути явно видно в конструкторі.

## Звіти LINQ (lab07)

Усі запити — у `Core/Reports/ReportService.cs`. Приймають `IEnumerable<Order>`, повертають
`IReadOnlyList<DTO>`. У `Program.cs` лише виклики і вивід.

| Метод | Питання | Оператори |
|---|---|---|
| `TopCustomers` | хто з клієнтів приносить найбільше? | Where, GroupBy, Sum, TopBy |
| `ExpensiveOrders` | які замовлення дорожчі за N? | Where, OrderByDescending, ThenBy, Select |
| `ByStatus` | скільки замовлень і грошей у кожному статусі? | GroupBy, Count, Sum |
| `ByMonth` | як розподіляються замовлення за місяцями? | GroupBy, Count, Sum |
| `Totals` | середній чек і максимальне замовлення | Sum, Average, Max |
| `TopProducts` | які товари продаються найбільше? | SelectMany, GroupBy, TopBy |
| `CustomersWithOrders` | скільки замовлень у кожного клієнта довідника? | GroupJoin |

Рахуються тільки підтверджені замовлення: скасоване не є виручкою.
Топ-N має другий ключ (`ThenBy` за id), тож порядок однаковий між запусками.
Порожнє джерело: `Totals` перевіряє `Count == 0` до `Average`/`Max`.

### Відкладене виконання

`Where`, `Select`, `OrderBy`, `GroupBy` лише описують запит. Він виконується тоді,
коли результат перебирають: `foreach`, `Count()`, `ToList()`, `Sum()`, `First()`.
У `demo-deferred` запит `source.Where(o => o.Total > 10_000m)` двічі дає різні числа (5, потім 6),
бо кожен `Count()` проходить джерело заново і бачить доданий елемент.
Після `ToList()` результат зафіксовано: `source.Clear()` вже не впливає на знімок (6).
Лічильник у предикаті показує 0 викликів після оголошення, 20 після першого `Count()`,
40 після другого — тому результат, що використовується двічі, треба матеріалізувати.
Звіти повертають `IReadOnlyList` саме з цієї причини.

### Синтаксис запитів проти методного (додаткове 3)

```csharp
// методний
source.GroupBy(o => o.Status)
      .Select(g => new GroupSummary(g.Key.ToString(), g.Count(), g.Sum(o => o.Total)))
      .OrderByDescending(s => s.TotalAmount)

// синтаксис запитів
from order in source
group order by order.Status into g
let total = g.Sum(o => o.Total)
orderby total descending
select new GroupSummary(g.Key.ToString(), g.Count(), total)
```

Результати однакові (`report-groups-query` перевіряє `SequenceEqual`).
Синтаксис запитів читабельніший, коли в центрі групування: `let` дає ім'я сумі,
і вона не обчислюється двічі. Для ланцюжків `Where` → `ThenBy` → `Take` методний
синтаксис коротший і читається зліва направо, тому основні звіти записані ним.

## Асинхронність, скасування, тести (lab08)

### Що асинхронне

Асинхронним став лише ввід-вивід: читання файлу імпорту (`JsonOrderImporter`,
`FileStream` з `useAsync: true`) і запис згенерованого файлу. Доменні операції
(`AddLine`, `Confirm`) і звіти лишились синхронними: вони працюють з пам'яттю
і нічого не чекають, `async` дав би лише накладні витрати.

### Скасування

Токен створює Cli (`CancellationTokenSource`, Ctrl+C через `Console.CancelKeyPress`
або `--timeout`) і передає далі: `ImportAsync` → `LoadAsync` → `DeserializeAsync`.
Перевірка `ThrowIfCancellationRequested` — у кожній ітерації циклу.
Тайм-аут реалізовано зв'язаними токенами (`CreateLinkedTokenSource`): якщо спрацював
таймер, а не користувач, сервіс кидає `TimeoutException`.

Як перевірити: `gen-import out/big-orders.json 500000`, потім
`import out/big-orders.json` і Ctrl+C — «Імпорт скасовано.», сховище не змінилось.

### Помилки

| Тип | Коли | Приклад |
|---|---|---|
| `DomainException` | порушено бізнес-правило | замовлення вже підтверджено; рядок у підтверджене; ліміт чернеток; запис N у файлі некоректний |
| `ArgumentException` | поганий аргумент | порожній id клієнта; кількість 0 |
| `JsonException`, `IOException` | технічна помилка | битий JSON, файл не знайдено |
| `OperationCanceledException` | очікуване скасування | Ctrl+C |

Імпортер загортає `ArgumentException` у `DomainException` з номером запису і
зберігає початковий виняток в `InnerException`.

`import` атомарний: файл перевіряється повністю, і за одного поганого запису не
додається нічого. `import-stream` (`IAsyncEnumerable`) не атомарний: записи до
поганого вже додано.

### Тести

`dotnet test` — 31 тест (з урахуванням рядків `[Theory]`). Тести не використовують `data/`:
сховище в пам'яті, власний `TestData`, тимчасові файли з видаленням у `finally`.

| Тест | Що перевіряє |
|---|---|
| `AddLine_WithZeroQuantity_...` | ArgumentException і незмінний стан |
| `Confirm_Twice_ThrowsDomainException` | «вже підтверджено» |
| `Total_AfterAddingLines_IsSumOfLines` | сума замовлення після рядків |
| `CreateOrder_RaisesChangedExactlyOnce` | подія рівно одна |
| `FailedAddLine_RaisesNoEvent` | невдала операція не дає події |
| `ExpensiveOrders_CountsOnlyAboveThreshold` | `[Theory]` на 4 порогах |
| `TopCustomers_IsDeterministic` | другий ключ топ-N |
| `ImportAsync_WhenAlreadyCancelled_Throws` | скасування |
| `ImportAsync_WithBrokenRecord_...` | DomainException з номером, нічого не додано |
| `ImportWithTimeout_WhenImporterHangs_...` | спрацював саме тайм-аут |

Покриття: `dotnet test --collect:"XPlat Code Coverage"`.
Не покриті файлове сховище, демо і CSV-імпортери: вони перевірені демо, а тести
свідомо не чіпають диск.

## Конфігурація (lab09)

Налаштування: `src/Cli/appsettings.json` (база = Production) і
`src/Cli/appsettings.Development.json`. Профіль обирає `CROSSAPP_ENVIRONMENT`
(за замовчуванням Development). Файли копіюються в каталог збірки і читаються
від `AppContext.BaseDirectory`, тому запуск з будь-якого каталогу дає той самий результат.

Порядок джерел (пізніше перекриває раніше):
`appsettings.json` → `appsettings.{Environment}.json` → user-secrets (лише Development)
→ змінні `CROSSAPP_*` → `--Ключ=значення` у командному рядку.
Проста змінна `CROSSAPP_DATA_PATH` перекриває шлях з будь-якого з них.

| Ключ | Типово | Development | Змінна середовища |
|---|---|---|---|
| `EnvironmentName` | Production | Development | — (профіль: `CROSSAPP_ENVIRONMENT`) |
| `Logging:MinimumLevel` | Warning | Debug | `CROSSAPP_Logging__MinimumLevel` |
| `Storage:Root` | LocalAppData | AppBase | `CROSSAPP_Storage__Root` |
| `Storage:DataPath` | data | data | `CROSSAPP_Storage__DataPath` або `CROSSAPP_DATA_PATH` |
| `Storage:FileName` | orders.json | orders.json | `CROSSAPP_Storage__FileName` |
| `Orders:Currency` | UAH | UAH | `CROSSAPP_Orders__Currency` |
| `Integration:ApiKey` | — | user-secrets | `CROSSAPP_Integration__ApiKey` |

| Профіль | Лог | Дані |
|---|---|---|
| Development | Debug | `<каталог збірки>/data/orders.json` |
| Production | Warning | `<LocalApplicationData>/CrossApp/data/orders.json` |

### Приклади змінних

bash / zsh (лише для однієї команди):
```
CROSSAPP_DATA_PATH=/tmp/crossapp-data dotnet run --project src/Cli -- export
CROSSAPP_ENVIRONMENT=Production dotnet run --project src/Cli -- config
CROSSAPP_Integration__ApiKey=from-env dotnet run --project src/Cli -- config
```

PowerShell (до кінця сесії терміналу):
```
$env:CROSSAPP_DATA_PATH = "C:\Users\st\data"
$env:CROSSAPP_ENVIRONMENT = "Production"
$env:CROSSAPP_Integration__ApiKey = "from-env"
dotnet run --project src/Cli -- config
Remove-Item Env:CROSSAPP_DATA_PATH
```

У назві змінної подвійне підкреслення замінює двокрапку: `Storage:DataPath` → `CROSSAPP_Storage__DataPath`.

### Секрет

`Integration:ApiKey` не зберігається в репозиторії. У `Cli.csproj` є лише `UserSecretsId`.
Значення задається так:
```
dotnet user-secrets set "Integration:ApiKey" "local-dev-key" --project src/Cli
```
і лежить у `~/.microsoft/usersecrets/<UserSecretsId>/secrets.json`
(Windows: `%APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json`).
Програма друкує лише «присутній, довжина N».

### JSON

Файл даних і експорт: масив замовлень з вкладеним масивом `lines`
(`productId`, `productName`, `price`, `quantity`), ключі в camelCase,
кирилиця без `\uXXXX`. Запис атомарний: `orders.json.tmp` → `File.Move`.
Експортований файл імпортується назад командою `import`.

## HTTP API (lab10)

Запуск: `dotnet run --project src/Api` → http://localhost:5080
(порт зафіксовано в `src/Api/Properties/launchSettings.json`; або `--urls http://localhost:5080`).
Документація лише в Development: Scalar — http://localhost:5080/scalar/v1, OpenAPI — /openapi/v1.json.
Готовий сценарій запитів: `src/Api/Api.http`.

| Метод | Шлях | Тіло | Відповіді |
|---|---|---|---|
| GET | /api/orders?page=1&pageSize=20&search=... | — | 200 `{items,total,page,pageSize}`, 400 |
| GET | /api/orders/{id} | — | 200, 404 |
| POST | /api/orders | SaveOrderRequest | 201 + Location, 400, 409 |
| PUT | /api/orders/{id} | SaveOrderRequest | 200, 400, 404, 409 |
| DELETE | /api/orders/{id} | — | 204, 404 |
| GET | /api/orders/{id}/total | — | 200 `{id,lines,total,currency}`, 404 |
| POST | /api/orders/{id}/confirm | — | 200, 404, 409 |

Приклади:
```
curl -i -X POST http://localhost:5080/api/orders -H "Content-Type: application/json" \
  -d '{"customerId":"C-010","lines":[{"productId":"P-002","productName":"Миша бездротова","price":649.50,"quantity":2}]}'
curl -i http://localhost:5080/api/orders/ORD-XXXXXXXX
curl -i http://localhost:5080/api/orders/ORD-XXXXXXXX/total
curl -i -X DELETE http://localhost:5080/api/orders/ORD-XXXXXXXX
curl -i "http://localhost:5080/api/orders?page=1&pageSize=5&search=ноутбук"
```

Помилки — ProblemDetails (RFC 9457): 400 з `errors` по полях (FluentValidation),
404 без тіла-деталей, 409 для порушення правил домену (DomainException), 500 без stack trace.

## База даних (lab11)

Api зберігає замовлення в SQLite через EF Core (проєкт `src/Infrastructure`). Core від EF Core не залежить:
Core ← Infrastructure ← Api. Таблиці: `Orders` 1:N `OrderLines` (каскадне видалення), сума — з рядків.

Рядок підключення — `ConnectionStrings:AppDb` у `src/Api/appsettings.json`, за замовчуванням
`Data Source=data/app.db`. Відносний шлях рахується від кореня рішення, файл — `data/app.db`
(у `.gitignore`). Перевизначити: `ConnectionStrings__AppDb="Data Source=/tmp/other.db" dotnet run --project src/Api`.

Інструмент: `dotnet tool install --global dotnet-ef --version "10.*"`.

```
dotnet ef migrations add <Назва> --project src/Infrastructure --startup-project src/Api
dotnet ef database update        --project src/Infrastructure --startup-project src/Api
dotnet ef migrations list        --project src/Infrastructure --startup-project src/Api
sqlite3 data/app.db ".tables"
```

Скинути БД: зупинити Api, `rm -f data/app.db data/app.db-shm data/app.db-wal`, потім `database update`
(або `dotnet ef database drop --force --project src/Infrastructure --startup-project src/Api`).
У Development Api на старті сам застосовує міграції і заповнює порожню базу 20 демо-замовленнями.
Міграції (`src/Infrastructure/Migrations`) — у git, файл бази — ні.

## Web-клієнт (lab12)

Blazor Web App, режим **Interactive Server** (`--all-interactive`, `prerender: false` в `App.razor`).
Razor-компоненти й увесь C#-код виконуються на сервері `src/Web`; браузер отримує лише зміни
інтерфейсу через SignalR. HttpClient до Api викликається з сервера Web (server-to-server).

Web посилається лише на `src/Contracts` (спільні DTO), не на Core чи Infrastructure, і не має рядка
підключення до БД. Єдине джерело даних і бізнес-правил — Api.

Запуск (спершу Api, потім Web):
```
dotnet run --project src/Api --urls http://localhost:5080   # термінал 1
dotnet run --project src/Web --urls http://localhost:5090   # термінал 2
```
Відкрити http://localhost:5090/orders. Порожня база без демо-даних: `SeedDemoData=false dotnet run --project src/Api ...`.

| Ключ | Де | За замовчуванням | Змінна середовища |
|---|---|---|---|
| `Api:BaseUrl` | src/Web/appsettings.json | http://localhost:5080 | `Api__BaseUrl` |
| `Cors:WebOrigin` | src/Api/appsettings.json | http://localhost:5090 | `Cors__WebOrigin` |
| `ConnectionStrings:AppDb` | src/Api/appsettings.json | Data Source=data/app.db | `ConnectionStrings__AppDb` |

| Сторінка | Маршрут UI | Виклик Api |
|---|---|---|
| Список, пошук, сортування, видалення | /orders | GET /api/orders?page&pageSize&search&sort, DELETE /api/orders/{id} |
| Нове замовлення | /orders/new | POST /api/orders |
| Редагування, підтвердження | /orders/{id} | GET, PUT /api/orders/{id}, POST /api/orders/{id}/confirm |

CORS потрібен браузерному клієнту з іншим origin (Blazor WebAssembly, JS). Режиму Interactive Server
він не стосується: до Api звертається сервер Web, а не браузер.

Спільний `src/Contracts`: плюс — Api і Web не можуть розійтися в назвах полів, зміна контракту
ламає збірку обох одразу; мінус — клієнт і сервер пов'язані версією, тож Api не можна змінити
незалежно від Web, а зовнішній клієнт (не .NET) цієї гарантії не отримує.

![Список замовлень](docs/orders-list.png)
