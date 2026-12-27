namespace LogViewer.Client.UI
{
    using Avalonia;
    using Avalonia.Controls.ApplicationLifetimes;
    using Avalonia.Markup.Xaml;
    using LogViewer.Client.Core.ViewModels;
    using LogViewer.Client.UI.Views;
    using Splat;

    /// <summary>The Avalonia application, shared by every platform.</summary>
    public sealed partial class App : Application
    {
        public override void Initialize() => AvaloniaXamlLoader.Load(this);

        public override void OnFrameworkInitializationCompleted()
        {
            if (this.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                desktop.MainWindow = new MainWindow { ViewModel = AppLocator.GetService<MainWindowViewModel>() };
            }

            base.OnFrameworkInitializationCompleted();
        }
    }
}
