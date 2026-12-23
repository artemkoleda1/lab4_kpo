using BusinessObjects.BusinessRules;

namespace BusinessObjects;

public class Product : BusinessObject
{
    public string Name { get; set; } = string.Empty;

    public double Gramms { get; set; } = 100;

    public double Protein { get; set; }

    public double Fats { get; set; }

    public double Carbs { get; set; }

    public double Calories { get; set; }

    public double TotalProtein => Math.Round(Protein * Gramms / 100.0, 2);
    public double TotalFats => Math.Round(Fats * Gramms / 100.0, 2);
    public double TotalCarbs => Math.Round(Carbs * Gramms / 100.0, 2);
    public double TotalCalories => Math.Round(Calories * Gramms / 100.0, 2);

    public Product()
    {
        RegisterRules();
    }

    public Product(string name, double gramms, double protein, double fats, double carbs, double calories)
    {
        Name = name;
        Gramms = gramms;
        Protein = protein;
        Fats = fats;
        Carbs = carbs;
        Calories = calories;
        RegisterRules();
    }

    private void RegisterRules()
    {
        AddRule(new ValidateRequired(nameof(Name), "Название продукта не может быть пустым."));
        AddRule(new ValidateLength(nameof(Name), 1, 200, "Название продукта должно содержать от 1 до 200 символов."));
        AddRule(new ValidateRange(nameof(Gramms), 0, 10000, "Вес продукта должен быть от 0 до 10000 г."));
        AddRule(new ValidateRange(nameof(Protein), 0, 100, "Белки (на 100 г) должны быть в диапазоне 0–100 г."));
        AddRule(new ValidateRange(nameof(Fats), 0, 100, "Жиры (на 100 г) должны быть в диапазоне 0–100 г."));
        AddRule(new ValidateRange(nameof(Carbs), 0, 100, "Углеводы (на 100 г) должны быть в диапазоне 0–100 г."));
        AddRule(new ValidateRange(nameof(Calories), 0, 10000, "Калорийность (на 100 г) должна быть от 0 до 10000 ккал."));
    }

    public Product Clone(double? newGramms = null) =>
        new(Name, newGramms ?? Gramms, Protein, Fats, Carbs, Calories);

    public override string ToString() => $"{Name} ({Gramms:0.#} г — {TotalCalories:0.#} ккал)";
}
