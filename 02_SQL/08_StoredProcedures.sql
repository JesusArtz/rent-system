-- ============================================================================
-- PROYECTO FINAL INTEGRADOR: MachineryRentalDB
-- ARCHIVO: 02_SQL/08_StoredProcedures.sql
-- DESCRIPCIÓN: Implementación de los 10 Stored Procedures con validaciones THROW,
--              lógica transaccional completa (TRY/CATCH, COMMIT, ROLLBACK),
--              cálculos métricos y matriz de permisos EXECUTE.
-- TAREA: TAREA 2.4 - Sprint 2
-- AUTOR: Subagente 2B (Transactional SQL & Stored Procedures/Triggers Lead)
-- FECHA: Octubre 2026
-- ============================================================================

USE MachineryRentalDB;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

PRINT N'Iniciando compilación de los 10 Stored Procedures en MachineryRentalDB...';
GO

-- ============================================================================
-- SALVAGUARDA IDEMPOTENTE: dbo.ufn_CalculateCustomerAvailableCredit
-- Permite que los SPs compilen sin advertencias ni errores de enlace independientemente
-- del orden de ejecución entre 08_StoredProcedures.sql y 09_Functions.sql.
-- ============================================================================
IF OBJECT_ID('dbo.ufn_CalculateCustomerAvailableCredit', 'FN') IS NULL
BEGIN
    EXEC('
    CREATE FUNCTION dbo.ufn_CalculateCustomerAvailableCredit (@CustomerId INT)
    RETURNS DECIMAL(18,2)
    AS
    BEGIN
        DECLARE @CreditLimit DECIMAL(18,2) = 0.00;
        DECLARE @CommittedCredit DECIMAL(18,2) = 0.00;

        SELECT @CreditLimit = ISNULL(CreditLimit, 0.00)
        FROM dbo.Customers
        WHERE CustomerId = @CustomerId;

        SELECT @CommittedCredit = ISNULL(SUM(TotalAmount), 0.00)
        FROM dbo.RentalContractHeaders
        WHERE CustomerId = @CustomerId
          AND ContractStatus IN (''Active'', ''Overdue'');

        RETURN (@CreditLimit - @CommittedCredit);
    END;
    ');
    PRINT N'[Salvaguarda] Función temporal dbo.ufn_CalculateCustomerAvailableCredit pre-declarada.';
END
GO

-- ============================================================================
-- SP 1: dbo.usp_MachineryModelUpsert
-- Alta y modificación de modelos de maquinaria con validación métrica y de tarifas.
-- ============================================================================
CREATE OR ALTER PROCEDURE dbo.usp_MachineryModelUpsert
    @ModelId                    INT = NULL,
    @ModelCode                  VARCHAR(25),
    @ModelName                  NVARCHAR(120),
    @CategoryId                 INT,
    @BrandId                    INT,
    @PowerSource                VARCHAR(25),
    @OperatingWeightKg          DECIMAL(10,2),
    @LengthMeters               DECIMAL(6,2),
    @WidthMeters                DECIMAL(6,2),
    @HeightMeters               DECIMAL(6,2),
    @FuelTankCapacityLiters     DECIMAL(8,2),
    @MaxLoadCapacityKg          DECIMAL(10,2),
    @MaxDiggingDepthMeters      DECIMAL(6,2) = NULL,
    @DailyRentalRate            DECIMAL(18,2),
    @HourlyRentalRate           DECIMAL(18,2),
    @SecurityDepositAmount      DECIMAL(18,2),
    @MaintenanceIntervalHours   DECIMAL(10,2) = 250.00,
    @IsAttachmentOrKit          BIT = 0,
    @IsActive                   BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    -- Validación métrica y de tarifas: THROW 50001
    IF (@OperatingWeightKg <= 0 
        OR @LengthMeters <= 0 
        OR @WidthMeters <= 0 
        OR @HeightMeters <= 0 
        OR @FuelTankCapacityLiters < 0 
        OR @MaxLoadCapacityKg < 0 
        OR @DailyRentalRate <= 0 
        OR @HourlyRentalRate <= 0 
        OR @SecurityDepositAmount < 0 
        OR (@MaxDiggingDepthMeters IS NOT NULL AND @MaxDiggingDepthMeters < 0)
        OR @MaintenanceIntervalHours <= 0)
    BEGIN
        THROW 50001, N'Error 50001: Especificaciones métricas o tarifas inválidas. Dimensiones físicas, peso operativo y tarifas base deben ser estrictamente positivas.', 1;
    END

    -- Validación de código único en otro modelo: THROW 50002
    IF EXISTS (
        SELECT 1 
        FROM dbo.MachineryModels 
        WHERE ModelCode = @ModelCode 
          AND (@ModelId IS NULL OR ModelId <> @ModelId)
    )
    BEGIN
        THROW 50002, N'Error 50002: El código de modelo ya se encuentra registrado para otro modelo de maquinaria.', 1;
    END

    -- Validación de existencia de Categoría y Marca
    IF NOT EXISTS (SELECT 1 FROM dbo.MachineryCategories WHERE CategoryId = @CategoryId)
    BEGIN
        THROW 50004, N'Error 50004: La categoría de maquinaria especificada no existe.', 1;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.Brands WHERE BrandId = @BrandId)
    BEGIN
        THROW 50005, N'Error 50005: La marca especificada no existe.', 1;
    END

    -- Validación de dominio de Fuente de Energía
    IF @PowerSource NOT IN ('Diesel', 'Electric', 'Gasoline', 'Hybrid', 'Manual/Hydraulic')
    BEGIN
        THROW 50006, N'Error 50006: Fuente de energía no válida. Debe ser Diesel, Electric, Gasoline, Hybrid o Manual/Hydraulic.', 1;
    END

    -- Ejecución de INSERT o UPDATE
    IF (@ModelId IS NULL OR @ModelId <= 0 OR NOT EXISTS (SELECT 1 FROM dbo.MachineryModels WHERE ModelId = @ModelId))
    BEGIN
        INSERT INTO dbo.MachineryModels (
            ModelCode,
            ModelName,
            CategoryId,
            BrandId,
            PowerSource,
            OperatingWeightKg,
            LengthMeters,
            WidthMeters,
            HeightMeters,
            FuelTankCapacityLiters,
            MaxLoadCapacityKg,
            MaxDiggingDepthMeters,
            DailyRentalRate,
            HourlyRentalRate,
            SecurityDepositAmount,
            MaintenanceIntervalHours,
            IsAttachmentOrKit,
            IsActive,
            CreatedAt
        )
        VALUES (
            @ModelCode,
            @ModelName,
            @CategoryId,
            @BrandId,
            @PowerSource,
            @OperatingWeightKg,
            @LengthMeters,
            @WidthMeters,
            @HeightMeters,
            @FuelTankCapacityLiters,
            @MaxLoadCapacityKg,
            @MaxDiggingDepthMeters,
            @DailyRentalRate,
            @HourlyRentalRate,
            @SecurityDepositAmount,
            @MaintenanceIntervalHours,
            @IsAttachmentOrKit,
            @IsActive,
            SYSDATETIME()
        );

        SET @ModelId = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE dbo.MachineryModels
        SET ModelCode                = @ModelCode,
            ModelName                = @ModelName,
            CategoryId               = @CategoryId,
            BrandId                  = @BrandId,
            PowerSource              = @PowerSource,
            OperatingWeightKg        = @OperatingWeightKg,
            LengthMeters             = @LengthMeters,
            WidthMeters              = @WidthMeters,
            HeightMeters             = @HeightMeters,
            FuelTankCapacityLiters   = @FuelTankCapacityLiters,
            MaxLoadCapacityKg        = @MaxLoadCapacityKg,
            MaxDiggingDepthMeters    = @MaxDiggingDepthMeters,
            DailyRentalRate          = @DailyRentalRate,
            HourlyRentalRate         = @HourlyRentalRate,
            SecurityDepositAmount    = @SecurityDepositAmount,
            MaintenanceIntervalHours = @MaintenanceIntervalHours,
            IsAttachmentOrKit        = @IsAttachmentOrKit,
            IsActive                 = @IsActive
        WHERE ModelId = @ModelId;
    END

    SELECT @ModelId AS ModelId;
END;
GO
PRINT N'[SP 1/10] dbo.usp_MachineryModelUpsert compilado.';
GO

