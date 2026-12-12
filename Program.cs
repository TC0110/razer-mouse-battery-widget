namespace RazerWidget;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args is ["--probe"])
        {
            if (!PowerStatus.OnAc())
            {
                Console.WriteLine("Battery power or unknown power source. Device query skipped.");
                return 2;
            }

            int? percent = BatteryReader.Read(CancellationToken.None, Console.WriteLine);
            Console.WriteLine(percent is int value ? $"DeathAdder V3 HyperSpeed (USB wireless): {value}%" : "No confirmed reading.");
            return percent.HasValue ? 0 : 1;
        }

        using var singleInstance = new Mutex(true, @"Local\RazerWidget.DeathAdderV3HyperSpeed", out bool firstInstance);
        if (!firstInstance)
            return 0;

        ApplicationConfiguration.Initialize();
        using var tray = new TrayIndicator();
        using var widget = new WidgetContext(PowerStatus.OnAc, token => BatteryReader.Read(token), tray.Show);
        tray.ExitClicked += (_, _) => widget.ExitThread();
        Application.Run(widget);
        return 0;
    }
}
