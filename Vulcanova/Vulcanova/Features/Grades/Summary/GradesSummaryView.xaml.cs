using System.Reactive.Disposables;
using ReactiveUI;
using Vulcanova.Core.Rx;

namespace Vulcanova.Features.Grades.Summary;

public partial class GradesSummaryView
{
    public GradesSummaryView()
    {
        InitializeComponent();

        this.WhenActivated(disposable =>
        {
            this.BindForceRefresh(RefreshView, v => v.ViewModel.GetGrades, true)
                .DisposeWith(disposable);
        });
    }
}