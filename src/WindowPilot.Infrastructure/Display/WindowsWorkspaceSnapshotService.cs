using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using WindowPilot.Core.Models;
using WindowPilot.Core.Services;

namespace WindowPilot.Infrastructure.Display;

public sealed class WindowsWorkspaceSnapshotService : IWorkspaceSnapshotService
{
    private const int GwlExstyle = -20;
    private const long WsExToolwindow = 0x00000080L;
    private const uint MonitorDefaultToNearest = 2;
    private const uint MonitorInfofPrimary = 1;
    private const int SwShowMinimized = 2;
    private const int SwShowMaximized = 3;

    public Task<SnapshotResult> CaptureAsync(CancellationToken cancellationToken = default)
    {
        return Task.Run(() => Capture(cancellationToken), cancellationToken);
    }

    private static SnapshotResult Capture(CancellationToken cancellationToken)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            var displays = CaptureDisplays(cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            var windows = CaptureWindows(displays, cancellationToken);
            var snapshot = new WorkspaceSnapshot(
                DateTimeOffset.Now,
                displays.OrderBy(display => display.Left).ThenBy(display => display.Top).ToList(),
                windows.OrderBy(window => window.Title, StringComparer.CurrentCultureIgnoreCase).ToList(),
                []);
            return SnapshotResult.Success(snapshot);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            return SnapshotResult.Failure($"Не удалось прочитать состояние рабочего стола. {exception.Message}");
        }
    }

    private static List<DisplayDescriptor> CaptureDisplays(CancellationToken cancellationToken)
    {
        var displays = new List<DisplayDescriptor>();
        MonitorEnumProc callback = (IntPtr monitor, IntPtr hdc, ref Rect callbackRect, IntPtr data) =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            var info = new MonitorInfoEx
            {
                Size = Marshal.SizeOf<MonitorInfoEx>(),
                DeviceName = string.Empty
            };

            if (!GetMonitorInfo(monitor, ref info))
            {
                return true;
            }

            var monitorRect = info.Monitor;
            var workRect = info.Work;
            var id = string.IsNullOrWhiteSpace(info.DeviceName)
                ? $"MONITOR-{monitor.ToInt64():X}"
                : info.DeviceName.Trim();

            displays.Add(new DisplayDescriptor(
                id,
                id,
                monitorRect.Left,
                monitorRect.Top,
                monitorRect.Right - monitorRect.Left,
                monitorRect.Bottom - monitorRect.Top,
                workRect.Left,
                workRect.Top,
                workRect.Right - workRect.Left,
                workRect.Bottom - workRect.Top,
                (info.Flags & MonitorInfofPrimary) != 0,
                1.0));
            return true;
        };

        if (!EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, callback, IntPtr.Zero))
        {
            throw new InvalidOperationException("Windows не вернул список мониторов.");
        }

        return displays;
    }

    private static List<WindowDescriptor> CaptureWindows(
        IReadOnlyList<DisplayDescriptor> displays,
        CancellationToken cancellationToken)
    {
        var windows = new List<WindowDescriptor>();
        var currentProcessId = (uint)Environment.ProcessId;
        var activeWindow = GetForegroundWindow();

        EnumWindowsProc callback = (window, _) =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (window == IntPtr.Zero || !IsWindowVisible(window))
            {
                return true;
            }

            GetWindowThreadProcessId(window, out var processId);
            if (processId == 0 || processId == currentProcessId)
            {
                return true;
            }

            var extendedStyle = GetWindowLongPtr(window, GwlExstyle).ToInt64();
            if ((extendedStyle & WsExToolwindow) != 0)
            {
                return true;
            }

            var titleLength = GetWindowTextLength(window);
            if (titleLength == 0)
            {
                return true;
            }

            var titleBuffer = new StringBuilder(titleLength + 1);
            GetWindowText(window, titleBuffer, titleBuffer.Capacity);
            var title = titleBuffer.ToString().Trim();
            if (string.IsNullOrWhiteSpace(title))
            {
                return true;
            }

            if (!GetWindowRect(window, out var bounds))
            {
                return true;
            }

            var monitor = MonitorFromWindow(window, MonitorDefaultToNearest);
            var monitorId = GetMonitorId(monitor, displays);
            var placement = new WindowPlacement { Length = Marshal.SizeOf<WindowPlacement>() };
            GetWindowPlacement(window, ref placement);

            var processName = "Неизвестное приложение";
            var processPath = string.Empty;
            try
            {
                using var process = Process.GetProcessById((int)processId);
                processName = process.ProcessName;
                try
                {
                    processPath = process.MainModule?.FileName ?? string.Empty;
                }
                catch
                {
                    // Чтение пути может быть запрещено для системного процесса.
                }
            }
            catch
            {
                // Окно могло закрыться между перечислением и чтением процесса.
            }

            windows.Add(new WindowDescriptor(
                title,
                processName,
                processPath,
                monitorId,
                bounds.Left,
                bounds.Top,
                Math.Max(0, bounds.Right - bounds.Left),
                Math.Max(0, bounds.Bottom - bounds.Top),
                window == activeWindow,
                placement.ShowCommand == SwShowMaximized,
                placement.ShowCommand == SwShowMinimized));
            return true;
        };

        _ = EnumWindows(callback, IntPtr.Zero);
        return windows;
    }

    private static string GetMonitorId(IntPtr monitor, IReadOnlyList<DisplayDescriptor> displays)
    {
        if (monitor == IntPtr.Zero)
        {
            return "Неизвестный монитор";
        }

        var info = new MonitorInfoEx
        {
            Size = Marshal.SizeOf<MonitorInfoEx>(),
            DeviceName = string.Empty
        };
        if (GetMonitorInfo(monitor, ref info) && !string.IsNullOrWhiteSpace(info.DeviceName))
        {
            return info.DeviceName.Trim();
        }

        return displays.FirstOrDefault()?.Id ?? "Неизвестный монитор";
    }

    private delegate bool MonitorEnumProc(IntPtr monitor, IntPtr hdc, ref Rect monitorRect, IntPtr data);
    private delegate bool EnumWindowsProc(IntPtr window, IntPtr data);

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MonitorInfoEx
    {
        public int Size;
        public Rect Monitor;
        public Rect Work;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string DeviceName;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowPlacement
    {
        public int Length;
        public int Flags;
        public int ShowCommand;
        public Point MinPosition;
        public Point MaxPosition;
        public Rect NormalPosition;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EnumDisplayMonitors(
        IntPtr hdc,
        IntPtr clip,
        MonitorEnumProc callback,
        IntPtr data);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfoEx info);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr data);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr window, StringBuilder text, int maxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(IntPtr window);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetWindowRect(IntPtr window, out Rect bounds);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetWindowPlacement(IntPtr window, ref WindowPlacement placement);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr(IntPtr window, int index);
}


