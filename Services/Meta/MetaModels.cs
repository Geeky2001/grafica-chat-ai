using System.Text.Json.Serialization;

namespace GraficaChat.Services.Meta;

/// <summary>
/// Represents a Meta Ad Account
/// </summary>
public class MetaAdAccount
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("account_status")]
    public int AccountStatus { get; set; }

    [JsonPropertyName("currency")]
    public string Currency { get; set; } = "EUR";

    [JsonPropertyName("timezone_name")]
    public string TimezoneName { get; set; } = string.Empty;
}

/// <summary>
/// Represents a Meta Campaign
/// </summary>
public class MetaCampaign
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("objective")]
    public string Objective { get; set; } = string.Empty;

    [JsonPropertyName("daily_budget")]
    public string? DailyBudget { get; set; }

    [JsonPropertyName("lifetime_budget")]
    public string? LifetimeBudget { get; set; }

    [JsonPropertyName("created_time")]
    public DateTime CreatedTime { get; set; }

    [JsonPropertyName("updated_time")]
    public DateTime UpdatedTime { get; set; }
}

/// <summary>
/// Represents a Meta AdSet
/// </summary>
public class MetaAdSet
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("campaign_id")]
    public string CampaignId { get; set; } = string.Empty;

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("daily_budget")]
    public string? DailyBudget { get; set; }

    [JsonPropertyName("lifetime_budget")]
    public string? LifetimeBudget { get; set; }

    [JsonPropertyName("targeting")]
    public object? Targeting { get; set; }

    [JsonPropertyName("created_time")]
    public DateTime CreatedTime { get; set; }
}

/// <summary>
/// Represents a Meta Ad
/// </summary>
public class MetaAd
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("adset_id")]
    public string AdSetId { get; set; } = string.Empty;

    [JsonPropertyName("campaign_id")]
    public string CampaignId { get; set; } = string.Empty;

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("creative")]
    public object? Creative { get; set; }

    [JsonPropertyName("created_time")]
    public DateTime CreatedTime { get; set; }
}

/// <summary>
/// Represents Meta Insights data with all key metrics
/// </summary>
public class MetaInsights
{
    [JsonPropertyName("campaign_id")]
    public string? CampaignId { get; set; }

    [JsonPropertyName("campaign_name")]
    public string? CampaignName { get; set; }

    [JsonPropertyName("adset_id")]
    public string? AdSetId { get; set; }

    [JsonPropertyName("adset_name")]
    public string? AdSetName { get; set; }

    [JsonPropertyName("ad_id")]
    public string? AdId { get; set; }

    [JsonPropertyName("ad_name")]
    public string? AdName { get; set; }

    [JsonPropertyName("date_start")]
    public string? DateStart { get; set; }

    [JsonPropertyName("date_stop")]
    public string? DateStop { get; set; }

    // Core metrics
    [JsonPropertyName("impressions")]
    public string Impressions { get; set; } = "0";

    [JsonPropertyName("clicks")]
    public string Clicks { get; set; } = "0";

    [JsonPropertyName("spend")]
    public string Spend { get; set; } = "0";

    [JsonPropertyName("reach")]
    public string? Reach { get; set; }

    [JsonPropertyName("frequency")]
    public string? Frequency { get; set; }

    // Conversion metrics
    [JsonPropertyName("actions")]
    public List<MetaAction>? Actions { get; set; }

    [JsonPropertyName("action_values")]
    public List<MetaActionValue>? ActionValues { get; set; }

    // Cost metrics
    [JsonPropertyName("cpc")]
    public string? Cpc { get; set; }

    [JsonPropertyName("cpm")]
    public string? Cpm { get; set; }

    [JsonPropertyName("cpp")]
    public string? Cpp { get; set; }

    [JsonPropertyName("ctr")]
    public string? Ctr { get; set; }

    [JsonPropertyName("cost_per_action_type")]
    public List<MetaActionCost>? CostPerActionType { get; set; }

    // Video metrics
    [JsonPropertyName("video_30_sec_watched_actions")]
    public List<MetaAction>? Video30SecWatchedActions { get; set; }

    [JsonPropertyName("video_p25_watched_actions")]
    public List<MetaAction>? VideoP25WatchedActions { get; set; }

    [JsonPropertyName("video_p50_watched_actions")]
    public List<MetaAction>? VideoP50WatchedActions { get; set; }

    [JsonPropertyName("video_p75_watched_actions")]
    public List<MetaAction>? VideoP75WatchedActions { get; set; }

    [JsonPropertyName("video_p100_watched_actions")]
    public List<MetaAction>? VideoP100WatchedActions { get; set; }

    // Breakdown dimensions
    [JsonPropertyName("age")]
    public string? Age { get; set; }

