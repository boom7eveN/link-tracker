namespace LinkTracker.Shared.ApiModels;

public class AddLinkRequest
{
    public string Link { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = [];
    public List<string> Filters { get; set; } = [];
}