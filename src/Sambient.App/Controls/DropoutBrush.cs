using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace Sambient.App.Controls;

/// <summary>bool "has dropouts" → red, otherwise the LCD green used by the audio status line.</summary>
public sealed class DropoutBrush : IValueConverter
{
    public static readonly DropoutBrush Instance = new();
    private static readonly IBrush Ok = new SolidColorBrush(Color.Parse("#7be495"));
    private static readonly IBrush Bad = new SolidColorBrush(Color.Parse("#ff6b5b"));
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is true ? Bad : Ok;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
