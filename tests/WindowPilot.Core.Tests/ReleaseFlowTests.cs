using Microsoft.VisualStudio.TestTools.UnitTesting;
using WindowPilot.Core.Models;
using WindowPilot.Infrastructure.Display;
using WindowPilot.Infrastructure.Persistence;

namespace WindowPilot.Core.Tests;

[TestClass]
public sealed class ReleaseFlowTests
{
    [TestMethod]
    public void RestorePreviewSummaryIncludesSkippedWindows()
    {
        var preview = new RestorePreview(5, 4, 1, [
            new RestorePreviewItem("Editor", "editor", true, "Совпало приложение и заголовок"),
            new RestorePreviewItem("Missing", "missing", false, "Приложение или окно не найдено")
        ]);

        Assert.AreEqual("Найдено 4 из 5 окон · пропусков 1", preview.Summary);
        Assert.IsTrue(preview.HasWarnings);
    }

    [TestMethod]
    public void UserSettingsDefaultsKeepSafetyOn()
    {
        var settings = new UserSettings();

        Assert.AreEqual("dark", settings.Theme);
        Assert.IsTrue(settings.ConfirmRestore);
        Assert.IsTrue(settings.ConfirmLargeRestore);
        Assert.IsTrue(settings.EnableHotkeys);
    }

    [TestMethod]
    public void LayoutProfileExposesSummary()
    {
        var snapshot = new WorkspaceSnapshot(DateTimeOffset.UtcNow, [
            new DisplayDescriptor("D1", "D1", 0, 0, 1920, 1080, 0, 0, 1920, 1040, true, 1)
        ], [
            new WindowDescriptor("Editor", "editor", string.Empty, "D1", 10, 10, 800, 600, false, false, false)
        ], []);
        var profile = new LayoutProfile("profile-1", "Работа", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, snapshot);

        Assert.AreEqual("1 монитора · 1 окон", profile.Summary);
        Assert.AreEqual("Работа", profile.Name);
    }

    [TestMethod]
    public async Task JsonStorePersistsProfilesHistoryAndBackup()
    {
        var directory = Path.Combine(Path.GetTempPath(), "WindowPilotTests", Guid.NewGuid().ToString("N"));
        try
        {
            var store = new JsonLocalStateStore(directory);
            var snapshot = new WorkspaceSnapshot(DateTimeOffset.UtcNow, [], [], []);
            var profile = new LayoutProfile("profile-1", "QA", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, snapshot);
            var history = new HistoryEntry("history-1", DateTimeOffset.UtcNow, "Профиль", "Сохранён QA");

            await store.SaveProfilesAsync([profile]);
            await store.SaveHistoryAsync([history]);
            await store.SaveBackupAsync(snapshot);

            var profiles = await store.LoadProfilesAsync();
            var loadedHistory = await store.LoadHistoryAsync();
            var backup = await store.LoadLatestBackupAsync();

            Assert.AreEqual(1, profiles.Count);
            Assert.AreEqual("QA", profiles[0].Name);
            Assert.AreEqual(1, loadedHistory.Count);
            Assert.IsNotNull(backup);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    [TestMethod]
    public async Task JsonStoreReturnsDefaultsForCorruptSettings()
    {
        var directory = Path.Combine(Path.GetTempPath(), "WindowPilotTests", Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(directory);
            await File.WriteAllTextAsync(Path.Combine(directory, "settings.json"), "{broken");
            var store = new JsonLocalStateStore(directory);
            var settings = await store.LoadSettingsAsync();

            Assert.AreEqual("dark", settings.Theme);
            Assert.IsTrue(settings.ConfirmRestore);
        }
        finally
        {
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    [TestMethod]
    public async Task WindowsActionPreviewDoesNotMoveWindows()
    {
        var snapshotService = new WindowsWorkspaceSnapshotService();
        var actionService = new WindowsWorkspaceActionService();
        var capture = await snapshotService.CaptureAsync();

        Assert.IsTrue(capture.Succeeded);
        Assert.IsNotNull(capture.Snapshot);
        var preview = await actionService.PreviewAsync(capture.Snapshot!);

        Assert.AreEqual(capture.Snapshot!.WindowCount, preview.TotalWindows);
        Assert.AreEqual(preview.MatchedWindows + preview.SkippedWindows, preview.TotalWindows);
    }
}
