using System;
using System.Globalization;
using System.Reactive.Linq;
using ReactiveUI;
using ReactiveUI.SourceGenerators;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Storage;

namespace Vulcanova.Features.Settings;

public partial class AppSettings : ReactiveObject
{
    private const string DisableReadReceiptsKey = "Options_DisableReadReceipts";
    [Reactive] public partial bool DisableReadReceipts { get; set; } = Preferences.Get(DisableReadReceiptsKey, false);

    private const string ForceAverageCalculationByAppKey = "Options_ForceAverageCalculationByApp";
    [Reactive]
    public partial bool ForceAverageCalculationByApp { get; set; } = Preferences.Get(ForceAverageCalculationByAppKey, false);
    
    private const string LongPressToShareGradeKey = "Options_LongPressToShareGrade";
    [Reactive]
    public partial bool LongPressToShareGrade { get; set; } = Preferences.Get(LongPressToShareGradeKey, true);

    private const string HideFailingGradesKey = "Options_HideFailingGrades";
    [Reactive]
    public partial bool HideFailingGrades { get; set; } = Preferences.Get(HideFailingGradesKey, false);

    private const string ShowAttendanceThresholdKey = "Options_ShowAttendanceThreshold";
    [Reactive]
    public partial bool ShowAttendanceThreshold { get; set; } = Preferences.Get(ShowAttendanceThresholdKey, true);

    private const string ReportInstallsKey = "Options_ReportInstalls";
    [Reactive]
    public partial bool ReportInstalls { get; set; } = Preferences.Get(ReportInstallsKey, true);

    private const string ReportErrorsKey = "Options_ReportErrors";
    [Reactive]
    public partial bool ReportErrors { get; set; } = Preferences.Get(ReportErrorsKey, true);

    private const string ReportCrashesKey = "Options_ReportCrashes";
    [Reactive]
    public partial bool ReportCrashes { get; set; } = Preferences.Get(ReportCrashesKey, true);

    private const string IsAnalyticsIntroducedKey = "Options_IsAnalyticsIntroduced";
    [Reactive]
    public partial bool IsAnalyticsIntroduced { get; set; } = Preferences.Get(IsAnalyticsIntroducedKey, false);

    private const string ThemeKey = "Options_Theme";
    [Reactive]
    public partial AppTheme Theme { get; set; } = (AppTheme)Preferences.Get(ThemeKey, (int)AppTheme.Unspecified);

    public ModifiersSettings Modifiers { get; } = new();

    public AppSettings()
    {
        this.WhenAnyValue(v => v.DisableReadReceipts)
            .Skip(1)
            .Subscribe(v =>
                Preferences.Set(DisableReadReceiptsKey, v));

        this.WhenAnyValue(v => v.ForceAverageCalculationByApp)
            .Skip(1)
            .Subscribe(v =>
                Preferences.Set(ForceAverageCalculationByAppKey, v));
        
        this.WhenAnyValue(v => v.LongPressToShareGrade)
            .Skip(1)
            .Subscribe(v =>
                Preferences.Set(LongPressToShareGradeKey, v));

        this.WhenAnyValue(v => v.HideFailingGrades)
            .Skip(1)
            .Subscribe(v =>
                Preferences.Set(HideFailingGradesKey, v));

        this.WhenAnyValue(v => v.ShowAttendanceThreshold)
            .Skip(1)
            .Subscribe(v =>
                Preferences.Set(ShowAttendanceThresholdKey, v));

        this.WhenAnyValue(v => v.ReportInstalls)
            .Skip(1)
            .Subscribe(v =>
                Preferences.Set(ReportInstallsKey, v));

        this.WhenAnyValue(v => v.ReportErrors)
            .Skip(1)
            .Subscribe(v =>
                Preferences.Set(ReportErrorsKey, v));

        this.WhenAnyValue(v => v.ReportCrashes)
            .Skip(1)
            .Subscribe(v =>
                Preferences.Set(ReportCrashesKey, v));

        this.WhenAnyValue(v => v.IsAnalyticsIntroduced)
            .Skip(1)
            .Subscribe(v =>
                Preferences.Set(IsAnalyticsIntroducedKey, v));

        this.WhenAnyValue(v => v.Theme)
            .Skip(1)
            .Subscribe(v =>
                Preferences.Set(ThemeKey, (int)v));
    }
}

public partial class ModifiersSettings : ReactiveObject
{
    public ModifierSettings PlusSettings { get; } = new("Options_ValueOfPlus", 0.5m);
    public ModifierSettings MinusSettings { get; } = new("Options_ValueOfMinus", -0.25m);
}

public partial class ModifierSettings : ReactiveObject
{
    [Reactive] public partial decimal SelectedValue { get; set; }

    [Reactive] public partial bool UsesCustomValue { get; set; }

    public ModifierSettings(string key, decimal defaultValue)
    {
        SelectedValue = decimal.Parse(Preferences.Get(key, defaultValue.ToString(CultureInfo.InvariantCulture)),
            CultureInfo.InvariantCulture);

        UsesCustomValue = Preferences.Get($"{key}IsCustom", false);

        this.WhenAnyValue(v => v.SelectedValue)
            .Subscribe(value 
                => Preferences.Set(key, value.ToString(CultureInfo.InvariantCulture)));
            
        this.WhenAnyValue(vm => vm.UsesCustomValue)
            .Subscribe(value =>
            {
                Preferences.Set($"{key}IsCustom", value);
            });
    }
}