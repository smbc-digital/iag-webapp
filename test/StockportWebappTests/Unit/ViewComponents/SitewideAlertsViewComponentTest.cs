using Microsoft.Extensions.Caching.Memory;

namespace StockportWebappTests_Unit.Unit.ViewComponents;

public class SitewideAlertsViewComponentTest
{
    private readonly Mock<IRepository> _repository = new();
    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private readonly Mock<ILogger<SitewideAlertsViewComponent>> _logger = new();

    [Fact]
    public async Task ShouldReturnSitewideAlertsInView()
    {
        Alert alert = CreateAlert();
        _repository
            .Setup(repo => repo.GetSitewideAlerts())
            .ReturnsAsync(HttpResponse.Successful(200, new List<Alert> { alert }));
        SitewideAlertsViewComponent component = CreateComponent("stockportgov");

        ViewViewComponentResult result = await component.InvokeAsync() as ViewViewComponentResult;
        List<Alert> alerts = Assert.IsType<List<Alert>>(result.ViewData.Model);

        Assert.Equal(new List<Alert> { alert }, alerts);
    }

    [Fact]
    public async Task ShouldCacheAlertsSeparatelyPerBusinessId()
    {
        _repository
            .Setup(repo => repo.GetSitewideAlerts())
            .ReturnsAsync(HttpResponse.Successful(200, new List<Alert> { CreateAlert() }));

        await CreateComponent("stockportgov").InvokeAsync();
        await CreateComponent("healthystockport").InvokeAsync();

        _repository.Verify(repo => repo.GetSitewideAlerts(), Times.Exactly(2));
    }

    [Fact]
    public async Task ShouldNotCacheFailedResponses()
    {
        _repository
            .SetupSequence(repo => repo.GetSitewideAlerts())
            .ReturnsAsync(HttpResponse.Failure(503, "API unavailable"))
            .ReturnsAsync(HttpResponse.Successful(200, new List<Alert> { CreateAlert() }));
        SitewideAlertsViewComponent component = CreateComponent("stockportgov");

        await component.InvokeAsync();
        ViewViewComponentResult result = await component.InvokeAsync() as ViewViewComponentResult;

        Assert.Single(Assert.IsType<List<Alert>>(result.ViewData.Model));
        _repository.Verify(repo => repo.GetSitewideAlerts(), Times.Exactly(2));
    }

    private SitewideAlertsViewComponent CreateComponent(string id) =>
        new(_repository.Object, _cache, new BusinessId(id), _logger.Object);

    private static Alert CreateAlert() =>
        new("Test alert", "Test body", Severity.Information, DateTime.UtcNow, DateTime.UtcNow.AddDays(1), "test-alert", false, string.Empty);
}
