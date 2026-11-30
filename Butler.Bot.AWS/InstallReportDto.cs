namespace Butler.Bot.AWS;

public class InstallReportDto
{
    [JsonPropertyName("ButlerVersion")]
    public Version ButlerVersion { get; set; } = new Version();

    [JsonPropertyName("Status")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public InstallStatus Status { get; set; } = InstallStatus.Fail;

    [JsonPropertyName("Entries")]
    public Dictionary<string, Entry> Entries { get; init; } = new Dictionary<string, Entry>();

    public class Entry
    {
        [JsonPropertyName("Status")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public InstallStatus Status { get; set; } = InstallStatus.Fail;

        [JsonPropertyName("Description")]
        public string Description { get; set; } = string.Empty;
    }
}

