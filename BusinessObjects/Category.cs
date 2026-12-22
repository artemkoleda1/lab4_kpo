using BusinessObjects.BusinessRules;

namespace BusinessObjects;

/// <summary>
/// Food category containing a list of products.
/// </summary>
public class Category : BusinessObject
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<Product> Products { get; set; } = new();

    public Category()
    {
        RegisterRules();
    }

    public Category(string name, string description = "", List<Product>? products = null)
    {
        Name = name;
        Description = description;
        Products = products ?? new List<Product>();
        RegisterRules();
    }

    private void RegisterRules()
    {
        AddRule(new ValidateRequired(nameof(Name), "Название категории не может быть пустым."));
        AddRule(new ValidateLength(nameof(Name), 1, 200, "Название категории должно содержать от 1 до 200 символов."));
    }

    public override string ToString() => $"{Name} ({Products.Count})";
}
