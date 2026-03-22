using System.Collections.Concurrent;

namespace LinkTracker.Bot.Services;

public class UserStateMachine
{
    private readonly ConcurrentDictionary<long, UserState> _userStates = new();
    private readonly TimeSpan _timeout = TimeSpan.FromMinutes(5);

    public UserState GetOrCreateState(long userId)
    {
        return _userStates.AddOrUpdate(userId,
            _ => new UserState(),
            (_, existing) =>
            {
                existing.LastActivity = DateTime.UtcNow;
                return existing;
            });
    }

    public UserState? GetState(long userId)
    {
        _userStates.TryGetValue(userId, out var state);

        if (state != null && DateTime.UtcNow - state.LastActivity > _timeout)
        {
            _userStates.TryRemove(userId, out _);
            return null;
        }

        return state;
    }

    public void SetState(long userId, UserStateType state, string? pendingLink = null)
    {
        var userState = GetOrCreateState(userId);
        userState.CurrentState = state;
        userState.PendingLink = pendingLink;
        userState.LastActivity = DateTime.UtcNow;
    }

    public void ResetState(long userId)
    {
        _userStates.TryRemove(userId, out _);
    }

    public bool IsInState(long userId, UserStateType state)
    {
        var userState = GetState(userId);
        return userState != null && userState.CurrentState == state;
    }
}