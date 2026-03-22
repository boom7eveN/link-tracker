namespace LinkTracker.Scrapper.Models;

public class ChatLinksModel
{
    public Dictionary<long, LinkModel> Links { get; set; } = new();
}