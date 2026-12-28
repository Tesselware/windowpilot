using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using WindowPilot.Core.Models;
using WindowPilot.Core.Services;

namespace WindowPilot.Infrastructure.Display;

public sealed class WindowsWorkspaceActionService : IWorkspaceActionService
{
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpShowWindow = 0x0040;
    private const int SwRestore = 9;
    private const int SwMaximize = 3;
    private const int SwMinimize = 6;
    private const int GwlExstyle = -20;
    private const long WsExToolwindow = 0x00000080L;

    public Task<RestoreResult> RestoreAsync(WorkspaceSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        return Task.Run(() => Restore(snapshot, cancellationToken), cancellationToken);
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
            var candidate = current
                .Where(item => !used.Contains(item.Handle))
                .Where(item => string.Equals(item.ProcessPath, target.ProcessPath, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(item.ProcessName, target.ProcessName, StringComparison.OrdinalIgnoreCase))
                .OrderBy(item => string.Equals(item.Title, target.Title, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                .ThenBy(item => item.Title.Length)
                .FirstOrDefault();

            if (candidate is null || candidate.Handle == IntPtr.Zero)
            {
                skipped++;
                warnings.Add($"Окно не найдено: {target.Title}");
                continue;
            }

            matched++;
            used.Add(candidate.Handle);
            var width = Math.Max(160, target.Width);
            var height = Math.Max(120, target.Height);
            var ok = SetWindowPos(candidate.Handle, new IntPtr(-1), target.Left, target.Top, width, height, SwpNoActivate | SwpShowWindow);
            if (!ok)
            {
                skipped++;
                warnings.Add($"Не удалось переместить окно: {target.Title}");
                continue;
            }

            var command = target.IsMinimized ? SwMinimize : target.IsMaximized ? SwMaximize : SwRestore;
            ShowWindow(candidate.Handle, command);
            restored++;
        }

        return new RestoreResult(matched, restored, skipped, warnings);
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
            var processName = string.Empty;
            var processPath = string.Empty;
            try
            {
                using var process = Process.GetProcessById((int)processId);
                processName = process.ProcessName;
                try { processPath = process.MainModule?.FileName ?? string.Empty; } catch { }
            }
            catch { return true; }
            result.Add(new CurrentWindow(handle, title, processName, processPath));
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
