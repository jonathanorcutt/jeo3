namespace JEO3.Monitor
{
    /// <summary>Every timing/size knob for the monitor in one place. Need to promote to MonitorSettings to make configurable.</summary> 
    internal static class MonitorCadence
    {
        // Main poll loop
        public const int ExpensiveEveryNCycles = 3;
        public const int PermissionErrorBackoffSeconds = 30;
        public const int InitialWindowMinutes = 15;
        public const int MaxSnapshotSamples = 10000;
        public const int WaitFilterWindowHours = 8;

        // Deadlock loop
        public const int DeadlockInitialDelaySeconds = 30;
        public const int DeadlockPollSeconds = 5;
        public const int DeadlockErrorBackoffSeconds = 15;

        // Retention
        public const int RetentionHours = 24;
        public const int PurgeEveryMinutes = 60;
    }
}
