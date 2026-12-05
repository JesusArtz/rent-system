-- ============================================================================
-- PROYECTO FINAL INTEGRADOR: MachineryRentalDB
-- ARCHIVO: 02_SQL/Demo_Verificacion_Transacciones.sql
-- DESCRIPCIÓN: Guía ejecutable en SSMS con 5 métodos prácticos para comprobar
--              y demostrar en vivo que las transacciones ACID están funcionando
--              (estado interno, DMVs, bloqueos en 2 pestañas, antes/después y
--              auditoría por triggers).
-- NOTA DE USO: Este script es de demostración para exposición y NO altera la
--              secuencia oficial de despliegue (01 al 12). Se recomienda
--              seleccionar cada bloque y ejecutarlo paso a paso con F5 en SSMS.
-- ============================================================================

USE MachineryRentalDB;
GO

SET NOCOUNT ON;
GO

-- ============================================================================
-- MÉTODO 1: VERIFICAR ESTADO INTERNO DE LA TRANSACCIÓN (@@TRANCOUNT y XACT_STATE)
-- Propósito: Comprobar dentro de la misma sesión que la transacción se abre (1),
--            se mantiene confirmable y vuelve a 0 tras COMMIT o ROLLBACK.
-- ============================================================================
PRINT N'=== MÉTODO 1: Estado interno con @@TRANCOUNT y XACT_STATE() ===';

SELECT
    @@TRANCOUNT  AS TransaccionesAbiertas_Antes,
    XACT_STATE() AS EstadoTransaccion_Antes;

BEGIN TRY
    BEGIN TRANSACTION;

    -- Dentro de la transacción activa: @@TRANCOUNT = 1, XACT_STATE() = 1
    SELECT
        @@TRANCOUNT  AS TransaccionesAbiertas_Durante,
        XACT_STATE() AS EstadoTransaccion_Durante;

    -- Operación de prueba (no confirmada)
    UPDATE dbo.MachineryModels
    SET DailyRentalRate = DailyRentalRate + 50.00
    WHERE ModelId = 1;

    -- Forzamos reversión para no alterar los datos base
    ROLLBACK TRANSACTION;

    SELECT
        @@TRANCOUNT  AS TransaccionesAbiertas_DespuesRollback,
        XACT_STATE() AS EstadoTransaccion_DespuesRollback;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    SELECT
        @@TRANCOUNT  AS TransaccionesAbiertas_EnCatch,
        XACT_STATE() AS EstadoTransaccion_EnCatch,
        ERROR_MESSAGE() AS MensajeError;
END CATCH;
GO


-- ============================================================================
-- MÉTODO 2: VER TRANSACCIONES ACTIVAS Y BLOQUEOS EN TIEMPO REAL (DMVs / OPENTRAN)
-- Propósito: Ejecutar en una SEGUNDA PESTAÑA de SSMS mientras otra pestaña
--            tiene una transacción abierta (sin COMMIT ni ROLLBACK aún).
-- ============================================================================

-- 2A. Ver la transacción abierta más antigua en MachineryRentalDB
DBCC OPENTRAN('MachineryRentalDB');
GO

-- 2B. Listar todas las transacciones activas del usuario en el servidor
SELECT
    st.session_id,
    at.transaction_id,
    at.name AS NombreTransaccion,
    at.transaction_begin_time,
    CASE at.transaction_state
        WHEN 2 THEN 'Activa'
        WHEN 6 THEN 'Confirmada (Commit)'
        WHEN 8 THEN 'Revertida (Rollback)'
        ELSE CAST(at.transaction_state AS VARCHAR(5))
    END AS Estado
FROM sys.dm_tran_active_transactions at
INNER JOIN sys.dm_tran_session_transactions st
    ON at.transaction_id = st.transaction_id;
GO

-- 2C. Ver qué tablas de MachineryRentalDB tienen bloqueos (LOCKS) activos
SELECT
    request_session_id,
    resource_type,
    OBJECT_NAME(resource_associated_entity_id) AS TablaBloqueada,
    request_mode,
    request_status
FROM sys.dm_tran_locks
WHERE resource_database_id = DB_ID('MachineryRentalDB')
  AND resource_type = 'OBJECT';
GO


