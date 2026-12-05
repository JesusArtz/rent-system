-- ============================================================================
-- PROYECTO FINAL INTEGRADOR: MachineryRentalDB
-- ARCHIVO: 02_SQL/06_Vistas.sql
-- DESCRIPCIÓN: Creación de las 8 vistas del sistema (3 operativas, 2 relacionales,
--              3 analíticas). Incluye pre-declaración de funciones para soportar
--              ejecución numérica limpia (Regla 0.4 del Plan Maestro).
-- AUTOR: Subagente 1A (DBA & Schema Architect) - Integrante 1
-- FECHA: Octubre 2026
-- ============================================================================

USE MachineryRentalDB;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- ============================================================================
-- RESOLUCIÓN DE DEPENDENCIAS: PRE-DECLARACIÓN IDEMPOTENTE DE FUNCIONES (REGLA 0.4)
-- ============================================================================
PRINT N'Garantizando existencia de funciones requeridas por las vistas...';
GO

CREATE OR ALTER FUNCTION dbo.ufn_CalculateContractTotalSurcharges
(
    @ContractId INT
)
RETURNS DECIMAL(18,2)
AS
BEGIN
    DECLARE @TotalSurcharges DECIMAL(18,2) = 0.00;
    DECLARE @InspectionSurcharges DECIMAL(18,2) = NULL;

    SELECT @InspectionSurcharges = SUM(TotalExtraChargeAmount)
    FROM dbo.ReturnInspectionHeaders
    WHERE ContractId = @ContractId;

    IF @InspectionSurcharges IS NOT NULL AND @InspectionSurcharges > 0
    BEGIN
        SET @TotalSurcharges = @InspectionSurcharges;
    END
    ELSE
    BEGIN
        DECLARE @ContractStatus VARCHAR(20);
        DECLARE @ScheduledEndDate DATE;
        DECLARE @ScheduledStartDate DATE;
        DECLARE @DailyRateTotal DECIMAL(18,2) = 0.00;

        SELECT 
            @ContractStatus = ContractStatus,
            @ScheduledStartDate = ScheduledStartDate,
            @ScheduledEndDate = ScheduledEndDate
        FROM dbo.RentalContractHeaders
        WHERE ContractId = @ContractId;

        IF @ContractStatus IN ('Active', 'Overdue') AND CAST(SYSDATETIME() AS DATE) > @ScheduledEndDate
        BEGIN
            DECLARE @DaysLate INT = DATEDIFF(DAY, @ScheduledEndDate, CAST(SYSDATETIME() AS DATE));

            IF @DaysLate > 0
            BEGIN
                SELECT @DailyRateTotal = ISNULL(SUM(AppliedDailyRate), 0.00)
                FROM dbo.RentalContractDetails
                WHERE ContractId = @ContractId AND IsReturned = 0;

                DECLARE @SurchargePct DECIMAL(5,2) = 15.00;

                SELECT @SurchargePct = CAST(ConfigValue AS DECIMAL(5,2))
                FROM dbo.SystemConfigurations
                WHERE ConfigKey = 'LATE_RETURN_DAILY_SURCHARGE_PCT';

                SET @TotalSurcharges = ROUND(@DaysLate * @DailyRateTotal * (@SurchargePct / 100.00), 2);
            END
        END
    END

    RETURN ISNULL(@TotalSurcharges, 0.00);
END;
GO

CREATE OR ALTER FUNCTION dbo.ufn_CalculateCustomerAvailableCredit
(
    @CustomerId INT
)
RETURNS DECIMAL(18,2)
AS
BEGIN
    DECLARE @CreditLimit DECIMAL(18,2) = 0.00;
    DECLARE @CommittedAmount DECIMAL(18,2) = 0.00;

    SELECT @CreditLimit = CreditLimit
    FROM dbo.Customers
    WHERE CustomerId = @CustomerId AND IsActive = 1;

    IF @CreditLimit IS NULL
    BEGIN
        RETURN 0.00;
    END

    SELECT @CommittedAmount = ISNULL(SUM(TotalAmount), 0.00)
    FROM dbo.RentalContractHeaders
    WHERE CustomerId = @CustomerId
      AND ContractStatus IN ('Active', 'Overdue');

    RETURN (@CreditLimit - @CommittedAmount);
END;
GO

