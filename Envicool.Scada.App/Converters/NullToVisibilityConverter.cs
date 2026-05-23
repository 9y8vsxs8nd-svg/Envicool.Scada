using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Envicool.Scada.App.Converters;

/// <summary>
/// 将绑定值是否为 <c>null</c> 转为 <see cref="Visibility"/>，用于工程配置页显隐控制。
/// <para>
/// 非 null → <see cref="Visibility.Visible"/>；null → <see cref="Visibility.Collapsed"/>。
/// </para>
/// <para>
/// 设置 <see cref="Invert"/> 为 <c>true</c>，或在 XAML 中传入
/// <c>ConverterParameter=invert</c>，则逻辑取反（有值时隐藏、无值时显示）。
/// </para>
/// </summary>
/// <example>
/// 选中点位时显示参数区：Visibility="{Binding SelectedTag, Converter={StaticResource NullToVisible}}"<br/>
/// 未选中时显示占位提示：ConverterParameter=invert
/// </example>
public sealed class NullToVisibilityConverter : IValueConverter
{
    /// <summary>为 true 时与非 null 的可见性逻辑相反。</summary>
    public bool Invert { get; set; }

    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var invert = Invert
                     || string.Equals(parameter as string, "invert", StringComparison.OrdinalIgnoreCase)
                     || string.Equals(parameter as string, "Invert", StringComparison.OrdinalIgnoreCase);
        var visible = value is not null;
        if (invert)
            visible = !visible;
        return visible ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
