# CrossApp
Наскрізний проєкт з крос-платформного програмування.

Предметна область: Замовлення. Сутності: Customer, Product, Order, OrderLine.

Призначення: оформлення замовлень і підрахунок сум.

## Архітектура

```text
Core           -> не залежить від інших проєктів
Contracts      -> не залежить від інших проєктів
Infrastructure -> Core
Api            -> Core, Infrastructure, Contracts
Cli            -> Core
Web            -> Contracts; взаємодія з Api через HTTP
Core.Tests     -> Core
Api.Tests      -> Api
```

Core містить доменні сутності, бізнес-правила та інтерфейси сховищ.
Infrastructure містить EF Core, AppDbContext, міграції та реалізацію EfOrderStore.
Api містить HTTP-ендпоінти, мапінг DTO, валідацію, обробку помилок та DI.
Contracts містить спільні DTO для Api та Web.
Cli є консольним клієнтом, а Web — браузерним клієнтом.

Інверсія залежностей реалізована через IOrderStore у Core
та EfOrderStore в Infrastructure. Конкретна реалізація
реєструється через DI у Program.cs проєкту Api.

Core не залежить від EF Core, ASP.NET Core та Blazor.
Підрахунок суми замовлення виконується в Core,
а Web отримує готову суму через HTTP API.

## Запуск
Збірка solution:
```bash
dotnet build 
```
Запуск консольного застосунку:
```bash
dotnet run --project src/Cli
```
Запуск із виведенням інформації у форматі JSON
```bash
dotnet run --project src/Cli -- --json
```
Збірка бібліотеки Core:
```bash
dotnet build src/Core/Core.csproj
```
Запуск self-contained версії з каталогу publish:
```bash
cd src/Cli/bin/Release/net10.0/osx-arm64/publish/
./Cli
```
Запуск із CSV-файлом:
```bash
dotnet run --project src/Cli -- data/sample.csv
```
Запуск із JSON-файлом:
```bash
dotnet run --project src/Cli -- data/sample.json
```
Запуск змішаного CSV:
```bash
dotnet run --project src/Cli -- data/mixed.csv
```
Перевірка неіснуючого файлу:
```bash
dotnet run --project src/Cli -- data/not-found.csv
```
## Publish
### Framework-dependent
```bash
dotnet publish src/Cli -c Release -r osx-arm64 --self-contained false
```

У цьому режимі .NET runtime не входить до публікації, тому на комп'ютері повинен бути встановлений сумісний runtime.

Розмір publish: 172K.

### Self-contained
```bash
dotnet publish src/Cli -c Release -r osx-arm64 --self-contained true
```

У цьому режимі .NET runtime входить до публікації, тому окремо встановлювати .NET на комп'ютері не потрібно.

Розмір publish: 83M.

## Середовище
.NET SDK 10.0.400

 Unix 15.6.1
 
 Архітектура: ARM64

 RID: osx-arm64
 
 .NET runtime: 10.0.11



### Порівняння self-contained публікацій
RID

osx-arm64 = 76 MB 

linux-x64 = 71 MB 

Публікація для linux-x64 на 5 MB меншою за публікацію для osx-arm64.

### Порівняння publish
| RID | Режим | Розмір publish | Чи потрібен встановлений runtime |
|---|---|---:|---|
| osx-arm64 | framework-dependent | 172K | так (.NET 10) |
| osx-arm64 | self-contained | 83M | ні |

Self-contained версія є набагато більшою, оскільки, окрім програми, містить ще й .NET runtime.

## Multi-targeting

Бібліотека Core збирається для двох цільових платформ:

```xml
<TargetFrameworks>net8.0;net10.0</TargetFrameworks>
```

Перевірка збірки:
```bash
dotnet build src/Core/Core.csproj
```
У результаті створюються збірки для net8.0 та net10.0.

### SingleFile

Публікація одним виконуваним файлом:

```bash
dotnet publish src/Cli -c Release -r osx-arm64 --self-contained true -p:PublishSingleFile=true -o ./publish-single
```
У каталозі publish створюється 3 файли, основний виконуваний файл Cli має розмір 76 MB.
Запуск:
```bash
./publish-single/Cli
```