CREATE OR ALTER FUNCTION dbo.ufn_GetCustomerTierClassification
(
    @CustomerId INT
)
RETURNS NVARCHAR(30)
AS
BEGIN
    IF EXISTS (
        SELECT 1 
        FROM dbo.RentalContractHeaders 
        WHERE CustomerId = @CustomerId AND ContractStatus = 'Overdue'
    )
    BEGIN
        RETURN N'Riesgo Alto';
    END

    DECLARE @TotalBilled DECIMAL(18,2) = 0.00;

    SELECT @TotalBilled = ISNULL(SUM(TotalAmount), 0.00)
    FROM dbo.RentalContractHeaders
    WHERE CustomerId = @CustomerId
      AND ContractStatus IN ('Completed', 'Active');

    IF @TotalBilled >= 250000.00
        RETURN N'Corporativo Platino';
    ELSE IF @TotalBilled >= 100000.00
        RETURN N'Constructor Oro';
    ELSE IF @TotalBilled >= 30000.00
        RETURN N'Contratista Plata';

    RETURN N'Cliente Estándar';
END;
GO

CREATE OR ALTER FUNCTION dbo.ufn_GetAvailableMachineryByDateRange
(
    @StartDate  DATE,
    @EndDate    DATE,
    @BranchId   INT = NULL,
    @CategoryId INT = NULL
)
RETURNS TABLE
AS
RETURN
(
    SELECT 
        u.UnitId,
        u.UnitInternalCode,
        u.SerialNumber,
        m.ModelId,
        m.ModelCode,
        m.ModelName,
        c.CategoryId,
        c.CategoryName,
        b.BrandId,
        b.BrandName,
        m.OperatingWeightKg,
        m.FuelTankCapacityLiters,
        u.CurrentHourMeter,
        u.CurrentOdometerKm,
        u.CurrentFuelLevelLiters,
        m.DailyRentalRate,
        m.HourlyRentalRate,
        m.SecurityDepositAmount,
        u.CurrentBranchId,
        br.BranchName,
        s.StatusCode,
        s.StatusName
    FROM dbo.MachineryUnits u
    INNER JOIN dbo.MachineryModels m ON u.ModelId = m.ModelId
    INNER JOIN dbo.MachineryCategories c ON m.CategoryId = c.CategoryId
    INNER JOIN dbo.Brands b ON m.BrandId = b.BrandId
    INNER JOIN dbo.Branches br ON u.CurrentBranchId = br.BranchId
    INNER JOIN dbo.UnitStatuses s ON u.UnitStatusId = s.UnitStatusId
    WHERE u.IsActive = 1
      AND m.IsActive = 1
      AND s.IsRentable = 1
      AND s.StatusCode = 'AVAILABLE'
      AND (@BranchId IS NULL OR u.CurrentBranchId = @BranchId)
      AND (@CategoryId IS NULL OR m.CategoryId = @CategoryId)
      AND NOT EXISTS (
          SELECT 1
          FROM dbo.RentalContractDetails d
          INNER JOIN dbo.RentalContractHeaders h ON d.ContractId = h.ContractId
          WHERE d.UnitId = u.UnitId
            AND d.IsReturned = 0
            AND h.ContractStatus IN ('Active', 'Overdue', 'Draft')
            AND h.ScheduledStartDate <= @EndDate
            AND h.ScheduledEndDate >= @StartDate
      )
      AND NOT EXISTS (
          SELECT 1
          FROM dbo.MaintenanceOrderHeaders mo
          WHERE mo.UnitId = u.UnitId
            AND mo.OrderStatus IN ('Open', 'InProgress')
      )
);
GO

-- ============================================================================
-- VISTA 1: dbo.vw_AvailableMachineryUnits
-- Categoría: Operativa 1
-- Objetivo: Muestra las unidades físicas activas con estatus rentable en patio.
-- ============================================================================
CREATE OR ALTER VIEW dbo.vw_AvailableMachineryUnits
AS
SELECT 
    u.UnitId,
    u.UnitInternalCode,
    u.SerialNumber,
    m.ModelCode,
    m.ModelName,
    c.CategoryName,
    b.BrandName,
    m.OperatingWeightKg,
    m.LengthMeters,
    m.WidthMeters,
    m.HeightMeters,
    m.FuelTankCapacityLiters,
    u.CurrentHourMeter,
    u.CurrentOdometerKm,
    m.DailyRentalRate,
    m.HourlyRentalRate,
    m.SecurityDepositAmount,
    br.BranchId,
    br.BranchName,
    s.StatusCode,
    s.StatusName
