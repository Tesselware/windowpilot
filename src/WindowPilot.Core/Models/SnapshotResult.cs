namespace WindowPilot.Core.Models;

public sealed record SnapshotResult(
    bool Succeeded,
    WorkspaceSnapshot? Snapshot,
    string? ErrorMessage,
    List<string> Warnings)
{
    public static SnapshotResult Success(WorkspaceSnapshot snapshot) =>
        new(true, snapshot, null, snapshot.Warnings);

    public static SnapshotResult Failure(string message) =>
        new(false, null, message, []);
}
