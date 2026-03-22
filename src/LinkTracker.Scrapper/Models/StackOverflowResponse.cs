using System.Text.Json.Serialization;

namespace LinkTracker.Scrapper.Models;

public class StackOverflowResponse
{
    [JsonPropertyName("items")]
    public List<StackOverflowQuestion> Items { get; set; } = [];
}

public class StackOverflowQuestion
{
    [JsonPropertyName("last_activity_date")]
    public long? LastActivityDate { get; set; }
}
