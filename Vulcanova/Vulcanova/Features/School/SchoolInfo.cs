using LiteDB;

namespace Vulcanova.Features.School;

public class SchoolInfo
{
    [BsonId(false)]
    public int AccountId { get; set; }
    public string Name { get; set; }
    public string Address { get; set; }
    public string HeadTeacher { get; set; }
    public string WebsiteUrl { get; set; }
    public string Email { get; set; }
    public string[] PhoneNumbers { get; set; } = [];
}
