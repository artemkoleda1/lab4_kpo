using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using BusinessObjects;
using Presentation.Dialogs;
using Presentation.Models;
using ServiceAction;

namespace Presentation;

public partial class MainWindow : Window
{
    private readonly IService _service;
    private readonly ObservableCollection<CatalogNode> _catalogNodes = new();
    private readonly ObservableCollection<RationNode> _rationNodes = new();
    private readonly List<ActivityOption> _activityOptions = new()
    {
        new(ActivityLevel.Low, ActivityLevel.Low.ToDisplayName()),
        new(ActivityLevel.Normal, ActivityLevel.Normal.ToDisplayName()),
        new(ActivityLevel.Average, ActivityLevel.Average.ToDisplayName()),
        new(ActivityLevel.High, ActivityLevel.High.ToDisplayName())
    };

    private bool _suppressUserEvents;
    private bool _suppressWeightEvents;

    private Product? _activeProduct;
    private string? _activeRationMealName;

    // Drag & Drop tracking
    private Point? _dragStartPoint;
    private Product? _dragCandidateProduct;

    public MainWindow() : this(new Service()) { }

    public MainWindow(IService service)
    {
        _service = service;
        InitializeComponent();

        CatalogTree.ItemsSource = _catalogNodes;
        RationTree.ItemsSource = _rationNodes;
        ActivityCombo.ItemsSource = _activityOptions;

        WireEvents();
        LoadUserProfile();
        LoadCatalogTree();
        LoadRationTree();
    }

    private void WireEvents()
    {
        // User Profile inputs
        WeightInput.ValueChanged += (_, _) => OnUserProfileChanged();
        HeightInput.ValueChanged += (_, _) => OnUserProfileChanged();
        AgeInput.ValueChanged += (_, _) => OnUserProfileChanged();
        ActivityCombo.SelectionChanged += (_, _) => OnUserProfileChanged();

        // Catalog search & selection
        SearchBox.TextChanged += (_, _) => LoadCatalogTree(SearchBox.Text);
        CatalogTree.SelectionChanged += (_, _) => OnCatalogSelectionChanged();
        CatalogTree.DoubleTapped += (_, _) => AddSelectedCatalogProductToRation();

        // Drag from CatalogTree
        CatalogTree.PointerPressed += OnCatalogPointerPressed;
        CatalogTree.PointerMoved += OnCatalogPointerMoved;
        CatalogTree.PointerReleased += (_, _) => { _dragStartPoint = null; _dragCandidateProduct = null; };

        // Drop onto RationTree
        DragDrop.SetAllowDrop(RationTree, true);
        RationTree.AddHandler(DragDrop.DragOverEvent, OnRationDragOver);
        RationTree.AddHandler(DragDrop.DropEvent, OnRationDrop);
        RationTree.SelectionChanged += (_, _) => OnRationSelectionChanged();

        // Catalog CRUD buttons
        AddToRationBtn.Click += (_, _) => AddSelectedCatalogProductToRation();
        AddCategoryBtn.Click += async (_, _) => await OnAddCategoryAsync();
        AddProductBtn.Click += async (_, _) => await OnAddProductAsync();
        DeleteCatalogItemBtn.Click += async (_, _) => await OnDeleteCatalogItemAsync();

        // Ration buttons
        AddMealBtn.Click += async (_, _) => await OnAddMealTimeAsync();
        RemoveRationItemBtn.Click += async (_, _) => await OnRemoveRationItemAsync();
        ClearRationBtn.Click += (_, _) => OnClearRation();

        // Weight controls
        ProductWeightSlider.PropertyChanged += (_, e) =>
        {
            if (e.Property == Slider.ValueProperty && !_suppressWeightEvents)
                OnWeightChanged(Math.Round(ProductWeightSlider.Value));
        };
        ProductWeightInput.ValueChanged += (_, _) =>
        {
            if (!_suppressWeightEvents && ProductWeightInput.Value.HasValue)
                OnWeightChanged((double)ProductWeightInput.Value.Value);
        };

        // Export / Import buttons
        ExportPdfBtn.Click += async (_, _) => await OnExportPdfAsync();
        ExportXmlBtn.Click += async (_, _) => await OnExportXmlAsync();
        ImportXmlBtn.Click += async (_, _) => await OnImportXmlAsync();
    }

