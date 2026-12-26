namespace WindowPilot.Core.Models;

public sealed record DisplayDescriptor(
    string Id,
    string Name,
    int Left,
    int Top,
    int Width,
    int Height,
    int WorkLeft,
    int WorkTop,
    int WorkWidth,
    int WorkHeight,
    bool IsPrimary,
    double Scale)
{
    public string Resolution => $"{Width} × {Height}";
    public string WorkAreaLabel => $"Рабочая область {WorkWidth} × {WorkHeight}";
    public string PositionLabel => $"{Left}, {Top}";
    public string ScaleLabel => $"Масштаб {Scale:0.#}×";
}
