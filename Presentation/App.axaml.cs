using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using ServiceAction;

namespace Presentation;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Presentation Layer communicates exclusively through IService (Service Layer)
            IService service = new Service();
            desktop.MainWindow = new MainWindow(service);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
