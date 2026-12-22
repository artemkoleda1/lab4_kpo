using System.Globalization;
using System.Xml.Linq;
using BusinessObjects;

namespace DataObjects;

/// <summary>
/// Central XML data source manager for the Data Access Layer.
/// Handles reading/writing the product catalog (products.xml) and daily ration data.
/// </summary>
public sealed class Db
{
    private static readonly Lazy<Db> _instance = new(() => new Db());
    private static readonly CultureInfo RuCulture = CultureInfo.GetCultureInfo("ru-RU");

    private readonly object _syncRoot = new();
    private List<Category> _categories = new();
    private DailyRation _dailyRation = new();

    public static Db Instance => _instance.Value;

    public string CatalogFilePath { get; private set; }
    public string RationFilePath { get; private set; }

    public Db(string? catalogPath = null, string? rationPath = null)
    {
        CatalogFilePath = ResolveCatalogPath(catalogPath);
        RationFilePath = rationPath ?? Path.Combine(
            Path.GetDirectoryName(CatalogFilePath) ?? Directory.GetCurrentDirectory(),
            "ration.xml");

        LoadCatalog();
        LoadSavedRation();
    }

    internal object SyncRoot => _syncRoot;
    internal List<Category> Categories => _categories;
    internal DailyRation CurrentRation => _dailyRation;

    private static string ResolveCatalogPath(string? explicitPath)
    {
        if (!string.IsNullOrWhiteSpace(explicitPath))
            return Path.GetFullPath(explicitPath);

        // Prefer workspace/project Data/products.xml when running via dotnet run so edits persist
        var searchRoots = new[]
        {
            Directory.GetCurrentDirectory(),
            AppContext.BaseDirectory
        };

        foreach (var root in searchRoots)
        {
            var dir = new DirectoryInfo(root);
            for (int depth = 0; depth < 6 && dir is not null; depth++)
            {
                var candidateData = Path.Combine(dir.FullName, "Data", "products.xml");
                if (File.Exists(candidateData))
                    return candidateData;

                var candidateDirect = Path.Combine(dir.FullName, "products.xml");
                if (File.Exists(candidateDirect))
                    return candidateDirect;

                dir = dir.Parent;
            }
        }

        // Default fallback location (creates Data directory if needed)
        var fallback = Path.Combine(Directory.GetCurrentDirectory(), "Data", "products.xml");
        Directory.CreateDirectory(Path.GetDirectoryName(fallback)!);
        return fallback;
    }

    public void LoadCatalog()
    {
        lock (_syncRoot)
        {
            _categories = new List<Category>();
            if (!File.Exists(CatalogFilePath))
                return;

            var doc = XDocument.Load(CatalogFilePath);
            var root = doc.Root;
            if (root is null)
                return;

            foreach (var catEl in root.Elements("Category"))
            {
                var name = (catEl.Attribute("name")?.Value ?? string.Empty).Trim();
                var description = (catEl.Attribute("description")?.Value ?? string.Empty).Trim();
                if (string.IsNullOrEmpty(name))
                    continue;

                var category = new Category(name, description);
                foreach (var prodEl in catEl.Elements("Product"))
                {
                    var prodName = (prodEl.Element("Name")?.Value ?? string.Empty).Trim();
                    if (string.IsNullOrEmpty(prodName))
                        continue;

                    var product = new Product(
                        name: prodName,
                        gramms: ParseDouble(prodEl.Element("Gramms")?.Value, 100),
                        protein: ParseDouble(prodEl.Element("Protein")?.Value, 0),
                        fats: ParseDouble(prodEl.Element("Fats")?.Value, 0),
                        carbs: ParseDouble(prodEl.Element("Carbs")?.Value, 0),
                        calories: ParseDouble(prodEl.Element("Calories")?.Value, 0));

                    category.Products.Add(product);
                }

                _categories.Add(category);
            }
        }
    }

    public void SaveCatalog()
    {
        lock (_syncRoot)
        {
            var dir = Path.GetDirectoryName(CatalogFilePath);
            if (!string.IsNullOrWhiteSpace(dir))
                Directory.CreateDirectory(dir);

            var root = new XElement("Db",
                _categories.Select(c =>
                    new XElement("Category",
                        new XAttribute("name", c.Name),
                        new XAttribute("description", c.Description ?? string.Empty),
                        c.Products.Select(p =>
                            new XElement("Product",
                                new XElement("Name", p.Name),
                                new XElement("Gramms", FormatNumber(p.Gramms, decimals: false)),
                                new XElement("Protein", FormatNumber(p.Protein, decimals: true)),
                                new XElement("Fats", FormatNumber(p.Fats, decimals: true)),
                                new XElement("Carbs", FormatNumber(p.Carbs, decimals: true)),
                                new XElement("Calories", FormatNumber(p.Calories, decimals: false)))))));

            var doc = new XDocument(new XDeclaration("1.0", "UTF-8", null), root);
            doc.Save(CatalogFilePath);
        }
    }

    public void LoadSavedRation()
    {
        lock (_syncRoot)
        {
            if (File.Exists(RationFilePath))
            {
                try
                {
                    _dailyRation = ReadRationXml(RationFilePath);
                    return;
                }
                catch
                {
                    // Fallback to fresh ration if saved XML is corrupted
                }
            }

            _dailyRation = new DailyRation(includeDefaultMeals: true);
        }
    }

