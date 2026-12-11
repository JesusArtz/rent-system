-- ============================================================================
-- PROYECTO FINAL INTEGRADOR: MachineryRentalDB
-- ARCHIVO: 02_SQL/11_Transacciones.sql
-- DESCRIPCIÓN: Demostración autónoma, ejecutable y re-ejecutable de los 4 procesos
--              transaccionales de negocio, garantizando propiedades ACID mediante
--              BEGIN TRY, BEGIN TRANSACTION, COMMIT TRANSACTION, CATCH,
--              ROLLBACK TRANSACTION, SCOPE_IDENTITY() y THROW.
-- FECHA: Octubre 2026
-- ============================================================================

USE MachineryRentalDB;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

PRINT N'============================================================================';
PRINT N'INICIANDO DEMOSTRACIÓN DE LOS 4 PROCESOS TRANSACCIONALES (ACID)';
PRINT N'============================================================================';
GO

-- ============================================================================
-- 0. LIMPIEZA PREVENTIVA DE ARTEFACTOS DEMO PREVIOS (RE-EJECUTABILIDAD IDEMPOTENTE)
-- ============================================================================
IF EXISTS (SELECT 1 FROM dbo.RentalContractHeaders WHERE ContractFolio LIKE 'CTR-TX-%')
BEGIN
    PRINT N'[Preparación] Limpiando contratos e inspecciones de ejecuciones previas de este script...';
    
    DELETE id
    FROM dbo.ReturnInspectionDetails id
    INNER JOIN dbo.ReturnInspectionHeaders ih ON id.InspectionId = ih.InspectionId
    WHERE ih.InspectionFolio LIKE 'INS-TX-%';

    DELETE FROM dbo.ReturnInspectionHeaders WHERE InspectionFolio LIKE 'INS-TX-%';

    DELETE moh
    FROM dbo.MaintenanceOrderHeaders moh
    WHERE moh.TechnicalDiagnosis LIKE '%[Demostración Transaccional]%';

    DELETE cd
    FROM dbo.RentalContractDetails cd
    INNER JOIN dbo.RentalContractHeaders ch ON cd.ContractId = ch.ContractId
    WHERE ch.ContractFolio LIKE 'CTR-TX-%';

    DELETE FROM dbo.RentalContractHeaders WHERE ContractFolio LIKE 'CTR-TX-%';

    -- Restaurar unidades de demo a AVAILABLE si quedaron afectadas
    UPDATE dbo.MachineryUnits 
    SET UnitStatusId = 1, IsActive = 1 
    WHERE UnitId IN (11, 12, 13, 14);
END
GO

-- ============================================================================
-- PROCESO TRANSACCIONAL 1: APERTURA DE CONTRATO DE RENTA MAESTRO-DETALLE
-- Objeto: Demostración explícita con BEGIN TRANSACTION, COMMIT, ROLLBACK, SCOPE_IDENTITY() y THROW
-- Casos: (1A) Ejecución exitosa con COMMIT y cambio de unidades a RENTED.
--        (1B) Provocación controlada de fallo con ROLLBACK demostrado.
-- ============================================================================
PRINT N'----------------------------------------------------------------------------';
PRINT N'PROCESO 1: Apertura de Contrato Maestro-Detalle y Bloqueo de Unidades';
PRINT N'----------------------------------------------------------------------------';
GO

-- 1A: EJECUCIÓN EXITOSA (COMMIT TRANSACTION)
DECLARE @Tx1_ContractId INT = NULL;
DECLARE @Tx1_UnitId1 INT = 14; -- UNI-VAL-014 (Disponible)
DECLARE @Tx1_UnitId2 INT = 13; -- UNI-QRO-013 (Disponible)

