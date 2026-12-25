using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KeyVault.Services;

/// <summary>
/// Excludes a window from screen capture (screenshots, screen sharing and
/// recording) so API keys shown on screen are not captured by other apps.
/// The window still renders normally on the physical display.
/// </summary>
internal static class WindowCaptureProtection
{
    // WDA_EXCLUDEFROMCAPTURE: window is visible on screen but omitted from captures.
    private const uint ExcludeFromCapture = 0x00000011;

    public static void Apply(Form form)
    {
        ArgumentNullException.ThrowIfNull(form);

        if (form.IsHandleCreated)
        {
            SetWindowDisplayAffinity(form.Handle, ExcludeFromCapture);
        }

        form.HandleCreated += (_, _) => SetWindowDisplayAffinity(form.Handle, ExcludeFromCapture);
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint dwAffinity);
}