### PublishTrimmed
Публікація з trimming:
```bash
dotnet publish src/Cli -c Release -r osx-arm64 --self-contained true -p:PublishTrimmed=true -o ./publish-trimmed
```
Розмір каталогу publish-trimmed становить 20 MB.
Під час збірки отримано 2 попередження IL2026, пов'язані з використанням:

JsonSerializer.Serialize(report, jsonOptions)

Попередження повідомляють, що під час trimming JSON-серіалізація може використовувати типи, які не вдається визначити під час аналізу.
Trimming може видаляти код, який система вважає невикористовуваним. Це може створити проблеми для коду, який використовує reflection або динамічне визначення типів.

Trimmed-версія успішно запускається:
```bash
./publish-trimmed/Cli
```

### Conditional compilation
Для перевірки різних цільових версій використовувалися команди:
```bash
dotnet run --project src/Cli -f net8.0
```
Результат:

Примітка збірки : збірка під net8.0

Для .NET 10:
```bash
dotnet run --project src/Cli -f net10.0
```
Результат:

Примітка збірки : збірка під net10.0

## Інваріанти

-Ідентифікатор замовлення не може бути порожнім.
-Ідентифікатор клієнта не може бути порожнім.
-Ідентифікатор товару та його назва не можуть бути порожніми.
-Кількість товару в рядку замовлення повинна бути більшою за 0.
-Ціна товару не може бути від'ємною.
-До підтвердженого замовлення не можна додавати нові рядки.
-Порожнє замовлення не можна підтвердити.

## Інтерфейс IOrderStore

Інтерфейс сховища:
- `IOrderStore`

Реалізації сховища:
- `InMemoryOrderStore` - зберігання даних у пам'яті;
- `FileOrderStore` - зберігання даних у файлі `data/orders.json`.

Сервіс:
- `OrderService`

`OrderService` залежить від інтерфейсу `IOrderStore`, а конкретна реалізація сховища вибирається в `Program.cs`.

Запуск зі сховищем у пам'яті:
```bash
dotnet run --project src/Cli/Cli.csproj
```

Запуск із файловим сховищем:
```bash
dotnet run --project src/Cli/Cli.csproj -- --file
```

Запуск із кешуванням:
```bash
dotnet run --project src/Cli/Cli.csproj -- --cache
```

Запуск із файловим сховищем та кешуванням:
```bash
dotnet run --project src/Cli/Cli.csproj -- --file --cache
```

## Доменні події

У `OrderService` реалізовано подію `Changed`, яка виникає після успішної зміни стану замовлення.

Типи подій:
- `OrderCreated` — створення замовлення;
- `LineAdded` — додавання товару;
- `OrderConfirmed` — підтвердження замовлення.

У `Cli` реалізовано два підписники. Перший виводить інформацію про подію в консоль і записує її у файл `logs/app.log`. Другий підписник реалізований лямбда-виразом і підраховує кількість подій. Також реалізовано відписку від події через `-=`.
Якщо операція завершується помилкою, подія не виникає. Для пошуку використовується метод `FindAll(Func<Order, bool> predicate)`.

Файл журналу створюється під час запуску програми в каталозі:
```text
src/Cli/bin/Debug/net10.0/logs/app.log
```

### Лабораторна робота №7 - відкладене виконання LINQ

У LINQ запит із `Where` виконується не в момент його створення, а під час фактичного перебору результатів, наприклад при виклику `Count()`. У демонстрації після створення запиту до вихідної колекції було додано ще одне замовлення, яке відповідало умові `Total < 1000`. Тому перший виклик `Count()` повернув 1, а другий - 2, оскільки запит був виконаний повторно вже для зміненої колекції. Після виклику `ToList()` результат був матеріалізований у окремий знімок, тому подальше очищення вихідної колекції не змінило кількість елементів у `snapshot`.

Для виведення топ-5 клієнтів за загальною сумою замовлень:
```bash
dotnet run --project src/Cli -- report-top
```

Для виведення замовлень, сума яких перевищує 5000:
```bash
dotnet run --project src/Cli -- report-expensive
```

Для групування замовлень за статусом:
```bash
dotnet run --project src/Cli -- report-groups
```

Для виведення загальної статистики замовлень (кількість, загальна сума, середній чек і максимальне замовлення):
```bash
dotnet run --project src/Cli -- report-sum
```

