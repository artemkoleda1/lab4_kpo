using System.Globalization;

namespace BusinessObjects.BusinessRules;

/// <summary>
/// Validates that a numeric property falls within [Min, Max].
/// </summary>
public class ValidateRange : BusinessRule
{
    public double Min { get; }
    public double Max { get; }

    public ValidateRange(string property, double min, double max, string? error = null)
        : base(property, error ?? $"Значение поля '{property}' должно быть в диапазоне от {min} до {max}.")
    {
        Min = min;
        Max = max;
    }

    public override bool Validate(BusinessObject businessObject)
    {
        var raw = GetPropertyValue(businessObject);
        if (raw is null)
            return false;

        try
        {
            double value = Convert.ToDouble(raw, CultureInfo.InvariantCulture);
            return !double.IsNaN(value) && !double.IsInfinity(value) && value >= Min && value <= Max;
        }
        catch
        {
            return false;
        }
    }
}
