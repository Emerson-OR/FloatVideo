using System.Diagnostics;
using System.Text;
using FloatVideo.Poc.Interop;
using FloatVideo.Poc.Models;

namespace FloatVideo.Poc.Services;

public sealed class WindowManager
{
    public IReadOnlyList<WindowInfo> GetOperaWindows()
    {
        var windows = new List<WindowInfo>();

        Win32.EnumWindows((hWnd, _) =>
        {
            if (!Win32.IsWindowVisible(hWnd))
                return true;

            Win32.GetWindowThreadProcessId(
                hWnd,
                out uint processId
            );

            if (processId == 0)
                return true;

            try
            {
                using var process = Process.GetProcessById(
                    (int)processId
                );

                if (!string.Equals(
                    process.ProcessName,
                    "opera",
                    StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                var title = new StringBuilder(1024);
                var className = new StringBuilder(256);

                Win32.GetWindowText(
                    hWnd,
                    title,
                    title.Capacity
                );

                Win32.GetClassName(
                    hWnd,
                    className,
                    className.Capacity
                );

                windows.Add(new WindowInfo(
                    hWnd,
                    title.ToString(),
                    className.ToString(),
                    processId,
                    process.ProcessName
                ));
            }
            catch (ArgumentException)
            {
                // El proceso pudo finalizar durante la consulta.
            }
            catch (InvalidOperationException)
            {
                // El proceso ya no está disponible.
            }
            catch (System.ComponentModel.Win32Exception)
            {
                // No se pudo consultar el proceso.
            }

            return true;

        }, IntPtr.Zero);

        return windows.AsReadOnly();
    }
    public IReadOnlyList<WindowInfo> GetPictureInPictureWindows()
    {
        return GetOperaWindows()
            .Where(IsPictureInPictureWindow)
            .ToList()
            .AsReadOnly();
    }

    private static bool IsPictureInPictureWindow(
        WindowInfo window)
    {
        bool validProcess = string.Equals(
            window.ProcessName,
            "opera",
            StringComparison.OrdinalIgnoreCase
        );

        bool validClass = string.Equals(
            window.ClassName,
            "Chrome_WidgetWin_1",
            StringComparison.Ordinal
        );

        bool validTitle =
            string.Equals(
                window.Title.Trim(),
                "Imagen sobre imagen",
                StringComparison.OrdinalIgnoreCase
            )
            ||
            string.Equals(
                window.Title.Trim(),
                "Picture-in-Picture",
                StringComparison.OrdinalIgnoreCase
            )
            ||
            string.Equals(
                window.Title.Trim(),
                "FloatVideo Picture-in-Picture",
                StringComparison.OrdinalIgnoreCase
            );

        return validProcess && validClass && validTitle;
    }
}
