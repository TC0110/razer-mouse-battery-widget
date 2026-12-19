using System.Diagnostics;
using RazerWidget;

internal static class Tests
{
    [STAThread]
    private static void Main(string[] args)
    {
        if (args is ["--preview", var path]) { Preview.Save(path); return; }
        TestReports();
        TestIcon();
        SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
        TestEvents();
        TestCancelledReading();
        Console.WriteLine("All four test groups passed (protocol, icon, events, cancellation).");
    }

    private static void TestIcon()
    {
        foreach (int size in new[] { 16, 20, 24, 32 })
        {
            using var empty = RenderIcon(0, size);
            using var unknown = RenderIcon(null, size);
            using var low = RenderIcon(19, size);
            using var partial = RenderIcon(68, size);
            using var full = RenderIcon(100, size);

            Check(Sample(empty, 16, 16) < 64, $"Empty icon at {size} pixels");
            Check(Sample(unknown, 16, 16) >= 96, $"Unknown charge indicator at {size} pixels");
            Check(Sample(low, 16, 26) >= 96 && Sample(low, 16, 17) < 64, $"Low charge at {size} pixels");
            Check(Sample(partial, 16, 17) >= 96 && Sample(partial, 11, 8) < 64, $"Partial charge at {size} pixels");
            Check(Sample(full, 11, 9) >= 96, $"Full charge at {size} pixels");

            foreach (Color foreground in new[] { Color.White, Color.Black })
            foreach (int? level in new int?[] { 60, 0, 50, 68, 74, 75, 80, 90, 100, null })
            {
                using var image = RenderIcon(level, size, foreground);
                int wheelY = 9 * size / 32;
                Color wheel = image.GetPixel(size / 2, wheelY);
                bool white = (foreground == Color.White) != (level is >= 75);
                Check(wheel.A >= 192 && (white ? wheel.R >= 192 : wheel.R <= 63),
                    $"Wheel at {level?.ToString() ?? "unknown"}, {size} pixels, {foreground.Name} foreground");

                // Compare both the outline and wheel, allowing for antialiased edge pixels.
                for (int x = 0; x < size / 2; x++)
                {
                    Color left = image.GetPixel(x, wheelY);
                    Color right = image.GetPixel(size - 1 - x, wheelY);
                    Check(Math.Abs(left.A - right.A) <= 24 &&
                          Math.Abs(left.R * left.A - right.R * right.A) <= 24 * 255,
                        $"Off-center icon at {size} pixels, column {x}");
                }
            }
        }
    }

    private static Bitmap RenderIcon(int? percent, int size, Color? foreground = null)
    {
        using var icon = TrayIndicator.DrawIcon(percent, foreground ?? Color.White, size);
        return icon.ToBitmap();
    }

    private static byte Sample(Bitmap bitmap, int x, int y) =>
        bitmap.GetPixel(x * bitmap.Width / 32, y * bitmap.Height / 32).A;

    private static void TestReports()
    {
        byte[] report = BatteryReader.Request();
        Check(report.Length == 91 && report[0] == 0 && report[2] == 0x1F && report[6] == 2
            && report[7] == 0x07 && report[8] == 0x80 && report[89] == 0x85, "Battery read command");
        report[1] = 2;
        foreach (var (raw, expected) in new (byte, int)[] { (0, 0), (127, 50), (255, 100) })
        {
            report[10] = raw;
            report[89] = BatteryReader.Checksum(report);
            Check(BatteryReader.Decode(report) == expected, $"Conversion of {raw}");
        }
        report[1] = 4;
        Check(BatteryReader.Decode(report) is null, "No response from mouse");
        report[1] = 2;
        report[89] ^= 0x01;
        Check(BatteryReader.Decode(report) is null, "Invalid checksum");
        report[89] ^= 0x01;
        report[8] = 0x84;
        report[89] = BatteryReader.Checksum(report);
        Check(BatteryReader.Decode(report) is null, "Response to another command");
    }

    private static void TestEvents()
    {
        bool ac = false;
        bool visible = false;
        int reads = 0;
        int renders = 0;
        int? display = null;
        int? nextReading = 68;
        using var widget = new WidgetContext(() => ac, _ =>
        {
            Interlocked.Increment(ref reads);
            return nextReading;
        }, (shown, value) =>
        {
            visible = shown;
            display = value;
            renders++;
        }, subscribe: false);

        widget.ReceiverChanged(true);
        widget.AppearanceChanged();
        Check(!widget.TimerRunning && !visible && reads == 0 && renders == 0, "Startup on battery power");

        ac = true;
        widget.PowerChanged();
        Check(visible && display is null && widget.TimerInterval == WidgetContext.SettleInterval, "AC power connected");
        Until(() => display == 68);
        Check(reads == 1 && widget.TimerRunning && widget.TimerInterval == WidgetContext.PollInterval, "Polling interval");

        widget.ReceiverChanged(false);
        Check(visible && display is null && widget.TimerInterval == WidgetContext.PollInterval, "Receiver disconnected");
        widget.ReceiverChanged(true);
        Until(() => display == 68);
        Check(reads == 2, "Receiver reconnected");

        widget.Suspend();
        Check(!visible && !widget.TimerRunning, "Standby");
        nextReading = null;
        widget.Resume();
        Until(() => reads == 3 && widget.TimerRunning);
        Check(visible && display is null, "Resume with sleeping mouse");

        ac = false;
        widget.PowerChanged();
        int renderCount = renders;
        widget.ReceiverChanged(true);
        widget.AppearanceChanged();
        Check(!visible && !widget.TimerRunning && reads == 3 && renderCount == renders, "AC power disconnected");
    }

    private static void TestCancelledReading()
    {
        using var started = new ManualResetEventSlim();
        using var returned = new ManualResetEventSlim();
        bool ac = true;
        bool sawStaleValue = false;
        using var widget = new WidgetContext(() => ac, token =>
        {
            started.Set();
            token.WaitHandle.WaitOne(4000);
            returned.Set();
            return 42;
        }, (_, value) => sawStaleValue |= value.HasValue, subscribe: false);
        Until(() => started.IsSet);
        ac = false;
        widget.PowerChanged();
        Until(() => returned.IsSet);
        Application.DoEvents();
        Check(!widget.TimerRunning && !sawStaleValue, "Pending reading discarded after power change");
    }

    private static void Until(Func<bool> done)
    {
        var clock = Stopwatch.StartNew();
        while (!done() && clock.ElapsedMilliseconds < 5000)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
        Check(done(), "Event timeout");
    }

    private static void Check(bool success, string scenario)
    {
        if (!success)
            throw new InvalidOperationException(scenario);
    }
}
