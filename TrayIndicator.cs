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
        int size = SystemInformation.SmallIconSize.Width;
        if (icon is null || icon.Width != size || displayedPercent != percent || displayedColor != color)
        {
            Icon next = DrawIcon(percent, color, size);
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

    internal static Icon DrawIcon(int? percent, Color color, int size = 32)
    {
        const float canvas = 32;
        const float top = 2;
        const float bottom = 30;
        const int resolution = 128; // Supersample the curves before scaling to the tray size.
        using var bitmap = new Bitmap(resolution, resolution);
        using var graphics = Graphics.FromImage(bitmap);
        using var brush = new SolidBrush(color);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        // Keep the outline, fill and wheel on the same pixel grid.
        graphics.PixelOffsetMode = PixelOffsetMode.Half;
        graphics.ScaleTransform(resolution / canvas, resolution / canvas);
        using var mouse = new GraphicsPath();
        mouse.AddArc(6, top, 20, 20, 180, 180);
        mouse.AddArc(6, bottom - 20, 20, 20, 0, 180);
        mouse.CloseFigure();

        float fillHeight = (bottom - top) * percent.GetValueOrDefault() / 100;
        float fillTop = bottom - fillHeight;
        if (percent is > 0)
        {
            graphics.SetClip(new RectangleF(0, fillTop, canvas, fillHeight));
            graphics.FillPath(brush, mouse);
            graphics.ResetClip();
        }
        else if (!percent.HasValue)
        {
            graphics.FillRectangle(brush, 12, 15, 8, 2);
        }

        using var pen = new Pen(color, 2.2f);
        graphics.DrawPath(pen, mouse);

        // Reverse the wheel at its midpoint. The rim keeps it distinct across the fill edge.
        var wheel = new RectangleF(14, 6, 4, 6);
        bool filled = fillTop <= wheel.Top + wheel.Height / 2;
        Brush contrast = color.GetBrightness() > 0.5f ? Brushes.Black : Brushes.White;
        graphics.FillRoundedRectangle(filled ? brush : contrast, RectangleF.Inflate(wheel, 1, 1), new SizeF(3, 3));
        graphics.FillRoundedRectangle(filled ? contrast : brush, wheel, new SizeF(2, 2));

        using var scaled = new Bitmap(size, size);
        using var output = Graphics.FromImage(scaled);
        output.PixelOffsetMode = PixelOffsetMode.Half;
        output.InterpolationMode = InterpolationMode.HighQualityBicubic;
        output.DrawImage(bitmap, 0, 0, size, size);
        nint handle = scaled.GetHicon();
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
