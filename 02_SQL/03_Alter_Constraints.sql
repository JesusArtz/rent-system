-- ============================================================================
-- PROYECTO FINAL INTEGRADOR: MachineryRentalDB
-- ARCHIVO: 02_SQL/03_Alter_Constraints.sql
-- DESCRIPCIÓN: Implementación de los 8 cambios evolutivos del esquema mediante
--              instrucciones ALTER TABLE documentadas en la Sección 3.2.
-- AUTOR: Subagente 1A (DBA & Schema Architect) - Integrante 1
-- FECHA: Octubre 2026
-- ============================================================================

USE MachineryRentalDB;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

PRINT N'Iniciando aplicación de los 8 cambios evolutivos de esquema (ALTER TABLE)...';
GO

-- ============================================================================
-- CAMBIO 1: Adición de columna MaxDiggingDepthMeters a MachineryModels
-- Justificación: Requisito métrico para retroexcavadoras y excavadoras oruga.
-- ============================================================================
IF COL_LENGTH(N'dbo.MachineryModels', N'MaxDiggingDepthMeters') IS NULL
BEGIN
    ALTER TABLE dbo.MachineryModels 
        ADD MaxDiggingDepthMeters DECIMAL(6,2) NULL;
    PRINT N'[Cambio 1/8] Columna MaxDiggingDepthMeters agregada a dbo.MachineryModels.';
END
ELSE
BEGIN
    PRINT N'[Cambio 1/8] Columna MaxDiggingDepthMeters ya existe en dbo.MachineryModels.';
END
GO

-- ============================================================================
-- CAMBIO 2: Adición de columna HasInsurancePolicyVerified a Customers
-- Justificación: Requerido para validar póliza de seguro antes de liberar contratos.
-- ============================================================================
IF COL_LENGTH(N'dbo.Customers', N'HasInsurancePolicyVerified') IS NULL
BEGIN
    ALTER TABLE dbo.Customers 
        ADD HasInsurancePolicyVerified BIT NOT NULL 
        CONSTRAINT DF_Customers_HasInsurancePolicyVerified DEFAULT (0) WITH VALUES;
    PRINT N'[Cambio 2/8] Columna HasInsurancePolicyVerified con DF agregada a dbo.Customers.';
END
ELSE
BEGIN
    PRINT N'[Cambio 2/8] Columna HasInsurancePolicyVerified ya existe en dbo.Customers.';
END
GO

-- ============================================================================
-- CAMBIO 3: Ampliación de columna DeliveryAddress en RentalContractHeaders
-- Justificación: Permitir referencias detalladas de entrega en obras remotas (hasta 350 chars).
-- ============================================================================
ALTER TABLE dbo.RentalContractHeaders 
    ALTER COLUMN DeliveryAddress NVARCHAR(350) NOT NULL;
PRINT N'[Cambio 3/8] Columna DeliveryAddress ampliada a NVARCHAR(350) en dbo.RentalContractHeaders.';
GO

-- ============================================================================
-- CAMBIO 4: Restricción de no-negatividad para profundidad de excavación
-- Justificación: Validación de integridad métrica física sobre la nueva columna.
-- ============================================================================
IF NOT EXISTS (
    SELECT 1 FROM sys.check_constraints 
    WHERE name = N'CK_MachineryModels_MaxDiggingDepth_NonNegative' 
      AND parent_object_id = OBJECT_ID(N'dbo.MachineryModels')
)
BEGIN
    ALTER TABLE dbo.MachineryModels 
        ADD CONSTRAINT CK_MachineryModels_MaxDiggingDepth_NonNegative 
        CHECK (MaxDiggingDepthMeters IS NULL OR MaxDiggingDepthMeters >= 0);
    PRINT N'[Cambio 4/8] Restricción CK_MachineryModels_MaxDiggingDepth_NonNegative creada.';
END
ELSE
BEGIN
    PRINT N'[Cambio 4/8] Restricción CK_MachineryModels_MaxDiggingDepth_NonNegative ya existe.';
END
GO

