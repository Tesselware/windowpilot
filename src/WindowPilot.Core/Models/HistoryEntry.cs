namespace WindowPilot.Core.Models;

public sealed record HistoryEntry(
    string Id,
    DateTimeOffset Timestamp,
    string Operation,
    string Summary,
    int Matched = 0,
    int Restored = 0,
    int Skipped = 0,
    List<string>? Warnings = null)
{
    public string TimestampLabel => Timestamp.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss");
    public string DetailLabel => Restored > 0
        ? $"Восстановлено {Restored} · пропущено {Skipped}"
        : Summary;
    public List<string> WarningList => Warnings ?? [];
}