Додаткове №1 - GroupJoin двох колекцій
```bash
dotnet run --project src/Cli -- report-products
```

Додаткове №2 - власний метод-розширення TopBy<T> у двох звітах
```bash
dotnet run --project src/Cli -- report-top-products
```

Додаткове №3 - LINQ у query syntax (from ... group ... into ...)
```bash
dotnet run --project src/Cli -- report-query
```

Додаткове №4 - Stopwatch, 100 000 записів, ToList() vs без проміжного ToList()
```bash
dotnet run --project src/Cli -- report-performance
```

### Додаткове завдання №3 — синтаксис запитів LINQ

Для звіту з групування замовлень за статусом було реалізовано два варіанти LINQ: методний синтаксис та синтаксис запитів.

У методному синтаксисі використовуються послідовні виклики `GroupBy`, `Select`, `OrderByDescending` і `ThenBy`. Такий варіант є компактним і зручним для побудови ланцюжка операцій.

У синтаксисі запитів використовуються конструкції `from`, `group`, `into`, `let`, `orderby` і `select`. Для звіту з групуванням цей варіант є більш наочним, оскільки структура запиту читається послідовно: вибір джерела, створення груп, обчислення суми, сортування та формування результату.

Обидва варіанти формують однаковий результат. Для цього звіту синтаксис запитів є більш читабельним під час демонстрації операції `group ... into ...`, а методний синтаксис є коротшим і краще узгоджується з іншими LINQ-звітами проєкту.

### Додаткове завдання №4 — вимірювання продуктивності LINQ

Для порівняння продуктивності LINQ було згенеровано 100 000 тестових записів. Час виконання вимірювався за допомогою класу `Stopwatch`.

Було перевірено два варіанти одного звіту. У першому після операції `Where` використовувався проміжний виклик `ToList()`, після якого виконувалися групування, обчислення суми, сортування та вибір топ-5 результатів. У другому варіанті проміжний `ToList()` не використовувався, а матеріалізація результату виконувалася лише в кінці LINQ-ланцюжка.

У моєму запуску для 100 000 записів були отримані такі результати:
- з проміжним `ToList()` — 16,764 мс;
- без проміжного `ToList()` — 10,554 мс.

Обидва варіанти повернули однакові 5 результатів. Варіант без проміжного `ToList()` у цьому запуску виконався приблизно на 37 % швидше. Це пов'язано з тим, що проміжний `ToList()` створює додаткову колекцію в пам'яті та виконує матеріалізацію даних до завершення всього LINQ-ланцюжка. Фактичний час може дещо відрізнятися між запусками.

### Лабораторна робота №8. Асинхронність та модульне тестування

У роботі реалізовано асинхронний імпорт рядків замовлення з JSON-файлу, обробку бізнес-помилок через `DomainException`, скасування операції за допомогою `CancellationToken` та модульні тести xUnit.

### Команди запуску

**Збірка проєкту:**
```bash
dotnet build
```

**Запуск тестів:**
```bash
dotnet test
```

**Повторна перевірка тестів:**
```bash
dotnet test
```

**Запуск асинхронного імпорту:**
```bash
dotnet run --project src/Cli -- --file
```

**Перевірка скасування:** під час тривалого імпорту натиснути `Ctrl+C`. Очікуване повідомлення: `Імпорт скасовано.`


## Лабораторна робота №9. Конфігурація та Secrets

### Профілі конфігурації

Для налаштування програми я використала два файли:
- `appsettings.json` — основні налаштування програми.
- `appsettings.Development.json` — налаштування для розробки з рівнем логування `Debug`.

Профіль вибирається через `CROSSAPP_ENVIRONMENT`. Якщо змінну не задано, використовується `Development`.

### Основні ключі конфігурації

| Ключ | Призначення |
|---|---|
| `EnvironmentName` | Назва середовища |
| `Storage:DataPath` | Папка для збереження файлів |
| `Storage:FileName` | Назва JSON-файлу |
| `Logging:MinimumLevel` | Рівень логування |
| `Orders:Currency` | Валюта замовлень |
| `Integration:ApiKey` | Секретний API-ключ |

### Приклади змінних середовища

**Bash (macOS/Linux):**

