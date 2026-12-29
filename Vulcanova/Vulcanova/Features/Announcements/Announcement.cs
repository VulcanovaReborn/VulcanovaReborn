using System;
using LiteDB;
using Vulcanova.Core.Data;
using Vulcanova.Core.Layout.Controls;

namespace Vulcanova.Features.Announcements;

public class Announcement
{
    public AccountEntityId Id { get; set; }
    public string Name { get; set; }
    public string Content { get; set; }
    public string CreatorName { get; set; }
    public DateTime? Date { get; set; }
    public DateTime? DateTo { get; set; }

    [BsonIgnore]
    public string Preview => HtmlText.ToPlainText(Content);
}
