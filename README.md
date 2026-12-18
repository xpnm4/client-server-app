# EventHub

Клієнт-серверний застосунок на ASP.NET Core (.NET 10) + PostgreSQL.

## Запуск

```
docker compose up -d
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=eventhub_dev;Username=postgres;Password=<пароль>" --project EventHub.Api
dotnet user-secrets set "Geocoding:ApiKey" "<ключ Geoapify>" --project EventHub.Api
dotnet user-secrets set "Jwt:Secret" "<випадковий ключ, мінімум 32 символи>" --project EventHub.Api
dotnet ef database update --project EventHub.Infrastructure --startup-project EventHub.Api
dotnet run --project EventHub.Api --launch-profile http
```

Swagger UI доступний тільки в Development: http://localhost:5294/swagger. Експорт контракту лежить у `docs/openapi.json`.

## Зміна RegistrationDto і старі клієнти

Якщо перейменувати поле `attendeeEmail` у `email` або змінити `status` з рядка на число, старий клієнт, який читає `attendeeEmail` і порівнює `status == "pending"`, зламається: поле стане `null`, а порівняння завжди буде хибним. Безпечніше спочатку додати нове поле поруч зі старим (наприклад, `email` разом з `attendeeEmail`), позначити старе як deprecated в описі, дати клієнтам час перейти, і тільки потім прибрати старе поле, вже в новій версії API (`v2`).

## Зовнішні API

**Геокодування (Geoapify).** При створенні або зміні адреси події сервер отримує її координати. Ключ API зберігається тільки в user secrets (команда вище), у Git його немає. Безкоштовний ключ можна отримати на geoapify.com. Якщо сервіс недоступний або адресу не знайдено, подія все одно створюється, а `latitude` і `longitude` дорівнюють null.

**Прогноз погоди (Open-Meteo), самостійне завдання.** `GET /events/{id}/weather` повертає прогноз на день події.
- Операція: денний прогноз (макс./мін. температура, імовірність опадів) для координат і дати.
- Потрібні дані: координати події та дата.
- Без відповіді бізнес-операції не ламаються, це лише додаткова інформація. Тимчасова відмова дає 503.
- Timeout 5 секунд, ключ не потрібен.
- Кеш 30 хвилин для успішної відповіді і для «прогнозу ще немає».
- Негативний результат (404): у події немає координат або дата поза межами прогнозу (Open-Meteo повертає 400). Тимчасова помилка (503): timeout, 5xx, невалідний JSON.

Перший адміністратор призначається окремим запуском для вже зареєстрованого акаунта:

```
dotnet run --project EventHub.Api -- --GrantAdmin admin@example.com
```