-- ============================================================================
-- CAMBIO 5: Aprobación de contratos por supervisor (Columna + FK #48)
-- Justificación: Segregación de funciones y control de descuentos y crédito.
-- ============================================================================
IF COL_LENGTH(N'dbo.RentalContractHeaders', N'ApprovedBySupervisorId') IS NULL
BEGIN
    ALTER TABLE dbo.RentalContractHeaders 
        ADD ApprovedBySupervisorId INT NULL;
    PRINT N'[Cambio 5/8 - Parte A] Columna ApprovedBySupervisorId agregada a dbo.RentalContractHeaders.';
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys 
    WHERE name = N'FK_RentalContractHeaders_ApprovedByEmployees' 
      AND parent_object_id = OBJECT_ID(N'dbo.RentalContractHeaders')
)
BEGIN
    ALTER TABLE dbo.RentalContractHeaders 
        ADD CONSTRAINT FK_RentalContractHeaders_ApprovedByEmployees 
        FOREIGN KEY (ApprovedBySupervisorId) REFERENCES dbo.Employees(EmployeeId);
    PRINT N'[Cambio 5/8 - Parte B] Llave foránea FK_RentalContractHeaders_ApprovedByEmployees (FK #48) creada.';
END
ELSE
BEGIN
    PRINT N'[Cambio 5/8 - Parte B] Llave foránea FK_RentalContractHeaders_ApprovedByEmployees ya existe.';
END
GO

-- ============================================================================
-- CAMBIO 6: Restricción de unicidad para componentes dentro de un Kit (UQ #26)
-- Justificación: Evitar registrar múltiples veces el mismo componente en un combo.
-- ============================================================================
IF NOT EXISTS (
    SELECT 1 FROM sys.key_constraints 
    WHERE name = N'UQ_KitMachineryItems_Kit_Component' 
      AND parent_object_id = OBJECT_ID(N'dbo.KitMachineryItems')
)
BEGIN
    ALTER TABLE dbo.KitMachineryItems 
        ADD CONSTRAINT UQ_KitMachineryItems_Kit_Component 
        UNIQUE (KitModelId, ComponentModelId);
    PRINT N'[Cambio 6/8] Restricción UQ_KitMachineryItems_Kit_Component (UQ #26) creada.';
END
ELSE
BEGIN
    PRINT N'[Cambio 6/8] Restricción UQ_KitMachineryItems_Kit_Component ya existe.';
END
GO

-- ============================================================================
-- CAMBIO 7: Evolución de regla de calificación de proveedores (0.00-5.00 -> 1.00-5.00)
-- Justificación: Nueva política comercial que prohíbe calificar a proveedores activos con 0.
-- ============================================================================
IF EXISTS (
    SELECT 1 FROM sys.check_constraints 
    WHERE name = N'CK_Suppliers_RatingScore_Range' 
      AND parent_object_id = OBJECT_ID(N'dbo.Suppliers')
)
BEGIN
    ALTER TABLE dbo.Suppliers 
        DROP CONSTRAINT CK_Suppliers_RatingScore_Range;
    PRINT N'[Cambio 7/8 - Parte A] Restricción anterior CK_Suppliers_RatingScore_Range eliminada.';
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.check_constraints 
    WHERE name = N'CK_Suppliers_RatingScore_Range' 
      AND parent_object_id = OBJECT_ID(N'dbo.Suppliers')
)
BEGIN
    ALTER TABLE dbo.Suppliers 
        ADD CONSTRAINT CK_Suppliers_RatingScore_Range 
        CHECK (RatingScore BETWEEN 1.00 AND 5.00);
    PRINT N'[Cambio 7/8 - Parte B] Nueva restricción CK_Suppliers_RatingScore_Range (1.00 a 5.00) aplicada.';
END
GO

-- ============================================================================
-- CAMBIO 8: Asignación de Default a OpenedDate en MaintenanceOrderHeaders
-- Justificación: Garantizar registro automático de la fecha/hora de entrada a taller.
-- ============================================================================
IF NOT EXISTS (
    SELECT 1 FROM sys.default_constraints 
    WHERE name = N'DF_MaintenanceOrderHeaders_OpenedDate' 
      AND parent_object_id = OBJECT_ID(N'dbo.MaintenanceOrderHeaders')
)
BEGIN
    ALTER TABLE dbo.MaintenanceOrderHeaders 
        ADD CONSTRAINT DF_MaintenanceOrderHeaders_OpenedDate 
        DEFAULT (SYSDATETIME()) FOR OpenedDate;
    PRINT N'[Cambio 8/8] Restricción por defecto DF_MaintenanceOrderHeaders_OpenedDate creada.';
END
ELSE
BEGIN
    PRINT N'[Cambio 8/8] Restricción DF_MaintenanceOrderHeaders_OpenedDate ya existe.';
END
GO

PRINT N'Los 8 cambios evolutivos (ALTER TABLE) han sido aplicados exitosamente.';
GO
