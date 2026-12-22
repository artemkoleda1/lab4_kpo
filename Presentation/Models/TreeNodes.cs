using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using BusinessObjects;

namespace Presentation.Models;

public abstract class TreeNodeBase : INotifyPropertyChanged
{
    private string _title = string.Empty;
    private string _subtitle = string.Empty;
    private bool _isExpanded;

    public string Title
    {
        get => _title;
        set { _title = value; OnPropertyChanged(); }
    }

    public string Subtitle
    {
        get => _subtitle;
        set { _subtitle = value; OnPropertyChanged(); }
    }

    public bool IsExpanded
    {
        get => _isExpanded;
        set { _isExpanded = value; OnPropertyChanged(); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public class CatalogNode : TreeNodeBase
{
    public bool IsCategory => Category is not null;
    public bool IsProduct => Product is not null;

    public Category? Category { get; init; }
    public Product? Product { get; init; }
    public string CategoryName { get; init; } = string.Empty;

    public ObservableCollection<CatalogNode> Children { get; } = new();

    public string Badge => IsCategory ? "📁" : "•";
}

public class RationNode : TreeNodeBase
{
    public bool IsMealTime => MealTime is not null && Product is null;
    public bool IsProduct => Product is not null;

    public MealTime? MealTime { get; init; }
    public Product? Product { get; init; }
    public string MealTimeName { get; init; } = string.Empty;

    public ObservableCollection<RationNode> Children { get; } = new();

    public string Badge => IsMealTime ? "🍽" : "•";
}

public record ActivityOption(ActivityLevel Level, string DisplayName)
{
    public override string ToString() => DisplayName;
}
