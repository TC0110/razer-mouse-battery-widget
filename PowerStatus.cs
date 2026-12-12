using System.Runtime.InteropServices;

namespace RazerWidget;

internal static class PowerStatus
{
    internal static readonly Guid SourceChanged = new("5D3E9A59-E9D5-4B00-A6BD-FF34FF516548");

    internal static bool OnAc() => GetSystemPowerStatus(out var status) && status.AcLineStatus == 1;

    [StructLayout(LayoutKind.Sequential)]
    private struct SystemPowerStatus
    {
        internal byte AcLineStatus;
        internal byte BatteryFlag;
        internal byte BatteryLifePercent;
        internal byte SystemStatusFlag;
        internal uint BatteryLifeTime;
        internal uint BatteryFullLifeTime;
    }

    [DllImport("kernel32")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemPowerStatus(out SystemPowerStatus status);
}
