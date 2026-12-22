using BusinessObjects;

namespace DataObjects;

public interface IProductDao
{
    Product? GetProduct(string productName);
    List<Product> GetProductsByCategory(string categoryName);
    List<Product> SearchProducts(string productName);
    void AddProduct(string categoryName, Product product);
    void UpdateProduct(string categoryName, string originalProductName, Product updatedProduct);
    void DeleteProduct(string categoryName, string productName);
}
