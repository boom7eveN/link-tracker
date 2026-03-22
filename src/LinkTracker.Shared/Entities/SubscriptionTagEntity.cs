using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace LinkTracker.Shared.Entities;

[Table("subscription_tags")]
[PrimaryKey(nameof(SubscriptionId), nameof(TagId))]
public class SubscriptionTagEntity
{
    [Column("subscription_id")]
    public long SubscriptionId { get; set; }

    [Column("tag_id")]
    public int TagId { get; set; }

    [ForeignKey("SubscriptionId")]
    public virtual SubscriptionEntity Subscription { get; set; } = null!;

    [ForeignKey("TagId")]
    public virtual TagEntity Tag { get; set; } = null!;
}