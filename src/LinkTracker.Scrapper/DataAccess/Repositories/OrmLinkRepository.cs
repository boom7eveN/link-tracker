using LinkTracker.Scrapper.Repositories.Interfaces;
using LinkTracker.Shared.Entities;
using Microsoft.EntityFrameworkCore;

namespace LinkTracker.Scrapper.DataAccess.Repositories;

public class OrmLinkRepository(LinkTrackerDbContext context) : ILinkRepository
{
    public async Task<bool> ChatExistsAsync(long chatId)
    {
        return await context.Chats.AnyAsync(c => c.Id == chatId);
    }

    public async Task AddChatAsync(long chatId)
    {
        if (!await context.Chats.AnyAsync(c => c.Id == chatId))
        {
            context.Chats.Add(new ChatEntity { Id = chatId });
            await context.SaveChangesAsync();
        }
    }

    public async Task RemoveChatAsync(long chatId)
    {
        var chat = await context.Chats
            .Include(c => c.Subscriptions)
            .FirstOrDefaultAsync(c => c.Id == chatId);

        if (chat == null)
            return;

        var linkIds = chat.Subscriptions.Select(s => s.LinkId).Distinct().ToList();

        context.Chats.Remove(chat);
        await context.SaveChangesAsync();

        foreach (var linkId in linkIds)
        {
            var hasOtherSubs = await context.Subscriptions.AnyAsync(s => s.LinkId == linkId);
            if (!hasOtherSubs)
            {
                var link = await context.Links.FindAsync(linkId);
                if (link != null)
                    context.Links.Remove(link);
            }
        }

        await context.SaveChangesAsync();
    }

    public async Task<LinkEntity?> AddLinkToChatAsync(long chatId, string url, List<string> tags)
    {
        if (!await context.Chats.AnyAsync(c => c.Id == chatId))
            return null;

        var type = DetermineLinkType(url);
        var link = await context.Links.FirstOrDefaultAsync(l => l.Url == url);

        if (link != null)
        {
            var alreadySubscribed = await context.Subscriptions
                .AnyAsync(s => s.ChatId == chatId && s.LinkId == link.Id);

            if (alreadySubscribed)
                return null;
        }
        else
        {
            link = new LinkEntity
            {
                Url = url,
                Type = type,
                LastUpdated = DateTime.UtcNow
            };
            context.Links.Add(link);
            await context.SaveChangesAsync();
        }

        var subscription = new SubscriptionEntity
        {
            ChatId = chatId,
            LinkId = link.Id
        };
        context.Subscriptions.Add(subscription);
        await context.SaveChangesAsync();

        foreach (var tagName in tags.Where(t => !string.IsNullOrWhiteSpace(t)))
        {
            var tag = await context.Tags.FirstOrDefaultAsync(t => t.Name == tagName);
            if (tag == null)
            {
                tag = new TagEntity { Name = tagName };
                context.Tags.Add(tag);
                await context.SaveChangesAsync();
            }

            context.SubscriptionTags.Add(new SubscriptionTagEntity
            {
                SubscriptionId = subscription.Id,
                TagId = tag.Id
            });
        }

        await context.SaveChangesAsync();

        return await context.Links
            .Include(l => l.Subscriptions)
                .ThenInclude(s => s.SubscriptionTags)
                    .ThenInclude(st => st.Tag)
            .FirstOrDefaultAsync(l => l.Id == link.Id);
    }

    public async Task<LinkEntity?> RemoveLinkFromChatAsync(long chatId, string url)
    {
        var link = await context.Links
            .Include(l => l.Subscriptions)
                .ThenInclude(s => s.SubscriptionTags)
                    .ThenInclude(st => st.Tag)
            .FirstOrDefaultAsync(l => l.Url == url);

        if (link == null)
            return null;

        var subscription = link.Subscriptions.FirstOrDefault(s => s.ChatId == chatId);
        if (subscription == null)
            return null;

        context.Subscriptions.Remove(subscription);

        var hasOtherSubs = link.Subscriptions.Any(s => s.ChatId != chatId);
        if (!hasOtherSubs)
        {
            context.Links.Remove(link);
        }

        await context.SaveChangesAsync();
        return link;
    }

    public async Task<IEnumerable<LinkEntity>> GetChatLinksAsync(long chatId, string? tag = null)
    {
        var query = context.Links
            .Include(l => l.Subscriptions)
                .ThenInclude(s => s.SubscriptionTags)
                    .ThenInclude(st => st.Tag)
            .Where(l => l.Subscriptions.Any(s => s.ChatId == chatId));

        if (!string.IsNullOrEmpty(tag))
        {
            query = query.Where(l => l.Subscriptions
                .Any(s => s.ChatId == chatId && s.SubscriptionTags
                    .Any(st => EF.Functions.ILike(st.Tag.Name, $"%{tag}%"))));
        }

        return await query.ToListAsync();
    }

    public async Task<IEnumerable<LinkEntity>> GetAllLinksAsync()
    {
        return await context.Links
            .Include(l => l.Subscriptions)
                .ThenInclude(s => s.SubscriptionTags)
                    .ThenInclude(st => st.Tag)
            .ToListAsync();
    }

    public async Task UpdateLinkLastUpdatedAsync(long linkId, DateTime lastUpdated)
    {
        var link = await context.Links.FindAsync(linkId);
        if (link != null)
        {
            link.LastUpdated = lastUpdated;
            await context.SaveChangesAsync();
        }
    }

    private static string DetermineLinkType(string url)
    {
        var uri = new Uri(url);

        if (uri.Host.Contains("github.com", StringComparison.OrdinalIgnoreCase))
            return "github";

        if (uri.Host.Contains("stackoverflow.com", StringComparison.OrdinalIgnoreCase) ||
            uri.Host.Contains("stackexchange.com", StringComparison.OrdinalIgnoreCase))
            return "stackoverflow";

        return "unknown";
    }
}
