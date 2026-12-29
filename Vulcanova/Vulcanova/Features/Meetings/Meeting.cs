using System;
using LiteDB;
using Vulcanova.Core.Data;

namespace Vulcanova.Features.Meetings;

public class Meeting
{
    public AccountEntityId Id { get; set; }
    public string Topic { get; set; }
    public DateTime Date { get; set; }
    public bool HasTime { get; set; }
    public string Place { get; set; }
    public string Agenda { get; set; }

    [BsonIgnore]
    public string DateText => Date.ToString(HasTime ? "dddd, d MMMM yyyy, HH:mm" : "dddd, d MMMM yyyy");
}
