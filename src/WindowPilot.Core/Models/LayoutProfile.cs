namespace WindowPilot.Core.Models;

public sealed record LayoutProfile(
    string Id,
    string Name,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    WorkspaceSnapshot Snapshot)
{
    public int DisplayCount => Snapshot.DisplayCount;
    public int WindowCount => Snapshot.WindowCount;
    public string Summary => $"{DisplayCount} монитора · {WindowCount} окон";
    public string UpdatedLabel => $"Изменено {UpdatedAt:dd.MM.yyyy HH:mm}";
}