-- ============================================================================
-- SP 2: dbo.usp_CustomerUpsert
-- Alta y edición de clientes con validaciones de unicidad, crédito y descuentos.
-- ============================================================================
CREATE OR ALTER PROCEDURE dbo.usp_CustomerUpsert
    @CustomerId                 INT = NULL,
    @CustomerCode               VARCHAR(20),
    @CustomerType               VARCHAR(15),
    @LegalName                  NVARCHAR(150),
    @TaxId                      VARCHAR(20),
    @ContactName                NVARCHAR(100),
    @Email                      VARCHAR(120),
    @Phone                      VARCHAR(20),
    @AddressLine                NVARCHAR(200),
    @CreditLimit                DECIMAL(18,2) = 50000.00,
    @DiscountPercentage         DECIMAL(5,2) = 0.00,
    @PreferredPaymentMethodId   INT,
    @RegisteredBranchId         INT,
    @HasInsurancePolicyVerified BIT = 0,
    @IsActive                   BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    -- Validación compuesta: THROW 50003
    IF (@CustomerType NOT IN ('Individual', 'Company')
        OR @CreditLimit < 0
        OR @DiscountPercentage < 0.00 
        OR @DiscountPercentage > 30.00
        OR EXISTS (
            SELECT 1 
            FROM dbo.Customers 
            WHERE (@CustomerId IS NULL OR CustomerId <> @CustomerId)
              AND (CustomerCode = @CustomerCode OR TaxId = @TaxId OR Email = @Email)
        ))
    BEGIN
        THROW 50003, N'Error 50003: Datos de cliente inválidos o duplicados. Verifique que RFC, correo o código no existan en otro cliente, que el tipo sea Individual o Company, el crédito sea positivo y el descuento esté entre 0.00 y 30.00%.', 1;
    END

    -- Validación de llaves foráneas
    IF NOT EXISTS (SELECT 1 FROM dbo.Branches WHERE BranchId = @RegisteredBranchId)
    BEGIN
        THROW 50007, N'Error 50007: La sucursal registrada especificada no existe.', 1;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.PaymentMethods WHERE PaymentMethodId = @PreferredPaymentMethodId)
    BEGIN
        THROW 50008, N'Error 50008: El método de pago preferido especificado no existe.', 1;
    END

    -- Ejecución de INSERT o UPDATE
    IF (@CustomerId IS NULL OR @CustomerId <= 0 OR NOT EXISTS (SELECT 1 FROM dbo.Customers WHERE CustomerId = @CustomerId))
    BEGIN
        INSERT INTO dbo.Customers (
            CustomerCode,
            CustomerType,
            LegalName,
            TaxId,
            ContactName,
            Email,
            Phone,
            AddressLine,
            CreditLimit,
            DiscountPercentage,
            PreferredPaymentMethodId,
            RegisteredBranchId,
            HasInsurancePolicyVerified,
            IsActive,
            CreatedAt
        )
        VALUES (
            @CustomerCode,
            @CustomerType,
            @LegalName,
            @TaxId,
            @ContactName,
            @Email,
            @Phone,
            @AddressLine,
            @CreditLimit,
            @DiscountPercentage,
            @PreferredPaymentMethodId,
            @RegisteredBranchId,
            @HasInsurancePolicyVerified,
            @IsActive,
            SYSDATETIME()
        );

        SET @CustomerId = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE dbo.Customers
        SET CustomerCode               = @CustomerCode,
            CustomerType               = @CustomerType,
            LegalName                  = @LegalName,
            TaxId                      = @TaxId,
            ContactName                = @ContactName,
            Email                      = @Email,
            Phone                      = @Phone,
            AddressLine                = @AddressLine,
            CreditLimit                = @CreditLimit,
            DiscountPercentage         = @DiscountPercentage,
            PreferredPaymentMethodId   = @PreferredPaymentMethodId,
            RegisteredBranchId         = @RegisteredBranchId,
            HasInsurancePolicyVerified = @HasInsurancePolicyVerified,
            IsActive                   = @IsActive
        WHERE CustomerId = @CustomerId;
    END

    SELECT @CustomerId AS CustomerId;
END;
GO
PRINT N'[SP 2/10] dbo.usp_CustomerUpsert compilado.';
GO

-- ============================================================================
-- SP 3: dbo.usp_MachineryUnitsSearch
-- Búsqueda y filtrado multicriterio de unidades de maquinaria e inventario físico.
-- ============================================================================
CREATE OR ALTER PROCEDURE dbo.usp_MachineryUnitsSearch
    @BranchId       INT = NULL,
    @CategoryId     INT = NULL,
    @UnitStatusId   INT = NULL,
    @MinWeightKg    DECIMAL(10,2) = NULL,
    @MaxDailyRate   DECIMAL(18,2) = NULL,
    @SearchText     NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;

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
        m.PowerSource,
        m.OperatingWeightKg,
        m.LengthMeters,
        m.WidthMeters,
        m.HeightMeters,
        m.MaxLoadCapacityKg,
        m.MaxDiggingDepthMeters,
        m.DailyRentalRate,
        m.HourlyRentalRate,
        m.SecurityDepositAmount,
        m.MaintenanceIntervalHours,
        u.CurrentHourMeter,
        u.LastMaintenanceHourMeter,
        u.CurrentOdometerKm,
        u.CurrentFuelLevelLiters,
        m.FuelTankCapacityLiters,
        u.ManufactureYear,
        u.AcquisitionDate,
        u.AcquisitionCost,
        u.CurrentBranchId,
        br.BranchId,
        br.BranchCode,
        br.BranchName,
        s.UnitStatusId,
        s.StatusCode,
        s.StatusName,
        s.IsRentable,
        s.RequiresMaintenanceOrder,
        s.DisplayColorHex,
        u.GpsTrackerId,
        u.IsActive
    FROM dbo.MachineryUnits u
    INNER JOIN dbo.MachineryModels m ON u.ModelId = m.ModelId
    INNER JOIN dbo.MachineryCategories c ON m.CategoryId = c.CategoryId
    INNER JOIN dbo.Brands b ON m.BrandId = b.BrandId
    INNER JOIN dbo.Branches br ON u.CurrentBranchId = br.BranchId
    INNER JOIN dbo.UnitStatuses s ON u.UnitStatusId = s.UnitStatusId
    WHERE (@BranchId IS NULL OR u.CurrentBranchId = @BranchId)
      AND (@CategoryId IS NULL OR m.CategoryId = @CategoryId)
      AND (@UnitStatusId IS NULL OR u.UnitStatusId = @UnitStatusId)
      AND (@MinWeightKg IS NULL OR m.OperatingWeightKg >= @MinWeightKg)
      AND (@MaxDailyRate IS NULL OR m.DailyRentalRate <= @MaxDailyRate)
      AND (
          @SearchText IS NULL 
          OR u.UnitInternalCode LIKE '%' + @SearchText + '%' 
          OR u.SerialNumber LIKE '%' + @SearchText + '%' 
          OR m.ModelCode LIKE '%' + @SearchText + '%' 
          OR m.ModelName LIKE '%' + @SearchText + '%'
          OR b.BrandName LIKE '%' + @SearchText + '%'
      )
    ORDER BY u.UnitId ASC;
END;
GO
PRINT N'[SP 3/10] dbo.usp_MachineryUnitsSearch compilado.';
GO

