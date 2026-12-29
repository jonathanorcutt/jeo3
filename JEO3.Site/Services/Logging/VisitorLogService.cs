using JEO3.Logging;
using JEO3.Providers;
using JEO3.Providers.Extensions;
using JEO3.Site.Infrastructure;
using JEO3.Site.Models;
using Microsoft.AspNetCore.Components;
namespace JEO3.Site.Services;

public class VisitorLogService : IVisitorLogService
{
    private readonly IConfiguration _configuration;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<VisitorLogService> _logger;
    private readonly HttpClient _httpClient;


    public VisitorLogService(
        IConfiguration configuration,
        IHttpContextAccessor httpContextAccessor,
        ILogger<VisitorLogService> logger,
        HttpClient httpClient)
    {
        _configuration = configuration;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
        _httpClient = httpClient;
    }

    public async Task LogVisitAsync(IDatabaseProvider provider, string? requestPath = null)
    {
        var context = _httpContextAccessor.HttpContext;

        var path = requestPath ?? context?.Request.Path.Value ?? "/";
        if (!path.StartsWith('/'))
            path = "/" + path;

        var remoteIp = context.Connection.RemoteIpAddress;
        if (remoteIp != null && remoteIp.IsIPv4MappedToIPv6)
        {
            remoteIp = remoteIp.MapToIPv4();
        }

        //// Example: Optional external IP verification using ipify HttpClient service
        //try
        //{
        //    var publicIp = await _httpClient.GetStringAsync("https://api.ipify.org");
        //    _logger.LogInformation("External public IP fetched via ipify: {PublicIp}", publicIp);
        //}
        //catch (System.Exception ex)
        //{
        //    _logger.LogWarning(ex, "Could not fetch public IP from ipify.");
        //}

        if (remoteIp?.IsIPv4MappedToIPv6 == true)
            remoteIp = remoteIp.MapToIPv4();

        var ipAddress = remoteIp?.ToString() ?? "Unknown";

        var userAgent = context?.Request.Headers.UserAgent.ToString() ?? "Unknown";

        try
        {
            var log = new VisitorLog
            {
                RequestPath = path,
                IpAddress = ipAddress,
                UserAgent = userAgent,
                Timestamp = DateTime.Now
            };

            try
            {
                await provider.Create<VisitorLog, int>(log).ConfigureAwait(false);
            }
            catch (Exception ex) { await ExceptionUtility.LogExceptionAsync(ex); /* upsert is keyed, so retrying next cycle is safe */ }

        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Failed to log visitor for {RequestPath}", path);
        }
    }
}
