namespace BusinessObjects.BusinessRules;

/// <summary>
/// Validates that a string or object property is not null or whitespace.
/// </summary>
public class ValidateRequired : BusinessRule
{
    public ValidateRequired(string property, string? error = null)
        : base(property, error ?? $"Поле '{property}' обязательно для заполнения.")
    {
    }

    public override bool Validate(BusinessObject businessObject)
    {
        var value = GetPropertyValue(businessObject);
        return value switch
        {
            null => false,
            string s => !string.IsNullOrWhiteSpace(s),
            _ => true
        };
    }
}