-- ============================================================================
-- SP 4: dbo.usp_RentalContractCreate (Transacción 1)
-- Apertura de contrato de renta maestro-detalle con validación de crédito y bloqueo.
-- ============================================================================
CREATE OR ALTER PROCEDURE dbo.usp_RentalContractCreate
    @ContractFolio              VARCHAR(25),
    @CustomerId                 INT,
    @BranchId                   INT,
    @EmployeeId                 INT,
    @PaymentMethodId            INT,
    @ScheduledStartDate         DATE,
    @ScheduledEndDate           DATE,
    @DeliveryAddress            NVARCHAR(350),
    @DeliveryDistanceKm         DECIMAL(8,2) = 0.00,
    @UnitId                     INT,
    @ApprovedBySupervisorId     INT = NULL,
    @Notes                      NVARCHAR(300) = NULL,
    @NewContractId              INT = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- 1. Validación de folio duplicado: THROW 50014
    IF EXISTS (SELECT 1 FROM dbo.RentalContractHeaders WHERE ContractFolio = @ContractFolio)
    BEGIN
        THROW 50014, N'Error 50014: El folio de contrato ya se encuentra registrado en el sistema.', 1;
    END

    -- 2. Validación de cliente existente y activo: THROW 50010
    IF NOT EXISTS (SELECT 1 FROM dbo.Customers WHERE CustomerId = @CustomerId AND IsActive = 1)
    BEGIN
        THROW 50010, N'Error 50010: El cliente especificado no existe o se encuentra inactivo.', 1;
    END

    -- 3. Validación lógica de fechas: THROW 50011
    IF (@ScheduledEndDate < @ScheduledStartDate)
    BEGIN
        THROW 50011, N'Error 50011: La fecha programada de fin no puede ser anterior a la fecha de inicio.', 1;
    END

    -- 4. Validación de elegibilidad de la unidad: THROW 50012
    -- Unidad activa, con StatusCode = 'AVAILABLE' (IsRentable = 1), sin orden de mantenimiento abierta
    -- y sin traslape en contratos vigentes (Draft, Active, Overdue) con IsReturned = 0.
    IF NOT EXISTS (
        SELECT 1 
        FROM dbo.MachineryUnits u
        INNER JOIN dbo.UnitStatuses s ON u.UnitStatusId = s.UnitStatusId
        WHERE u.UnitId = @UnitId
          AND u.IsActive = 1
          AND s.StatusCode = 'AVAILABLE'
          AND s.IsRentable = 1
          AND NOT EXISTS (
              SELECT 1 
              FROM dbo.MaintenanceOrderHeaders moh
              WHERE moh.UnitId = u.UnitId
                AND moh.OrderStatus IN ('Open', 'InProgress')
          )
          AND NOT EXISTS (
              SELECT 1 
              FROM dbo.RentalContractDetails rcd
              INNER JOIN dbo.RentalContractHeaders rch ON rcd.ContractId = rch.ContractId
              WHERE rcd.UnitId = u.UnitId
                AND rcd.IsReturned = 0
                AND rch.ContractStatus IN ('Draft', 'Active', 'Overdue')
                AND rch.ScheduledStartDate <= @ScheduledEndDate
                AND rch.ScheduledEndDate >= @ScheduledStartDate
          )
    )
    BEGIN
        THROW 50012, N'Error 50012: La unidad de maquinaria no existe, no está activa, no se encuentra disponible en patio, tiene orden de mantenimiento abierta o presenta traslape de fechas en otro contrato.', 1;
    END

    -- 5. Lectura de parámetros del sistema desde SystemConfigurations
    DECLARE @TaxRatePct DECIMAL(5,2) = 16.00;
    DECLARE @IncludedHoursPerDay DECIMAL(6,2) = 8.00;
    DECLARE @TransportCostPerKm DECIMAL(18,2) = 45.00;

    SELECT @TaxRatePct = CAST(ConfigValue AS DECIMAL(5,2))
    FROM dbo.SystemConfigurations
    WHERE ConfigKey = 'TAX_RATE_PCT';

    SELECT @IncludedHoursPerDay = CAST(ConfigValue AS DECIMAL(6,2))
    FROM dbo.SystemConfigurations
    WHERE ConfigKey = 'DEFAULT_INCLUDED_HOURS_PER_DAY';

    SELECT @TransportCostPerKm = CAST(ConfigValue AS DECIMAL(18,2))
    FROM dbo.SystemConfigurations
    WHERE ConfigKey = 'TRANSPORT_COST_PER_KM';

    -- 6. Obtención de datos del modelo, unidad y cliente
    DECLARE @DailyRentalRate DECIMAL(18,2);
    DECLARE @HourlyRentalRate DECIMAL(18,2);
    DECLARE @SecurityDepositAmount DECIMAL(18,2);
    DECLARE @FuelTankCapacityLiters DECIMAL(8,2);
    DECLARE @CurrentHourMeter DECIMAL(10,2);

    SELECT 
        @DailyRentalRate = m.DailyRentalRate,
        @HourlyRentalRate = m.HourlyRentalRate,
        @SecurityDepositAmount = m.SecurityDepositAmount,
        @FuelTankCapacityLiters = m.FuelTankCapacityLiters,
        @CurrentHourMeter = u.CurrentHourMeter
    FROM dbo.MachineryUnits u
    INNER JOIN dbo.MachineryModels m ON u.ModelId = m.ModelId
    WHERE u.UnitId = @UnitId;

    DECLARE @CustomerDiscountPct DECIMAL(5,2) = 0.00;
    SELECT @CustomerDiscountPct = DiscountPercentage
    FROM dbo.Customers
    WHERE CustomerId = @CustomerId;

    -- 7. Cálculos financieros y métricos
    DECLARE @RentalDays INT;
    SET @RentalDays = DATEDIFF(DAY, @ScheduledStartDate, @ScheduledEndDate);
    IF @RentalDays <= 0 SET @RentalDays = 1;

    DECLARE @LineDepositAmount DECIMAL(18,2) = @SecurityDepositAmount;
    DECLARE @LineSubtotal DECIMAL(18,2) = ROUND(@RentalDays * @DailyRentalRate, 2);
    DECLARE @TransportFee DECIMAL(18,2) = ROUND(@DeliveryDistanceKm * @TransportCostPerKm, 2);
    DECLARE @DiscountAmount DECIMAL(18,2) = ROUND(@LineSubtotal * (@CustomerDiscountPct / 100.0), 2);
    DECLARE @TaxAmount DECIMAL(18,2) = ROUND((@LineSubtotal - @DiscountAmount + @TransportFee) * (@TaxRatePct / 100.0), 2);
    DECLARE @DepositAmount DECIMAL(18,2) = @LineDepositAmount;
    DECLARE @SubtotalAmount DECIMAL(18,2) = @LineSubtotal;
    DECLARE @TotalAmount DECIMAL(18,2) = (@LineSubtotal - @DiscountAmount + @TransportFee + @TaxAmount);

    -- 8. Validación de crédito disponible del cliente: THROW 50013
    DECLARE @AvailableCredit DECIMAL(18,2);
    SET @AvailableCredit = dbo.ufn_CalculateCustomerAvailableCredit(@CustomerId);

    IF (@TotalAmount > @AvailableCredit)
    BEGIN
        THROW 50013, N'Error 50013: El importe total del contrato excede el límite de crédito disponible del cliente.', 1;
    END

    -- 9. Ejecución atómica de la transacción
    DECLARE @RentedStatusId INT;
    SELECT @RentedStatusId = UnitStatusId FROM dbo.UnitStatuses WHERE StatusCode = 'RENTED';

    BEGIN TRANSACTION;
    BEGIN TRY
        -- Insertar encabezado de contrato
        INSERT INTO dbo.RentalContractHeaders (
            ContractFolio,
            CustomerId,
            BranchId,
            EmployeeId,
            PaymentMethodId,
            ContractDate,
            ScheduledStartDate,
            ScheduledEndDate,
            ActualClosedDate,
            DeliveryAddress,
            DeliveryDistanceKm,
            TransportFee,
            DepositAmount,
            SubtotalAmount,
            DiscountAmount,
            TaxAmount,
            AdditionalChargesAmount,
            TotalAmount,
            ContractStatus,
            CancellationReason,
            Notes,
            ApprovedBySupervisorId
        )
        VALUES (
            @ContractFolio,
            @CustomerId,
            @BranchId,
            @EmployeeId,
            @PaymentMethodId,
            SYSDATETIME(),
            @ScheduledStartDate,
            @ScheduledEndDate,
            NULL,
            @DeliveryAddress,
            @DeliveryDistanceKm,
            @TransportFee,
            @DepositAmount,
            @SubtotalAmount,
            @DiscountAmount,
            @TaxAmount,
            0.00,
            @TotalAmount,
            'Active',
            NULL,
            @Notes,
            @ApprovedBySupervisorId
        );

        SET @NewContractId = SCOPE_IDENTITY();

        -- Insertar detalle de la unidad rentada
        INSERT INTO dbo.RentalContractDetails (
            ContractId,
            UnitId,
            RentalDays,
            AppliedDailyRate,
            IncludedHoursPerDay,
            StartHourMeter,
            EndHourMeter,
            DispatchedFuelLiters,
            LineDepositAmount,
            LineSubtotal,
            IsReturned
        )
        VALUES (
            @NewContractId,
            @UnitId,
            @RentalDays,
            @DailyRentalRate,
            @IncludedHoursPerDay,
            @CurrentHourMeter,
            NULL,
            @FuelTankCapacityLiters,
            @LineDepositAmount,
            @LineSubtotal,
            0
        );

        -- Cambiar estado de la unidad a RENTED
        UPDATE dbo.MachineryUnits
        SET UnitStatusId = @RentedStatusId
        WHERE UnitId = @UnitId;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;

    SELECT @NewContractId AS ContractId, @TotalAmount AS TotalAmount;
END;
GO
PRINT N'[SP 4/10] dbo.usp_RentalContractCreate compilado.';
GO

