using BusinessObjects.BusinessRules;

namespace BusinessObjects;

public class UserProfile : BusinessObject
{
    public double Weight { get; set; } = 75;
    public double Height { get; set; } = 170;
    public int Age { get; set; } = 30;
    public ActivityLevel Activity { get; set; } = ActivityLevel.Normal;

    public UserProfile()
    {
        RegisterRules();
    }

    public UserProfile(double weight, double height, int age, ActivityLevel activity)
    {
        Weight = weight;
        Height = height;
        Age = age;
        Activity = activity;
        RegisterRules();
    }

    private void RegisterRules()
    {
        AddRule(new ValidateRange(nameof(Weight), 20, 300, "Вес должен быть от 20 до 300 кг."));
        AddRule(new ValidateRange(nameof(Height), 50, 250, "Рост должен быть от 50 до 250 см."));
        AddRule(new ValidateRange(nameof(Age), 5, 120, "Возраст должен быть от 5 до 120 лет."));
    }

    public double Bmr => 447.593 + 9.247 * Weight + 3.098 * Height - 4.330 * Age;

    public double Arm => Activity.GetArmMultiplier();

    public double DailyCaloriesRate => Math.Max(0, Bmr * Arm);

    public UserProfile Clone() => new(Weight, Height, Age, Activity);
}
