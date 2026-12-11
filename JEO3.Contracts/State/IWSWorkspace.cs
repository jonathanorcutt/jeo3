namespace JEO3.Contracts
{
    /// <summary>
    /// Provides notification events that signal state changes in the main layout, dashboard, and table selection.
    /// Implementations are stateless event dispatchers that notify subscribers of structural changes in the application UI.
    /// </summary>
    public interface IWSWorkspace
    {
        /// <summary>
        /// Raised when the main layout visualization or structure has been modified.
        /// </summary>
        event Action? OnMainLayoutStateChanged;

        /// <summary>
        /// Raised when the dashboard configuration, data, or visible content has changed.
        /// </summary>
        event Action? OnDashboardStateChanged;

        /// <summary>
        /// Raised when the selected or active table has changed.
        /// </summary>
        event Action? OnTableChanged;
    }
}
