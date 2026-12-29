using System;
using System.Threading.Tasks;
using Vulcanova.Features.Auth.Accounts;

namespace Vulcanova.Features.LuckyNumber;

public interface ILuckyNumberService
{
    Task<LuckyNumber> GetLuckyNumberAsync(int accountId, DateTime dateTime);

    Task<bool> IsUsedBySchoolAsync(Account account);
}