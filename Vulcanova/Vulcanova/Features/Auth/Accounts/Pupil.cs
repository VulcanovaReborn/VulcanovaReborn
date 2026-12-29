using System.Linq;
using LiteDB;

namespace Vulcanova.Features.Auth.Accounts;

public class Pupil
{
    public int Id { get; set; }
    public int LoginId { get; set; }
    public string LoginValue { get; set; }
    public string FirstName { get; set; }
    public string SecondName { get; set; }
    public string Surname { get; set; }
    public bool Sex { get; set; }

    [BsonIgnore]
    public string GivenName => FirstName?.Trim().Split(' ')[0];

    [BsonIgnore]
    public string Initials => string.Concat(new[] { FirstName, Surname }
        .Where(x => !string.IsNullOrEmpty(x))
        .Select(x => x[0]));
}