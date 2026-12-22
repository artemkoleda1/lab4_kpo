using System.Reflection;

namespace BusinessObjects.BusinessRules;

/// <summary>
/// Base abstract business validation rule.
/// </summary>
public abstract class BusinessRule
{
    public string Property { get; }
    public string Error { get; }

    protected BusinessRule(string property, string error)
    {
        Property = property;
        Error = error;
    }

    public abstract bool Validate(BusinessObject businessObject);

    protected object? GetPropertyValue(BusinessObject businessObject)
    {
        var prop = businessObject.GetType().GetProperty(
            Property,
            BindingFlags.Public | BindingFlags.Instance);

        if (prop is null)
        {
            throw new InvalidOperationException(
                $"Property '{Property}' was not found on type '{businessObject.GetType().Name}'.");
        }

        return prop.GetValue(businessObject);
    }
}
