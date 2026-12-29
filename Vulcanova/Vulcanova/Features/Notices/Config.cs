using Prism.Ioc;
using Vulcanova.Features.Notices.NoticeDetails;

namespace Vulcanova.Features.Notices;

public static class Config
{
    public static void RegisterNotices(this IContainerRegistry container)
    {
        container.RegisterForNavigation<NoticeDetailsView>();

        container.RegisterSingleton<LanternClient>();
        container.RegisterSingleton<NoticesService>();
    }
}
