using System.ComponentModel.DataAnnotations;

namespace LinkTracker.Shared.ApiModels;

public class LinkUpdate
{
    [Required(ErrorMessage = "Id is required")]
    public long Id { get; set; }

    [Required(ErrorMessage = "Url is required")]
    public string Url { get; set; }

    public string Description { get; set; }

    [Required(ErrorMessage = "TgChatIds is required")]
    public List<long> TgChatIds { get; set; }
}