-- ============================================================================
-- MÉTODO 3: DEMO EN VIVO CON 2 PESTAÑAS EN SSMS (AISLAMIENTO + ATOMICIDAD)
-- Propósito: Demostrar que otra sesión queda bloqueada (o ve lectura sucia con
--            NOLOCK) mientras la transacción no haga COMMIT/ROLLBACK.
-- ============================================================================

-- [PESTAÑA 1 - PASO 1] Seleccionar y ejecutar SOLO hasta antes del ROLLBACK:
/*
USE MachineryRentalDB;
BEGIN TRANSACTION;

UPDATE dbo.MachineryModels
SET DailyRentalRate = DailyRentalRate + 100.00
WHERE ModelId = 1;

-- Dentro de la Pestaña 1 SÍ se ve el cambio temporal:
SELECT ModelId, ModelName, DailyRentalRate
FROM dbo.MachineryModels
WHERE ModelId = 1;
*/

-- [PESTAÑA 2 - PASO 2] Abrir otra pestaña en SSMS y ejecutar:
/*
USE MachineryRentalDB;

-- A) Lectura normal: SE QUEDA ESPERANDO (bloqueada por aislamiento hasta que Pestaña 1 cierre):
SELECT ModelId, ModelName, DailyRentalRate
FROM dbo.MachineryModels
WHERE ModelId = 1;

-- B) Lectura sin bloqueo (dirty read): muestra temporalmente el valor sin confirmar:
SELECT ModelId, ModelName, DailyRentalRate
FROM dbo.MachineryModels WITH (NOLOCK)
WHERE ModelId = 1;
*/

-- [PESTAÑA 1 - PASO 3] Revertir para demostrar atomicidad (Pestaña 2 se desbloquea):
/*
ROLLBACK TRANSACTION;

-- Confirmar que el dato regresó a su valor original:
SELECT ModelId, ModelName, DailyRentalRate
FROM dbo.MachineryModels
WHERE ModelId = 1;
*/


-- ============================================================================
-- MÉTODO 4: COMPROBACIÓN "ANTES Y DESPUÉS" DE COMMIT VS ROLLBACK
-- Propósito: Validar integridad en tablas relacionadas usando los folios de
--            demostración de 11_Transacciones.sql (CTR-TX-0001 y CTR-TX-FAIL).
-- ============================================================================

-- 4A. Verificar COMMIT exitoso (Proceso 1A): encabezado, detalle y unidades RENTED
SELECT
    h.ContractId,
    h.ContractFolio,
    h.ContractStatus,
    d.UnitId,
    d.LineSubtotal
FROM dbo.RentalContractHeaders h
INNER JOIN dbo.RentalContractDetails d
    ON h.ContractId = d.ContractId
WHERE h.ContractFolio = 'CTR-TX-0001';

SELECT
    u.UnitId,
    u.UnitInternalCode,
    s.StatusCode
FROM dbo.MachineryUnits u
INNER JOIN dbo.UnitStatuses s
    ON u.UnitStatusId = s.UnitStatusId
WHERE u.UnitId IN (13, 14);
GO

-- 4B. Verificar ROLLBACK (Proceso 1B): debe devolver 0 filas (sin registros fantasma)
SELECT
    ContractId,
    ContractFolio,
    ContractStatus
FROM dbo.RentalContractHeaders
WHERE ContractFolio = 'CTR-TX-FAIL';
GO


-- ============================================================================
-- MÉTODO 5: AUDITORÍA AUTOMÁTICA MEDIANTE TRIGGERS (AuditLogs y UnitStatusHistory)
-- Propósito: Confirmar que los triggers forman parte de la transacción:
--            si hay COMMIT queda el rastro; si hay ROLLBACK también se revierte.
-- ============================================================================

-- 5A. Últimos eventos registrados en la bitácora de auditoría (confirmados)
SELECT TOP 5
    AuditLogId,
    EventDateTime,
    SqlLoginName,
    TargetTable,
    OperationType,
    AffectedRecordId,
    OldValues,
    NewValues
FROM dbo.AuditLogs
ORDER BY AuditLogId DESC;
GO

-- 5B. Historial reciente de cambios de estado de unidades (confirmados)
SELECT TOP 5
    StatusHistoryId,
    UnitId,
    PreviousStatusId,
    NewStatusId,
    ChangedAt,
    HourMeterSnapshot,
    ChangeReason
FROM dbo.UnitStatusHistory
ORDER BY StatusHistoryId DESC;
GO
