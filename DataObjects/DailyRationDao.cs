using BusinessObjects;

namespace DataObjects;

public class DailyRationDao : IDailyRationDao
{
    private readonly Db _db;

    public DailyRationDao() : this(Db.Instance) { }

    public DailyRationDao(Db db)
    {
        _db = db;
    }

    public DailyRation GetRation()
    {
        lock (_db.SyncRoot)
        {
            return _db.CurrentRation;
        }
    }

    public Product? GetMealTimeProduct(string mealtimeName, string productName)
    {
        lock (_db.SyncRoot)
        {
            var meal = _db.CurrentRation.GetMealTime(mealtimeName);
            return meal?.Products.FirstOrDefault(
                p => string.Equals(p.Name, productName, StringComparison.OrdinalIgnoreCase));
        }
    }

    public void AddMealTime(string mealtimeName)
    {
        lock (_db.SyncRoot)
        {
            _db.CurrentRation.AddMealTime(mealtimeName);
            _db.SaveCurrentRation();
        }
    }

    public void RemoveMealTime(string mealtimeName)
    {
        lock (_db.SyncRoot)
        {
            if (!_db.CurrentRation.RemoveMealTime(mealtimeName))
                throw new KeyNotFoundException($"Приём пищи '{mealtimeName}' не найден.");
            _db.SaveCurrentRation();
        }
    }

    public void AddProductToMealTime(string mealtimeName, Product product, double gramms = 100)
    {
        product.EnsureValid();

        lock (_db.SyncRoot)
        {
            var meal = _db.CurrentRation.GetMealTime(mealtimeName)
                ?? throw new KeyNotFoundException($"Приём пищи '{mealtimeName}' не найден.");

            meal.AddOrIncreaseProduct(product, gramms);
            _db.SaveCurrentRation();
        }
    }

    public void RemoveProductFromMealTime(string mealtimeName, string productName)
    {
        lock (_db.SyncRoot)
        {
            var meal = _db.CurrentRation.GetMealTime(mealtimeName)
                ?? throw new KeyNotFoundException($"Приём пищи '{mealtimeName}' не найден.");

            if (!meal.RemoveProduct(productName))
                throw new KeyNotFoundException($"Продукт '{productName}' не найден в '{mealtimeName}'.");

            _db.SaveCurrentRation();
        }
    }

    public void UpdateProductWeight(string mealtimeName, string productName, double gramms)
    {
        lock (_db.SyncRoot)
        {
            var meal = _db.CurrentRation.GetMealTime(mealtimeName)
                ?? throw new KeyNotFoundException($"Приём пищи '{mealtimeName}' не найден.");

            if (!meal.UpdateProductWeight(productName, gramms))
                throw new KeyNotFoundException($"Продукт '{productName}' не найден в '{mealtimeName}'.");

            _db.SaveCurrentRation();
        }
    }

    public void ClearRation()
    {
        lock (_db.SyncRoot)
        {
            _db.CurrentRation.ClearProducts();
            _db.SaveCurrentRation();
        }
    }

    public UserProfile GetUserProfile()
    {
        lock (_db.SyncRoot)
        {
            return _db.CurrentRation.User.Clone();
        }
    }

    public void SaveUserProfile(UserProfile profile)
    {
        profile.EnsureValid();

        lock (_db.SyncRoot)
        {
            _db.CurrentRation.User = profile.Clone();
            _db.SaveCurrentRation();
        }
    }

    public void ExportRationToXml(string filePath)
    {
        lock (_db.SyncRoot)
        {
            _db.WriteRationXml(_db.CurrentRation, filePath);
        }
    }

    public DailyRation ImportRationFromXml(string filePath)
    {
        lock (_db.SyncRoot)
        {
            var imported = _db.ReadRationXml(filePath);
            _db.CurrentRation.Date = imported.Date;
            _db.CurrentRation.User = imported.User;
            _db.CurrentRation.MealTimes = imported.MealTimes;
            _db.SaveCurrentRation();
            return _db.CurrentRation;
        }
    }
}
