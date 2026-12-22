namespace BusinessObjects;

/// <summary>
/// Daily physical activity levels and their ARM multipliers.
/// </summary>
public enum ActivityLevel
{
    Low,
    Normal,
    Average,
    High
}

public static class ActivityLevelExtensions
{
    public static double GetArmMultiplier(this ActivityLevel level) => level switch
    {
        ActivityLevel.Low => 1.2,
        ActivityLevel.Normal => 1.375,
        ActivityLevel.Average => 1.55,
        ActivityLevel.High => 1.725,
        _ => 1.375
    };

    public static string ToDisplayName(this ActivityLevel level) => level switch
    {
        ActivityLevel.Low => "Низкая (Low, 1.2)",
        ActivityLevel.Normal => "Нормальная (Normal, 1.375)",
        ActivityLevel.Average => "Средняя (Average, 1.55)",
        ActivityLevel.High => "Высокая (High, 1.725)",
        _ => "Нормальная (Normal, 1.375)"
    };
}
