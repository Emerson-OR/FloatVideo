using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

using FloatVideo.Poc.Interop;
using FloatVideo.Poc.Models;

namespace FloatVideo.Poc.Services;

public sealed class OpacityManager
{
    public async Task PreviewAsync(
        WindowInfo window,
        int percentage,
        int seconds,
        CancellationToken cancellationToken = default
    )
    {
        if (IntPtr.Size != 8)
        {
            throw new PlatformNotSupportedException(
                "Esta prueba requiere Windows x64."
            );
        }

        if (percentage < 5 || percentage > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(percentage)
            );
        }

        var manager = new WindowManager();

        bool validTarget = manager
            .GetPictureInPictureWindows()
            .Any(w =>
                w.Handle == window.Handle &&
                w.ProcessId == window.ProcessId
            );

        if (!validTarget || !IsSameWindow(window))
        {
            throw new InvalidOperationException(
                "La ventana PiP ya no está disponible."
            );
        }

        IntPtr handle = window.Handle;

        long originalStyle = ReadStyle(handle);

        bool wasLayered =
            (originalStyle & Win32.WS_EX_LAYERED) != 0;

        uint originalColorKey = 0;
        byte originalAlpha = 255;
        uint originalFlags = 0;

        if (wasLayered)
        {
            bool readable = Win32.GetLayeredWindowAttributes(
                handle,
                out originalColorKey,
                out originalAlpha,
                out originalFlags
            );

            if (!readable)
            {
                throw new InvalidOperationException(
                    "No se pudieron respaldar los atributos existentes."
                );
            }
        }

        byte alpha = (byte)Math.Round(
            percentage * 255.0 / 100.0
        );

        bool addedLayered = false;

        try
        {
            if (!wasLayered)
            {
                WriteStyle(
                    handle,
                    originalStyle | Win32.WS_EX_LAYERED
                );

                addedLayered = true;
            }

            bool success = Win32.SetLayeredWindowAttributes(
                handle,
                originalColorKey,
                alpha,
                originalFlags | Win32.LWA_ALPHA
            );

            if (!success)
            {
                throw new Win32Exception(
                    Marshal.GetLastPInvokeError()
                );
            }

            Console.WriteLine(
                $"Opacidad aplicada: {percentage}%"
            );

            Console.WriteLine($"Alpha: {alpha}");

            Console.WriteLine(
                $"Restauración automática en {seconds} segundos."
            );

            await Task.Delay(
                TimeSpan.FromSeconds(seconds),
                cancellationToken
            );
        }
        finally
        {
            if (IsSameWindow(window))
            {
                if (wasLayered)
                {
                    bool restored =
                        Win32.SetLayeredWindowAttributes(
                            handle,
                            originalColorKey,
                            originalAlpha,
                            originalFlags
                        );

                    if (!restored)
                    {
                        throw new Win32Exception(
                            Marshal.GetLastPInvokeError()
                        );
                    }
                }
                else if (addedLayered)
                {
                    long currentStyle = ReadStyle(handle);

                    WriteStyle(
                        handle,
                        currentStyle & ~Win32.WS_EX_LAYERED
                    );
                }

                Console.WriteLine(
                    "Configuración original restaurada."
                );
            }
            else
            {
                Console.WriteLine(
                    "La ventana cambió o dejó de existir."
                );
            }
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