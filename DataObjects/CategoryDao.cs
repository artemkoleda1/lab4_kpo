using BusinessObjects;

namespace DataObjects;

public class CategoryDao : ICategoryDao
{
    private readonly Db _db;

    public CategoryDao() : this(Db.Instance) { }

    public CategoryDao(Db db)
    {
        _db = db;
    }

    public List<Category> GetCategories()
    {
        lock (_db.SyncRoot)
        {
            return _db.Categories
                .Select(c => new Category(
                    c.Name,
                    c.Description,
                    c.Products.Select(p => p.Clone()).ToList()))
                .ToList();
        }
    }

    public Category? GetCategory(string categoryName)
    {
        lock (_db.SyncRoot)
        {
            var cat = _db.Categories.FirstOrDefault(
                c => string.Equals(c.Name, categoryName, StringComparison.OrdinalIgnoreCase));

            return cat is null
                ? null
                : new Category(cat.Name, cat.Description, cat.Products.Select(p => p.Clone()).ToList());
        }
    }

    public Category? GetCategoryByProduct(string productName)
    {
        lock (_db.SyncRoot)
        {
            var cat = _db.Categories.FirstOrDefault(c =>
                c.Products.Any(p => string.Equals(p.Name, productName, StringComparison.OrdinalIgnoreCase)));

            return cat is null
                ? null
                : new Category(cat.Name, cat.Description, cat.Products.Select(p => p.Clone()).ToList());
        }
    }

    public Category? GetCategoryByProduct(Product product) =>
        GetCategoryByProduct(product.Name);

    public void AddCategory(Category category)
    {
        category.EnsureValid();

        lock (_db.SyncRoot)
        {
            if (_db.Categories.Any(c => string.Equals(c.Name, category.Name, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException($"Категория '{category.Name}' уже существует.");

            _db.Categories.Add(new Category(
                category.Name.Trim(),
                category.Description?.Trim() ?? string.Empty,
                category.Products.Select(p => p.Clone()).ToList()));

            _db.SaveCatalog();
        }
    }

    public void DeleteCategory(string categoryName)
    {
        lock (_db.SyncRoot)
        {
            var cat = _db.Categories.FirstOrDefault(
                c => string.Equals(c.Name, categoryName, StringComparison.OrdinalIgnoreCase));

            if (cat is null)
                throw new KeyNotFoundException($"Категория '{categoryName}' не найдена.");

            _db.Categories.Remove(cat);
            _db.SaveCatalog();
        }
    }
}
