using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Dispatching;
using Microsoft.Maui.Graphics;
using Vulcanova.Extensions;

namespace Vulcanova.Core.Layout.Controls.Calendar;

public abstract class CalendarPagedGrid : ContentView
{
    protected const int HeaderRowHeight = 17;
    protected const int DayRowHeight = 42;

    private const string SlideAnimationName = "CalendarSlide";
    private const uint SlideDuration = 300;
    private static readonly TimeSpan PreparationInterval = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan LayoutTime = TimeSpan.FromMilliseconds(16);

    public static readonly BindableProperty SelectedDateProperty =
        BindableProperty.Create(nameof(SelectedDate), typeof(DateTime), typeof(CalendarPagedGrid), DateTime.Now,
            propertyChanged: (bindable, _, _) => ((CalendarPagedGrid)bindable).ShowSelectedDate());

    public DateTime SelectedDate
    {
        get => (DateTime)GetValue(SelectedDateProperty);
        set => SetValue(SelectedDateProperty, value);
    }

    public static readonly BindableProperty SelectedColorProperty =
        BindableProperty.Create(nameof(SelectedColor), typeof(Color), typeof(CalendarPagedGrid), Colors.Red);

    public Color SelectedColor
    {
        get => (Color)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    public static readonly BindableProperty TextColorProperty =
        BindableProperty.Create(nameof(TextColor), typeof(Color), typeof(CalendarPagedGrid), Colors.Black);

    public Color TextColor
    {
        get => (Color)GetValue(TextColorProperty);
        set => SetValue(TextColorProperty, value);
    }

    public static readonly BindableProperty SelectedTextColorProperty =
        BindableProperty.Create(nameof(SelectedTextColor), typeof(Color), typeof(CalendarPagedGrid), Colors.White);

    public Color SelectedTextColor
    {
        get => (Color)GetValue(SelectedTextColorProperty);
        set => SetValue(SelectedTextColorProperty, value);
    }

    public static readonly BindableProperty SecondaryTextColorProperty =
        BindableProperty.Create(nameof(SecondaryTextColor), typeof(Color), typeof(CalendarPagedGrid), Colors.White);

    public Color SecondaryTextColor
    {
        get => (Color)GetValue(SecondaryTextColorProperty);
        set => SetValue(SecondaryTextColorProperty, value);
    }

    public static readonly BindableProperty SelectionModeProperty =
        BindableProperty.Create(nameof(SelectionMode), typeof(CalendarSelectionMode), typeof(CalendarPagedGrid),
            CalendarSelectionMode.SingleDay,
            propertyChanged: (bindable, _, _) => ((CalendarPagedGrid)bindable).UpdateSelection());

    public CalendarSelectionMode SelectionMode
    {
        get => (CalendarSelectionMode)GetValue(SelectionModeProperty);
        set => SetValue(SelectionModeProperty, value);
    }

    public static readonly BindableProperty HighlightsProperty =
        BindableProperty.Create(nameof(Highlights), typeof(IEnumerable<DateTime>), typeof(CalendarPagedGrid),
            Array.Empty<DateTime>(),
            propertyChanged: (bindable, _, _) => ((CalendarPagedGrid)bindable).UpdateHighlights());

    public IEnumerable<DateTime> Highlights
    {
        get => (IEnumerable<DateTime>)GetValue(HighlightsProperty);
        set => SetValue(HighlightsProperty, value);
    }

    public double ExpectedHeight => HeaderRowHeight + _currentPage.ExpectedHeight;

    private readonly Grid _pages = new() { IsClippedToBounds = true };
    private DaysPage _currentPage = new();
    private DaysPage _sparePage = new() { IsVisible = false };
    private int _lastSlide;
    private bool _isFilled;
    private bool _isPreparingCells;

    protected CalendarPagedGrid()
    {
        _pages.Add(_currentPage);
        _pages.Add(_sparePage);

        var root = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition { Height = HeaderRowHeight },
                new RowDefinition { Height = GridLength.Auto }
            }
        };

        root.Add(CreateHeader());
        root.Add(_pages, 0, 1);
        Content = root;

#if !IOS
        foreach (var direction in new[] { SwipeDirection.Left, SwipeDirection.Right })
        {
            var swipe = new SwipeGestureRecognizer { Direction = direction };
            swipe.Swiped += (_, _) => SelectedDate = MoveByPage(SelectedDate, direction == SwipeDirection.Left ? 1 : -1);
            GestureRecognizers.Add(swipe);
        }
#endif