-- ============================================================================
-- SP 5: dbo.usp_RentalContractAddUnitDetail (Transacción Auxiliar Maestro-Detalle)
-- Adición de unidad suplementaria a un contrato existente con recálculo de importes.
-- ============================================================================
CREATE OR ALTER PROCEDURE dbo.usp_RentalContractAddUnitDetail
    @ContractId INT,
    @UnitId     INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- 1. Validar que el contrato exista y esté en Draft o Active
    IF NOT EXISTS (
        SELECT 1 
        FROM dbo.RentalContractHeaders 
        WHERE ContractId = @ContractId 
          AND ContractStatus IN ('Draft', 'Active')
    )
    BEGIN
        THROW 50015, N'Error 50015: El contrato no existe o no se encuentra en estado borrador o activo para admitir unidades adicionales.', 1;
    END

    -- 2. Leer parámetros del contrato
    DECLARE @CustomerId INT;
    DECLARE @ScheduledStartDate DATE;
    DECLARE @ScheduledEndDate DATE;

    SELECT 
        @CustomerId = CustomerId,
        @ScheduledStartDate = ScheduledStartDate,
        @ScheduledEndDate = ScheduledEndDate
    FROM dbo.RentalContractHeaders
    WHERE ContractId = @ContractId;

    -- 3. Validar elegibilidad de la unidad a agregar: THROW 50012
    IF NOT EXISTS (
        SELECT 1 
        FROM dbo.MachineryUnits u
        INNER JOIN dbo.UnitStatuses s ON u.UnitStatusId = s.UnitStatusId
        WHERE u.UnitId = @UnitId
          AND u.IsActive = 1
          AND s.StatusCode = 'AVAILABLE'
          AND s.IsRentable = 1
          AND NOT EXISTS (
              SELECT 1 
              FROM dbo.MaintenanceOrderHeaders moh
              WHERE moh.UnitId = u.UnitId
                AND moh.OrderStatus IN ('Open', 'InProgress')
          )
          AND NOT EXISTS (
              SELECT 1 
              FROM dbo.RentalContractDetails rcd
              INNER JOIN dbo.RentalContractHeaders rch ON rcd.ContractId = rch.ContractId
              WHERE rcd.UnitId = u.UnitId
                AND rcd.IsReturned = 0
                AND rch.ContractStatus IN ('Draft', 'Active', 'Overdue')
                AND rch.ScheduledStartDate <= @ScheduledEndDate
                AND rch.ScheduledEndDate >= @ScheduledStartDate
          )
    )
    BEGIN
        THROW 50012, N'Error 50012: La unidad suplementaria no está disponible en patio, no está activa, tiene orden de mantenimiento abierta o presenta traslape de fechas.', 1;
    END

    -- 4. Leer configuraciones del sistema
    DECLARE @TaxRatePct DECIMAL(5,2) = 16.00;
    DECLARE @IncludedHoursPerDay DECIMAL(6,2) = 8.00;

    SELECT @TaxRatePct = CAST(ConfigValue AS DECIMAL(5,2))
    FROM dbo.SystemConfigurations
    WHERE ConfigKey = 'TAX_RATE_PCT';

    SELECT @IncludedHoursPerDay = CAST(ConfigValue AS DECIMAL(6,2))
    FROM dbo.SystemConfigurations
    WHERE ConfigKey = 'DEFAULT_INCLUDED_HOURS_PER_DAY';

    -- 5. Leer especificaciones de la nueva unidad y descuento del cliente
    DECLARE @DailyRentalRate DECIMAL(18,2);
    DECLARE @SecurityDepositAmount DECIMAL(18,2);
    DECLARE @FuelTankCapacityLiters DECIMAL(8,2);
    DECLARE @CurrentHourMeter DECIMAL(10,2);

    SELECT 
        @DailyRentalRate = m.DailyRentalRate,
        @SecurityDepositAmount = m.SecurityDepositAmount,
        @FuelTankCapacityLiters = m.FuelTankCapacityLiters,
        @CurrentHourMeter = u.CurrentHourMeter
    FROM dbo.MachineryUnits u
    INNER JOIN dbo.MachineryModels m ON u.ModelId = m.ModelId
    WHERE u.UnitId = @UnitId;

    DECLARE @CustomerDiscountPct DECIMAL(5,2) = 0.00;
    SELECT @CustomerDiscountPct = DiscountPercentage
    FROM dbo.Customers
    WHERE CustomerId = @CustomerId;

    -- 6. Calcular importes de la nueva línea
    DECLARE @RentalDays INT;
    SET @RentalDays = DATEDIFF(DAY, @ScheduledStartDate, @ScheduledEndDate);
    IF @RentalDays <= 0 SET @RentalDays = 1;

    DECLARE @LineDepositAmount DECIMAL(18,2) = @SecurityDepositAmount;
    DECLARE @LineSubtotal DECIMAL(18,2) = ROUND(@RentalDays * @DailyRentalRate, 2);
    DECLARE @AdditionalDiscount DECIMAL(18,2) = ROUND(@LineSubtotal * (@CustomerDiscountPct / 100.0), 2);
    DECLARE @AdditionalTax DECIMAL(18,2) = ROUND((@LineSubtotal - @AdditionalDiscount) * (@TaxRatePct / 100.0), 2);
    DECLARE @AdditionalTotal DECIMAL(18,2) = (@LineSubtotal - @AdditionalDiscount + @AdditionalTax);

    -- 7. Validar crédito remanente del cliente: THROW 50013
    DECLARE @AvailableCredit DECIMAL(18,2);
    SET @AvailableCredit = dbo.ufn_CalculateCustomerAvailableCredit(@CustomerId);

    IF (@AdditionalTotal > @AvailableCredit)
    BEGIN
        THROW 50013, N'Error 50013: El cliente no cuenta con crédito disponible suficiente para agregar esta unidad suplementaria al contrato.', 1;
    END

    -- 8. Ejecución de la transacción
    DECLARE @RentedStatusId INT;
    SELECT @RentedStatusId = UnitStatusId FROM dbo.UnitStatuses WHERE StatusCode = 'RENTED';
    DECLARE @NewDetailId INT;

    BEGIN TRANSACTION;
    BEGIN TRY
        INSERT INTO dbo.RentalContractDetails (
            ContractId,
            UnitId,
            RentalDays,
            AppliedDailyRate,
            IncludedHoursPerDay,
            StartHourMeter,
            EndHourMeter,
            DispatchedFuelLiters,
            LineDepositAmount,
            LineSubtotal,
            IsReturned
        )
        VALUES (
            @ContractId,
            @UnitId,
            @RentalDays,
            @DailyRentalRate,
            @IncludedHoursPerDay,
            @CurrentHourMeter,
            NULL,
            @FuelTankCapacityLiters,
            @LineDepositAmount,
            @LineSubtotal,
            0
        );

        SET @NewDetailId = SCOPE_IDENTITY();

        -- Actualizar acumuladores del encabezado
        UPDATE dbo.RentalContractHeaders
        SET DepositAmount   = DepositAmount + @LineDepositAmount,
            SubtotalAmount  = SubtotalAmount + @LineSubtotal,
            DiscountAmount  = DiscountAmount + @AdditionalDiscount,
            TaxAmount       = TaxAmount + @AdditionalTax,
            TotalAmount     = TotalAmount + @AdditionalTotal
        WHERE ContractId = @ContractId;

        -- Actualizar estatus de la unidad
        UPDATE dbo.MachineryUnits
        SET UnitStatusId = @RentedStatusId
        WHERE UnitId = @UnitId;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;

    SELECT @NewDetailId AS ContractDetailId, @ContractId AS ContractId, @AdditionalTotal AS AdditionalTotalAmount;
END;
GO
PRINT N'[SP 5/10] dbo.usp_RentalContractAddUnitDetail compilado.';
GO

