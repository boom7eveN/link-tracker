using LinkTracker.Shared.Entities;
using Microsoft.EntityFrameworkCore;

namespace LinkTracker.Scrapper.DataAccess;

public class LinkTrackerDbContext(DbContextOptions<LinkTrackerDbContext> options) : DbContext(options)
{
    public DbSet<ChatEntity> Chats { get; set; }
    public DbSet<LinkEntity> Links { get; set; }
    public DbSet<SubscriptionEntity> Subscriptions { get; set; }
    public DbSet<TagEntity> Tags { get; set; }
    public DbSet<SubscriptionTagEntity> SubscriptionTags { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
    }
}