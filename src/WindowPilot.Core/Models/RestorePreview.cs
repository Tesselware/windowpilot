namespace WindowPilot.Core.Models;

public sealed record RestorePreviewItem(
    string TargetTitle,
    string ProcessName,
    bool IsMatched,
    string Reason);

public sealed record RestorePreview(
    int TotalWindows,
    int MatchedWindows,
    int SkippedWindows,
    List<RestorePreviewItem> Items)
{
    public string Summary => $"Найдено {MatchedWindows} из {TotalWindows} окон · пропусков {SkippedWindows}";
    public bool HasWarnings => SkippedWindows > 0;
}