-- ============================================================================
-- SP 6: dbo.usp_ReturnInspectionProcess (Transacción 2)
-- Inspección de retorno, cálculo de horas extra, combustible, recargos y daños.
-- ============================================================================
CREATE OR ALTER PROCEDURE dbo.usp_ReturnInspectionProcess
    @InspectionFolio            VARCHAR(25),
    @ContractId                 INT,
    @UnitId                     INT,
    @InspectorEmployeeId        INT,
    @SeverityLevelId            INT,
    @ReturnedHourMeter          DECIMAL(10,2),
    @ReturnedFuelLiters         DECIMAL(8,2),
    @ReturnedOdometerKm         DECIMAL(10,2),
    @DamageDescription          NVARCHAR(250) = NULL,
    @EstimatedRepairCost        DECIMAL(18,2) = 0.00,
    @SendToMaintenance          BIT = 0,
    @InspectorComments          NVARCHAR(300) = NULL,
    @NewInspectionId            INT = NULL OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- 1. Unicidad del folio de inspección: THROW 50022
    IF EXISTS (SELECT 1 FROM dbo.ReturnInspectionHeaders WHERE InspectionFolio = @InspectionFolio)
    BEGIN
        THROW 50022, N'Error 50022: El folio de inspección de retorno ya se encuentra registrado.', 1;
    END

    -- 2. Validación de contrato y detalle vigente no devuelto: THROW 50020
    IF NOT EXISTS (
        SELECT 1 
        FROM dbo.RentalContractHeaders h
        INNER JOIN dbo.RentalContractDetails d ON h.ContractId = d.ContractId
        WHERE h.ContractId = @ContractId
          AND h.ContractStatus IN ('Active', 'Overdue')
          AND d.UnitId = @UnitId
          AND d.IsReturned = 0
    )
    BEGIN
        THROW 50020, N'Error 50020: El contrato no se encuentra activo/vencido o la unidad especificada no pertenece al contrato o ya fue devuelta previamente.', 1;
    END

    -- 3. Validar existencia del inspector y nivel de severidad
    IF NOT EXISTS (SELECT 1 FROM dbo.Employees WHERE EmployeeId = @InspectorEmployeeId AND IsActive = 1)
    BEGIN
        THROW 50023, N'Error 50023: El empleado inspector especificado no existe o se encuentra inactivo.', 1;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.DamageSeverityLevels WHERE SeverityLevelId = @SeverityLevelId AND IsActive = 1)
    BEGIN
        THROW 50024, N'Error 50024: El nivel de severidad de daño especificado no existe o está inactivo.', 1;
    END

    -- 4. Obtener datos de la línea de contrato y de la unidad
    DECLARE @StartHourMeter DECIMAL(10,2);
    DECLARE @DispatchedFuelLiters DECIMAL(8,2);
    DECLARE @RentalDays INT;
    DECLARE @AppliedDailyRate DECIMAL(18,2);
    DECLARE @IncludedHoursPerDay DECIMAL(6,2);
    DECLARE @LineDepositAmount DECIMAL(18,2);
    DECLARE @CurrentOdometerKm DECIMAL(10,2);
    DECLARE @HourlyRentalRate DECIMAL(18,2);
    DECLARE @ScheduledEndDate DATE;
    DECLARE @BranchId INT;

    SELECT 
        @StartHourMeter = d.StartHourMeter,
        @DispatchedFuelLiters = d.DispatchedFuelLiters,
        @RentalDays = d.RentalDays,
        @AppliedDailyRate = d.AppliedDailyRate,
        @IncludedHoursPerDay = d.IncludedHoursPerDay,
        @LineDepositAmount = d.LineDepositAmount,
        @CurrentOdometerKm = u.CurrentOdometerKm,
        @HourlyRentalRate = m.HourlyRentalRate,
        @ScheduledEndDate = h.ScheduledEndDate,
        @BranchId = h.BranchId
    FROM dbo.RentalContractHeaders h
    INNER JOIN dbo.RentalContractDetails d ON h.ContractId = d.ContractId
    INNER JOIN dbo.MachineryUnits u ON d.UnitId = u.UnitId
    INNER JOIN dbo.MachineryModels m ON u.ModelId = m.ModelId
    WHERE h.ContractId = @ContractId
      AND d.UnitId = @UnitId
      AND d.IsReturned = 0;

    -- 5. Validación de progresión monotónica métrica: THROW 50021
    IF (@ReturnedHourMeter < @StartHourMeter 
        OR @ReturnedOdometerKm < @CurrentOdometerKm 
        OR @ReturnedFuelLiters < 0)
    BEGIN
        THROW 50021, N'Error 50021: Métricas de retorno inválidas. El horómetro u odómetro de retorno no pueden ser inferiores a los registrados al inicio/actuales, o el combustible devuelto es negativo.', 1;
    END

    -- 6. Cálculo de Horas de Uso y Exceso
    DECLARE @HoursUsed DECIMAL(10,2) = @ReturnedHourMeter - @StartHourMeter;
    DECLARE @AllowedHours DECIMAL(10,2) = @RentalDays * @IncludedHoursPerDay;
    DECLARE @ExcessHours DECIMAL(10,2) = CASE WHEN @HoursUsed > @AllowedHours THEN @HoursUsed - @AllowedHours ELSE 0.00 END;
    DECLARE @ExcessHoursCharge DECIMAL(18,2) = ROUND(@ExcessHours * @HourlyRentalRate, 2);

    -- 7. Cálculo de Faltante de Combustible
    DECLARE @FuelDeficitLiters DECIMAL(8,2) = CASE WHEN @DispatchedFuelLiters > @ReturnedFuelLiters THEN @DispatchedFuelLiters - @ReturnedFuelLiters ELSE 0.00 END;
    DECLARE @DieselPricePerLiter DECIMAL(18,2) = 26.50;

    SELECT @DieselPricePerLiter = CAST(ConfigValue AS DECIMAL(18,2))
    FROM dbo.SystemConfigurations
    WHERE ConfigKey = 'DIESEL_REFILL_PRICE_PER_LITER';

    DECLARE @FuelRefillChargeAmount DECIMAL(18,2) = ROUND(@FuelDeficitLiters * @DieselPricePerLiter, 2);

    -- 8. Cálculo de Recargo por Retorno Tardío (Días de mora)
    DECLARE @LateReturnDays INT = 0;
    IF (CAST(SYSDATETIME() AS DATE) > @ScheduledEndDate)
    BEGIN
        SET @LateReturnDays = DATEDIFF(DAY, @ScheduledEndDate, CAST(SYSDATETIME() AS DATE));
    END

    DECLARE @LateSurchargePct DECIMAL(5,2) = 15.00;
    SELECT @LateSurchargePct = CAST(ConfigValue AS DECIMAL(5,2))
    FROM dbo.SystemConfigurations
    WHERE ConfigKey = 'LATE_RETURN_DAILY_SURCHARGE_PCT';

    DECLARE @LateReturnPenaltyAmount DECIMAL(18,2) = ROUND(@LateReturnDays * @AppliedDailyRate * (@LateSurchargePct / 100.0), 2);

    -- 9. Cálculo de Costos de Daños según Catálogo de Severidad
    DECLARE @SeverityCode VARCHAR(20);
    DECLARE @SurchargePercentage DECIMAL(5,2);
    DECLARE @FixedPenaltyFee DECIMAL(18,2);
    DECLARE @RequiresImmediateMaintenance BIT;

    SELECT 
        @SeverityCode = SeverityCode,
        @SurchargePercentage = SurchargePercentage,
        @FixedPenaltyFee = FixedPenaltyFee,
        @RequiresImmediateMaintenance = RequiresImmediateMaintenance
    FROM dbo.DamageSeverityLevels
    WHERE SeverityLevelId = @SeverityLevelId;

    DECLARE @TotalDamageChargeAmount DECIMAL(18,2) = 0.00;
    IF (@SeverityCode <> 'NONE' OR @EstimatedRepairCost > 0)
    BEGIN
        SET @TotalDamageChargeAmount = @FixedPenaltyFee + ROUND(@EstimatedRepairCost * (1.0 + (@SurchargePercentage / 100.0)), 2);
    END

    -- 10. Totales del Detalle y Encabezado de Inspección
    DECLARE @TotalLineExtraCharge DECIMAL(18,2) = @ExcessHoursCharge + @FuelRefillChargeAmount + @TotalDamageChargeAmount;
    DECLARE @TotalExtraChargeAmount DECIMAL(18,2) = @TotalLineExtraCharge + @LateReturnPenaltyAmount;

    DECLARE @DepositRefundedAmount DECIMAL(18,2) = 0.00;
    IF (@LineDepositAmount > @TotalExtraChargeAmount)
    BEGIN
        SET @DepositRefundedAmount = @LineDepositAmount - @TotalExtraChargeAmount;
    END

    -- 11. Determinación de Estado Operativo e Inspección
    DECLARE @RequiresMaint BIT = CASE WHEN @SendToMaintenance = 1 OR @RequiresImmediateMaintenance = 1 THEN 1 ELSE 0 END;
    DECLARE @InspectionResultStatus VARCHAR(25) = CASE 
        WHEN @RequiresMaint = 1 THEN 'RequiresMaintenance'
        WHEN @TotalExtraChargeAmount > 0 THEN 'ApprovedWithCharges'
        ELSE 'ApprovedClean'
    END;

    -- 12. Ejecución atómica de la transacción
    DECLARE @AvailableStatusId INT;
    DECLARE @MaintCorrStatusId INT;
    SELECT @AvailableStatusId = UnitStatusId FROM dbo.UnitStatuses WHERE StatusCode = 'AVAILABLE';
    SELECT @MaintCorrStatusId = UnitStatusId FROM dbo.UnitStatuses WHERE StatusCode = 'MAINT_CORR';

    BEGIN TRANSACTION;
    BEGIN TRY
        -- A. Insertar encabezado de inspección
        INSERT INTO dbo.ReturnInspectionHeaders (
            InspectionFolio,
            ContractId,
            BranchId,
            InspectorEmployeeId,
            InspectionDate,
            LateReturnDays,
            LateReturnPenaltyAmount,
            TotalFuelDeficitLiters,
            FuelRefillChargeAmount,
            TotalDamageChargeAmount,
            TotalExtraChargeAmount,
            DepositRefundedAmount,
            InspectionResultStatus,
            InspectorComments
        )
        VALUES (
            @InspectionFolio,
            @ContractId,
            @BranchId,
            @InspectorEmployeeId,
            SYSDATETIME(),
            @LateReturnDays,
            @LateReturnPenaltyAmount,
            @FuelDeficitLiters,
            @FuelRefillChargeAmount,
            @TotalDamageChargeAmount,
            @TotalExtraChargeAmount,
            @DepositRefundedAmount,
            @InspectionResultStatus,
            @InspectorComments
        );

        SET @NewInspectionId = SCOPE_IDENTITY();

        -- B. Insertar detalle de inspección
        INSERT INTO dbo.ReturnInspectionDetails (
            InspectionId,
            UnitId,
            SeverityLevelId,
            ReturnedHourMeter,
            HoursUsed,
            ExcessHours,
            ExcessHoursCharge,
            ReturnedFuelLiters,
            FuelDeficitLiters,
            ReturnedOdometerKm,
            DamageDescription,
            EstimatedRepairCost,
            TotalLineExtraCharge,
            SendToMaintenance
        )
        VALUES (
            @NewInspectionId,
            @UnitId,
            @SeverityLevelId,
            @ReturnedHourMeter,
            @HoursUsed,
            @ExcessHours,
            @ExcessHoursCharge,
            @ReturnedFuelLiters,
            @FuelDeficitLiters,
            @ReturnedOdometerKm,
            @DamageDescription,
            @EstimatedRepairCost,
            @TotalLineExtraCharge,
            @RequiresMaint
        );

        -- C. Marcar unidad devuelta en el detalle del contrato
        UPDATE dbo.RentalContractDetails
        SET IsReturned   = 1,
            EndHourMeter = @ReturnedHourMeter
        WHERE ContractId = @ContractId
          AND UnitId     = @UnitId
          AND IsReturned = 0;

        -- D. Actualizar métricas físicas y estado de la unidad
        UPDATE dbo.MachineryUnits
        SET CurrentHourMeter       = @ReturnedHourMeter,
            CurrentFuelLevelLiters = @ReturnedFuelLiters,
            CurrentOdometerKm      = @ReturnedOdometerKm,
            UnitStatusId           = CASE WHEN @RequiresMaint = 1 THEN @MaintCorrStatusId ELSE @AvailableStatusId END
        WHERE UnitId = @UnitId;

        -- E. Generar orden de mantenimiento correctivo automática si amerita taller
        IF (@RequiresMaint = 1)
        BEGIN
            DECLARE @MaintenanceTypeId INT;
            SELECT TOP 1 @MaintenanceTypeId = MaintenanceTypeId 
            FROM dbo.MaintenanceTypes 
            WHERE IsPreventive = 0 
            ORDER BY MaintenanceTypeId ASC;

            INSERT INTO dbo.MaintenanceOrderHeaders (
                OrderFolio,
                UnitId,
                MaintenanceTypeId,
                TechnicianEmployeeId,
                SupplierId,
                OriginInspectionId,
                OpenedDate,
                ScheduledCompletionDate,
                ActualCompletionDate,
                HourMeterAtEntry,
                HourMeterAtExit,
                LaborCost,
                PartsCost,
                TotalMaintenanceCost,
                OrderStatus,
                TechnicalDiagnosis
            )
            VALUES (
                CONCAT('OT-AUTO-', @NewInspectionId),
                @UnitId,
                @MaintenanceTypeId,
                @InspectorEmployeeId,
                NULL,
                @NewInspectionId,
                SYSDATETIME(),
                DATEADD(DAY, 3, CAST(SYSDATETIME() AS DATE)),
                NULL,
                @ReturnedHourMeter,
                NULL,
                0.00,
                0.00,
                0.00,
                'Open',
                ISNULL(@DamageDescription, N'Inspección de retorno con daño reportado')
            );
        END

        -- F. Sumar cargos adicionales al contrato
        UPDATE dbo.RentalContractHeaders
        SET AdditionalChargesAmount = AdditionalChargesAmount + @TotalExtraChargeAmount,
            TotalAmount             = TotalAmount + @TotalExtraChargeAmount
        WHERE ContractId = @ContractId;

        -- G. Si todas las unidades fueron devueltas, cerrar el contrato como Completed
        IF NOT EXISTS (
            SELECT 1 
            FROM dbo.RentalContractDetails 
            WHERE ContractId = @ContractId 
              AND IsReturned = 0
        )
        BEGIN
            UPDATE dbo.RentalContractHeaders
            SET ContractStatus   = 'Completed',
                ActualClosedDate = SYSDATETIME()
            WHERE ContractId = @ContractId;
        END

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;

    SELECT 
        @NewInspectionId AS InspectionId,
        @InspectionResultStatus AS InspectionResultStatus,
        @TotalExtraChargeAmount AS TotalExtraChargeAmount,
        @DepositRefundedAmount AS DepositRefundedAmount;
