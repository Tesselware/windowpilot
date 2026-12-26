namespace WindowPilot.Core.Models;

public sealed record WindowDescriptor(
    string Title,
    string ProcessName,
    string ProcessPath,
    string MonitorId,
    int Left,
    int Top,
    int Width,
    int Height,
    bool IsActive,
    bool IsMaximized,
    bool IsMinimized)
{
    public string BoundsLabel => $"{Width} × {Height}";
    public string StateLabel => IsMaximized ? "Развёрнуто" : IsMinimized ? "Свёрнуто" : "Обычное окно";
    public string ProcessLabel => string.IsNullOrWhiteSpace(ProcessName) ? "Системное окно" : ProcessName;
}