```bash
export CROSSAPP_ENVIRONMENT=Development
export CROSSAPP_Storage__DataPath=custom-data
dotnet run --project src/Cli -- --lab9
```

**PowerShell (Windows):**

```powershell
$env:CROSSAPP_ENVIRONMENT = "Development"
$env:CROSSAPP_Storage__DataPath = "custom-data"
dotnet run --project src/Cli -- --lab9
```

Також можна використовувати змінну `CROSSAPP_DATA_PATH` для зміни папки з даними.

API-ключ я зберігаю через .NET User Secrets. Програма перевіряє лише його наявність, не виводячи значення в консоль.


## Лабораторна робота №10. Minimal API: CRUD, валідація, OpenAPI та Scalar

### Створення та запуск API

Для запуску API я використала фіксований порт `5080`:

```bash
dotnet run --project src/Api --urls http://localhost:5080
```

Перевірка роботи:

```bash
curl -i http://localhost:5080/health
```

Очікувана відповідь - `200 OK` із JSON `{"status":"ok"}`.

### Маршрути API

| Метод | Маршрут | Призначення |
|---|---|---|
| GET | `/api/v1/orders` | Отримання всіх замовлень |
| GET | `/api/v1/orders/{id}` | Отримання замовлення за ID |
| POST | `/api/v1/orders` | Створення замовлення |
| PUT | `/api/v1/orders/{id}` | Оновлення замовлення |
| DELETE | `/api/v1/orders/{id}` | Видалення замовлення |
| GET | `/api/v1/orders/{id}/total` | Обчислення суми замовлення |

Для вхідних даних використовується `SaveOrderRequest`, а для відповідей — `OrderDto`.

### Приклади curl

Отримання списку замовлень:

```bash
curl -i http://localhost:5080/api/v1/orders
```

Створення замовлення:

```bash
curl -i -X POST http://localhost:5080/api/v1/orders \
  -H "Content-Type: application/json" \
  -d '{
    "customer": "Polina",
    "createdAt": "2026-11-21T12:00:00Z",
    "lines": [
      {
        "productId": "P001",
        "name": "Laptop",
        "price": 25000,
        "quantity": 1
      }
    ]
  }'
```

Після створення сервер повертає `201 Created` та ID замовлення.

Для наступних запитів потрібно замінити `ORDER_ID` на отриманий ID:

```bash
# Отримання замовлення
curl -i http://localhost:5080/api/v1/orders/ORDER_ID

# Оновлення замовлення
curl -i -X PUT http://localhost:5080/api/v1/orders/ORDER_ID \
  -H "Content-Type: application/json" \
  -d '{
    "customer": "Polina Updated",
    "createdAt": "2026-11-21T13:00:00Z",
    "lines": [
      {
        "productId": "P001",
        "name": "Laptop",
        "price": 24000,
        "quantity": 1
      }
    ]
  }'

# Отримання загальної суми
curl -i http://localhost:5080/api/v1/orders/ORDER_ID/total

# Видалення замовлення
curl -i -X DELETE http://localhost:5080/api/v1/orders/ORDER_ID

# Перевірка після видалення — 404 Not Found
curl -i http://localhost:5080/api/v1/orders/ORDER_ID
```

### Валідація та обробка помилок
Приклад неправильного запиту:

```bash
curl -i -X POST http://localhost:5080/api/v1/orders \
  -H "Content-Type: application/json" \
  -d '{
    "customer": "",
    "createdAt": "2026-11-21T12:00:00Z",
    "lines": []
  }'
```

У разі помилки валідації API повертає `400 Bad Request` із переліком помилок у форматі `ValidationProblemDetails`.

Для обробки внутрішніх винятків використано `AddProblemDetails()` та `UseExceptionHandler()`. У режимі `Production` клієнт не отримує stack trace.

### Dependency Injection

Сховище зареєстроване через DI:

```csharp
builder.Services.AddSingleton<IOrderStore, InMemoryOrderStore>();
```

Маршрути отримують `IOrderStore` через параметри делегатів. Для зберігання даних використовується `ConcurrentDictionary`.

### OpenAPI та Scalar

Для документування API я використала OpenAPI та Scalar, які доступні лише в середовищі `Development`:

- OpenAPI: `http://localhost:5080/openapi/v1.json`
- Scalar: `http://localhost:5080/scalar/v1`

