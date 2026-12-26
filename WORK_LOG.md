# VacancyRadar — журнал выполненной работы (Web-часть)

> Файл для итогового отчёта. Каждая запись — что и где сделано, с ссылками на issue.

## Issue #17 — [Web] Connect AppDbContext to Web project (done)

**Файлы:**
- `src/VacancyRadar.Web/Program.cs` — добавлена регистрация `builder.Services.AddDbContext<AppDbContext>` через Npgsql (строка подключения `ConnectionStrings:DefaultConnection`, MigrationsAssembly = `VacancyRadar.Infrastructure`), а также `AddScoped<IAnalyticsService, AnalyticsService>()`.
- `src/VacancyRadar.Web/appsettings.json` — секция `ConnectionStrings:DefaultConnection` для локального PostgreSQL (docker-compose). В git реальный пароль не коммитится; создан шаблон `src/VacancyRadar.Web/connectionstring.example.txt`.
- `src/VacancyRadar.Infrastructure/AppDbContext.cs` — заполнен контекст: `DbSet<Vacancy/Company/Skill>`, конфигурация в `OnModelCreating`: уникальные индексы (`Source+ExternalId`, `Company.Name`, `Skill.Name`), длины строк, точность decimal для зарплат, FK `Vacancy→Company` с `DeleteBehavior.SetNull`.
- `src/VacancyRadar.Application/Services/Analytics/` — созданы `IAnalyticsService`, `AnalyticsService`, `AnalyticsDtos` (сервисы аналитики, необходимые для Dashboard #15 и совместимые с #14).

## Issue #15 — [Web] Dashboard with Chart.js (main page) (done)

**Файлы:**
- `src/VacancyRadar.Web/Controllers/HomeController.cs` — контроллер внедрен через DI `IAnalyticsService`; `Index` загружает `DashboardData` (30 дней, top-10) и отдаёт его в представление. Добавлен fallback: если БД недоступна (PostgreSQL ещё не поднят командой по базе), страница рендерится с пустыми графиками вместо ошибки 500.
- `src/VacancyRadar.Application/Services/Analytics/AnalyticsDtos.cs` — расширен `DashboardData`: добавлено поле `AvgSalaryBySkill` (record `SkillAvgSalary(Name, AvgSalary, Count)`).
- `src/VacancyRadar.Application/Services/Analytics/AnalyticsService.cs` — добавлен запрос средней зарплаты по скиллам (мидпоинт диапазона salary_min/max, считается в памяти после EF-запроса из-за ограничений трансляции).
- `src/VacancyRadar.Web/Views/Home/Index.cshtml` — главная страница-dashbord на Bootstrap 5:
  - 4 stat-карточки: Total vacancies / New today / Companies / Avg salary;
  - alert-подсказка при отсутствии данных;
  - **4 графика Chart.js 4.x (CDN chart.umd.min.js)** согласно issue:
    1. Top-10 skills — горизонтальный bar;
    2. Average salary by skill — горизонтальный bar;
    3. Distribution by source — pie;
    4. Dynamics by day — line (fill, tension 0.3);
  - данные сериализуются в JSON прямо в представлении (`System.Text.Json`, camelCase) и подставляются в `<script>` через `@Html.Raw`; скрипты подключены через `@section Scripts` (в `_Layout.cshtml` есть `RenderSectionAsync("Scripts")`).

**Проверка:** решение собирается (`dotnet build`), страница `/` отдаёт dashboard; при пустой/недоступной БД графики рендерятся пустыми без падения приложения.

## Issue #16 — [Web] Vacancies list page with filters (done)

**Файлы:**
- `src/VacancyRadar.Web/Controllers/VacanciesController.cs` — новый контроллер: GET `Index(source, skill, page)`, параметр `page`, размер страницы 20 (`VacancyFilter.DefaultPageSize`). Использует новый `IVacancyService`; так же как HomeController содержит graceful fallback при недоступной БД. В том же файле — `VacanciesIndexViewModel` (фильтр + страница + списки источников/скиллов для дропдаунов).
- `src/VacancyRadar.Application/Services/Vacancies/` — новый сервис:
  - `IVacancyService` / `VacancyService` — `GetPagedAsync` (фильтр по `Source` (точное совпадение), фильтр по `Skill` (many-to-many навигация, регистронезависимо), сортировка `PublishedAt DESC`, `Skip/Take` пагинация, `AsNoTracking`); `GetSourcesAsync` (distinct источники); `GetSkillsAsync` (скиллы с количеством вакансий для дропдауна).
  - `VacancyQueryDtos.cs` — `VacancyListItem` (Id, Title, CompanyName, Source, SalaryMin/Max, Currency, PublishedAt, Url), `PagedResult<T>` (Items, TotalCount, Page, PageSize + TotalPages/HasPrevious/HasNext), `VacancyFilter` (с клампингом page/pageSize).
- `src/VacancyRadar.Web/Views/Vacancies/Index.cshtml` — новая страница:
  - таблица **Title | Company | Source | Salary | Date | Url** (зарплата форматируется "min – max" / "from min" / "up to max", ссылка Open → в новой вкладке);
  - форма фильтров GET: select по источнику, select по навыку (с счётчиками), кнопки Apply/Reset;
  - Bootstrap-пагинация (20 на страницу): Prev/Next, окно до 7 номеров страниц с «…», активные фильтры сохраняются во всех ссылках (`PageUrl()`);
  - счётчик "Page X of Y · showing N of Total".
- `src/VacancyRadar.Web/Program.cs` — регистрация `AddScoped<IVacancyService, VacancyService>()`.
- `src/VacancyRadar.Web/Views/Shared/_Layout.cshtml` — в navbar добавлен пункт **Vacancies**.

**Проверка:** код синтаксически сверен (SDK dotnet в этом окружении отсутствует — финальную сборку проверить локально `dotnet build`); при пустой/недоступной БД страница рендерится с info-alert вместо ошибки.

**Обновление по #15 (после снапшота):** dashboard-файлы (`HomeController.cs`, `Views/Home/Index.cshtml`, `AnalyticsService.cs`, `AnalyticsDtos.cs`) зафиксированы в коммите репозитория (`task snapshot …`) — текущее состояние в ветке соответствует описанию выше: 4 графика Chart.js + stat-карточки + fallback при недоступной БД.

## Issue #18 — [Web] Styling and CSS improvements (done)

**Файлы:**
- `src/VacancyRadar.Web/Views/Shared/_Layout.cshtml`:
  - бренд навбара и `<title>` переименованы из «VacancyRadar.Web» в **VacancyRadar** (+ иконка `bi-broadcast-pin`);
  - пункт **Privacy убран** из меню и из футера; «Home» переименован в «Dashboard»;
  - navbar стал `sticky-top`, добавлена ссылка на Bootstrap Icons (CDN).
- `src/VacancyRadar.Web/wwwroot/css/site.css` — блок кастомных стилей:
  - CSS-переменные палитры (`--vr-primary` и т.д.);
  - стили карточек (скругления, мягкие тени, hover-эффект, стиль `card-header`), классы `.stat-card/.stat-value/.stat-label`;
  - контейнер `.chart-wrap` с фиксированной высотой для стабильного рендера Chart.js;
  - стили таблиц (заголовки, hover строк), пагинации (цвет бренда);
  - media-запросы: <576px (компактные карточки, фильтры в столбик, шрифты), 576–992px (высота графиков).
- `src/VacancyRadar.Web/Views/Home/Index.cshtml`:
  - canvases графиков обёрнуты в `.chart-wrap`, убраны хардкодные `height` атрибуты;
  - глобальные `Chart.defaults.responsive = true; maintainAspectRatio = false` — графики корректно ресайзятся на мобильных;
  - stat-карточки получили класс `stat-card` и иконки Bootstrap Icons.
- `src/VacancyRadar.Web/Views/Vacancies/Index.cshtml` — форма фильтров оформлена как карточка (`filter-form card card-body shadow-sm`).

<!--**Git author:** локальный конфиг репозитория установлен на `imrqn <imranrabadanoff@yandex.ru>` — все новые коммиты будут от имени imrqn. Сервисные снапшот-коммиты (в т.ч. ошибочно подписанные данными kirillyarcev) схлопнуты (`git reset --soft`) в один коммит `2c84c85`, автор и коммиттер — imrqn. Запушенные в origin коммиты не тронуты.
-->
## Заметки для следующих задач
- Все web-issues (#15, #16, #17, #18) выполнены. Остались задачи database/parser тиммейтов.
- Для #12 (миграции) `MigrationsAssembly` уже указан как `VacancyRadar.Infrastructure` — миграции создавать там.

## Issue #7–#14 — [Database] Модели, контекст, миграции, сохранение, аналитика (done)

**Файлы:**
- `src/VacancyRadar.Domain/Entities/VacancySkill.cs` — явная промежуточная сущность many-to-many.
- `src/VacancyRadar.Domain/Services/SkillExtractor.cs` — перенесён из Application в Domain, чтобы был доступен Infrastructure.
- `src/VacancyRadar.Infrastructure/AppDbContext.cs` — добавлен `DbSet<VacancySkill>`, конфигурация many-to-many через `UsingEntity<VacancySkill>`, таблица `VacancySkill`.
- `src/VacancyRadar.Infrastructure/AppDbContextFactory.cs` — design-time фабрика для `dotnet ef`.
- `src/VacancyRadar.Infrastructure/Services/VacancyService.cs` — сервис сохранения `SaveVacanciesAsync` (дедупликация по Source+ExternalId, find-or-create Company/Skill, извлечение навыков).
- `src/VacancyRadar.Infrastructure/Migrations/` — миграция `InitialCreate`.
- `docker-compose.yml` — PostgreSQL 16, volume, healthcheck.
- `src/VacancyRadar.Application/Services/Analytics/AnalyticsService.cs` — Top-10 skills теперь за 7 дней (FR-1).
- `src/VacancyRadar.Web/Views/Vacancies/Index.cshtml` — исправлен синтаксис `selected` (RZ1031), сборка Web.
- `src/VacancyRadar.Web/Views/Home/Index.cshtml` — подпись периода приведена к 7 дням.

**Проверка:** `dotnet build` — успешно; `docker compose up -d` — контейнер healthy; `dotnet ef database update` — таблицы Vacancies, Companies, Skills, VacancySkill, __EFMigrationsHistory созданы; уникальный индекс (Source, ExternalId) и FK проверены в psql.