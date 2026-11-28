using Avalonia.Data.Converters;

namespace Sambient.App.Tips;

/// <summary>Value converters that turn a plain value (e.g. a buffer size) into a tooltip topic id.</summary>
public static class HelpConverters
{
    /// <summary>Audio buffer size in frames -> "buffer.&lt;n&gt;".</summary>
    public static readonly IValueConverter Buffer = new FuncValueConverter<int, string?>(v => $"buffer.{v}");
}
