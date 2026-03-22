namespace LinkTracker.Bot.Services;

public enum UserStateType
{
    None,
    AwaitingLinkForTrack,
    AwaitingTagsForTrack,
    AwaitingLinkForUntrack
}

public class UserState
{
    public UserStateType CurrentState { get; set; } = UserStateType.None;
    public string? PendingLink { get; set; }
    public DateTime LastActivity { get; set; } = DateTime.UtcNow;
}