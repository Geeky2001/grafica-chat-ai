using System.Text.Json;
using System.Web;

namespace GraficaChat.Services.Meta;

/// <summary>
/// Client for Meta Graph API to fetch ads insights and campaign data
/// </summary>
public class MetaGraphApiClient
{
    private readonly HttpClient _httpClient;
    private readonly MetaApiConfiguration _config;
    private readonly ILogger<MetaGraphApiClient> _logger;

    public MetaGraphApiClient(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<MetaGraphApiClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;

        _config = new MetaApiConfiguration
        {
            AccessToken = configuration["Meta:AccessToken"] ?? throw new InvalidOperationException("Meta AccessToken not configured"),
            AdAccountId = configuration["Meta:AdAccountId"] ?? throw new InvalidOperationException("Meta AdAccountId not configured"),
            ApiVersion = configuration["Meta:ApiVersion"] ?? "v21.0",
            BaseUrl = configuration["Meta:BaseUrl"] ?? "https://graph.facebook.com"
        };

        _httpClient.BaseAddress = new Uri($"{_config.BaseUrl}/{_config.ApiVersion}/");
    }

    /// <summary>
    /// Gets the ad account information
    /// </summary>
    public async Task<MetaAdAccount?> GetAdAccountAsync()
    {
        try
        {
            var fields = "id,name,account_status,currency,timezone_name";
            var url = $"{_config.AdAccountId}?fields={fields}&access_token={_config.AccessToken}";

            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<MetaAdAccount>(json);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching ad account information");
            return null;
        }
    }

    /// <summary>
    /// Gets all campaigns for the ad account
    /// </summary>
    public async Task<List<MetaCampaign>> GetCampaignsAsync(string? status = null)
    {
        try
        {
            var fields = "id,name,status,objective,daily_budget,lifetime_budget,created_time,updated_time";
            var url = $"{_config.AdAccountId}/campaigns?fields={fields}&access_token={_config.AccessToken}";

            if (!string.IsNullOrEmpty(status))
            {
                url += $"&filtering=[{{\"field\":\"status\",\"operator\":\"IN\",\"value\":[\"{status}\"]}}]";
            }

            var campaigns = new List<MetaCampaign>();
            await FetchAllPagesAsync(url, campaigns);
            return campaigns;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching campaigns");
            return new List<MetaCampaign>();
        }
    }

    /// <summary>
    /// Gets insights for a specific campaign
    /// </summary>
    public async Task<List<MetaInsights>> GetCampaignInsightsAsync(
        string campaignId,
        DateTime dateStart,
        DateTime dateEnd,
        List<string>? breakdowns = null,
        List<string>? fields = null)
    {
        try
        {
            var defaultFields = new List<string>
            {
                "campaign_id",
                "campaign_name",
                "impressions",
                "clicks",
                "spend",
                "reach",
                "frequency",
                "cpc",
                "cpm",
                "cpp",
                "ctr",
                "actions",
                "action_values",
                "cost_per_action_type"
            };

            var requestFields = fields ?? defaultFields;
            var fieldsParam = string.Join(",", requestFields);

            var url = $"{campaignId}/insights?" +
                     $"fields={fieldsParam}&" +
                     $"time_range={{\"since\":\"{dateStart:yyyy-MM-dd}\",\"until\":\"{dateEnd:yyyy-MM-dd}\"}}&" +
                     $"access_token={_config.AccessToken}";

            if (breakdowns != null && breakdowns.Any())
            {
                url += $"&breakdowns={string.Join(",", breakdowns)}";
            }

            var insights = new List<MetaInsights>();
            await FetchAllPagesAsync(url, insights);
            return insights;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching campaign insights for campaign {CampaignId}", campaignId);
            return new List<MetaInsights>();
        }
    }

    /// <summary>
    /// Gets insights at account level with optional breakdowns
    /// </summary>
    public async Task<List<MetaInsights>> GetAccountInsightsAsync(
        DateTime dateStart,
        DateTime dateEnd,
        List<string>? breakdowns = null,
        string level = "campaign",
        List<string>? fields = null)
    {
        try
        {
            var defaultFields = new List<string>
            {
                "campaign_id",
                "campaign_name",
                "impressions",
                "clicks",
                "spend",
                "reach",
                "frequency",
                "cpc",
                "cpm",
                "cpp",
                "ctr",
                "actions",
                "action_values",
                "cost_per_action_type"
            };

            if (level == "adset")
            {
                defaultFields.AddRange(new[] { "adset_id", "adset_name" });
            }
            else if (level == "ad")
            {
                defaultFields.AddRange(new[] { "ad_id", "ad_name", "adset_id", "adset_name" });
            }

            var requestFields = fields ?? defaultFields;
            var fieldsParam = string.Join(",", requestFields);

            var url = $"{_config.AdAccountId}/insights?" +
                     $"level={level}&" +
                     $"fields={fieldsParam}&" +
                     $"time_range={{\"since\":\"{dateStart:yyyy-MM-dd}\",\"until\":\"{dateEnd:yyyy-MM-dd}\"}}&" +
                     $"access_token={_config.AccessToken}";

            if (breakdowns != null && breakdowns.Any())
            {
                url += $"&breakdowns={string.Join(",", breakdowns)}";
            }

            var insights = new List<MetaInsights>();
            await FetchAllPagesAsync(url, insights);
            return insights;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching account insights");
            return new List<MetaInsights>();
        }
    }

