namespace JEO3.Contracts
{
    public interface IWSWorkspace
    {
        event Action? OnMainLayoutStateChanged;
        event Action? OnDashboardStateChanged;
        event Action? OnTableChanged;
    }
}