BEGIN TRY
    BEGIN TRANSACTION;

    PRINT N'[Proceso 1A] Validando disponibilidad y límite de crédito del cliente...';
    
    IF NOT EXISTS (
        SELECT 1 FROM dbo.MachineryUnits u 
        INNER JOIN dbo.UnitStatuses s ON u.UnitStatusId = s.UnitStatusId 
        WHERE u.UnitId = @Tx1_UnitId1 AND u.IsActive = 1 AND s.StatusCode = 'AVAILABLE'
    )
    BEGIN
        THROW 50012, N'Error 50012: La unidad 1 no se encuentra disponible en patio para renta.', 1;
    END

    -- 1. Insertar Encabezado Maestro
    INSERT INTO dbo.RentalContractHeaders (
        ContractFolio, CustomerId, BranchId, EmployeeId, PaymentMethodId,
        ContractDate, ScheduledStartDate, ScheduledEndDate, ActualClosedDate,
        DeliveryAddress, DeliveryDistanceKm, TransportFee, DepositAmount,
        SubtotalAmount, DiscountAmount, TaxAmount, AdditionalChargesAmount, TotalAmount,
        ContractStatus, CancellationReason, Notes, ApprovedBySupervisorId
    )
    VALUES (
        'CTR-TX-0001', 1, 1, 5, 2,
        SYSDATETIME(), '2026-11-01', '2026-11-10', NULL,
        N'Av. Paseo de la Reforma 505, Cuauhtémoc, CDMX', 18.00, 810.00, 75000.00,
        96000.00, 14400.00, 13056.00, 0.00, 95466.00,
        'Active', NULL, N'[Demostración Transaccional 1A] Contrato con transacción explícita', 4
    );

    SET @Tx1_ContractId = SCOPE_IDENTITY();
    PRINT N'[Proceso 1A] Encabezado insertado con SCOPE_IDENTITY(): ' + CAST(@Tx1_ContractId AS VARCHAR(10));

    -- 2. Insertar Primera Unidad Detalle
    INSERT INTO dbo.RentalContractDetails (
        ContractId, UnitId, RentalDays, AppliedDailyRate, IncludedHoursPerDay,
        StartHourMeter, EndHourMeter, DispatchedFuelLiters, LineDepositAmount,
        LineSubtotal, IsReturned
    )
    VALUES (
        @Tx1_ContractId, @Tx1_UnitId1, 10, 6800.00, 8.00,
        330.00, NULL, 300.00, 45000.00,
        68000.00, 0
    );

    -- 3. Insertar Segunda Unidad Detalle (Suplementaria)
    INSERT INTO dbo.RentalContractDetails (
        ContractId, UnitId, RentalDays, AppliedDailyRate, IncludedHoursPerDay,
        StartHourMeter, EndHourMeter, DispatchedFuelLiters, LineDepositAmount,
        LineSubtotal, IsReturned
    )
    VALUES (
        @Tx1_ContractId, @Tx1_UnitId2, 10, 2800.00, 8.00,
        130.00, NULL, 75.00, 30000.00,
        28000.00, 0
    );

    -- 4. Actualizar estado de ambas unidades a RENTED (3)
    UPDATE dbo.MachineryUnits 
    SET UnitStatusId = 3 
    WHERE UnitId IN (@Tx1_UnitId1, @Tx1_UnitId2);

    COMMIT TRANSACTION;
    PRINT N'[Proceso 1A] RESULTADO: COMMIT TRANSACTION ejecutado exitosamente.';

    -- Verificación de estado de las unidades
    DECLARE @StatusU1 VARCHAR(20), @StatusU2 VARCHAR(20);
    SELECT @StatusU1 = s.StatusCode FROM dbo.MachineryUnits u INNER JOIN dbo.UnitStatuses s ON u.UnitStatusId = s.UnitStatusId WHERE u.UnitId = @Tx1_UnitId1;
    SELECT @StatusU2 = s.StatusCode FROM dbo.MachineryUnits u INNER JOIN dbo.UnitStatuses s ON u.UnitStatusId = s.UnitStatusId WHERE u.UnitId = @Tx1_UnitId2;

    PRINT N'[Proceso 1A - Verificación] Unidad 14 Estado: ' + @StatusU1 + N' | Unidad 13 Estado: ' + @StatusU2;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 
        ROLLBACK TRANSACTION;
    PRINT N'[Proceso 1A] ERROR INESPERADO: ' + ERROR_MESSAGE();
    THROW;
END CATCH;
GO

-- 1B: PROVOCACIÓN CONTROLADA DE FALLO (ROLLBACK TRANSACTION DEMOSTRADO)
-- Intento de rentar la unidad 14 que ya se encuentra en estatus RENTED en el contrato previo
DECLARE @Tx1_FailContractId INT = NULL;