FROM dbo.MachineryUnits u
INNER JOIN dbo.MachineryModels m ON u.ModelId = m.ModelId
INNER JOIN dbo.MachineryCategories c ON m.CategoryId = c.CategoryId
INNER JOIN dbo.Brands b ON m.BrandId = b.BrandId
INNER JOIN dbo.Branches br ON u.CurrentBranchId = br.BranchId
INNER JOIN dbo.UnitStatuses s ON u.UnitStatusId = s.UnitStatusId
WHERE u.IsActive = 1
  AND m.IsActive = 1
  AND s.IsRentable = 1;
GO

PRINT N'Vista 1/8 dbo.vw_AvailableMachineryUnits creada/actualizada.';
GO

-- ============================================================================
-- VISTA 2: dbo.vw_CustomerCreditAndBalanceStatus
-- Categoría: Operativa 2
-- Objetivo: Estado financiero del cliente, saldo comprometido, crédito disponible
--           y clasificación comercial (tier).
-- ============================================================================
CREATE OR ALTER VIEW dbo.vw_CustomerCreditAndBalanceStatus
AS
SELECT 
    c.CustomerId,
    c.CustomerCode,
    c.LegalName,
    c.TaxId,
    c.CreditLimit,
    ISNULL(h.ActiveContractsCount, 0) AS ActiveContractsCount,
    ISNULL(h.CommittedBalance, 0.00) AS CommittedBalance,
    dbo.ufn_CalculateCustomerAvailableCredit(c.CustomerId) AS AvailableCredit,
    dbo.ufn_GetCustomerTierClassification(c.CustomerId) AS CustomerTier,
    c.IsActive
FROM dbo.Customers c
OUTER APPLY (
    SELECT 
        COUNT(*) AS ActiveContractsCount,
        SUM(TotalAmount) AS CommittedBalance
    FROM dbo.RentalContractHeaders
    WHERE CustomerId = c.CustomerId
      AND ContractStatus IN ('Active', 'Overdue')
) h;
GO

PRINT N'Vista 2/8 dbo.vw_CustomerCreditAndBalanceStatus creada/actualizada.';
GO

-- ============================================================================
-- VISTA 3: dbo.vw_UnitsPendingPreventiveMaintenance
-- Categoría: Operativa 3
-- Objetivo: Monitoreo de unidades que han alcanzado o superado el 80% del
--           intervalo de horómetro para su mantenimiento preventivo.
-- ============================================================================
CREATE OR ALTER VIEW dbo.vw_UnitsPendingPreventiveMaintenance
AS
SELECT 
    u.UnitId,
    u.UnitInternalCode,
    u.SerialNumber,
    m.ModelCode,
    m.ModelName,
    c.CategoryName,
    b.BrandName,
    br.BranchId,
    br.BranchName,
    u.CurrentHourMeter,
    u.LastMaintenanceHourMeter,
    (u.CurrentHourMeter - u.LastMaintenanceHourMeter) AS HoursSinceLastMaintenance,
    m.MaintenanceIntervalHours,
    (m.MaintenanceIntervalHours - (u.CurrentHourMeter - u.LastMaintenanceHourMeter)) AS RemainingHoursBeforeService,
    CAST(ROUND(((u.CurrentHourMeter - u.LastMaintenanceHourMeter) / NULLIF(m.MaintenanceIntervalHours, 0)) * 100.0, 2) AS DECIMAL(6,2)) AS UtilizationPercentage,
    CAST(ROUND(((u.CurrentHourMeter - u.LastMaintenanceHourMeter) / NULLIF(m.MaintenanceIntervalHours, 0)) * 100.0, 2) AS DECIMAL(6,2)) AS PctIntervalConsumed,
    CASE 
        WHEN (u.CurrentHourMeter - u.LastMaintenanceHourMeter) >= m.MaintenanceIntervalHours THEN N'Mantenimiento Vencido'
        WHEN (u.CurrentHourMeter - u.LastMaintenanceHourMeter) >= (m.MaintenanceIntervalHours * 0.90) THEN N'Urgencia Alta (>= 90%)'
        ELSE N'Alerta Preventiva (>= 80%)'
    END AS ServiceUrgencyStatus,
    CASE 
        WHEN (u.CurrentHourMeter - u.LastMaintenanceHourMeter) >= m.MaintenanceIntervalHours THEN N'Mantenimiento Vencido'
        WHEN (u.CurrentHourMeter - u.LastMaintenanceHourMeter) >= (m.MaintenanceIntervalHours * 0.90) THEN N'Urgencia Alta (>= 90%)'
        ELSE N'Alerta Preventiva (>= 80%)'
    END AS PreventiveAlertStatus
