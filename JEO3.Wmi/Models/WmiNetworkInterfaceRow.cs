using JEO3.Contracts;

namespace JEO3.Wmi
{
    public sealed class WmiNetworkInterfaceRow : IWmiNetworkInterfaceRow
    {
        public string Name { get; init; } = string.Empty;

        public ulong BytesReceivedPersec { get; init; }
        public ulong BytesSentPersec { get; init; }
        public ulong BytesTotalPersec { get; init; }

        public uint PacketsReceivedPersec { get; init; }
        public uint PacketsSentPersec { get; init; }
        public uint PacketsPersec { get; init; }

        public uint PacketsReceivedErrors { get; init; }
        public uint PacketsOutboundErrors { get; init; }
        public uint PacketsReceivedDiscarded { get; init; }
        public uint PacketsOutboundDiscarded { get; init; }

        public ulong CurrentBandwidth { get; init; }

        public ulong Timestamp_PerfTime { get; init; }
        public ulong Timestamp_Sys100NS { get; init; }
        public ulong Frequency_PerfTime { get; init; }
        public ulong Frequency_Sys100NS { get; init; }
    }
}
