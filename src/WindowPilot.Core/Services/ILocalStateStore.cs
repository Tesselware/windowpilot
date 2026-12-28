using WindowPilot.Core.Models;

namespace WindowPilot.Core.Services;

public interface ILocalStateStore
{
    string DataDirectory { get; }
    Task SaveSnapshotAsync(WorkspaceSnapshot snapshot, CancellationToken cancellationToken = default);
    Task<WorkspaceSnapshot?> LoadSnapshotAsync(CancellationToken cancellationToken = default);
    Task SaveProfilesAsync(IReadOnlyList<LayoutProfile> profiles, CancellationToken cancellationToken = default);
    Task<List<LayoutProfile>> LoadProfilesAsync(CancellationToken cancellationToken = default);
    Task SaveHistoryAsync(IReadOnlyList<HistoryEntry> history, CancellationToken cancellationToken = default);
    Task<List<HistoryEntry>> LoadHistoryAsync(CancellationToken cancellationToken = default);
    Task SaveBackupAsync(WorkspaceSnapshot snapshot, CancellationToken cancellationToken = default);
    Task<WorkspaceSnapshot?> LoadLatestBackupAsync(CancellationToken cancellationToken = default);
    Task SaveSettingsAsync(UserSettings settings, CancellationToken cancellationToken = default);
    Task<UserSettings> LoadSettingsAsync(CancellationToken cancellationToken = default);
}
