namespace JEO3.Contracts
{
    public enum MonitorPollingStatus
    {
        Stopped,
        Polling,
        Error,
        InsufficientPermissions
    }
    public enum WmiDataType
    {
        Exceptions,
        Memory,
        Locks,
        Databases,
        QueryStore,
        WebService,
        // -----
        Processes,
        Processor,
        SystemMemory,
        PhysicalDisk,
        NetworkInterface,
        System
    }
}
