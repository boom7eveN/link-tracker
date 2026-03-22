using LinkTracker.Shared.Entities;

namespace LinkTracker.Scrapper.Models;

public static class LinkEntityMapper
{
    public static LinkModel ToModel(this LinkEntity entity)
    {
        return new LinkModel
        {
            Id = entity.Id,
            Url = entity.Url,
            Type = entity.Type,
            LastUpdated = entity.LastUpdated,
            Tags = entity.Subscriptions
                .SelectMany(s => s.SubscriptionTags)
                .Select(st => st.Tag.Name)
                .Distinct()
                .ToList(),
            ChatIds = entity.Subscriptions
                .Select(s => s.ChatId)
                .ToHashSet()
        };
    }

    public static LinkModel ToModel(this LinkEntity entity, long chatId)
    {
        return new LinkModel
        {
            Id = entity.Id,
            Url = entity.Url,
            Type = entity.Type,
            LastUpdated = entity.LastUpdated,
            Tags = entity.Subscriptions
                .Where(s => s.ChatId == chatId)
                .SelectMany(s => s.SubscriptionTags)
                .Select(st => st.Tag.Name)
                .Distinct()
                .ToList(),
            ChatIds = entity.Subscriptions
                .Select(s => s.ChatId)
                .ToHashSet()
        };
    }
}
