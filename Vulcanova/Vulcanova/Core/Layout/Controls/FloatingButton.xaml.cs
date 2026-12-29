using System;
using System.Windows.Input;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using ReactiveUI;

namespace Vulcanova.Core.Layout.Controls;

public partial class FloatingButton
{
    public static readonly BindableProperty CommandProperty =
        BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(FloatingButton));

    public ICommand Command
    {
        get => (ICommand)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public new static readonly BindableProperty IsVisibleProperty =
        BindableProperty.Create(nameof(IsVisible), typeof(bool), typeof(FloatingButton));

    public new bool IsVisible
    {
        get => (bool)GetValue(IsVisibleProperty);
        set => SetValue(IsVisibleProperty, value);
    }

    public static readonly BindableProperty SourceProperty =
        BindableProperty.Create(nameof(Source), typeof(string), typeof(FloatingButton));

    public string Source
    {
        get => (string)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public static readonly BindableProperty SizeProperty =
        BindableProperty.Create(nameof(Size), typeof(double), typeof(FloatingButton), 56d);

    public double Size
    {
        get => (double)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    public static readonly BindableProperty IconSizeProperty =
        BindableProperty.Create(nameof(IconSize), typeof(double), typeof(FloatingButton), 24d);

    public double IconSize
    {
        get => (double)GetValue(IconSizeProperty);
        set => SetValue(IconSizeProperty, value);
    }

    public static readonly BindableProperty TextProperty =
        BindableProperty.Create(nameof(Text), typeof(string), typeof(FloatingButton));

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public FloatingButton()
    {
        InitializeComponent();

        this.WhenAnyValue(v => v.Text, v => v.Size)
            .Subscribe(_ => UpdateShape());

        this.WhenAnyValue(v => v.IsVisible)
            .Subscribe(v => this.ScaleToAsync(v ? 1 : 0));
    }

    private void UpdateShape()
    {
        var hasText = !string.IsNullOrEmpty(Text);

        TextLabel.IsVisible = hasText;
        ContentLayout.Margin = hasText ? new Thickness(16, 0) : Thickness.Zero;
        Container.WidthRequest = hasText ? -1 : Size;
        Container.StrokeShape = new RoundRectangle { CornerRadius = Size / 2 };
    }
}