BEGIN TRY
    BEGIN TRANSACTION;

    PRINT N'[Proceso 1B] Intentando crear contrato CTR-TX-FAIL con unidad ya rentada (UnitId = 14)...';

    -- Validación explícita de disponibilidad
    IF EXISTS (
        SELECT 1 
        FROM dbo.MachineryUnits u 
        INNER JOIN dbo.UnitStatuses s ON u.UnitStatusId = s.UnitStatusId 
        WHERE u.UnitId = 14 AND s.StatusCode <> 'AVAILABLE'
    )
    BEGIN
        THROW 50012, N'Error 50012: La unidad solicitada no está disponible en patio (se encuentra actualmente en estatus RENTED).', 1;
    END

    -- Esta línea no debe alcanzarse
    INSERT INTO dbo.RentalContractHeaders (
        ContractFolio, CustomerId, BranchId, EmployeeId, PaymentMethodId,
        ContractDate, ScheduledStartDate, ScheduledEndDate, DeliveryAddress,
        DeliveryDistanceKm, TransportFee, DepositAmount, SubtotalAmount,
        DiscountAmount, TaxAmount, AdditionalChargesAmount, TotalAmount,
        ContractStatus, ApprovedBySupervisorId
    )
    VALUES (
        'CTR-TX-FAIL', 2, 1, 5, 2,
        SYSDATETIME(), '2026-11-05', '2026-11-15', N'Lugar Fallo',
        10.00, 450.00, 20000.00, 30000.00,
        0.00, 4800.00, 0.00, 35250.00,
        'Active', 4
    );

    SET @Tx1_FailContractId = SCOPE_IDENTITY();

    COMMIT TRANSACTION;
    PRINT N'[Proceso 1B] ERROR: La transacción debió abortar pero ejecutó COMMIT.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 
        ROLLBACK TRANSACTION;

    PRINT N'[Proceso 1B - Verificación ROLLBACK] Excepción capturada: ' + ERROR_MESSAGE();
    
    -- Verificar que no se insertó el contrato en la base de datos
    IF NOT EXISTS (SELECT 1 FROM dbo.RentalContractHeaders WHERE ContractFolio = 'CTR-TX-FAIL')
        PRINT N'[Proceso 1B] RESULTADO: ÉXITO TOTAL - ROLLBACK TRANSACTION verificado (sin registro fantasma CTR-TX-FAIL).';
    ELSE
        PRINT N'[Proceso 1B] ERROR: Se encontró registro fantasma.';
END CATCH;
GO

-- ============================================================================
-- PROCESO TRANSACCIONAL 2: INSPECCIÓN DE RETORNO, RECARGOS Y TALLER AUTOMÁTICO
-- Objeto: Demostración de cierre de línea, cálculo de recargos y apertura de orden en taller
-- Casos: (2A) Devolución con daño grave, alta en ReturnInspectionHeaders,
--             cálculo de recargos, cambio de unidad a MAINT_CORR y orden en taller.
--        (2B) Provocación controlada de fallo por horómetro retrógrado con ROLLBACK.
-- ============================================================================
PRINT N'----------------------------------------------------------------------------';
PRINT N'PROCESO 2: Inspección de Retorno y Apertura Automática de Orden de Taller';
PRINT N'----------------------------------------------------------------------------';
GO

-- 2A: EJECUCIÓN EXITOSA CON DAÑO SEVERO (COMMIT TRANSACTION)
DECLARE @Tx2_ContractId INT;
SELECT @Tx2_ContractId = ContractId FROM dbo.RentalContractHeaders WHERE ContractFolio = 'CTR-TX-0001';
DECLARE @Tx2_InspectionId INT = NULL;
DECLARE @Tx2_MaintOrderId INT = NULL;

