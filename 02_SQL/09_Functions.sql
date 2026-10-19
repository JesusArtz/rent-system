-- ============================================================================
-- PROYECTO FINAL INTEGRADOR: MachineryRentalDB
-- ARCHIVO: 02_SQL/09_Functions.sql
-- DESCRIPCIÓN: Definición de las 4 funciones deterministas del sistema:
--              1. dbo.ufn_CalculateContractTotalSurcharges (Escalar)
--              2. dbo.ufn_CalculateCustomerAvailableCredit (Escalar)
--              3. dbo.ufn_GetAvailableMachineryByDateRange (Inline TVF)
--              4. dbo.ufn_GetCustomerTierClassification (Escalar)
-- AUTOR: Subagente 1A (DBA & Schema Architect) - Integrante 1 / Integrante 3
-- FECHA: Octubre 2026
-- ============================================================================

USE MachineryRentalDB;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

PRINT N'Iniciando creación/actualización de funciones del sistema...';
GO

-- ============================================================================
-- FUNCIÓN 1: dbo.ufn_CalculateContractTotalSurcharges
-- Tipo: Escalar
-- Objetivo: Suma los recargos registrados en la inspección de retorno de un contrato.
--           Si no existe inspección y el contrato está vencido ('Overdue') o 'Active'
--           con fecha actual posterior a ScheduledEndDate, calcula un recargo moratorio
--           estimado diario basado en LATE_RETURN_DAILY_SURCHARGE_PCT (15%).
-- ============================================================================
CREATE OR ALTER FUNCTION dbo.ufn_CalculateContractTotalSurcharges
(
    @ContractId INT
)
RETURNS DECIMAL(18,2)
AS
BEGIN
    DECLARE @TotalSurcharges DECIMAL(18,2) = 0.00;
    DECLARE @InspectionSurcharges DECIMAL(18,2) = NULL;

    -- 1. Verificar si existen recargos formalizados en inspecciones de retorno
    SELECT @InspectionSurcharges = SUM(TotalExtraChargeAmount)
    FROM dbo.ReturnInspectionHeaders
    WHERE ContractId = @ContractId;

    IF @InspectionSurcharges IS NOT NULL AND @InspectionSurcharges > 0
    BEGIN
        SET @TotalSurcharges = @InspectionSurcharges;
    END
    ELSE
    BEGIN
        -- 2. Si no hay inspección cerrada, verificar si el contrato está vencido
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
                -- Obtener suma de tarifas diarias de las unidades del contrato
                SELECT @DailyRateTotal = ISNULL(SUM(AppliedDailyRate), 0.00)
                FROM dbo.RentalContractDetails
                WHERE ContractId = @ContractId AND IsReturned = 0;

                -- Porcentaje de recargo por mora diario (15% por defecto)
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

PRINT N'Función escalar dbo.ufn_CalculateContractTotalSurcharges creada/actualizada.';
GO

-- ============================================================================
-- FUNCIÓN 2: dbo.ufn_CalculateCustomerAvailableCredit
-- Tipo: Escalar
-- Objetivo: Calcula el saldo de crédito comercial disponible de un cliente restando
--           el importe comprometido en contratos en curso ('Active' u 'Overdue')
--           al límite de crédito autorizado.
-- ============================================================================
CREATE OR ALTER FUNCTION dbo.ufn_CalculateCustomerAvailableCredit
(
    @CustomerId INT
)
RETURNS DECIMAL(18,2)
AS
BEGIN
    DECLARE @CreditLimit DECIMAL(18,2) = 0.00;
    DECLARE @CommittedAmount DECIMAL(18,2) = 0.00;

    -- Obtener límite de crédito del cliente
    SELECT @CreditLimit = CreditLimit
    FROM dbo.Customers
    WHERE CustomerId = @CustomerId AND IsActive = 1;

    IF @CreditLimit IS NULL
    BEGIN
        RETURN 0.00;
    END

    -- Calcular suma de contratos activos o vencidos pendientes de liquidación
    SELECT @CommittedAmount = ISNULL(SUM(TotalAmount), 0.00)
    FROM dbo.RentalContractHeaders
    WHERE CustomerId = @CustomerId
      AND ContractStatus IN ('Active', 'Overdue');

    DECLARE @AvailableCredit DECIMAL(18,2) = @CreditLimit - @CommittedAmount;

    RETURN @AvailableCredit;
