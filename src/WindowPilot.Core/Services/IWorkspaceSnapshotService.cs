using WindowPilot.Core.Models;

namespace WindowPilot.Core.Services;

public interface IWorkspaceSnapshotService
{
    Task<SnapshotResult> CaptureAsync(CancellationToken cancellationToken = default);
}