END;
GO
PRINT N'[SP 6/10] dbo.usp_ReturnInspectionProcess compilado.';
GO

-- ============================================================================
-- SP 7: dbo.usp_RentalContractCancel (Transacción 3)
-- Cancelación formal de contratos vigentes sin devoluciones y liberación de unidades.
-- ============================================================================
CREATE OR ALTER PROCEDURE dbo.usp_RentalContractCancel
    @ContractId         INT,
    @EmployeeId         INT,
    @CancellationReason NVARCHAR(250)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- 1. Validar que el contrato exista y esté en Draft o Active: THROW 50030
    IF NOT EXISTS (
        SELECT 1 
        FROM dbo.RentalContractHeaders 
        WHERE ContractId = @ContractId 
          AND ContractStatus IN ('Draft', 'Active')
    )
    BEGIN
        THROW 50030, N'Error 50030: El contrato no existe o no se encuentra en estado cancelable (sólo Borrador o Activo).', 1;
    END

    -- 2. Validar que no tenga devoluciones procesadas ni inspecciones: THROW 50031
    IF EXISTS (
        SELECT 1 
        FROM dbo.RentalContractDetails 
        WHERE ContractId = @ContractId 
          AND IsReturned = 1
    ) 
    OR EXISTS (
        SELECT 1 
        FROM dbo.ReturnInspectionHeaders 
        WHERE ContractId = @ContractId
    )
    BEGIN
        THROW 50031, N'Error 50031: No se puede cancelar el contrato porque ya cuenta con unidades devueltas o inspecciones procesadas.', 1;
    END

    -- 3. Validar empleado solicitante
    IF NOT EXISTS (SELECT 1 FROM dbo.Employees WHERE EmployeeId = @EmployeeId AND IsActive = 1)
    BEGIN
        THROW 50032, N'Error 50032: El empleado especificado para registrar la cancelación no existe o está inactivo.', 1;
    END

    -- 4. Ejecución atómica de la cancelación
    DECLARE @AvailableStatusId INT;
    SELECT @AvailableStatusId = UnitStatusId FROM dbo.UnitStatuses WHERE StatusCode = 'AVAILABLE';

    BEGIN TRANSACTION;
    BEGIN TRY
        -- Actualizar estado del contrato
        UPDATE dbo.RentalContractHeaders
        SET ContractStatus     = 'Cancelled',
            CancellationReason = @CancellationReason,
            ActualClosedDate   = SYSDATETIME()
        WHERE ContractId = @ContractId;

        -- Liberar todas las unidades del contrato a AVAILABLE
        UPDATE u
        SET u.UnitStatusId = @AvailableStatusId
        FROM dbo.MachineryUnits u
        INNER JOIN dbo.RentalContractDetails d ON u.UnitId = d.UnitId
        WHERE d.ContractId = @ContractId;

        -- Registrar en bitácora inmutable de auditoría
        INSERT INTO dbo.AuditLogs (
            EventDateTime,
            SqlLoginName,
            EmployeeId,
            TargetTable,
            OperationType,
            AffectedRecordId,
            OldValues,
            NewValues,
            HostName
        )
        VALUES (
            SYSDATETIME(),
            SUSER_SNAME(),
            @EmployeeId,
            N'RentalContractHeaders',
            'CANCELLATION',
            CAST(@ContractId AS VARCHAR(50)),
            N'ContractStatus=Active',
            CONCAT(N'ContractStatus=Cancelled; Motivo=', @CancellationReason),
            HOST_NAME()
        );

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;

    SELECT @ContractId AS CancelledContractId, N'Cancelled' AS ContractStatus;
END;
GO
PRINT N'[SP 7/10] dbo.usp_RentalContractCancel compilado.';
GO

