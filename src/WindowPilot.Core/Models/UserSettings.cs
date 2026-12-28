namespace WindowPilot.Core.Models;

public sealed record UserSettings(
    string Theme = "dark",
    bool ConfirmRestore = true,
    bool ConfirmLargeRestore = true,
    bool EnableHotkeys = true,
    string SaveHotkey = "Ctrl+Alt+Shift+S",
    string RestoreHotkey = "Ctrl+Alt+Shift+R");
