-- ============================================================================
-- PROYECTO FINAL INTEGRADOR: MachineryRentalDB
-- ARCHIVO: 02_SQL/07_Seguridad.sql
-- DESCRIPCIÓN: Implementación de la arquitectura de seguridad, 4 roles de base
--              de datos, 4 usuarios de prueba sin login (WITHOUT LOGIN),
--              matriz de permisos (GRANT/DENY/REVOKE), seguridad a nivel de
--              columna, bitácora inmutable y pruebas con EXECUTE AS / REVERT.
-- FECHA: Octubre 2026
-- ============================================================================

USE MachineryRentalDB;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

PRINT N'Iniciando configuración de seguridad en MachineryRentalDB...';
GO

-- ============================================================================
-- 1. PRE-DECLARACIÓN IDEMPOTENTE DE STUBS DE PROCEDIMIENTOS
-- Garantiza que GRANT/DENY EXECUTE no fallen si este script se corre antes de 08
-- ============================================================================
IF OBJECT_ID('dbo.usp_MachineryModelUpsert', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.usp_MachineryModelUpsert AS BEGIN SET NOCOUNT ON; RETURN 0; END');
GO
IF OBJECT_ID('dbo.usp_CustomerUpsert', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.usp_CustomerUpsert AS BEGIN SET NOCOUNT ON; RETURN 0; END');
GO
IF OBJECT_ID('dbo.usp_MachineryUnitsSearch', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.usp_MachineryUnitsSearch AS BEGIN SET NOCOUNT ON; RETURN 0; END');
GO
IF OBJECT_ID('dbo.usp_RentalContractCreate', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.usp_RentalContractCreate AS BEGIN SET NOCOUNT ON; RETURN 0; END');
GO
IF OBJECT_ID('dbo.usp_RentalContractAddUnitDetail', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.usp_RentalContractAddUnitDetail AS BEGIN SET NOCOUNT ON; RETURN 0; END');
GO
IF OBJECT_ID('dbo.usp_ReturnInspectionProcess', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.usp_ReturnInspectionProcess AS BEGIN SET NOCOUNT ON; RETURN 0; END');
GO
IF OBJECT_ID('dbo.usp_RentalContractCancel', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.usp_RentalContractCancel AS BEGIN SET NOCOUNT ON; RETURN 0; END');
GO
IF OBJECT_ID('dbo.usp_MachineryRateOrDecommissionAdjust', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.usp_MachineryRateOrDecommissionAdjust @EmployeeId INT = NULL, @ActionType VARCHAR(20) = NULL, @ModelId INT = NULL, @NewDailyRentalRate DECIMAL(18,2) = NULL, @NewHourlyRentalRate DECIMAL(18,2) = NULL, @UnitId INT = NULL, @JustificationReason NVARCHAR(250) = NULL AS BEGIN SET NOCOUNT ON; RETURN 0; END');
GO
IF OBJECT_ID('dbo.usp_ReportRevenueByPeriodAndBranch', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.usp_ReportRevenueByPeriodAndBranch AS BEGIN SET NOCOUNT ON; RETURN 0; END');
GO
IF OBJECT_ID('dbo.usp_ReportMaintenanceAlertsAndBacklog', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.usp_ReportMaintenanceAlertsAndBacklog AS BEGIN SET NOCOUNT ON; RETURN 0; END');
GO

PRINT N'Stubs de Stored Procedures pre-declarados con éxito.';
GO

-- ============================================================================
-- 2. CREACIÓN IDEMPOTENTE DE LOS 4 ROLES DE BASE DE DATOS
-- ============================================================================
IF DATABASE_PRINCIPAL_ID('Role_Admin') IS NULL
BEGIN
    CREATE ROLE Role_Admin;
    PRINT N'Rol [Role_Admin] creado.';
END
GO

IF DATABASE_PRINCIPAL_ID('Role_Supervisor') IS NULL
BEGIN
    CREATE ROLE Role_Supervisor;
    PRINT N'Rol [Role_Supervisor] creado.';
END
GO

IF DATABASE_PRINCIPAL_ID('Role_Operator') IS NULL
BEGIN
    CREATE ROLE Role_Operator;
    PRINT N'Rol [Role_Operator] creado.';
END
GO

IF DATABASE_PRINCIPAL_ID('Role_ReadOnly') IS NULL
BEGIN
    CREATE ROLE Role_ReadOnly;
    PRINT N'Rol [Role_ReadOnly] creado.';
END
GO

-- ============================================================================
-- 3. CREACIÓN DE USUARIOS DE PRUEBA PORTABLES (WITHOUT LOGIN)
-- Permite validación inmediata sin requerir configuración a nivel servidor
-- ============================================================================
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'usr_admin_machinery')
BEGIN
    CREATE USER [usr_admin_machinery] WITHOUT LOGIN;
    PRINT N'Usuario [usr_admin_machinery] creado.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'usr_supervisor_branch')
BEGIN
    CREATE USER [usr_supervisor_branch] WITHOUT LOGIN;
    PRINT N'Usuario [usr_supervisor_branch] creado.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'usr_operator_desk')
BEGIN
    CREATE USER [usr_operator_desk] WITHOUT LOGIN;
    PRINT N'Usuario [usr_operator_desk] creado.';
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'usr_auditor_readonly')
BEGIN
    CREATE USER [usr_auditor_readonly] WITHOUT LOGIN;
    PRINT N'Usuario [usr_auditor_readonly] creado.';
END
GO

-- Asignación de usuarios a sus respectivos roles
ALTER ROLE Role_Admin ADD MEMBER [usr_admin_machinery];
ALTER ROLE Role_Supervisor ADD MEMBER [usr_supervisor_branch];
ALTER ROLE Role_Operator ADD MEMBER [usr_operator_desk];
ALTER ROLE Role_ReadOnly ADD MEMBER [usr_auditor_readonly];
GO

PRINT N'Usuarios de prueba asignados a sus respectivos roles.';
GO

-- ============================================================================
-- 4. MATRIZ DE ASIGNACIÓN DE PERMISOS (GRANT / DENY / REVOKE)
-- ============================================================================

-- ----------------------------------------------------------------------------
-- 4.1 REGLA DE BITÁCORA INMUTABLE: DENY UPDATE Y DELETE SOBRE dbo.AuditLogs
-- (Aplica sobre TODOS los roles, incluido Role_Admin; DENY prevalece siempre)
-- ----------------------------------------------------------------------------
DENY UPDATE, DELETE ON dbo.AuditLogs TO Role_Admin, Role_Supervisor, Role_Operator, Role_ReadOnly;
GO

-- ----------------------------------------------------------------------------
-- 4.2 DEMOSTRACIÓN EXPLÍCITA DE REVOKE (Regla Académica)
-- Otorgar temporalmente INSERT en AuditLogs al operador y luego REVOCARLO
-- ----------------------------------------------------------------------------
GRANT INSERT ON dbo.AuditLogs TO Role_Operator;
REVOKE INSERT ON dbo.AuditLogs FROM Role_Operator;
PRINT N'Demostración explícita de REVOKE ejecutada correctamente.';
GO

-- ----------------------------------------------------------------------------
-- 4.4 PERMISOS PARA Role_Admin (Administrador Total del Negocio)
-- ----------------------------------------------------------------------------
-- Permisos en Catálogos
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.MachineryCategories TO Role_Admin;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.Brands TO Role_Admin;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.UnitStatuses TO Role_Admin;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.PaymentMethods TO Role_Admin;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.MaintenanceTypes TO Role_Admin;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.DamageSeverityLevels TO Role_Admin;

-- Permisos en Entidades Maestras
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.Branches TO Role_Admin;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.Employees TO Role_Admin;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.Customers TO Role_Admin;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.Suppliers TO Role_Admin;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.MachineryModels TO Role_Admin;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.MachineryUnits TO Role_Admin;

-- Permisos en Encabezados y Detalles de Procesos
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.RentalContractHeaders TO Role_Admin;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.RentalContractDetails TO Role_Admin;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.ReturnInspectionHeaders TO Role_Admin;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.ReturnInspectionDetails TO Role_Admin;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.MaintenanceOrderHeaders TO Role_Admin;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.MaintenanceOrderDetails TO Role_Admin;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.PurchaseOrderHeaders TO Role_Admin;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.PurchaseOrderDetails TO Role_Admin;

-- Permisos en Tablas N:M y Soporte
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.KitMachineryItems TO Role_Admin;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.ModelCompatibleAttachments TO Role_Admin;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.UserRoles TO Role_Admin;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.UnitStatusHistory TO Role_Admin;
GRANT SELECT, INSERT, UPDATE, DELETE ON dbo.SystemConfigurations TO Role_Admin;

-- Permisos en Bitácora (sólo SELECT e INSERT)
GRANT SELECT, INSERT ON dbo.AuditLogs TO Role_Admin;

-- Permisos sobre Vistas
GRANT SELECT ON dbo.vw_AvailableMachineryUnits TO Role_Admin;
GRANT SELECT ON dbo.vw_CustomerCreditAndBalanceStatus TO Role_Admin;
GRANT SELECT ON dbo.vw_UnitsPendingPreventiveMaintenance TO Role_Admin;
GRANT SELECT ON dbo.vw_RentalContractsFullSummary TO Role_Admin;
GRANT SELECT ON dbo.vw_ReturnInspectionsWithDamages TO Role_Admin;
GRANT SELECT ON dbo.vw_MonthlyRevenueAndUtilizationByBranch TO Role_Admin;
GRANT SELECT ON dbo.vw_TopMachineryModelsProfitability TO Role_Admin;
GRANT SELECT ON dbo.vw_EmployeeOperationalPerformance TO Role_Admin;

-- Permisos de Ejecución sobre Procedimientos y Funciones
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
GRANT EXECUTE ON dbo.ufn_CalculateContractTotalSurcharges TO Role_Admin;
GRANT EXECUTE ON dbo.ufn_CalculateCustomerAvailableCredit TO Role_Admin;
GRANT EXECUTE ON dbo.ufn_GetCustomerTierClassification TO Role_Admin;
GRANT SELECT ON dbo.ufn_GetAvailableMachineryByDateRange TO Role_Admin;
GO

-- ----------------------------------------------------------------------------
-- 4.5 PERMISOS PARA Role_Supervisor (Supervisor de Operaciones y Sucursal)
-- ----------------------------------------------------------------------------
GRANT SELECT, INSERT, UPDATE ON dbo.MachineryCategories TO Role_Supervisor;
GRANT SELECT, INSERT, UPDATE ON dbo.Brands TO Role_Supervisor;
GRANT SELECT, INSERT, UPDATE ON dbo.UnitStatuses TO Role_Supervisor;
GRANT SELECT, INSERT, UPDATE ON dbo.PaymentMethods TO Role_Supervisor;
GRANT SELECT, INSERT, UPDATE ON dbo.MaintenanceTypes TO Role_Supervisor;
GRANT SELECT, INSERT, UPDATE ON dbo.DamageSeverityLevels TO Role_Supervisor;
GRANT SELECT, INSERT, UPDATE ON dbo.Branches TO Role_Supervisor;
GRANT SELECT, INSERT, UPDATE ON dbo.Employees TO Role_Supervisor;
GRANT SELECT, INSERT, UPDATE ON dbo.Customers TO Role_Supervisor;
GRANT SELECT, INSERT, UPDATE ON dbo.Suppliers TO Role_Supervisor;
GRANT SELECT, INSERT, UPDATE ON dbo.MachineryModels TO Role_Supervisor;
GRANT SELECT, INSERT, UPDATE ON dbo.MachineryUnits TO Role_Supervisor;
GRANT SELECT, INSERT, UPDATE ON dbo.RentalContractHeaders TO Role_Supervisor;
GRANT SELECT, INSERT, UPDATE ON dbo.RentalContractDetails TO Role_Supervisor;
GRANT SELECT, INSERT, UPDATE ON dbo.ReturnInspectionHeaders TO Role_Supervisor;
GRANT SELECT, INSERT, UPDATE ON dbo.ReturnInspectionDetails TO Role_Supervisor;
GRANT SELECT, INSERT, UPDATE ON dbo.MaintenanceOrderHeaders TO Role_Supervisor;
GRANT SELECT, INSERT, UPDATE ON dbo.MaintenanceOrderDetails TO Role_Supervisor;
GRANT SELECT, INSERT, UPDATE ON dbo.PurchaseOrderHeaders TO Role_Supervisor;
GRANT SELECT, INSERT, UPDATE ON dbo.PurchaseOrderDetails TO Role_Supervisor;
GRANT SELECT, INSERT, UPDATE ON dbo.KitMachineryItems TO Role_Supervisor;
GRANT SELECT, INSERT, UPDATE ON dbo.ModelCompatibleAttachments TO Role_Supervisor;
GRANT SELECT, INSERT, UPDATE ON dbo.UnitStatusHistory TO Role_Supervisor;
GRANT SELECT, INSERT, UPDATE ON dbo.SystemConfigurations TO Role_Supervisor;
GRANT SELECT, INSERT ON dbo.AuditLogs TO Role_Supervisor;

-- DENY DELETE explícito para Supervisor en tablas maestras y procesos
DENY DELETE ON dbo.MachineryCategories TO Role_Supervisor;
DENY DELETE ON dbo.Brands TO Role_Supervisor;
DENY DELETE ON dbo.UnitStatuses TO Role_Supervisor;
DENY DELETE ON dbo.PaymentMethods TO Role_Supervisor;
DENY DELETE ON dbo.MaintenanceTypes TO Role_Supervisor;
DENY DELETE ON dbo.DamageSeverityLevels TO Role_Supervisor;
DENY DELETE ON dbo.Customers TO Role_Supervisor;
DENY DELETE ON dbo.Employees TO Role_Supervisor;
DENY DELETE ON dbo.Suppliers TO Role_Supervisor;
DENY DELETE ON dbo.MachineryModels TO Role_Supervisor;
DENY DELETE ON dbo.MachineryUnits TO Role_Supervisor;
DENY DELETE ON dbo.RentalContractHeaders TO Role_Supervisor;
DENY DELETE ON dbo.RentalContractDetails TO Role_Supervisor;
DENY DELETE ON dbo.ReturnInspectionHeaders TO Role_Supervisor;
DENY DELETE ON dbo.ReturnInspectionDetails TO Role_Supervisor;
DENY DELETE ON dbo.MaintenanceOrderHeaders TO Role_Supervisor;
DENY DELETE ON dbo.MaintenanceOrderDetails TO Role_Supervisor;

-- Vistas y Procedimientos para Supervisor (incluye ajuste de tarifas)
GRANT SELECT ON dbo.vw_AvailableMachineryUnits TO Role_Supervisor;
GRANT SELECT ON dbo.vw_CustomerCreditAndBalanceStatus TO Role_Supervisor;
GRANT SELECT ON dbo.vw_UnitsPendingPreventiveMaintenance TO Role_Supervisor;
GRANT SELECT ON dbo.vw_RentalContractsFullSummary TO Role_Supervisor;
GRANT SELECT ON dbo.vw_ReturnInspectionsWithDamages TO Role_Supervisor;
GRANT SELECT ON dbo.vw_MonthlyRevenueAndUtilizationByBranch TO Role_Supervisor;
GRANT SELECT ON dbo.vw_TopMachineryModelsProfitability TO Role_Supervisor;
GRANT SELECT ON dbo.vw_EmployeeOperationalPerformance TO Role_Supervisor;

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
GRANT EXECUTE ON dbo.ufn_CalculateContractTotalSurcharges TO Role_Supervisor;
GRANT EXECUTE ON dbo.ufn_CalculateCustomerAvailableCredit TO Role_Supervisor;
GRANT EXECUTE ON dbo.ufn_GetCustomerTierClassification TO Role_Supervisor;
GRANT SELECT ON dbo.ufn_GetAvailableMachineryByDateRange TO Role_Supervisor;
GO

-- ----------------------------------------------------------------------------
-- 4.6 PERMISOS PARA Role_Operator (Operador de Mostrador / Ventanilla)
-- ----------------------------------------------------------------------------
-- Lectura en catálogos y flota
GRANT SELECT ON dbo.MachineryCategories TO Role_Operator;
GRANT SELECT ON dbo.Brands TO Role_Operator;
GRANT SELECT ON dbo.UnitStatuses TO Role_Operator;
GRANT SELECT ON dbo.PaymentMethods TO Role_Operator;
GRANT SELECT ON dbo.Branches TO Role_Operator;
GRANT SELECT ON dbo.MachineryModels TO Role_Operator;
GRANT SELECT ON dbo.MachineryUnits TO Role_Operator;
GRANT SELECT ON dbo.KitMachineryItems TO Role_Operator;
GRANT SELECT ON dbo.ModelCompatibleAttachments TO Role_Operator;

-- Gestión de clientes
GRANT SELECT, INSERT, UPDATE ON dbo.Customers TO Role_Operator;

-- Lectura operativa en contratos
GRANT SELECT ON dbo.RentalContractHeaders TO Role_Operator;
GRANT SELECT ON dbo.RentalContractDetails TO Role_Operator;

-- Denegaciones estrictas para el Operador
DENY DELETE ON dbo.Customers TO Role_Operator;
DENY SELECT ON dbo.AuditLogs TO Role_Operator;
DENY EXECUTE ON dbo.usp_MachineryRateOrDecommissionAdjust TO Role_Operator;
DENY EXECUTE ON dbo.usp_MachineryModelUpsert TO Role_Operator;

-- Stored Procedures autorizados para Operador
GRANT EXECUTE ON dbo.usp_CustomerUpsert TO Role_Operator;
GRANT EXECUTE ON dbo.usp_MachineryUnitsSearch TO Role_Operator;
GRANT EXECUTE ON dbo.usp_RentalContractCreate TO Role_Operator;
GRANT EXECUTE ON dbo.usp_RentalContractAddUnitDetail TO Role_Operator;
GRANT EXECUTE ON dbo.usp_ReturnInspectionProcess TO Role_Operator;
GRANT EXECUTE ON dbo.usp_RentalContractCancel TO Role_Operator;
GRANT EXECUTE ON dbo.usp_ReportMaintenanceAlertsAndBacklog TO Role_Operator;
GRANT EXECUTE ON dbo.ufn_CalculateContractTotalSurcharges TO Role_Operator;
GRANT EXECUTE ON dbo.ufn_CalculateCustomerAvailableCredit TO Role_Operator;
GRANT EXECUTE ON dbo.ufn_GetCustomerTierClassification TO Role_Operator;
GRANT SELECT ON dbo.ufn_GetAvailableMachineryByDateRange TO Role_Operator;
GRANT SELECT ON dbo.vw_AvailableMachineryUnits TO Role_Operator;
GRANT SELECT ON dbo.vw_CustomerCreditAndBalanceStatus TO Role_Operator;
GO

-- ----------------------------------------------------------------------------
-- 4.7 PERMISOS PARA Role_ReadOnly (Auditor / Consultor Externo)
-- ----------------------------------------------------------------------------
-- Lectura sobre todas las vistas
GRANT SELECT ON dbo.vw_AvailableMachineryUnits TO Role_ReadOnly;
GRANT SELECT ON dbo.vw_CustomerCreditAndBalanceStatus TO Role_ReadOnly;
GRANT SELECT ON dbo.vw_UnitsPendingPreventiveMaintenance TO Role_ReadOnly;
GRANT SELECT ON dbo.vw_RentalContractsFullSummary TO Role_ReadOnly;
GRANT SELECT ON dbo.vw_ReturnInspectionsWithDamages TO Role_ReadOnly;
GRANT SELECT ON dbo.vw_MonthlyRevenueAndUtilizationByBranch TO Role_ReadOnly;
GRANT SELECT ON dbo.vw_TopMachineryModelsProfitability TO Role_ReadOnly;
GRANT SELECT ON dbo.vw_EmployeeOperationalPerformance TO Role_ReadOnly;

-- Lectura en catálogos y entidades maestras
GRANT SELECT ON dbo.MachineryCategories TO Role_ReadOnly;
GRANT SELECT ON dbo.Brands TO Role_ReadOnly;
GRANT SELECT ON dbo.UnitStatuses TO Role_ReadOnly;
GRANT SELECT ON dbo.PaymentMethods TO Role_ReadOnly;
GRANT SELECT ON dbo.MaintenanceTypes TO Role_ReadOnly;
GRANT SELECT ON dbo.DamageSeverityLevels TO Role_ReadOnly;
GRANT SELECT ON dbo.Branches TO Role_ReadOnly;
GRANT SELECT ON dbo.Customers TO Role_ReadOnly;
GRANT SELECT ON dbo.Suppliers TO Role_ReadOnly;
GRANT SELECT ON dbo.MachineryModels TO Role_ReadOnly;
GRANT SELECT ON dbo.MachineryUnits TO Role_ReadOnly;
GRANT SELECT ON dbo.Employees TO Role_ReadOnly;

-- Procedimientos de Reportes y Funciones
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
GRANT EXECUTE ON dbo.ufn_CalculateContractTotalSurcharges TO Role_ReadOnly;
GRANT EXECUTE ON dbo.ufn_CalculateCustomerAvailableCredit TO Role_ReadOnly;
GRANT EXECUTE ON dbo.ufn_GetCustomerTierClassification TO Role_ReadOnly;
GRANT SELECT ON dbo.ufn_GetAvailableMachineryByDateRange TO Role_ReadOnly;
GO

-- ----------------------------------------------------------------------------
-- 4.8 SEGURIDAD A NIVEL DE COLUMNA: PROTECCIÓN DE CONTRASEÑAS Y SALARIOS
-- Se aplica después de todos los GRANT sobre dbo.Employees para evitar que
-- un GRANT SELECT a nivel tabla sobrescriba el DENY a nivel columna.
-- ----------------------------------------------------------------------------
DENY SELECT ON dbo.Employees (PasswordHash, MonthlySalary) TO Role_Operator, Role_ReadOnly;
GO

PRINT N'Matriz de permisos GRANT, DENY y REVOKE aplicada exitosamente.';
GO

-- ============================================================================
-- 5. DEMOSTRACIÓN EJECUTABLE DE SEGURIDAD CON EXECUTE AS USER Y REVERT
-- ============================================================================
PRINT N'======================================================================';
PRINT N'INICIANDO BATERÍA DE PRUEBAS DE SEGURIDAD CON EXECUTE AS USER...';
PRINT N'======================================================================';
GO

-- PRUEBA SEG-01: El Operador intenta borrar una categoría de maquinaria (Debe ser denegado)
BEGIN TRY
    EXECUTE AS USER = 'usr_operator_desk';
    PRINT N'[PRUEBA SEG-01] Usuario actual: ' + SUSER_NAME() + ' / ' + USER_NAME();
    DELETE FROM dbo.MachineryCategories WHERE CategoryId = 999;
    REVERT;
    PRINT N'[PRUEBA SEG-01] ERROR: La eliminación no fue bloqueada.';
END TRY
BEGIN CATCH
    REVERT;
    PRINT N'[PRUEBA SEG-01] ÉXITO: Bloqueo verificado (Operador intentó DELETE no autorizado). Error: ' + ERROR_MESSAGE();
END CATCH;
GO

-- PRUEBA SEG-02: El Operador intenta ejecutar ajuste de tarifas no autorizado (Debe ser denegado)
BEGIN TRY
    EXECUTE AS USER = 'usr_operator_desk';
    PRINT N'[PRUEBA SEG-02] Usuario actual: ' + SUSER_NAME() + ' / ' + USER_NAME();
    EXEC dbo.usp_MachineryRateOrDecommissionAdjust 
        @EmployeeId = 1, 
        @ActionType = 'RATE_ADJUST', 
        @ModelId = 1, 
        @NewDailyRentalRate = 2000.00, 
        @JustificationReason = N'Intento no autorizado';
    REVERT;
    PRINT N'[PRUEBA SEG-02] ERROR: El ajuste de tarifa fue permitido indebidamente.';
END TRY
BEGIN CATCH
    REVERT;
    PRINT N'[PRUEBA SEG-02] ÉXITO: Bloqueo verificado (Operador intentó EXEC de ajuste protegido). Error: ' + ERROR_MESSAGE();
END CATCH;
GO

-- PRUEBA SEG-03: Auditor de sólo lectura intenta ver salario de empleados (Debe ser denegado a nivel columna)
BEGIN TRY
    EXECUTE AS USER = 'usr_auditor_readonly';
    PRINT N'[PRUEBA SEG-03] Usuario actual: ' + SUSER_NAME() + ' / ' + USER_NAME();
    DECLARE @Salary DECIMAL(18,2);
    SELECT TOP 1 @Salary = MonthlySalary FROM dbo.Employees;
    REVERT;
    PRINT N'[PRUEBA SEG-03] ERROR: La consulta de columna confidencial fue permitida.';
END TRY
BEGIN CATCH
    REVERT;
    PRINT N'[PRUEBA SEG-03] ÉXITO: Bloqueo verificado (Auditor intentó SELECT de MonthlySalary). Error: ' + ERROR_MESSAGE();
END CATCH;
GO

-- PRUEBA SEG-04: El Administrador intenta borrar registros de AuditLogs (Debe ser denegado por bitácora inmutable)
BEGIN TRY
    EXECUTE AS USER = 'usr_admin_machinery';
    PRINT N'[PRUEBA SEG-04] Usuario actual: ' + SUSER_NAME() + ' / ' + USER_NAME();
    DELETE FROM dbo.AuditLogs WHERE AuditLogId = 999;
    REVERT;
    PRINT N'[PRUEBA SEG-04] ERROR: Se permitió eliminar registros de la bitácora de auditoría.';
END TRY
BEGIN CATCH
    REVERT;
    PRINT N'[PRUEBA SEG-04] ÉXITO: Bloqueo verificado (DENY DELETE sobre AuditLogs prevaleció sobre Admin). Error: ' + ERROR_MESSAGE();
END CATCH;
GO

-- Garantizar reversión total del contexto de seguridad
WHILE USER_NAME() <> 'dbo'
BEGIN
    REVERT;
END
GO

PRINT N'======================================================================';
PRINT N'BATERÍA DE PRUEBAS DE SEGURIDAD COMPLETADA CON REVERT TOTAL.';
PRINT N'Contexto restaurado al usuario principal: ' + USER_NAME();
PRINT N'======================================================================';
GO
