namespace Seedysoft.Libs.Core.Extensions;

public static class DecimalExtensions
{
    extension(string? value)
    {
        public decimal? ParseWithNumberFormatInfoES() =>
            decimal.TryParse(value, Constants.Globalization.NumberFormatInfoES, out decimal dump)
            ? dump
            : null;
    }
}
