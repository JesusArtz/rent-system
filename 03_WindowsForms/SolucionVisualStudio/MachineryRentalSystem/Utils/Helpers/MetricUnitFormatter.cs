using System;
using System.Globalization;

namespace MachineryRentalSystem.Utils.Helpers
{
    /// <summary>
    /// Formateador determinista para el Sistema Métrico Decimal (kg, t, m, L, km, h) e importes monetarios ($ MXN).
    /// </summary>
    public static class MetricUnitFormatter
    {
        private static readonly CultureInfo EsMxCulture = new("es-MX");

        public static string FormatWeightKg(decimal weightKg) =>
            weightKg >= 1000m
                ? $"{weightKg.ToString("N2", EsMxCulture)} kg ({(weightKg / 1000m).ToString("N2", EsMxCulture)} t)"
                : $"{weightKg.ToString("N2", EsMxCulture)} kg";

        public static string FormatDimensionMeters(decimal meters) =>
            $"{meters.ToString("N2", EsMxCulture)} m";

        public static string FormatDimensionsBox(decimal lengthM, decimal widthM, decimal heightM) =>
            $"{lengthM.ToString("N2", EsMxCulture)} m × {widthM.ToString("N2", EsMxCulture)} m × {heightM.ToString("N2", EsMxCulture)} m";

        public static string FormatVolumeLiters(decimal liters) =>
            $"{liters.ToString("N2", EsMxCulture)} L";

        public static string FormatDistanceKm(decimal kilometers) =>
            $"{kilometers.ToString("N2", EsMxCulture)} km";

        public static string FormatHours(decimal hours) =>
            $"{hours.ToString("N2", EsMxCulture)} h";

        public static string FormatCurrency(decimal amount) =>
            $"${amount.ToString("N2", EsMxCulture)} MXN";

        public static string FormatPercentage(decimal pct) =>
            $"{pct.ToString("N2", EsMxCulture)} %";
    }
}
