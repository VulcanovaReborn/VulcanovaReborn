using System;
using System.ComponentModel;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Xaml;

namespace Vulcanova.Core.Layout;

[ContentProperty(nameof(Default))]
public class AppThemeBindingInMultiBindingExtension : IMarkupExtension<BindingBase>
{
    public object Default { get; set; }
    public object Light { get; set; }
    public object Dark { get; set; }

    public BindingBase ProvideValue(IServiceProvider serviceProvider)
    {
        var source = new AppThemeBindingValueSource(Default, Light, Dark);
        return new Binding(nameof(AppThemeBindingValueSource.Value), mode: BindingMode.OneWay, source: source);
    }

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);

    private sealed class AppThemeBindingValueSource : INotifyPropertyChanged
    {
        private readonly object _default;
        private readonly object _light;
        private readonly object _dark;

        public event PropertyChangedEventHandler PropertyChanged;

        public AppThemeBindingValueSource(object defaultValue, object lightValue, object darkValue)
        {
            _default = defaultValue;
            _light = lightValue;
            _dark = darkValue;

            // The event keeps only a weak reference to its handler's target, so the target has to be this object.
            if (Application.Current is { } app)
            {
                app.RequestedThemeChanged += OnRequestedThemeChanged;
            }
        }

        private void OnRequestedThemeChanged(object sender, AppThemeChangedEventArgs e) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));

        public object Value => Application.Current?.RequestedTheme switch
        {
            AppTheme.Dark => _dark ?? _default,
            AppTheme.Light => _light ?? _default,
            _ => _default ?? _light ?? _dark
        };
    }
}
