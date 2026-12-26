namespace WindowPilot.Core.Models;

public sealed record WorkspaceSnapshot(
    DateTimeOffset CapturedAt,
    List<DisplayDescriptor> Displays,
    List<WindowDescriptor> Windows,
    List<string> Warnings)
{
    public int DisplayCount => Displays.Count;
    public int WindowCount => Windows.Count;
}
