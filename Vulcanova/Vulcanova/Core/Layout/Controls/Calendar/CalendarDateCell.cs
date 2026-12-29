using System.Windows.Input;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;

namespace Vulcanova.Core.Layout.Controls.Calendar;

public class CalendarDateCell : ContentView
{
    public static readonly BindableProperty SelectedProperty =
        BindableProperty.Create(nameof(Selected), typeof(bool), typeof(CalendarDateCell), false,
            propertyChanged: OnAppearancePropertyChanged);

    public bool Selected
    {
        get => (bool)GetValue(SelectedProperty);
        set => SetValue(SelectedProperty, value);
    }

    public static readonly BindableProperty DayProperty =
        BindableProperty.Create(nameof(Day), typeof(int), typeof(CalendarDateCell), 0,
            propertyChanged: (bindable, _, day) => ((CalendarDateCell)bindable)._label.Text = day.ToString());

    public int Day
    {
        get => (int)GetValue(DayProperty);
        set => SetValue(DayProperty, value);
    }

    public static readonly BindableProperty TapCommandProperty =
        BindableProperty.Create(nameof(TapCommand), typeof(ICommand), typeof(CalendarDateCell),
            propertyChanged: (bindable, _, command) => ((CalendarDateCell)bindable)._tap.Command = (ICommand)command);

    public ICommand TapCommand
    {
        get => (ICommand)GetValue(TapCommandProperty);
        set => SetValue(TapCommandProperty, value);
    }

    public static readonly BindableProperty SelectedColorProperty =
        BindableProperty.Create(nameof(SelectedColor), typeof(Color), typeof(CalendarDateCell), Colors.Red,
            propertyChanged: OnAppearancePropertyChanged);

    public Color SelectedColor
    {
        get => (Color)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    public static readonly BindableProperty TextColorProperty =
        BindableProperty.Create(nameof(TextColor), typeof(Color), typeof(CalendarDateCell), Colors.Black,
            propertyChanged: OnAppearancePropertyChanged);

    public Color TextColor
    {
        get => (Color)GetValue(TextColorProperty);
        set => SetValue(TextColorProperty, value);
    }

    public static readonly BindableProperty SelectedTextColorProperty =
        BindableProperty.Create(nameof(SelectedTextColor), typeof(Color), typeof(CalendarDateCell), Colors.White,
            propertyChanged: OnAppearancePropertyChanged);

    public Color SelectedTextColor
    {
        get => (Color)GetValue(SelectedTextColorProperty);
        set => SetValue(SelectedTextColorProperty, value);
    }

    public static readonly BindableProperty SecondaryProperty =
        BindableProperty.Create(nameof(Secondary), typeof(bool), typeof(CalendarDateCell), false,
            propertyChanged: OnAppearancePropertyChanged);

    public bool Secondary
    {
        get => (bool)GetValue(SecondaryProperty);
        set => SetValue(SecondaryProperty, value);
    }

    public static readonly BindableProperty SecondaryTextColorProperty =
        BindableProperty.Create(nameof(SecondaryTextColor), typeof(Color), typeof(CalendarDateCell), Colors.DarkGray,
            propertyChanged: OnAppearancePropertyChanged);

    public Color SecondaryTextColor
    {
        get => (Color)GetValue(SecondaryTextColorProperty);
        set => SetValue(SecondaryTextColorProperty, value);
    }

    public static readonly BindableProperty IsHighlightProperty =
        BindableProperty.Create(nameof(IsHighlight), typeof(bool), typeof(CalendarDateCell), false,
            propertyChanged: (bindable, _, isHighlight) => ((CalendarDateCell)bindable)._highlight.IsVisible = (bool)isHighlight);

    public bool IsHighlight
    {
        get => (bool)GetValue(IsHighlightProperty);
        set => SetValue(IsHighlightProperty, value);
    }

    private readonly TapGestureRecognizer _tap = new();

    private readonly Label _label = new()
    {
        HorizontalOptions = LayoutOptions.Center,
        VerticalOptions = LayoutOptions.Center
    };

    private readonly Border _circle = new()
    {
        StrokeThickness = 0,
        StrokeShape = new RoundRectangle { CornerRadius = 15 },
        Padding = 0,
        WidthRequest = 30,
        HeightRequest = 30,
        HorizontalOptions = LayoutOptions.Center,
        VerticalOptions = LayoutOptions.Start
    };

    private readonly BoxView _highlight = new()
    {
        CornerRadius = 2.5,
        WidthRequest = 5,
        HeightRequest = 5,
        Margin = new Thickness(0, 31, 0, 0),
        HorizontalOptions = LayoutOptions.Center,
        VerticalOptions = LayoutOptions.Start,
        IsVisible = false
    };

    public CalendarDateCell()
    {
        _highlight.SetAppThemeColor(BoxView.ColorProperty,
            ThemeUtility.GetColor("LightPrimaryColor"),
            ThemeUtility.GetColor("DarkPrimaryColor"));

        _circle.Content = _label;
        GestureRecognizers.Add(_tap);
        Content = new Grid { BackgroundColor = Colors.Transparent, Children = { _circle, _highlight } };
    }

    private static void OnAppearancePropertyChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var cell = (CalendarDateCell)bindable;
        cell._circle.BackgroundColor = cell.Selected ? cell.SelectedColor : Colors.Transparent;

        if (cell.Selected)
        {
            cell._label.TextColor = cell.Secondary
                ? cell.SelectedTextColor.WithAlpha(cell.SelectedTextColor.Alpha * 0.5f)
                : cell.SelectedTextColor;
        }
        else
        {
            cell._label.TextColor = cell.Secondary ? cell.SecondaryTextColor : cell.TextColor;
        }
    }
}
