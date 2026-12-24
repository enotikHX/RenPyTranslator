using Avalonia.Data.Converters;
using Avalonia.Media;
using RenPyTranslator.Core.Validation;
using System;
using System.Globalization;

namespace RenPyTranslator.Views.Converters;

public sealed class ValidationSeverityToBrushConverter : IValueConverter
{
    public static readonly ValidationSeverityToBrushConverter Instance = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is ValidationSeverity.Error
            ? Brushes.Red
            : Brushes.DarkOrange;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}