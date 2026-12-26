using WindowPilot.Core.Models;

namespace WindowPilot.Core.Services;

public interface ILocalStateStore
{
    string DataDirectory { get; }
    Task SaveSnapshotAsync(WorkspaceSnapshot snapshot, CancellationToken cancellationToken = default);
    Task<WorkspaceSnapshot?> LoadSnapshotAsync(CancellationToken cancellationToken = default);
    Task SaveSettingsAsync(UserSettings settings, CancellationToken cancellationToken = default);
    Task<UserSettings> LoadSettingsAsync(CancellationToken cancellationToken = default);
}
