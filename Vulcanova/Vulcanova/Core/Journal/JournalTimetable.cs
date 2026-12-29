using Vulcanova.Features.Timetable;
using Vulcanova.Features.Timetable.Changes;

namespace Vulcanova.Core.Journal;

public sealed record JournalTimetable(TimetableEntry[] Entries, TimetableChangeEntry[] Changes);
