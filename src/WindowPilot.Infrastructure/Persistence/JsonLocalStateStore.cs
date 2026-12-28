using System.Text.Json;
using System.Text.Json.Serialization;
using WindowPilot.Core.Models;
using WindowPilot.Core.Services;

namespace WindowPilot.Infrastructure.Persistence;

public sealed class JsonLocalStateStore : ILocalStateStore
{
    private const string SnapshotFileName = "last-snapshot.json";
    private const string SettingsFileName = "settings.json";
    private const string ProfilesFileName = "profiles.json";
    private const string HistoryFileName = "history.json";
    private const string BackupsDirectoryName = "backups";
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public JsonLocalStateStore(string? dataDirectory = null)
    {
        DataDirectory = dataDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Tesselware",
            "WindowPilot");
    }

    public string DataDirectory { get; }

    public Task SaveSnapshotAsync(WorkspaceSnapshot snapshot, CancellationToken cancellationToken = default) =>
        SaveJsonAsync(SnapshotFileName, snapshot, cancellationToken);

    public Task<WorkspaceSnapshot?> LoadSnapshotAsync(CancellationToken cancellationToken = default) =>
        LoadJsonAsync<WorkspaceSnapshot>(SnapshotFileName, cancellationToken);

    public Task SaveProfilesAsync(IReadOnlyList<LayoutProfile> profiles, CancellationToken cancellationToken = default) =>
        SaveJsonAsync(ProfilesFileName, profiles.ToList(), cancellationToken);

    public async Task<List<LayoutProfile>> LoadProfilesAsync(CancellationToken cancellationToken = default) =>
        await LoadJsonAsync<List<LayoutProfile>>(ProfilesFileName, cancellationToken) ?? [];

    public Task SaveHistoryAsync(IReadOnlyList<HistoryEntry> history, CancellationToken cancellationToken = default) =>
        SaveJsonAsync(HistoryFileName, history.Take(100).ToList(), cancellationToken);

    public async Task<List<HistoryEntry>> LoadHistoryAsync(CancellationToken cancellationToken = default) =>
        await LoadJsonAsync<List<HistoryEntry>>(HistoryFileName, cancellationToken) ?? [];

    public async Task SaveBackupAsync(WorkspaceSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        var backupsDirectory = Path.Combine(DataDirectory, BackupsDirectoryName);
        Directory.CreateDirectory(backupsDirectory);
        var fileName = $"backup-{DateTimeOffset.UtcNow:yyyyMMdd-HHmmssfff}.json";
        await SaveJsonAsync(Path.Combine(BackupsDirectoryName, fileName), snapshot, cancellationToken);
        TrimBackups(backupsDirectory, 10);
    }

    public async Task<WorkspaceSnapshot?> LoadLatestBackupAsync(CancellationToken cancellationToken = default)
    {
        var backupsDirectory = Path.Combine(DataDirectory, BackupsDirectoryName);
        if (!Directory.Exists(backupsDirectory))
        {
            return null;
        }

        var latest = Directory.GetFiles(backupsDirectory, "backup-*.json")
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .FirstOrDefault();
        return latest is null ? null : await LoadJsonFileAsync<WorkspaceSnapshot>(latest, cancellationToken);
    }

    public Task SaveSettingsAsync(UserSettings settings, CancellationToken cancellationToken = default) =>
        SaveJsonAsync(SettingsFileName, settings, cancellationToken);

    public async Task<UserSettings> LoadSettingsAsync(CancellationToken cancellationToken = default) =>
        await LoadJsonAsync<UserSettings>(SettingsFileName, cancellationToken) ?? new UserSettings();

    private async Task SaveJsonAsync<T>(string relativePath, T value, CancellationToken cancellationToken)
    {
        var path = Path.Combine(DataDirectory, relativePath);
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var temporaryPath = $"{path}.{Guid.NewGuid():N}.tmp";
        var json = JsonSerializer.Serialize(value, _jsonOptions);
        await File.WriteAllTextAsync(temporaryPath, json, cancellationToken);
        File.Move(temporaryPath, path, true);
    }

    private Task<T?> LoadJsonAsync<T>(string relativePath, CancellationToken cancellationToken) =>
        LoadJsonFileAsync<T>(Path.Combine(DataDirectory, relativePath), cancellationToken);

    private async Task<T?> LoadJsonFileAsync<T>(string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            return default;
        }

        try
        {
            await using var stream = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync<T>(stream, _jsonOptions, cancellationToken);
        }
        catch (JsonException)
        {
            return default;
        }
        catch (IOException)
        {
            return default;
        }
    }

    private static void TrimBackups(string directory, int maxCount)
    {
        var backups = Directory.GetFiles(directory, "backup-*.json")
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .Skip(maxCount);
        foreach (var backup in backups)
        {
            try { File.Delete(backup); } catch { }
        }
    }
}
