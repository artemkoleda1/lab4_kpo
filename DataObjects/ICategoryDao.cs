using BusinessObjects;

namespace DataObjects;

public interface ICategoryDao
{
    List<Category> GetCategories();
    Category? GetCategory(string categoryName);
    Category? GetCategoryByProduct(string productName);
    Category? GetCategoryByProduct(Product product);
    void AddCategory(Category category);
    void DeleteCategory(string categoryName);
}