BEGIN TRY
    BEGIN TRANSACTION;

    PRINT N'[Proceso 2A] Registrando inspección de retorno para Unidad 14 con daño mayor...';

    -- 1. Insertar Encabezado de Inspección
    INSERT INTO dbo.ReturnInspectionHeaders (
        InspectionFolio, ContractId, BranchId, InspectorEmployeeId,
        InspectionDate, LateReturnDays, LateReturnPenaltyAmount,
        TotalFuelDeficitLiters, FuelRefillChargeAmount, TotalDamageChargeAmount,
        TotalExtraChargeAmount, DepositRefundedAmount, InspectionResultStatus,
        InspectorComments
    )
    VALUES (
        'INS-TX-0001', @Tx2_ContractId, 1, 5,
        SYSDATETIME(), 0, 0.00,
        50.00, 1325.00, 18500.00,
        19825.00, 25175.00, 'RequiresMaintenance',
        N'[Demostración Transaccional] Inspección con internamiento en taller'
    );

    SET @Tx2_InspectionId = SCOPE_IDENTITY();
    PRINT N'[Proceso 2A] Encabezado de Inspección generado con ID: ' + CAST(@Tx2_InspectionId AS VARCHAR(10));

    -- 2. Insertar Detalle de Daños
    INSERT INTO dbo.ReturnInspectionDetails (
        InspectionId, UnitId, SeverityLevelId, ReturnedHourMeter,
        HoursUsed, ExcessHours, ExcessHoursCharge, ReturnedFuelLiters,
        FuelDeficitLiters, ReturnedOdometerKm, DamageDescription,
        EstimatedRepairCost, TotalLineExtraCharge, SendToMaintenance
    )
    VALUES (
        @Tx2_InspectionId, 14, 3, 350.00,
        20.00, 0.00, 0.00, 250.00,
        50.00, 0.00, N'[Demostración Transaccional] Falla en sellos de pistón de levante y fisura en vástago',
        18500.00, 19825.00, 1
    );

    -- 3. Marcar línea de contrato como devuelta
    UPDATE dbo.RentalContractDetails
    SET IsReturned   = 1,
        EndHourMeter = 350.00
    WHERE ContractId = @Tx2_ContractId AND UnitId = 14;

    -- 4. Generar Orden de Mantenimiento Correctivo Automática en Taller
    INSERT INTO dbo.MaintenanceOrderHeaders (
        OrderFolio, UnitId, MaintenanceTypeId, TechnicianEmployeeId,
        SupplierId, OriginInspectionId, OpenedDate, ScheduledCompletionDate,
        ActualCompletionDate, HourMeterAtEntry, HourMeterAtExit,
        LaborCost, PartsCost, TotalMaintenanceCost, OrderStatus,
        TechnicalDiagnosis
    )
    VALUES (
        'ORD-TX-0001', 14, 6, 5,
        NULL, @Tx2_InspectionId, SYSDATETIME(), DATEADD(DAY, 5, CAST(SYSDATETIME() AS DATE)),
        NULL, 350.00, NULL,
        3500.00, 15000.00, 18500.00, 'Open',
        N'[Demostración Transaccional] Reparación de cilindro hidráulico por siniestro en obra'
    );

    SET @Tx2_MaintOrderId = SCOPE_IDENTITY();
    PRINT N'[Proceso 2A] Orden de Mantenimiento generada con ID: ' + CAST(@Tx2_MaintOrderId AS VARCHAR(10));

    -- 5. Cambiar estatus de la unidad a MAINT_CORR (6)
    UPDATE dbo.MachineryUnits
    SET UnitStatusId = 6,
        CurrentHourMeter = 350.00,
        CurrentFuelLevelLiters = 250.00
    WHERE UnitId = 14;

    COMMIT TRANSACTION;
    PRINT N'[Proceso 2A] RESULTADO: COMMIT TRANSACTION ejecutado exitosamente.';

    -- Verificación de estado de la unidad
    DECLARE @Unit14Status VARCHAR(20);
    SELECT @Unit14Status = s.StatusCode FROM dbo.MachineryUnits u INNER JOIN dbo.UnitStatuses s ON u.UnitStatusId = s.UnitStatusId WHERE u.UnitId = 14;
    PRINT N'[Proceso 2A - Verificación] Estatus de Unidad 14: ' + @Unit14Status + N' (Esperado: MAINT_CORR)';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 
        ROLLBACK TRANSACTION;
    PRINT N'[Proceso 2A] ERROR INESPERADO: ' + ERROR_MESSAGE();
    THROW;
END CATCH;
GO

-- 2B: PROVOCACIÓN CONTROLADA DE FALLO (ROLLBACK POR HORÓMETRO INVÁLIDO)
DECLARE @Tx2_ContractId INT;
SELECT @Tx2_ContractId = ContractId FROM dbo.RentalContractHeaders WHERE ContractFolio = 'CTR-TX-0001';
DECLARE @Tx2_ReturnedHourMeter DECIMAL(10,2) = 50.00; -- Menor a StartHourMeter (130.00)

