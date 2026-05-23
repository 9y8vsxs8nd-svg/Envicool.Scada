namespace Envicool.Scada.Application.Services;

/// <summary>工程配置倍率：将驱动读回的原始数值换算为界面/判定用的显示值。</summary>
internal static class TagValueScaling
{
    public static object? ToDisplayValue(object? raw, double scale)
    {
        if (raw is null)
            return null;

        if (Math.Abs(scale - 1.0) < 1e-9)
            return raw;

        return raw switch
        {
            bool b => b,
            short s => s * scale,
            ushort us => us * scale,
            int i => i * scale,
            uint ui => ui * scale,
            long l => l * scale,
            ulong ul => ul * scale,
            float f => f * scale,
            double d => d * scale,
            decimal m => (double)m * scale,
            _ => raw
        };
    }
}
