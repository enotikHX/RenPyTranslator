using Avalonia.Data.Converters;
using System;
using System.Globalization;

namespace RenPyTranslator.Views.Converters;

public sealed class UnderscoreWrapConverter : IValueConverter
{
    public static readonly UnderscoreWrapConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is string text
            ? text.Replace("_", "_\u200B")
            : value;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is string text
            ? text.Replace("\u200B", string.Empty)
            : value;
}