BEGIN TRY
    BEGIN TRANSACTION;

    PRINT N'[Proceso 2B] Intentando registrar devolución con horómetro inválido (50.00 < 130.00)...';

    DECLARE @StartHourMeter DECIMAL(10,2);
    SELECT @StartHourMeter = StartHourMeter 
    FROM dbo.RentalContractDetails 
    WHERE ContractId = @Tx2_ContractId AND UnitId = 13;

    IF (@Tx2_ReturnedHourMeter < @StartHourMeter)
    BEGIN
        THROW 50021, N'Error 50021: El horómetro de devolución no puede ser inferior al horómetro inicial despachado.', 1;
    END

    -- Esta sección no debe ejecutarse
    INSERT INTO dbo.ReturnInspectionHeaders (
        InspectionFolio, ContractId, BranchId, InspectorEmployeeId,
        InspectionDate, LateReturnDays, LateReturnPenaltyAmount,
        TotalFuelDeficitLiters, FuelRefillChargeAmount, TotalDamageChargeAmount,
        TotalExtraChargeAmount, DepositRefundedAmount, InspectionResultStatus
    )
    VALUES (
        'INS-TX-FAIL', @Tx2_ContractId, 1, 5,
        SYSDATETIME(), 0, 0.00, 0.00, 0.00, 0.00, 0.00, 0.00, 'ApprovedClean'
    );

    COMMIT TRANSACTION;
    PRINT N'[Proceso 2B] ERROR: La transacción debió abortar pero ejecutó COMMIT.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 
        ROLLBACK TRANSACTION;

    PRINT N'[Proceso 2B - Verificación ROLLBACK] Excepción capturada: ' + ERROR_MESSAGE();

    IF NOT EXISTS (SELECT 1 FROM dbo.ReturnInspectionHeaders WHERE InspectionFolio = 'INS-TX-FAIL')
        PRINT N'[Proceso 2B] RESULTADO: ÉXITO TOTAL - ROLLBACK TRANSACTION verificado (sin registro fantasma INS-TX-FAIL).';
    ELSE
        PRINT N'[Proceso 2B] ERROR: Se encontró inspección fantasma.';
END CATCH;
GO

-- ============================================================================
-- PROCESO TRANSACCIONAL 3: CANCELACIÓN DE CONTRATO Y LIBERACIÓN DE FLOTA
-- Objeto: Demostración de actualización a Cancelled, liberación de flota a AVAILABLE y auditoría
-- Casos: (3A) Cancelación exitosa de contrato activo sin devoluciones con COMMIT.
--        (3B) Bloqueo de cancelación sobre contrato ya completado con ROLLBACK.
-- ============================================================================
PRINT N'----------------------------------------------------------------------------';
PRINT N'PROCESO 3: Cancelación Formal de Contrato y Liberación de Flota';
PRINT N'----------------------------------------------------------------------------';
GO

-- 3A: CANCELACIÓN EXITOSA (COMMIT TRANSACTION)
DECLARE @Tx3_ContractId INT = NULL;
DECLARE @Tx3_UnitId INT = 11; -- UNI-GDL-011 (Disponible)

