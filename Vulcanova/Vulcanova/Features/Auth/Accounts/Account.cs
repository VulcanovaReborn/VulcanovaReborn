using System.Collections.Generic;
using LiteDB;
using Vulcanova.Uonet.Api.Auth;
using Period = Vulcanova.Features.Shared.Period;

namespace Vulcanova.Features.Auth.Accounts;

public class Account
{
    [BsonId]
    public int Id { get; set; }
    public int? PupilNumber { get; set; }
    public Pupil Pupil { get; set; }
    public Unit Unit { get; set; }
    public ConstituentUnit ConstituentUnit { get; set; }
    public bool IsActive { get; set; }
    public List<Period> Periods { get; set; }
    public string IdentityThumbprint { get; set; }
    public Login Login { get; set; }
    public string[] Capabilities { get; set; }
    public SenderEntry SenderEntry { get; set; }
    public string ClassDisplay { get; set; }
    public string Context { get; set; }
    public string Partition { get; set; }
    public int? CaretakerId { get; set; }
    public string JournalSessionId { get; set; }
    public string JournalState { get; set; }

    [BsonIgnore]
    public string SchoolAndClass => string.IsNullOrEmpty(ClassDisplay) ? Unit?.Short : $"{Unit?.Short} – {ClassDisplay}";

    [BsonIgnore]
    public string RegisterIcon { get; set; }

    [BsonIgnore]
    public string RegisterName { get; set; }

    [BsonIgnore]
    public string ProfilePhoto { get; set; }

    [BsonIgnore]
    public bool UsesJournalClient => JournalSessionId != null;

    public bool BelongsToSamePersonAs(Account other) =>
        UsesJournalClient == other.UsesJournalClient
        && Pupil.Id == other.Pupil.Id
        && CaretakerId == other.CaretakerId
        && Login?.Id == other.Login?.Id
        && Login?.LoginRole == other.Login?.LoginRole
        && Unit?.RestUrl == other.Unit?.RestUrl;
}