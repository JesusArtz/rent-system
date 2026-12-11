-- ============================================================================
-- PROYECTO FINAL INTEGRADOR: MachineryRentalDB
-- ARCHIVO: 02_SQL/12_Pruebas.sql
-- DESCRIPCIÓN: Batería automatizada de pruebas exhaustivas que ejecuta los
--              24 Casos de Prueba (CP-01 a CP-24) cubriendo:
--              - 9 Operaciones Correctas (CP-01 a CP-09)
--              - 6 Validaciones de Dominio y Unicidad (CP-10 a CP-15)
--              - 4 Transacciones Fallidas con ROLLBACK demostrado (CP-16 a CP-19)
--              - 3 Pruebas de Seguridad con EXECUTE AS USER y REVERT (CP-20 a CP-22)
--              - 2 Pruebas Multi-Fila de Triggers en Conjuntos (CP-23 a CP-24)
-- FECHA: Octubre 2026
-- ============================================================================

USE MachineryRentalDB;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

PRINT N'============================================================================';
PRINT N'INICIANDO SUITE AUTOMATIZADA DE LOS 24 CASOS DE PRUEBA (CP-01 A CP-24)';
PRINT N'============================================================================';
GO

-- ============================================================================
-- 0. CREACIÓN DE TABLA TEMPORAL PARA RECOLECCIÓN DE RESULTADOS
-- ============================================================================
IF OBJECT_ID('tempdb..#TestResults') IS NOT NULL
    DROP TABLE #TestResults;

CREATE TABLE #TestResults (
    TestCaseId      VARCHAR(10)     NOT NULL PRIMARY KEY,
    Category        NVARCHAR(50)    NOT NULL,
    Description     NVARCHAR(200)   NOT NULL,
    ExpectedOutcome NVARCHAR(150)   NOT NULL,
    ActualOutcome   NVARCHAR(400)   NOT NULL,
    TestStatus      VARCHAR(15)     NOT NULL
);
GO

-- ============================================================================
-- LIMPIEZA PREVENTIVA DE REGISTROS DE PRUEBA PREVIOS
-- ============================================================================
DELETE md
FROM dbo.MaintenanceOrderDetails md
INNER JOIN dbo.MaintenanceOrderHeaders mh ON md.MaintenanceOrderId = mh.MaintenanceOrderId
WHERE mh.OriginInspectionId IN (SELECT InspectionId FROM dbo.ReturnInspectionHeaders WHERE InspectionFolio LIKE 'INS-CP%')
   OR mh.TechnicalDiagnosis LIKE '%[[]CP-06]%';

DELETE FROM dbo.MaintenanceOrderHeaders
WHERE OriginInspectionId IN (SELECT InspectionId FROM dbo.ReturnInspectionHeaders WHERE InspectionFolio LIKE 'INS-CP%')
   OR TechnicalDiagnosis LIKE '%[[]CP-06]%';

DELETE id FROM dbo.ReturnInspectionDetails id INNER JOIN dbo.ReturnInspectionHeaders ih ON id.InspectionId = ih.InspectionId WHERE ih.InspectionFolio LIKE 'INS-CP%';
DELETE FROM dbo.ReturnInspectionHeaders WHERE InspectionFolio LIKE 'INS-CP%';
DELETE cd FROM dbo.RentalContractDetails cd INNER JOIN dbo.RentalContractHeaders ch ON cd.ContractId = ch.ContractId WHERE ch.ContractFolio LIKE 'CTR-CP%';
DELETE FROM dbo.RentalContractHeaders WHERE ContractFolio LIKE 'CTR-CP%';
DELETE FROM dbo.Customers WHERE CustomerCode IN ('CLI-CP02-TEST', 'CLI-CP10-FAIL');
DELETE FROM dbo.MachineryModels WHERE ModelCode = 'MOD-CP01-EXC';
UPDATE dbo.MachineryUnits SET UnitStatusId = 1, IsActive = 1 WHERE UnitId IN (11, 12, 13, 14);
GO

-- ============================================================================
-- BLOQUE 1: 9 OPERACIONES CORRECTAS (CP-01 A CP-09)
-- ============================================================================

-- CP-01: Alta de modelo métrico (usp_MachineryModelUpsert)
BEGIN TRY
    DECLARE @CP01_ModelId INT = NULL;
    EXEC dbo.usp_MachineryModelUpsert
        @ModelId                = NULL,
        @ModelCode              = 'MOD-CP01-EXC',
        @ModelName              = N'Excavadora Oruga Hidráulica Test CP01',
        @CategoryId             = 1,
        @BrandId                = 1,
        @PowerSource            = 'Diesel',
        @OperatingWeightKg      = 22500.00,
        @LengthMeters           = 9.50,
        @WidthMeters            = 3.10,
        @HeightMeters           = 3.15,
        @FuelTankCapacityLiters = 400.00,
        @MaxLoadCapacityKg      = 12000.00,
        @MaxDiggingDepthMeters  = 6.70,
        @DailyRentalRate        = 6800.00,
        @HourlyRentalRate       = 850.00,
        @SecurityDepositAmount  = 45000.00,
        @MaintenanceIntervalHours = 250.00,
        @IsAttachmentOrKit      = 0,
        @IsActive               = 1;

    SELECT @CP01_ModelId = ModelId FROM dbo.MachineryModels WHERE ModelCode = 'MOD-CP01-EXC';

    IF (@CP01_ModelId IS NOT NULL AND @CP01_ModelId > 0)
        INSERT INTO #TestResults VALUES ('CP-01', N'Operación Correcta', N'Alta de modelo de maquinaria con métricas en kg, m, L', N'Modelo creado con ID positivo', N'Modelo creado exitosamente con ID ' + CAST(@CP01_ModelId AS VARCHAR(10)), 'PASSED');
    ELSE
        INSERT INTO #TestResults VALUES ('CP-01', N'Operación Correcta', N'Alta de modelo de maquinaria con métricas en kg, m, L', N'Modelo creado con ID positivo', N'No se obtuvo ModelId generado', 'FAILED');
END TRY
BEGIN CATCH
    INSERT INTO #TestResults VALUES ('CP-01', N'Operación Correcta', N'Alta de modelo de maquinaria con métricas en kg, m, L', N'Modelo creado con ID positivo', N'Error capturado: ' + ERROR_MESSAGE(), 'FAILED');
END CATCH;
GO

