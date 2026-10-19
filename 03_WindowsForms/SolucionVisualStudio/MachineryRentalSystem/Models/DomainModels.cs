using System;

namespace MachineryRentalSystem.Models
{
    public sealed class MachineryCategoryModel
    {
        public int CategoryId { get; set; }
        public string CategoryCode { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool RequiresCertifiedOperator { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public sealed class BrandModel
    {
        public int BrandId { get; set; }
        public string BrandName { get; set; } = string.Empty;
        public string CountryOfOrigin { get; set; } = string.Empty;
        public string? SupportWebsite { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public sealed class MaintenanceTypeModel
    {
        public int MaintenanceTypeId { get; set; }
        public string TypeCode { get; set; } = string.Empty;
        public string TypeName { get; set; } = string.Empty;
        public bool IsPreventive { get; set; }
        public decimal? StandardIntervalHours { get; set; }
        public decimal EstimatedDurationHours { get; set; }
        public decimal BaseLaborCost { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public sealed class DamageSeverityLevelModel
    {
        public int SeverityLevelId { get; set; }
        public string SeverityCode { get; set; } = string.Empty;
        public string SeverityName { get; set; } = string.Empty;
        public decimal SurchargePercentage { get; set; }
        public decimal FixedPenaltyFee { get; set; }
        public bool RequiresImmediateMaintenance { get; set; }
        public bool BlocksUnitAvailability { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public sealed class CustomerModel
    {
        public int? CustomerId { get; set; }
        public string CustomerCode { get; set; } = string.Empty;
        public string CustomerType { get; set; } = "Company";
        public string LegalName { get; set; } = string.Empty;
        public string TaxId { get; set; } = string.Empty;
        public string ContactName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string AddressLine { get; set; } = string.Empty;
        public decimal CreditLimit { get; set; } = 50000.00m;
        public decimal DiscountPercentage { get; set; } = 0.00m;
        public int PreferredPaymentMethodId { get; set; } = 1;
        public int RegisteredBranchId { get; set; } = 1;
        public bool HasInsurancePolicyVerified { get; set; } = true;
        public bool IsActive { get; set; } = true;
    }

    public sealed class SupplierModel
    {
        public int? SupplierId { get; set; }
        public string SupplierCode { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public string TaxId { get; set; } = string.Empty;
        public string ContactName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string AddressLine { get; set; } = string.Empty;
        public int PaymentMethodId { get; set; } = 1;
        public int LeadTimeDays { get; set; } = 3;
        public decimal RatingScore { get; set; } = 5.00m;
        public bool IsActive { get; set; } = true;
    }

    public sealed class EmployeeModel
    {
        public int? EmployeeId { get; set; }
        public string EmployeeNumber { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string JobTitle { get; set; } = string.Empty;
        public int BranchId { get; set; } = 1;
        public int? SupervisorId { get; set; }
        public DateTime HireDate { get; set; } = DateTime.Today;
        public decimal MonthlySalary { get; set; } = 18000.00m;
        public string LoginUsername { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = "HASH_DEMO_2026";
        public string SqlRoleName { get; set; } = "Role_Operator";
        public bool IsActive { get; set; } = true;
    }

    public sealed class MachineryModelSpec
    {
        public int? ModelId { get; set; }
        public string ModelCode { get; set; } = string.Empty;
        public string ModelName { get; set; } = string.Empty;
        public int CategoryId { get; set; } = 1;
        public int BrandId { get; set; } = 1;
        public string PowerSource { get; set; } = "Diesel";
        public decimal OperatingWeightKg { get; set; }
        public decimal LengthMeters { get; set; }
        public decimal WidthMeters { get; set; }
        public decimal HeightMeters { get; set; }
        public decimal FuelTankCapacityLiters { get; set; }
        public decimal MaxLoadCapacityKg { get; set; }
        public decimal? MaxDiggingDepthMeters { get; set; }
        public decimal DailyRentalRate { get; set; }
        public decimal HourlyRentalRate { get; set; }
        public decimal SecurityDepositAmount { get; set; }
        public decimal MaintenanceIntervalHours { get; set; } = 250.00m;
        public bool IsAttachmentOrKit { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public sealed class MachineryUnitModel
    {
        public int? UnitId { get; set; }
        public string UnitInternalCode { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public int ModelId { get; set; }
        public int UnitStatusId { get; set; } = 1;
        public int CurrentBranchId { get; set; } = 1;
        public int ManufactureYear { get; set; } = 2024;
        public DateTime AcquisitionDate { get; set; } = DateTime.Today;
        public decimal AcquisitionCost { get; set; }
        public decimal CurrentHourMeter { get; set; }
        public decimal LastMaintenanceHourMeter { get; set; }
        public decimal CurrentOdometerKm { get; set; }
        public decimal CurrentFuelLevelLiters { get; set; }
        public string? GpsTrackerId { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public sealed class RentalContractRequest
    {
        public string ContractFolio { get; set; } = string.Empty;
        public int CustomerId { get; set; }
        public int BranchId { get; set; }
        public int EmployeeId { get; set; }
        public int PaymentMethodId { get; set; }
        public DateTime ScheduledStartDate { get; set; } = DateTime.Today;
        public DateTime ScheduledEndDate { get; set; } = DateTime.Today.AddDays(5);
        public string DeliveryAddress { get; set; } = string.Empty;
        public decimal DeliveryDistanceKm { get; set; }
        public int PrimaryUnitId { get; set; }
        public int? ApprovedBySupervisorId { get; set; }
        public string? Notes { get; set; }
    }

    public sealed class ReturnInspectionRequest
    {
        public string InspectionFolio { get; set; } = string.Empty;
        public int ContractId { get; set; }
        public int UnitId { get; set; }
        public int InspectorEmployeeId { get; set; }
        public int SeverityLevelId { get; set; } = 1;
        public decimal ReturnedHourMeter { get; set; }
        public decimal ReturnedFuelLiters { get; set; }
        public decimal ReturnedOdometerKm { get; set; }
        public string? DamageDescription { get; set; }
        public decimal EstimatedRepairCost { get; set; }
        public bool SendToMaintenance { get; set; }
        public string? InspectorComments { get; set; }
    }

    public sealed class RentalBillingBreakdown
    {
        public int RentalDays { get; set; }
        public decimal BaseSubtotal { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TransportFee { get; set; }
        public decimal DepositAmount { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal TotalAmount { get; set; }
    }
}
