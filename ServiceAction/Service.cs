using BusinessObjects;
using DataObjects;

namespace ServiceAction;

// Implementation of IService interface.
// ** Facade pattern
// ** Repository pattern
public class Service : IService
{
    private readonly ICategoryDao _categoryDao;
    private readonly IProductDao _productDao;
    private readonly IDailyRationDao _rationDao;

    public Service()
        : this(new CategoryDao(), new ProductDao(), new DailyRationDao())
    {
    }

    public Service(ICategoryDao categoryDao, IProductDao productDao, IDailyRationDao rationDao)
    {
        _categoryDao = categoryDao;
        _productDao = productDao;
        _rationDao = rationDao;
    }

    // Category Services
    public List<Category> GetCategories() => _categoryDao.GetCategories();

    public Category? GetCategoryByProduct(string productName) =>
        _categoryDao.GetCategoryByProduct(productName);

    public Category? GetCategoryByProduct(Product product) =>
        _categoryDao.GetCategoryByProduct(product);

    public void AddCategory(Category category)
    {
        category.EnsureValid();
        _categoryDao.AddCategory(category);
    }

    public void DeleteCategory(string categoryName) =>
        _categoryDao.DeleteCategory(categoryName);

    // Product Services
    public Product? GetProduct(string productName) =>
        _productDao.GetProduct(productName);

    public List<Product> GetProductsByCategory(string categoryName) =>
        _productDao.GetProductsByCategory(categoryName);

    public List<Product> SearchProducts(string productName) =>
        _productDao.SearchProducts(productName);

    public void AddProduct(string categoryName, Product product)
    {
        product.EnsureValid();
        _productDao.AddProduct(categoryName, product);
    }

    public void UpdateProduct(string categoryName, string originalProductName, Product updatedProduct)
    {
        updatedProduct.EnsureValid();
        _productDao.UpdateProduct(categoryName, originalProductName, updatedProduct);
    }

    public void DeleteProduct(string categoryName, string productName) =>
        _productDao.DeleteProduct(categoryName, productName);

    // Ration Services
    public DailyRation GetRation() => _rationDao.GetRation();

    public Product? GetMealTimeProduct(string mealtimeName, string productName) =>
        _rationDao.GetMealTimeProduct(mealtimeName, productName);

    public void AddMealTime(string mealtimeName) =>
        _rationDao.AddMealTime(mealtimeName);

    public void RemoveMealTime(string mealtimeName) =>
        _rationDao.RemoveMealTime(mealtimeName);

    public void AddProductToMealTime(string mealtimeName, Product product, double gramms = 100)
    {
        if (gramms < 0 || gramms > 10000)
            throw new ArgumentOutOfRangeException(nameof(gramms), "Вес продукта должен быть от 0 до 10000 г.");

        product.EnsureValid();
        _rationDao.AddProductToMealTime(mealtimeName, product, gramms);
    }

    public void RemoveProductFromMealTime(string mealtimeName, string productName) =>
        _rationDao.RemoveProductFromMealTime(mealtimeName, productName);

    public void UpdateProductWeight(string mealtimeName, string productName, double gramms)
    {
        if (gramms < 0 || gramms > 10000)
            throw new ArgumentOutOfRangeException(nameof(gramms), "Вес продукта должен быть от 0 до 10000 г.");

        _rationDao.UpdateProductWeight(mealtimeName, productName, gramms);
    }

    public void ClearRation() => _rationDao.ClearRation();

    // User Profile & Calculations
    public UserProfile GetUserProfile() => _rationDao.GetUserProfile();

    public void SaveUserProfile(UserProfile profile)
    {
        profile.EnsureValid();
        _rationDao.SaveUserProfile(profile);
    }

    public double CalculateDailyCaloriesRate(UserProfile profile)
    {
        profile.EnsureValid();
        return profile.DailyCaloriesRate;
    }

    // Export / Import Services
    public void ExportRationToPdf(string filePath)
    {
        var ration = _rationDao.GetRation();
        RationPdfExporter.Export(ration, filePath);
    }

    public void ExportRationToXml(string filePath) =>
        _rationDao.ExportRationToXml(filePath);

    public DailyRation ImportRationFromXml(string filePath) =>
        _rationDao.ImportRationFromXml(filePath);
}
