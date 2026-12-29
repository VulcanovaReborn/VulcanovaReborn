using System;
using System.Globalization;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using Microsoft.Maui.Controls;
using ReactiveUI;
using Vulcanova.Features.Settings.Controls;
using Vulcanova.Resources;
#if IOS
using UIKit;
#endif

namespace Vulcanova.Features.Settings.Grades.iOS;

public partial class ValueOfMinusPickeriOS
{
    private readonly decimal[] _options = {-0.25m, -0.5m, -0.33m};

    public ValueOfMinusPickeriOS()
    {
        InitializeComponent();

#if IOS
        CustomValue.HandlerChanged += (_, _) =>
        {
            if (CustomValue.Handler?.PlatformView is UITextField textField)
            {
                textField.KeyboardType = UIKeyboardType.NumbersAndPunctuation;
            }
        };
#endif

        this.WhenActivated(disposable =>
        {
            if (TableRoot.Count == 1 && ViewModel != null)
            {
                var indexOfOption = ViewModel.UsesCustomValue
                    ? _options.Length
                    : _options.IndexOf(ViewModel.SelectedValue);

                if (indexOfOption < 0)
                {
                    indexOfOption = _options.Length;
                }

                var builder = new OptionPickerBuilder();

                foreach (var option in _options)
                {
                    builder = builder.WithOption(option.ToString(CultureInfo.CurrentCulture));
                }

                TableRoot.Insert(0, builder
                    .WithOption(Strings.SettingsCustomOptionText)
                    .WithSelectedIndex(indexOfOption)
                    .WithSelectionHandler(SelectionHandler)
                    .Build());

                SelectionHandler(indexOfOption);
            }

            Observable.FromEventPattern<TextChangedEventArgs>(
                    h => CustomValue.TextChanged += h,
                    h => CustomValue.TextChanged -= h)
                .Subscribe(args =>
                {
                    if (ViewModel == null || !ViewModel.UsesCustomValue)
                    {
                        return;
                    }

                    var normalized = args.EventArgs.NewTextValue?.Trim().Replace(',', '.');
                    if (decimal.TryParse(
                            normalized,
                            NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                            CultureInfo.InvariantCulture,
                            out var parsed))
                    {
                        ViewModel.SelectedValue = parsed;
                    }
                })
                .DisposeWith(disposable);
        });
    }

    private void SelectionHandler(int index)
    {
        if (ViewModel == null)
        {
            return;
        }

        switch (index)
        {
            case 0:
            case 1:
            case 2:
                CustomValue.Unfocus();
                CustomSection.Clear();
                if (TableRoot.Contains(CustomSection))
                {
                    TableRoot.Remove(CustomSection);
                }
                ViewModel.UsesCustomValue = false;
                ViewModel.SelectedValue = _options[index];
                break;
            case 3:
                if (CustomSection.Count == 0)
                {
                    CustomSection.Add(CustomValueCell);
                }
                if (!TableRoot.Contains(CustomSection))
                {
                    TableRoot.Add(CustomSection);
                }
                CustomValue.Text = ViewModel.SelectedValue.ToString(CultureInfo.CurrentCulture);
                ViewModel.UsesCustomValue = true;
                break;
        }
    }
}