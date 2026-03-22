namespace LinkTracker.Shared.ApiModels;

public class LinkResponse
{
    public long Id { get; set; }
    public string Url { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = [];
    public List<string> Filters { get; set; } = [];
}