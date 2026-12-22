namespace BusinessObjects.BusinessRules;

/// <summary>
/// Validates that a string property's length is within [Min, Max].
/// </summary>
public class ValidateLength : BusinessRule
{
    public int Min { get; }
    public int Max { get; }

    public ValidateLength(string property, int min, int max, string? error = null)
        : base(property, error ?? $"Длина поля '{property}' должна быть от {min} до {max} символов.")
    {
        Min = min;
        Max = max;
    }

    public override bool Validate(BusinessObject businessObject)
    {
        var value = GetPropertyValue(businessObject)?.ToString()?.Trim() ?? string.Empty;
        return value.Length >= Min && value.Length <= Max;
    }
}
