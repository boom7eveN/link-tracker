using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LinkTracker.Shared.Entities;

[Table("links")]
public class LinkEntity
{
    [Key]
    [Column("id")]
    public long Id { get; set; }

    [Column("url")]
    public string Url { get; set; } = string.Empty;

    [Column("type")]
    public string Type { get; set; } = string.Empty;

    [Column("last_updated")]
    public DateTime LastUpdated { get; set; }
    
    public virtual ICollection<SubscriptionEntity> Subscriptions { get; set; } = new List<SubscriptionEntity>();
}