У середовищі `Production` обидва маршрути повертають `404 Not Found`.

### Перевірка

```bash
dotnet build
dotnet test
```

Для фіксації порту я використала параметр `--urls`, який задає адресу запуску API та порт `5080`.

Запуск API з кореневої папки `CrossApp`:

```bash
dotnet run --project src/Api --urls http://localhost:5080
```

Перевірка роботи API за допомогою `curl`:

```bash
curl -i http://localhost:5080/health
```

У результаті отримала відповідь `200 OK`:

```json
{
  "status": "ok"
}
```


## Лабораторна робота №11. EF Core + SQLite: міграції, зв'язок 1:N, заміна файлового сховища

### Налаштування підключення до БД

У файлі `src/Api/appsettings.json` додано ключ `ConnectionStrings:AppDb`:

```json
"ConnectionStrings": {
  "AppDb": "Data Source=data/app.db"
}
```

Шлях до бази даних формується відносно `ContentRootPath`. Файл БД знаходиться в `src/Api/data/app.db`.

### Створення та застосування міграцій

Встановлення EF Core CLI:

```bash
dotnet tool install --global dotnet-ef --version "10.*"
```

Створення міграції:

```bash
dotnet ef migrations add InitialCreate --project src/Infrastructure --startup-project src/Api
```

Застосування міграцій:

```bash
dotnet ef database update --project src/Infrastructure --startup-project src/Api
```

Перегляд міграцій:

```bash
dotnet ef migrations list --project src/Infrastructure --startup-project src/Api
```

Після клонування репозиторію достатньо застосувати наявні міграції.

### Скидання бази даних

Для скидання БД необхідно зупинити API через `Ctrl+C` та виконати:

```bash
rm -f src/Api/data/app.db src/Api/data/app.db-shm src/Api/data/app.db-wal

dotnet ef database update --project src/Infrastructure --startup-project src/Api
```
## Лабораторна робота 12 — Blazor-клієнт

Для створення браузерного інтерфейсу додано проєкт `src/Web`
на основі Blazor Web App (.NET 10) у режимі Interactive Server
із глобальною інтерактивністю.

У цьому режимі C#-код інтерактивних компонентів виконується
на сервері Web, а браузер отримує оновлення інтерфейсу
через з'єднання SignalR.

Взаємодія Web з Api здійснюється через HTTP-запити та JSON.
Web не має прямого доступу до SQLite та не залежить
від Infrastructure. Бізнес-логіка залишається на стороні
Api та Core.

### Запуск проєкту

Для роботи застосунку необхідно запустити два процеси
в окремих терміналах.

Термінал 1 — Api:

```bash
dotnet run --project src/Api --urls http://localhost:5080
```

Термінал 2 — Web:

```bash
dotnet run --project src/Web --urls http://localhost:5090
```

### Адреси застосунків

| Застосунок | Адреса |
|---|---|
| Api | http://localhost:5080 |
| Web | http://localhost:5090 |
| Список замовлень | http://localhost:5090/orders |
| Створення замовлення | http://localhost:5090/orders/new |
| Scalar | http://localhost:5080/scalar/v1 |

### Конфігурація

У файлі `src/Web/appsettings.json` задано базову адресу Api:

```json
"Api": {
  "BaseUrl": "http://localhost:5080"
}
```

Для виконання HTTP-запитів використовується типізований
`OrdersApiClient`, зареєстрований через `AddHttpClient<T>`.
Базова адреса отримується з конфігурації.

У файлі `src/Api/appsettings.json` задано дозволений
origin для CORS:

```json
"Cors": {
  "WebOrigin": "http://localhost:5090"
}
```

CORS необхідний для запитів із браузера до іншого origin,
зокрема у режимі WebAssembly. У режимі Interactive Server
HTTP-запити до Api виконуються на сервері Web, тому
браузерні обмеження CORS на них не поширюються.

### Реалізовані можливості

- Перегляд списку замовлень із датою, статусом та сумою.
- Створення та редагування замовлень.
- Динамічне додавання та видалення товарних рядків.
- Клієнтська валідація за допомогою DataAnnotations.
- Відображення серверних помилок валідації HTTP 400.
- Обробка HTTP 404 для неіснуючого замовлення.
- Обробка недоступності Api.
- Збереження даних у SQLite через Api.

