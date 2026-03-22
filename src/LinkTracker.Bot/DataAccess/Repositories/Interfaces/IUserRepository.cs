using LinkTracker.Shared.Entities;

namespace LinkTracker.Bot.DataAccess.Repositories.Interfaces;

public interface IUserRepository
{
    Task<ChatEntity?> GetUserAsync(long userId);
    Task<ChatEntity> AddOrUpdateUserAsync(ChatEntity chat);
}
