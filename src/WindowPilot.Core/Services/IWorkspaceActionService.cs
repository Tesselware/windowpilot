using WindowPilot.Core.Models;

namespace WindowPilot.Core.Services;

public sealed record RestoreResult(int Matched, int Restored, int Skipped, IReadOnlyList<string> Warnings)
{
    public bool Succeeded => Restored > 0 || (Matched == 0 && Skipped == 0);
}

public interface IWorkspaceActionService
{
    Task<RestorePreview> PreviewAsync(WorkspaceSnapshot snapshot, CancellationToken cancellationToken = default);
    Task<RestoreResult> RestoreAsync(WorkspaceSnapshot snapshot, CancellationToken cancellationToken = default);
}
