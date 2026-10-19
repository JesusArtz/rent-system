using System;
using System.Text.RegularExpressions;

namespace MachineryRentalSystem.Utils.Helpers
{
    /// <summary>
    /// Validador de reglas de dominio, métricas y fiscales en el cliente antes de enviar a SQL Server.
    /// </summary>
    public static class ValidationHelper
    {
        public static bool IsNotEmpty(string? value) => !string.IsNullOrWhiteSpace(value);

        public static bool IsValidTaxId(string? taxId)
        {
            if (string.IsNullOrWhiteSpace(taxId)) return false;
            var cleaned = taxId.Trim().ToUpperInvariant();
            return cleaned.Length >= 10 && cleaned.Length <= 20 && Regex.IsMatch(cleaned, @"^[A-Z0-9\-]+$");
        }

        public static bool IsValidEmail(string? email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            return Regex.IsMatch(email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
        }

        public static bool IsPositiveMetric(decimal value) => value > 0m;

        public static bool IsNonNegativeMetric(decimal value) => value >= 0m;

        public static bool IsValidDateRange(DateTime startDate, DateTime endDate) =>
            endDate.Date >= startDate.Date;

        public static bool IsValidDiscountPercentage(decimal discountPct) =>
            discountPct >= 0.00m && discountPct <= 30.00m;

        public static bool IsValidSupplierRating(decimal rating) =>
            rating >= 1.00m && rating <= 5.00m;

        public static bool IsValidRateAdjustment(decimal currentRate, decimal newRate)
        {
            if (currentRate <= 0m || newRate <= 0m) return false;
            decimal deltaRatio = Math.Abs(newRate - currentRate) / currentRate;
            return deltaRatio <= 0.25m;
        }
    }
}
