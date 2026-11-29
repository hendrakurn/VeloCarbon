using System.Net;
using VeloCarbon.Infrastructure.External;

namespace VeloCarbon.Tests;

public class OpenMeteoTests
{
    private sealed class FailingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            throw new HttpRequestException("offline");
    }

    [Fact]
    public void Weather_and_aqi_helpers_classify_values_cleanly()
    {
        Assert.Equal("Cerah", OpenMeteoService.DescribeWeatherCode(0));
        Assert.Equal("Hujan", OpenMeteoService.DescribeWeatherCode(63));
        Assert.Equal("Sangat Baik", OpenMeteoService.ClassifyEuropeanAqi(18));
        Assert.Equal("Buruk", OpenMeteoService.ClassifyEuropeanAqi(90));
        Assert.Contains("hujan", OpenMeteoService.BuildEcoTip(63, 27, 25), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("AC", OpenMeteoService.BuildEcoTip(0, 33, 25));
    }

    [Fact]
    public async Task Offline_network_returns_graceful_fallback_without_throwing()
    {
        var svc = new OpenMeteoService(new HttpClient(new FailingHandler()));
        var snap = await svc.GetAsync("Yogyakarta");
        Assert.False(snap.IsAvailable);
        Assert.Equal("Yogyakarta", snap.City);
        Assert.Contains("offline", snap.EcoTip, StringComparison.OrdinalIgnoreCase);
    }
}
