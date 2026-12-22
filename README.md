# Daily Meal Planner (`RationMaker`) — 4-слойная архитектура на C# (.NET 7 / macOS / VS Code)

Реализация всех 4 этапов проекта **Project07_LayeringApplication (Daily Meal Planner)**:

1. **Part 1 (Assignment #10) — Business Layer (`BusinessObjects/`)**
   - Базовый класс `BusinessObject` со встроенным движком бизнес-правил валидации (`BusinessRules`: `BusinessRule`, `ValidateRequired`, `ValidateLength`, `ValidateRange`).
   - Доменные классы: `UserProfile` (расчёт суточной нормы калорий `BMR * ARM`), `Product` (КБЖУ на 100 г и автоматический пересчёт по весу), `Category`, `MealTime`, `DailyRation`, `ActivityLevel`.

2. **Part 2 (Assignment #11) — Data Access Layer (`DataObjects/`)**
   - Единственный слой, работающий с источником данных (`Data/products.xml` и `Data/ration.xml`).
   - Классы и интерфейсы DAO: `Db`, `ICategoryDao` / `CategoryDao`, `IProductDao` / `ProductDao`, `IDailyRationDao` / `DailyRationDao`.

3. **Part 3 (Assignment #12) — Service Layer (`ServiceAction/`)**
   - Паттерны **Facade** и **Repository** (`IService`, `Service`).
   - Единая точка входа для Presentation Layer + экспорт отчёта в **PDF** (`RationPdfExporter` на базе QuestPDF с поддержкой кириллицы) и **XML**.

4. **Part 4 (Assignment #13) — Presentation Layer (`Presentation/`)**
   - Кроссплатформенный десктопный GUI на **Avalonia UI** (нативно работает на macOS Apple Silicon / Intel, Windows, Linux).
   - Ввод параметров пользователя (вес, рост, возраст, активность) и расчёт суточной нормы калорий.
   - Каталог продуктов по категориям с живым поиском, добавлением/удалением категорий и продуктов.
   - Дневной рацион по приёмам пищи (по умолчанию Завтрак, Обед, Ужин) с поддержкой **Drag & Drop**, добавлением/удалением приёмов пищи и продуктов.
   - Слайдер и поле ввода веса продукта с мгновенным пересчётом КБЖУ и прогресс-барами калорийности.
   - Сохранение рациона в **PDF** и **XML**, загрузка из **XML**.

## Запуск на macOS (VS Code / терминал)

Сборка всего решения:
```bash
dotnet build RationMaker.sln
```

Запуск GUI-приложения:
```bash
dotnet run --project Presentation/Presentation.csproj
```

Запуск автопроверки всех слоёв (бизнес-логика, XML DAO, сервис, экспорт PDF/XML):
```bash
dotnet run --project RationMaker.Verify/RationMaker.Verify.csproj
```

В VS Code также настроены `.vscode/launch.json` и `.vscode/tasks.json` — можно запускать напрямую через **F5** (при установленном расширении *C# Dev Kit* / *C#*).
