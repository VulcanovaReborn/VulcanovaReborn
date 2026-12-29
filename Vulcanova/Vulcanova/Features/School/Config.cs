using Prism.Ioc;

namespace Vulcanova.Features.School;

public static class Config
{
    public static void RegisterSchool(this IContainerRegistry container)
    {
        container.RegisterScoped<ISchoolInfoRepository, SchoolInfoRepository>();
        container.RegisterScoped<ISchoolInfoService, SchoolInfoService>();
    }
}
