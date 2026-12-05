using JEO3.Contracts;

namespace JEO3.Wmi
{
    public sealed class WmiNetworkInterfaceRow : IWmiNetworkInterfaceRow
    {
        public string Caption { get; set; }
        public string Description { get; set; }
        public UInt64 Frequency_Object { get; set; }
        public UInt64 Frequency_PerfTime { get; set; }
        public UInt64 Frequency_Sys100NS { get; set; }
        public UInt64 BytesReceivedPersec { get; set; }
        public UInt64 BytesSentPersec { get; set; }
        public UInt64 BytesTotalPersec { get; set; }
        public UInt32 CurrentBandwidth { get; set; }
        public UInt32 OutputQueueLength { get; set; }
        public UInt32 PacketsOutboundDiscarded { get; set; }
        public UInt32 PacketsOutboundErrors { get; set; }
        public UInt32 PacketsPersec { get; set; }
        public UInt32 PacketsReceivedDiscarded { get; set; }
        public UInt32 PacketsReceivedErrors { get; set; }
        public UInt32 PacketsReceivedNonUnicastPersec { get; set; }
        public UInt32 PacketsReceivedPersec { get; set; }
        public UInt32 PacketsReceivedUnicastPersec { get; set; }
        public UInt32 PacketsReceivedUnknown { get; set; }
        public UInt32 PacketsSentNonUnicastPersec { get; set; }
        public UInt32 PacketsSentPersec { get; set; }
        public UInt32 PacketsSentUnicastPersec { get; set; }
        public String Name { get; set; }
        public UInt64 Timestamp_Object { get; set; }
        public UInt64 Timestamp_PerfTime { get; set; }
        public UInt64 Timestamp_Sys100NS { get; set; }
    }
}