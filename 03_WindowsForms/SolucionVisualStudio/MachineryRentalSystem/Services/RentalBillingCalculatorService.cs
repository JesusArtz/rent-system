using System;
using MachineryRentalSystem.Models;

namespace MachineryRentalSystem.Services
{
    /// <summary>
    /// Servicio de cálculo financiero y métrico para cotizaciones de contratos,
    /// cargos de retorno, horas de exceso de horómetro y penalizaciones.
    /// </summary>
    public static class RentalBillingCalculatorService
    {
        /// <summary>
        /// Calcula la cantidad de días de renta efectiva entre dos fechas.
        /// Mínimo 1 día si las fechas son idénticas o la diferencia es menor o igual a cero.
        /// </summary>
        public static int CalculateRentalDays(DateTime startDate, DateTime endDate)
        {
            int days = (endDate.Date - startDate.Date).Days;
            return days <= 0 ? 1 : days;
        }

        /// <summary>
        /// Calcula el desglose financiero estimado para la apertura de un contrato de renta.
        /// </summary>
        public static RentalBillingBreakdown CalculateContractEstimate(
            DateTime startDate,
            DateTime endDate,
            decimal dailyRate,
            decimal securityDeposit,
            decimal deliveryDistanceKm,
            decimal customerDiscountPct,
            decimal taxRatePct = 16.00m,
            decimal transportCostPerKm = 45.00m)
        {
            int days = CalculateRentalDays(startDate, endDate);
            decimal baseSubtotal = Math.Round(days * dailyRate, 2);
            decimal discount = Math.Round(baseSubtotal * (Math.Clamp(customerDiscountPct, 0m, 30m) / 100.0m), 2);
            decimal transport = Math.Round(Math.Max(0m, deliveryDistanceKm) * transportCostPerKm, 2);
            decimal taxableBase = Math.Max(0m, baseSubtotal - discount + transport);
            decimal tax = Math.Round(taxableBase * (taxRatePct / 100.0m), 2);
            decimal total = (baseSubtotal - discount + transport + tax);

            return new RentalBillingBreakdown
            {
                RentalDays = days,
                BaseSubtotal = baseSubtotal,
                DiscountAmount = discount,
                TransportFee = transport,
                DepositAmount = securityDeposit,
                TaxAmount = tax,
                TotalAmount = total
            };
        }

        /// <summary>
        /// Calcula los recargos e importes adicionales generados durante la inspección de retorno
        /// de una unidad (exceso de horómetro, combustible faltante, mora por retraso y daños).
        /// </summary>
        public static (
            decimal HoursUsed,
            decimal ExcessHours,
            decimal ExcessHoursCharge,
            decimal FuelDeficitLiters,
            decimal FuelCharge,
            int LateDays,
            decimal LateCharge,
            decimal DamageCharge,
            decimal TotalExtraCharges,
            decimal DepositRefund
        ) CalculateReturnCharges(
            decimal startHourMeter,
            decimal returnedHourMeter,
            int rentalDays,
            decimal includedHoursPerDay,
            decimal hourlyRate,
            decimal dispatchedFuelLiters,
            decimal returnedFuelLiters,
            DateTime scheduledEndDate,
            DateTime inspectionDate,
            decimal appliedDailyRate,
            decimal estimatedRepairCost,
            decimal severitySurchargePct,
            decimal severityFixedFee,
            decimal depositAmount,
            decimal dieselPricePerLiter = 26.50m,
            decimal lateSurchargePct = 15.00m)
        {
            decimal hoursUsed = Math.Max(0m, returnedHourMeter - startHourMeter);
            decimal allowedHours = Math.Max(0m, rentalDays * (includedHoursPerDay > 0m ? includedHoursPerDay : 8.00m));
            decimal excessHours = hoursUsed > allowedHours ? hoursUsed - allowedHours : 0m;
            decimal excessHoursCharge = Math.Round(excessHours * hourlyRate, 2);

            decimal fuelDeficit = dispatchedFuelLiters > returnedFuelLiters ? dispatchedFuelLiters - returnedFuelLiters : 0m;
            decimal fuelCharge = Math.Round(fuelDeficit * dieselPricePerLiter, 2);

            int lateDays = inspectionDate.Date > scheduledEndDate.Date ? (inspectionDate.Date - scheduledEndDate.Date).Days : 0;
            decimal lateCharge = Math.Round(lateDays * appliedDailyRate * (lateSurchargePct / 100.0m), 2);

            decimal damageCharge = 0m;
            if (estimatedRepairCost > 0m || severityFixedFee > 0m)
            {
                decimal surcharge = 1.0m + (Math.Clamp(severitySurchargePct, 0m, 100m) / 100.0m);
                damageCharge = severityFixedFee + Math.Round(estimatedRepairCost * surcharge, 2);
            }

            decimal totalExtraCharges = excessHoursCharge + fuelCharge + lateCharge + damageCharge;
            decimal depositRefund = depositAmount > totalExtraCharges ? depositAmount - totalExtraCharges : 0m;

            return (
                hoursUsed,
                excessHours,
                excessHoursCharge,
                fuelDeficit,
                fuelCharge,
                lateDays,
                lateCharge,
                damageCharge,
                totalExtraCharges,
                depositRefund
            );
        }
    }
}
