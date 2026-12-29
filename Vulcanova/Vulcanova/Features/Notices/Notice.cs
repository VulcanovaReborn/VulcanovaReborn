using System;
using System.Text.Json.Serialization;
using LiteDB;

namespace Vulcanova.Features.Notices;

public sealed class Notice
{
    public string Id { get; set; }
    public string Level { get; set; }
    public string Title { get; set; }
    public string Summary { get; set; }
    public string SummaryHtml { get; set; }
    public string Details { get; set; }
    public string Link { get; set; }
    public bool CanDismiss { get; set; }
    public DateTime? EndsAt { get; set; }
    public NoticeAudience Audience { get; set; }

    [JsonIgnore]
    public int Order { get; set; }

    [JsonIgnore]
    public bool IsDismissed { get; set; }

    [BsonIgnore, JsonIgnore]
    public bool HasFormattedSummary => !string.IsNullOrEmpty(SummaryHtml);

    [BsonIgnore, JsonIgnore]
    public bool HasMore => !string.IsNullOrEmpty(Link) || !string.IsNullOrEmpty(Details);
}

public class NoticeVersionRange
{
    public string From { get; set; }
    public string To { get; set; }
}

public sealed class NoticePlatform : NoticeVersionRange
{
    public string Name { get; set; }
}

public sealed class NoticeAudience
{
    public NoticeVersionRange AppVersion { get; set; }
    public NoticePlatform[] Platforms { get; set; }
    public string[] Registers { get; set; }
}
