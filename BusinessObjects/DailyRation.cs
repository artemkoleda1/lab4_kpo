namespace BusinessObjects;

/// <summary>
/// Represents a user's daily meal plan consisting of mealtimes (default: Завтрак, Обед, Ужин).
/// </summary>
public class DailyRation : BusinessObject
{
    public DateTime Date { get; set; } = DateTime.Today;
    public UserProfile User { get; set; } = new();
    public List<MealTime> MealTimes { get; set; } = new();

    public double TotalGramms => Math.Round(MealTimes.Sum(m => m.TotalGramms), 2);
    public double TotalProtein => Math.Round(MealTimes.Sum(m => m.TotalProtein), 2);
    public double TotalFats => Math.Round(MealTimes.Sum(m => m.TotalFats), 2);
    public double TotalCarbs => Math.Round(MealTimes.Sum(m => m.TotalCarbs), 2);
    public double TotalCalories => Math.Round(MealTimes.Sum(m => m.TotalCalories), 2);

    public DailyRation(bool includeDefaultMeals = true)
    {
        if (includeDefaultMeals)
        {
            ResetDefaultMeals();
        }
    }

    public void ResetDefaultMeals()
    {
        MealTimes.Clear();
        MealTimes.Add(new MealTime("Завтрак"));
        MealTimes.Add(new MealTime("Обед"));
        MealTimes.Add(new MealTime("Ужин"));
    }

    public MealTime? GetMealTime(string name) =>
        MealTimes.FirstOrDefault(m => string.Equals(m.Name, name, StringComparison.OrdinalIgnoreCase));

    public MealTime AddMealTime(string name)
    {
        var meal = new MealTime(name.Trim());
        meal.EnsureValid();

        if (GetMealTime(meal.Name) is not null)
            throw new InvalidOperationException($"Приём пищи '{meal.Name}' уже существует.");

        MealTimes.Add(meal);
        return meal;
    }

    public bool RemoveMealTime(string name)
    {
        var meal = GetMealTime(name);
        return meal is not null && MealTimes.Remove(meal);
    }

    public void ClearProducts()
    {
        foreach (var meal in MealTimes)
        {
            meal.Products.Clear();
        }
    }

    public override bool IsValid()
    {
        var valid = base.IsValid();
        if (!User.IsValid())
        {
            valid = false;
        }

        foreach (var meal in MealTimes)
        {
            if (!meal.IsValid())
                valid = false;
        }

        return valid;
    }
}