BEGIN TRY
    -- Primero creamos un contrato temporal activo
    UPDATE dbo.MachineryUnits SET UnitStatusId = 1 WHERE UnitId = @Tx3_UnitId;

    INSERT INTO dbo.RentalContractHeaders (
        ContractFolio, CustomerId, BranchId, EmployeeId, PaymentMethodId,
        ContractDate, ScheduledStartDate, ScheduledEndDate, DeliveryAddress,
        DeliveryDistanceKm, TransportFee, DepositAmount, SubtotalAmount,
        DiscountAmount, TaxAmount, AdditionalChargesAmount, TotalAmount,
        ContractStatus, ApprovedBySupervisorId, Notes
    )
    VALUES (
        'CTR-TX-0003', 3, 1, 5, 2,
        SYSDATETIME(), '2026-11-15', '2026-11-25', N'Zona Industrial Vallejo, CDMX',
        12.00, 540.00, 15000.00, 21000.00,
        2100.00, 3024.00, 0.00, 22464.00,
        'Active', 4, N'Contrato temporal para prueba transaccional de cancelación'
    );
    SET @Tx3_ContractId = SCOPE_IDENTITY();

    INSERT INTO dbo.RentalContractDetails (
        ContractId, UnitId, RentalDays, AppliedDailyRate, IncludedHoursPerDay,
        StartHourMeter, EndHourMeter, DispatchedFuelLiters, LineDepositAmount,
        LineSubtotal, IsReturned
    )
    VALUES (
        @Tx3_ContractId, @Tx3_UnitId, 10, 2100.00, 8.00,
        450.00, NULL, 280.00, 15000.00,
        21000.00, 0
    );

    UPDATE dbo.MachineryUnits SET UnitStatusId = 3 WHERE UnitId = @Tx3_UnitId;

    -- INICIO DE LA TRANSACCIÓN DE CANCELACIÓN FORMAL
    BEGIN TRANSACTION;

    PRINT N'[Proceso 3A] Cancelando formalmente contrato ID: ' + CAST(@Tx3_ContractId AS VARCHAR(10)) + N'...';

    -- Validar que no tenga devoluciones procesadas
    IF EXISTS (SELECT 1 FROM dbo.RentalContractDetails WHERE ContractId = @Tx3_ContractId AND IsReturned = 1)
    BEGIN
        THROW 50031, N'Error 50031: No se puede cancelar el contrato porque ya cuenta con unidades devueltas.', 1;
    END

    -- 1. Actualizar estado del contrato a Cancelled
    UPDATE dbo.RentalContractHeaders
    SET ContractStatus     = 'Cancelled',
        CancellationReason = N'[Demostración Transaccional 3A] Cancelación acordada por suspensión de obra civil',
        ActualClosedDate   = SYSDATETIME()
    WHERE ContractId = @Tx3_ContractId;

    -- 2. Liberar todas las unidades del contrato a AVAILABLE (1)
    UPDATE u
    SET u.UnitStatusId = 1
    FROM dbo.MachineryUnits u
    INNER JOIN dbo.RentalContractDetails d ON u.UnitId = d.UnitId
    WHERE d.ContractId = @Tx3_ContractId;

    -- 3. Registrar evento en bitácora inmutable de auditoría
    INSERT INTO dbo.AuditLogs (
        EventDateTime, SqlLoginName, EmployeeId, TargetTable,
        OperationType, AffectedRecordId, OldValues, NewValues, HostName
    )
    VALUES (
        SYSDATETIME(), SUSER_SNAME(), 4, N'RentalContractHeaders',
        'CANCELLATION', CAST(@Tx3_ContractId AS VARCHAR(50)),
        N'ContractStatus=Active',
        N'ContractStatus=Cancelled; Motivo=Cancelación acordada por suspensión de obra civil',
        HOST_NAME()
    );

    COMMIT TRANSACTION;
    PRINT N'[Proceso 3A] RESULTADO: COMMIT TRANSACTION ejecutado exitosamente.';

    -- Verificación de estado del contrato y unidad
    DECLARE @ContractStatus VARCHAR(20);
    DECLARE @Unit11Status VARCHAR(20);
    SELECT @ContractStatus = ContractStatus FROM dbo.RentalContractHeaders WHERE ContractId = @Tx3_ContractId;
    SELECT @Unit11Status = s.StatusCode FROM dbo.MachineryUnits u INNER JOIN dbo.UnitStatuses s ON u.UnitStatusId = s.UnitStatusId WHERE u.UnitId = @Tx3_UnitId;

    PRINT N'[Proceso 3A - Verificación] Estado de Contrato: ' + @ContractStatus + N' | Unidad 11 Estado: ' + @Unit11Status;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 
        ROLLBACK TRANSACTION;
    PRINT N'[Proceso 3A] ERROR INESPERADO: ' + ERROR_MESSAGE();
    THROW;
END CATCH;
GO

-- 3B: PROVOCACIÓN CONTROLADA DE FALLO (BLOQUEO DE CANCELACIÓN EN CONTRATO COMPLETADO)
BEGIN TRY
    BEGIN TRANSACTION;

    PRINT N'[Proceso 3B] Intentando cancelar ContractId = 1 (Contrato en estatus Completed)...';

    IF EXISTS (
        SELECT 1 
        FROM dbo.RentalContractHeaders 
        WHERE ContractId = 1 AND ContractStatus = 'Completed'
    )
    BEGIN
        THROW 50030, N'Error 50030: El contrato no existe o no se encuentra en estado cancelable (sólo Borrador o Activo).', 1;
    END

    -- Esta sección no debe ejecutarse
    UPDATE dbo.RentalContractHeaders
    SET ContractStatus = 'Cancelled'
    WHERE ContractId = 1;

    COMMIT TRANSACTION;
    PRINT N'[Proceso 3B] ERROR: La transacción debió abortar pero ejecutó COMMIT.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 
        ROLLBACK TRANSACTION;

    PRINT N'[Proceso 3B - Verificación ROLLBACK] Excepción capturada: ' + ERROR_MESSAGE();

    DECLARE @Contract1Status VARCHAR(20);
    SELECT @Contract1Status = ContractStatus FROM dbo.RentalContractHeaders WHERE ContractId = 1;

    IF (@Contract1Status = 'Completed')
        PRINT N'[Proceso 3B] RESULTADO: ÉXITO TOTAL - La regla impidió la cancelación (Estado permanece Completed).';
    ELSE
        PRINT N'[Proceso 3B] ERROR: El estado del contrato fue alterado.';
