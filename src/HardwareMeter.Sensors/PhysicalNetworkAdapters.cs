using System.ComponentModel;
using System.Runtime.InteropServices;

namespace HardwareMeter.Sensors;

/// <summary>
/// Finds the physical network adapters that are up, through the IP Helper API. .NET's NetworkInterface
/// can't tell them apart: it also lists each adapter's filter-driver layers (QoS, WFP) as separate
/// interfaces that are up, plus WAN miniports and Hyper-V switches, which would count traffic several times.
/// </summary>
internal static class PhysicalNetworkAdapters
{
    private const byte HardwareInterface = 0x01;
    private const byte FilterInterface = 0x02;
    private const int IfOperStatusUp = 1;

    /// <summary>The interface GUIDs of the hardware adapters whose status is up.</summary>
    public static HashSet<Guid> Up()
    {
        var error = GetIfTable2(out var table);
        if (error != 0)
            throw new Win32Exception(error, "GetIfTable2 failed.");
        try
        {
            var up = new HashSet<Guid>();
            var count = Marshal.ReadInt32(table);
            var first = table + Marshal.OffsetOf<MibIfTable2>(nameof(MibIfTable2.Table));
            var rowSize = Marshal.SizeOf<MibIfRow2>();
            for (var i = 0; i < count; i++)
            {
                var row = Marshal.PtrToStructure<MibIfRow2>(first + (i * rowSize));
                if ((row.InterfaceAndOperStatusFlags & HardwareInterface) != 0
                    && (row.InterfaceAndOperStatusFlags & FilterInterface) == 0
                    && row.OperStatus == IfOperStatusUp)
                {
                    up.Add(row.InterfaceGuid);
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

    // The fields are only written by the marshaller.
#pragma warning disable CS0649, CS0169

    /// <summary>MIB_IF_TABLE2 (netioapi.h): a count followed by that many rows; only the first is declared.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct MibIfTable2
    {
        public uint NumEntries;
        public MibIfRow2 Table;
    }

    /// <summary>MIB_IF_ROW2 (netioapi.h), declared in full so the marshaller computes its layout.</summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MibIfRow2
    {
        private const int IfMaxStringSize = 256;
        private const int IfMaxPhysAddressLength = 32;

        public ulong InterfaceLuid;
        public uint InterfaceIndex;
        public Guid InterfaceGuid;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = IfMaxStringSize + 1)]
        public string Alias;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = IfMaxStringSize + 1)]
        public string Description;
        public uint PhysicalAddressLength;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = IfMaxPhysAddressLength)]
        public byte[] PhysicalAddress;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = IfMaxPhysAddressLength)]
        public byte[] PermanentPhysicalAddress;
        public uint Mtu;
        public uint Type;
        public int TunnelType;
        public int MediaType;
        public int PhysicalMediumType;
        public int AccessType;
        public int DirectionType;

        /// <summary>Bit fields: HardwareInterface, FilterInterface, ConnectorPresent, NotAuthenticated, ...</summary>
        public byte InterfaceAndOperStatusFlags;
        public int OperStatus;
        public int AdminStatus;
        public int MediaConnectState;
        public Guid NetworkGuid;
        public int ConnectionType;
        public ulong TransmitLinkSpeed;
        public ulong ReceiveLinkSpeed;
        public ulong InOctets;
        public ulong InUcastPkts;
        public ulong InNUcastPkts;
        public ulong InDiscards;
        public ulong InErrors;
        public ulong InUnknownProtos;
        public ulong InUcastOctets;
        public ulong InMulticastOctets;
        public ulong InBroadcastOctets;
        public ulong OutOctets;
        public ulong OutUcastPkts;
        public ulong OutNUcastPkts;
        public ulong OutDiscards;
        public ulong OutErrors;
        public ulong OutUcastOctets;
        public ulong OutMulticastOctets;
        public ulong OutBroadcastOctets;
        public ulong OutQLen;
    }

#pragma warning restore CS0649, CS0169
}
