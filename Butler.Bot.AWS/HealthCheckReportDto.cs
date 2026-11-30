namespace Butler.Bot.AWS;

public class HealthCheckReportDto
{
    [JsonPropertyName("ButlerVersion")]
    public Version ButlerVersion { get; set; } = new Version();

    [JsonPropertyName("Status")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public HealthStatus Status { get; set; } = HealthStatus.Unhealthy;

    [JsonPropertyName("Entries")]
    public Dictionary<string, Entry> Entries { get; init; } = new Dictionary<string, Entry>();

    public class Entry
    {
        [JsonPropertyName("Status")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public HealthStatus Status { get; set; } = HealthStatus.Unhealthy;

        [JsonPropertyName("Description")]
        public string Description { get; set; } = string.Empty;
    }
}

