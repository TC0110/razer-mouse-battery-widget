using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace RazerWidget;

internal static class BatteryReader
{
    internal const string Receiver = "vid_1532&pid_00c5";
    private const byte Transaction = 0x1F;
    private const int ReportLength = 91; // Windows prefixes the 90-byte payload with report ID zero.
    internal static readonly Guid HidInterface = new("4D1E55B2-F16F-11CF-88CB-001111000030");

    internal static int? Read(CancellationToken cancellation, Action<string>? trace = null)
    {
        var hid = HidInterface;
        int result = CM_Get_Device_Interface_List_SizeW(out int length, ref hid, null, 0);
        if (result != 0)
        {
            trace?.Invoke($"HID list unavailable (CM 0x{result:X}).");
            return null;
        }

        var paths = new char[length];
        result = CM_Get_Device_Interface_ListW(ref hid, null, paths, length, 0);
        if (result != 0)
        {
            trace?.Invoke($"HID enumeration failed (CM 0x{result:X}).");
            return null;
        }
        bool found = false;

        foreach (string path in new string(paths).Split('\0', StringSplitOptions.RemoveEmptyEntries))
        {
            if (!path.Contains(Receiver + "&mi_00", StringComparison.OrdinalIgnoreCase))
                continue;

            found = true;
            cancellation.ThrowIfCancellationRequested();
            using var handle = CreateFileW(path, 0, 3, 0, 3, 0, 0);
            if (handle.IsInvalid)
            {
                trace?.Invoke($"HID interface inaccessible (Windows error {Marshal.GetLastWin32Error()}).");
                continue;
            }

            byte[] request = Request();
            if (!HidD_SetFeature(handle, request, request.Length))
            {
                trace?.Invoke($"HID request failed (Windows error {Marshal.GetLastWin32Error()}).");
                continue;
            }

            if (cancellation.WaitHandle.WaitOne(31))
                cancellation.ThrowIfCancellationRequested();

            var response = new byte[ReportLength];
            if (!HidD_GetFeature(handle, response, response.Length))
            {
                trace?.Invoke($"HID response failed (Windows error {Marshal.GetLastWin32Error()}).");
                continue;
            }

            int? percent = Decode(response);
            if (percent.HasValue)
                return percent;
            trace?.Invoke($"Invalid battery response (Status 0x{response[1]:X2}, command 0x{response[7]:X2}/0x{response[8]:X2}).");
        }

        if (!found)
            trace?.Invoke("USB wireless receiver absent from the active HID device list.");
        return null;
    }

    internal static byte[] Request()
    {
        var data = new byte[ReportLength];
        data[2] = Transaction;
        data[6] = 2;
        data[7] = 0x07;
        data[8] = 0x80;
        data[89] = Checksum(data);
        return data;
    }

    internal static int? Decode(byte[] data)
    {
        if (data.Length != ReportLength || data[0] != 0 || data[1] != 2 || data[2] != Transaction
            || data[3] != 0 || data[4] != 0 || data[5] != 0 || data[6] != 2
            || data[7] != 0x07 || data[8] != 0x80 || data[89] != Checksum(data))
            return null;

        return (data[10] * 100 + 127) / 255;
    }

    internal static byte Checksum(byte[] data)
    {
        byte checksum = 0;
        for (int i = 3; i < 89; i++)
            checksum ^= data[i];
        return checksum;
    }

    [DllImport("cfgmgr32", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int CM_Get_Device_Interface_List_SizeW(out int size, ref Guid guid, string? id, int flags);

    [DllImport("cfgmgr32", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int CM_Get_Device_Interface_ListW(ref Guid guid, string? id,
        [Out, MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.U2)] char[] paths, int size, int flags);

    [DllImport("kernel32", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string path, uint access, uint share, nint security,
        uint disposition, uint flags, nint template);

    [DllImport("hid", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.U1)]
    private static extern bool HidD_SetFeature(SafeFileHandle device, byte[] data, int length);

    [DllImport("hid", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.U1)]
    private static extern bool HidD_GetFeature(SafeFileHandle device, [In, Out] byte[] data, int length);
}
