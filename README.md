# FinanceTracker — система учёта личных финансов и семейного бюджета

Проект №2. Лёгкий финансовый трекер: доходы и расходы по счетам, переводы между счетами,
аналитика по категориям за месяц и экспорт выписки в `.csv`.

**Стек:** C# (.NET 8), ASP.NET Core Web API (Swagger), Entity Framework Core 8, SQLite, xUnit.

> Легенда заказчика: «Люди постоянно не понимают, куда уходит зарплата. Таблицы в Excel вести лень и неудобно.
> Нужен лёгкий финансовый трекер, который поможет фиксировать доходы и расходы по счетам и наглядно показывать структуру трат за месяц».

## Быстрый старт

```bash
dotnet restore
dotnet run --project src/FinanceTracker.Api
```

Откройте http://localhost:5080/swagger. При первом запуске файл `finance.db` создаётся сам,
миграции EF Core применяются автоматически, справочник категорий заполняется базовыми значениями.

Тесты: `dotnet test`


## Сценарий проверки через Swagger

1. `POST /api/users` — создать пользователя.
2. `POST /api/accounts` — создать два счёта (с начальным балансом).
3. `GET /api/categories` — посмотреть базовые категории (id 1–3 доходы, 4–9 расходы).
4. `POST /api/operations/deposit` — пополнение (категория дохода), `POST /api/operations/withdraw` — списание (категория расхода).
5. `POST /api/operations/transfer` — перевод между своими счетами.
6. `GET /api/operations?from=...&to=...&accountId=...` — история с фильтрами.
7. `GET /api/reports/monthly?year=2025&month=1` — аналитика за месяц.
8. `GET /api/export/operations?from=2025-01-01&to=2025-01-31` — скачать `.csv`.

## API

| Метод | URL | Назначение | Issue |
|---|---|---|---|
| POST | `/api/users` | создать пользователя | #20, #18 |
| GET | `/api/users` | список пользователей | |
| POST | `/api/accounts` | создать счёт с начальным балансом | #1, #21 |
| GET | `/api/accounts?userId=` | остатки по всем счетам | #3, #22 |
| GET | `/api/accounts/balances?firstName=&lastName=` | остатки по имени и фамилии | #23 |
| DELETE | `/api/accounts/{id}` | удалить счёт (без операций) | |
| GET | `/api/categories?type=` | справочник категорий | #4, #29 |
| POST/PUT/DELETE | `/api/categories[/{id}]` | добавить / изменить / удалить категорию | #5, #30, #37 |
| POST | `/api/operations/deposit` | пополнение, пересчёт баланса | #7, #26, #38 |
| POST | `/api/operations/withdraw` | списание, запрет ухода в минус | #8, #27, #39 |
| POST | `/api/operations/transfer` | атомарный перевод между своими счетами | #6, #28, #40 |
| GET | `/api/operations` | история + динамические фильтры + пагинация | #9, #11, #31, #32 |
| GET | `/api/reports/monthly` | доход, расход, разбивка по категориям (₽ и %) | #10, #12, #17, #33, #34 |
| GET | `/api/export/operations` | выписка за период в `.csv` | #25, #35, #36 |

Ошибки возвращаются в формате `application/problem+json` с понятным текстом
(400 — нарушение бизнес-правил, 404 — не найдено, 409 — конфликт, например удаление категории с операциями).

## Соответствие нефункциональным требованиям

| Требование | Реализация |
|---|---|
| Финансовая точность | везде `decimal` (`HasPrecision(18,2)`), суммирование отчёта — в `decimal`, не `double` |
| Бизнес-ограничения | сумма > 0 (не более 2 знаков после запятой); расход и перевод не могут увести баланс в минус |
| Автономность БД | `Database.Migrate()` при старте + миграция `InitialCreate` с набором базовых категорий |
| Обработка ошибок | `ExceptionHandlingMiddleware`; удаление категории/счёта с операциями → 409 с понятным сообщением |

## Структура

```
src/FinanceTracker.Api
  Controllers/      REST-контроллеры (тонкие)
  Services/         бизнес-логика
  Domain/           сущности, enum, сид категорий
  Data/             AppDbContext + Migrations
  Dtos/             запросы и ответы
  Infrastructure/   исключения, middleware, проверки сумм
tests/FinanceTracker.Tests   xUnit + SQLite in-memory
docs/SCRUM.md                бэклог, процесс, соответствие задач коду
```

## Модель данных

`User 1—N Account 1—N FinancialOperation N—1 Category (nullable)`.
Сумма операции всегда положительна, направление задаёт `Kind` (`Income`, `Expense`, `TransferOut`, `TransferIn`).
Две проводки одного перевода связаны общим `TransferId`; в аналитику переводы не попадают.

## Работа с миграциями

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add <Name> --project src/FinanceTracker.Api
```
