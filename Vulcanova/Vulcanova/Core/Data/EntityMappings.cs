using System;
using LiteDB;
using Vulcanova.Features.Announcements;
using Vulcanova.Features.Attendance;
using Vulcanova.Features.Attendance.Report;
using Vulcanova.Features.Auth.Accounts;
using Vulcanova.Features.Grades;
using Vulcanova.Features.Grades.Final;
using Vulcanova.Features.Meetings;
using Vulcanova.Features.Messages;
using Vulcanova.Features.Messages.Compose;
using Vulcanova.Features.Notes;
using Vulcanova.Features.Notices;
using Vulcanova.Features.School;
using Vulcanova.Features.Timetable;
using Vulcanova.Features.Timetable.Changes;
using Attachment = Vulcanova.Uonet.Api.Common.Models.Attachment;
using Change = Vulcanova.Uonet.Api.Schedule.Change;
using Correspondent = Vulcanova.Uonet.Api.MessageBox.Correspondent;
using Exam = Vulcanova.Features.Exams.Exam;
using HomeworkCompletion = Vulcanova.Features.Homework.HomeworkCompletion;
using Homework = Vulcanova.Features.Homework.Homework;
using Login = Vulcanova.Uonet.Api.Auth.Login;
using LuckyNumber = Vulcanova.Features.LuckyNumber.LuckyNumber;
using MessageBox = Vulcanova.Features.Messages.MessageBox;
using Period = Vulcanova.Features.Shared.Period;
using SenderEntry = Vulcanova.Uonet.Api.Auth.SenderEntry;
using Subject = Vulcanova.Features.Shared.Subject;

namespace Vulcanova.Core.Data;

public static class EntityMappings
{
    // LiteDB publishes a mapping before filling it in, so building one on first use fails when queries run in parallel.
    public static void BuildAll(BsonMapper mapper)
    {
        mapper.Entity<AccountEntityId>();
        mapper.Entity<AccountEntityId<int>>();
        mapper.Entity<AccountEntityId<string>>();
        mapper.Entity<AccountEntityId<Guid>>();

        mapper.Entity<Account>();
        mapper.Entity<Pupil>();
        mapper.Entity<Unit>();
        mapper.Entity<ConstituentUnit>();
        mapper.Entity<Period>();
        mapper.Entity<Login>();
        mapper.Entity<SenderEntry>();

        mapper.Entity<Subject>();
        mapper.Entity<Attachment>();
        mapper.Entity<Grade>();
        mapper.Entity<Column>();
        mapper.Entity<AverageGrade>();
        mapper.Entity<FinalGradesEntry>();

        mapper.Entity<Lesson>();
        mapper.Entity<PresenceType>();
        mapper.Entity<AttendanceReport>();
        mapper.Entity<TimetableEntry>();
        mapper.Entity<TimetableTimeSlot>();
        mapper.Entity<TimetableChangeEntry>();
        mapper.Entity<Change>();

        mapper.Entity<Exam>();
        mapper.Entity<Homework>();
        mapper.Entity<HomeworkCompletion>();
        mapper.Entity<LuckyNumber>();
        mapper.Entity<Note>();
        mapper.Entity<Announcement>();
        mapper.Entity<Meeting>();
        mapper.Entity<SchoolInfo>();

        mapper.Entity<Notice>();
        mapper.Entity<NoticeAudience>();
        mapper.Entity<NoticeVersionRange>();
        mapper.Entity<NoticePlatform>();

        mapper.Entity<MessageBox>();
        mapper.Entity<Message>();
        mapper.Entity<Correspondent>();
        mapper.Entity<AddressBookEntry>();
    }
}