    private void LoadUserProfile()
    {
        _suppressUserEvents = true;
        try
        {
            var profile = _service.GetUserProfile();
            WeightInput.Value = (decimal)profile.Weight;
            HeightInput.Value = (decimal)profile.Height;
            AgeInput.Value = profile.Age;
            ActivityCombo.SelectedItem = _activityOptions.FirstOrDefault(a => a.Level == profile.Activity)
                                         ?? _activityOptions[1];
        }
        finally
        {
            _suppressUserEvents = false;
        }

        UpdateSummaryUI();
    }

    private void OnUserProfileChanged()
    {
        if (_suppressUserEvents)
            return;

        var selectedActivity = (ActivityCombo.SelectedItem as ActivityOption)?.Level ?? ActivityLevel.Normal;
        var profile = new UserProfile(
            weight: (double)(WeightInput.Value ?? 75),
            height: (double)(HeightInput.Value ?? 170),
            age: (int)(AgeInput.Value ?? 30),
            activity: selectedActivity);

        if (!profile.IsValid())
        {
            SetStatus($"Ошибка данных пользователя: {string.Join(" ", profile.Errors)}");
            return;
        }

        _service.SaveUserProfile(profile);
        UpdateSummaryUI();
        SetStatus($"Суточная норма пересчитана: {profile.DailyCaloriesRate:0} ккал.");
    }

