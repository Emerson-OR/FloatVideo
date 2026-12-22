using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

using FloatVideo.Poc.Interop;
using FloatVideo.Poc.Models;

namespace FloatVideo.Poc.Services;

public sealed class OpacityManager
{
    private readonly object sync = new();
    private readonly WindowManager windowManager = new();

    private Snapshot? snapshot;
    private System.Threading.Timer? maintenanceTimer;
    private int? desiredOpacity;

    public int? RequestedOpacity
    {
        get
        {
            lock (sync)
            {
                return desiredOpacity;
            }
        }
    }

    private sealed record Snapshot(
        WindowInfo Window,
        bool WasLayered,
        uint ColorKey,
        byte Alpha,
        uint Flags
    );

    public (
        int WindowCount,
        bool Active,
        bool CanControl,
        int? Opacity
    ) GetStatus()
    {
        lock (sync)
        {
            return GetStatusCore();
        }
    }

    private (
        int WindowCount,
        bool Active,
        bool CanControl,
        int? Opacity
    ) GetStatusCore()
    {
        EnsurePlatform();

        DiscardLostTarget();

        var windows =
            windowManager.GetPictureInPictureWindows();

        bool active = snapshot is not null;

        if (windows.Count != 1)
        {
            return (
                windows.Count,
                active,
                false,
                null
            );
        }

        var window = windows[0];

        if (!IsSameWindow(window) ||
            (snapshot is not null &&
             !Matches(snapshot.Window, window)))
        {
            return (1, active, false, null);
        }

        var current = Capture(window);

        int opacity =
            (current.Flags & Win32.LWA_ALPHA) != 0
                ? (int)Math.Round(current.Alpha * 100.0 / 255)
                : 100;

        return (1, active, true, opacity);
    }

    public void SetOpacity(int percentage)
    {
        lock (sync)
        {
            ApplyOpacity(FindUniqueWindow(), percentage);
            desiredOpacity = percentage;
            maintenanceTimer ??= new System.Threading.Timer(
                _ => MaintainOpacity(),
                null,
                TimeSpan.FromMilliseconds(10),
                TimeSpan.FromMilliseconds(10)
            );
        }
    }

    private void MaintainOpacity()
    {
        lock (sync)
        {
            if (snapshot is null || desiredOpacity is null)
            {
                return;
            }

            if (!IsSameWindow(snapshot.Window))
            {
                snapshot = null;
                StopMaintenance();
                return;
            }

            try
            {
                var current = Capture(snapshot.Window);
                byte alpha = (byte)Math.Round(
                    desiredOpacity.Value * 255.0 / 100.0
                );

                if (!current.WasLayered ||
                    (current.Flags & Win32.LWA_ALPHA) == 0 ||
                    current.Alpha != alpha)
                {
                    ApplyOpacity(snapshot.Window, desiredOpacity.Value);
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(
                    $"Opacity maintenance failed: {ex.Message}"
                );
                StopMaintenance();
            }
        }
    }

    private void StopMaintenance()
    {
        desiredOpacity = null;
        maintenanceTimer?.Dispose();
        maintenanceTimer = null;
    }

    private void ApplyOpacity(
        WindowInfo window,
        int percentage
    )
    {
        EnsurePlatform();

        if (percentage < 5 || percentage > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(percentage)
            );
        }

        DiscardLostTarget();

        if (!IsSameWindow(window))
        {
            throw new InvalidOperationException(
                "PiP window is no longer available."
            );
        }

        if (snapshot is not null &&
            !Matches(snapshot.Window, window))
        {
            throw new InvalidOperationException(
                "Restore the previous window first."
            );
        }

        snapshot ??= Capture(window);

        var original = snapshot;
        IntPtr handle = window.Handle;

        try
        {
            long style = ReadStyle(handle);

            if ((style & Win32.WS_EX_LAYERED) == 0)
            {
                WriteStyle(
                    handle,
                    style | Win32.WS_EX_LAYERED
                );
            }

            byte alpha = (byte)Math.Round(
                percentage * 255.0 / 100.0
            );

            bool success =
                Win32.SetLayeredWindowAttributes(
                    handle,
                    original.ColorKey,
                    alpha,
                    original.Flags | Win32.LWA_ALPHA
                );

            if (!success)
            {
                throw new Win32Exception(
                    Marshal.GetLastPInvokeError()
                );
            }
        }
        catch (Exception applyError)
        {
            try
            {
                RestoreOpacity();
            }
            catch (Exception restoreError)
            {
                throw new AggregateException(
                    "Opacity change and restoration failed.",
                    applyError,
                    restoreError
                );
            }

            throw;
        }
    }

    public bool RestoreOpacity()
    {
        lock (sync)
        {
            return RestoreOpacityCore();
        }
    }