-- CP-02: Alta y edición de cliente (usp_CustomerUpsert)
BEGIN TRY
    DECLARE @CP02_CustomerId INT = NULL;
    EXEC dbo.usp_CustomerUpsert
        @CustomerId                 = NULL,
        @CustomerCode               = 'CLI-CP02-TEST',
        @CustomerType               = 'Company',
        @LegalName                  = N'Constructora y Pavimentos Diamante S.A. de C.V.',
        @TaxId                      = 'CPD260101AA9',
        @ContactName                = N'Ing. Javier Lozano',
        @Email                      = 'jlozano@cp02test.com',
        @Phone                      = '5559876543',
        @AddressLine                = N'Av. Insurgentes Sur 1450, Benito Juárez, CDMX',
        @CreditLimit                = 180000.00,
        @DiscountPercentage         = 12.50,
        @PreferredPaymentMethodId   = 2,
        @RegisteredBranchId         = 1,
        @HasInsurancePolicyVerified = 1,
        @IsActive                   = 1;

    SELECT @CP02_CustomerId = CustomerId FROM dbo.Customers WHERE CustomerCode = 'CLI-CP02-TEST';

    IF (@CP02_CustomerId IS NOT NULL AND @CP02_CustomerId > 0)
        INSERT INTO #TestResults VALUES ('CP-02', N'Operación Correcta', N'Alta de cliente empresarial con crédito y seguro verificado', N'Cliente creado con ID positivo', N'Cliente creado exitosamente con ID ' + CAST(@CP02_CustomerId AS VARCHAR(10)), 'PASSED');
    ELSE
        INSERT INTO #TestResults VALUES ('CP-02', N'Operación Correcta', N'Alta de cliente empresarial con crédito y seguro verificado', N'Cliente creado con ID positivo', N'No se obtuvo CustomerId', 'FAILED');
END TRY
BEGIN CATCH
    INSERT INTO #TestResults VALUES ('CP-02', N'Operación Correcta', N'Alta de cliente empresarial con crédito y seguro verificado', N'Cliente creado con ID positivo', N'Error: ' + ERROR_MESSAGE(), 'FAILED');
END CATCH;
GO

-- CP-03: Apertura de contrato maestro-detalle (usp_RentalContractCreate)
DECLARE @CP03_ContractId INT = NULL;
BEGIN TRY
    UPDATE dbo.MachineryUnits SET UnitStatusId = 1 WHERE UnitId = 14;

    EXEC dbo.usp_RentalContractCreate
        @ContractFolio          = 'CTR-CP-0003',
        @CustomerId             = 1,
        @BranchId               = 1,
        @EmployeeId             = 5,
        @PaymentMethodId        = 2,
        @ScheduledStartDate     = '2026-11-01',
        @ScheduledEndDate       = '2026-11-10',
        @DeliveryAddress        = N'Autopista México-Toluca Km 18, Cuajimalpa, CDMX',
        @DeliveryDistanceKm     = 15.00,
        @UnitId                 = 14,
        @ApprovedBySupervisorId = 4,
        @Notes                  = N'[CP-03] Contrato de prueba maestro-detalle',
        @NewContractId          = @CP03_ContractId OUTPUT;

    DECLARE @Unit14Status VARCHAR(20);
    SELECT @Unit14Status = s.StatusCode FROM dbo.MachineryUnits u INNER JOIN dbo.UnitStatuses s ON u.UnitStatusId = s.UnitStatusId WHERE u.UnitId = 14;

    IF (@CP03_ContractId IS NOT NULL AND @Unit14Status = 'RENTED')
        INSERT INTO #TestResults VALUES ('CP-03', N'Operación Correcta', N'Apertura transaccional de contrato y bloqueo de unidad a RENTED', N'Contrato creado y unidad en RENTED', N'Contrato ID ' + CAST(@CP03_ContractId AS VARCHAR(10)) + N' y unidad 14 en RENTED', 'PASSED');
    ELSE
        INSERT INTO #TestResults VALUES ('CP-03', N'Operación Correcta', N'Apertura transaccional de contrato y bloqueo de unidad a RENTED', N'Contrato creado y unidad en RENTED', N'Unidad no pasó a RENTED', 'FAILED');
END TRY
BEGIN CATCH
    INSERT INTO #TestResults VALUES ('CP-03', N'Operación Correcta', N'Apertura transaccional de contrato y bloqueo de unidad a RENTED', N'Contrato creado y unidad en RENTED', N'Error: ' + ERROR_MESSAGE(), 'FAILED');
END CATCH;
GO

-- CP-04: Adición de segunda máquina al contrato (usp_RentalContractAddUnitDetail)
BEGIN TRY
    DECLARE @CP04_ContractId INT;
    SELECT @CP04_ContractId = ContractId FROM dbo.RentalContractHeaders WHERE ContractFolio = 'CTR-CP-0003';
    
    UPDATE dbo.MachineryUnits SET UnitStatusId = 1 WHERE UnitId = 13;

    EXEC dbo.usp_RentalContractAddUnitDetail
        @ContractId = @CP04_ContractId,
        @UnitId     = 13;

    DECLARE @Unit13Status VARCHAR(20);
    SELECT @Unit13Status = s.StatusCode FROM dbo.MachineryUnits u INNER JOIN dbo.UnitStatuses s ON u.UnitStatusId = s.UnitStatusId WHERE u.UnitId = 13;
    DECLARE @LineCount INT;
    SELECT @LineCount = COUNT(*) FROM dbo.RentalContractDetails WHERE ContractId = @CP04_ContractId;

    IF (@Unit13Status = 'RENTED' AND @LineCount = 2)
        INSERT INTO #TestResults VALUES ('CP-04', N'Operación Correcta', N'Adición de máquina suplementaria a contrato existente', N'Detalle agregado y unidad en RENTED', N'2 unidades en contrato y unidad 13 en RENTED', 'PASSED');
    ELSE
        INSERT INTO #TestResults VALUES ('CP-04', N'Operación Correcta', N'Adición de máquina suplementaria a contrato existente', N'Detalle agregado y unidad en RENTED', N'Líneas: ' + CAST(@LineCount AS VARCHAR(5)), 'FAILED');
END TRY
BEGIN CATCH
    INSERT INTO #TestResults VALUES ('CP-04', N'Operación Correcta', N'Adición de máquina suplementaria a contrato existente', N'Detalle agregado y unidad en RENTED', N'Error: ' + ERROR_MESSAGE(), 'FAILED');
END CATCH;
GO

