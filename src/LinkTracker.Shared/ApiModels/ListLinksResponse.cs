namespace LinkTracker.Shared.ApiModels;

public class ListLinksResponse
{
    public LinkResponse[] Links { get; set; } = [];
    public int Size { get; set; }
}