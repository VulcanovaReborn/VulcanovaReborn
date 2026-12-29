using Prism.Ioc;
using Vulcanova.Features.Meetings.MeetingDetails;

namespace Vulcanova.Features.Meetings;

public static class Config
{
    public static void RegisterMeetings(this IContainerRegistry container)
    {
        container.RegisterForNavigation<MeetingDetailsView>();

        container.RegisterScoped<IMeetingsRepository, MeetingsRepository>();
        container.RegisterScoped<IMeetingsService, MeetingsService>();
    }
}
