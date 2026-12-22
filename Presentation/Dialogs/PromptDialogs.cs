using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using BusinessObjects;

namespace Presentation.Dialogs;

public static class PromptDialogs
{
    public static async Task ShowMessageAsync(Window owner, string title, string message, bool isError = false)
    {
        var dialog = new Window
        {
            Title = title,
            Width = 420,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };

        var okBtn = new Button
        {
            Content = "ОК",
            HorizontalAlignment = HorizontalAlignment.Right,
            MinWidth = 90,
            HorizontalContentAlignment = HorizontalAlignment.Center
        };
        okBtn.Click += (_, _) => dialog.Close();

        dialog.Content = new StackPanel
        {
            Margin = new Thickness(18),
            Spacing = 14,
            Children =
            {
                new TextBlock
                {
                    Text = message,
                    TextWrapping = TextWrapping.Wrap,
                    Foreground = isError ? Brushes.Firebrick : Brushes.Black
                },
                okBtn
            }
        };

        await dialog.ShowDialog(owner);
    }

    public static async Task<(string Name, string Description)?> ShowAddCategoryAsync(Window owner)
    {
        var nameBox = new TextBox { Watermark = "Например: Спортивное питание" };
        var descBox = new TextBox { Watermark = "Необязательное описание" };
        (string, string)? result = null;

        var dialog = new Window
        {
            Title = "Новая категория",
            Width = 380,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };

        var errorText = new TextBlock { Foreground = Brushes.Firebrick, IsVisible = false, TextWrapping = TextWrapping.Wrap };

        var okBtn = new Button { Content = "Добавить", MinWidth = 95, HorizontalContentAlignment = HorizontalAlignment.Center };
        var cancelBtn = new Button { Content = "Отмена", MinWidth = 85, HorizontalContentAlignment = HorizontalAlignment.Center };

        okBtn.Click += (_, _) =>
        {
            var cat = new Category(nameBox.Text?.Trim() ?? string.Empty, descBox.Text?.Trim() ?? string.Empty);
            if (!cat.IsValid())
            {
                errorText.Text = string.Join("\n", cat.Errors);
                errorText.IsVisible = true;
                return;
            }

            result = (cat.Name, cat.Description);
            dialog.Close();
        };
        cancelBtn.Click += (_, _) => dialog.Close();

        dialog.Content = new StackPanel
        {
            Margin = new Thickness(18),
            Spacing = 10,
            Children =
            {
                new TextBlock { Text = "Название категории:" },
                nameBox,
                new TextBlock { Text = "Описание:" },
                descBox,
                errorText,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8,
                    Margin = new Thickness(0, 6, 0, 0),
                    Children = { cancelBtn, okBtn }
                }
            }
        };