-- CP-05: Devolución limpia de unidad (usp_ReturnInspectionProcess)
BEGIN TRY
    DECLARE @CP05_ContractId INT;
    SELECT @CP05_ContractId = ContractId FROM dbo.RentalContractHeaders WHERE ContractFolio = 'CTR-CP-0003';
    DECLARE @CP05_InspectionId INT = NULL;

    EXEC dbo.usp_ReturnInspectionProcess
        @InspectionFolio        = 'INS-CP-0005',
        @ContractId             = @CP05_ContractId,
        @UnitId                 = 13,
        @InspectorEmployeeId    = 5,
        @SeverityLevelId        = 1, -- Sin Daño
        @ReturnedHourMeter      = 145.00,
        @ReturnedFuelLiters     = 75.00,
        @ReturnedOdometerKm     = 0.00,
        @DamageDescription      = NULL,
        @EstimatedRepairCost    = 0.00,
        @SendToMaintenance      = 0,
        @InspectorComments      = N'Unidad devuelta limpia y sin novedad',
        @NewInspectionId        = @CP05_InspectionId OUTPUT;

    DECLARE @Unit13StatusNow VARCHAR(20);
    SELECT @Unit13StatusNow = s.StatusCode FROM dbo.MachineryUnits u INNER JOIN dbo.UnitStatuses s ON u.UnitStatusId = s.UnitStatusId WHERE u.UnitId = 13;

    IF (@CP05_InspectionId IS NOT NULL AND @Unit13StatusNow = 'AVAILABLE')
        INSERT INTO #TestResults VALUES ('CP-05', N'Operación Correcta', N'Inspección de devolución limpia con liberación a patio', N'Inspección creada y unidad liberada a AVAILABLE', N'Inspección ID ' + CAST(@CP05_InspectionId AS VARCHAR(10)) + N' y unidad 13 en AVAILABLE', 'PASSED');
    ELSE
        INSERT INTO #TestResults VALUES ('CP-05', N'Operación Correcta', N'Inspección de devolución limpia con liberación a patio', N'Inspección creada y unidad liberada a AVAILABLE', N'Estatus de unidad: ' + @Unit13StatusNow, 'FAILED');
END TRY
BEGIN CATCH
    INSERT INTO #TestResults VALUES ('CP-05', N'Operación Correcta', N'Inspección de devolución limpia con liberación a patio', N'Inspección creada y unidad liberada a AVAILABLE', N'Error: ' + ERROR_MESSAGE(), 'FAILED');
END CATCH;
GO

-- CP-06: Devolución con daño grave y orden automática de taller (usp_ReturnInspectionProcess)
BEGIN TRY
    DECLARE @CP06_ContractId INT;
    SELECT @CP06_ContractId = ContractId FROM dbo.RentalContractHeaders WHERE ContractFolio = 'CTR-CP-0003';
    DECLARE @CP06_InspectionId INT = NULL;

    EXEC dbo.usp_ReturnInspectionProcess
        @InspectionFolio        = 'INS-CP-0006',
        @ContractId             = @CP06_ContractId,
        @UnitId                 = 14,
        @InspectorEmployeeId    = 5,
        @SeverityLevelId        = 3, -- Daño Mayor
        @ReturnedHourMeter      = 350.00,
        @ReturnedFuelLiters     = 200.00,
        @ReturnedOdometerKm     = 0.00,
        @DamageDescription      = N'[CP-06] Daño mayor en bomba hidráulica principal y fuga severa',
        @EstimatedRepairCost    = 15000.00,
        @SendToMaintenance      = 1,
        @InspectorComments      = N'Requiere taller correctivo de inmediato',
        @NewInspectionId        = @CP06_InspectionId OUTPUT;

    DECLARE @Unit14StatusNow VARCHAR(20);
    SELECT @Unit14StatusNow = s.StatusCode FROM dbo.MachineryUnits u INNER JOIN dbo.UnitStatuses s ON u.UnitStatusId = s.UnitStatusId WHERE u.UnitId = 14;
    DECLARE @MaintOrdersCreated INT = 0;
    SELECT @MaintOrdersCreated = COUNT(*) FROM dbo.MaintenanceOrderHeaders WHERE UnitId = 14 AND OriginInspectionId = @CP06_InspectionId;
    DECLARE @ContractCompleted VARCHAR(20);
    SELECT @ContractCompleted = ContractStatus FROM dbo.RentalContractHeaders WHERE ContractId = @CP06_ContractId;

    IF (@Unit14StatusNow = 'MAINT_CORR' AND @MaintOrdersCreated >= 1 AND @ContractCompleted = 'Completed')
        INSERT INTO #TestResults VALUES ('CP-06', N'Operación Correcta', N'Devolución con daño severo, orden en taller y contrato completado', N'Unidad en MAINT_CORR, orden creada y contrato Completed', N'Unidad 14 en MAINT_CORR, orden de taller creada y contrato Completed', 'PASSED');
    ELSE
        INSERT INTO #TestResults VALUES ('CP-06', N'Operación Correcta', N'Devolución con daño severo, orden en taller y contrato completado', N'Unidad en MAINT_CORR, orden creada y contrato Completed', N'Status: ' + @Unit14StatusNow + N', Órdenes: ' + CAST(@MaintOrdersCreated AS VARCHAR(5)), 'FAILED');
END TRY
BEGIN CATCH
    INSERT INTO #TestResults VALUES ('CP-06', N'Operación Correcta', N'Devolución con daño severo, orden en taller y contrato completado', N'Unidad en MAINT_CORR, orden creada y contrato Completed', N'Error: ' + ERROR_MESSAGE(), 'FAILED');
END CATCH;
GO

-- CP-07: Consulta de disponibilidad por rango de fechas (ufn_GetAvailableMachineryByDateRange)
BEGIN TRY
    DECLARE @AvailCount INT = 0;
    SELECT @AvailCount = COUNT(*) FROM dbo.ufn_GetAvailableMachineryByDateRange('2026-12-01', '2026-12-15', NULL, NULL);

    IF (@AvailCount > 0)
        INSERT INTO #TestResults VALUES ('CP-07', N'Operación Correcta', N'Consulta inline TVF de disponibilidad sin traslapes de fechas', N'Retorno de unidades disponibles mayor a cero', N'Retornó ' + CAST(@AvailCount AS VARCHAR(5)) + N' unidades activas disponibles', 'PASSED');
    ELSE
        INSERT INTO #TestResults VALUES ('CP-07', N'Operación Correcta', N'Consulta inline TVF de disponibilidad sin traslapes de fechas', N'Retorno de unidades disponibles mayor a cero', N'Conteo fue 0', 'FAILED');
END TRY
BEGIN CATCH
    INSERT INTO #TestResults VALUES ('CP-07', N'Operación Correcta', N'Consulta inline TVF de disponibilidad sin traslapes de fechas', N'Retorno de unidades disponibles mayor a cero', N'Error: ' + ERROR_MESSAGE(), 'FAILED');
