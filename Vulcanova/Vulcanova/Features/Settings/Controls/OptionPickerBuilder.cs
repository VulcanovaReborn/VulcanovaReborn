using System;
using System.Collections.Generic;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.PlatformConfiguration;
using Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific;
using Microsoft.Maui.Graphics;
using Vulcanova.Core.Layout;

namespace Vulcanova.Features.Settings.Controls;

public sealed class OptionPickerBuilder
{
    private readonly TableSection _tableSection = new();
    private readonly List<TintedCachedImage> _checkmarks = new();

    private Action<int> _handler;
    private int _selectedIndex;

    public OptionPickerBuilder WithOption(string option)
    {
        var index = _checkmarks.Count;

        var label = new Label
        {
            Text = option,
            VerticalOptions = LayoutOptions.Center
        };
        label.SetAppThemeColor(
            Label.TextColorProperty,
            ThemeUtility.GetColor("LightPrimaryTextColor"),
            ThemeUtility.GetColor("DarkPrimaryTextColor"));

        var checkmark = new TintedCachedImage
        {
            Source = "resource://Vulcanova.Resources.Icons.checkmark-outline.svg",
            WidthRequest = 20,
            HeightRequest = 20,
            VerticalOptions = LayoutOptions.Center,
            HorizontalOptions = LayoutOptions.End,
            IsVisible = false
        };
        checkmark.SetAppThemeColor(
            TintedCachedImage.TintColorProperty,
            ThemeUtility.GetColor("LightPrimaryColor"),
            ThemeUtility.GetColor("DarkPrimaryColor"));

        _checkmarks.Add(checkmark);

        var grid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitionCollection
            {
                new(GridLength.Star),
                new(GridLength.Auto)
            },
            Padding = new Thickness(20, 0)
        };
        grid.Add(label, 0, 0);
        grid.Add(checkmark, 1, 0);

        var cell = new ViewCell { View = grid };
        cell.On<iOS>().SetDefaultBackgroundColor(Colors.Transparent);
        cell.Tapped += (_, _) =>
        {
            UpdateSelection(index);
            _handler?.Invoke(index);
        };

        _tableSection.Add(cell);

        return this;
    }

    public OptionPickerBuilder WithSelectedIndex(int index)
    {
        _selectedIndex = index;
        return this;
    }

    public OptionPickerBuilder WithSelectionHandler(Action<int> handler)
    {
        _handler = handler;
        return this;
    }

    public TableSection Build()
    {
        UpdateSelection(_selectedIndex);
        return _tableSection;
    }

    private void UpdateSelection(int selectedIndex)
    {
        for (var i = 0; i < _checkmarks.Count; i++)
        {
            _checkmarks[i].IsVisible = i == selectedIndex;
        }
    }
}