END CATCH;
GO

-- ============================================================================
-- PROCESO TRANSACCIONAL 4: AJUSTES ADMINISTRATIVOS Y GOBERNANZA DE FLOTA
-- Objeto: Demostración de ajuste tarifario gobernado y baja técnica de unidades
-- Casos: (4A) Ajuste de tarifa diaria dentro del rango regulado (±25%) con COMMIT.
--        (4B) Bloqueo por ajuste superior al 25% y por baja de unidad rentada con ROLLBACK.
-- ============================================================================
PRINT N'----------------------------------------------------------------------------';
PRINT N'PROCESO 4: Ajuste Tarifario Gobernado y Baja Técnica de Maquinaria';
PRINT N'----------------------------------------------------------------------------';
GO

-- 4A: AJUSTE EXITOSO DENTRO DE TOLERANCIA (COMMIT TRANSACTION)
DECLARE @Tx4_ModelId INT = 1; -- CAT 320D3 (Tarifa actual = 7800.00)
DECLARE @Tx4_OriginalRate DECIMAL(18,2);
SELECT @Tx4_OriginalRate = DailyRentalRate FROM dbo.MachineryModels WHERE ModelId = @Tx4_ModelId;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @Tx4_NewRate DECIMAL(18,2) = ROUND(@Tx4_OriginalRate * 1.10, 2); -- +10%
    PRINT N'[Proceso 4A] Aplicando ajuste de tarifa gobernado (+10%) a modelo 1...';

    -- 1. Actualizar tarifa de modelo
    UPDATE dbo.MachineryModels
    SET DailyRentalRate = @Tx4_NewRate
    WHERE ModelId = @Tx4_ModelId;

    -- 2. Registrar en bitácora de auditoría
    INSERT INTO dbo.AuditLogs (
        EventDateTime, SqlLoginName, EmployeeId, TargetTable,
        OperationType, AffectedRecordId, OldValues, NewValues, HostName
    )
    VALUES (
        SYSDATETIME(), SUSER_SNAME(), 4, N'MachineryModels',
        'ADJUSTMENT', CAST(@Tx4_ModelId AS VARCHAR(50)),
        CONCAT(N'DailyRentalRate=', @Tx4_OriginalRate),
        CONCAT(N'DailyRentalRate=', @Tx4_NewRate, N'; Justificacion=Ajuste tarifario estacional por alta demanda'),
        HOST_NAME()
    );

    COMMIT TRANSACTION;
    PRINT N'[Proceso 4A] RESULTADO: COMMIT TRANSACTION ejecutado exitosamente.';

    -- Restaurar tarifa original para preservar estado determinista
    UPDATE dbo.MachineryModels SET DailyRentalRate = @Tx4_OriginalRate WHERE ModelId = @Tx4_ModelId;
    PRINT N'[Proceso 4A] Tarifa restaurada a su valor base: ' + CAST(@Tx4_OriginalRate AS VARCHAR(15));
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 
        ROLLBACK TRANSACTION;
    PRINT N'[Proceso 4A] ERROR INESPERADO: ' + ERROR_MESSAGE();
    THROW;
END CATCH;
GO

-- 4B: PROVOCACIÓN CONTROLADA DE FALLOS (ROLLBACK)
-- Fallo 1: Ajuste del 60% excede el tope de ±25% -> THROW 50042
BEGIN TRY
    BEGIN TRANSACTION;

    PRINT N'[Proceso 4B.1] Intentando ajuste de tarifa superior a 25% (60% de incremento)...';

    DECLARE @CurrentRate DECIMAL(18,2);
    SELECT @CurrentRate = DailyRentalRate FROM dbo.MachineryModels WHERE ModelId = 1;
    DECLARE @AbusiveRate DECIMAL(18,2) = 12500.00;

    DECLARE @DiffPct DECIMAL(10,4);
    SET @DiffPct = ABS((@AbusiveRate - @CurrentRate) / @CurrentRate) * 100.0;

    IF (@DiffPct > 25.00)
    BEGIN
        THROW 50042, N'Error 50042: El ajuste de tarifa excede el porcentaje máximo permitido (±25%).', 1;
    END

    UPDATE dbo.MachineryModels SET DailyRentalRate = @AbusiveRate WHERE ModelId = 1;

    COMMIT TRANSACTION;
    PRINT N'[Proceso 4B.1] ERROR: La transacción debió abortar por ajuste abusivo.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 
        ROLLBACK TRANSACTION;

    PRINT N'[Proceso 4B.1 - Verificación ROLLBACK] Excepción capturada: ' + ERROR_MESSAGE();
    PRINT N'[Proceso 4B.1] RESULTADO: ÉXITO - Se bloqueó el ajuste tarifario por superar el tope de ±25%.';
