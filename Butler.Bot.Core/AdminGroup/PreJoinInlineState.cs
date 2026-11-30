namespace Butler.Bot.Core.AdminGroup;

public class PreJoinInlineState
{
    public const int CurrentVersion = 1;

    [JsonPropertyName("v")]
    public int Version { get; set; } = CurrentVersion;

    [JsonPropertyName("uid")]
    public long UserId { get; set; }
}
