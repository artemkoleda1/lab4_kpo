using BusinessObjects;

namespace DataObjects;

public class ProductDao : IProductDao
{
    private readonly Db _db;

    public ProductDao() : this(Db.Instance) { }

    public ProductDao(Db db)
    {
        _db = db;
    }

    public Product? GetProduct(string productName)
    {
        lock (_db.SyncRoot)
        {
            var product = _db.Categories
                .SelectMany(c => c.Products)
                .FirstOrDefault(p => string.Equals(p.Name, productName, StringComparison.OrdinalIgnoreCase));

            return product?.Clone();
        }
    }

    public List<Product> GetProductsByCategory(string categoryName)
    {
        lock (_db.SyncRoot)
        {
            var cat = _db.Categories.FirstOrDefault(
                c => string.Equals(c.Name, categoryName, StringComparison.OrdinalIgnoreCase));

            return cat is null
                ? new List<Product>()
                : cat.Products.Select(p => p.Clone()).ToList();
        }
    }

    public List<Product> SearchProducts(string productName)
    {
        lock (_db.SyncRoot)
        {
            var query = (productName ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(query))
            {
                return _db.Categories
                    .SelectMany(c => c.Products)
                    .Select(p => p.Clone())
                    .ToList();
            }

            return _db.Categories
                .SelectMany(c => c.Products)
                .Where(p => p.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
                .Select(p => p.Clone())
                .ToList();
        }
    }

    public void AddProduct(string categoryName, Product product)
    {
        product.EnsureValid();

        lock (_db.SyncRoot)
        {
            var cat = _db.Categories.FirstOrDefault(
                c => string.Equals(c.Name, categoryName, StringComparison.OrdinalIgnoreCase))
                ?? throw new KeyNotFoundException($"Категория '{categoryName}' не найдена.");

            if (cat.Products.Any(p => string.Equals(p.Name, product.Name.Trim(), StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException($"Продукт '{product.Name}' уже существует в категории '{categoryName}'.");

            var copy = product.Clone();
            copy.Name = copy.Name.Trim();
            cat.Products.Add(copy);
            _db.SaveCatalog();
        }
    }

    public void UpdateProduct(string categoryName, string originalProductName, Product updatedProduct)
    {
        updatedProduct.EnsureValid();

        lock (_db.SyncRoot)
        {
            var cat = _db.Categories.FirstOrDefault(
                c => string.Equals(c.Name, categoryName, StringComparison.OrdinalIgnoreCase))
                ?? throw new KeyNotFoundException($"Категория '{categoryName}' не найдена.");

            var idx = cat.Products.FindIndex(
                p => string.Equals(p.Name, originalProductName, StringComparison.OrdinalIgnoreCase));
            if (idx < 0)
                throw new KeyNotFoundException($"Продукт '{originalProductName}' не найден в категории '{categoryName}'.");

            var copy = updatedProduct.Clone();
            copy.Name = copy.Name.Trim();
            cat.Products[idx] = copy;
            _db.SaveCatalog();
        }
    }

    public void DeleteProduct(string categoryName, string productName)
    {
        lock (_db.SyncRoot)
        {
            var cat = _db.Categories.FirstOrDefault(
                c => string.Equals(c.Name, categoryName, StringComparison.OrdinalIgnoreCase))
                ?? throw new KeyNotFoundException($"Категория '{categoryName}' не найдена.");

            var prod = cat.Products.FirstOrDefault(
                p => string.Equals(p.Name, productName, StringComparison.OrdinalIgnoreCase));
            if (prod is null)
                throw new KeyNotFoundException($"Продукт '{productName}' не найден в категории '{categoryName}'.");

            cat.Products.Remove(prod);
            _db.SaveCatalog();
        }
    }
}
