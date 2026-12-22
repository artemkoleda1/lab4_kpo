using BusinessObjects;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ServiceAction;

/// <summary>
/// Exports a <see cref="DailyRation"/> report to a formatted PDF document with Cyrillic support.
/// </summary>
public static class RationPdfExporter
{
    static RationPdfExporter()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public static void Export(DailyRation ration, string filePath)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(filePath));
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(x => x.FontSize(10.5f).FontColor(Colors.Grey.Darken4));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text("Дневной рацион питания")
                            .FontSize(20).SemiBold().FontColor(Colors.Blue.Darken3);

                        row.ConstantItem(130).AlignRight().AlignBottom()
                            .Text($"Дата: {ration.Date:dd.MM.yyyy}")
                            .FontSize(10).FontColor(Colors.Grey.Darken1);
                    });

                    col.Item().PaddingTop(6).LineHorizontal(1.5f).LineColor(Colors.Blue.Darken2);
                });

                page.Content().PaddingVertical(12).Column(col =>
                {
                    col.Spacing(14);

                    // Summary cards: User Data + Daily Nutrition Totals
                    col.Item().Row(row =>
                    {
                        row.Spacing(12);

                        row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten2)
                            .Background(Colors.Grey.Lighten5).Padding(10).Column(u =>
                            {
                                u.Spacing(3);
                                u.Item().Text("Данные пользователя").Bold().FontSize(11.5f).FontColor(Colors.Blue.Darken3);
                                u.Item().Text($"Вес: {ration.User.Weight:0.#} кг");
                                u.Item().Text($"Рост: {ration.User.Height:0.#} см");
                                u.Item().Text($"Возраст: {ration.User.Age} лет");
                                u.Item().Text($"Активность: {ration.User.Activity.ToDisplayName()}");
                                u.Item().PaddingTop(2).Text($"Суточная норма: {ration.User.DailyCaloriesRate:0} ккал")
                                    .Bold().FontColor(Colors.Green.Darken3);
                            });

                        row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten2)
                            .Background(Colors.Grey.Lighten5).Padding(10).Column(k =>
                            {
                                k.Spacing(3);
                                k.Item().Text("КБЖУ рациона").Bold().FontSize(11.5f).FontColor(Colors.Blue.Darken3);
                                k.Item().Text($"Белки: {ration.TotalProtein:0.##} г");
                                k.Item().Text($"Жиры: {ration.TotalFats:0.##} г");
                                k.Item().Text($"Углеводы: {ration.TotalCarbs:0.##} г");
                                k.Item().Text($"Общий вес: {ration.TotalGramms:0.#} г");
                                var kcalColor = ration.TotalCalories > ration.User.DailyCaloriesRate
                                    ? Colors.Red.Darken2
                                    : Colors.Blue.Darken3;
                                k.Item().PaddingTop(2).Text($"Калорийность рациона: {ration.TotalCalories:0.##} ккал")
                                    .Bold().FontColor(kcalColor);
                            });
                    });

                    // Meal sections
                    foreach (var meal in ration.MealTimes)
                    {
                        col.Item().Column(mealCol =>
                        {
                            mealCol.Spacing(4);
                            mealCol.Item().Row(r =>
                            {
                                r.RelativeItem().Text(meal.Name)
                                    .FontSize(13).SemiBold().FontColor(Colors.Blue.Darken2);
                                r.ConstantItem(160).AlignRight()
                                    .Text($"{meal.TotalCalories:0.##} ккал ({meal.TotalGramms:0.#} г)")
                                    .FontSize(10).SemiBold().FontColor(Colors.Grey.Darken2);
                            });

                            if (meal.Products.Count == 0)
                            {
                                mealCol.Item().PaddingLeft(8)
                                    .Text("Продукты не добавлены.")
                                    .Italic().FontColor(Colors.Grey.Medium);
                            }
                            else
                            {
                                mealCol.Item().Table(table =>
                                {
                                    table.ColumnsDefinition(columns =>
                                    {
                                        columns.RelativeColumn(4);
                                        columns.ConstantColumn(55);
                                        columns.ConstantColumn(55);
                                        columns.ConstantColumn(55);
                                        columns.ConstantColumn(60);
                                        columns.ConstantColumn(65);
                                    });

                                    static IContainer HeaderCell(IContainer c) =>
                                        c.Background(Colors.Blue.Lighten5)
                                         .BorderBottom(1).BorderColor(Colors.Blue.Lighten2)
                                         .PaddingVertical(4).PaddingHorizontal(5);

                                    static IContainer BodyCell(IContainer c) =>
                                        c.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten3)
                                         .PaddingVertical(3).PaddingHorizontal(5);

                                    table.Header(h =>
                                    {
                                        h.Cell().Element(HeaderCell).Text("Продукт").SemiBold();
                                        h.Cell().Element(HeaderCell).AlignRight().Text("Вес, г").SemiBold();
                                        h.Cell().Element(HeaderCell).AlignRight().Text("Белки").SemiBold();
                                        h.Cell().Element(HeaderCell).AlignRight().Text("Жиры").SemiBold();
                                        h.Cell().Element(HeaderCell).AlignRight().Text("Углев.").SemiBold();
                                        h.Cell().Element(HeaderCell).AlignRight().Text("Ккал").SemiBold();
                                    });

                                    foreach (var p in meal.Products)
                                    {
                                        table.Cell().Element(BodyCell).Text(p.Name);
                                        table.Cell().Element(BodyCell).AlignRight().Text($"{p.Gramms:0.#}");
                                        table.Cell().Element(BodyCell).AlignRight().Text($"{p.TotalProtein:0.##}");
                                        table.Cell().Element(BodyCell).AlignRight().Text($"{p.TotalFats:0.##}");
                                        table.Cell().Element(BodyCell).AlignRight().Text($"{p.TotalCarbs:0.##}");
                                        table.Cell().Element(BodyCell).AlignRight().Text($"{p.TotalCalories:0.##}");
                                    }
                                });
                            }
                        });
                    }

                    // Final Total bar
                    col.Item().PaddingTop(6).BorderTop(1.5f).BorderColor(Colors.Blue.Darken2)
                        .PaddingTop(8).Row(r =>
                        {
                            r.RelativeItem().Text("Итого (ккалорий):")
                                .FontSize(13).Bold();
                            r.ConstantItem(220).AlignRight()
                                .Text($"{ration.TotalCalories:0.##} / {ration.User.DailyCaloriesRate:0} ккал")
                                .FontSize(13).Bold().FontColor(
                                    ration.TotalCalories > ration.User.DailyCaloriesRate
                                        ? Colors.Red.Darken2
                                        : Colors.Green.Darken3);
                        });
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span("Daily Meal Planner (RationMaker) — страница ").FontSize(9).FontColor(Colors.Grey.Medium);
                    x.CurrentPageNumber().FontSize(9).FontColor(Colors.Grey.Medium);
                });
            });
        }).GeneratePdf(filePath);
    }
}
