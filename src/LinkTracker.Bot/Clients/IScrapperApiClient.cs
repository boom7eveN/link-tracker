using LinkTracker.Shared;
using LinkTracker.Shared.ApiModels;


namespace LinkTracker.Bot.Clients;

public interface IScrapperApiClient
{
    Task RegisterChatAsync(long id, CancellationToken cancellationToken = default);
    Task<ListLinksResponse> GetLinksAsync(long chatId, CancellationToken cancellationToken = default);
    Task<LinkResponse> AddLinkAsync(long chatId, AddLinkRequest request, CancellationToken cancellationToken = default);
    Task<LinkResponse> RemoveLinkAsync(long chatId, RemoveLinkRequest request, CancellationToken cancellationToken = default);
    Task DeleteChatAsync(long id, CancellationToken cancellationToken = default);
}