-- ============================================================================
-- SP 8: dbo.usp_MachineryRateOrDecommissionAdjust (Transacción 4 / Administrativo)
-- Ajuste controlado de tarifas (tope ±25%) o baja técnica definitiva de unidades.
-- ============================================================================
CREATE OR ALTER PROCEDURE dbo.usp_MachineryRateOrDecommissionAdjust
    @EmployeeId             INT,
    @ActionType             VARCHAR(20),
    @ModelId                INT = NULL,
    @NewDailyRentalRate     DECIMAL(18,2) = NULL,
    @NewHourlyRentalRate    DECIMAL(18,2) = NULL,
    @UnitId                 INT = NULL,
    @JustificationReason    NVARCHAR(250)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- 1. Validar que el empleado tenga rol administrativo o de supervisión: THROW 50041
    IF NOT EXISTS (
        SELECT 1 
        FROM dbo.Employees 
        WHERE EmployeeId = @EmployeeId 
          AND IsActive = 1 
          AND SqlRoleName IN ('Role_Admin', 'Role_Supervisor')
    )
    AND NOT EXISTS (
        SELECT 1 
        FROM dbo.UserRoles 
        WHERE EmployeeId = @EmployeeId 
          AND IsActive = 1 
          AND RoleName IN ('Role_Admin', 'Role_Supervisor')
    )
    BEGIN
        THROW 50041, N'Error 50041: El empleado no cuenta con privilegios administrativos o de supervisión para realizar esta acción.', 1;
    END

    -- 2. Validar tipo de acción permitida
    IF @ActionType NOT IN ('RATE_ADJUST', 'DECOMMISSION')
    BEGIN
        THROW 50040, N'Error 50040: Tipo de acción no válida. Debe ser RATE_ADJUST o DECOMMISSION.', 1;
    END

    -- 3. ACCIÓN A: Ajuste de Tarifas de Modelo
    IF (@ActionType = 'RATE_ADJUST')
    BEGIN
        IF (@ModelId IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.MachineryModels WHERE ModelId = @ModelId))
        BEGIN
            THROW 50044, N'Error 50044: Debe especificar un modelo de maquinaria existente para el ajuste de tarifa.', 1;
        END

        IF (@NewDailyRentalRate IS NULL OR @NewDailyRentalRate <= 0)
        BEGIN
            THROW 50045, N'Error 50045: La nueva tarifa diaria de renta debe ser estrictamente positiva.', 1;
        END

        DECLARE @CurrentDailyRate DECIMAL(18,2);
        DECLARE @CurrentHourlyRate DECIMAL(18,2);

        SELECT 
            @CurrentDailyRate = DailyRentalRate,
            @CurrentHourlyRate = HourlyRentalRate
        FROM dbo.MachineryModels
        WHERE ModelId = @ModelId;

        -- Validar tope de ±25% respecto a la tarifa actual: THROW 50042
        DECLARE @MaxAdjPct DECIMAL(5,2) = 25.00;
        SELECT @MaxAdjPct = CAST(ConfigValue AS DECIMAL(5,2))
        FROM dbo.SystemConfigurations
        WHERE ConfigKey = 'MAX_RATE_ADJUSTMENT_PCT';

        DECLARE @DiffPct DECIMAL(10,4);
        SET @DiffPct = ABS((@NewDailyRentalRate - @CurrentDailyRate) / @CurrentDailyRate) * 100.0;

        IF (@DiffPct > @MaxAdjPct)
        BEGIN
            THROW 50042, N'Error 50042: El ajuste de tarifa excede el porcentaje máximo permitido (±25%).', 1;
        END

        BEGIN TRANSACTION;
        BEGIN TRY
            UPDATE dbo.MachineryModels
            SET DailyRentalRate  = @NewDailyRentalRate,
                HourlyRentalRate = ISNULL(@NewHourlyRentalRate, HourlyRentalRate)
            WHERE ModelId = @ModelId;

            INSERT INTO dbo.AuditLogs (
                EventDateTime,
                SqlLoginName,
                EmployeeId,
                TargetTable,
                OperationType,
                AffectedRecordId,
                OldValues,
                NewValues,
                HostName
            )
            VALUES (
                SYSDATETIME(),
                SUSER_SNAME(),
                @EmployeeId,
                N'MachineryModels',
                'ADJUSTMENT',
                CAST(@ModelId AS VARCHAR(50)),
                CONCAT(N'DailyRentalRate=', @CurrentDailyRate, N'; HourlyRentalRate=', @CurrentHourlyRate),
                CONCAT(N'DailyRentalRate=', @NewDailyRentalRate, N'; HourlyRentalRate=', ISNULL(@NewHourlyRentalRate, @CurrentHourlyRate), N'; Justificacion=', @JustificationReason),
                HOST_NAME()
            );

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH;

        SELECT @ModelId AS ModelId, @NewDailyRentalRate AS NewDailyRentalRate, ISNULL(@NewHourlyRentalRate, @CurrentHourlyRate) AS NewHourlyRentalRate;
    END

    -- 4. ACCIÓN B: Baja Técnica Definitiva de Unidad
    ELSE IF (@ActionType = 'DECOMMISSION')
    BEGIN
        IF (@UnitId IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.MachineryUnits WHERE UnitId = @UnitId))
        BEGIN
            THROW 50046, N'Error 50046: Debe especificar una unidad de maquinaria existente para la baja técnica.', 1;
        END

        -- Validar que la unidad no esté en RENTED: THROW 50043
        IF EXISTS (
            SELECT 1 
            FROM dbo.MachineryUnits u
            INNER JOIN dbo.UnitStatuses s ON u.UnitStatusId = s.UnitStatusId
            WHERE u.UnitId = @UnitId
              AND s.StatusCode = 'RENTED'
        )
        BEGIN
            THROW 50043, N'Error 50043: No se puede dar de baja una unidad que se encuentra actualmente en estatus de renta activa.', 1;
        END

        DECLARE @DecomStatusId INT;
        DECLARE @OldStatusId INT;
        SELECT @DecomStatusId = UnitStatusId FROM dbo.UnitStatuses WHERE StatusCode = 'DECOMMISSIONED';
        SELECT @OldStatusId = UnitStatusId FROM dbo.MachineryUnits WHERE UnitId = @UnitId;

        BEGIN TRANSACTION;
        BEGIN TRY
            UPDATE dbo.MachineryUnits
            SET UnitStatusId = @DecomStatusId,
                IsActive     = 0
            WHERE UnitId = @UnitId;

            INSERT INTO dbo.AuditLogs (
                EventDateTime,
                SqlLoginName,
                EmployeeId,
                TargetTable,
                OperationType,
                AffectedRecordId,
                OldValues,
                NewValues,
                HostName
            )
            VALUES (
                SYSDATETIME(),
                SUSER_SNAME(),
                @EmployeeId,
                N'MachineryUnits',
                'ADJUSTMENT',
                CAST(@UnitId AS VARCHAR(50)),
                CONCAT(N'UnitStatusId=', @OldStatusId, N'; IsActive=1'),
                CONCAT(N'UnitStatusId=', @DecomStatusId, N'; IsActive=0; Justificacion=', @JustificationReason),
                HOST_NAME()
            );

            COMMIT TRANSACTION;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0
                ROLLBACK TRANSACTION;
            THROW;
        END CATCH;

        SELECT @UnitId AS DecommissionedUnitId, @DecomStatusId AS NewUnitStatusId;
    END
END;
GO
PRINT N'[SP 8/10] dbo.usp_MachineryRateOrDecommissionAdjust compilado.';
GO

-- ============================================================================
-- SP 9: dbo.usp_ReportRevenueByPeriodAndBranch (Reporte Ejecutivo 1)
-- Ingresos consolidados por renta, flete, recargos e IVA por sucursal y categoría.
-- ============================================================================
CREATE OR ALTER PROCEDURE dbo.usp_ReportRevenueByPeriodAndBranch
    @StartDate  DATE,
    @EndDate    DATE,
    @BranchId   INT = NULL,
    @CategoryId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF (@EndDate < @StartDate)
    BEGIN
        THROW 50050, N'Error 50050: La fecha final debe ser mayor o igual a la fecha inicial del periodo.', 1;
    END

    SELECT 
        b.BranchId,
        b.BranchCode,
        b.BranchName,
        ISNULL(c.CategoryName, N'Consolidado') AS CategoryName,
        COUNT(DISTINCT h.ContractId) AS ContractsCount,
        COUNT(d.ContractDetailId) AS UnitsRentedCount,
        SUM(d.LineSubtotal) AS BaseRentalRevenue,
        ROUND(SUM(h.TransportFee * (d.LineSubtotal / NULLIF(h.SubtotalAmount, 0))), 2) AS TransportRevenue,
        ROUND(SUM(h.AdditionalChargesAmount * (d.LineSubtotal / NULLIF(h.SubtotalAmount, 0))), 2) AS SurchargesRevenue,
        ROUND(SUM(h.TaxAmount * (d.LineSubtotal / NULLIF(h.SubtotalAmount, 0))), 2) AS TaxTotal,
        ROUND(SUM(h.TotalAmount * (d.LineSubtotal / NULLIF(h.SubtotalAmount, 0))), 2) AS GrandTotalRevenue
    FROM dbo.Branches b
    INNER JOIN dbo.RentalContractHeaders h ON b.BranchId = h.BranchId
    INNER JOIN dbo.RentalContractDetails d ON h.ContractId = d.ContractId
    INNER JOIN dbo.MachineryUnits u ON d.UnitId = u.UnitId
    INNER JOIN dbo.MachineryModels m ON u.ModelId = m.ModelId
    INNER JOIN dbo.MachineryCategories c ON m.CategoryId = c.CategoryId
    WHERE CAST(h.ContractDate AS DATE) BETWEEN @StartDate AND @EndDate
      AND h.ContractStatus IN ('Active', 'Completed', 'Overdue')
      AND (@BranchId IS NULL OR b.BranchId = @BranchId)
      AND (@CategoryId IS NULL OR c.CategoryId = @CategoryId)
    GROUP BY 
        b.BranchId,
        b.BranchCode,
        b.BranchName,
        c.CategoryName
    ORDER BY 
        b.BranchName ASC, 
        GrandTotalRevenue DESC;
