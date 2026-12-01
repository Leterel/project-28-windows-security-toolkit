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
        form.MaximumSize = new Size(1920, 1080);

        int width = Math.Min(1920, area.Width);
        int height = Math.Min(1080, area.Height);

        form.Bounds = new Rectangle(
            area.Left + (area.Width - width) / 2,
            area.Top + (area.Height - height) / 2,
            width,
            height);

        bool adjusting = false;

        form.Move += (_, _) =>
        {
            if (adjusting || form.WindowState != FormWindowState.Normal)
                return;

            adjusting = true;

            try
            {
                Rectangle current = Screen.FromRectangle(form.Bounds).WorkingArea;

                int x = Math.Max(current.Left,
                    Math.Min(form.Left, current.Right - form.Width));

                int y = Math.Max(current.Top,
                    Math.Min(form.Top, current.Bottom - form.Height));

                if (form.Left != x || form.Top != y)
                    form.Location = new Point(x, y);
            }
            finally
            {
                adjusting = false;
            }
        };
    }
}
