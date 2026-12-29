using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Vulcanova.Features.Announcements;
using Vulcanova.Features.Attendance;
using Vulcanova.Features.Auth.Accounts;
using Vulcanova.Features.Exams;
using Vulcanova.Features.Grades;
using Vulcanova.Features.Grades.Final;
using Vulcanova.Features.Homework;
using Vulcanova.Features.Meetings;
using Vulcanova.Features.Messages;
using Vulcanova.Features.Messages.Compose;
using Vulcanova.Features.Notes;
using Vulcanova.Features.School;
using Vulcanova.Uonet.Api.MessageBox;
using AddressBookEntry = Vulcanova.Features.Messages.Compose.AddressBookEntry;

namespace Vulcanova.Core.Journal;

public interface IJournalClient
{
    IReadOnlyList<JournalProvider> Providers { get; }

    Task<Account[]> SignInAsync(JournalProvider provider, IReadOnlyDictionary<string, string> fields);
    Task<Account[]> SignInWithTokenAsync(string token, string pin, string instanceUrl);
    Task SignOutAsync(string sessionId);
    Task<bool> RefreshAccountAsync(Account account);
    Task<JournalProvider> GetProviderAsync(Account account);
    Task<string> GetBackendAsync(Account account);
    Task<bool> IsSameLoginAsync(Account signedIn, Account stored);

    Task<Grade[]> GetGradesAsync(Account account, int periodId);
    Task<FinalGradesEntry[]> GetFinalGradesAsync(Account account, int periodId);
    Task<AverageGrade[]> GetAverageGradesAsync(Account account, int periodId);
    Task<JournalTimetable> GetTimetableAsync(Account account, DateTime from, DateTime to);
    Task<Lesson[]> GetLessonsAsync(Account account, DateTime from, DateTime to);
    Task JustifyAbsenceAsync(Account account, IReadOnlyCollection<Lesson> lessons, string message);
    Task<Exam[]> GetExamsAsync(Account account, DateTime from);
    Task<Homework[]> GetHomeworkAsync(Account account, DateTime from);
    Task<Note[]> GetNotesAsync(Account account);
    Task<int?> GetLuckyNumberAsync(Account account);

    bool ProvidesAnnouncements(Account account);
    Task<Announcement[]> GetAnnouncementsAsync(Account account);
    bool ProvidesMeetings(Account account);
    Task<Meeting[]> GetMeetingsAsync(Account account);
    Task<SchoolInfo> GetSchoolInfoAsync(Account account);

    bool CanSendMessages(Account account);
    bool CanReplyToMessages(Account account);
    bool CanMoveMessagesToTrash(Account account);
    Task MoveMessageToTrashAsync(Account account, Message message);
    bool LoadingContentMarksAsRead(Account account);
    bool ExcusesWholeDays(Account account);
    MessageBox[] GetMessageBoxes(Account account);
    Task<Message[]> GetMessagesAsync(Account account, Guid messageBoxId, MessageBoxFolder folder);
    Task LoadMessageContentAsync(Account account, Message message);
    Task MarkMessageAsReadAsync(Account account, Message message);
    Task<AddressBookEntry[]> GetRecipientsAsync(Account account, Guid messageBoxId);
    Task SendMessageAsync(Account account, AddressBookEntry recipient, string subject, string content,
        Message inReplyTo);
}
