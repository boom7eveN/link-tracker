using System.Collections.Concurrent;
using LinkTracker.Scrapper.Repositories.Interfaces;
using LinkTracker.Shared.Entities;

namespace LinkTracker.Scrapper.DataAccess.Repositories;

public class InMemoryLinkRepository : ILinkRepository
{
    private readonly ConcurrentDictionary<long, ChatEntity> _chats = new();
    private readonly ConcurrentDictionary<long, LinkEntity> _links = new();
    private readonly ConcurrentDictionary<string, long> _urlToLinkId = new();
    private readonly ConcurrentDictionary<long, SubscriptionEntity> _subscriptions = new();
    private readonly ConcurrentDictionary<string, TagEntity> _tagsByName = new();
    private long _nextLinkId;
    private long _nextSubscriptionId;
    private int _nextTagId;

    public Task<bool> ChatExistsAsync(long chatId)
    {
        return Task.FromResult(_chats.ContainsKey(chatId));
    }

    public Task AddChatAsync(long chatId)
    {
        _chats.TryAdd(chatId, new ChatEntity { Id = chatId });
        return Task.CompletedTask;
    }

    public Task RemoveChatAsync(long chatId)
    {
        if (!_chats.TryRemove(chatId, out _))
            return Task.CompletedTask;

        var chatSubs = _subscriptions.Values.Where(s => s.ChatId == chatId).ToList();

        foreach (var sub in chatSubs)
        {
            _subscriptions.TryRemove(sub.Id, out _);

            if (_links.TryGetValue(sub.LinkId, out var link))
            {
                link.Subscriptions.Remove(sub);
            }

            var hasOtherSubs = _subscriptions.Values.Any(s => s.LinkId == sub.LinkId);
            if (!hasOtherSubs && _links.TryRemove(sub.LinkId, out var removedLink))
            {
                _urlToLinkId.TryRemove(removedLink.Url, out _);
            }
        }

        return Task.CompletedTask;
    }

    public Task<LinkEntity?> AddLinkToChatAsync(long chatId, string url, List<string> tags)
    {
        if (!_chats.TryGetValue(chatId, out var chat))
            return Task.FromResult<LinkEntity?>(null);

        var type = DetermineLinkType(url);
        LinkEntity link;

        if (_urlToLinkId.TryGetValue(url, out var existingLinkId)
            && _links.TryGetValue(existingLinkId, out var existingLink))
        {
            if (_subscriptions.Values.Any(s => s.ChatId == chatId && s.LinkId == existingLinkId))
                return Task.FromResult<LinkEntity?>(null);

            link = existingLink;
        }
        else
        {
            var linkId = Interlocked.Increment(ref _nextLinkId);
            link = new LinkEntity
            {
                Id = linkId,
                Url = url,
                Type = type,
                LastUpdated = DateTime.UtcNow
            };
            _links.TryAdd(linkId, link);
            _urlToLinkId.TryAdd(url, linkId);
        }

        var subId = Interlocked.Increment(ref _nextSubscriptionId);
        var subscription = new SubscriptionEntity
        {
            Id = subId,
            ChatId = chatId,
            LinkId = link.Id,
            Link = link,
            Chat = chat
        };

        foreach (var tagName in tags.Where(t => !string.IsNullOrWhiteSpace(t)))
        {
            var tag = _tagsByName.GetOrAdd(tagName, name => new TagEntity
            {
                Id = Interlocked.Increment(ref _nextTagId),
                Name = name
            });

            subscription.SubscriptionTags.Add(new SubscriptionTagEntity
            {
                SubscriptionId = subId,
                TagId = tag.Id,
                Subscription = subscription,
                Tag = tag
            });
        }

        _subscriptions.TryAdd(subId, subscription);
        link.Subscriptions.Add(subscription);
        chat.Subscriptions.Add(subscription);

        return Task.FromResult<LinkEntity?>(link);
    }

    public Task<LinkEntity?> RemoveLinkFromChatAsync(long chatId, string url)
    {
        if (!_chats.ContainsKey(chatId))
            return Task.FromResult<LinkEntity?>(null);

        if (!_urlToLinkId.TryGetValue(url, out var linkId) || !_links.TryGetValue(linkId, out var link))
            return Task.FromResult<LinkEntity?>(null);

        var sub = _subscriptions.Values.FirstOrDefault(s => s.ChatId == chatId && s.LinkId == linkId);
        if (sub == null)
            return Task.FromResult<LinkEntity?>(null);

        _subscriptions.TryRemove(sub.Id, out _);
        link.Subscriptions.Remove(sub);

        if (!_subscriptions.Values.Any(s => s.LinkId == linkId))
        {
            _links.TryRemove(linkId, out _);
            _urlToLinkId.TryRemove(url, out _);
        }

        return Task.FromResult<LinkEntity?>(link);
    }

    public Task<IEnumerable<LinkEntity>> GetChatLinksAsync(long chatId, string? tag = null)
    {
        if (!_chats.ContainsKey(chatId))
            return Task.FromResult(Enumerable.Empty<LinkEntity>());

        var chatSubs = _subscriptions.Values.Where(s => s.ChatId == chatId).AsEnumerable();

        if (!string.IsNullOrEmpty(tag))
        {
            chatSubs = chatSubs.Where(s =>
                s.SubscriptionTags.Any(st =>
                    st.Tag.Name.Contains(tag, StringComparison.OrdinalIgnoreCase)));
        }

        var links = chatSubs
            .Select(s => _links.GetValueOrDefault(s.LinkId))
            .Where(l => l != null)
            .Cast<LinkEntity>()
            .DistinctBy(l => l.Id);

        return Task.FromResult(links);
    }

    public Task<IEnumerable<LinkEntity>> GetAllLinksAsync()
    {
        return Task.FromResult<IEnumerable<LinkEntity>>(_links.Values.ToList());
    }

    public Task UpdateLinkLastUpdatedAsync(long linkId, DateTime lastUpdated)
    {
        if (_links.TryGetValue(linkId, out var link))
        {
            link.LastUpdated = lastUpdated;
        }

        return Task.CompletedTask;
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
