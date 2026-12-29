using Prism.Navigation;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Vulcanova.Features.Attendance.Report;
using Vulcanova.Features.Auth.AccountPicker;

namespace Vulcanova.Features.Attendance;

public partial class AttendanceViewModel : ReactiveObject, INavigationAware, IDestructible
{
    public AttendanceDetailedViewModel AttendanceDetailedViewModel { get; }
    public AttendanceReportViewModel AttendanceReportViewModel { get; }
    public AccountAwarePageTitleViewModel AccountViewModel { get; private set; }
    
    [Reactive] public partial int SelectedViewModelIndex { get; set; }

    public AttendanceViewModel(
        AttendanceDetailedViewModel attendanceDetailedViewModel,
        AttendanceReportViewModel attendanceReportViewModel,
        AccountAwarePageTitleViewModel accountViewModel)
    {
        AttendanceDetailedViewModel = attendanceDetailedViewModel;
        AttendanceReportViewModel = attendanceReportViewModel;
        AccountViewModel = accountViewModel;
    }

    public void Destroy()
    {
        AttendanceDetailedViewModel.Destroy();
        AttendanceReportViewModel.Dispose();
        AccountViewModel.Dispose();
    }

    public void OnNavigatedFrom(INavigationParameters parameters)
    {
        AttendanceDetailedViewModel.OnNavigatedFrom(parameters);
    }

    public void OnNavigatedTo(INavigationParameters parameters)
    {
        AttendanceDetailedViewModel.OnNavigatedTo(parameters);
    }
}