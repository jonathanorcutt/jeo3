using JEO3.Monitor;
using JEO3.Providers.Extensions;

namespace JEO3.Site.Models
{
    [JeoTable(name: "VisitorLog", Schema = SqlScaffoldingQueries.AppSchemaName)]
    public class VisitorLog
    {
        [JeoKey(IsDbGenerated = true, IsPrimaryKey = true, Name = nameof(Id))]
        public int Id { get; set; }
        public string RequestPath { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public string UserAgent { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }
}
