using System.Threading.Tasks;

namespace Vulcanova.Features.School;

public interface ISchoolInfoRepository
{
    Task<SchoolInfo> GetSchoolInfoAsync(int accountId);
    Task UpdateSchoolInfoAsync(SchoolInfo schoolInfo);
}
