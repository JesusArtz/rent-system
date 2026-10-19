-- ============================================================================
-- PROYECTO FINAL INTEGRADOR: MachineryRentalDB
-- ARCHIVO: 02_SQL/10_Triggers.sql
-- DESCRIPCIÓN: Implementación de los 4 Triggers multi-fila basados en conjuntos
--              (SET-BASED) para auditoría automática, historial de estados
--              y validación de elegibilidad de maquinaria con regla anti-bloqueo.
-- TAREA: TAREA 2.5 - Sprint 2
-- AUTOR: Subagente 2B (Transactional SQL & Stored Procedures/Triggers Lead)
-- FECHA: Octubre 2026
-- ============================================================================

USE MachineryRentalDB;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

PRINT N'Iniciando compilación de los 4 Triggers en MachineryRentalDB...';
GO

-- ============================================================================
-- TRIGGER 1: dbo.trg_MachineryModels_AuditRateChanges
-- Tipo: AFTER UPDATE en dbo.MachineryModels
-- Propósito: Auditoría automática en AuditLogs ante cambios de tarifas y depósito.
-- Características: 100% basado en conjuntos, procesa múltiples filas simultáneas.
-- ============================================================================
CREATE OR ALTER TRIGGER dbo.trg_MachineryModels_AuditRateChanges
ON dbo.MachineryModels
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    -- Registrar únicamente filas donde cambien DailyRentalRate, HourlyRentalRate o SecurityDepositAmount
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
    SELECT 
        SYSDATETIME(),
        SUSER_SNAME(),
        NULL,
        N'MachineryModels',
        'UPDATE',
        CAST(i.ModelId AS VARCHAR(50)),
        CONCAT(
            N'DailyRentalRate=', d.DailyRentalRate,
            N'; HourlyRentalRate=', d.HourlyRentalRate,
            N'; SecurityDepositAmount=', d.SecurityDepositAmount
        ),
        CONCAT(
            N'DailyRentalRate=', i.DailyRentalRate,
            N'; HourlyRentalRate=', i.HourlyRentalRate,
            N'; SecurityDepositAmount=', i.SecurityDepositAmount
        ),
        HOST_NAME()
    FROM inserted i
    INNER JOIN deleted d ON i.ModelId = d.ModelId
    WHERE i.DailyRentalRate <> d.DailyRentalRate
       OR i.HourlyRentalRate <> d.HourlyRentalRate
       OR i.SecurityDepositAmount <> d.SecurityDepositAmount;
END;
GO
PRINT N'[Trigger 1/4] dbo.trg_MachineryModels_AuditRateChanges compilado.';
GO

-- ============================================================================
-- TRIGGER 2: dbo.trg_Customers_AuditCreditAndStatusChanges
-- Tipo: AFTER UPDATE en dbo.Customers
-- Propósito: Auditoría automática en AuditLogs ante modificaciones de límite de
--            crédito, porcentaje de descuento comercial o estado de activación.
-- Características: Multi-fila basado en conjuntos (inserted / deleted).
-- ============================================================================
CREATE OR ALTER TRIGGER dbo.trg_Customers_AuditCreditAndStatusChanges
ON dbo.Customers
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    -- Registrar únicamente filas donde cambie CreditLimit, DiscountPercentage o IsActive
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
    SELECT 
        SYSDATETIME(),
        SUSER_SNAME(),
        NULL,
        N'Customers',
        'UPDATE',
        CAST(i.CustomerId AS VARCHAR(50)),
        CONCAT(
            N'CreditLimit=', d.CreditLimit,
            N'; DiscountPercentage=', d.DiscountPercentage,
            N'; IsActive=', d.IsActive
        ),
        CONCAT(
            N'CreditLimit=', i.CreditLimit,
            N'; DiscountPercentage=', i.DiscountPercentage,
            N'; IsActive=', i.IsActive
        ),
        HOST_NAME()
    FROM inserted i
    INNER JOIN deleted d ON i.CustomerId = d.CustomerId
    WHERE i.CreditLimit <> d.CreditLimit
       OR i.DiscountPercentage <> d.DiscountPercentage
       OR i.IsActive <> d.IsActive;
