using LinkTracker.Bot.DataAccess.Repositories.Interfaces;
using LinkTracker.Shared.Entities;
using Microsoft.EntityFrameworkCore;

namespace LinkTracker.Bot.DataAccess.Repositories;

public class OrmUserRepository(LinkTrackerDbContext context) : IUserRepository
{
    public async Task<ChatEntity?> GetUserAsync(long userId)
    {
        return await context.Chats.FirstOrDefaultAsync(x => x.Id == userId);
    }

    public async Task<ChatEntity> AddOrUpdateUserAsync(ChatEntity chat)
    {
        var existing = await context.Chats.FindAsync(chat.Id);

        if (existing == null)
        {
            context.Chats.Add(chat);
            await context.SaveChangesAsync();
            return chat;
        }

        existing.Username = chat.Username;
        existing.FirstName = chat.FirstName;
        existing.LastName = chat.LastName;

        await context.SaveChangesAsync();
        return existing;
    }
}
