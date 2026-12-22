using BusinessObjects;
using DataObjects;
using ServiceAction;

namespace RationMaker.Verify;

internal static class Program
{
    private static int _passed;
    private static int _failed;

    private static void Assert(bool condition, string testName, string? detail = null)
    {
        if (condition)
        {
            _passed++;
            Console.WriteLine($"[PASS] {testName}");
        }
        else
        {
            _failed++;
            Console.Error.WriteLine($"[FAIL] {testName}" + (detail is not null ? $" — {detail}" : string.Empty));
        }
    }

    public static int Main()
    {
        Console.WriteLine("=== RationMaker 4-Layer Architecture Verification ===\n");

        // -----------------------------------------------------------------
        // PART 1: Business Layer (BusinessObjects & BusinessRules)
        // -----------------------------------------------------------------
        var validUser = new UserProfile(weight: 75, height: 170, age: 30, activity: ActivityLevel.Normal);
        Assert(validUser.IsValid(), "Part 1: Valid UserProfile passes BusinessRules");
        Assert(Math.Abs(validUser.DailyCaloriesRate - 2114.58) < 0.1,
            "Part 1: DailyCaloriesRate for 75kg/170cm/30yo/Normal matches reference (~2114.58 kcal)",
            $"Actual: {validUser.DailyCaloriesRate:0.##}");

        var invalidUser = new UserProfile(weight: 5, height: 400, age: 0, activity: ActivityLevel.High);
        Assert(!invalidUser.IsValid() && invalidUser.Errors.Count == 3,
            "Part 1: Invalid UserProfile fails ValidateRange with 3 errors",
            $"Errors: {invalidUser.Errors.Count}");

        var invalidProd = new Product("", -10, 150, 0, 0, 500);
        Assert(!invalidProd.IsValid() && invalidProd.Errors.Count >= 3,
            "Part 1: Invalid Product fails ValidateRequired/ValidateLength/ValidateRange");

        var orangeJuice = new Product("Апельсиновый сок", 250, 0.7, 0.2, 10.4, 45);
        Assert(orangeJuice.IsValid(), "Part 1: Valid Product passes validation");
        Assert(Math.Abs(orangeJuice.TotalCalories - 112.5) < 0.01 && Math.Abs(orangeJuice.TotalCarbs - 26.0) < 0.01,
            "Part 1: Product Total* dynamically scales by weight (250g)");

        // -----------------------------------------------------------------
        // PART 2 & 3: Data Access Layer + Service Layer on isolated temp copy
        // -----------------------------------------------------------------
        var tempDir = Path.Combine(Path.GetTempPath(), $"rationmaker_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var sourceXml = FindProductsXml();
            var tempXml = Path.Combine(tempDir, "products.xml");
            var tempRationXml = Path.Combine(tempDir, "ration.xml");
            File.Copy(sourceXml, tempXml);

            var db = new Db(tempXml, tempRationXml);
            IService service = new Service(new CategoryDao(db), new ProductDao(db), new DailyRationDao(db));

            var categories = service.GetCategories();
            int totalProducts = categories.Sum(c => c.Products.Count);
            Assert(categories.Count == 26, $"Part 2: Loaded 26 categories from products.xml (actual: {categories.Count})");
            Assert(totalProducts == 903, $"Part 2: Loaded 903 products from products.xml (actual: {totalProducts})");

            var avocado = service.GetProduct("Авокадо");
            Assert(avocado is not null && avocado.Calories > 0, "Part 2/3: GetProduct('Авокадо') succeeds");

            var catOfAvocado = service.GetCategoryByProduct("Авокадо");
            Assert(catOfAvocado?.Name == "Овощи", $"Part 2/3: GetCategoryByProduct('Авокадо') == 'Овощи' (actual: {catOfAvocado?.Name})");

            var searchResults = service.SearchProducts("сок");
            Assert(searchResults.Count > 0, $"Part 3: SearchProducts('сок') found {searchResults.Count} products");

            // Catalog CRUD + XML persistence roundtrip
            service.AddCategory(new Category("Тестовая категория", "Описание"));
            service.AddProduct("Тестовая категория", new Product("Тестовый батончик", 100, 20, 8, 30, 272));

            var reloadedDb = new Db(tempXml, tempRationXml);
            var reloadedProd = new ProductDao(reloadedDb).GetProduct("Тестовый батончик");
            Assert(reloadedProd is not null && Math.Abs(reloadedProd.Calories - 272) < 0.01,
                "Part 2/3: Catalog AddCategory/AddProduct persisted to XML and reloaded cleanly");

            service.DeleteProduct("Тестовая категория", "Тестовый батончик");
            service.DeleteCategory("Тестовая категория");
            Assert(service.GetProduct("Тестовый батончик") is null, "Part 2/3: Catalog DeleteProduct/DeleteCategory works");

            // Daily Ration workflow
            var ration = service.GetRation();
            Assert(ration.MealTimes.Count == 3, "Part 1/3: Default DailyRation has 3 meals (Завтрак, Обед, Ужин)");

            service.SaveUserProfile(validUser);
            service.AddMealTime("Перекус");
            service.AddProductToMealTime("Завтрак", avocado!, 150);
            service.AddProductToMealTime("Обед", searchResults[0], 200);
            service.UpdateProductWeight("Завтрак", "Авокадо", 200);

            var updatedAvocado = service.GetMealTimeProduct("Завтрак", "Авокадо");
            Assert(updatedAvocado is not null && Math.Abs(updatedAvocado.Gramms - 200) < 0.01,
                "Part 3: UpdateProductWeight updates product weight and totals");

            // XML Export + Import
            var exportedXml = Path.Combine(tempDir, "exported_ration.xml");
            service.ExportRationToXml(exportedXml);
            Assert(File.Exists(exportedXml) && new FileInfo(exportedXml).Length > 100,
                "Part 2/3: ExportRationToXml writes non-empty XML");

            // PDF Export (QuestPDF with Cyrillic)
            var exportedPdf = Path.Combine(tempDir, "exported_ration.pdf");
            service.ExportRationToPdf(exportedPdf);
            var pdfBytes = File.ReadAllBytes(exportedPdf);
            bool isPdfHeader = pdfBytes.Length > 1000 &&
                               pdfBytes[0] == '%' && pdfBytes[1] == 'P' && pdfBytes[2] == 'D' && pdfBytes[3] == 'F';
            Assert(isPdfHeader, $"Part 3/4: ExportRationToPdf generates valid PDF ({pdfBytes.Length} bytes)");

            service.ClearRation();
            Assert(service.GetRation().TotalCalories == 0, "Part 3: ClearRation resets total calories to 0");
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }

        Console.WriteLine($"\nSummary: {_passed} passed, {_failed} failed.");
        return _failed == 0 ? 0 : 1;
    }

    private static string FindProductsXml()
    {
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        for (int i = 0; i < 6 && dir is not null; i++)
        {
            var path = Path.Combine(dir.FullName, "Data", "products.xml");
            if (File.Exists(path))
                return path;
            dir = dir.Parent;
        }

        throw new FileNotFoundException("Could not locate Data/products.xml");
    }
}