    public void SaveCurrentRation()
    {
        lock (_syncRoot)
        {
            WriteRationXml(_dailyRation, RationFilePath);
        }
    }

    public void WriteRationXml(DailyRation ration, string filePath)
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(filePath));
        if (!string.IsNullOrWhiteSpace(dir))
            Directory.CreateDirectory(dir);

        var root = new XElement("DailyRation",
            new XAttribute("date", ration.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
            new XElement("UserProfile",
                new XElement("Weight", ration.User.Weight.ToString("0.##", CultureInfo.InvariantCulture)),
                new XElement("Height", ration.User.Height.ToString("0.##", CultureInfo.InvariantCulture)),
                new XElement("Age", ration.User.Age.ToString(CultureInfo.InvariantCulture)),
                new XElement("Activity", ration.User.Activity.ToString()),
                new XElement("DailyCaloriesRate", ration.User.DailyCaloriesRate.ToString("0.##", CultureInfo.InvariantCulture))),
            new XElement("Totals",
                new XElement("Gramms", ration.TotalGramms.ToString("0.##", CultureInfo.InvariantCulture)),
                new XElement("Protein", ration.TotalProtein.ToString("0.##", CultureInfo.InvariantCulture)),
                new XElement("Fats", ration.TotalFats.ToString("0.##", CultureInfo.InvariantCulture)),
                new XElement("Carbs", ration.TotalCarbs.ToString("0.##", CultureInfo.InvariantCulture)),
                new XElement("Calories", ration.TotalCalories.ToString("0.##", CultureInfo.InvariantCulture))),
            new XElement("MealTimes",
                ration.MealTimes.Select(m =>
                    new XElement("MealTime",
                        new XAttribute("name", m.Name),
                        new XAttribute("calories", m.TotalCalories.ToString("0.##", CultureInfo.InvariantCulture)),
                        m.Products.Select(p =>
                            new XElement("Product",
                                new XElement("Name", p.Name),
                                new XElement("Gramms", p.Gramms.ToString("0.##", CultureInfo.InvariantCulture)),
                                new XElement("Protein", p.Protein.ToString("0.##", CultureInfo.InvariantCulture)),
                                new XElement("Fats", p.Fats.ToString("0.##", CultureInfo.InvariantCulture)),
                                new XElement("Carbs", p.Carbs.ToString("0.##", CultureInfo.InvariantCulture)),
                                new XElement("Calories", p.Calories.ToString("0.##", CultureInfo.InvariantCulture)),
                                new XElement("TotalCalories", p.TotalCalories.ToString("0.##", CultureInfo.InvariantCulture))))))));

        var doc = new XDocument(new XDeclaration("1.0", "UTF-8", null), root);
        doc.Save(filePath);
    }

    public DailyRation ReadRationXml(string filePath)
    {
        var doc = XDocument.Load(filePath);
        var root = doc.Root ?? throw new InvalidDataException("Пустой XML-файл рациона.");

        var ration = new DailyRation(includeDefaultMeals: false);

        if (DateTime.TryParse(root.Attribute("date")?.Value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            ration.Date = date;

        var userEl = root.Element("UserProfile");
        if (userEl is not null)
        {
            var activity = Enum.TryParse<ActivityLevel>(userEl.Element("Activity")?.Value, out var parsed)
                ? parsed
                : ActivityLevel.Normal;

            ration.User = new UserProfile(
                weight: ParseDouble(userEl.Element("Weight")?.Value, 75),
                height: ParseDouble(userEl.Element("Height")?.Value, 170),
                age: (int)Math.Round(ParseDouble(userEl.Element("Age")?.Value, 30)),
                activity: activity);
        }

        var mealsEl = root.Element("MealTimes");
        if (mealsEl is not null)
        {
            foreach (var mealEl in mealsEl.Elements("MealTime"))
            {
                var mealName = (mealEl.Attribute("name")?.Value ?? string.Empty).Trim();
                if (string.IsNullOrEmpty(mealName))
                    continue;

                var meal = new MealTime(mealName);
                foreach (var prodEl in mealEl.Elements("Product"))
                {
                    var name = (prodEl.Element("Name")?.Value ?? string.Empty).Trim();
                    if (string.IsNullOrEmpty(name))
                        continue;

                    meal.Products.Add(new Product(
                        name: name,
                        gramms: ParseDouble(prodEl.Element("Gramms")?.Value, 100),
                        protein: ParseDouble(prodEl.Element("Protein")?.Value, 0),
                        fats: ParseDouble(prodEl.Element("Fats")?.Value, 0),
                        carbs: ParseDouble(prodEl.Element("Carbs")?.Value, 0),
                        calories: ParseDouble(prodEl.Element("Calories")?.Value, 0)));
                }

                ration.MealTimes.Add(meal);
            }
        }

        if (ration.MealTimes.Count == 0)
            ration.ResetDefaultMeals();

        return ration;
    }

    internal static double ParseDouble(string? raw, double fallback)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return fallback;

        var normalized = raw.Trim().Replace(',', '.');
        return double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out var val)
            ? val
            : fallback;
    }

    internal static string FormatNumber(double value, bool decimals)
    {
        if (decimals)
            return value.ToString("0.00", RuCulture);

        return Math.Abs(value - Math.Round(value)) < 0.001
            ? Math.Round(value).ToString("0", RuCulture)
            : value.ToString("0.##", RuCulture);
    }
}
