using System;
using Microsoft.Maui.Controls.Xaml;

namespace Vulcanova.Core.Layout;

public class NameOfTypeExtension : IMarkupExtension<string>
{
    public Type Type { get; set; }

    public string ProvideValue(IServiceProvider serviceProvider) => Type.Name;

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
}
