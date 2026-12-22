using BusinessObjects;

namespace ServiceAction;

/// <summary>
/// Single entry point (Facade + Repository) through which Presentation Layer communicates
/// with Business Layer and Data Access Layer.
/// </summary>
public interface IService
{
    // Category Services
    List<Category> GetCategories();
    Category? GetCategoryByProduct(string productName);
    Category? GetCategoryByProduct(Product product);
    void AddCategory(Category category);
    void DeleteCategory(string categoryName);

    // Product Services
    Product? GetProduct(string productName);
    List<Product> GetProductsByCategory(string categoryName);
    List<Product> SearchProducts(string productName);
    void AddProduct(string categoryName, Product product);
    void UpdateProduct(string categoryName, string originalProductName, Product updatedProduct);
    void DeleteProduct(string categoryName, string productName);

    // Ration Services
    DailyRation GetRation();
    Product? GetMealTimeProduct(string mealtimeName, string productName);
    void AddMealTime(string mealtimeName);
    void RemoveMealTime(string mealtimeName);
    void AddProductToMealTime(string mealtimeName, Product product, double gramms = 100);
    void RemoveProductFromMealTime(string mealtimeName, string productName);
    void UpdateProductWeight(string mealtimeName, string productName, double gramms);
    void ClearRation();

    // User Profile & Calculations
    UserProfile GetUserProfile();
    void SaveUserProfile(UserProfile profile);
    double CalculateDailyCaloriesRate(UserProfile profile);

    // Export / Import Services
    void ExportRationToPdf(string filePath);
    void ExportRationToXml(string filePath);
    DailyRation ImportRationFromXml(string filePath);
}
