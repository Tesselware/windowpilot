using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using WindowPilot.Core.Models;

namespace WindowPilot.Core.Tests;

[TestClass]
public sealed class CoreModelTests
{
    [TestMethod]
    public void DisplayDescriptorExposesReadableLabels()
    {
        var display = new DisplayDescriptor("DISPLAY1", "DISPLAY1", 0, 0, 1920, 1080, 0, 0, 1920, 1040, true, 1.5);

        Assert.AreEqual("1920 × 1080", display.Resolution);
        Assert.AreEqual("Рабочая область 1920 × 1040", display.WorkAreaLabel);
        Assert.AreEqual($"Масштаб {display.Scale:0.#}×", display.ScaleLabel);
    }

    [TestMethod]
    public void WindowDescriptorChoosesVisibleState()
    {
        var normal = new WindowDescriptor("Editor", "editor", string.Empty, "DISPLAY1", 0, 0, 800, 600, false, false, false);

        Assert.AreEqual("Обычное окно", normal.StateLabel);
        Assert.AreEqual("Развёрнуто", (normal with { IsMaximized = true }).StateLabel);
        Assert.AreEqual("Свёрнуто", (normal with { IsMinimized = true }).StateLabel);
    }

    [TestMethod]
    public void WorkspaceSnapshotCountsRemainStable()
    {
        var snapshot = new WorkspaceSnapshot(DateTimeOffset.UtcNow, [
            new DisplayDescriptor("D1", "D1", 0, 0, 100, 100, 0, 0, 100, 100, true, 1)
        ], [
            new WindowDescriptor("One", "one", string.Empty, "D1", 0, 0, 10, 10, true, false, false),
            new WindowDescriptor("Two", "two", string.Empty, "D1", 10, 0, 10, 10, false, false, false)
        ], []);

        Assert.AreEqual(1, snapshot.DisplayCount);
        Assert.AreEqual(2, snapshot.WindowCount);
    }

    [TestMethod]
    public void WorkspaceSnapshotRoundTripsThroughJson()
    {
        var snapshot = new WorkspaceSnapshot(DateTimeOffset.UtcNow, [], [], []);
        var json = JsonSerializer.Serialize(snapshot);
        var restored = JsonSerializer.Deserialize<WorkspaceSnapshot>(json);

        Assert.IsNotNull(restored);
        Assert.AreEqual(0, restored!.Displays.Count);
    }
}