END;
GO

PRINT N'Función escalar dbo.ufn_CalculateCustomerAvailableCredit creada/actualizada.';
GO

-- ============================================================================
-- FUNCIÓN 3: dbo.ufn_GetAvailableMachineryByDateRange
-- Tipo: Inline Table-Valued Function (TVF)
-- Objetivo: Retorna las unidades activas y rentables sin traslapes de fechas
--           en contratos (Active, Overdue, Draft) ni órdenes de mantenimiento abiertas.
-- ============================================================================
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
      -- Descartar unidades con traslape en contratos vigentes no devueltos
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
      -- Descartar unidades con órdenes de mantenimiento abiertas en taller
      AND NOT EXISTS (
          SELECT 1
          FROM dbo.MaintenanceOrderHeaders mo
          WHERE mo.UnitId = u.UnitId
            AND mo.OrderStatus IN ('Open', 'InProgress')
      )
);
GO

PRINT N'Función de tabla en línea dbo.ufn_GetAvailableMachineryByDateRange creada/actualizada.';
GO

-- ============================================================================
-- FUNCIÓN 4: dbo.ufn_GetCustomerTierClassification
-- Tipo: Escalar
-- Objetivo: Clasifica comercialmente al cliente según su historial de facturación
--           y comportamiento de pago:
--           - 'Riesgo Alto': Tiene contratos actualmente en estatus 'Overdue'.
--           - 'Corporativo Platino': Total facturado >= $250,000.00
--           - 'Constructor Oro': Total facturado >= $100,000.00
--           - 'Contratista Plata': Total facturado >= $30,000.00
--           - 'Cliente Estándar': Facturación menor a $30,000.00
-- ============================================================================
CREATE OR ALTER FUNCTION dbo.ufn_GetCustomerTierClassification
(
    @CustomerId INT
)
RETURNS NVARCHAR(30)
AS
BEGIN
    -- 1. Prioridad: Verificar morosidad actual
    IF EXISTS (
        SELECT 1 
        FROM dbo.RentalContractHeaders 
        WHERE CustomerId = @CustomerId AND ContractStatus = 'Overdue'
    )
    BEGIN
        RETURN N'Riesgo Alto';
    END

    -- 2. Calcular facturación histórica acumulada (contratos completados o activos)
    DECLARE @TotalBilled DECIMAL(18,2) = 0.00;

    SELECT @TotalBilled = ISNULL(SUM(TotalAmount), 0.00)
    FROM dbo.RentalContractHeaders
    WHERE CustomerId = @CustomerId
      AND ContractStatus IN ('Completed', 'Active');

    -- 3. Asignar categoría comercial por volumen
    IF @TotalBilled >= 250000.00
        RETURN N'Corporativo Platino';
    ELSE IF @TotalBilled >= 100000.00
        RETURN N'Constructor Oro';
    ELSE IF @TotalBilled >= 30000.00
        RETURN N'Contratista Plata';

    RETURN N'Cliente Estándar';
END;
GO

PRINT N'Función escalar dbo.ufn_GetCustomerTierClassification creada/actualizada.';
GO

-- ============================================================================
-- ASIGNACIÓN CONDICIONAL DE PERMISOS SI LOS ROLES YA EXISTEN
-- ============================================================================
IF DATABASE_PRINCIPAL_ID('Role_Operator') IS NOT NULL
BEGIN
    PRINT N'Asignando permisos sobre funciones a roles del sistema...';
    GRANT EXECUTE ON dbo.ufn_CalculateContractTotalSurcharges TO Role_Admin, Role_Supervisor, Role_Operator, Role_ReadOnly;
    GRANT EXECUTE ON dbo.ufn_CalculateCustomerAvailableCredit TO Role_Admin, Role_Supervisor, Role_Operator, Role_ReadOnly;
    GRANT EXECUTE ON dbo.ufn_GetCustomerTierClassification TO Role_Admin, Role_Supervisor, Role_Operator, Role_ReadOnly;
    GRANT SELECT ON dbo.ufn_GetAvailableMachineryByDateRange TO Role_Admin, Role_Supervisor, Role_Operator, Role_ReadOnly;
END
GO

PRINT N'Script 09_Functions.sql completado exitosamente.';
GO
