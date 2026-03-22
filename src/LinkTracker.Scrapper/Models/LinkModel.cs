namespace LinkTracker.Scrapper.Models;

public class LinkModel
{
    public long Id { get; set; }
    public string Url { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = new List<string>();
    public List<string> Filters { get; set; } = new List<string>();
    public DateTime LastUpdated { get; set; }
    public string Type { get; set; } = string.Empty;
    public HashSet<long> ChatIds { get; set; } = new();
}
