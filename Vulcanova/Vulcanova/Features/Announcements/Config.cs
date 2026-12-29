using Prism.Ioc;
using Vulcanova.Features.Announcements.AnnouncementDetails;

namespace Vulcanova.Features.Announcements;

public static class Config
{
    public static void RegisterAnnouncements(this IContainerRegistry container)
    {
        container.RegisterForNavigation<AnnouncementDetailsView>();

        container.RegisterScoped<IAnnouncementsRepository, AnnouncementsRepository>();
        container.RegisterScoped<IAnnouncementsService, AnnouncementsService>();
    }
}
