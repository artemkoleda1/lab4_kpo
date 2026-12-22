using BusinessObjects.BusinessRules;

namespace BusinessObjects;

/// <summary>
/// Represents a single mealtime (e.g., Завтрак, Обед, Ужин) and its set of food products.
/// </summary>
public class MealTime : BusinessObject
{
    public string Name { get; set; } = string.Empty;
    public List<Product> Products { get; set; } = new();

    public double TotalGramms => Math.Round(Products.Sum(p => p.Gramms), 2);
    public double TotalProtein => Math.Round(Products.Sum(p => p.TotalProtein), 2);
    public double TotalFats => Math.Round(Products.Sum(p => p.TotalFats), 2);
    public double TotalCarbs => Math.Round(Products.Sum(p => p.TotalCarbs), 2);
    public double TotalCalories => Math.Round(Products.Sum(p => p.TotalCalories), 2);

    public MealTime()
    {
        RegisterRules();
    }

    public MealTime(string name)
    {
        Name = name;
        RegisterRules();
    }

    private void RegisterRules()
    {
        AddRule(new ValidateRequired(nameof(Name), "Название приёма пищи не может быть пустым."));
        AddRule(new ValidateLength(nameof(Name), 1, 100, "Название приёма пищи должно содержать от 1 до 100 символов."));
    }

    public void AddOrIncreaseProduct(Product product, double gramms = 100)
    {
        var existing = Products.FirstOrDefault(
            p => string.Equals(p.Name, product.Name, StringComparison.OrdinalIgnoreCase));

        if (existing is not null)
        {
            existing.Gramms += gramms;
        }
        else
        {
            Products.Add(product.Clone(gramms));
        }
    }

    public bool RemoveProduct(string productName)
    {
        var existing = Products.FirstOrDefault(
            p => string.Equals(p.Name, productName, StringComparison.OrdinalIgnoreCase));
        return existing is not null && Products.Remove(existing);
    }

    public bool UpdateProductWeight(string productName, double gramms)
    {
        var existing = Products.FirstOrDefault(
            p => string.Equals(p.Name, productName, StringComparison.OrdinalIgnoreCase));
        if (existing is null)
            return false;

        existing.Gramms = Math.Max(0, gramms);
        return true;
    }

    public override string ToString() => $"{Name} ({TotalCalories:0.#} ккал)";
}
