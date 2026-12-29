using System;
using Microsoft.Maui.ApplicationModel;
using ReactiveUI;
using Vulcanova.Features.Settings.Controls;

namespace Vulcanova.Features.Settings.Theme;

public partial class ThemePickerView
{
    private static readonly AppTheme[] Themes = [AppTheme.Unspecified, AppTheme.Light, AppTheme.Dark];

    public ThemePickerView()
    {
        InitializeComponent();

        this.WhenActivated(_ =>
        {
            if (TableRoot.Count > 0 || ViewModel == null)
            {
                return;
            }

            var builder = new OptionPickerBuilder();

            foreach (var theme in Themes)
            {
                builder.WithOption(theme.GetDisplayName());
            }

            TableRoot.Add(builder
                .WithSelectedIndex(Array.IndexOf(Themes, ViewModel.SelectedTheme))
                .WithSelectionHandler(index => ViewModel.SelectedTheme = Themes[index])
                .Build());
        });
    }
}