### Скріншот списку замовлень

![Список замовлень у Blazor Web App](docs/screenshots/lab12-orders.png)

### Збірка та тестування

```bash
dotnet build
dotnet test
```
### Спільний проєкт Contracts

Для усунення дублювання DTO створено окрему бібліотеку
`src/Contracts`, яку використовують Api та Web.

Спільні контракти:
- `OrderDto` та `OrderLineDto`;
- `SaveOrderRequest` та `SaveOrderLineRequest`;
- `OrdersListResponse`;
- `OrderTotalResponse`.

Перетворення доменних моделей у DTO виконується
за допомогою OrderMapper на стороні Api.
Моделі форм та клієнтська валідація залишаються у Web,
а серверна валідація — в Api.

**Переваги:**
- усунення дублювання DTO;
- єдина структура HTTP-запитів і відповідей;
- зменшення ризику розбіжностей між Api та Web;
- спрощення підтримки коду.

**Недоліки:**
- посилення зв'язування Api та Web через спільну бібліотеку;
- необхідність узгодження змін і версій контрактів;
- зміна DTO може потребувати оновлення обох проєктів.

Contracts не залежить від Core та Infrastructure,
не містить бізнес-логіки та не працює з базою даних.
Взаємодія між Web та Api відбувається через HTTP.

### Скасування HTTP-запитів

На сторінках Orders та OrderEdit реалізовано скасування
HTTP-запитів за допомогою CancellationTokenSource.

При переході на іншу сторінку або запуску нового
завантаження попередній запит скасовується.
CancellationToken передається до OrdersApiClient
та використовується під час виконання HTTP-запитів.

Для скасування при видаленні компонента реалізовано
інтерфейс IDisposable. Ресурси CancellationTokenSource
звільняються після завершення запиту.

Навмисне скасування не відображається користувачеві
як помилка сервера або перевищення часу очікування.
Застарілі відповіді не перезаписують актуальні дані.

Для перевірки було тимчасово додано затримку 5 секунд
на стороні Api. При швидкому переході між сторінками
у терміналі Web отримано повідомлення:

- [Orders] Завантаження скасовано.
- [OrderEdit] Завантаження скасовано.

Після перевірки штучну затримку видалено.

## Лабораторна робота 13 — Версіонування API

Для підтримки сумісності HTTP-контрактів реалізовано версіонування маршрутів через URL. Усі маршрути для роботи із замовленнями використовують префікс `/api/v1/orders`.

### Маршрути API v1

| Метод | Маршрут | Призначення |
|---|---|---|
| GET | `/api/v1/orders` | Отримання списку замовлень |
| GET | `/api/v1/orders/{id}` | Отримання замовлення за ID |
| POST | `/api/v1/orders` | Створення замовлення |
| PUT | `/api/v1/orders/{id}` | Оновлення замовлення |
| DELETE | `/api/v1/orders/{id}` | Видалення замовлення |
| POST | `/api/v1/orders/{id}/confirm` | Підтвердження замовлення |
| GET | `/api/v1/orders/{id}/total` | Обчислення загальної суми замовлення |

Версіонування реалізовано за допомогою MapGroup у Minimal API без встановлення додаткових пакетів. Відповідно оновлено OrdersApiClient, інтеграційні тести, файл Api.http та заголовок Location при створенні замовлення.

Попередні неверсіоновані маршрути більше не підтримуються.

### Політика версіонування

При внесенні змін, які не порушують сумісність із наявними клієнтами, версія v1 залишатиметься актуальною.

У разі несумісних змін HTTP-контракту, наприклад видалення або перейменування обов'язкових полів DTO, буде створено нову версію API з префіксом `/api/v2/`.

Версія v1 продовжуватиме працювати зі старими контрактами протягом перехідного періоду. Для різних версій використовуватимуться окремі DTO та відповідні мапери, якщо структура контрактів відрізнятиметься.

Після переходу клієнтів на v2 версію v1 можна буде позначити як застарілу та згодом видалити після попереднього повідомлення клієнтів.

На поточному етапі реалізовано лише версію v1. Бізнес-логіка, структура бази даних та наявні DTO залишилися без змін.
