using System;
using Vulcanova.Features.Auth.Accounts;

namespace Vulcanova.Features.LuckyNumber;

public class LuckyNumber
{
    public int AccountId { get; set; }
    public int ConstituentId { get; set; }
    public DateTime Date { get; set; }
    public int Number { get; set; }

    public bool BelongsTo(Account account, DateTime day) =>
        Number != 0
        && Number == account.PupilNumber
        && AccountId == account.Id
        && Date.Date == day.Date;
}