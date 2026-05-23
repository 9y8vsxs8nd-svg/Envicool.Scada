using System.Globalization;
using System.Windows;
using System.Windows.Data;
using Envicool.Scada.Core;

namespace Envicool.Scada.App.Converters;

/// <summary>
/// 按设备协议类型控制 UI 可见性，用于工程配置页「连接参数」区。
/// <para>
/// 绑定 <c>ProjectConfigDeviceRow.Protocol</c>，在 XAML 中通过
/// <c>ConverterParameter</c> 指定要匹配的协议名（如 <c>ModbusTcp</c>、<c>ModbusRtu</c>）。
/// 匹配时返回 <see cref="Visibility.Visible"/>，否则 <see cref="Visibility.Collapsed"/>。
/// </para>
/// <para>
/// 多个协议可用 <c>|</c> 分隔，例如 <c>ModbusTcp|ModbusRtu</c>。
/// </para>
/// </summary>
/// <example>
/// Visibility="{Binding Protocol, Converter={StaticResource ProtocolParamVisibility}, ConverterParameter=ModbusTcp}"
/// </example>
public sealed class ProtocolParameterVisibilityConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (parameter is not string expected || string.IsNullOrWhiteSpace(expected))
            return Visibility.Collapsed;

        var protocol = value switch
        {
            ProtocolType typed => typed,
            string text when Enum.TryParse<ProtocolType>(text, true, out var parsed) => parsed,
            _ => ProtocolType.ModbusTcp
        };

        // ConverterParameter 支持 "ModbusTcp" 或 "ModbusTcp|ModbusRtu"
        var allowed = expected.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var item in allowed)
        {
            if (Enum.TryParse<ProtocolType>(item, true, out var match) && match == protocol)
                return Visibility.Visible;
        }

        return Visibility.Collapsed;
    }

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
