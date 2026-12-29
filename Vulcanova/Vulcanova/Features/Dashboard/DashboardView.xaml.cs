using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Disposables;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using ReactiveUI;
using Vulcanova.Core.Rx;
using Vulcanova.Resources;

namespace Vulcanova.Features.Dashboard;

public partial class DashboardView
{
    private const string NoValue = "–";
    private const int MaxDisplayedCount = 99;

    public DashboardView()
    {
        InitializeComponent();

#if IOS
        foreach (var tileLabel in new[] { DateAndTime, LuckyNumberLabel, UnreadMessagesLabel })
        {
            tileLabel.HandlerChanged += (_, _) =>
            {
                if (tileLabel.Handler?.PlatformView is UIKit.UILabel label)
                {
                    label.AdjustsFontSizeToFitWidth = true;
                    label.MinimumScaleFactor = 0.25f;
                }
            };
        }
#endif

        this.WhenActivated(disposable =>
        {
            this.OneWayBind(ViewModel, 
                    vm => vm.DashboardModel.LuckyNumber, 
                    v => v.LuckyNumberLabel.Text,
                    l => l == null ? NoValue : l.Number != 0 ? l.Number.ToString() : Strings.NoLuckyNumberShort)
                .DisposeWith(disposable);

            this.WhenAnyValue(v => v.ViewModel.IsLuckyNumberVisible)
                .Subscribe(ArrangeTiles)
                .DisposeWith(disposable);

            this.OneWayBind(ViewModel,
                    vm => vm.UnreadMessagesCount,
                    v => v.UnreadMessagesLabel.Text,
                    count => count > MaxDisplayedCount ? $"{MaxDisplayedCount}+" : count?.ToString() ?? NoValue)
                .DisposeWith(disposable);

            this.OneWayBind(ViewModel, vm => vm.SelectedDay, v => v.DateAndTime.Text, date => date.ToString("ddd, d MMM"))
                .DisposeWith(disposable);
            this.OneWayBind(ViewModel, vm => vm.DashboardModel.Timetable, v => v.TimetableCollection.BindingContext)
                .DisposeWith(disposable);
            this.OneWayBind(ViewModel, vm => vm.DashboardModel.Exams, v => v.ExamsCollection.BindingContext)
                .DisposeWith(disposable);
            this.OneWayBind(ViewModel, vm => vm.DashboardModel.Homework, v => v.HomeworkCollection.BindingContext)
                .DisposeWith(disposable);
            this.OneWayBind(ViewModel, vm => vm.DashboardModel.Homework, v => v.HomeworkToDoLabel.Text, GetHomeworkSummary)
                .DisposeWith(disposable);
            this.OneWayBind(ViewModel, vm => vm.DashboardModel.Grades, v => v.GradesCollection.BindingContext)
                .DisposeWith(disposable);
            this.OneWayBind(ViewModel, vm => vm.AccountViewModel, v => v.TitleView.ViewModel)
                .DisposeWith(disposable);

            this.WhenAnyValue(v => v.ViewModel.Notices.Notices)
                .Subscribe(notices =>
                {
                    BindableLayout.SetItemsSource(NoticesList, notices);
                    NoticesList.IsVisible = notices.Count > 0;
                })
                .DisposeWith(disposable);

            this.BindForceRefresh(RefreshView, v => v.ViewModel.RefreshData, true)
                .DisposeWith(disposable);
        });
    }

    private static string GetHomeworkSummary(IReadOnlyCollection<Homework.Homework> homework)
    {
        if (homework is not { Count: > 0 })
        {
            return string.Empty;
        }

        var toDoCount = homework.Count(x => !x.IsCompleted);

        return toDoCount == 0 ? Strings.HomeworkAllDone : string.Format(Strings.HomeworkToDoCount, toDoCount);
    }

    private void ArrangeTiles(bool isLuckyNumberVisible)
    {
        Tiles.ColumnDefinitions = isLuckyNumberVisible
            ? [new ColumnDefinition(new GridLength(1.4, GridUnitType.Star)), new ColumnDefinition(), new ColumnDefinition()]
            : [new ColumnDefinition(), new ColumnDefinition()];

        LuckyNumberTile.IsVisible = isLuckyNumberVisible;
        Grid.SetColumn(MessagesTile, isLuckyNumberVisible ? 2 : 1);
    }
}