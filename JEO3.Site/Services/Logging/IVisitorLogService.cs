using JEO3.Providers;

namespace JEO3.Site.Services
{
    public interface IVisitorLogService
    {
        Task LogVisitAsync(IDatabaseProvider provider, string? requestPath = null);
    }
}
