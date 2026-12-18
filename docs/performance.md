# Вимірювання запитів (ПР11)

Дані: 100 000 подій із `PerformanceDataSeeder`, тільки в Development:

```
dotnet run --project EventHub.Api -- --PerformanceSeed:Enabled=true --PerformanceSeed:EventCount=100000 --PerformanceSeed:BatchSize=2000
```

Після заповнення `ANALYZE "Events";`.

## Запит списку за датою

WHERE: `"Date" >= день AND "Date" < наступний день`, ORDER BY: `"Date", "Id"`, LIMIT: 20.
Індекс `IX_Events_Date_Id ("Date", "Id")`.

| Показник | До індексу | Після індексу |
|---|---|---|
| Сканування | Seq Scan | Index Scan using IX_Events_Date_Id |
| Rows Removed by Filter | 99 981 | немає |
| Окремий Sort | так | ні |
| Buffers | shared hit=2134 | shared hit=1 read=3 |
| Execution Time | 9.6 мс | 0.08 мс |

## Самостійне: список подій категорії

WHERE: `"CategoryId" = ?`, ORDER BY: `"Date", "Id"`, LIMIT: 20 OFFSET 2000 (сторінка 101).
Індекс `IX_Events_CategoryId_Date_Id ("CategoryId", "Date", "Id")`, він замінив індекс зовнішнього ключа `IX_Events_CategoryId`, бо `CategoryId` стоїть першим.

| Показник | До | Після |
|---|---|---|
| План | Bitmap Index Scan по IX_Events_CategoryId + Sort 10 000 рядків | Index Scan using IX_Events_Date_Id, Filter по CategoryId |
| Buffers | 2143 | 510 |
| Execution Time | 7.9 мс | 3.2 мс |

Планувальник обрав не новий індекс, а `(Date, Id)` з фільтром, бо в тестових даних категорії рівномірно перемішані за датами, і кожна десята подія підходить. Якщо тимчасово прибрати `IX_Events_Date_Id`, план використовує `IX_Events_CategoryId_Date_Id` без Filter і Sort (1.25 мс, 443 сторінки). На реальних даних, де категорії розподілені нерівномірно, складений індекс корисніший. Кількість індексів при цьому не збільшилась.
