using LinkTracker.Shared.Entities;

namespace LinkTracker.Scrapper.Repositories.Interfaces;

public interface ILinkRepository
{
    Task<bool> ChatExistsAsync(long chatId);
    Task AddChatAsync(long chatId);
    Task RemoveChatAsync(long chatId);
    Task<LinkEntity?> AddLinkToChatAsync(long chatId, string url, List<string> tags);
    Task<LinkEntity?> RemoveLinkFromChatAsync(long chatId, string url);
    Task<IEnumerable<LinkEntity>> GetChatLinksAsync(long chatId, string? tag = null);
    Task<IEnumerable<LinkEntity>> GetAllLinksAsync();
    Task UpdateLinkLastUpdatedAsync(long linkId, DateTime lastUpdated);
}