    [JsonPropertyName("gender")]
    public string? Gender { get; set; }

    [JsonPropertyName("country")]
    public string? Country { get; set; }

    [JsonPropertyName("region")]
    public string? Region { get; set; }

    [JsonPropertyName("dma")]
    public string? Dma { get; set; }

    [JsonPropertyName("publisher_platform")]
    public string? PublisherPlatform { get; set; }

    [JsonPropertyName("platform_position")]
    public string? PlatformPosition { get; set; }

    [JsonPropertyName("device_platform")]
    public string? DevicePlatform { get; set; }

    // Calculated properties
    public double GetImpressions() => double.TryParse(Impressions, out var val) ? val : 0;
    public double GetClicks() => double.TryParse(Clicks, out var val) ? val : 0;
    public double GetSpend() => double.TryParse(Spend, out var val) ? val : 0;
    public double GetReach() => double.TryParse(Reach, out var val) ? val : 0;
    public double GetFrequency() => double.TryParse(Frequency, out var val) ? val : 0;
    public double GetCpc() => double.TryParse(Cpc, out var val) ? val : 0;
    public double GetCpm() => double.TryParse(Cpm, out var val) ? val : 0;
    public double GetCtr() => double.TryParse(Ctr, out var val) ? val : 0;

    public double GetPurchases()
    {
        var purchaseAction = Actions?.FirstOrDefault(a => a.ActionType == "purchase" || a.ActionType == "offsite_conversion.fb_pixel_purchase");
        return double.TryParse(purchaseAction?.Value, out var val) ? val : 0;
    }

    public double GetPurchaseValue()
    {
        var purchaseValue = ActionValues?.FirstOrDefault(a => a.ActionType == "purchase" || a.ActionType == "offsite_conversion.fb_pixel_purchase");
        return double.TryParse(purchaseValue?.Value, out var val) ? val : 0;
    }

    public double GetRoas()
    {
        var spend = GetSpend();
        if (spend == 0) return 0;
        var revenue = GetPurchaseValue();
        return revenue / spend;
    }

    public double GetCpa()
    {
        var purchases = GetPurchases();
        if (purchases == 0) return 0;
        return GetSpend() / purchases;
    }

    public double GetLeads()
    {
        var leadAction = Actions?.FirstOrDefault(a => a.ActionType == "lead" || a.ActionType == "offsite_conversion.fb_pixel_lead");
        return double.TryParse(leadAction?.Value, out var val) ? val : 0;
    }

    public double GetCostPerLead()
    {
        var leads = GetLeads();
        if (leads == 0) return 0;
        return GetSpend() / leads;
    }
}

/// <summary>
/// Represents an action (conversion) from Meta
/// </summary>
public class MetaAction
{
    [JsonPropertyName("action_type")]
    public string ActionType { get; set; } = string.Empty;

    [JsonPropertyName("value")]
    public string Value { get; set; } = "0";
}

/// <summary>
/// Represents an action value (revenue) from Meta
/// </summary>
public class MetaActionValue
{
    [JsonPropertyName("action_type")]
    public string ActionType { get; set; } = string.Empty;

    [JsonPropertyName("value")]
    public string Value { get; set; } = "0";
}

/// <summary>
/// Represents cost per action type from Meta
/// </summary>
public class MetaActionCost
{
    [JsonPropertyName("action_type")]
    public string ActionType { get; set; } = string.Empty;

    [JsonPropertyName("value")]
    public string Value { get; set; } = "0";
}

/// <summary>
/// Generic response wrapper for Meta API
/// </summary>
public class MetaApiResponse<T>
{
    [JsonPropertyName("data")]
    public List<T> Data { get; set; } = new();

    [JsonPropertyName("paging")]
    public MetaPaging? Paging { get; set; }
}

/// <summary>
/// Paging information for Meta API responses
/// </summary>
public class MetaPaging
{
    [JsonPropertyName("cursors")]
    public MetaCursors? Cursors { get; set; }

    [JsonPropertyName("next")]
    public string? Next { get; set; }

    [JsonPropertyName("previous")]
    public string? Previous { get; set; }
}

/// <summary>
/// Cursors for pagination
/// </summary>
public class MetaCursors
{
    [JsonPropertyName("before")]
    public string? Before { get; set; }

    [JsonPropertyName("after")]
    public string? After { get; set; }
}

/// <summary>
/// Configuration for Meta API
/// </summary>
public class MetaApiConfiguration
{
    public string AccessToken { get; set; } = string.Empty;
    public string AdAccountId { get; set; } = string.Empty;
    public string ApiVersion { get; set; } = "v21.0";
    public string BaseUrl { get; set; } = "https://graph.facebook.com";
}
