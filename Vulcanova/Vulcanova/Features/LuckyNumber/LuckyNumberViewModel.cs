using Vulcanova.Core.Rx;
using System.Reactive.Disposables.Fluent;
using System.Reactive.Disposables;
using System;
using System.Reactive;
using System.Reactive.Linq;
using System.Threading.Tasks;
using Prism.Navigation;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Core.Mvvm;
using Vulcanova.Features.Auth.AccountPicker;
using Vulcanova.Features.Shared;

namespace Vulcanova.Features.LuckyNumber;

public partial class LuckyNumberViewModel : ViewModelBase
{
    public ReactiveCommand<Unit, LuckyNumber> GetLuckyNumber { get; }

    private readonly ObservableAsPropertyHelper<LuckyNumber> _luckyNumber;
    public LuckyNumber LuckyNumber => _luckyNumber?.Value;

    [Reactive] public partial bool IsUsedBySchool { get; private set; }

    [Reactive] public partial AccountAwarePageTitleViewModel AccountViewModel { get; private set; }

    private readonly ILuckyNumberService _luckyNumberService;

    public LuckyNumberViewModel(
        INavigationService navigationService,
        AccountContext accountContext,
        CurrentDay currentDay,
        AccountAwarePageTitleViewModel accountViewModel,
        ILuckyNumberService luckyNumberService) : base(navigationService)
    {
        _luckyNumberService = luckyNumberService;

        AccountViewModel = accountViewModel.DisposeWith(Disposables);

        GetLuckyNumber = ReactiveCommand.CreateFromObservable((Unit _) =>
        {
            if (accountContext.Account is not { } account)
            {
                return Observable.Return<LuckyNumber>(null);
            }

            var displayed = LuckyNumber?.AccountId == account.Id && LuckyNumber.Date.Date == currentDay.Date ? LuckyNumber : null;

            return Observable.FromAsync(() => GetLuckyNumberAsync(account))
                .StartWith(displayed)
                .TakeUntilOtherAccount(accountContext);
        });
        _luckyNumber = GetLuckyNumber.ToProperty(
            this,
            vm => vm.LuckyNumber,
            scheduler: RxSchedulers.MainThreadScheduler);

        accountContext.WhenAnyValue(ctx => ctx.Account)
            .WhereNotNull()
            .CombineLatest(currentDay.WhenAnyValue(x => x.Date))
            .Select(_ => Unit.Default)
            .InvokeCommandWhenReady(GetLuckyNumber)
            .DisposeWith(Disposables);
    }

    private async Task<LuckyNumber> GetLuckyNumberAsync(Auth.Accounts.Account account)
    {
        var luckyNumber = await _luckyNumberService.GetLuckyNumberAsync(account.Id, DateTime.Now);
        IsUsedBySchool = await _luckyNumberService.IsUsedBySchoolAsync(account);

        return luckyNumber;
    }
}