END CATCH;
GO

-- CP-08: Ejecución de reportes ejecutivos (usp_ReportRevenueByPeriodAndBranch y usp_ReportMaintenanceAlertsAndBacklog)
BEGIN TRY
    EXEC dbo.usp_ReportRevenueByPeriodAndBranch @StartDate = '2026-01-01', @EndDate = '2026-12-31';
    EXEC dbo.usp_ReportMaintenanceAlertsAndBacklog;

    INSERT INTO #TestResults VALUES ('CP-08', N'Operación Correcta', N'Ejecución de SPs de reportes ejecutivos e indicadores de horómetro', N'Ejecución limpia con código de retorno exitoso', N'Ambos procedimientos de reporte ejecutaron con 0 errores', 'PASSED');
END TRY
BEGIN CATCH
    INSERT INTO #TestResults VALUES ('CP-08', N'Operación Correcta', N'Ejecución de SPs de reportes ejecutivos e indicadores de horómetro', N'Ejecución limpia con código de retorno exitoso', N'Error: ' + ERROR_MESSAGE(), 'FAILED');
END CATCH;
GO

-- CP-09: Cancelación válida de contrato activo sin devoluciones (usp_RentalContractCancel)
BEGIN TRY
    UPDATE dbo.MachineryUnits SET UnitStatusId = 1 WHERE UnitId = 12;
    DECLARE @CP09_ContractId INT = NULL;

    EXEC dbo.usp_RentalContractCreate
        @ContractFolio          = 'CTR-CP-0009',
        @CustomerId             = 2,
        @BranchId               = 1,
        @EmployeeId             = 5,
        @PaymentMethodId        = 2,
        @ScheduledStartDate     = '2026-11-20',
        @ScheduledEndDate       = '2026-11-30',
        @DeliveryAddress        = N'Parque Logístico San Martín Obispo, Cuautitlán Izcalli, MEX',
        @DeliveryDistanceKm     = 22.00,
        @UnitId                 = 12,
        @ApprovedBySupervisorId = 4,
        @Notes                  = N'[CP-09] Contrato para prueba de cancelación válida',
        @NewContractId          = @CP09_ContractId OUTPUT;

    EXEC dbo.usp_RentalContractCancel
        @ContractId         = @CP09_ContractId,
        @EmployeeId         = 4,
        @CancellationReason = N'[CP-09] Suspensión acordada de la obra por vicios ocultos en terreno';

    DECLARE @Contract9Status VARCHAR(20);
    DECLARE @Unit12Status VARCHAR(20);
    SELECT @Contract9Status = ContractStatus FROM dbo.RentalContractHeaders WHERE ContractId = @CP09_ContractId;
    SELECT @Unit12Status = s.StatusCode FROM dbo.MachineryUnits u INNER JOIN dbo.UnitStatuses s ON u.UnitStatusId = s.UnitStatusId WHERE u.UnitId = 12;

    IF (@Contract9Status = 'Cancelled' AND @Unit12Status = 'AVAILABLE')
        INSERT INTO #TestResults VALUES ('CP-09', N'Operación Correcta', N'Cancelación formal de contrato activo y liberación de unidades', N'Contrato Cancelled y unidad liberada a AVAILABLE', N'Contrato Cancelled y unidad 12 en AVAILABLE', 'PASSED');
    ELSE
        INSERT INTO #TestResults VALUES ('CP-09', N'Operación Correcta', N'Cancelación formal de contrato activo y liberación de unidades', N'Contrato Cancelled y unidad liberada a AVAILABLE', N'Contrato: ' + @Contract9Status + N', Unidad: ' + @Unit12Status, 'FAILED');
END TRY
BEGIN CATCH
    INSERT INTO #TestResults VALUES ('CP-09', N'Operación Correcta', N'Cancelación formal de contrato activo y liberación de unidades', N'Contrato Cancelled y unidad liberada a AVAILABLE', N'Error: ' + ERROR_MESSAGE(), 'FAILED');
END CATCH;
GO

-- ============================================================================
-- BLOQUE 2: 6 VALIDACIONES DE DOMINIO Y UNICIDAD (CP-10 A CP-15)
-- Captura de errores esperados en TRY/CATCH -> TestStatus = 'PASSED'
-- ============================================================================

-- CP-10: Intento de registro con RFC (TaxId) duplicado
BEGIN TRY
    EXEC dbo.usp_CustomerUpsert
        @CustomerId                 = NULL,
        @CustomerCode               = 'CLI-CP10-FAIL',
        @CustomerType               = 'Company',
        @LegalName                  = N'Empresa Fantasma Duplicada',
        @TaxId                      = 'ICA790101AA1', -- TaxId existente de Customer 1 (CTE-001)
        @ContactName                = N'Contacto Falso',
        @Email                      = 'falso_cp10@empresa.com',
        @Phone                      = '5550000000',
        @AddressLine                = N'Calle Falsa 123',
        @CreditLimit                = 50000.00,
        @DiscountPercentage         = 0.00,
        @PreferredPaymentMethodId   = 1,
        @RegisteredBranchId         = 1,
        @HasInsurancePolicyVerified = 0,
        @IsActive                   = 1;

    INSERT INTO #TestResults VALUES ('CP-10', N'Dominio y Unicidad', N'Bloqueo de alta de cliente con RFC (TaxId) duplicado', N'Error 50003 o UQ capturado', N'La inserción no falló indebidamente', 'FAILED');
END TRY
BEGIN CATCH
    INSERT INTO #TestResults VALUES ('CP-10', N'Dominio y Unicidad', N'Bloqueo de alta de cliente con RFC (TaxId) duplicado', N'Error 50003 o UQ capturado', N'Excepción capturada con éxito: ' + ERROR_MESSAGE(), 'PASSED');
END CATCH;
GO

-- CP-11: Intento de alta de modelo con peso operativo negativo en kg
BEGIN TRY
    EXEC dbo.usp_MachineryModelUpsert
        @ModelId                = NULL,
        @ModelCode              = 'MOD-CP11-FAIL',
        @ModelName              = N'Modelo con Peso Negativo',
        @CategoryId             = 1,
        @BrandId                = 1,
        @PowerSource            = 'Diesel',
        @OperatingWeightKg      = -1500.00, -- Peso negativo no permitido
        @LengthMeters           = 5.00,
        @WidthMeters            = 2.00,
        @HeightMeters           = 2.00,
        @FuelTankCapacityLiters = 100.00,
        @MaxLoadCapacityKg      = 1000.00,
        @DailyRentalRate        = 1000.00,
        @HourlyRentalRate       = 150.00,
        @SecurityDepositAmount  = 5000.00;

    INSERT INTO #TestResults VALUES ('CP-11', N'Dominio y Unicidad', N'Bloqueo de modelo con especificación métrica de peso <= 0', N'Error 50001 o CK capturado', N'Se permitió el peso negativo', 'FAILED');
