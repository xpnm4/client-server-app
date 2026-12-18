# EventHub

Клієнт-серверний застосунок на ASP.NET Core (.NET 10) + PostgreSQL.

## Запуск

```
docker compose up -d
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=eventhub_dev;Username=postgres;Password=<пароль>" --project EventHub.Api
dotnet ef database update --project EventHub.Infrastructure --startup-project EventHub.Api
dotnet run --project EventHub.Api --launch-profile http
```

Swagger UI доступний тільки в Development: http://localhost:5294/swagger. Експорт контракту лежить у `docs/openapi.json`.

## Зміна RegistrationDto і старі клієнти

Якщо перейменувати поле `attendeeEmail` у `email` або змінити `status` з рядка на число, старий клієнт, який читає `attendeeEmail` і порівнює `status == "pending"`, зламається: поле стане `null`, а порівняння завжди буде хибним. Безпечніше спочатку додати нове поле поруч зі старим (наприклад, `email` разом з `attendeeEmail`), позначити старе як deprecated в описі, дати клієнтам час перейти, і тільки потім прибрати старе поле, вже в новій версії API (`v2`).
