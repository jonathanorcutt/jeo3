namespace JEO3.Monitor
{
    /// <summary>Every timing/size knob for the monitor in one place. Promote to MonitorSettings if you want them configurable.</summary>
    internal static class MonitorCadence
    {
        // Main poll loop
        public const int ExpensiveEveryNCycles = 5;
        public const int PermissionErrorBackoffSeconds = 30;
        public const int InitialWindowMinutes = 5;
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