    private bool RestoreOpacityCore()
    {
        StopMaintenance();

        if (snapshot is null)
        {
            return false;
        }

        var original = snapshot;

        if (!IsSameWindow(original.Window))
        {
            snapshot = null;
            return false;
        }

        IntPtr handle = original.Window.Handle;

        long style = ReadStyle(handle);

        if (original.WasLayered)
        {
            if ((style & Win32.WS_EX_LAYERED) == 0)
            {
                WriteStyle(
                    handle,
                    style | Win32.WS_EX_LAYERED
                );
            }

            bool success =
                Win32.SetLayeredWindowAttributes(
                    handle,
                    original.ColorKey,
                    original.Alpha,
                    original.Flags
                );

            if (!success)
            {
                throw new Win32Exception(
                    Marshal.GetLastPInvokeError()
                );
            }
        }
        else if ((style & Win32.WS_EX_LAYERED) != 0)
        {
            WriteStyle(
                handle,
                style & ~Win32.WS_EX_LAYERED
            );
        }

        snapshot = null;

        return true;
    }

    public async Task PreviewAsync(
        WindowInfo window,
        int percentage,
        int seconds,
        CancellationToken cancellationToken = default
    )
    {
        DiscardLostTarget();

        if (snapshot is not null)
        {
            throw new InvalidOperationException(
                "An opacity session is already active."
            );
        }

        if (!Matches(FindUniqueWindow(), window))
        {
            throw new InvalidOperationException(
                "Invalid PiP window."
            );
        }

        cancellationToken.ThrowIfCancellationRequested();

        ApplyOpacity(window, percentage);

        try
        {
            Console.WriteLine(
                $"Opacidad aplicada: {percentage}%"
            );

            await Task.Delay(
                TimeSpan.FromSeconds(seconds),
                cancellationToken
            );
        }
        finally
        {
            bool restored = RestoreOpacity();

            Console.WriteLine(
                restored
                    ? "Configuracion original restaurada."
                    : "La ventana ya no esta disponible."
            );
        }
    }

    private WindowInfo FindUniqueWindow()
    {
        var windows =
            windowManager.GetPictureInPictureWindows();

        if (windows.Count != 1)
        {
            throw new InvalidOperationException(
                $"Exactly one PiP window is required. Found: {windows.Count}."
            );
        }

        return windows[0];
    }

    private void DiscardLostTarget()
    {
        if (snapshot is not null &&
            !IsSameWindow(snapshot.Window))
        {
            snapshot = null;
            StopMaintenance();
        }
    }

    private static Snapshot Capture(WindowInfo window)
    {
        long style = ReadStyle(window.Handle);

        bool layered =
            (style & Win32.WS_EX_LAYERED) != 0;

        uint colorKey = 0;
        byte alpha = 255;
        uint flags = 0;

        if (layered)
        {
            bool success =
                Win32.GetLayeredWindowAttributes(
                    window.Handle,
                    out colorKey,
                    out alpha,
                    out flags
                );

            if (!success)
            {
                throw new InvalidOperationException(
                    "Could not read existing window attributes."
                );
            }
        }

        return new Snapshot(
            window,
            layered,
            colorKey,
            alpha,
            flags
        );
    }

    private static bool Matches(
        WindowInfo first,
        WindowInfo second
    )
    {
        return first.Handle == second.Handle &&
               first.ProcessId == second.ProcessId;
    }

    private static void EnsurePlatform()
    {
        if (!OperatingSystem.IsWindows() ||
            IntPtr.Size != 8)
        {
            throw new PlatformNotSupportedException(
                "Windows x64 is required."
            );
        }
    }

    private static long ReadStyle(IntPtr handle)
    {
        Marshal.SetLastPInvokeError(0);

        IntPtr result = Win32.GetWindowLongPtr(
            handle,
            Win32.GWL_EXSTYLE
        );

        int error = Marshal.GetLastPInvokeError();

        if (result == IntPtr.Zero && error != 0)
        {
            throw new Win32Exception(error);
        }

        return result.ToInt64();
    }

    private static void WriteStyle(
        IntPtr handle,
        long style
    )
    {
        Marshal.SetLastPInvokeError(0);

        IntPtr result = Win32.SetWindowLongPtr(
            handle,
            Win32.GWL_EXSTYLE,
            new IntPtr(style)
        );

        int error = Marshal.GetLastPInvokeError();

        if (result == IntPtr.Zero && error != 0)
        {
            throw new Win32Exception(error);
        }
    }

    private static bool IsSameWindow(WindowInfo window)
    {
        if (!Win32.IsWindow(window.Handle))
        {
            return false;
        }

        Win32.GetWindowThreadProcessId(
            window.Handle,
            out uint processId
        );

        if (processId != window.ProcessId)
        {
            return false;
        }

        var title = new StringBuilder(1024);
        var className = new StringBuilder(256);

        Win32.GetWindowText(
            window.Handle,
            title,
            title.Capacity
        );

        Win32.GetClassName(
            window.Handle,
            className,
            className.Capacity
        );

        return title.ToString() == window.Title &&
               className.ToString() == window.ClassName;
    }
}
