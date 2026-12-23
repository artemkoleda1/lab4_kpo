namespace BusinessObjects.BusinessRules;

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
