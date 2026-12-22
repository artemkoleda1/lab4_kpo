using BusinessObjects.BusinessRules;

namespace BusinessObjects;

/// <summary>
/// Base class for all domain business objects with a built-in validation rule engine.
/// </summary>
public abstract class BusinessObject
{
    private readonly List<BusinessRule> _rules = new();
    private readonly List<string> _errors = new();

    public IReadOnlyList<string> Errors => _errors.AsReadOnly();

    protected void AddRule(BusinessRule rule)
    {
        _rules.Add(rule);
    }

    /// <summary>
    /// Validates all registered business rules and populates <see cref="Errors"/>.
    /// </summary>
    public virtual bool IsValid()
    {
        _errors.Clear();
        bool valid = true;

        foreach (var rule in _rules)
        {
            if (!rule.Validate(this))
            {
                valid = false;
                _errors.Add(rule.Error);
            }
        }

        return valid;
    }

    /// <summary>
    /// Throws <see cref="InvalidOperationException"/> with all validation messages if invalid.
    /// </summary>
    public void EnsureValid()
    {
        if (!IsValid())
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, _errors));
        }
    }
}
