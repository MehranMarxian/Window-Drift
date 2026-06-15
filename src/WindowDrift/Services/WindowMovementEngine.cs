using System.Diagnostics;
using System.Text;
using WindowDrift.Models;

namespace WindowDrift.Services;

public sealed class WindowMovementEngine : IDisposable
{
    private const double FrameSeconds = 0.025;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly Random _random = new();
    private readonly int _ownProcessId = Environment.ProcessId;
    private readonly Dictionary<IntPtr, MovingWindow> _windows = [];
    private static readonly HashSet<string> BlockedSystemProcesses = new(StringComparer.OrdinalIgnoreCase)
    {
        "applicationframehost.exe",
        "dwm.exe",
        "lockapp.exe",
        "searchhost.exe",
        "shellexperiencehost.exe",
        "startmenuexperiencehost.exe",
        "textinputhost.exe"
    };

    private static readonly HashSet<string> BlockedWindowClasses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Progman",
        "WorkerW",
        "Shell_TrayWnd",
        "Shell_SecondaryTrayWnd",
        "Windows.UI.Core.CoreWindow"
    };
    private AppSettings _settings;
    private bool _isDrifting;
    private DateTime _lastDirectionChangeUtc = DateTime.UtcNow;

    public WindowMovementEngine(AppSettings settings)
    {
        _settings = settings.Clone();
        _timer = new System.Windows.Forms.Timer { Interval = 25 };
        _timer.Tick += OnTick;
        _timer.Start();
    }

    public bool IsDrifting => _isDrifting;

    public event EventHandler<bool>? DriftingChanged;

    public void ApplySettings(AppSettings settings)
    {
        bool shouldStop = _isDrifting &&
            (!settings.Enabled || settings.RestoreOriginalPositions != _settings.RestoreOriginalPositions);

        if (shouldStop)
        {
            StopDrifting(restorePositions: _settings.RestoreOriginalPositions);
        }

        _settings = settings.Clone();
    }

    public void StopNow()
    {
        StopDrifting(restorePositions: _settings.RestoreOriginalPositions);
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Dispose();
        StopDrifting(restorePositions: _settings.RestoreOriginalPositions);
    }

    private void OnTick(object? sender, EventArgs e)
    {
        TimeSpan idleTime = GetIdleTime();
        bool shouldDrift = _settings.Enabled &&
            idleTime >= TimeSpan.FromSeconds(_settings.IdleDelaySeconds);

        if (!shouldDrift)
        {
            if (_isDrifting)
            {
                StopDrifting(restorePositions: _settings.RestoreOriginalPositions);
            }

            return;
        }

        if (!_isDrifting)
        {
            StartDrifting();
        }

        MoveWindows();
    }

    private void StartDrifting()
    {
        _windows.Clear();
        HashSet<string> exclusions = _settings.ExcludedProcesses
            .Select(AppSettings.NormalizeProcessName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        NativeMethods.EnumWindows((windowHandle, _) =>
        {
            try
            {
                if (!IsEligibleWindow(windowHandle, exclusions) ||
                    !NativeMethods.GetWindowRect(windowHandle, out NativeMethods.Rect rectangle))
                {
                    return true;
                }

                NativeMethods.Rect workArea = GetWorkArea(windowHandle);
                if (!CanFitInside(rectangle, workArea, _settings.BouncePadding))
                {
                    return true;
                }

                double angle = GetStartingAngle();
                double speed = GetModeSpeed();
                _windows[windowHandle] = new MovingWindow(
                    rectangle,
                    rectangle.Left,
                    rectangle.Top,
                    Math.Cos(angle) * speed,
                    Math.Sin(angle) * speed);
            }
            catch
            {
                // One inaccessible window should not interrupt the rest of the desktop.
            }

            return true;
        }, IntPtr.Zero);

        _isDrifting = true;
        _lastDirectionChangeUtc = DateTime.UtcNow;
        DriftingChanged?.Invoke(this, true);
    }

    private void MoveWindows()
    {
        if (_settings.ArtisticMode == ArtisticMode.RandomDrift &&
            DateTime.UtcNow - _lastDirectionChangeUtc > TimeSpan.FromSeconds(4))
        {
            NudgeRandomDirections();
            _lastDirectionChangeUtc = DateTime.UtcNow;
        }

        foreach ((IntPtr handle, MovingWindow movingWindow) in _windows.ToArray())
        {
            try
            {
                if (!NativeMethods.IsWindow(handle) ||
                    !NativeMethods.IsWindowVisible(handle) ||
                    NativeMethods.IsIconic(handle) ||
                    NativeMethods.IsZoomed(handle))
                {
                    _windows.Remove(handle);
                    continue;
                }

                NativeMethods.Rect workArea = GetWorkArea(handle);
                int padding = _settings.BouncePadding;
                double minX = workArea.Left + padding;
                double minY = workArea.Top + padding;
                double maxX = workArea.Right - padding - movingWindow.Original.Width;
                double maxY = workArea.Bottom - padding - movingWindow.Original.Height;

                if (maxX < minX || maxY < minY)
                {
                    _windows.Remove(handle);
                    continue;
                }

                movingWindow.X += movingWindow.VelocityX * FrameSeconds;
                movingWindow.Y += movingWindow.VelocityY * FrameSeconds;

                if (movingWindow.X <= minX || movingWindow.X >= maxX)
                {
                    movingWindow.X = Math.Clamp(movingWindow.X, minX, maxX);
                    movingWindow.VelocityX *= -1;
                }

                if (movingWindow.Y <= minY || movingWindow.Y >= maxY)
                {
                    movingWindow.Y = Math.Clamp(movingWindow.Y, minY, maxY);
                    movingWindow.VelocityY *= -1;
                }

                NativeMethods.SetWindowPos(
                    handle,
                    IntPtr.Zero,
                    (int)Math.Round(movingWindow.X),
                    (int)Math.Round(movingWindow.Y),
                    0,
                    0,
                    NativeMethods.SwpNoSize |
                    NativeMethods.SwpNoZOrder |
                    NativeMethods.SwpNoActivate |
                    NativeMethods.SwpAsyncWindowPos);
            }
            catch
            {
                _windows.Remove(handle);
            }
        }
    }

    private void StopDrifting(bool restorePositions)
    {
        if (!_isDrifting)
        {
            return;
        }

        if (restorePositions)
        {
            foreach ((IntPtr handle, MovingWindow movingWindow) in _windows)
            {
                try
                {
                    if (NativeMethods.IsWindow(handle) && !NativeMethods.IsIconic(handle))
                    {
                        NativeMethods.SetWindowPos(
                            handle,
                            IntPtr.Zero,
                            movingWindow.Original.Left,
                            movingWindow.Original.Top,
                            0,
                            0,
                            NativeMethods.SwpNoSize |
                            NativeMethods.SwpNoZOrder |
                            NativeMethods.SwpNoActivate |
                            NativeMethods.SwpAsyncWindowPos);
                    }
                }
                catch
                {
                    // A window may close or become inaccessible while the user is away.
                }
            }
        }

        _windows.Clear();
        _isDrifting = false;
        DriftingChanged?.Invoke(this, false);
    }

    private bool IsEligibleWindow(IntPtr handle, HashSet<string> exclusions)
    {
        if (handle == IntPtr.Zero ||
            handle == NativeMethods.GetShellWindow() ||
            handle == NativeMethods.GetDesktopWindow() ||
            !NativeMethods.IsWindowVisible(handle) ||
            NativeMethods.IsIconic(handle) ||
            NativeMethods.IsZoomed(handle) ||
            NativeMethods.IsHungAppWindow(handle) ||
            NativeMethods.GetAncestor(handle, NativeMethods.GaRootOwner) != handle)
        {
            return false;
        }

        StringBuilder className = new(256);
        if (NativeMethods.GetClassName(handle, className, className.Capacity) > 0 &&
            BlockedWindowClasses.Contains(className.ToString()))
        {
            return false;
        }

        long style = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GwlStyle).ToInt64();
        long extendedStyle = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GwlExStyle).ToInt64();
        if ((style & NativeMethods.WsChild) != 0 ||
            (extendedStyle & (NativeMethods.WsExToolWindow | NativeMethods.WsExNoActivate)) != 0)
        {
            return false;
        }

        if (NativeMethods.DwmGetWindowAttribute(
                handle,
                NativeMethods.DwmwaCloaked,
                out int cloaked,
                sizeof(int)) == 0 && cloaked != 0)
        {
            return false;
        }

        NativeMethods.GetWindowThreadProcessId(handle, out uint processId);
        if (processId == 0 || processId == _ownProcessId)
        {
            return false;
        }

        string processName;
        try
        {
            using Process process = Process.GetProcessById((int)processId);
            processName = AppSettings.NormalizeProcessName(process.ProcessName);
        }
        catch
        {
            return false;
        }

        if (exclusions.Contains(processName) || BlockedSystemProcesses.Contains(processName))
        {
            return false;
        }

        if (!NativeMethods.GetWindowRect(handle, out NativeMethods.Rect rectangle) ||
            rectangle.Width <= 0 ||
            rectangle.Height <= 0)
        {
            return false;
        }

        NativeMethods.Rect monitorArea = GetMonitorArea(handle);
        const int fullscreenTolerance = 2;
        bool isFullscreen =
            rectangle.Left <= monitorArea.Left + fullscreenTolerance &&
            rectangle.Top <= monitorArea.Top + fullscreenTolerance &&
            rectangle.Right >= monitorArea.Right - fullscreenTolerance &&
            rectangle.Bottom >= monitorArea.Bottom - fullscreenTolerance;

        return !isFullscreen;
    }

    private NativeMethods.Rect GetWorkArea(IntPtr handle)
    {
        return GetMonitorInfo(handle).WorkArea;
    }

    private NativeMethods.Rect GetMonitorArea(IntPtr handle)
    {
        return GetMonitorInfo(handle).Monitor;
    }

    private static NativeMethods.MonitorInfo GetMonitorInfo(IntPtr handle)
    {
        IntPtr monitor = NativeMethods.MonitorFromWindow(handle, NativeMethods.MonitorDefaultToNearest);
        NativeMethods.MonitorInfo info = new() { Size = System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.MonitorInfo>() };
        if (monitor == IntPtr.Zero || !NativeMethods.GetMonitorInfo(monitor, ref info))
        {
            throw new InvalidOperationException("The window monitor could not be read.");
        }

        return info;
    }

    private static bool CanFitInside(
        NativeMethods.Rect window,
        NativeMethods.Rect workArea,
        int padding)
    {
        return window.Width <= workArea.Width - (padding * 2) &&
            window.Height <= workArea.Height - (padding * 2);
    }

    private TimeSpan GetIdleTime()
    {
        NativeMethods.LastInputInfo inputInfo = new()
        {
            Size = (uint)System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.LastInputInfo>()
        };

        if (!NativeMethods.GetLastInputInfo(ref inputInfo))
        {
            return TimeSpan.Zero;
        }

        uint elapsedMilliseconds = unchecked((uint)Environment.TickCount - inputInfo.Time);
        return TimeSpan.FromMilliseconds(elapsedMilliseconds);
    }

    private double GetModeSpeed()
    {
        double baseSpeed = (double)_settings.MovementSpeed;
        return _settings.ArtisticMode == ArtisticMode.SlowDrift ? baseSpeed * 0.65 : baseSpeed;
    }

    private double GetStartingAngle()
    {
        if (_settings.ArtisticMode == ArtisticMode.SlowDrift)
        {
            double direction = _random.Next(0, 2) == 0 ? 1 : -1;
            return direction > 0
                ? DegreesToRadians(_random.Next(15, 36))
                : DegreesToRadians(_random.Next(145, 166));
        }

        return _random.NextDouble() * Math.PI * 2;
    }

    private void NudgeRandomDirections()
    {
        foreach (MovingWindow window in _windows.Values)
        {
            double currentAngle = Math.Atan2(window.VelocityY, window.VelocityX);
            double nudge = DegreesToRadians(_random.Next(-18, 19));
            double speed = GetModeSpeed();
            window.VelocityX = Math.Cos(currentAngle + nudge) * speed;
            window.VelocityY = Math.Sin(currentAngle + nudge) * speed;
        }
    }

    private static double DegreesToRadians(double degrees)
    {
        return degrees * Math.PI / 180;
    }

    private sealed class MovingWindow(
        NativeMethods.Rect original,
        double x,
        double y,
        double velocityX,
        double velocityY)
    {
        public NativeMethods.Rect Original { get; } = original;

        public double X { get; set; } = x;

        public double Y { get; set; } = y;

        public double VelocityX { get; set; } = velocityX;

        public double VelocityY { get; set; } = velocityY;
    }
}
