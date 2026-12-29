using System;
using System.Globalization;
using Vulcanova.Resources;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace Vulcanova.Features.Notes.Converters;

public class BooleanToPositiveNegativeConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value switch
        {
            true => Strings.NotePositiveLabel,
            false => Strings.NoteNegativeLabel,
            _ => string.Empty
        };

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}