END CATCH;
GO

-- Fallo 2: Intento de dar de baja técnica una unidad que está RENTED -> THROW 50043
BEGIN TRY
    BEGIN TRANSACTION;

    PRINT N'[Proceso 4B.2] Intentando dar de baja técnica UnitId = 19 (En renta activa RENTED)...';

    IF EXISTS (
        SELECT 1 
        FROM dbo.MachineryUnits u 
        INNER JOIN dbo.UnitStatuses s ON u.UnitStatusId = s.UnitStatusId 
        WHERE u.UnitId = 19 AND s.StatusCode = 'RENTED'
    )
    BEGIN
        THROW 50043, N'Error 50043: No se puede dar de baja una unidad que se encuentra actualmente en estatus de renta activa.', 1;
    END

    UPDATE dbo.MachineryUnits SET UnitStatusId = 10, IsActive = 0 WHERE UnitId = 19;

    COMMIT TRANSACTION;
    PRINT N'[Proceso 4B.2] ERROR: La baja técnica debió ser abortada.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 
        ROLLBACK TRANSACTION;

    PRINT N'[Proceso 4B.2 - Verificación ROLLBACK] Excepción capturada: ' + ERROR_MESSAGE();

    DECLARE @Unit19Status VARCHAR(20);
    SELECT @Unit19Status = s.StatusCode FROM dbo.MachineryUnits u INNER JOIN dbo.UnitStatuses s ON u.UnitStatusId = s.UnitStatusId WHERE u.UnitId = 19;

    IF (@Unit19Status = 'RENTED')
        PRINT N'[Proceso 4B.2] RESULTADO: ÉXITO TOTAL - La baja fue impedida por ROLLBACK (Unidad 19 permanece RENTED).';
    ELSE
        PRINT N'[Proceso 4B.2] ERROR: La unidad no mantuvo su estatus.';
END CATCH;
GO

-- ============================================================================
-- RESTAURACIÓN FINAL Y LIMPIEZA DE ARTEFACTOS DEMO
-- Garantiza que el script pueda ejecutarse repetidamente y que 12_Pruebas.sql
-- encuentre la base de datos limpia de colisiones.
-- ============================================================================
PRINT N'----------------------------------------------------------------------------';
PRINT N'Restaurando estado de unidades demo a AVAILABLE para suite de pruebas...';
DELETE md
FROM dbo.MaintenanceOrderDetails md
INNER JOIN dbo.MaintenanceOrderHeaders mh ON md.MaintenanceOrderId = mh.MaintenanceOrderId
WHERE mh.OrderFolio LIKE 'ORD-TX-%';

DELETE FROM dbo.MaintenanceOrderHeaders WHERE OrderFolio LIKE 'ORD-TX-%';

DELETE id
FROM dbo.ReturnInspectionDetails id
INNER JOIN dbo.ReturnInspectionHeaders ih ON id.InspectionId = ih.InspectionId
WHERE ih.InspectionFolio LIKE 'INS-TX-%';

DELETE FROM dbo.ReturnInspectionHeaders WHERE InspectionFolio LIKE 'INS-TX-%';

DELETE cd
FROM dbo.RentalContractDetails cd
INNER JOIN dbo.RentalContractHeaders ch ON cd.ContractId = ch.ContractId
WHERE ch.ContractFolio LIKE 'CTR-TX-%';

DELETE FROM dbo.RentalContractHeaders WHERE ContractFolio LIKE 'CTR-TX-%';

UPDATE dbo.MachineryUnits 
SET UnitStatusId = 1, IsActive = 1 
WHERE UnitId IN (11, 12, 13, 14);

PRINT N'============================================================================';
PRINT N'DEMOSTRACIÓN DE LOS 4 PROCESOS TRANSACCIONALES FINALIZADA CON ÉXITO';
PRINT N'============================================================================';
GO
