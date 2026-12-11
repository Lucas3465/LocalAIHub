
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace LocalAIHub.Services;

public class WindowAnimationService
{
    private const uint SWP_NOZORDER = 0x0004;
    private const uint SWP_NOACTIVATE = 0x0010;

    private const uint MONITOR_DEFAULTTONEAREST = 0x00000002;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public NativeRect Monitor;
        public NativeRect Work;
        public uint Flags;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetWindowRect(
        IntPtr hWnd,
        out NativeRect rect
    );

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(
        IntPtr hWnd,
        IntPtr hWndInsertAfter,
        int x,
        int y,
        int width,
        int height,
        uint flags
    );

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(
        IntPtr hWnd,
        uint flags
    );

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool GetMonitorInfo(
        IntPtr hMonitor,
        ref MonitorInfo info
    );

    private static IntPtr GetHandle(Window window)
    {
        return new WindowInteropHelper(window).Handle;
    }

    public Rect GetWindowBounds(Window window)
    {
        IntPtr handle = GetHandle(window);

        if (!GetWindowRect(handle, out NativeRect rect))
            throw new Win32Exception(Marshal.GetLastWin32Error());

        return new Rect(
            rect.Left,
            rect.Top,
            rect.Right - rect.Left,
            rect.Bottom - rect.Top
        );
    }

    public Rect GetMonitorWorkArea(Window window)
    {
        IntPtr handle = GetHandle(window);

        IntPtr monitor = MonitorFromWindow(
            handle,
            MONITOR_DEFAULTTONEAREST
        );

        var info = new MonitorInfo
        {
            Size = Marshal.SizeOf<MonitorInfo>()
        };

        if (!GetMonitorInfo(monitor, ref info))
            throw new Win32Exception(Marshal.GetLastWin32Error());

        return new Rect(
            info.Work.Left,
            info.Work.Top,
            info.Work.Right - info.Work.Left,
            info.Work.Bottom - info.Work.Top
        );
    }

    public void SetWindowBounds(Window window, Rect bounds)
    {
        IntPtr handle = GetHandle(window);

        bool success = SetWindowPos(
            handle,
            IntPtr.Zero,
            (int)Math.Round(bounds.Left),
            (int)Math.Round(bounds.Top),
            (int)Math.Round(bounds.Width),
            (int)Math.Round(bounds.Height),
            SWP_NOZORDER | SWP_NOACTIVATE
        );

        if (!success)
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    public async Task AnimateBoundsAsync(
        Window window,
        Rect targetBounds,
        TimeSpan duration)
    {
        Rect startBounds = GetWindowBounds(window);

        var stopwatch = Stopwatch.StartNew();

        var completion = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously
        );

        EventHandler? renderingHandler = null;

        renderingHandler = (_, _) =>
        {
            try
            {
                double progress = Math.Clamp(
                    stopwatch.Elapsed.TotalMilliseconds /
                    duration.TotalMilliseconds,
                    0,
                    1
                );

                // Curva cúbica suave.
                double eased = progress < 0.5
                    ? 4 * Math.Pow(progress, 3)
                    : 1 - Math.Pow(-2 * progress + 2, 3) / 2;

                var currentBounds = new Rect(
                    Lerp(startBounds.Left, targetBounds.Left, eased),
                    Lerp(startBounds.Top, targetBounds.Top, eased),
                    Lerp(startBounds.Width, targetBounds.Width, eased),
                    Lerp(startBounds.Height, targetBounds.Height, eased)
                );

                SetWindowBounds(window, currentBounds);

                if (progress >= 1)
                {
                    SetWindowBounds(window, targetBounds);
                    completion.TrySetResult(true);
                }
            }
            catch (Exception ex)
            {
                completion.TrySetException(ex);
            }
        };

        try
        {
            CompositionTarget.Rendering += renderingHandler;

            await completion.Task;
        }
        finally
        {
            CompositionTarget.Rendering -= renderingHandler;
            stopwatch.Stop();
        }
    }

    private static double Lerp(double start, double end, double amount)
    {
        return start + (end - start) * amount;
    }
}
