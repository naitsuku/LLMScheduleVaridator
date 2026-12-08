using System.ComponentModel;

namespace System.Windows.Forms;

public class KeysConverter : TypeConverter
{
    private static readonly (Keys Key, string Name)[] s_modifiers = { (Keys.Control, "Ctrl"), (Keys.Alt, "Alt"), (Keys.Shift, "Shift") };

    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(string) || base.CanConvertTo(context, destinationType);
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
    {
        if (destinationType == typeof(string) && value is Keys keys)
        {
            List<string> parts = new();
            foreach (var (k, n) in s_modifiers) if ((keys & k) == k) parts.Add(n);
            Keys code = keys & Keys.KeyCode;
            parts.Add(code switch
            {
                >= Keys.D0 and <= Keys.D9 => ((int)(code - Keys.D0)).ToString(CultureInfo.InvariantCulture),
                Keys.Return => "Enter",
                Keys.Next => "PageDown",
                _ => code.ToString(),
            });
            return string.Join("+", parts);
        }
        return base.ConvertTo(context, culture, value, destinationType);
    }

    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
    {
        if (value is string s)
        {
            Keys result = Keys.None;
            foreach (string part in s.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                result |= part switch
                {
                    "Ctrl" => Keys.Control, "Alt" => Keys.Alt, "Shift" => Keys.Shift, "Enter" => Keys.Return,
                    _ when part.Length == 1 && char.IsDigit(part[0]) => Keys.D0 + (part[0] - '0'),
                    _ => Enum.Parse<Keys>(part, true),
                };
            }
            return result;
        }
        return base.ConvertFrom(context, culture, value);
    }
}
