namespace Butler.Bot.Core.AdminGroup;

public class PostJoinInlineState
{
    public const int CurrentVersion = 1;

    [JsonPropertyName("v")]
    public int Version { get; set; } = CurrentVersion;

    [JsonPropertyName("wmi")]
    public int WhoisMessageId { get; set; }

    [JsonPropertyName("uid")]
    public long UserId { get; set; }
}
