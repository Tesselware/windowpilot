using System.Text.Json;
using System.Text.Json.Serialization;
using WindowPilot.Core.Models;
using WindowPilot.Core.Services;

namespace WindowPilot.Infrastructure.Persistence;

public sealed class JsonLocalStateStore : ILocalStateStore
{
    private const string SnapshotFileName = "last-snapshot.json";
    private const string SettingsFileName = "settings.json";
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

    public async Task SaveSnapshotAsync(WorkspaceSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(DataDirectory);
        var path = Path.Combine(DataDirectory, SnapshotFileName);
        var temporaryPath = $"{path}.{Guid.NewGuid():N}.tmp";
        var json = JsonSerializer.Serialize(snapshot, _jsonOptions);
        await File.WriteAllTextAsync(temporaryPath, json, cancellationToken);
        File.Move(temporaryPath, path, true);
    }

    public async Task<WorkspaceSnapshot?> LoadSnapshotAsync(CancellationToken cancellationToken = default)
    {
        var path = Path.Combine(DataDirectory, SnapshotFileName);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            await using var stream = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync<WorkspaceSnapshot>(stream, _jsonOptions, cancellationToken);
        }
        catch (JsonException)
        {
            return null;
        }
        catch (IOException)
        {
            return null;
        }
    }

    public async Task SaveSettingsAsync(UserSettings settings, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(DataDirectory);
        var path = Path.Combine(DataDirectory, SettingsFileName);
        var temporaryPath = $"{path}.{Guid.NewGuid():N}.tmp";
        var json = JsonSerializer.Serialize(settings, _jsonOptions);
        await File.WriteAllTextAsync(temporaryPath, json, cancellationToken);
        File.Move(temporaryPath, path, true);
    }

    public async Task<UserSettings> LoadSettingsAsync(CancellationToken cancellationToken = default)
    {
        var path = Path.Combine(DataDirectory, SettingsFileName);
        if (!File.Exists(path))
        {
            return new UserSettings();
        }

        try
        {
            await using var stream = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync<UserSettings>(stream, _jsonOptions, cancellationToken)
                ?? new UserSettings();
        }
        catch (JsonException)
        {
            return new UserSettings();
        }
        catch (IOException)
        {
            return new UserSettings();
        }
    }
}