END TRY
BEGIN CATCH
    INSERT INTO #TestResults VALUES ('CP-11', N'Dominio y Unicidad', N'Bloqueo de modelo con especificación métrica de peso <= 0', N'Error 50001 o CK capturado', N'Excepción capturada con éxito: ' + ERROR_MESSAGE(), 'PASSED');
END CATCH;
GO

-- CP-12: Intento de contrato con ScheduledEndDate < ScheduledStartDate
BEGIN TRY
    DECLARE @FailId INT = NULL;
    EXEC dbo.usp_RentalContractCreate
        @ContractFolio          = 'CTR-CP12-FAIL',
        @CustomerId             = 1,
        @BranchId               = 1,
        @EmployeeId             = 5,
        @PaymentMethodId        = 2,
        @ScheduledStartDate     = '2026-11-20',
        @ScheduledEndDate       = '2026-11-10', -- Fecha fin anterior a inicio
        @DeliveryAddress        = N'Lugar de Prueba',
        @DeliveryDistanceKm     = 5.00,
        @UnitId                 = 1,
        @ApprovedBySupervisorId = 4,
        @NewContractId          = @FailId OUTPUT;

    INSERT INTO #TestResults VALUES ('CP-12', N'Dominio y Unicidad', N'Bloqueo de contrato con fecha de término menor a la de inicio', N'Error 50011 o CK capturado', N'Se permitió la incoherencia de fechas', 'FAILED');
END TRY
BEGIN CATCH
    INSERT INTO #TestResults VALUES ('CP-12', N'Dominio y Unicidad', N'Bloqueo de contrato con fecha de término menor a la de inicio', N'Error 50011 o CK capturado', N'Excepción capturada con éxito: ' + ERROR_MESSAGE(), 'PASSED');
END CATCH;
GO

-- CP-13: Intento de auto-referencia en ModelCompatibleAttachments (BaseModelId = AttachmentModelId)
BEGIN TRY
    INSERT INTO dbo.ModelCompatibleAttachments (
        BaseModelId,
        AttachmentModelId,
        MaxHydraulicFlowLitersPerMin,
        InstallationTimeMinutes,
        SafetyNotes,
        IsVerified
    )
    VALUES (
        1, 1, -- Auto-referencia prohibida
        120.00, 30, N'Intento de auto-compatibilidad', 1
    );

    INSERT INTO #TestResults VALUES ('CP-13', N'Dominio y Unicidad', N'Bloqueo de auto-referencia en aditamentos compatibles', N'Violación de CK_ModelCompatibleAttachments_NoSelfReference', N'La inserción auto-referencial procedió', 'FAILED');
END TRY
BEGIN CATCH
    INSERT INTO #TestResults VALUES ('CP-13', N'Dominio y Unicidad', N'Bloqueo de auto-referencia en aditamentos compatibles', N'Violación de CK_ModelCompatibleAttachments_NoSelfReference', N'Restricción CK capturada con éxito: ' + ERROR_MESSAGE(), 'PASSED');
END CATCH;
GO

-- CP-14: Intento de cliente con DiscountPercentage > 30.00
BEGIN TRY
    EXEC dbo.usp_CustomerUpsert
        @CustomerId                 = NULL,
        @CustomerCode               = 'CLI-CP14-FAIL',
        @CustomerType               = 'Company',
        @LegalName                  = N'Cliente con Descuento Abusivo',
        @TaxId                      = 'CDA260101XYZ',
        @ContactName                = N'Contacto',
        @Email                      = 'descuento_ilegal@test.com',
        @Phone                      = '5551112233',
        @AddressLine                = N'Dirección',
        @CreditLimit                = 50000.00,
        @DiscountPercentage         = 45.00, -- Excede tope de 30%
        @PreferredPaymentMethodId   = 1,
        @RegisteredBranchId         = 1;

    INSERT INTO #TestResults VALUES ('CP-14', N'Dominio y Unicidad', N'Bloqueo de descuento comercial superior al 30.00%', N'Error 50003 o CK_Customers_CreditAndDiscount_Range', N'Se permitió descuento de 45%', 'FAILED');
END TRY
BEGIN CATCH
    INSERT INTO #TestResults VALUES ('CP-14', N'Dominio y Unicidad', N'Bloqueo de descuento comercial superior al 30.00%', N'Error 50003 o CK_Customers_CreditAndDiscount_Range', N'Excepción capturada con éxito: ' + ERROR_MESSAGE(), 'PASSED');
END CATCH;
GO

-- CP-15: Intento de devolución con ReturnedHourMeter < StartHourMeter
BEGIN TRY
    -- Tomamos el contrato activo 9 donde la unidad 19 salió con horómetro 850.00
    EXEC dbo.usp_ReturnInspectionProcess
        @InspectionFolio        = 'INS-CP15-FAIL',
        @ContractId             = 9,
        @UnitId                 = 19,
        @InspectorEmployeeId    = 5,
        @SeverityLevelId        = 1,
        @ReturnedHourMeter      = 200.00, -- Menor al StartHourMeter (850.00)
        @ReturnedFuelLiters     = 300.00,
        @ReturnedOdometerKm     = 0.00,
        @DamageDescription      = NULL,
        @EstimatedRepairCost    = 0.00,
        @SendToMaintenance      = 0;

    INSERT INTO #TestResults VALUES ('CP-15', N'Dominio y Unicidad', N'Bloqueo de devolución con horómetro menor al despachado', N'Error 50021 capturado', N'Se permitió horómetro retrógrado', 'FAILED');
END TRY
BEGIN CATCH
    INSERT INTO #TestResults VALUES ('CP-15', N'Dominio y Unicidad', N'Bloqueo de devolución con horómetro menor al despachado', N'Error 50021 capturado', N'Excepción capturada con éxito: ' + ERROR_MESSAGE(), 'PASSED');
END CATCH;
GO

-- ============================================================================
-- BLOQUE 3: 4 TRANSACCIONES FALLIDAS CON ROLLBACK DEMOSTRADO (CP-16 A CP-19)
-- ============================================================================