END;
GO
PRINT N'[Trigger 2/4] dbo.trg_Customers_AuditCreditAndStatusChanges compilado.';
GO

-- ============================================================================
-- TRIGGER 3: dbo.trg_MachineryUnits_RecordStatusHistory
-- Tipo: AFTER INSERT, UPDATE en dbo.MachineryUnits
-- Propósito: Trazabilidad integral de estados en dbo.UnitStatusHistory.
--            Registra altas iniciales y transiciones de estado operativo.
-- Características: Multi-fila, captura horómetro al momento del cambio.
-- ============================================================================
CREATE OR ALTER TRIGGER dbo.trg_MachineryUnits_RecordStatusHistory
ON dbo.MachineryUnits
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    -- Registrar altas (INSERT donde deleted no existe) y cambios de estado (UPDATE donde NewStatus <> OldStatus)
    INSERT INTO dbo.UnitStatusHistory (
        UnitId,
        PreviousStatusId,
        NewStatusId,
        ChangedByEmployeeId,
        ChangedAt,
        HourMeterSnapshot,
        ChangeReason
    )
    SELECT 
        i.UnitId,
        d.UnitStatusId AS PreviousStatusId,
        i.UnitStatusId AS NewStatusId,
        NULL AS ChangedByEmployeeId,
        SYSDATETIME() AS ChangedAt,
        i.CurrentHourMeter AS HourMeterSnapshot,
        CASE 
            WHEN d.UnitId IS NULL THEN N'Alta inicial de unidad en inventario'
            ELSE N'Cambio de estado operativo en unidad'
        END AS ChangeReason
    FROM inserted i
    LEFT JOIN deleted d ON i.UnitId = d.UnitId
    WHERE d.UnitId IS NULL 
       OR i.UnitStatusId <> d.UnitStatusId;
END;
GO
PRINT N'[Trigger 3/4] dbo.trg_MachineryUnits_RecordStatusHistory compilado.';
GO

-- ============================================================================
-- TRIGGER 4: dbo.trg_RentalContractDetails_ValidateUnitEligibility
-- Tipo: AFTER INSERT, UPDATE en dbo.RentalContractDetails
-- Propósito: Garantizar integridad física y operativa de la maquinaria asignada.
-- Regla Anti-Bloqueo en Devoluciones (Sección 3.3E):
--   Evalúa elegibilidad ÚNICAMENTE cuando se inserta una línea nueva o se modifica
--   UnitId o StartHourMeter mientras la línea está activa (i.IsReturned = 0).
--   Cuando usp_ReturnInspectionProcess actualiza IsReturned = 1 y EndHourMeter,
--   el trigger no bloquea el proceso de cierre.
-- ============================================================================
CREATE OR ALTER TRIGGER dbo.trg_RentalContractDetails_ValidateUnitEligibility
ON dbo.RentalContractDetails
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (
        SELECT 1
        FROM inserted i
        LEFT JOIN deleted d ON i.ContractDetailId = d.ContractDetailId
        INNER JOIN dbo.MachineryUnits u ON i.UnitId = u.UnitId
        WHERE i.IsReturned = 0
          AND (d.ContractDetailId IS NULL OR i.UnitId <> d.UnitId OR i.StartHourMeter <> d.StartHourMeter)
          AND (
              u.IsActive = 0
              OR i.StartHourMeter < u.CurrentHourMeter
              OR EXISTS (
                  SELECT 1 
                  FROM dbo.MaintenanceOrderHeaders moh
                  WHERE moh.UnitId = i.UnitId
                    AND moh.OrderStatus IN ('Open', 'InProgress')
              )
          )
    )
    BEGIN
        ROLLBACK TRANSACTION;
        THROW 50090, N'Operación bloqueada por trigger: unidad no elegible o con horómetro menor al actual.', 1;
    END
END;
GO
PRINT N'[Trigger 4/4] dbo.trg_RentalContractDetails_ValidateUnitEligibility compilado.';
GO

PRINT N'Compilación de los 4 Triggers en MachineryRentalDB completada exitosamente.';
GO
