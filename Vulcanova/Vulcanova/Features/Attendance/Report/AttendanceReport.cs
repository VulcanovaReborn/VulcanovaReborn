using System;
using LiteDB;
using Vulcanova.Features.Shared;

namespace Vulcanova.Features.Attendance.Report;

public class AttendanceReport
{
    public string Id { get; set; }
    public DateTime DateGenerated { get; set; }
    public int AccountId { get; set; }
    public Subject Subject { get; set; }
    public int Presence { get; set; }
    public int Absence { get; set; }
    public int Late { get; set; }

    [BsonIgnore]
    public float? PresencePercentage => AttendanceReportExtensions.Percentage(Presence + Late, Absence);

    [BsonIgnore]
    public bool IsBelowHalf => Absence > Presence + Late;

    [BsonIgnore]
    public int LessonsFromHalf => Math.Abs(Presence + Late - Absence);
}