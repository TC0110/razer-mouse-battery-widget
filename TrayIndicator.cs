using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RazerWidget;

internal sealed class TrayIndicator : IDisposable
{
    private readonly NotifyIcon tray = new();
    private readonly ContextMenuStrip menu = new();
    private readonly ToolStripItem reading;
    private Icon? icon;
    private int? displayedPercent;
    private Color displayedColor;
    internal event EventHandler? ExitClicked;

    internal TrayIndicator()
    {
        reading = menu.Items.Add("DeathAdder V3 HyperSpeed");
        reading.Enabled = false;
        menu.Items.Add("Exit", null, (_, _) => ExitClicked?.Invoke(this, EventArgs.Empty));
        tray.ContextMenuStrip = menu;
    }

    internal void Show(bool visible, int? percent)
    {
        if (!visible)
        {
            tray.Visible = false;
            return;
        }

        bool lightTaskbar = Registry.GetValue(
            @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
            "SystemUsesLightTheme", 0) is 1;
        Color color = SystemInformation.HighContrast ? SystemColors.WindowText : lightTaskbar ? Color.Black : Color.White;
        if (icon is null || displayedPercent != percent || displayedColor != color)
        {
            Icon next = DrawIcon(percent, color);
            tray.Icon = next;
            icon?.Dispose();
            icon = next;
            displayedPercent = percent;
            displayedColor = color;
            string value = percent is int level ? $"{level}%" : "Battery level unavailable";
            tray.Text = $"DeathAdder V3 HyperSpeed · {value}";
            reading.Text = tray.Text;
        }
        tray.Visible = true;
    }

    internal static Icon DrawIcon(int? percent, Color color)
    {
        const int size = 32;
        const float top = 2;
        const float bottom = 30;
        using var bitmap = new Bitmap(size, size);
        using var graphics = Graphics.FromImage(bitmap);
        using var brush = new SolidBrush(color);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var mouse = new GraphicsPath();
        mouse.AddArc(6, top, 20, 20, 180, 180);
        mouse.AddArc(6, bottom - 20, 20, 20, 0, 180);
        mouse.CloseFigure();

        if (percent is > 0)
        {
            float fillHeight = (bottom - top) * percent.Value / 100;
            using var fill = (GraphicsPath)mouse.Clone();
            // The alternate fill rule keeps the wheel transparent as the charge rises behind it.
            fill.AddRoundedRectangle(new RectangleF(14.1f, 6.4f, 3.8f, 5.4f), new SizeF(1.7f, 1.7f));
            graphics.SetClip(new RectangleF(0, bottom - fillHeight, size, fillHeight));
            graphics.FillPath(brush, fill);
            graphics.ResetClip();
        }
        else if (!percent.HasValue)
        {
            graphics.FillRectangle(brush, 12, 15, 8, 2);
        }

        using var pen = new Pen(color, 2.2f);
        graphics.DrawPath(pen, mouse);

        nint handle = bitmap.GetHicon();
        try
        {
            using var borrowed = Icon.FromHandle(handle);
            return (Icon)borrowed.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    public void Dispose()
    {
        tray.Dispose();
        menu.Dispose();
        icon?.Dispose();
    }

    [DllImport("user32")]
    private static extern bool DestroyIcon(nint icon);
}
