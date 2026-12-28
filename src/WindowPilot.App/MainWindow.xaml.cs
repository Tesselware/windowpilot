using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using WindowPilot.App.Themes;
using WindowPilot.App.ViewModels;
using WindowPilot.Infrastructure.Display;
using WindowPilot.Infrastructure.Persistence;

namespace WindowPilot.App;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new MainWindowViewModel(
            new WindowsWorkspaceSnapshotService(),
            new JsonLocalStateStore(),
            new WindowsWorkspaceActionService());
        DataContext = _viewModel;
        _viewModel.PropertyChanged += ViewModel_PropertyChanged;
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        ThemeManager.Apply(_viewModel.IsDarkTheme);
        await _viewModel.InitializeAsync();
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (string.Equals(e.PropertyName, nameof(MainWindowViewModel.IsDarkTheme), StringComparison.Ordinal))
        {
            ThemeManager.Apply(_viewModel.IsDarkTheme);
        }
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && e.ClickCount == 1)
        {
            DragMove();
        }
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void DismissError_Click(object sender, RoutedEventArgs e) => _viewModel.ClearError();
}
