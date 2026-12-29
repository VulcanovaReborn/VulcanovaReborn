using System;
using System.Globalization;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using Vulcanova.Core.Layout;

namespace Vulcanova.Features.Grades;

public class GradeColorConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values[0] is not uint numericValue || numericValue == 0)
        {
            return ThemeUtility.GetDefaultTextColor();
        }

        var bytes = BitConverter.GetBytes(numericValue);
        return Color.FromRgb(bytes[2], bytes[1], bytes[0]);
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}