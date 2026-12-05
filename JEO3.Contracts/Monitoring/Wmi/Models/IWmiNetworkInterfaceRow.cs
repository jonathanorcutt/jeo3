namespace JEO3.Contracts
{
    public interface IWmiNetworkInterfaceRow
    {
        string Caption { get; }
        string Description { get; }
        UInt64 Frequency_Object { get; }
        UInt64 Frequency_PerfTime { get; }
        UInt64 Frequency_Sys100NS { get; }
        UInt64 BytesReceivedPersec { get; }
        UInt64 BytesSentPersec { get; }
        UInt64 BytesTotalPersec { get; }
        UInt32 CurrentBandwidth { get; }
        UInt32 OutputQueueLength { get; }
        UInt32 PacketsOutboundDiscarded { get; }
        UInt32 PacketsOutboundErrors { get; }
        UInt32 PacketsPersec { get; }
        UInt32 PacketsReceivedDiscarded { get; }
        UInt32 PacketsReceivedErrors { get; }
        UInt32 PacketsReceivedNonUnicastPersec { get; }
        UInt32 PacketsReceivedPersec { get; }
        UInt32 PacketsReceivedUnicastPersec { get; }
        UInt32 PacketsReceivedUnknown { get; }
        UInt32 PacketsSentNonUnicastPersec { get; }
        UInt32 PacketsSentPersec { get; }
        UInt32 PacketsSentUnicastPersec { get; }
        String Name { get; }
        UInt64 Timestamp_Object { get; }
        UInt64 Timestamp_PerfTime { get; }
        UInt64 Timestamp_Sys100NS { get; }
    }
}