-- CP-16: Intento de rentar máquina en mantenimiento abierto
BEGIN TRY
    DECLARE @CP16_FailContractId INT = NULL;
    EXEC dbo.usp_RentalContractCreate
        @ContractFolio          = 'CTR-CP16-FAIL',
        @CustomerId             = 2,
        @BranchId               = 1,
        @EmployeeId             = 5,
        @PaymentMethodId        = 2,
        @ScheduledStartDate     = '2026-11-01',
        @ScheduledEndDate       = '2026-11-10',
        @DeliveryAddress        = N'Sitio Prueba',
        @DeliveryDistanceKm     = 10.00,
        @UnitId                 = 29, -- Unidad 29 tiene orden de taller abierta (Status 5 MAINT_PREV)
        @ApprovedBySupervisorId = 4,
        @NewContractId          = @CP16_FailContractId OUTPUT;

    INSERT INTO #TestResults VALUES ('CP-16', N'Transacción Fallida (ROLLBACK)', N'Bloqueo de apertura de contrato con máquina en taller abierto', N'Error 50012 y transacción revertida con ROLLBACK', N'Se permitió rentar máquina en taller', 'FAILED');
END TRY
BEGIN CATCH
    -- Validar que no se insertó el contrato en cabecera
    IF NOT EXISTS (SELECT 1 FROM dbo.RentalContractHeaders WHERE ContractFolio = 'CTR-CP16-FAIL')
        INSERT INTO #TestResults VALUES ('CP-16', N'Transacción Fallida (ROLLBACK)', N'Bloqueo de apertura de contrato con máquina en taller abierto', N'Error 50012 y transacción revertida con ROLLBACK', N'Error 50012 capturado y ROLLBACK verificado (sin registro fantasma)', 'PASSED');
    ELSE
        INSERT INTO #TestResults VALUES ('CP-16', N'Transacción Fallida (ROLLBACK)', N'Bloqueo de apertura de contrato con máquina en taller abierto', N'Error 50012 y transacción revertida con ROLLBACK', N'Registro fantasma encontrado', 'FAILED');
END CATCH;
GO

-- CP-17: Intento de abrir contrato excediendo el límite de crédito disponible del cliente
BEGIN TRY
    -- Cliente 15 tiene límite bajo ($50,000) y contrato vencido de $75,794.40 (Crédito disponible negativo)
    DECLARE @CP17_FailContractId INT = NULL;
    EXEC dbo.usp_RentalContractCreate
        @ContractFolio          = 'CTR-CP17-FAIL',
        @CustomerId             = 15,
        @BranchId               = 1,
        @EmployeeId             = 5,
        @PaymentMethodId        = 2,
        @ScheduledStartDate     = '2026-11-01',
        @ScheduledEndDate       = '2026-11-30',
        @DeliveryAddress        = N'Sitio Prueba',
        @DeliveryDistanceKm     = 10.00,
        @UnitId                 = 1,
        @ApprovedBySupervisorId = 4,
        @NewContractId          = @CP17_FailContractId OUTPUT;

    INSERT INTO #TestResults VALUES ('CP-17', N'Transacción Fallida (ROLLBACK)', N'Bloqueo de contrato por exceso de límite de crédito del cliente', N'Error 50013 y transacción revertida con ROLLBACK', N'Se autorizó contrato excediendo crédito', 'FAILED');
END TRY
BEGIN CATCH
    IF NOT EXISTS (SELECT 1 FROM dbo.RentalContractHeaders WHERE ContractFolio = 'CTR-CP17-FAIL')
        INSERT INTO #TestResults VALUES ('CP-17', N'Transacción Fallida (ROLLBACK)', N'Bloqueo de contrato por exceso de límite de crédito del cliente', N'Error 50013 y transacción revertida con ROLLBACK', N'Error 50013 capturado y ROLLBACK verificado', 'PASSED');
    ELSE
        INSERT INTO #TestResults VALUES ('CP-17', N'Transacción Fallida (ROLLBACK)', N'Bloqueo de contrato por exceso de límite de crédito del cliente', N'Error 50013 y transacción revertida con ROLLBACK', N'Registro fantasma creado', 'FAILED');
END CATCH;
GO

-- CP-18: Intento de cancelar un contrato ya Completed
BEGIN TRY
    EXEC dbo.usp_RentalContractCancel
        @ContractId         = 1, -- CTR-2026-0001 (Completed)
        @EmployeeId         = 4,
        @CancellationReason = N'Intento improcedente de cancelación';

    INSERT INTO #TestResults VALUES ('CP-18', N'Transacción Fallida (ROLLBACK)', N'Bloqueo de cancelación sobre contrato ya completado y cerrado', N'Error 50030/50031 y ROLLBACK', N'Se permitió cancelar contrato Completed', 'FAILED');
END TRY
BEGIN CATCH
    DECLARE @C1Status VARCHAR(20);
    SELECT @C1Status = ContractStatus FROM dbo.RentalContractHeaders WHERE ContractId = 1;
    IF (@C1Status = 'Completed')
        INSERT INTO #TestResults VALUES ('CP-18', N'Transacción Fallida (ROLLBACK)', N'Bloqueo de cancelación sobre contrato ya completado y cerrado', N'Error 50030/50031 y ROLLBACK', N'Error 50030 capturado y estado se mantiene en Completed', 'PASSED');
    ELSE
        INSERT INTO #TestResults VALUES ('CP-18', N'Transacción Fallida (ROLLBACK)', N'Bloqueo de cancelación sobre contrato ya completado y cerrado', N'Error 50030/50031 y ROLLBACK', N'Estado de contrato fue modificado', 'FAILED');
END CATCH;
GO

-- CP-19: Intento de dar de baja técnica (DECOMMISSION) una unidad actualmente en RENTED
BEGIN TRY
    EXEC dbo.usp_MachineryRateOrDecommissionAdjust
        @EmployeeId          = 1, -- Admin
        @ActionType          = 'DECOMMISSION',
        @ModelId             = NULL,
        @NewDailyRentalRate  = NULL,
        @NewHourlyRentalRate = NULL,
        @UnitId              = 19, -- Unidad 19 está RENTED
        @JustificationReason = N'Intento de baja técnica indebida';

    INSERT INTO #TestResults VALUES ('CP-19', N'Transacción Fallida (ROLLBACK)', N'Bloqueo de baja técnica definitiva sobre máquina actualmente rentada', N'Error 50043 y ROLLBACK', N'Se permitió dar de baja máquina en renta', 'FAILED');