FROM dbo.MachineryUnits u
INNER JOIN dbo.MachineryModels m ON u.ModelId = m.ModelId
INNER JOIN dbo.MachineryCategories c ON m.CategoryId = c.CategoryId
INNER JOIN dbo.Brands b ON m.BrandId = b.BrandId
INNER JOIN dbo.Branches br ON u.CurrentBranchId = br.BranchId
WHERE u.IsActive = 1
  AND (u.CurrentHourMeter - u.LastMaintenanceHourMeter) >= (m.MaintenanceIntervalHours * 0.80);
GO

PRINT N'Vista 3/8 dbo.vw_UnitsPendingPreventiveMaintenance creada/actualizada.';
GO

-- ============================================================================
-- VISTA 4: dbo.vw_RentalContractsFullSummary
-- Categoría: Relacional 1
-- Objetivo: Vista comprensiva de contratos de renta uniendo cliente, sucursal,
--           empleado, método de pago, conteo de unidades y recargos calculados.
-- ============================================================================
CREATE OR ALTER VIEW dbo.vw_RentalContractsFullSummary
AS
SELECT 
    h.ContractId,
    h.ContractFolio,
    h.ContractDate,
    h.ContractStatus,
    h.ScheduledStartDate,
    h.ScheduledEndDate,
    h.ActualClosedDate,
    c.CustomerId,
    c.CustomerCode,
    c.TaxId,
    c.LegalName AS CustomerLegalName,
    c.LegalName AS LegalName,
    c.LegalName AS CustomerName,
    br.BranchId,
    br.BranchName,
    e.EmployeeId,
    CONCAT(e.FirstName, N' ', e.LastName) AS EmployeeFullName,
    CONCAT(e.FirstName, N' ', e.LastName) AS ExecutiveName,
    pm.PaymentMethodId,
    pm.MethodName,
    pm.MethodName AS PaymentMethodName,
    ISNULL(d.UnitsCount, 0) AS UnitsCount,
    ISNULL(d.UnitsCount, 0) AS TotalUnitsCount,
    ISNULL(d.UnitsCount, 0) AS TotalUnitsDispatched,
    ISNULL(d.UnitsCount, 0) AS TotalUnitsRented,
    ISNULL(d.TotalDailyRateSum, 0.00) AS TotalDailyRateSum,
    h.DeliveryDistanceKm,
    h.TransportFee,
    h.DepositAmount,
    h.SubtotalAmount,
    h.DiscountAmount,
    h.TaxAmount,
    h.AdditionalChargesAmount,
    dbo.ufn_CalculateContractTotalSurcharges(h.ContractId) AS TotalSurchargesAmount,
    dbo.ufn_CalculateContractTotalSurcharges(h.ContractId) AS TotalExtraSurcharges,
    h.TotalAmount,
    h.DeliveryAddress,
    h.Notes
FROM dbo.RentalContractHeaders h
INNER JOIN dbo.Customers c ON h.CustomerId = c.CustomerId
INNER JOIN dbo.Branches br ON h.BranchId = br.BranchId
INNER JOIN dbo.Employees e ON h.EmployeeId = e.EmployeeId
INNER JOIN dbo.PaymentMethods pm ON h.PaymentMethodId = pm.PaymentMethodId
OUTER APPLY (
    SELECT 
        COUNT(*) AS UnitsCount,
        SUM(AppliedDailyRate) AS TotalDailyRateSum
    FROM dbo.RentalContractDetails
    WHERE ContractId = h.ContractId
) d;
GO

PRINT N'Vista 4/8 dbo.vw_RentalContractsFullSummary creada/actualizada.';
GO

