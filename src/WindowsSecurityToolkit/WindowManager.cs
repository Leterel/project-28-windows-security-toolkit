using System;
using System.Drawing;
using System.Windows.Forms;

namespace WindowsSecurityToolkit;

internal static class WindowManager
{
    public static void Initialize(Form form)
    {
        Rectangle area = Screen.PrimaryScreen.WorkingArea;

        form.WindowState = FormWindowState.Normal;
        form.StartPosition = FormStartPosition.Manual;
        form.MinimumSize = Size.Empty;
        form.MaximumSize = Size.Empty;

        int width = Math.Min(1920, area.Width);
        int height = Math.Min(1080, area.Height);

        form.Bounds = new Rectangle(
            area.Left + (area.Width - width) / 2,
            area.Top + (area.Height - height) / 2,
            width,
            height);
    }
}
