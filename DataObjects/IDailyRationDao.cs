using BusinessObjects;

namespace DataObjects;

public interface IDailyRationDao
{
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
    void ExportRationToXml(string filePath);
    DailyRation ImportRationFromXml(string filePath);
}
