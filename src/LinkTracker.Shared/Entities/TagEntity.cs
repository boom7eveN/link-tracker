using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LinkTracker.Shared.Entities;

[Table("tags")]
public class TagEntity
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("name")]
    public string Name { get; set; } = string.Empty;

    public virtual ICollection<SubscriptionTagEntity> SubscriptionTags { get; set; } = new List<SubscriptionTagEntity>();
}