    private void LoadCatalogTree(string? searchQuery = null)
    {
        var expandedNames = _catalogNodes
            .Where(n => n.IsExpanded)
            .Select(n => n.CategoryName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        _catalogNodes.Clear();
        var query = (searchQuery ?? string.Empty).Trim();
        var categories = _service.GetCategories();
        int totalProducts = 0;

        foreach (var cat in categories)
        {
            var matched = string.IsNullOrEmpty(query)
                ? cat.Products
                : cat.Products.Where(p => p.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();

            if (!string.IsNullOrEmpty(query) && matched.Count == 0 &&
                !cat.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!string.IsNullOrEmpty(query) && matched.Count == 0 &&
                cat.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                matched = cat.Products;
            }

            var catNode = new CatalogNode
            {
                Category = cat,
                CategoryName = cat.Name,
                Title = cat.Name,
                Subtitle = $"({matched.Count})",
                IsExpanded = !string.IsNullOrEmpty(query) || expandedNames.Contains(cat.Name)
            };

            foreach (var prod in matched)
            {
                totalProducts++;
                catNode.Children.Add(new CatalogNode
                {
                    Product = prod,
                    CategoryName = cat.Name,
                    Title = prod.Name,
                    Subtitle = $"{prod.Calories:0.#} ккал"
                });
            }

            _catalogNodes.Add(catNode);
        }

        CatalogStatsText.Text = $"{_catalogNodes.Count} кат. / {totalProducts} прод.";
    }

    private void LoadRationTree(string? selectMealName = null, string? selectProductName = null)
    {
        var previousTarget = TargetMealCombo.SelectedItem?.ToString();
        var ration = _service.GetRation();

        _rationNodes.Clear();
        RationNode? nodeToSelect = null;

        foreach (var meal in ration.MealTimes)
        {
            var mealNode = new RationNode
            {
                MealTime = meal,
                MealTimeName = meal.Name,
                Title = meal.Name,
                Subtitle = $"— {meal.TotalCalories:0.#} ккал ({meal.Products.Count} шт.)",
                IsExpanded = true
            };

            foreach (var prod in meal.Products)
            {
                var prodNode = new RationNode
                {
                    MealTime = meal,
                    Product = prod,
                    MealTimeName = meal.Name,
                    Title = prod.Name,
                    Subtitle = $"{prod.Gramms:0.#} г · {prod.TotalCalories:0.#} ккал"
                };

                mealNode.Children.Add(prodNode);

                if (selectMealName is not null && selectProductName is not null &&
                    string.Equals(meal.Name, selectMealName, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(prod.Name, selectProductName, StringComparison.OrdinalIgnoreCase))
                {
                    nodeToSelect = prodNode;
                }
            }

            _rationNodes.Add(mealNode);
        }

        var mealNames = ration.MealTimes.Select(m => m.Name).ToList();
        TargetMealCombo.ItemsSource = mealNames;
        if (selectMealName is not null && mealNames.Contains(selectMealName))
            TargetMealCombo.SelectedItem = selectMealName;
        else if (previousTarget is not null && mealNames.Contains(previousTarget))
            TargetMealCombo.SelectedItem = previousTarget;
        else
            TargetMealCombo.SelectedItem = mealNames.FirstOrDefault();

        if (nodeToSelect is not null)
        {
            RationTree.SelectedItem = nodeToSelect;
        }

        UpdateSummaryUI();
    }

    private void OnCatalogSelectionChanged()
    {
        if (CatalogTree.SelectedItem is not CatalogNode node || !node.IsProduct || node.Product is null)
            return;

        _activeProduct = node.Product.Clone(100);
        _activeRationMealName = null;
        ShowProductDetails(_activeProduct, $"Из каталога · категория «{node.CategoryName}»");
    }

    private void OnRationSelectionChanged()
    {
        if (RationTree.SelectedItem is not RationNode node)
            return;

        if (!string.IsNullOrWhiteSpace(node.MealTimeName))
            TargetMealCombo.SelectedItem = node.MealTimeName;

        if (node.IsProduct && node.Product is not null)
        {
            _activeProduct = node.Product;
            _activeRationMealName = node.MealTimeName;
            ShowProductDetails(_activeProduct, $"В рационе · приём пищи «{node.MealTimeName}»");
        }
    }

    private void ShowProductDetails(Product product, string sourceLabel)
    {
        SelectedProductNameText.Text = product.Name;
        SelectedProductSourceText.Text = sourceLabel;

        UpdateProductMacroLabels(product);

        _suppressWeightEvents = true;
        try
        {
            ProductWeightInput.Value = (decimal)product.Gramms;
            ProductWeightSlider.Value = Math.Clamp(product.Gramms, ProductWeightSlider.Minimum, ProductWeightSlider.Maximum);
        }
        finally
        {
            _suppressWeightEvents = false;
        }
    }

    private void UpdateProductMacroLabels(Product product)
    {
        ProteinValText.Text = $"{product.TotalProtein:0.##} г";
        FatsValText.Text = $"{product.TotalFats:0.##} г";
        CarbsValText.Text = $"{product.TotalCarbs:0.##} г";
        CaloriesValText.Text = $"{product.TotalCalories:0.##} ккал";
        WeightValText.Text = $"{product.Gramms:0.#} г";
    }

    private void OnWeightChanged(double newGramms)
    {
        if (_activeProduct is null)
            return;

        newGramms = Math.Clamp(newGramms, 0, 5000);

        _suppressWeightEvents = true;
        try
        {
            ProductWeightInput.Value = (decimal)newGramms;
            ProductWeightSlider.Value = Math.Clamp(newGramms, ProductWeightSlider.Minimum, ProductWeightSlider.Maximum);
        }
        finally
        {
            _suppressWeightEvents = false;
        }

        if (_activeRationMealName is not null)
        {
            _service.UpdateProductWeight(_activeRationMealName, _activeProduct.Name, newGramms);
            var updated = _service.GetMealTimeProduct(_activeRationMealName, _activeProduct.Name);
            if (updated is not null)
            {
                _activeProduct = updated;
                UpdateProductMacroLabels(updated);
                RefreshRationNodeLabels(_activeRationMealName, updated);
            }

            UpdateSummaryUI();
        }
        else
        {
            _activeProduct.Gramms = newGramms;
            UpdateProductMacroLabels(_activeProduct);
        }
    }

    private void RefreshRationNodeLabels(string mealName, Product updatedProduct)
    {
        var mealNode = _rationNodes.FirstOrDefault(
            m => string.Equals(m.MealTimeName, mealName, StringComparison.OrdinalIgnoreCase));
        if (mealNode?.MealTime is null)
            return;

        mealNode.Subtitle = $"— {mealNode.MealTime.TotalCalories:0.#} ккал ({mealNode.MealTime.Products.Count} шт.)";

        var prodNode = mealNode.Children.FirstOrDefault(
            p => p.Product is not null && string.Equals(p.Product.Name, updatedProduct.Name, StringComparison.OrdinalIgnoreCase));
        if (prodNode is not null)
        {
            prodNode.Subtitle = $"{updatedProduct.Gramms:0.#} г · {updatedProduct.TotalCalories:0.#} ккал";
        }
    }

    private void UpdateSummaryUI()
    {
        var ration = _service.GetRation();
        double norm = ration.User.DailyCaloriesRate;
        double current = ration.TotalCalories;
        double barMax = Math.Max(Math.Max(norm, current) * 1.15, 500);

        RecommendedCaloriesText.Text = $"{norm:0} ккал";

        NormProgressBar.Maximum = barMax;
        NormProgressBar.Value = norm;
        NormBarLabel.Text = $"{norm:0}";

        RationProgressBar.Maximum = barMax;
        RationProgressBar.Value = current;
        RationBarLabel.Text = $"{current:0.#}";

        bool overNorm = current > norm;
        RationProgressBar.Foreground = overNorm
            ? new SolidColorBrush(Color.Parse("#DC2626"))
            : new SolidColorBrush(Color.Parse("#16A34A"));

        DailyMacrosText.Text =
            $"Б: {ration.TotalProtein:0.#} г  |  Ж: {ration.TotalFats:0.#} г  |  У: {ration.TotalCarbs:0.#} г  |  Вес: {ration.TotalGramms:0.#} г";

        double diff = norm - current;
        if (diff >= 0)
        {
            CalorieStatusText.Text = $"Осталось до нормы: {diff:0.#} ккал";
            CalorieStatusText.Foreground = new SolidColorBrush(Color.Parse("#15803D"));
        }
        else
        {
            CalorieStatusText.Text = $"Превышение нормы на: {Math.Abs(diff):0.#} ккал";
            CalorieStatusText.Foreground = new SolidColorBrush(Color.Parse("#DC2626"));
        }
    }

    private void AddSelectedCatalogProductToRation()
    {
        if (CatalogTree.SelectedItem is not CatalogNode node || !node.IsProduct || node.Product is null)
        {
            SetStatus("Выберите конкретный продукт в каталоге слева.");
            return;
        }

        var targetMeal = TargetMealCombo.SelectedItem?.ToString();
        if (string.IsNullOrWhiteSpace(targetMeal))
        {
            SetStatus("Сначала добавьте хотя бы один приём пищи.");
            return;
        }

        double weight = _activeRationMealName is null && _activeProduct is not null &&
                        string.Equals(_activeProduct.Name, node.Product.Name, StringComparison.OrdinalIgnoreCase) &&
                        _activeProduct.Gramms > 0
            ? _activeProduct.Gramms
            : 100;

        _service.AddProductToMealTime(targetMeal, node.Product, weight);
        LoadRationTree(targetMeal, node.Product.Name);
        SetStatus($"Добавлено: «{node.Product.Name}» ({weight:0.#} г) → {targetMeal}.");
    }

    // Drag & Drop handlers
    private void OnCatalogPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(CatalogTree).Properties.IsLeftButtonPressed)
            return;

        if (e.Source is Visual visual)
        {
            var item = visual.FindAncestorOfType<TreeViewItem>();
            if (item?.DataContext is CatalogNode node && node.IsProduct && node.Product is not null)
            {
                _dragStartPoint = e.GetPosition(CatalogTree);
                _dragCandidateProduct = node.Product;
            }
        }
    }

    private async void OnCatalogPointerMoved(object? sender, PointerEventArgs e)
    {
        if (_dragStartPoint is null || _dragCandidateProduct is null)
            return;

        if (!e.GetCurrentPoint(CatalogTree).Properties.IsLeftButtonPressed)
        {
            _dragStartPoint = null;
            _dragCandidateProduct = null;
            return;
        }

        var pos = e.GetPosition(CatalogTree);
        if (Math.Abs(pos.X - _dragStartPoint.Value.X) < 6 && Math.Abs(pos.Y - _dragStartPoint.Value.Y) < 6)
            return;

        var product = _dragCandidateProduct;
        _dragStartPoint = null;
        _dragCandidateProduct = null;

        var data = new DataObject();
        data.Set("CatalogProduct", product);
        await DragDrop.DoDragDrop(e, data, DragDropEffects.Copy);
    }

    private void OnRationDragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = e.Data.Contains("CatalogProduct")
            ? DragDropEffects.Copy
            : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnRationDrop(object? sender, DragEventArgs e)
    {
        if (!e.Data.Contains("CatalogProduct") || e.Data.Get("CatalogProduct") is not Product product)
            return;

        string? mealName = null;
        if (e.Source is Visual visual)
        {
            var tvi = visual.FindAncestorOfType<TreeViewItem>();
            if (tvi?.DataContext is RationNode rationNode)
            {
                mealName = rationNode.MealTimeName;
            }
        }

        mealName ??= TargetMealCombo.SelectedItem?.ToString()
                     ?? _service.GetRation().MealTimes.FirstOrDefault()?.Name;

        if (string.IsNullOrWhiteSpace(mealName))
            return;

        _service.AddProductToMealTime(mealName, product, 100);
        LoadRationTree(mealName, product.Name);
        SetStatus($"Перетащено: «{product.Name}» (100 г) → {mealName}.");
        e.Handled = true;
    }

    // Catalog CRUD
    private async Task OnAddCategoryAsync()
    {
        var input = await PromptDialogs.ShowAddCategoryAsync(this);
        if (input is null)
            return;

        try
        {
            _service.AddCategory(new Category(input.Value.Name, input.Value.Description));
            LoadCatalogTree(SearchBox.Text);
            SetStatus($"Категория «{input.Value.Name}» добавлена и сохранена в products.xml.");
        }
        catch (Exception ex)
        {
            await PromptDialogs.ShowMessageAsync(this, "Ошибка", ex.Message, isError: true);
        }
    }

    private async Task OnAddProductAsync()
    {
        var categories = _service.GetCategories().Select(c => c.Name).ToList();
        if (categories.Count == 0)
        {
            await PromptDialogs.ShowMessageAsync(this, "Нет категорий", "Сначала создайте хотя бы одну категорию.", isError: true);
            return;
        }

        var defaultCategory = (CatalogTree.SelectedItem as CatalogNode)?.CategoryName;
        var input = await PromptDialogs.ShowAddProductAsync(this, categories, defaultCategory);
        if (input is null)
            return;

        try
        {
            _service.AddProduct(input.Value.CategoryName, input.Value.Product);
            LoadCatalogTree(SearchBox.Text);
            SetStatus($"Продукт «{input.Value.Product.Name}» добавлен в категорию «{input.Value.CategoryName}».");
        }
        catch (Exception ex)
        {
            await PromptDialogs.ShowMessageAsync(this, "Ошибка", ex.Message, isError: true);
        }
    }

    private async Task OnDeleteCatalogItemAsync()
    {
        if (CatalogTree.SelectedItem is not CatalogNode node)
        {
            SetStatus("Выберите категорию или продукт в каталоге для удаления.");
            return;
        }

        try
        {
            if (node.IsProduct && node.Product is not null)
            {
                _service.DeleteProduct(node.CategoryName, node.Product.Name);
                SetStatus($"Продукт «{node.Product.Name}» удалён из каталога.");
            }
            else if (node.IsCategory)
            {
                _service.DeleteCategory(node.CategoryName);
                SetStatus($"Категория «{node.CategoryName}» удалена из каталога.");
            }

            LoadCatalogTree(SearchBox.Text);
        }
        catch (Exception ex)
        {
            await PromptDialogs.ShowMessageAsync(this, "Ошибка удаления", ex.Message, isError: true);
        }
    }

    // Ration CRUD
    private async Task OnAddMealTimeAsync()
    {
        var mealName = await PromptDialogs.ShowAddMealTimeAsync(this);
        if (string.IsNullOrWhiteSpace(mealName))
            return;

        try
        {
            _service.AddMealTime(mealName);
            LoadRationTree(mealName);
            SetStatus($"Добавлен приём пищи «{mealName}».");
        }
        catch (Exception ex)
        {
            await PromptDialogs.ShowMessageAsync(this, "Ошибка", ex.Message, isError: true);
        }
    }

    private async Task OnRemoveRationItemAsync()
    {
        if (RationTree.SelectedItem is not RationNode node)
        {
            SetStatus("Выберите продукт или приём пищи в рационе для удаления.");
            return;
        }

        try
        {
            if (node.IsProduct && node.Product is not null)
            {
                _service.RemoveProductFromMealTime(node.MealTimeName, node.Product.Name);
                if (_activeRationMealName == node.MealTimeName && _activeProduct?.Name == node.Product.Name)
                {
                    _activeProduct = null;
                    _activeRationMealName = null;
                }

                LoadRationTree(node.MealTimeName);
                SetStatus($"Удалён продукт «{node.Product.Name}» из «{node.MealTimeName}».");
            }
            else if (node.IsMealTime)
            {
                _service.RemoveMealTime(node.MealTimeName);
                LoadRationTree();
                SetStatus($"Удалён приём пищи «{node.MealTimeName}».");
            }
        }
        catch (Exception ex)
        {
            await PromptDialogs.ShowMessageAsync(this, "Ошибка", ex.Message, isError: true);
        }
    }

    private void OnClearRation()
    {
        _service.ClearRation();
        _activeProduct = null;
        _activeRationMealName = null;
        SelectedProductNameText.Text = "Рацион очищен";
        SelectedProductSourceText.Text = "—";
        ProteinValText.Text = "0 г";
        FatsValText.Text = "0 г";
        CarbsValText.Text = "0 г";
        CaloriesValText.Text = "0 ккал";
        WeightValText.Text = "0 г";
        LoadRationTree();
        SetStatus("Дневной рацион очищен.");
    }

    // Export / Import
    private async Task OnExportPdfAsync()
    {
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Сохранить рацион в PDF",
            SuggestedFileName = $"DailyRation_{DateTime.Today:yyyy-MM-dd}.pdf",
            DefaultExtension = "pdf",
            FileTypeChoices = new[]
            {
                new FilePickerFileType("PDF документ") { Patterns = new[] { "*.pdf" } }
            }
        });