END;
GO
PRINT N'[SP 9/10] dbo.usp_ReportRevenueByPeriodAndBranch compilado.';
GO

-- ============================================================================
-- SP 10: dbo.usp_ReportMaintenanceAlertsAndBacklog (Reporte Ejecutivo 4)
-- Alertas de mantenimiento preventivo por horómetro y backlog de órdenes de taller.
-- ============================================================================
CREATE OR ALTER PROCEDURE dbo.usp_ReportMaintenanceAlertsAndBacklog
    @BranchId           INT = NULL,
    @IncludeOpenOrders  BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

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
        ROUND(((u.CurrentHourMeter - u.LastMaintenanceHourMeter) / NULLIF(m.MaintenanceIntervalHours, 0)) * 100.0, 2) AS PctIntervalConsumed,
        CASE 
            WHEN (u.CurrentHourMeter - u.LastMaintenanceHourMeter) >= m.MaintenanceIntervalHours THEN N'VENCIDO'
            WHEN ((u.CurrentHourMeter - u.LastMaintenanceHourMeter) / NULLIF(m.MaintenanceIntervalHours, 0)) >= 0.80 THEN N'ALERTA_80_PCT'
            ELSE N'NORMAL'
        END AS PreventiveAlertStatus,
        s.StatusCode AS CurrentUnitStatusCode,
        s.StatusName AS CurrentUnitStatusName,
        moh.MaintenanceOrderId,
        moh.OrderFolio,
        moh.OrderStatus,
        mt.TypeName AS MaintenanceTypeName,
        moh.OpenedDate,
        moh.ScheduledCompletionDate,
        e.FirstName + N' ' + e.LastName AS TechnicianName,
        moh.TechnicalDiagnosis
    FROM dbo.MachineryUnits u
    INNER JOIN dbo.MachineryModels m ON u.ModelId = m.ModelId
    INNER JOIN dbo.MachineryCategories c ON m.CategoryId = c.CategoryId
    INNER JOIN dbo.Brands b ON m.BrandId = b.BrandId
    INNER JOIN dbo.Branches br ON u.CurrentBranchId = br.BranchId
    INNER JOIN dbo.UnitStatuses s ON u.UnitStatusId = s.UnitStatusId
    LEFT JOIN dbo.MaintenanceOrderHeaders moh ON u.UnitId = moh.UnitId AND moh.OrderStatus IN ('Open', 'InProgress')
    LEFT JOIN dbo.MaintenanceTypes mt ON moh.MaintenanceTypeId = mt.MaintenanceTypeId
    LEFT JOIN dbo.Employees e ON moh.TechnicianEmployeeId = e.EmployeeId
    WHERE u.IsActive = 1
      AND (@BranchId IS NULL OR u.CurrentBranchId = @BranchId)
      AND (
          ((u.CurrentHourMeter - u.LastMaintenanceHourMeter) >= (m.MaintenanceIntervalHours * 0.80))
          OR (@IncludeOpenOrders = 1 AND moh.MaintenanceOrderId IS NOT NULL)
      )
    ORDER BY 
        CASE 
            WHEN (u.CurrentHourMeter - u.LastMaintenanceHourMeter) >= m.MaintenanceIntervalHours THEN 1
            WHEN moh.MaintenanceOrderId IS NOT NULL THEN 2
            ELSE 3
        END ASC,
        (u.CurrentHourMeter - u.LastMaintenanceHourMeter) DESC;
END;
GO
PRINT N'[SP 10/10] dbo.usp_ReportMaintenanceAlertsAndBacklog compilado.';
GO

-- ============================================================================
-- MATRIZ DE PERMISOS CONDICIONAL SOBRE STORED PROCEDURES
-- Aplica GRANT y DENY EXECUTE si los roles del sistema ya existen en la base de datos.
-- ============================================================================
IF DATABASE_PRINCIPAL_ID('Role_Operator') IS NOT NULL
BEGIN
    PRINT N'Re-aplicando matriz de permisos EXECUTE sobre Stored Procedures a los roles del sistema...';

    -- 1. Role_Admin: permisos completos de ejecución
    GRANT EXECUTE ON dbo.usp_MachineryModelUpsert TO Role_Admin;
    GRANT EXECUTE ON dbo.usp_CustomerUpsert TO Role_Admin;
    GRANT EXECUTE ON dbo.usp_MachineryUnitsSearch TO Role_Admin;
    GRANT EXECUTE ON dbo.usp_RentalContractCreate TO Role_Admin;
    GRANT EXECUTE ON dbo.usp_RentalContractAddUnitDetail TO Role_Admin;
    GRANT EXECUTE ON dbo.usp_ReturnInspectionProcess TO Role_Admin;
    GRANT EXECUTE ON dbo.usp_RentalContractCancel TO Role_Admin;
    GRANT EXECUTE ON dbo.usp_MachineryRateOrDecommissionAdjust TO Role_Admin;
    GRANT EXECUTE ON dbo.usp_ReportRevenueByPeriodAndBranch TO Role_Admin;
    GRANT EXECUTE ON dbo.usp_ReportMaintenanceAlertsAndBacklog TO Role_Admin;

    -- 2. Role_Supervisor: permisos operativos y administrativos de supervisión
    GRANT EXECUTE ON dbo.usp_MachineryModelUpsert TO Role_Supervisor;
    GRANT EXECUTE ON dbo.usp_CustomerUpsert TO Role_Supervisor;
    GRANT EXECUTE ON dbo.usp_MachineryUnitsSearch TO Role_Supervisor;
    GRANT EXECUTE ON dbo.usp_RentalContractCreate TO Role_Supervisor;
    GRANT EXECUTE ON dbo.usp_RentalContractAddUnitDetail TO Role_Supervisor;
    GRANT EXECUTE ON dbo.usp_ReturnInspectionProcess TO Role_Supervisor;
    GRANT EXECUTE ON dbo.usp_RentalContractCancel TO Role_Supervisor;
    GRANT EXECUTE ON dbo.usp_MachineryRateOrDecommissionAdjust TO Role_Supervisor;
    GRANT EXECUTE ON dbo.usp_ReportRevenueByPeriodAndBranch TO Role_Supervisor;
    GRANT EXECUTE ON dbo.usp_ReportMaintenanceAlertsAndBacklog TO Role_Supervisor;

    -- 3. Role_Operator: permisos estrictamente de mostrador
    GRANT EXECUTE ON dbo.usp_MachineryUnitsSearch TO Role_Operator;
    GRANT EXECUTE ON dbo.usp_CustomerUpsert TO Role_Operator;
    GRANT EXECUTE ON dbo.usp_RentalContractCreate TO Role_Operator;
    GRANT EXECUTE ON dbo.usp_RentalContractAddUnitDetail TO Role_Operator;
    GRANT EXECUTE ON dbo.usp_ReturnInspectionProcess TO Role_Operator;
    GRANT EXECUTE ON dbo.usp_RentalContractCancel TO Role_Operator;
    GRANT EXECUTE ON dbo.usp_ReportMaintenanceAlertsAndBacklog TO Role_Operator;
    DENY EXECUTE ON dbo.usp_MachineryRateOrDecommissionAdjust TO Role_Operator;
    DENY EXECUTE ON dbo.usp_MachineryModelUpsert TO Role_Operator;

    -- 4. Role_ReadOnly: sólo reportes y búsquedas de consulta
    GRANT EXECUTE ON dbo.usp_MachineryUnitsSearch TO Role_ReadOnly;
    GRANT EXECUTE ON dbo.usp_ReportRevenueByPeriodAndBranch TO Role_ReadOnly;
    GRANT EXECUTE ON dbo.usp_ReportMaintenanceAlertsAndBacklog TO Role_ReadOnly;
    DENY EXECUTE ON dbo.usp_MachineryModelUpsert TO Role_ReadOnly;
    DENY EXECUTE ON dbo.usp_CustomerUpsert TO Role_ReadOnly;
    DENY EXECUTE ON dbo.usp_RentalContractCreate TO Role_ReadOnly;
    DENY EXECUTE ON dbo.usp_RentalContractAddUnitDetail TO Role_ReadOnly;
    DENY EXECUTE ON dbo.usp_ReturnInspectionProcess TO Role_ReadOnly;
    DENY EXECUTE ON dbo.usp_RentalContractCancel TO Role_ReadOnly;
    DENY EXECUTE ON dbo.usp_MachineryRateOrDecommissionAdjust TO Role_ReadOnly;

    PRINT N'Matriz de permisos de ejecución sobre Stored Procedures aplicada con éxito.';
END
ELSE
BEGIN
    PRINT N'[Info] Los roles SQL aún no han sido creados en este entorno. Los permisos se aplicarán al ejecutar 07_Seguridad.sql.';
END
GO

PRINT N'Compilación de los 10 Stored Procedures en MachineryRentalDB completada exitosamente.';
GO