    /// <summary>
    /// Gets insights with time breakdown (daily, weekly, monthly)
    /// </summary>
    public async Task<List<MetaInsights>> GetTimeSeriesInsightsAsync(
        DateTime dateStart,
        DateTime dateEnd,
        string timeIncrement = "1",
        string level = "campaign",
        List<string>? campaignIds = null)
    {
        try
        {
            var fields = "campaign_id,campaign_name,impressions,clicks,spend,reach,frequency,cpc,cpm,ctr,actions,action_values,cost_per_action_type,date_start,date_stop";

            var url = $"{_config.AdAccountId}/insights?" +
                     $"level={level}&" +
                     $"fields={fields}&" +
                     $"time_range={{\"since\":\"{dateStart:yyyy-MM-dd}\",\"until\":\"{dateEnd:yyyy-MM-dd}\"}}&" +
                     $"time_increment={timeIncrement}&" +
                     $"access_token={_config.AccessToken}";

            if (campaignIds != null && campaignIds.Any())
            {
                var campaignFilter = string.Join(",", campaignIds.Select(id => $"\"{id}\""));
                url += $"&filtering=[{{\"field\":\"campaign.id\",\"operator\":\"IN\",\"value\":[{campaignFilter}]}}]";
            }

            var insights = new List<MetaInsights>();
            await FetchAllPagesAsync(url, insights);
            return insights;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching time series insights");
            return new List<MetaInsights>();
        }
    }

    /// <summary>
    /// Gets demographic insights (age, gender)
    /// </summary>
    public async Task<List<MetaInsights>> GetDemographicInsightsAsync(
        DateTime dateStart,
        DateTime dateEnd,
        List<string>? campaignIds = null)
    {
        var breakdowns = new List<string> { "age", "gender" };
        return await GetAccountInsightsAsync(dateStart, dateEnd, breakdowns, "campaign");
    }

    /// <summary>
    /// Gets placement insights (Facebook, Instagram, Audience Network, etc.)
    /// </summary>
    public async Task<List<MetaInsights>> GetPlacementInsightsAsync(
        DateTime dateStart,
        DateTime dateEnd,
        List<string>? campaignIds = null)
    {
        var breakdowns = new List<string> { "publisher_platform", "platform_position" };
        return await GetAccountInsightsAsync(dateStart, dateEnd, breakdowns, "campaign");
    }

    /// <summary>
    /// Gets geographic insights
    /// </summary>
    public async Task<List<MetaInsights>> GetGeographicInsightsAsync(
        DateTime dateStart,
        DateTime dateEnd,
        List<string>? campaignIds = null)
    {
        var breakdowns = new List<string> { "country", "region" };
        return await GetAccountInsightsAsync(dateStart, dateEnd, breakdowns, "campaign");
    }

    /// <summary>
    /// Gets device insights
    /// </summary>
    public async Task<List<MetaInsights>> GetDeviceInsightsAsync(
        DateTime dateStart,
        DateTime dateEnd,
        List<string>? campaignIds = null)
    {
        var breakdowns = new List<string> { "device_platform" };
        return await GetAccountInsightsAsync(dateStart, dateEnd, breakdowns, "campaign");
    }

    /// <summary>
    /// Helper method to fetch all pages of paginated results
    /// </summary>
    private async Task FetchAllPagesAsync<T>(string initialUrl, List<T> results)
    {
        var url = initialUrl;
        var maxPages = 100; // Safety limit
        var pageCount = 0;

        while (!string.IsNullOrEmpty(url) && pageCount < maxPages)
        {
            try
            {
                var response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync();
                var apiResponse = JsonSerializer.Deserialize<MetaApiResponse<T>>(json);

                if (apiResponse?.Data != null)
                {
                    results.AddRange(apiResponse.Data);
                }

                // Get next page URL
                url = apiResponse?.Paging?.Next ?? string.Empty;

                // Remove base URL if present (next URL is absolute)
                if (!string.IsNullOrEmpty(url) && url.StartsWith("http"))
                {
                    url = url.Replace($"{_config.BaseUrl}/{_config.ApiVersion}/", "");
                }

                pageCount++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching page {PageCount}", pageCount);
                break;
            }
        }
    }
}
