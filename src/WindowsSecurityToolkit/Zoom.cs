using System;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;

namespace WindowsSecurityToolkit;

public sealed partial class SecurityForm
{
    private const int MinimumZoom = 1;
    private const int MaximumZoom = 10000;

    private int zoomPercent = 100;
    private bool zoomInitialized;
    private bool zoomUpdating;

    private readonly Dictionary<Control, Font> zoomFonts =
        new Dictionary<Control, Font>();

    private readonly Dictionary<Control, Font> activeZoomFonts =
        new Dictionary<Control, Font>();

    private readonly Dictionary<Control, Size> zoomSizes =
        new Dictionary<Control, Size>();

    private readonly Dictionary<Control, Padding> zoomMargins =
        new Dictionary<Control, Padding>();

    private readonly Dictionary<Control, Padding> zoomPadding =
        new Dictionary<Control, Padding>();

    private readonly Dictionary<RowStyle, float> zoomRows =
        new Dictionary<RowStyle, float>();

    private readonly Dictionary<ColumnStyle, float> zoomColumns =
        new Dictionary<ColumnStyle, float>();

    private readonly ToolStripStatusLabel zoomLabel =
        new ToolStripStatusLabel();

    private readonly ToolStripTextBox zoomInput =
        new ToolStripTextBox();

    private void InitializeZoom()
    {
        if (zoomInitialized)
            return;

        zoomInitialized = true;
        KeyPreview = true;

        var minus = new ToolStripButton("-");
        var plus = new ToolStripButton("+");
        var reset = new ToolStripButton("100 %");

        minus.Click += (_, _) => StepZoom(-1);
        plus.Click += (_, _) => StepZoom(1);
        reset.Click += (_, _) => ChangeZoom(100);

        zoomLabel.Text = "Zoom:";
        zoomInput.Text = "100";
        zoomInput.AutoSize = false;
        zoomInput.Width = 65;
        zoomInput.ToolTipText = "Zoom 1 bis 10000 Prozent";

        zoomInput.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter)
                return;

            int value;

            if (int.TryParse(
                zoomInput.Text.Trim().TrimEnd('%'),
                out value))
            {
                ChangeZoom(value);
            }

            zoomInput.Text = zoomPercent.ToString();

