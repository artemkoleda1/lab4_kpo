using BusinessObjects;

namespace ServiceAction;

public interface IService
{
    List<Category> GetCategories();
    Category? GetCategoryByProduct(string productName);
    Category? GetCategoryByProduct(Product product);
    void AddCategory(Category category);
    void DeleteCategory(string categoryName);

    Product? GetProduct(string productName);
    List<Product> GetProductsByCategory(string categoryName);
    List<Product> SearchProducts(string productName);
    void AddProduct(string categoryName, Product product);
    void UpdateProduct(string categoryName, string originalProductName, Product updatedProduct);
    void DeleteProduct(string categoryName, string productName);

    DailyRation GetRation();
    Product? GetMealTimeProduct(string mealtimeName, string productName);
    void AddMealTime(string mealtimeName);
    void RemoveMealTime(string mealtimeName);
    void AddProductToMealTime(string mealtimeName, Product product, double gramms = 100);
    void RemoveProductFromMealTime(string mealtimeName, string productName);
    void UpdateProductWeight(string mealtimeName, string productName, double gramms);
    void ClearRation();

    UserProfile GetUserProfile();
    void SaveUserProfile(UserProfile profile);
    double CalculateDailyCaloriesRate(UserProfile profile);

    void ExportRationToPdf(string filePath);
    void ExportRationToXml(string filePath);
    DailyRation ImportRationFromXml(string filePath);
}
