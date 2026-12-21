using Microsoft.Extensions.Caching.Memory;

namespace StockportWebapp.ViewComponents;

public class SitewideAlertsViewComponent(
    IRepository repository,
    IMemoryCache cache,
    BusinessId businessId,
    ILogger<SitewideAlertsViewComponent> logger) : ViewComponent
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(1);
    private readonly IRepository _repository = repository;
    private readonly IMemoryCache _cache = cache;
    private readonly BusinessId _businessId = businessId;
    private readonly ILogger<SitewideAlertsViewComponent> _logger = logger;

    public async Task<IViewComponentResult> InvokeAsync()
    {
        string cacheKey = $"sitewide-alerts:{_businessId}";

        if (!_cache.TryGetValue(cacheKey, out List<Alert> alerts))
        {
            HttpResponse response = await _repository.GetSitewideAlerts();

            if (!response.IsSuccessful())
            {
                _logger.LogWarning(
                    "Unable to retrieve sitewide alerts for {BusinessId}. API returned {StatusCode}: {Error}",
                    _businessId.ToString(),
                    response.StatusCode,
                    response.Error);
                alerts = [];
            }
            else if (response.Content is List<Alert> responseAlerts)
            {
                alerts = responseAlerts;
                _cache.Set(cacheKey, alerts, CacheDuration);
            }
            else
            {
                // _logger.LogError(
                //     "Sitewide alerts response for {BusinessId} did not contain a list of alerts",
                //     _businessId.ToString());
                alerts = [];
            }
        }

        return View(alerts);
    }
}