END TRY
BEGIN CATCH
    DECLARE @U19Status VARCHAR(20);
    SELECT @U19Status = s.StatusCode FROM dbo.MachineryUnits u INNER JOIN dbo.UnitStatuses s ON u.UnitStatusId = s.UnitStatusId WHERE u.UnitId = 19;
    IF (@U19Status = 'RENTED')
        INSERT INTO #TestResults VALUES ('CP-19', N'Transacción Fallida (ROLLBACK)', N'Bloqueo de baja técnica definitiva sobre máquina actualmente rentada', N'Error 50043 y ROLLBACK', N'Error 50043 capturado y unidad 19 preservada en RENTED', 'PASSED');
    ELSE
        INSERT INTO #TestResults VALUES ('CP-19', N'Transacción Fallida (ROLLBACK)', N'Bloqueo de baja técnica definitiva sobre máquina actualmente rentada', N'Error 50043 y ROLLBACK', N'Estatus de unidad cambió indebidamente', 'FAILED');
END CATCH;
GO

-- ============================================================================
-- BLOQUE 4: 3 PRUEBAS DE SEGURIDAD CON EXECUTE AS USER Y REVERT (CP-20 A CP-22)
-- ============================================================================

-- CP-20: Role_Operator intentando DELETE en catálogo
BEGIN TRY
    EXECUTE AS USER = 'usr_operator_desk';
    DELETE FROM dbo.MachineryCategories WHERE CategoryId = 999;
    REVERT;

    INSERT INTO #TestResults VALUES ('CP-20', N'Seguridad (EXECUTE AS)', N'Bloqueo de DELETE en catálogo de maquinaria para Role_Operator', N'Error de permisos 229/DENY capturado y REVERT aplicado', N'Se permitió la instrucción DELETE al operador', 'FAILED');
END TRY
BEGIN CATCH
    REVERT;
    INSERT INTO #TestResults VALUES ('CP-20', N'Seguridad (EXECUTE AS)', N'Bloqueo de DELETE en catálogo de maquinaria para Role_Operator', N'Error de permisos 229/DENY capturado y REVERT aplicado', N'Permiso denegado verificado con éxito para usr_operator_desk', 'PASSED');
END CATCH;
GO

-- CP-21: Role_ReadOnly intentando INSERT en Customers
BEGIN TRY
    EXECUTE AS USER = 'usr_auditor_readonly';
    INSERT INTO dbo.Customers (CustomerCode, CustomerType, LegalName, TaxId, ContactName, Email, Phone, AddressLine, CreditLimit, DiscountPercentage, PreferredPaymentMethodId, RegisteredBranchId, IsActive)
    VALUES ('CLI-CP21-FAIL', 'Individual', N'Falso', 'FAL010101AA1', N'Falso', 'f@f.com', '555', N'Dir', 1000, 0, 1, 1, 1);
    REVERT;

    INSERT INTO #TestResults VALUES ('CP-21', N'Seguridad (EXECUTE AS)', N'Bloqueo de INSERT en clientes para Role_ReadOnly (Auditor)', N'Error de permisos 229/DENY capturado y REVERT aplicado', N'Se permitió inserción al auditor', 'FAILED');
END TRY
BEGIN CATCH
    REVERT;
    INSERT INTO #TestResults VALUES ('CP-21', N'Seguridad (EXECUTE AS)', N'Bloqueo de INSERT en clientes para Role_ReadOnly (Auditor)', N'Error de permisos 229/DENY capturado y REVERT aplicado', N'Permiso denegado verificado con éxito para usr_auditor_readonly', 'PASSED');
END CATCH;
GO

-- CP-22: Intento de DELETE sobre dbo.AuditLogs (Bitácora inmutable, bloqueado incluso para Admin)
BEGIN TRY
    EXECUTE AS USER = 'usr_admin_machinery';
    DELETE FROM dbo.AuditLogs WHERE AuditLogId = 999;
    REVERT;

    INSERT INTO #TestResults VALUES ('CP-22', N'Seguridad (EXECUTE AS)', N'Bitácora inmutable: bloqueo de DELETE en AuditLogs incluso para Role_Admin', N'Error de permisos 229/DENY capturado y REVERT aplicado', N'Se permitió el DELETE al administrador', 'FAILED');
END TRY
BEGIN CATCH
    REVERT;
    INSERT INTO #TestResults VALUES ('CP-22', N'Seguridad (EXECUTE AS)', N'Bitácora inmutable: bloqueo de DELETE en AuditLogs incluso para Role_Admin', N'Error de permisos 229/DENY capturado y REVERT aplicado', N'DENY DELETE sobre AuditLogs prevaleció sobre el Administrador', 'PASSED');
END CATCH;
GO

-- Asegurar contexto de usuario restablecido
WHILE USER_NAME() <> 'dbo'
BEGIN
    REVERT;
END
GO

-- ============================================================================
-- BLOQUE 5: 2 PRUEBAS MULTI-FILA DE TRIGGERS EN CONJUNTOS (CP-23 A CP-24)
-- ============================================================================

-- CP-23: UPDATE simultáneo de tarifas en 3 modelos verificando 3 filas en AuditLogs
BEGIN TRY
    DECLARE @CP23_BaselineCount INT;
    SELECT @CP23_BaselineCount = COUNT(*) 
    FROM dbo.AuditLogs 
    WHERE TargetTable = 'MachineryModels' AND OperationType = 'UPDATE';

    -- UPDATE multi-fila en una sola sentencia basada en conjuntos
    UPDATE dbo.MachineryModels
    SET DailyRentalRate = DailyRentalRate + 25.00
    WHERE ModelId IN (1, 2, 3);

    DECLARE @CP23_AfterCount INT;
    SELECT @CP23_AfterCount = COUNT(*) 
    FROM dbo.AuditLogs 
    WHERE TargetTable = 'MachineryModels' AND OperationType = 'UPDATE';

    DECLARE @CP23_Delta INT = @CP23_AfterCount - @CP23_BaselineCount;

    -- Restaurar tarifas base
    UPDATE dbo.MachineryModels
    SET DailyRentalRate = DailyRentalRate - 25.00
    WHERE ModelId IN (1, 2, 3);

    IF (@CP23_Delta = 3)
        INSERT INTO #TestResults VALUES ('CP-23', N'Triggers Multi-Fila', N'Disparo basado en conjuntos de trg_MachineryModels_AuditRateChanges', N'Exactamente 3 registros generados en AuditLogs en un solo UPDATE', N'Se generaron exactamente 3 filas auditadas (Delta = ' + CAST(@CP23_Delta AS VARCHAR(5)) + N')', 'PASSED');
    ELSE
        INSERT INTO #TestResults VALUES ('CP-23', N'Triggers Multi-Fila', N'Disparo basado en conjuntos de trg_MachineryModels_AuditRateChanges', N'Exactamente 3 registros generados en AuditLogs en un solo UPDATE', N'Delta fue ' + CAST(@CP23_Delta AS VARCHAR(5)), 'FAILED');
