using System.Collections.Concurrent;

namespace GraficaChat.Services.Meta;

/// <summary>
/// Service for managing and caching Meta insights data
/// </summary>
public class MetaInsightsService
{
    private readonly MetaGraphApiClient _apiClient;
    private readonly ILogger<MetaInsightsService> _logger;

    // Cache for insights data
    private readonly ConcurrentDictionary<string, CachedInsights> _insightsCache = new();
    private readonly TimeSpan _cacheExpiration = TimeSpan.FromMinutes(15);

    public MetaInsightsService(
        MetaGraphApiClient apiClient,
        ILogger<MetaInsightsService> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    /// <summary>
    /// Gets all campaigns with their latest insights
    /// </summary>
    public async Task<List<CampaignWithInsights>> GetCampaignsWithInsightsAsync(
        DateTime? dateStart = null,
        DateTime? dateEnd = null,
        bool forceRefresh = false)
    {
        var end = dateEnd ?? DateTime.UtcNow.Date;
        var start = dateStart ?? end.AddDays(-30);

        var cacheKey = $"campaigns_{start:yyyy-MM-dd}_{end:yyyy-MM-dd}";

        if (!forceRefresh && _insightsCache.TryGetValue(cacheKey, out var cached))
        {
            if (DateTime.UtcNow - cached.Timestamp < _cacheExpiration)
            {
                _logger.LogInformation("Returning cached campaigns data");
                return cached.CampaignsData ?? new List<CampaignWithInsights>();
            }
        }

        try
        {
            _logger.LogInformation("Fetching campaigns from Meta API");
            var campaigns = await _apiClient.GetCampaignsAsync("ACTIVE");
            var result = new List<CampaignWithInsights>();

            foreach (var campaign in campaigns)
            {
                var insights = await _apiClient.GetCampaignInsightsAsync(
                    campaign.Id,
                    start,
                    end);

                var aggregated = AggregateInsights(insights);
                result.Add(new CampaignWithInsights
                {
                    Campaign = campaign,
                    Insights = aggregated,
                    Period = new DateRange { Start = start, End = end }
                });
            }

            // Cache the results
            _insightsCache[cacheKey] = new CachedInsights
            {
                Timestamp = DateTime.UtcNow,
                CampaignsData = result
            };

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching campaigns with insights");
            return new List<CampaignWithInsights>();
        }
    }

    /// <summary>
    /// Gets time series data for performance analysis
    /// </summary>
    public async Task<List<TimeSeriesDataPoint>> GetTimeSeriesDataAsync(
        DateTime dateStart,
        DateTime dateEnd,
        string timeIncrement = "1",
        List<string>? campaignIds = null,
        bool forceRefresh = false)
    {
        var cacheKey = $"timeseries_{dateStart:yyyy-MM-dd}_{dateEnd:yyyy-MM-dd}_{timeIncrement}_{string.Join(",", campaignIds ?? new List<string>())}";

        if (!forceRefresh && _insightsCache.TryGetValue(cacheKey, out var cached))
        {
            if (DateTime.UtcNow - cached.Timestamp < _cacheExpiration)
            {
                return cached.TimeSeriesData ?? new List<TimeSeriesDataPoint>();
            }
        }

        try
        {
            var insights = await _apiClient.GetTimeSeriesInsightsAsync(
                dateStart,
                dateEnd,
                timeIncrement,
                "campaign",
                campaignIds);

            var grouped = insights
                .GroupBy(i => i.DateStart)
                .Select(g => new TimeSeriesDataPoint
                {
                    Date = g.Key ?? string.Empty,
                    Impressions = g.Sum(i => i.GetImpressions()),
                    Clicks = g.Sum(i => i.GetClicks()),
                    Spend = g.Sum(i => i.GetSpend()),
                    Reach = g.Sum(i => i.GetReach()),
                    Purchases = g.Sum(i => i.GetPurchases()),
                    PurchaseValue = g.Sum(i => i.GetPurchaseValue()),
                    Ctr = g.Average(i => i.GetCtr()),
                    Cpc = g.Average(i => i.GetCpc()),
                    Cpm = g.Average(i => i.GetCpm())
                })
                .OrderBy(d => d.Date)
                .ToList();

            // Calculate derived metrics
            foreach (var point in grouped)
            {
                point.Roas = point.Spend > 0 ? point.PurchaseValue / point.Spend : 0;
                point.Cpa = point.Purchases > 0 ? point.Spend / point.Purchases : 0;
            }

            _insightsCache[cacheKey] = new CachedInsights
            {
                Timestamp = DateTime.UtcNow,
                TimeSeriesData = grouped
            };

            return grouped;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching time series data");
            return new List<TimeSeriesDataPoint>();
        }
    }

    /// <summary>
    /// Gets demographic breakdown data
    /// </summary>
    public async Task<List<DemographicDataPoint>> GetDemographicDataAsync(
        DateTime dateStart,
        DateTime dateEnd,
        List<string>? campaignIds = null,
        bool forceRefresh = false)
    {
        var cacheKey = $"demographics_{dateStart:yyyy-MM-dd}_{dateEnd:yyyy-MM-dd}_{string.Join(",", campaignIds ?? new List<string>())}";

        if (!forceRefresh && _insightsCache.TryGetValue(cacheKey, out var cached))
        {
            if (DateTime.UtcNow - cached.Timestamp < _cacheExpiration)
            {
                return cached.DemographicData ?? new List<DemographicDataPoint>();
            }
        }

        try
        {
            var insights = await _apiClient.GetDemographicInsightsAsync(dateStart, dateEnd, campaignIds);

            var demographics = insights
                .Select(i => new DemographicDataPoint
                {
                    Age = i.Age ?? "Unknown",
                    Gender = i.Gender ?? "Unknown",
                    Impressions = i.GetImpressions(),
                    Clicks = i.GetClicks(),
                    Spend = i.GetSpend(),
                    Purchases = i.GetPurchases(),
                    Ctr = i.GetCtr(),
                    Cpc = i.GetCpc(),
                    Roas = i.GetRoas(),
                    Cpa = i.GetCpa()
                })
                .ToList();

            _insightsCache[cacheKey] = new CachedInsights
            {
                Timestamp = DateTime.UtcNow,
                DemographicData = demographics
            };

            return demographics;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching demographic data");
            return new List<DemographicDataPoint>();
        }
    }

    /// <summary>
    /// Gets placement performance data
    /// </summary>
    public async Task<List<PlacementDataPoint>> GetPlacementDataAsync(
        DateTime dateStart,
        DateTime dateEnd,
        List<string>? campaignIds = null,
        bool forceRefresh = false)
    {
        var cacheKey = $"placements_{dateStart:yyyy-MM-dd}_{dateEnd:yyyy-MM-dd}_{string.Join(",", campaignIds ?? new List<string>())}";

        if (!forceRefresh && _insightsCache.TryGetValue(cacheKey, out var cached))
        {
            if (DateTime.UtcNow - cached.Timestamp < _cacheExpiration)
            {
                return cached.PlacementData ?? new List<PlacementDataPoint>();
            }
        }

        try
        {
            var insights = await _apiClient.GetPlacementInsightsAsync(dateStart, dateEnd, campaignIds);

            var placements = insights
                .Select(i => new PlacementDataPoint
                {
                    Platform = i.PublisherPlatform ?? "Unknown",
                    Position = i.PlatformPosition ?? "Unknown",
                    Impressions = i.GetImpressions(),
                    Clicks = i.GetClicks(),
                    Spend = i.GetSpend(),
                    Purchases = i.GetPurchases(),
                    Ctr = i.GetCtr(),
                    Cpc = i.GetCpc(),
                    Roas = i.GetRoas()
                })
                .ToList();

            _insightsCache[cacheKey] = new CachedInsights
            {
                Timestamp = DateTime.UtcNow,
                PlacementData = placements
            };

            return placements;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching placement data");
            return new List<PlacementDataPoint>();
        }
    }

    /// <summary>
    /// Gets geographic performance data
    /// </summary>
    public async Task<List<GeographicDataPoint>> GetGeographicDataAsync(
        DateTime dateStart,
        DateTime dateEnd,
        List<string>? campaignIds = null,
        bool forceRefresh = false)
    {
        var cacheKey = $"geography_{dateStart:yyyy-MM-dd}_{dateEnd:yyyy-MM-dd}_{string.Join(",", campaignIds ?? new List<string>())}";

        if (!forceRefresh && _insightsCache.TryGetValue(cacheKey, out var cached))
        {
            if (DateTime.UtcNow - cached.Timestamp < _cacheExpiration)
            {
                return cached.GeographicData ?? new List<GeographicDataPoint>();
            }
        }

        try
        {
            var insights = await _apiClient.GetGeographicInsightsAsync(dateStart, dateEnd, campaignIds);

            var geography = insights
                .Select(i => new GeographicDataPoint
                {
                    Country = i.Country ?? "Unknown",
                    Region = i.Region ?? "Unknown",
                    Impressions = i.GetImpressions(),
                    Clicks = i.GetClicks(),
                    Spend = i.GetSpend(),
                    Purchases = i.GetPurchases(),
                    Ctr = i.GetCtr(),
                    Cpc = i.GetCpc(),
                    Roas = i.GetRoas()
                })
                .ToList();

            _insightsCache[cacheKey] = new CachedInsights
            {
                Timestamp = DateTime.UtcNow,
                GeographicData = geography
            };

            return geography;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching geographic data");
            return new List<GeographicDataPoint>();
        }
    }

    /// <summary>
    /// Aggregates multiple insights into a single summary
    /// </summary>
    private MetaInsights AggregateInsights(List<MetaInsights> insights)
    {
        if (!insights.Any())
        {
            return new MetaInsights();
        }

        var first = insights.First();
        var aggregated = new MetaInsights
        {
            CampaignId = first.CampaignId,
            CampaignName = first.CampaignName,
            DateStart = first.DateStart,
            DateStop = insights.Last().DateStop,
            Impressions = insights.Sum(i => i.GetImpressions()).ToString(),
            Clicks = insights.Sum(i => i.GetClicks()).ToString(),
            Spend = insights.Sum(i => i.GetSpend()).ToString(),
            Reach = insights.Sum(i => i.GetReach()).ToString(),
        };

        // Calculate averages for rate metrics
        var validInsights = insights.Where(i => i.GetImpressions() > 0).ToList();
        if (validInsights.Any())
        {
            aggregated.Ctr = validInsights.Average(i => i.GetCtr()).ToString();
            aggregated.Cpc = validInsights.Average(i => i.GetCpc()).ToString();
            aggregated.Cpm = validInsights.Average(i => i.GetCpm()).ToString();
        }

        return aggregated;
    }

    /// <summary>
    /// Clears the insights cache
    /// </summary>
    public void ClearCache()
    {
        _insightsCache.Clear();
        _logger.LogInformation("Insights cache cleared");
    }
}

// Supporting classes
public class CachedInsights
{
    public DateTime Timestamp { get; set; }
    public List<CampaignWithInsights>? CampaignsData { get; set; }
    public List<TimeSeriesDataPoint>? TimeSeriesData { get; set; }
    public List<DemographicDataPoint>? DemographicData { get; set; }
    public List<PlacementDataPoint>? PlacementData { get; set; }
    public List<GeographicDataPoint>? GeographicData { get; set; }
}

public class CampaignWithInsights
{
    public MetaCampaign Campaign { get; set; } = new();
    public MetaInsights Insights { get; set; } = new();
    public DateRange Period { get; set; } = new();
}

public class DateRange
{
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
}

public class TimeSeriesDataPoint
{
    public string Date { get; set; } = string.Empty;
    public double Impressions { get; set; }
    public double Clicks { get; set; }
    public double Spend { get; set; }
    public double Reach { get; set; }
    public double Purchases { get; set; }
    public double PurchaseValue { get; set; }
    public double Ctr { get; set; }
    public double Cpc { get; set; }
    public double Cpm { get; set; }
    public double Roas { get; set; }
    public double Cpa { get; set; }
}

public class DemographicDataPoint
{
    public string Age { get; set; } = string.Empty;
    public string Gender { get; set; } = string.Empty;
    public double Impressions { get; set; }
    public double Clicks { get; set; }
    public double Spend { get; set; }
    public double Purchases { get; set; }
    public double Ctr { get; set; }
    public double Cpc { get; set; }
    public double Roas { get; set; }
    public double Cpa { get; set; }
}

public class PlacementDataPoint
{
    public string Platform { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public double Impressions { get; set; }
    public double Clicks { get; set; }
    public double Spend { get; set; }
    public double Purchases { get; set; }
    public double Ctr { get; set; }
    public double Cpc { get; set; }
    public double Roas { get; set; }
}

public class GeographicDataPoint
{
    public string Country { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public double Impressions { get; set; }
    public double Clicks { get; set; }
    public double Spend { get; set; }
    public double Purchases { get; set; }
    public double Ctr { get; set; }
    public double Cpc { get; set; }
    public double Roas { get; set; }
}
