using System.Collections.Concurrent;
using LinkTracker.Bot.DataAccess.Repositories.Interfaces;
using LinkTracker.Shared.Entities;

namespace LinkTracker.Bot.DataAccess.Repositories;

public class InMemoryUserRepository : IUserRepository
{
    private readonly ConcurrentDictionary<long, ChatEntity> _chats = new();

    public Task<ChatEntity?> GetUserAsync(long userId)
    {
        _chats.TryGetValue(userId, out var chat);
        return Task.FromResult(chat);
    }

    public Task<ChatEntity> AddOrUpdateUserAsync(ChatEntity chat)
    {
        var result = _chats.AddOrUpdate(chat.Id, chat, (_, existing) =>
        {
            existing.Username = chat.Username;
            existing.FirstName = chat.FirstName;
            existing.LastName = chat.LastName;
            return existing;
        });

        return Task.FromResult(result);
    }
}
