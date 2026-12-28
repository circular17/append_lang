using System.Globalization;

namespace Append.Types
{
    /// <summary>
    /// Numbers as they are written in a country, for example "1 234,5" for the culture "fr-FR"
    /// </summary>
    internal static class CultureFormat
    {

        private static CultureInfo Find(Value name)
        {
            try
            {
                return CultureInfo.GetCultureInfo(StringTypeDef.GetValue(name), predefinedOnly: true);
            }
            catch (CultureNotFoundException)
            {
                throw new RunException($"There is no culture '{name}'. Write for example \"en-US\" or \"fr-FR\".");
            }
        }

        public static Value? ParseInt(Value text, Value culture)
            => ToInvariant(StringTypeDef.GetValue(text), Find(culture).NumberFormat) is string number 
                ? TextFunctions.ParseInt(Value.FromString(number)) : null;

        public static Value? ParseFloat(Value text, Value culture)
            => ToInvariant(StringTypeDef.GetValue(text), Find(culture).NumberFormat) is string number 
                ? TextFunctions.ParseFloat(Value.FromString(number)) : null;

        public static Value? ParseDecimal(Value text, Value culture)
            => ToInvariant(StringTypeDef.GetValue(text), Find(culture).NumberFormat) is string number 
                ? DecimalNumber.Parse(Value.FromString(number)) : null;

        public static Value ToText(Value number, Value culture)
        {
            var format = Find(culture).NumberFormat;
            return Value.FromString(number.ToString().StartsWith('#') || number.ToString().StartsWith("-#") ? number.ToString()
                : number.ToString().Replace(".", format.NumberDecimalSeparator));
        }

        /// <summary>
        /// Number written with a decimal point and without groups, or null if the separators are misplaced.
        /// In "1,5", a comma that separates thousands is thus not silently ignored.
        /// </summary>
        private static string? ToInvariant(string text, NumberFormatInfo format)
        {
            text = text.Trim();
            var (point, group) = (format.NumberDecimalSeparator, format.NumberGroupSeparator);
            // various kinds of spaces are used between groups
            if (string.IsNullOrWhiteSpace(group))
            {
                group = " ";
                text = string.Concat(text.Select(c => char.IsWhiteSpace(c) ? ' ' : c));
            }
            var parts = text.Split(point);
            if (parts.Length > 2 || point != "." && text.Contains('.') && group != "." || parts.Length == 2 && parts[1].Contains(group))
                return null;
            var groups = parts[0].TrimStart('-', '+').Split(group);
            var sizes = format.NumberGroupSizes;
            for (int i = groups.Length - 1, fromEnd = 0; i >= 0 && groups.Length > 1; i--, fromEnd++)
            {
                var size = sizes.Length == 0 ? 0 : sizes[Math.Min(fromEnd, sizes.Length - 1)];
                if (i > 0 ? groups[i].Length != size : groups[i].Length == 0 || size > 0 && groups[i].Length > size)
                    return null;
            }
            return parts[0].Replace(group, "") + (parts.Length == 2 ? "." + parts[1] : "");
        }
    }
}