        if (IsFilledOnCreation)
        {
            EnsureFilled();
        }

        Loaded += (_, _) => PrepareCells();
    }

    protected override void OnPropertyChanged(string propertyName = null)
    {
        base.OnPropertyChanged(propertyName);

        if (propertyName == nameof(IsVisible))
        {
            PrepareCells();
        }
    }

    public void EnsureFilled()
    {
        if (_isFilled)
        {
            return;
        }

        _isFilled = true;
        FillPage(_currentPage);
        _pages.HeightRequest = _currentPage.ExpectedHeight;
    }

    private void PrepareCells()
    {
        if (_isPreparingCells || PageToPrepare == null)
        {
            return;
        }

        _isPreparingCells = true;

        DispatcherExtensions.StartTimer(Dispatcher, PreparationInterval, () =>
        {
            PageToPrepare?.AddMissingCell(MaxCellCount, CreateCell);

            return _isPreparingCells = PageToPrepare != null;
        });
    }

    private DaysPage PageToPrepare
    {
        get
        {
            if (!IsLoaded)
            {
                return null;
            }

            if (!_isFilled && !_currentPage.HasCells(MaxCellCount))
            {
                return _currentPage;
            }

            return IsVisible && !_sparePage.HasCells(MaxCellCount) ? _sparePage : null;
        }
    }

    private int MaxCellCount => MaxRowCount * 7;

    protected virtual bool IsFilledOnCreation => true;

    protected abstract int MaxRowCount { get; }

    protected abstract (DateTime First, DateTime Last) GetPageRange(DateTime date);

    public abstract DateTime MoveByPage(DateTime date, int pages);

    private static Grid CreateHeader()
    {
        var header = CreateSevenColumnGrid();
        var monday = new DateTime(2022, 1, 3);

        for (var day = 0; day < 7; day++)
        {
            var label = new Label
            {
                Text = monday.AddDays(day).ToString("ddd", CultureInfo.CurrentCulture).ToUpperInvariant().TrimEnd('.'),
                HorizontalTextAlignment = TextAlignment.Center,
                FontSize = 12
            };

            label.SetAppThemeColor(
                Label.TextColorProperty,
                ThemeUtility.GetColor("LightSecondaryTextColor"),
                ThemeUtility.GetColor("DarkSecondaryTextColor"));

            header.Add(label, day);
        }

        return header;
    }

    private static Grid CreateSevenColumnGrid()
    {
        var grid = new Grid();
        AddSevenColumns(grid);
        return grid;
    }

    private static void AddSevenColumns(Grid grid)
    {
        for (var day = 0; day < 7; day++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition());
        }
    }

    private void ShowSelectedDate()
    {
        if (!_isFilled)
        {
            return;
        }

        if (GetPageRange(SelectedDate).First == _currentPage.FirstDay)
        {
            UpdateSelection();
            return;
        }

        this.AbortAnimation(SlideAnimationName);
        _lastSlide++;

        if (!IsVisible || Window == null || Width <= 0)
        {
            FillPage(_currentPage);
            _pages.HeightRequest = _currentPage.ExpectedHeight;
            return;
        }

        SlideToSelectedDate(SelectedDate.Date > _currentPage.FirstDay ? 1 : -1);
    }

    private void SlideToSelectedDate(int direction)
    {
        var outgoing = _currentPage;
        var incoming = _sparePage;
        var distance = Width * direction;

        FillPage(incoming);
        incoming.TranslationX = distance;
        incoming.IsVisible = true;

        _currentPage = incoming;
        _sparePage = outgoing;

        // The new cells are laid out before the animation starts, otherwise its first frames would be skipped.
        var slide = _lastSlide;
        Dispatcher.DispatchDelayed(LayoutTime, () =>
        {
            if (slide == _lastSlide)
            {
                AnimateSlide(outgoing, incoming, distance);
            }
        });
    }

    private void AnimateSlide(DaysPage outgoing, DaysPage incoming, double distance)
    {
        var initialHeight = _pages.Height;

        new Animation(progress =>
            {
                outgoing.TranslationX = -distance * progress;
                incoming.TranslationX = distance * (1 - progress);

                if (Math.Abs(initialHeight - incoming.ExpectedHeight) > 0.5)
                {
                    _pages.HeightRequest = initialHeight + (incoming.ExpectedHeight - initialHeight) * progress;
                }
            })
            .Commit(this, SlideAnimationName, length: SlideDuration, easing: Easing.CubicOut, finished: (_, _) =>
            {
                incoming.TranslationX = 0;
                outgoing.TranslationX = 0;
                outgoing.IsVisible = false;
                _pages.HeightRequest = incoming.ExpectedHeight;
            });
    }

    private void FillPage(DaysPage page)
    {
        var (firstDay, lastDay) = GetPageRange(SelectedDate);
        page.Fill(firstDay, lastDay, CreateCell, date => SelectedDate = date);
        UpdateSelection(page);
        UpdateHighlights(page);
    }

    private CalendarDateCell CreateCell()
    {
        var cell = new CalendarDateCell();

        cell.SetBinding(CalendarDateCell.SelectedColorProperty, new Binding(nameof(SelectedColor), source: this));
        cell.SetBinding(CalendarDateCell.TextColorProperty, new Binding(nameof(TextColor), source: this));
        cell.SetBinding(CalendarDateCell.SelectedTextColorProperty, new Binding(nameof(SelectedTextColor), source: this));
        cell.SetBinding(CalendarDateCell.SecondaryTextColorProperty, new Binding(nameof(SecondaryTextColor), source: this));

        return cell;
    }

    private void UpdateSelection() => UpdateSelection(_currentPage);

    private void UpdateSelection(DaysPage page)
    {
        var (from, to) = SelectionMode == CalendarSelectionMode.Week
            ? (SelectedDate.LastMonday().Date, SelectedDate.NextSunday().Date)
            : (SelectedDate.Date, SelectedDate.Date);

        foreach (var (date, cell) in page.Cells)
        {
            cell.Selected = date >= from && date <= to;
            cell.Secondary = date.Month != SelectedDate.Month;
        }
    }

    private void UpdateHighlights() => UpdateHighlights(_currentPage);

    private void UpdateHighlights(DaysPage page)
    {
        var highlights = (Highlights ?? []).Select(h => h.Date).ToHashSet();

        foreach (var (date, cell) in page.Cells)
        {
            cell.IsHighlight = highlights.Contains(date);
        }
    }

    private sealed class DaysPage : Grid
    {
        private readonly List<CalendarDateCell> _allCells = [];

        public DateTime FirstDay { get; private set; }
        public IReadOnlyList<(DateTime Date, CalendarDateCell Cell)> Cells { get; private set; } = [];
        public double ExpectedHeight => Cells.Count / 7 * DayRowHeight;

        public DaysPage()
        {
            VerticalOptions = LayoutOptions.Start;
            AddSevenColumns(this);
        }

        public void Fill(DateTime firstDay, DateTime lastDay, Func<CalendarDateCell> createCell,
            Action<DateTime> select)
        {
            FirstDay = firstDay;

            var dayCount = (lastDay - firstDay).Days + 1;

            while (!HasCells(dayCount))
            {
                AddMissingCell(dayCount, createCell);
            }

            Cells = _allCells.Take(dayCount).Select((cell, index) => (firstDay.AddDays(index), cell)).ToArray();

            foreach (var (date, cell) in Cells)
            {
                cell.Day = date.Day;
                cell.TapCommand = new Command(() => select(date));
            }

            for (var index = 0; index < _allCells.Count; index++)
            {
                _allCells[index].IsVisible = index < dayCount;
            }

            HeightRequest = ExpectedHeight;
        }

        public bool HasCells(int count) => _allCells.Count >= count;

        public void AddMissingCell(int count, Func<CalendarDateCell> createCell)
        {
            if (HasCells(count))
            {
                return;
            }

            var (row, column) = Math.DivRem(_allCells.Count, 7);

            if (column == 0)
            {
                RowDefinitions.Add(new RowDefinition { Height = DayRowHeight });
            }

            var cell = createCell();
            _allCells.Add(cell);
            this.Add(cell, column, row);
        }
    }
}
