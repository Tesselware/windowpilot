using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using WindowPilot.App.Themes;
using WindowPilot.App.ViewModels;
using WindowPilot.Infrastructure.Display;
using WindowPilot.Infrastructure.Persistence;
using WindowPilot.Core.Models;

namespace WindowPilot.App;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private HwndSource? _windowSource;
    private const int WmHotKey = 0x0312;
    private const int SaveHotkeyId = 1001;
    private const int RestoreHotkeyId = 1002;
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint ModShift = 0x0004;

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
        Closed += MainWindow_Closed;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        ThemeManager.Apply(_viewModel.IsDarkTheme);
        await _viewModel.InitializeAsync();
        RegisterHotkeys();
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (string.Equals(e.PropertyName, nameof(MainWindowViewModel.IsDarkTheme), StringComparison.Ordinal))
        {
            ThemeManager.Apply(_viewModel.IsDarkTheme);
        }
        else if (string.Equals(e.PropertyName, nameof(MainWindowViewModel.EnableHotkeys), StringComparison.Ordinal))
        {
            RegisterHotkeys();
        }
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _windowSource = (HwndSource?)PresentationSource.FromVisual(this);
        _windowSource?.AddHook(WindowMessageHook);
    }

    private IntPtr WindowMessageHook(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == WmHotKey)
        {
            if (wParam.ToInt32() == SaveHotkeyId)
            {
                _viewModel.SaveProfileCommand.Execute(null);
                handled = true;
            }
            else if (wParam.ToInt32() == RestoreHotkeyId)
            {
                _viewModel.RestoreSnapshotCommand.Execute(null);
                handled = true;
            }
        }
        return IntPtr.Zero;
    }

    private void RegisterHotkeys()
    {
        if (_windowSource is null) return;
        UnregisterHotKey(_windowSource.Handle, SaveHotkeyId);
        UnregisterHotKey(_windowSource.Handle, RestoreHotkeyId);
        if (!_viewModel.EnableHotkeys) return;

        var modifiers = ModControl | ModAlt | ModShift;
        var saveRegistered = RegisterHotKey(_windowSource.Handle, SaveHotkeyId, modifiers, (uint)KeyInterop.VirtualKeyFromKey(Key.S));
        var restoreRegistered = RegisterHotKey(_windowSource.Handle, RestoreHotkeyId, modifiers, (uint)KeyInterop.VirtualKeyFromKey(Key.R));
        if (!saveRegistered || !restoreRegistered)
        {
            _viewModel.ReportError("Не удалось зарегистрировать горячие клавиши. Возможно, сочетание уже занято.");
        }
    }

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        if (_windowSource is not null)
        {
            UnregisterHotKey(_windowSource.Handle, SaveHotkeyId);
            UnregisterHotKey(_windowSource.Handle, RestoreHotkeyId);
            _windowSource.RemoveHook(WindowMessageHook);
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

    private async void DeleteProfile_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement element || element.Tag is not LayoutProfile profile) return;
        var result = MessageBox.Show(
            $"Удалить профиль «{profile.Name}»? История и backup останутся на месте.",
            "Удаление профиля",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (result == MessageBoxResult.Yes)
        {
            await _viewModel.DeleteProfileAsync(profile);
        }
    }

    private async void ExportProfiles_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "WindowPilot profiles (*.json)|*.json",
            FileName = "windowpilot-profiles.json",
            AddExtension = true
        };
        if (dialog.ShowDialog(this) == true)
        {
            await _viewModel.ExportProfilesAsync(dialog.FileName);
        }
    }

    private async void ImportProfiles_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "WindowPilot profiles (*.json)|*.json|JSON files (*.json)|*.json",
            CheckFileExists = true,
            Multiselect = false
        };
        if (dialog.ShowDialog(this) == true)
        {
            await _viewModel.ImportProfilesAsync(dialog.FileName);
        }
    }

    private void OpenDataDirectory_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(_viewModel.DataDirectory);
            Process.Start(new ProcessStartInfo
            {
                FileName = _viewModel.DataDirectory,
                UseShellExecute = true
            });
        }
        catch (Exception exception)
        {
            _viewModel.ReportError($"Не удалось открыть папку данных. {exception.Message}");
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr handle, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr handle, int id);
}