-- ============================================================================
-- VISTA 5: dbo.vw_ReturnInspectionsWithDamages
-- Categoría: Relacional 2
-- Objetivo: Unión completa de inspecciones de retorno con detalles de averías,
--           severidad, costos estimados y trazabilidad del inspector y cliente.
-- ============================================================================
CREATE OR ALTER VIEW dbo.vw_ReturnInspectionsWithDamages
AS
SELECT 
    ih.InspectionId,
    ih.InspectionFolio,
    ih.InspectionDate,
    ih.InspectionResultStatus,
    ch.ContractId,
    ch.ContractFolio,
    c.CustomerId,
    c.LegalName AS CustomerLegalName,
    c.LegalName AS LegalName,
    ih.BranchId,
    br.BranchName,
    e.EmployeeId AS InspectorEmployeeId,
    CONCAT(e.FirstName, N' ', e.LastName) AS InspectorFullName,
    id.InspectionDetailId,
    u.UnitId,
    u.UnitInternalCode,
    u.SerialNumber,
    m.ModelCode,
    m.ModelName,
    sev.SeverityLevelId,
    sev.SeverityCode,
    sev.SeverityName,
    ih.LateReturnDays,
    ih.LateReturnPenaltyAmount,
    ih.TotalFuelDeficitLiters,
    ih.FuelRefillChargeAmount,
    id.ReturnedHourMeter,
    id.HoursUsed,
    id.ExcessHours,
    id.ExcessHoursCharge,
    id.ReturnedFuelLiters,
    id.FuelDeficitLiters,
    id.ReturnedOdometerKm,
    id.DamageDescription,
    id.EstimatedRepairCost,
    ih.TotalDamageChargeAmount,
    id.TotalLineExtraCharge,
    ih.TotalExtraChargeAmount,
    ih.DepositRefundedAmount,
    id.SendToMaintenance,
    CAST(CASE WHEN ih.InspectionResultStatus = 'RequiresMaintenance' OR id.SendToMaintenance = 1 THEN 1 ELSE 0 END AS BIT) AS RequiresMaintenance,
    ih.InspectorComments
FROM dbo.ReturnInspectionHeaders ih
INNER JOIN dbo.RentalContractHeaders ch ON ih.ContractId = ch.ContractId
INNER JOIN dbo.Customers c ON ch.CustomerId = c.CustomerId
INNER JOIN dbo.Branches br ON ih.BranchId = br.BranchId
INNER JOIN dbo.Employees e ON ih.InspectorEmployeeId = e.EmployeeId
INNER JOIN dbo.ReturnInspectionDetails id ON ih.InspectionId = id.InspectionId
INNER JOIN dbo.MachineryUnits u ON id.UnitId = u.UnitId
INNER JOIN dbo.MachineryModels m ON u.ModelId = m.ModelId
INNER JOIN dbo.DamageSeverityLevels sev ON id.SeverityLevelId = sev.SeverityLevelId;
GO

PRINT N'Vista 5/8 dbo.vw_ReturnInspectionsWithDamages creada/actualizada.';
GO

-- ============================================================================
-- VISTA 6: dbo.vw_MonthlyRevenueAndUtilizationByBranch
-- Categoría: Analítica 1
-- Objetivo: Agrupación temporal mensual por sucursal con desglose de ingresos
--           por renta, fletes, recargos adicionales, IVA y total global.
-- ============================================================================
CREATE OR ALTER VIEW dbo.vw_MonthlyRevenueAndUtilizationByBranch
AS
SELECT 
    YEAR(h.ContractDate) AS RentalYear,
    YEAR(h.ContractDate) AS ContractYear,
    MONTH(h.ContractDate) AS RentalMonth,
    MONTH(h.ContractDate) AS ContractMonth,
    br.BranchId,
    br.BranchName,
    COUNT(h.ContractId) AS ContractsCount,
    ISNULL(SUM(h.SubtotalAmount), 0.00) AS BaseRentalRevenue,
    ISNULL(SUM(h.TransportFee), 0.00) AS TransportRevenue,
    ISNULL(SUM(h.AdditionalChargesAmount), 0.00) AS SurchargesRevenue,
    ISNULL(SUM(h.TaxAmount), 0.00) AS TaxTotal,
    ISNULL(SUM(h.TotalAmount), 0.00) AS GrandTotalRevenue
FROM dbo.RentalContractHeaders h
INNER JOIN dbo.Branches br ON h.BranchId = br.BranchId
WHERE h.ContractStatus <> 'Cancelled'
GROUP BY 
    YEAR(h.ContractDate),
    MONTH(h.ContractDate),
    br.BranchId,
    br.BranchName;
GO

PRINT N'Vista 6/8 dbo.vw_MonthlyRevenueAndUtilizationByBranch creada/actualizada.';
GO

