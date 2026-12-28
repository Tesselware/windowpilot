using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using WindowPilot.Core.Models;
using WindowPilot.Core.Services;

namespace WindowPilot.Infrastructure.Display;

public sealed class WindowsWorkspaceActionService : IWorkspaceActionService
{
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpShowWindow = 0x0040;
    private const int SwRestore = 9;
    private const int SwMaximize = 3;
    private const int SwMinimize = 6;
    private const int GwlExstyle = -20;
    private const long WsExToolwindow = 0x00000080L;
    private const uint MonitorDefaultToNearest = 2;

    public Task<RestorePreview> PreviewAsync(WorkspaceSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        return Task.Run(() => BuildPreview(snapshot, cancellationToken), cancellationToken);
    }

    public Task<RestoreResult> RestoreAsync(WorkspaceSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        return Task.Run(() => Restore(snapshot, cancellationToken), cancellationToken);
    }

    private static RestorePreview BuildPreview(WorkspaceSnapshot snapshot, CancellationToken cancellationToken)
    {
        var current = CaptureWindows(cancellationToken);
        var used = new HashSet<IntPtr>();
        var items = new List<RestorePreviewItem>();
        var matched = 0;

        foreach (var target in snapshot.Windows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var candidate = FindCandidate(target, current, used);
            if (candidate is null)
            {
                items.Add(new RestorePreviewItem(target.Title, target.ProcessLabel, false, "Приложение или окно не найдено"));
                continue;
            }

            used.Add(candidate.Handle);
            matched++;
            var reason = string.Equals(candidate.Title, target.Title, StringComparison.OrdinalIgnoreCase)
                ? "Совпало приложение и заголовок"
                : "Совпало приложение, заголовок отличается";
            items.Add(new RestorePreviewItem(target.Title, target.ProcessLabel, true, reason));
        }

        return new RestorePreview(snapshot.Windows.Count, matched, snapshot.Windows.Count - matched, items);
    }

    private static RestoreResult Restore(WorkspaceSnapshot snapshot, CancellationToken cancellationToken)
    {
        var current = CaptureWindows(cancellationToken);
        var used = new HashSet<IntPtr>();
        var warnings = new List<string>();
        var matched = 0;
        var restored = 0;
        var skipped = 0;

        foreach (var target in snapshot.Windows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var candidate = FindCandidate(target, current, used);
            if (candidate is null)
            {
                skipped++;
                warnings.Add($"Окно не найдено: {target.Title}");
                continue;
            }

            matched++;
            used.Add(candidate.Handle);
            if (!TryRestoreWindow(candidate.Handle, target, snapshot.Displays, out var warning))
            {
                skipped++;
                warnings.Add(warning ?? $"Не удалось переместить окно: {target.Title}");
                continue;
            }

            restored++;
        }

        return new RestoreResult(matched, restored, skipped, warnings);
    }

    private static CurrentWindow? FindCandidate(
        WindowDescriptor target,
        IReadOnlyList<CurrentWindow> current,
        HashSet<IntPtr> used)
    {
        return current
            .Where(item => !used.Contains(item.Handle))
            .Where(item => string.Equals(item.ProcessPath, target.ProcessPath, StringComparison.OrdinalIgnoreCase)
                || (!string.IsNullOrWhiteSpace(item.ProcessName)
                    && string.Equals(item.ProcessName, target.ProcessName, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(item => string.Equals(item.Title, target.Title, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .ThenBy(item => item.Title.Length)
            .FirstOrDefault();
    }

    private static bool TryRestoreWindow(
        IntPtr handle,
        WindowDescriptor target,
        IReadOnlyList<DisplayDescriptor> displays,
        out string? warning)
    {
        warning = null;
        var display = displays.FirstOrDefault(item => string.Equals(item.Id, target.MonitorId, StringComparison.OrdinalIgnoreCase))
            ?? displays.FirstOrDefault(item => item.IsPrimary)
            ?? displays.FirstOrDefault();
        if (display is null)
        {
            warning = $"Нет доступного монитора для окна: {target.Title}";
            return false;
        }

        var width = Math.Clamp(target.Width, 160, Math.Max(160, display.WorkWidth));
        var height = Math.Clamp(target.Height, 120, Math.Max(120, display.WorkHeight));
        var minVisible = 48;
        var minLeft = display.WorkLeft - width + minVisible;
        var maxLeft = display.WorkLeft + display.WorkWidth - minVisible;
        var minTop = display.WorkTop - height + minVisible;
        var maxTop = display.WorkTop + display.WorkHeight - minVisible;
        var left = Math.Clamp(target.Left, minLeft, maxLeft);
        var top = Math.Clamp(target.Top, minTop, maxTop);

        ShowWindow(handle, SwRestore);
        if (!SetWindowPos(handle, IntPtr.Zero, left, top, width, height, SwpNoActivate | SwpNoZOrder | SwpShowWindow))
        {
            warning = $"Не удалось переместить окно: {target.Title}";
            return false;
        }

        if (target.IsMaximized)
        {
            ShowWindow(handle, SwMaximize);
        }
        else if (target.IsMinimized)
        {
            ShowWindow(handle, SwMinimize);
        }

        return true;
    }

    private static List<CurrentWindow> CaptureWindows(CancellationToken cancellationToken)
    {
        var result = new List<CurrentWindow>();
        var currentProcessId = (uint)Environment.ProcessId;
        EnumWindows((handle, _) =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!IsWindowVisible(handle)) return true;
            GetWindowThreadProcessId(handle, out var processId);
            if (processId == 0 || processId == currentProcessId) return true;
            if ((GetWindowLongPtr(handle, GwlExstyle).ToInt64() & WsExToolwindow) != 0) return true;
            var length = GetWindowTextLength(handle);
            if (length == 0) return true;
            var buffer = new StringBuilder(length + 1);
            GetWindowText(handle, buffer, buffer.Capacity);
            var title = buffer.ToString().Trim();
            if (string.IsNullOrWhiteSpace(title)) return true;

            try
            {
                using var process = Process.GetProcessById((int)processId);
                var processName = process.ProcessName;
                var processPath = string.Empty;
                try { processPath = process.MainModule?.FileName ?? string.Empty; } catch { }
                result.Add(new CurrentWindow(handle, title, processName, processPath));
            }
            catch
            {
                // Процесс мог завершиться между перечислением и чтением.
            }
            return true;
        }, IntPtr.Zero);
        return result;
    }

    private sealed record CurrentWindow(IntPtr Handle, string Title, string ProcessName, string ProcessPath);

    private delegate bool EnumWindowsProc(IntPtr handle, IntPtr data);

    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr data);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr handle);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr handle, out uint processId);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr handle, StringBuilder text, int maxCount);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowTextLength(IntPtr handle);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern IntPtr GetWindowLongPtr(IntPtr handle, int index);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool SetWindowPos(IntPtr handle, IntPtr insertAfter, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr handle, int command);
}
