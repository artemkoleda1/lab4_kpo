using BusinessObjects.BusinessRules;

namespace BusinessObjects;

public abstract class BusinessObject
{
    private readonly List<BusinessRule> _rules = new();
    private readonly List<string> _errors = new();

    public IReadOnlyList<string> Errors => _errors.AsReadOnly();

    protected void AddRule(BusinessRule rule)
    {
        _rules.Add(rule);
    }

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

    public void EnsureValid()
    {
        if (!IsValid())
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, _errors));
        }
    }
}
