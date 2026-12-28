using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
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
    private bool _settingsLoaded;
    private bool _isLoading;
    private bool _isDarkTheme = true;
    private bool _confirmRestore = true;
    private bool _confirmLargeRestore = true;
    private bool _enableHotkeys = true;
    private string _currentPage = "Обзор";
    private string _statusText = "Готово";
    private string _statusDetail = "Ожидает обновления";
    private string? _errorMessage;
    private string _lastUpdatedLabel = "Данных ещё нет";
    private string _lastSavedLabel = "Снимок ещё не сохранён";
    private string _newProfileName = $"Рабочая раскладка {DateTime.Now:HH:mm}";
    private WorkspaceSnapshot? _snapshot;
    private WorkspaceSnapshot? _preRestoreSnapshot;
    private LayoutProfile? _pendingProfile;
    private NavItem? _selectedNavigationItem;
    private LayoutProfile? _selectedProfile;
    private RestorePreview? _restorePreview;
    private bool _canUndo;

    public MainWindowViewModel(
        IWorkspaceSnapshotService snapshotService,
        ILocalStateStore stateStore,
        IWorkspaceActionService actionService)
    {
        _snapshotService = snapshotService;
        _stateStore = stateStore;
        _actionService = actionService;

        NavigationItems = new ObservableCollection<NavItem>
        {
            new("Обзор", "Обзор", ""),
            new("Раскладки", "Раскладки", ""),
            new("Мониторы", "Мониторы", ""),
            new("История", "История", ""),
            new("Правила", "Правила", ""),
            new("Настройки", "Настройки", "")
        };
        SelectedNavigationItem = NavigationItems[0];

        Displays = new ObservableCollection<DisplayDescriptor>();
        Windows = new ObservableCollection<WindowDescriptor>();
        Profiles = new ObservableCollection<LayoutProfile>();
        History = new ObservableCollection<HistoryEntry>();

        RefreshCommand = new AsyncRelayCommand(RefreshAsync, () => !IsLoading);
        SaveSnapshotCommand = new AsyncRelayCommand(SaveSnapshotAsync, () => !IsLoading && _snapshot is not null);
        SaveProfileCommand = new AsyncRelayCommand(SaveProfileAsync, () => !IsLoading && _snapshot is not null);
        RestoreSnapshotCommand = new AsyncRelayCommand(RestoreSnapshotAsync, () => !IsLoading && Profiles.Count > 0);
        PrepareRestoreCommand = new AsyncRelayCommand<LayoutProfile>(PrepareRestoreForProfileAsync, profile => !IsLoading && profile is not null);
        DuplicateProfileCommand = new AsyncRelayCommand<LayoutProfile>(DuplicateProfileAsync, profile => !IsLoading && profile is not null);
        DeleteProfileCommand = new AsyncRelayCommand<LayoutProfile>(DeleteProfileAsync, profile => !IsLoading && profile is not null);
        ApplyRestoreCommand = new AsyncRelayCommand(ApplyRestoreAsync, () => !IsLoading && _pendingProfile is not null);
        CancelRestoreCommand = new RelayCommand<object?>(_ => CancelRestore());
        UndoRestoreCommand = new AsyncRelayCommand(UndoRestoreAsync, () => !IsLoading && CanUndo);
        ToggleThemeCommand = new AsyncRelayCommand(ToggleThemeAsync);
        NavigateCommand = new RelayCommand<string>(Navigate);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<NavItem> NavigationItems { get; }
    public ObservableCollection<DisplayDescriptor> Displays { get; }
    public ObservableCollection<WindowDescriptor> Windows { get; }
    public ObservableCollection<LayoutProfile> Profiles { get; }
    public ObservableCollection<HistoryEntry> History { get; }
    public ICommand RefreshCommand { get; }
    public ICommand SaveSnapshotCommand { get; }
    public ICommand SaveProfileCommand { get; }
    public ICommand RestoreSnapshotCommand { get; }
    public ICommand PrepareRestoreCommand { get; }
    public ICommand DuplicateProfileCommand { get; }
    public ICommand DeleteProfileCommand { get; }
    public ICommand ApplyRestoreCommand { get; }
    public ICommand CancelRestoreCommand { get; }
    public ICommand UndoRestoreCommand { get; }
    public ICommand ToggleThemeCommand { get; }
    public ICommand NavigateCommand { get; }

    public NavItem? SelectedNavigationItem
    {
        get => _selectedNavigationItem;
        set
        {
            if (ReferenceEquals(_selectedNavigationItem, value)) return;
            _selectedNavigationItem = value;
            OnPropertyChanged();
            if (value is not null && !string.Equals(CurrentPage, value.Key, StringComparison.Ordinal))
            {
                CurrentPage = value.Key;
            }
        }
    }

    public LayoutProfile? SelectedProfile
    {
        get => _selectedProfile;
        set => SetField(ref _selectedProfile, value);
    }

    public string CurrentPage
    {
        get => _currentPage;
        private set
        {
            if (SetField(ref _currentPage, value)) OnPropertyChanged(nameof(PageSubtitle));
        }
    }

    public string PageSubtitle => CurrentPage switch
    {
        "Раскладки" => "Именованные профили, которые можно просмотреть и применить",
        "Мониторы" => "Состав экранов и доступная рабочая область",
        "История" => "Локальный журнал сохранений, восстановлений и отмены",
        "Правила" => "Горячие клавиши и безопасные границы автоматизации",
        "Настройки" => "Локальные параметры WindowPilot",
        _ => "Текущее состояние рабочего стола в одном месте"
    };

    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (!SetField(ref _isLoading, value)) return;
            RaiseAsyncCommands();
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
                PersistSettingsIfReady();
            }
        }
    }

    public bool ConfirmRestore
    {
        get => _confirmRestore;
        set
        {
            if (SetField(ref _confirmRestore, value)) PersistSettingsIfReady();
        }
    }

    public bool ConfirmLargeRestore
    {
        get => _confirmLargeRestore;
        set
        {
            if (SetField(ref _confirmLargeRestore, value)) PersistSettingsIfReady();
        }
    }

    public bool EnableHotkeys
    {
        get => _enableHotkeys;
        set
        {
            if (SetField(ref _enableHotkeys, value)) PersistSettingsIfReady();
        }
    }

    public string ThemeLabel => IsDarkTheme ? "Тёмная тема" : "Светлая тема";
    public string HotkeyHint => EnableHotkeys
        ? "Ctrl+Alt+Shift+S сохраняет профиль · Ctrl+Alt+Shift+R открывает preview"
        : "Горячие клавиши отключены";

    public string StatusText { get => _statusText; private set => SetField(ref _statusText, value); }
    public string StatusDetail { get => _statusDetail; private set => SetField(ref _statusDetail, value); }
    public string? ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetField(ref _errorMessage, value)) OnPropertyChanged(nameof(HasError));
        }
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public string LastUpdatedLabel { get => _lastUpdatedLabel; private set => SetField(ref _lastUpdatedLabel, value); }
    public string LastSavedLabel { get => _lastSavedLabel; private set => SetField(ref _lastSavedLabel, value); }
    public string NewProfileName
    {
        get => _newProfileName;
        set => SetField(ref _newProfileName, value);
    }

    public string DataDirectory => _stateStore.DataDirectory;
    public string VersionLabel => "Release · 0.2.0";
    public string DisplayCountLabel => Displays.Count == 1 ? "1 монитор" : $"{Displays.Count} монитора";
    public string WindowCountLabel => Windows.Count == 1 ? "1 окно" : $"{Windows.Count} окон";
    public string ProfilesCountLabel => Profiles.Count == 1 ? "1 профиль" : $"{Profiles.Count} профилей";
    public string SnapshotSummary => _snapshot is null
        ? "Сохраните первый профиль после обновления"
        : $"{_snapshot.DisplayCount} монитора · {_snapshot.WindowCount} окон";
    public RestorePreview? RestorePreview
    {
        get => _restorePreview;
        private set
        {
            if (SetField(ref _restorePreview, value)) OnPropertyChanged(nameof(HasRestorePreview));
        }
    }

    public bool HasRestorePreview => RestorePreview is not null;
    public bool IsFirstRun => Profiles.Count == 0 && _snapshot is not null;
    public bool CanUndo
    {
        get => _canUndo;
        private set
        {
            if (SetField(ref _canUndo, value)) RaiseAsyncCommands();
        }
    }

    public async Task InitializeAsync()
    {
        var settings = await _stateStore.LoadSettingsAsync();
        _settingsLoaded = false;
        IsDarkTheme = !string.Equals(settings.Theme, "light", StringComparison.OrdinalIgnoreCase);
        ConfirmRestore = settings.ConfirmRestore;
        ConfirmLargeRestore = settings.ConfirmLargeRestore;
        EnableHotkeys = settings.EnableHotkeys;
        _settingsLoaded = true;
        OnPropertyChanged(nameof(HotkeyHint));

        Profiles.Clear();
        foreach (var profile in (await _stateStore.LoadProfilesAsync()).OrderByDescending(item => item.UpdatedAt)) Profiles.Add(profile);
        History.Clear();
        foreach (var entry in (await _stateStore.LoadHistoryAsync()).OrderByDescending(item => item.Timestamp)) History.Add(entry);
        RaiseCollectionProperties();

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
        if (_snapshot is null) return;
        try
        {
            await _stateStore.SaveSnapshotAsync(_snapshot);
            LastSavedLabel = $"Сохранён {_snapshot.CapturedAt:dd.MM.yyyy HH:mm}";
            StatusText = "Сохранено";
            StatusDetail = "Локальный снимок обновлён";
            await AddHistoryAsync(new HistoryEntry(Guid.NewGuid().ToString("N"), DateTimeOffset.Now, "Снимок", "Текущее состояние сохранено локально"));
        }
        catch (Exception exception)
        {
            ErrorMessage = $"Не удалось сохранить снимок. {exception.Message}";
            StatusText = "Ошибка записи";
            StatusDetail = "Данные рабочего стола не изменены";
        }
    }

    public async Task SaveProfileAsync()
    {
        if (_snapshot is null) return;
        var name = string.IsNullOrWhiteSpace(NewProfileName)
            ? $"Рабочая раскладка {DateTime.Now:HH:mm}"
            : NewProfileName.Trim();
        var now = DateTimeOffset.Now;
        var profile = new LayoutProfile(Guid.NewGuid().ToString("N"), name, now, now, _snapshot);
        Profiles.Insert(0, profile);
        SelectedProfile = profile;
        await _stateStore.SaveSnapshotAsync(_snapshot);
        await _stateStore.SaveProfilesAsync(Profiles);
        LastSavedLabel = $"Профиль сохранён {now:dd.MM.yyyy HH:mm}";
        StatusText = "Профиль сохранён";
        StatusDetail = profile.Summary;
        NewProfileName = $"Рабочая раскладка {DateTime.Now:HH:mm}";
        RaiseCollectionProperties();
        await AddHistoryAsync(new HistoryEntry(Guid.NewGuid().ToString("N"), now, "Профиль", $"Сохранён профиль «{profile.Name}»"));
    }

    public async Task DuplicateProfileAsync(LayoutProfile? profile)
    {
        if (profile is null) return;
        var now = DateTimeOffset.Now;
        var duplicate = profile with
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = $"Копия · {profile.Name}",
            CreatedAt = now,
            UpdatedAt = now
        };
        Profiles.Insert(0, duplicate);
        SelectedProfile = duplicate;
        await _stateStore.SaveProfilesAsync(Profiles);
        StatusText = "Профиль скопирован";
        StatusDetail = duplicate.Summary;
        RaiseCollectionProperties();
        await AddHistoryAsync(new HistoryEntry(Guid.NewGuid().ToString("N"), now, "Профиль", $"Создана копия «{duplicate.Name}»"));
    }

    public async Task DeleteProfileAsync(LayoutProfile? profile)
    {
        if (profile is null) return;
        Profiles.Remove(profile);
        if (ReferenceEquals(SelectedProfile, profile)) SelectedProfile = Profiles.FirstOrDefault();
        await _stateStore.SaveProfilesAsync(Profiles);
        StatusText = "Профиль удалён";
        StatusDetail = "Другие профили и backup не изменены";
        RaiseCollectionProperties();
        await AddHistoryAsync(new HistoryEntry(Guid.NewGuid().ToString("N"), DateTimeOffset.Now, "Профиль", $"Удалён профиль «{profile.Name}»"));
    }

    public async Task ExportProfilesAsync(string path)
    {
        try
        {
            var json = JsonSerializer.Serialize(Profiles.ToList(), new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true });
            await File.WriteAllTextAsync(path, json);
            StatusText = "Экспорт завершён";
            StatusDetail = $"Профилей экспортировано: {Profiles.Count}";
        }
        catch (Exception exception)
        {
            ErrorMessage = $"Не удалось экспортировать профили. {exception.Message}";
        }
    }

    public async Task ImportProfilesAsync(string path)
    {
        try
        {
            await using var stream = File.OpenRead(path);
            var imported = await JsonSerializer.DeserializeAsync<List<LayoutProfile>>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web)) ?? [];
            foreach (var profile in imported.Take(100))
            {
                var copy = profile with { Id = Guid.NewGuid().ToString("N"), Name = $"Импорт · {profile.Name}" };
                Profiles.Insert(0, copy);
            }
            await _stateStore.SaveProfilesAsync(Profiles);
            StatusText = "Импорт завершён";
            var importedCount = imported.Count();
            StatusDetail = $"Профилей импортировано: {importedCount}";
            RaiseCollectionProperties();
            await AddHistoryAsync(new HistoryEntry(Guid.NewGuid().ToString("N"), DateTimeOffset.Now, "Профиль", $"Импортировано профилей: {importedCount}"));
        }
        catch (Exception exception)
        {
            ErrorMessage = $"Не удалось импортировать профили. {exception.Message}";
        }
    }

    public async Task RestoreSnapshotAsync()
    {
        var profile = SelectedProfile ?? Profiles.FirstOrDefault();
        if (profile is null)
        {
            ErrorMessage = "Сначала сохраните профиль раскладки.";
            CurrentPage = "Раскладки";
            return;
        }
        await PrepareRestoreForProfileAsync(profile);
    }

    public async Task PrepareRestoreForProfileAsync(LayoutProfile? profile)
    {
        if (profile is null) return;
        IsLoading = true;
        ErrorMessage = null;
        try
        {
            SelectedProfile = profile;
            _pendingProfile = profile;
            RestorePreview = await _actionService.PreviewAsync(profile.Snapshot);
            CurrentPage = "Обзор";
            StatusText = "Preview готов";
            StatusDetail = RestorePreview.Summary;
            if (!ConfirmRestore)
            {
                await ApplyRestoreAsync();
            }
        }
        catch (Exception exception)
        {
            ErrorMessage = $"Не удалось подготовить восстановление. {exception.Message}";
            StatusText = "Ошибка preview";
        }
        finally
        {
            IsLoading = false;
        }
    }

    public async Task ApplyRestoreAsync()
    {
        if (_pendingProfile is null) return;
        IsLoading = true;
        try
        {
            var before = await _snapshotService.CaptureAsync();
            if (before.Succeeded && before.Snapshot is not null)
            {
                _preRestoreSnapshot = before.Snapshot;
                await _stateStore.SaveBackupAsync(before.Snapshot);
            }

            var result = await _actionService.RestoreAsync(_pendingProfile.Snapshot);
            StatusText = result.Warnings.Count == 0 ? "Восстановлено" : "Восстановлено частично";
            StatusDetail = $"Восстановлено {result.Restored} из {result.Matched} найденных окон";
            CanUndo = _preRestoreSnapshot is not null;
            await AddHistoryAsync(new HistoryEntry(
                Guid.NewGuid().ToString("N"), DateTimeOffset.Now, "Восстановление",
                $"Применён профиль «{_pendingProfile.Name}»", result.Matched, result.Restored, result.Skipped, result.Warnings.ToList()));
            if (result.Warnings.Count > 0) ErrorMessage = string.Join(Environment.NewLine, result.Warnings.Take(6));
            RestorePreview = null;
            _pendingProfile = null;
        }
        catch (Exception exception)
        {
            ErrorMessage = $"Не удалось восстановить раскладку. {exception.Message}";
            StatusText = "Ошибка восстановления";
        }
        finally
        {
            IsLoading = false;
        }
    }

    public async Task UndoRestoreAsync()
    {
        if (_preRestoreSnapshot is null) return;
        IsLoading = true;
        try
        {
            var result = await _actionService.RestoreAsync(_preRestoreSnapshot);
            StatusText = "Отменено";
            StatusDetail = $"Возвращено {result.Restored} из {result.Matched} найденных окон";
            await AddHistoryAsync(new HistoryEntry(Guid.NewGuid().ToString("N"), DateTimeOffset.Now, "Отмена", "Отменено последнее восстановление", result.Matched, result.Restored, result.Skipped, result.Warnings.ToList()));
            _preRestoreSnapshot = null;
            CanUndo = false;
        }
        catch (Exception exception)
        {
            ErrorMessage = $"Не удалось отменить восстановление. {exception.Message}";
            StatusText = "Ошибка отмены";
        }
        finally
        {
            IsLoading = false;
        }
    }

    public void CancelRestore()
    {
        RestorePreview = null;
        _pendingProfile = null;
        StatusText = "Готово";
        StatusDetail = "Preview отменён";
    }

    public async Task ToggleThemeAsync()
    {
        var previousTheme = IsDarkTheme;
        IsDarkTheme = !IsDarkTheme;
        try { await SaveSettingsAsync(); }
        catch (Exception exception)
        {
            IsDarkTheme = previousTheme;
            ErrorMessage = $"Не удалось сохранить тему. {exception.Message}";
        }
    }

    public void ReportError(string message)
    {
        ErrorMessage = message;
        StatusText = "Нужна проверка";
    }

    public void ClearError() => ErrorMessage = null;

    private void Navigate(string? page)
    {
        if (string.IsNullOrWhiteSpace(page)) return;
        var item = NavigationItems.FirstOrDefault(candidate => string.Equals(candidate.Key, page, StringComparison.Ordinal));
        if (item is not null) SelectedNavigationItem = item;
    }

    private void ApplySnapshot(WorkspaceSnapshot snapshot, string status)
    {
        _snapshot = snapshot;
        Displays.Clear();
        foreach (var display in snapshot.Displays) Displays.Add(display);
        Windows.Clear();
        foreach (var window in snapshot.Windows) Windows.Add(window);
        LastUpdatedLabel = $"Обновлено {snapshot.CapturedAt:dd.MM.yyyy HH:mm:ss}";
        StatusText = status;
        StatusDetail = $"{snapshot.DisplayCount} монитора · {snapshot.WindowCount} окон";
        RaiseCollectionProperties();
        RaiseAsyncCommands();
    }

    private async Task AddHistoryAsync(HistoryEntry entry)
    {
        History.Insert(0, entry);
        while (History.Count > 100) History.RemoveAt(History.Count - 1);
        try { await _stateStore.SaveHistoryAsync(History); }
        catch (Exception exception) { ErrorMessage = $"Не удалось записать историю. {exception.Message}"; }
        OnPropertyChanged(nameof(History));
    }

    private async Task SaveSettingsAsync()
    {
        await _stateStore.SaveSettingsAsync(new UserSettings(
            IsDarkTheme ? "dark" : "light", ConfirmRestore, ConfirmLargeRestore, EnableHotkeys));
        OnPropertyChanged(nameof(HotkeyHint));
    }

    private void PersistSettingsIfReady()
    {
        if (_settingsLoaded) _ = SaveSettingsSafeAsync();
        OnPropertyChanged(nameof(HotkeyHint));
    }

    private async Task SaveSettingsSafeAsync()
    {
        try { await SaveSettingsAsync(); }
        catch (Exception exception) { ErrorMessage = $"Не удалось сохранить настройки. {exception.Message}"; }
    }

    private void RaiseCollectionProperties()
    {
        OnPropertyChanged(nameof(DisplayCountLabel));
        OnPropertyChanged(nameof(WindowCountLabel));
        OnPropertyChanged(nameof(ProfilesCountLabel));
        OnPropertyChanged(nameof(SnapshotSummary));
        OnPropertyChanged(nameof(IsFirstRun));
    }

    private void RaiseAsyncCommands()
    {
        (RefreshCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (SaveSnapshotCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (SaveProfileCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (RestoreSnapshotCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (ApplyRestoreCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (UndoRestoreCommand as AsyncRelayCommand)?.RaiseCanExecuteChanged();
        (PrepareRestoreCommand as AsyncRelayCommand<LayoutProfile>)?.RaiseCanExecuteChanged();
        (DuplicateProfileCommand as AsyncRelayCommand<LayoutProfile>)?.RaiseCanExecuteChanged();
        (DeleteProfileCommand as AsyncRelayCommand<LayoutProfile>)?.RaiseCanExecuteChanged();
    }

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