-- ============================================================================
-- VISTA 7: dbo.vw_TopMachineryModelsProfitability
-- Categoría: Analítica 2
-- Objetivo: Rentabilidad acumulada por modelo de maquinaria comparando ingresos
--           brutos por arrendamiento contra costos totales de mantenimiento.
-- ============================================================================
CREATE OR ALTER VIEW dbo.vw_TopMachineryModelsProfitability
AS
SELECT 
    m.ModelId,
    m.ModelCode,
    m.ModelName,
    c.CategoryName,
    b.BrandName,
    ISNULL(r.TotalDaysRented, 0) AS TotalDaysRented,
    ISNULL(r.GrossRentalRevenue, 0.00) AS GrossRentalRevenue,
    ISNULL(maint.TotalMaintenanceCost, 0.00) AS TotalMaintenanceCost,
    (ISNULL(r.GrossRentalRevenue, 0.00) - ISNULL(maint.TotalMaintenanceCost, 0.00)) AS NetProfit,
    CASE 
        WHEN ISNULL(r.GrossRentalRevenue, 0.00) > 0 
        THEN CAST(ROUND(((ISNULL(r.GrossRentalRevenue, 0.00) - ISNULL(maint.TotalMaintenanceCost, 0.00)) / r.GrossRentalRevenue) * 100.0, 2) AS DECIMAL(6,2))
        ELSE 0.00
    END AS ProfitMarginPct
FROM dbo.MachineryModels m
INNER JOIN dbo.MachineryCategories c ON m.CategoryId = c.CategoryId
INNER JOIN dbo.Brands b ON m.BrandId = b.BrandId
OUTER APPLY (
    SELECT 
        SUM(d.RentalDays) AS TotalDaysRented,
        SUM(d.LineSubtotal) AS GrossRentalRevenue
    FROM dbo.RentalContractDetails d
    INNER JOIN dbo.MachineryUnits u ON d.UnitId = u.UnitId
    INNER JOIN dbo.RentalContractHeaders h ON d.ContractId = h.ContractId
    WHERE u.ModelId = m.ModelId
      AND h.ContractStatus <> 'Cancelled'
) r
OUTER APPLY (
    SELECT 
        SUM(mo.TotalMaintenanceCost) AS TotalMaintenanceCost
    FROM dbo.MaintenanceOrderHeaders mo
    INNER JOIN dbo.MachineryUnits u ON mo.UnitId = u.UnitId
    WHERE u.ModelId = m.ModelId
      AND mo.OrderStatus <> 'Cancelled'
) maint;
GO

PRINT N'Vista 7/8 dbo.vw_TopMachineryModelsProfitability creada/actualizada.';
GO

-- ============================================================================
-- VISTA 8: dbo.vw_EmployeeOperationalPerformance
-- Categoría: Analítica 3
-- Objetivo: Métricas de desempeño operativo de empleados: contratos colocados,
--           volumen de facturación, inspecciones efectuadas y órdenes de taller.
-- ============================================================================
CREATE OR ALTER VIEW dbo.vw_EmployeeOperationalPerformance
AS
SELECT 
    e.EmployeeId,
    e.EmployeeNumber,
    CONCAT(e.FirstName, N' ', e.LastName) AS FullName,
    e.JobTitle,
    br.BranchName,
    ISNULL(contracts.ContractsCreatedCount, 0) AS ContractsCreatedCount,
    ISNULL(contracts.TotalContractRevenue, 0.00) AS TotalContractRevenue,
    ISNULL(inspections.InspectionsPerformedCount, 0) AS InspectionsPerformedCount,
    ISNULL(maintenance.MaintenanceOrdersHandledCount, 0) AS MaintenanceOrdersHandledCount
FROM dbo.Employees e
INNER JOIN dbo.Branches br ON e.BranchId = br.BranchId
OUTER APPLY (
    SELECT 
        COUNT(*) AS ContractsCreatedCount,
        SUM(TotalAmount) AS TotalContractRevenue
    FROM dbo.RentalContractHeaders
    WHERE EmployeeId = e.EmployeeId
      AND ContractStatus <> 'Cancelled'
) contracts
OUTER APPLY (
    SELECT 
        COUNT(*) AS InspectionsPerformedCount
    FROM dbo.ReturnInspectionHeaders
    WHERE InspectorEmployeeId = e.EmployeeId
) inspections
OUTER APPLY (
    SELECT 
        COUNT(*) AS MaintenanceOrdersHandledCount
    FROM dbo.MaintenanceOrderHeaders
    WHERE TechnicianEmployeeId = e.EmployeeId
) maintenance
WHERE e.IsActive = 1;
GO

PRINT N'Vista 8/8 dbo.vw_EmployeeOperationalPerformance creada/actualizada.';
GO

PRINT N'Script 06_Vistas.sql completado exitosamente.';
GO
