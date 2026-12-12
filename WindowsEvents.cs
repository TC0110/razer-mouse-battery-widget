using System.Runtime.InteropServices;

namespace RazerWidget;

internal sealed class WindowsEvents : NativeWindow, IDisposable
{
    private const int PowerBroadcast = 0x0218;
    private const int DeviceChange = 0x0219;
    private const int DeviceInterfaceType = 5;
    private readonly WidgetContext widget;
    private readonly nint powerRegistration;
    private readonly nint deviceRegistration;

    internal WindowsEvents(WidgetContext widget)
    {
        this.widget = widget;
        CreateHandle(new CreateParams { Caption = "Razer Widget Listener" });

        var source = PowerStatus.SourceChanged;
        powerRegistration = RegisterPowerSettingNotification(Handle, ref source, 0);
        var filter = new DeviceFilter
        {
            Size = Marshal.SizeOf<DeviceFilter>(),
            Type = DeviceInterfaceType,
            Class = BatteryReader.HidInterface
        };
        deviceRegistration = RegisterDeviceNotificationW(Handle, ref filter, 0);
    }

    protected override void WndProc(ref Message message)
    {
        int kind = unchecked((int)message.WParam);
        switch (message.Msg)
        {
            case PowerBroadcast:
                switch (kind)
                {
                    case 4: widget.Suspend(); break;
                    case 7:
                    case 18: widget.Resume(); break;
                    case 10: widget.PowerChanged(); break;
                    case 0x8013 when message.LParam != 0
                        && Marshal.PtrToStructure<Guid>(message.LParam) == PowerStatus.SourceChanged:
                        widget.PowerChanged();
                        break;
                }
                message.Result = 1;
                return;
            case DeviceChange when kind is 0x8000 or 0x8004 && IsReceiver(message.LParam):
                widget.ReceiverChanged(kind == 0x8000);
                break;
            case 0x001A: // WM_SETTINGCHANGE, including Windows theme changes.
            case 0x031A: // WM_THEMECHANGED
                widget.AppearanceChanged();
                break;
        }
        base.WndProc(ref message);
    }

    private static bool IsReceiver(nint data)
    {
        const int nameOffset = 28;
        if (data == 0 || Marshal.ReadInt32(data, 4) != DeviceInterfaceType)
            return false;

        int bytes = Marshal.ReadInt32(data) - nameOffset;
        return bytes >= 2 && bytes < 4096
            && Marshal.PtrToStringUni(data + nameOffset, bytes / 2)!
                .Contains(BatteryReader.Receiver + "&mi_00", StringComparison.OrdinalIgnoreCase);
    }

    public void Dispose()
    {
        if (deviceRegistration != 0)
            UnregisterDeviceNotification(deviceRegistration);
        if (powerRegistration != 0)
            UnregisterPowerSettingNotification(powerRegistration);
        DestroyHandle();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DeviceFilter
    {
        internal int Size;
        internal int Type;
        internal int Reserved;
        internal Guid Class;
        internal ushort Name;
    }

    [DllImport("user32")]
    private static extern nint RegisterPowerSettingNotification(nint window, ref Guid setting, int flags);

    [DllImport("user32")]
    private static extern bool UnregisterPowerSettingNotification(nint registration);

    [DllImport("user32", ExactSpelling = true)]
    private static extern nint RegisterDeviceNotificationW(nint window, ref DeviceFilter filter, int flags);

    [DllImport("user32")]
    private static extern bool UnregisterDeviceNotification(nint registration);
}
