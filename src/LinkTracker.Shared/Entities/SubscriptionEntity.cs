using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LinkTracker.Shared.Entities;

[Table("subscriptions")]
public class SubscriptionEntity
{
    [Key]
    [Column("id")]
    public long Id { get; set; }

    [Column("chat_id")]
    public long ChatId { get; set; }

    [Column("link_id")]
    public long LinkId { get; set; }
    
    [ForeignKey("ChatId")]
    public virtual ChatEntity Chat { get; set; } = null!;

    [ForeignKey("LinkId")]
    public virtual LinkEntity Link { get; set; } = null!;

    public virtual ICollection<SubscriptionTagEntity> SubscriptionTags { get; set; } = new List<SubscriptionTagEntity>();
}