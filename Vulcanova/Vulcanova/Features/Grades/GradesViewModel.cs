using System.Reactive.Disposables.Fluent;
using System.Reactive.Disposables;
using System.Collections.Generic;
using System;
using System.Reactive.Linq;
using Prism.Navigation;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Core.Mvvm;
using Vulcanova.Core.Uonet;
using Vulcanova.Features.Auth.AccountPicker;
using Vulcanova.Features.Grades.Final;
using Vulcanova.Features.Grades.Summary;
using Vulcanova.Features.Shared;

namespace Vulcanova.Features.Grades;

public partial class GradesViewModel : ViewModelBase
{
    [Reactive] public partial GradesSummaryViewModel GradesSummaryViewModel { get; private set; }
    [Reactive] public partial FinalGradesViewModel FinalGradesViewModel { get; private set; }
    [Reactive] public partial AccountAwarePageTitleViewModel AccountViewModel { get; private set; }

        
    [Reactive] public partial int SelectedViewModelIndex { get; set; }

    [Reactive] public partial IEnumerable<Period> Periods { get; private set; }
    [Reactive] public partial Period SelectedPeriod { get; private set; }

    public GradesViewModel(
        GradesSummaryViewModel gradesSummaryViewModel,
        FinalGradesViewModel finalGradesViewModel,
        AccountAwarePageTitleViewModel accountViewModel,
        AccountContext accountContext,
        INavigationService navigationService) : base(navigationService)
    {
        GradesSummaryViewModel = gradesSummaryViewModel;
        Disposables.Add(Disposable.Create(gradesSummaryViewModel.Destroy));
        FinalGradesViewModel = finalGradesViewModel;
        Disposables.Add(Disposable.Create(finalGradesViewModel.Destroy));
        AccountViewModel = accountViewModel.DisposeWith(Disposables);
        
        var accountSetObservable = accountContext.WhenAnyValue(ctx => ctx.Account)
            .WhereNotNull();
        
        accountSetObservable.Select(a => a.Periods)
            .BindTo(this, vm => vm.Periods)
            .DisposeWith(Disposables);
        
        accountSetObservable.Select(a => a.Periods.CurrentOrLast())
            .BindTo(this, vm => vm.SelectedPeriod)
            .DisposeWith(Disposables);

        var periodSetObservable = this.WhenAnyValue(vm => vm.SelectedPeriod)
            .WhereNotNull()
            .Select(p => p.Id);

        periodSetObservable.Subscribe(ShowPeriod);
    }

    private void ShowPeriod(int periodId)
    {
        // Periods of different accounts can share an id, which alone would not reload the grades.
        GradesSummaryViewModel.PeriodId = null;
        FinalGradesViewModel.PeriodId = null;

        GradesSummaryViewModel.PeriodId = periodId;
        FinalGradesViewModel.PeriodId = periodId;
    }
}