            e.Handled = true;
            e.SuppressKeyPress = true;
        };

        statusBar.Items.Add(new ToolStripSeparator());
        statusBar.Items.Add(zoomLabel);
        statusBar.Items.Add(minus);
        statusBar.Items.Add(zoomInput);
        statusBar.Items.Add(plus);
        statusBar.Items.Add(reset);

        CaptureZoomControls(zoomSurface);

        FormClosed += (_, _) =>
        {
            foreach (Font font in zoomFonts.Values)
                font.Dispose();

            foreach (Font font in activeZoomFonts.Values)
                font.Dispose();
        };
    }

    protected override bool ProcessCmdKey(
        ref Message msg,
        Keys keyData)
    {
        if ((keyData & Keys.Control) == Keys.Control)
        {
            Keys key = keyData & Keys.KeyCode;

            switch (key)
            {
                case Keys.Add:
                case Keys.Oemplus:
                    StepZoom(1);
                    return true;

                case Keys.Subtract:
                case Keys.OemMinus:
                    StepZoom(-1);
                    return true;

                case Keys.D0:
                case Keys.NumPad0:
                    ChangeZoom(100);
                    return true;
            }
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void StepZoom(int direction)
    {
        double factor = direction > 0
            ? 1.15
            : 1.0 / 1.15;

        int next = (int)Math.Round(
            zoomPercent * factor);

        if (next == zoomPercent)
            next += direction;

        ChangeZoom(next);
    }

    private void CaptureZoomControls(Control control)
    {
        if (zoomFonts.ContainsKey(control))
            return;

        zoomFonts[control] = (Font)control.Font.Clone();
        zoomSizes[control] = control.Size;
        zoomMargins[control] = control.Margin;
        zoomPadding[control] = control.Padding;

        control.BackColor = Color.White;
        control.ForeColor = Color.Black;

        control.MouseWheel += (_, e) =>
        {
            if ((ModifierKeys & Keys.Control) != Keys.Control)
                return;

            if (e is HandledMouseEventArgs handled)
                handled.Handled = true;

            if (e.Delta != 0)
                StepZoom(Math.Sign(e.Delta));
        };

        if (control is TableLayoutPanel table)
        {
            foreach (RowStyle row in table.RowStyles)
            {
                if (row.SizeType == SizeType.Absolute)
                    zoomRows[row] = row.Height;
            }

            foreach (ColumnStyle column in table.ColumnStyles)
            {
                if (column.SizeType == SizeType.Absolute)
                    zoomColumns[column] = column.Width;
            }
        }

        foreach (Control child in control.Controls)
            CaptureZoomControls(child);
    }

    private static int ScaleValue(
        int value,
        float factor)
    {
        return Math.Max(
            0,
            Math.Min(
                30000,
                (int)Math.Round(value * factor)));
    }

    private static Padding ScalePadding(
        Padding value,
        float factor)
    {
        return new Padding(
            ScaleValue(value.Left, factor),
            ScaleValue(value.Top, factor),
            ScaleValue(value.Right, factor),
            ScaleValue(value.Bottom, factor));
    }

    private Panel zoomViewport = null!;
    private SplitContainer zoomSurface = null!;

    private bool surfaceUpdating;

    private void UpdateZoomSurface()
    {
        if (surfaceUpdating ||
            zoomViewport == null ||
            zoomSurface == null ||
            zoomViewport.IsDisposed)
            return;

        surfaceUpdating = true;

        try
        {
            float factor = zoomPercent / 100f;

            int width = Math.Max(1,
                Math.Max(zoomViewport.ClientSize.Width, ScaleValue(zoomViewport.ClientSize.Width, factor)));

            int height = Math.Max(1,
                Math.Max(zoomViewport.ClientSize.Height, ScaleValue(zoomViewport.ClientSize.Height, factor)));

            zoomViewport.SuspendLayout();
            zoomSurface.SuspendLayout();

            try
            {
                zoomViewport.AutoScrollPosition = Point.Empty;

                zoomSurface.Panel1MinSize = 0;
                zoomSurface.Panel2MinSize = 0;

                zoomSurface.SplitterWidth =
                    6;

                zoomSurface.Size = new Size(
                    Math.Max(width, zoomSurface.SplitterWidth + 2),
                    height);

                zoomSurface.Location = Point.Empty;

                int distance = ScaleValue(
                    Math.Min(360, zoomViewport.Width / 3),
                    factor);

                zoomSurface.SplitterDistance = Math.Max(
                    0,
                    Math.Min(distance,
                        zoomSurface.Width -
                        zoomSurface.SplitterWidth));

                zoomViewport.AutoScrollMinSize =
                    zoomSurface.Size;
            }
            finally
            {
                zoomSurface.ResumeLayout(true);
                zoomViewport.ResumeLayout(true);
            }
        }
        finally
        {
            surfaceUpdating = false;
        }
    }

    private void ChangeZoom(int requested)
    {
        if (!zoomInitialized || zoomUpdating)
            return;

        int next = Math.Max(
            MinimumZoom,
            Math.Min(MaximumZoom, requested));

        if (next == zoomPercent)
        {
            zoomInput.Text = next.ToString();
            return;
        }

        zoomUpdating = true;

        var suspended = new List<Control>();

        try
        {
            foreach (var item in zoomFonts)
            {
                if (item.Key.IsDisposed)
                    continue;

                item.Key.SuspendLayout();
                suspended.Add(item.Key);
            }

            float factor = next / 100f;

            foreach (var item in zoomFonts)
            {
                Control control = item.Key;

                if (control.IsDisposed ||
                    control == this ||
                    control == zoomViewport ||
                    control == statusBar)
                    continue;

                Font baseline = item.Value;

                Font newFont = new Font(
                    baseline.FontFamily,
                    Math.Max(1f,
                        Math.Min(1200f,
                            baseline.Size * factor)),
                    baseline.Style,
                    baseline.Unit);

                Font previous;
                activeZoomFonts.TryGetValue(
                    control, out previous);

                control.Font = newFont;
                activeZoomFonts[control] = newFont;

                if (previous != null)
                    previous.Dispose();

                if (control is TableLayoutPanel dashboard &&
                    dashboard.ColumnCount == 4 &&
                    dashboard.RowCount == 1)
                {
                    dashboard.MinimumSize = new Size(
                        ScaleValue(960, factor), 0);
                }

                control.Margin = ScalePadding(
                    zoomMargins[control], factor);

                control.Padding = ScalePadding(
                    zoomPadding[control], factor);

                if (control.Parent == menu)
                {
                    control.Height = Math.Max(1,
                        ScaleValue(
                            zoomSizes[control].Height,
                            factor));
                }
            }

            foreach (var item in zoomRows)
            {
                item.Key.Height = Math.Max(1,
                    Math.Min(30000,
                        item.Value * factor));
            }

            foreach (var item in zoomColumns)
            {
                item.Key.Width = Math.Max(1,
                    Math.Min(30000,
                        item.Value * factor));
            }

            zoomPercent = next;
            zoomInput.Text = next.ToString();

            UpdateZoomSurface();
        }
        finally
        {
            try
            {
                for (int i = suspended.Count - 1; i >= 0; i--)
                    suspended[i].ResumeLayout(true);

                Invalidate(true);
            }
            finally
            {
                zoomUpdating = false;
            }
        }
    }
}
