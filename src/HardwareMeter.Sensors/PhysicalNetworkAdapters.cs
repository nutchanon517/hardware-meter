using System.Runtime.InteropServices;

namespace HardwareMeter.Sensors;

/// <summary>
/// Finds the physical network adapters that are up, through the IP Helper API. .NET's NetworkInterface
/// can't tell them apart: it also lists each adapter's filter-driver layers (QoS, WFP) as separate
/// interfaces that are up, plus WAN miniports and Hyper-V switches, which would count traffic several times.
/// </summary>
internal static class PhysicalNetworkAdapters
{
    // Offsets into MIB_IF_ROW2 (netioapi.h) and MIB_IF_TABLE2, checked on this PC's x64 Windows 11.
    private const int FirstRowOffset = 8;
    private const int RowSize = 1352;
    private const int InterfaceGuidOffset = 12;
    private const int FlagsOffset = 1152;
    private const int OperStatusOffset = 1156;

    // InterfaceAndOperStatusFlags bits.
    private const byte HardwareInterface = 0x01;
    private const byte FilterInterface = 0x02;

    private const int IfOperStatusUp = 1;

    /// <summary>The interface GUIDs of the hardware adapters whose status is up.</summary>
    public static HashSet<Guid> Up()
    {
        var error = GetIfTable2(out var table);
        if (error != 0)
            throw new System.ComponentModel.Win32Exception(error, "GetIfTable2 failed.");
        try
        {
            var up = new HashSet<Guid>();
            var count = Marshal.ReadInt32(table);
            for (var i = 0; i < count; i++)
            {
                var row = table + FirstRowOffset + (i * RowSize);
                var flags = Marshal.ReadByte(row + FlagsOffset);
                if ((flags & HardwareInterface) != 0
                    && (flags & FilterInterface) == 0
                    && Marshal.ReadInt32(row + OperStatusOffset) == IfOperStatusUp)
                {
                    up.Add(Marshal.PtrToStructure<Guid>(row + InterfaceGuidOffset));
                }
            }

            return up;
        }
        finally
        {
            FreeMibTable(table);
        }
    }

    [DllImport("iphlpapi.dll")]
    private static extern int GetIfTable2(out IntPtr table);

    [DllImport("iphlpapi.dll")]
    private static extern void FreeMibTable(IntPtr memory);
}
