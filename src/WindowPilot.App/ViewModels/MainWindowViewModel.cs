using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using WindowPilot.App.Commands;
using WindowPilot.Core.Models;
using WindowPilot.Core.Services;

namespace WindowPilot.App.ViewModels;

public sealed class MainWindowViewModel : INotifyPropertyChanged
{
    private readonly IWorkspaceSnapshotService _snapshotService;
    private readonly ILocalStateStore _stateStore;
    private readonly IWorkspaceActionService _actionService;
    private bool _isLoading;
    private bool _isDarkTheme = true;
    private string _currentPage = "Обзор";
    private string _statusText = "Готово";
    private string _statusDetail = "Ожидает обновления";
    private string? _errorMessage;
    private string _lastUpdatedLabel = "Данных ещё нет";
    private string _lastSavedLabel = "Снимок ещё не сохранён";
    private WorkspaceSnapshot? _snapshot;
    private NavItem? _selectedNavigationItem;

    public MainWindowViewModel(IWorkspaceSnapshotService snapshotService, ILocalStateStore stateStore, IWorkspaceActionService actionService)
    {
        _snapshotService = snapshotService;
        _stateStore = stateStore;
        _actionService = actionService;

        NavigationItems = new ObservableCollection<NavItem>
        {
            new("Обзор", "Обзор", ""),
            new("Раскладки", "Раскладки", ""),
            new("Мониторы", "Мониторы", ""),
            new("Правила", "Правила", ""),
            new("Настройки", "Настройки", "")
        };
        SelectedNavigationItem = NavigationItems[0];

        Displays = new ObservableCollection<DisplayDescriptor>();
        Windows = new ObservableCollection<WindowDescriptor>();
        RefreshCommand = new AsyncRelayCommand(RefreshAsync, () => !IsLoading);
        SaveSnapshotCommand = new AsyncRelayCommand(SaveSnapshotAsync, () => !IsLoading && _snapshot is not null);
        RestoreSnapshotCommand = new AsyncRelayCommand(RestoreSnapshotAsync, () => !IsLoading && _snapshot is not null);
        ToggleThemeCommand = new AsyncRelayCommand(ToggleThemeAsync);
        NavigateCommand = new RelayCommand<string>(Navigate);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<NavItem> NavigationItems { get; }
    public ObservableCollection<DisplayDescriptor> Displays { get; }
    public ObservableCollection<WindowDescriptor> Windows { get; }
    public ICommand RefreshCommand { get; }
    public ICommand SaveSnapshotCommand { get; }
    public ICommand RestoreSnapshotCommand { get; }
    public ICommand ToggleThemeCommand { get; }
    public ICommand NavigateCommand { get; }

    public NavItem? SelectedNavigationItem
    {
        get => _selectedNavigationItem;
        set
        {
            if (ReferenceEquals(_selectedNavigationItem, value))
            {
                return;
            }

            _selectedNavigationItem = value;
            OnPropertyChanged();
            if (value is not null && !string.Equals(CurrentPage, value.Key, StringComparison.Ordinal))
            {
                CurrentPage = value.Key;
            }
        }
    }

    public string CurrentPage
    {
        get => _currentPage;
        private set
        {
            if (SetField(ref _currentPage, value))
            {
                OnPropertyChanged(nameof(PageSubtitle));
            }
        }
    }

    public string PageSubtitle => CurrentPage switch
    {
        "Раскладки" => "Сохранённые состояния рабочего стола и их содержимое",
        "Мониторы" => "Состав экранов и доступная рабочая область",
        "Правила" => "Безопасные автоматические действия для будущих версий",
        "Настройки" => "Локальные параметры WindowPilot",
        _ => "Текущее состояние рабочего стола в одном месте"
    };

    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (SetField(ref _isLoading, value))
            {
                (RefreshCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
                (SaveSnapshotCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
            }
        }
    }

    public bool IsDarkTheme
    {
        get => _isDarkTheme;
        private set
        {
            if (SetField(ref _isDarkTheme, value))
            {
                OnPropertyChanged(nameof(ThemeLabel));
            }
        }
    }

    public string ThemeLabel => IsDarkTheme ? "Тёмная тема" : "Светлая тема";

    public string StatusText
    {
        get => _statusText;
        private set => SetField(ref _statusText, value);
    }

    public string StatusDetail
    {
        get => _statusDetail;
        private set => SetField(ref _statusDetail, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetField(ref _errorMessage, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public string LastUpdatedLabel
    {
        get => _lastUpdatedLabel;
        private set => SetField(ref _lastUpdatedLabel, value);
    }

    public string LastSavedLabel
    {
        get => _lastSavedLabel;
        private set => SetField(ref _lastSavedLabel, value);
    }

    public string DataDirectory => _stateStore.DataDirectory;
    public string VersionLabel => "MVP · 0.1.0";
    public string DisplayCountLabel => Displays.Count == 1 ? "1 монитор" : $"{Displays.Count} монитора";
    public string WindowCountLabel => Windows.Count == 1 ? "1 окно" : $"{Windows.Count} окон";
    public string SnapshotSummary => _snapshot is null
        ? "Сохраните первый снимок после обновления"
        : $"{_snapshot.DisplayCount} монитора · {_snapshot.WindowCount} окон";

    public async Task InitializeAsync()
    {
        var settings = await _stateStore.LoadSettingsAsync();
        IsDarkTheme = !string.Equals(settings.Theme, "light", StringComparison.OrdinalIgnoreCase);
        var savedSnapshot = await _stateStore.LoadSnapshotAsync();
        if (savedSnapshot is not null)
        {
            ApplySnapshot(savedSnapshot, "Последний снимок");
            LastSavedLabel = $"Сохранён {savedSnapshot.CapturedAt:dd.MM.yyyy HH:mm}";
        }

        await RefreshAsync();
    }

    public async Task RefreshAsync()
    {
        IsLoading = true;
        ErrorMessage = null;
        StatusText = "Сканирование";
        StatusDetail = "Читаю мониторы и видимые окна";
        try
        {
            var result = await _snapshotService.CaptureAsync();
            if (!result.Succeeded || result.Snapshot is null)
            {
                ErrorMessage = result.ErrorMessage ?? "Не удалось получить состояние рабочего стола.";
                StatusText = "Нужна проверка";
                StatusDetail = "Состояние не обновлено";
                return;
            }

            ApplySnapshot(result.Snapshot, "Готово");
        }
        catch (OperationCanceledException)
        {
            StatusText = "Остановлено";
            StatusDetail = "Обновление отменено";
        }
        catch (Exception exception)
        {
            ErrorMessage = $"Обновление завершилось ошибкой. {exception.Message}";
            StatusText = "Нужна проверка";
            StatusDetail = "Состояние не обновлено";
        }
        finally
        {
            IsLoading = false;
        }
    }

    public async Task SaveSnapshotAsync()
    {
        if (_snapshot is null)
        {
            return;
        }

        try
        {
            await _stateStore.SaveSnapshotAsync(_snapshot);
            LastSavedLabel = $"Сохранён {_snapshot.CapturedAt:dd.MM.yyyy HH:mm}";
            StatusText = "Сохранено";
            StatusDetail = "Локальный снимок обновлён";
        }
        catch (Exception exception)
        {
            ErrorMessage = $"Не удалось сохранить снимок. {exception.Message}";
            StatusText = "Ошибка записи";
            StatusDetail = "Данные рабочего стола не изменены";
        }
    }

    public async Task RestoreSnapshotAsync()
    {
        if (_snapshot is null) return;
        try
        {
            StatusText = "Восстановление";
            StatusDetail = "Перемещаю найденные окна без запуска новых процессов";
            var result = await _actionService.RestoreAsync(_snapshot);
            StatusText = "Готово";
            StatusDetail = $"Восстановлено {result.Restored} из {result.Matched} найденных окон";
            if (result.Warnings.Count > 0)
            {
                ErrorMessage = string.Join(Environment.NewLine, result.Warnings.Take(6));
            }
        }
        catch (Exception exception)
        {
            ErrorMessage = $"Не удалось восстановить раскладку. {exception.Message}";
            StatusText = "Ошибка восстановления";
        }
    }

    public async Task ToggleThemeAsync()
    {
        var previousTheme = IsDarkTheme;
        IsDarkTheme = !IsDarkTheme;
        try
        {
            await _stateStore.SaveSettingsAsync(new UserSettings(IsDarkTheme ? "dark" : "light"));
        }
        catch (Exception exception)
        {
            IsDarkTheme = previousTheme;
            ErrorMessage = $"Не удалось сохранить тему. {exception.Message}";
        }
    }

    public void ClearError()
    {
        ErrorMessage = null;
    }
    private void Navigate(string? page)
    {
        if (string.IsNullOrWhiteSpace(page))
        {
            return;
        }

        var item = NavigationItems.FirstOrDefault(candidate => string.Equals(candidate.Key, page, StringComparison.Ordinal));
        if (item is not null)
        {
            SelectedNavigationItem = item;
        }
    }

    private void ApplySnapshot(WorkspaceSnapshot snapshot, string status)
    {
        _snapshot = snapshot;
        Displays.Clear();
        foreach (var display in snapshot.Displays)
        {
            Displays.Add(display);
        }

        Windows.Clear();
        foreach (var window in snapshot.Windows)
        {
            Windows.Add(window);
        }

        LastUpdatedLabel = $"Обновлено {snapshot.CapturedAt:dd.MM.yyyy HH:mm:ss}";
        StatusText = status;
        StatusDetail = $"{snapshot.DisplayCount} монитора · {snapshot.WindowCount} окон";
        OnPropertyChanged(nameof(DisplayCountLabel));
        OnPropertyChanged(nameof(WindowCountLabel));
        OnPropertyChanged(nameof(SnapshotSummary));
        (SaveSnapshotCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
    }

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}