        await dialog.ShowDialog(owner);
        return result;
    }

    public static async Task<string?> ShowAddMealTimeAsync(Window owner)
    {
        var nameBox = new TextBox { Watermark = "Например: Перекус, Полдник" };
        string? result = null;

        var dialog = new Window
        {
            Title = "Новый приём пищи",
            Width = 360,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };

        var errorText = new TextBlock { Foreground = Brushes.Firebrick, IsVisible = false, TextWrapping = TextWrapping.Wrap };

        var okBtn = new Button { Content = "Добавить", MinWidth = 95, HorizontalContentAlignment = HorizontalAlignment.Center };
        var cancelBtn = new Button { Content = "Отмена", MinWidth = 85, HorizontalContentAlignment = HorizontalAlignment.Center };

        okBtn.Click += (_, _) =>
        {
            var meal = new MealTime(nameBox.Text?.Trim() ?? string.Empty);
            if (!meal.IsValid())
            {
                errorText.Text = string.Join("\n", meal.Errors);
                errorText.IsVisible = true;
                return;
            }

            result = meal.Name;
            dialog.Close();
        };
        cancelBtn.Click += (_, _) => dialog.Close();

        dialog.Content = new StackPanel
        {
            Margin = new Thickness(18),
            Spacing = 10,
            Children =
            {
                new TextBlock { Text = "Название приёма пищи:" },
                nameBox,
                errorText,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8,
                    Margin = new Thickness(0, 6, 0, 0),
                    Children = { cancelBtn, okBtn }
                }
            }
        };

        await dialog.ShowDialog(owner);
        return result;
    }

    public static async Task<(string CategoryName, Product Product)?> ShowAddProductAsync(
        Window owner,
        List<string> categoryNames,
        string? defaultCategory = null)
    {
        var catCombo = new ComboBox
        {
            ItemsSource = categoryNames,
            SelectedItem = defaultCategory is not null && categoryNames.Contains(defaultCategory)
                ? defaultCategory
                : categoryNames.FirstOrDefault(),
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        var nameBox = new TextBox { Watermark = "Например: Греческий йогурт" };
        var proteinNum = new NumericUpDown { Minimum = 0, Maximum = 100, Value = 5, FormatString = "0.##", Increment = 0.5m };
        var fatsNum = new NumericUpDown { Minimum = 0, Maximum = 100, Value = 2, FormatString = "0.##", Increment = 0.5m };
        var carbsNum = new NumericUpDown { Minimum = 0, Maximum = 100, Value = 4, FormatString = "0.##", Increment = 0.5m };
        var kcalNum = new NumericUpDown { Minimum = 0, Maximum = 10000, Value = 59, FormatString = "0.##", Increment = 5m };

        (string, Product)? result = null;
        var errorText = new TextBlock { Foreground = Brushes.Firebrick, IsVisible = false, TextWrapping = TextWrapping.Wrap };

        var dialog = new Window
        {
            Title = "Новый продукт (на 100 г)",
            Width = 420,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false
        };

        var okBtn = new Button { Content = "Добавить", MinWidth = 95, HorizontalContentAlignment = HorizontalAlignment.Center };
        var cancelBtn = new Button { Content = "Отмена", MinWidth = 85, HorizontalContentAlignment = HorizontalAlignment.Center };

        okBtn.Click += (_, _) =>
        {
            var selectedCat = catCombo.SelectedItem?.ToString();
            if (string.IsNullOrWhiteSpace(selectedCat))
            {
                errorText.Text = "Выберите категорию.";
                errorText.IsVisible = true;
                return;
            }

            var product = new Product(
                name: nameBox.Text?.Trim() ?? string.Empty,
                gramms: 100,
                protein: (double)(proteinNum.Value ?? 0),
                fats: (double)(fatsNum.Value ?? 0),
                carbs: (double)(carbsNum.Value ?? 0),
                calories: (double)(kcalNum.Value ?? 0));

            if (!product.IsValid())
            {
                errorText.Text = string.Join("\n", product.Errors);
                errorText.IsVisible = true;
                return;
            }

            result = (selectedCat, product);
            dialog.Close();
        };
        cancelBtn.Click += (_, _) => dialog.Close();

        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,12,*"),
            RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto")
        };
        void AddField(int row, int col, string label, Control ctrl)
        {
            var panel = new StackPanel { Spacing = 4, Margin = new Thickness(0, 0, 0, 8) };
            panel.Children.Add(new TextBlock { Text = label });
            panel.Children.Add(ctrl);
            Grid.SetRow(panel, row);
            Grid.SetColumn(panel, col);
            grid.Children.Add(panel);
        }

        AddField(0, 0, "Белки (г / 100 г):", proteinNum);
        AddField(0, 2, "Жиры (г / 100 г):", fatsNum);
        AddField(1, 0, "Углеводы (г / 100 г):", carbsNum);
        AddField(1, 2, "Калории (ккал / 100 г):", kcalNum);

        dialog.Content = new StackPanel
        {
            Margin = new Thickness(18),
            Spacing = 10,
            Children =
            {
                new TextBlock { Text = "Категория:" },
                catCombo,
                new TextBlock { Text = "Название продукта:" },
                nameBox,
                grid,
                errorText,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8,
                    Children = { cancelBtn, okBtn }
                }
            }
        };

        await dialog.ShowDialog(owner);
        return result;
    }
}
