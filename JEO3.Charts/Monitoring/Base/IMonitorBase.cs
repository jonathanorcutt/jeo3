namespace JEO3.Charts.Monitoring
{
    public interface IMonitorBase
    {
        string Width { get; }
        string Height { get; }
        string LabelText { get; }
        bool IsDisposed { get; }
    }
}