        var path = file?.TryGetLocalPath();
        if (string.IsNullOrWhiteSpace(path))
            return;

        try
        {
            _service.ExportRationToPdf(path);
            SetStatus($"Рацион успешно сохранён в PDF: {path}");
            await PromptDialogs.ShowMessageAsync(this, "PDF сохранён", $"Дневной рацион успешно экспортирован:\n{path}");
        }
        catch (Exception ex)
        {
            await PromptDialogs.ShowMessageAsync(this, "Ошибка экспорта PDF", ex.Message, isError: true);
        }
    }

    private async Task OnExportXmlAsync()
    {
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Сохранить рацион в XML",
            SuggestedFileName = $"DailyRation_{DateTime.Today:yyyy-MM-dd}.xml",
            DefaultExtension = "xml",
            FileTypeChoices = new[]
            {
                new FilePickerFileType("XML документ") { Patterns = new[] { "*.xml" } }
            }
        });

        var path = file?.TryGetLocalPath();
        if (string.IsNullOrWhiteSpace(path))
            return;

        try
        {
            _service.ExportRationToXml(path);
            SetStatus($"Рацион сохранён в XML: {path}");
            await PromptDialogs.ShowMessageAsync(this, "XML сохранён", $"Дневной рацион успешно сохранён:\n{path}");
        }
        catch (Exception ex)
        {
            await PromptDialogs.ShowMessageAsync(this, "Ошибка экспорта XML", ex.Message, isError: true);
        }
    }

    private async Task OnImportXmlAsync()
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Загрузить рацион из XML",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("XML документ") { Patterns = new[] { "*.xml" } }
            }
        });

        var path = files.FirstOrDefault()?.TryGetLocalPath();
        if (string.IsNullOrWhiteSpace(path))
            return;

        try
        {
            _service.ImportRationFromXml(path);
            LoadUserProfile();
            LoadRationTree();
            SetStatus($"Рацион загружен из XML: {path}");
        }
        catch (Exception ex)
        {
            await PromptDialogs.ShowMessageAsync(this, "Ошибка загрузки XML", ex.Message, isError: true);
        }
    }

    private void SetStatus(string message) => StatusText.Text = message;
}
