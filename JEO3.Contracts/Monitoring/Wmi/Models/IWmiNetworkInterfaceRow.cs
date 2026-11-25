namespace JEO3.Contracts
{
    public interface IWmiNetworkInterfaceRow
    {
        string Name { get; }

        ulong BytesReceivedPersec { get; }
        ulong BytesSentPersec { get; }
        ulong BytesTotalPersec { get; }

        uint PacketsReceivedPersec { get; }
        uint PacketsSentPersec { get; }
        uint PacketsPersec { get; }

        uint PacketsReceivedErrors { get; }
        uint PacketsOutboundErrors { get; }
        uint PacketsReceivedDiscarded { get; }
        uint PacketsOutboundDiscarded { get; }

        ulong CurrentBandwidth { get; }

        ulong Timestamp_PerfTime { get; }
        ulong Timestamp_Sys100NS { get; }
        ulong Frequency_PerfTime { get; }
        ulong Frequency_Sys100NS { get; }
    }
}