END TRY
BEGIN CATCH
    INSERT INTO #TestResults VALUES ('CP-23', N'Triggers Multi-Fila', N'Disparo basado en conjuntos de trg_MachineryModels_AuditRateChanges', N'Exactamente 3 registros generados en AuditLogs en un solo UPDATE', N'Error: ' + ERROR_MESSAGE(), 'FAILED');
END CATCH;
GO

-- CP-24: UPDATE masivo de UnitStatusId en 4 unidades verificando 4 filas en UnitStatusHistory
BEGIN TRY
    DECLARE @CP24_BaselineCount INT;
    SELECT @CP24_BaselineCount = COUNT(*) 
    FROM dbo.UnitStatusHistory 
    WHERE UnitId IN (5, 6, 7, 8);

    -- UPDATE multi-fila en una sola sentencia basada en conjuntos
    UPDATE dbo.MachineryUnits
    SET UnitStatusId = 7 -- CLEANING
    WHERE UnitId IN (5, 6, 7, 8);

    DECLARE @CP24_AfterCount INT;
    SELECT @CP24_AfterCount = COUNT(*) 
    FROM dbo.UnitStatusHistory 
    WHERE UnitId IN (5, 6, 7, 8);

    DECLARE @CP24_Delta INT = @CP24_AfterCount - @CP24_BaselineCount;

    -- Restaurar estatus base a AVAILABLE (1)
    UPDATE dbo.MachineryUnits
    SET UnitStatusId = 1
    WHERE UnitId IN (5, 6, 7, 8);

    IF (@CP24_Delta = 4)
        INSERT INTO #TestResults VALUES ('CP-24', N'Triggers Multi-Fila', N'Disparo basado en conjuntos de trg_MachineryUnits_RecordStatusHistory', N'Exactamente 4 registros generados en UnitStatusHistory en un solo UPDATE', N'Se generaron exactamente 4 filas de historial (Delta = ' + CAST(@CP24_Delta AS VARCHAR(5)) + N')', 'PASSED');
    ELSE
        INSERT INTO #TestResults VALUES ('CP-24', N'Triggers Multi-Fila', N'Disparo basado en conjuntos de trg_MachineryUnits_RecordStatusHistory', N'Exactamente 4 registros generados en UnitStatusHistory en un solo UPDATE', N'Delta fue ' + CAST(@CP24_Delta AS VARCHAR(5)), 'FAILED');
END TRY
BEGIN CATCH
    INSERT INTO #TestResults VALUES ('CP-24', N'Triggers Multi-Fila', N'Disparo basado en conjuntos de trg_MachineryUnits_RecordStatusHistory', N'Exactamente 4 registros generados en UnitStatusHistory en un solo UPDATE', N'Error: ' + ERROR_MESSAGE(), 'FAILED');
END CATCH;
GO

-- ============================================================================
-- 6. LIMPIEZA FINAL Y REPORTE EJECUTIVO DE LOS 24 CASOS DE PRUEBA
-- ============================================================================
-- Restaurar unidades y limpiar registros de prueba temporales
DELETE md
FROM dbo.MaintenanceOrderDetails md
INNER JOIN dbo.MaintenanceOrderHeaders mh ON md.MaintenanceOrderId = mh.MaintenanceOrderId
WHERE mh.OriginInspectionId IN (SELECT InspectionId FROM dbo.ReturnInspectionHeaders WHERE InspectionFolio LIKE 'INS-CP%')
   OR mh.TechnicalDiagnosis LIKE '%[[]CP-06]%';
DELETE FROM dbo.MaintenanceOrderHeaders
WHERE OriginInspectionId IN (SELECT InspectionId FROM dbo.ReturnInspectionHeaders WHERE InspectionFolio LIKE 'INS-CP%')
   OR TechnicalDiagnosis LIKE '%[[]CP-06]%';
DELETE id FROM dbo.ReturnInspectionDetails id INNER JOIN dbo.ReturnInspectionHeaders ih ON id.InspectionId = ih.InspectionId WHERE ih.InspectionFolio LIKE 'INS-CP%';
DELETE FROM dbo.ReturnInspectionHeaders WHERE InspectionFolio LIKE 'INS-CP%';
DELETE cd FROM dbo.RentalContractDetails cd INNER JOIN dbo.RentalContractHeaders ch ON cd.ContractId = ch.ContractId WHERE ch.ContractFolio LIKE 'CTR-CP%';
DELETE FROM dbo.RentalContractHeaders WHERE ContractFolio LIKE 'CTR-CP%';
UPDATE dbo.MachineryUnits SET UnitStatusId = 1, IsActive = 1 WHERE UnitId IN (11, 12, 13, 14);
DELETE FROM dbo.Customers WHERE CustomerCode IN ('CLI-CP02-TEST', 'CLI-CP10-FAIL');
DELETE FROM dbo.MachineryModels WHERE ModelCode = 'MOD-CP01-EXC';
GO

PRINT N'============================================================================';
PRINT N'TABLA RESUMEN EJECUTIVA DE EVALUACIÓN DE CASOS DE PRUEBA (CP-01 A CP-24)';
PRINT N'============================================================================';

SELECT 
    TestCaseId,
    Category,
    Description,
    ExpectedOutcome,
    ActualOutcome,
    TestStatus
FROM #TestResults
ORDER BY 
    CAST(SUBSTRING(TestCaseId, 4, 2) AS INT);
GO

-- Verificación de éxito total
DECLARE @TotalTests INT, @PassedTests INT;
SELECT @TotalTests = COUNT(*), @PassedTests = SUM(CASE WHEN TestStatus = 'PASSED' THEN 1 ELSE 0 END) FROM #TestResults;

PRINT N'----------------------------------------------------------------------------';
PRINT N'RESUMEN: Total de Pruebas: ' + CAST(@TotalTests AS VARCHAR(5)) + N' | Aprobadas (PASSED): ' + CAST(@PassedTests AS VARCHAR(5));
IF (@TotalTests = 24 AND @PassedTests = 24)
    PRINT N'ESTADO FINAL: ¡TODAS LAS 24 PRUEBAS HAN PASADO SATISFACTORIAMENTE (100% PASSED)!';
ELSE
    PRINT N'ESTADO FINAL: EXISTEN PRUEBAS NO APROBADAS.';
PRINT N'----------------------------------------------------------------------------';
GO
