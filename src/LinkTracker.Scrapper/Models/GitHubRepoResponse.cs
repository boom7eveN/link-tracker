using System.Text.Json.Serialization;

namespace LinkTracker.Scrapper.Models;

public class GitHubRepoResponse
{
    [JsonPropertyName("updated_at")]
    public DateTime? UpdatedAt { get; set; }
}
