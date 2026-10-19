-- ============================================================================
-- PROYECTO FINAL INTEGRADOR: MachineryRentalDB
-- ARCHIVO: 02_SQL/05_Consultas.sql
-- DESCRIPCIÓN: 16 Consultas analíticas y operativas que demuestran el dominio
--              completo de T-SQL (Filtros compuestos, LIKE, Fechas, Agrupaciones,
--              HAVING, Funciones integradas, INNER/LEFT JOINs, JOIN de 5+ tablas,
--              Subconsultas normales y correlacionadas, y operadores SET).
-- AUTOR: Subagente 1A (DBA & Schema Architect) - Integrante 1 / Integrante 2
-- FECHA: Octubre 2026
-- ============================================================================

USE MachineryRentalDB;
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

PRINT N'Iniciando ejecución de las 16 consultas analíticas en MachineryRentalDB...';
GO

-- ============================================================================
-- CONSULTA 01: [WHERE COMPUESTO 1 / AND, OR, BETWEEN, IN]
-- Objetivo: Identificar contratos con depósitos de garantía moderados a altos
--           en estatus operativo que requirieron flete foráneo o distancia significativa.
-- ============================================================================
PRINT N'--- CONSULTA 01: Contratos con depósitos específicos y traslados foráneos ---';
SELECT 
    h.ContractId,
    h.ContractFolio,
    c.LegalName AS CustomerName,
    h.DepositAmount,
    h.DeliveryDistanceKm,
    h.TransportFee,
    h.ContractStatus
FROM dbo.RentalContractHeaders h
INNER JOIN dbo.Customers c ON h.CustomerId = c.CustomerId
WHERE h.ContractStatus IN ('Active', 'Completed')
  AND (h.DepositAmount BETWEEN 5000.00 AND 35000.00)
  AND (h.DeliveryDistanceKm > 15.00 OR h.TransportFee >= 500.00)
ORDER BY h.DeliveryDistanceKm DESC;
GO

-- ============================================================================
-- CONSULTA 02: [WHERE COMPUESTO 2 / AND, NOT IN, BETWEEN]
-- Objetivo: Listar unidades físicas de maquinaria de media jornada cuyo horómetro
--           se encuentra en rango intermedio y no están dadas de baja ni en cuarentena.
-- ============================================================================
PRINT N'--- CONSULTA 02: Unidades activas con horómetro intermedio excluyendo bajas ---';
SELECT 
    u.UnitId,
    u.UnitInternalCode,
    u.SerialNumber,
    m.ModelName,
    u.CurrentHourMeter,
    s.StatusCode,
    s.StatusName
FROM dbo.MachineryUnits u
INNER JOIN dbo.MachineryModels m ON u.ModelId = m.ModelId
INNER JOIN dbo.UnitStatuses s ON u.UnitStatusId = s.UnitStatusId
WHERE u.IsActive = 1
  AND u.CurrentHourMeter BETWEEN 50.00 AND 1500.00
  AND s.StatusCode NOT IN ('DECOMMISSIONED', 'QUARANTINE', 'CLEANING')
ORDER BY u.CurrentHourMeter ASC;
GO

-- ============================================================================
-- CONSULTA 03: [WHERE COMPUESTO 3 & LIKE 1: BÚSQUEDA POR PATRÓN DE DOMINIO]
-- Objetivo: Segmentar clientes comerciales con crédito autorizado cuyo correo
--           pertenezca a empresas del ramo de construcción, ingeniería o minería.
-- ============================================================================
PRINT N'--- CONSULTA 03: Clientes con correos de constructoras o contratistas ---';
SELECT 
    CustomerId,
    CustomerCode,
    LegalName,
    Email,
    CreditLimit,
    DiscountPercentage
FROM dbo.Customers
WHERE IsActive = 1
  AND (CreditLimit >= 30000.00 OR DiscountPercentage > 0.00)
  AND (
      Email LIKE '%constructora%' 
      OR Email LIKE '%ingenieria%' 
      OR Email LIKE '%edifica%'
      OR Email LIKE '%.com.mx'
  )
ORDER BY CreditLimit DESC;
GO

-- ============================================================================
-- CONSULTA 04: [LIKE 2 Y 3: MODELOS ESPECÍFICOS Y DESCRIPCIÓN DE DAÑOS]
-- Objetivo: Localizar modelos pesados (excavadoras, retroexcavadoras, cargadores)
--           que cuenten con historial de averías mecánicas reportadas.
-- ============================================================================
PRINT N'--- CONSULTA 04: Modelos pesados con reportes de daños o fallas ---';
SELECT 
    m.ModelId,
    m.ModelCode,
    m.ModelName,
    m.PowerSource,
    m.OperatingWeightKg,
    d.DamageDescription,
    d.EstimatedRepairCost
FROM dbo.MachineryModels m
INNER JOIN dbo.MachineryUnits u ON m.ModelId = u.ModelId
INNER JOIN dbo.ReturnInspectionDetails d ON u.UnitId = d.UnitId
WHERE (m.ModelName LIKE '%Excavadora%' OR m.ModelName LIKE '%Cargador%' OR m.ModelName LIKE '%Retro%')
  AND (d.DamageDescription LIKE '%hidráulic%' OR d.DamageDescription LIKE '%fuga%' OR d.DamageDescription LIKE '%manguera%')
ORDER BY d.EstimatedRepairCost DESC;
GO

-- ============================================================================
-- CONSULTA 05: [RANGOS DE FECHA 1 & DATEDIFF: CONTRATOS RECIENTES Y VENCIMIENTOS]
-- Objetivo: Evaluar la vigencia de contratos en curso calculando días transcurridos
--           y días de retraso respecto a la fecha límite programada.
-- ============================================================================
PRINT N'--- CONSULTA 05: Días de vigencia y retraso de contratos ---';
SELECT 
    h.ContractId,
    h.ContractFolio,
    c.LegalName AS CustomerName,
    h.ScheduledStartDate,
    h.ScheduledEndDate,
    DATEDIFF(DAY, h.ScheduledStartDate, h.ScheduledEndDate) AS ScheduledDaysDuration,
    DATEDIFF(DAY, h.ScheduledEndDate, CAST(SYSDATETIME() AS DATE)) AS DaysSinceScheduledEnd,
    CASE 
        WHEN CAST(SYSDATETIME() AS DATE) > h.ScheduledEndDate AND h.ContractStatus IN ('Active', 'Overdue')
        THEN N'Vencido con Atraso'
        WHEN h.ContractStatus = 'Completed'
        THEN N'Cerrado a Tiempo'
        ELSE N'Vigente en Plazo'
    END AS TimelinessStatus
FROM dbo.RentalContractHeaders h
INNER JOIN dbo.Customers c ON h.CustomerId = c.CustomerId
WHERE h.ContractDate >= DATEADD(MONTH, -6, SYSDATETIME())
ORDER BY h.ScheduledEndDate ASC;
GO

-- ============================================================================
-- CONSULTA 06: [RANGOS DE FECHA 2 & DATEADD / CONVERT: MANTENIMIENTOS DE TALLER]
-- Objetivo: Medir tiempos de estancia de maquinaria en taller en horas y formateo
--           estándar de fechas de apertura y cierre.
-- ============================================================================
PRINT N'--- CONSULTA 06: Tiempos de ciclo de mantenimiento de taller ---';
SELECT 
    mo.MaintenanceOrderId,
    mo.OrderFolio,
    u.UnitInternalCode,
    mt.TypeName AS MaintenanceType,
    CONVERT(VARCHAR(10), mo.OpenedDate, 120) AS OpenedDateFormatted,
    CONVERT(VARCHAR(10), mo.ScheduledCompletionDate, 120) AS ScheduledCompletionFormatted,
    COALESCE(CONVERT(VARCHAR(10), mo.ActualCompletionDate, 120), N'En Proceso') AS ActualCompletionFormatted,
    DATEDIFF(HOUR, mo.OpenedDate, ISNULL(mo.ActualCompletionDate, SYSDATETIME())) AS TotalDowntimeHours,
    mo.TotalMaintenanceCost,
    mo.OrderStatus
FROM dbo.MaintenanceOrderHeaders mo
INNER JOIN dbo.MachineryUnits u ON mo.UnitId = u.UnitId
INNER JOIN dbo.MaintenanceTypes mt ON mo.MaintenanceTypeId = mt.MaintenanceTypeId
WHERE mo.OpenedDate BETWEEN DATEADD(YEAR, -1, SYSDATETIME()) AND SYSDATETIME()
ORDER BY TotalDowntimeHours DESC;
GO

-- ============================================================================
-- CONSULTA 07: [GROUP BY 1 / 5 AGREGACIONES: SUM, AVG, COUNT, MIN, MAX]
-- Objetivo: Consolidar métricas cuantitativas y financieras de contratos por sucursal.
-- ============================================================================
PRINT N'--- CONSULTA 07: Agregaciones estadísticas financieras por sucursal ---';
SELECT 
    b.BranchId,
    b.BranchName,
    COUNT(h.ContractId) AS TotalContractsCount,
    SUM(h.TotalAmount) AS GrandTotalRevenue,
    ROUND(AVG(h.TotalAmount), 2) AS AverageContractValue,
    MIN(h.TotalAmount) AS MinimumContractValue,
    MAX(h.TotalAmount) AS MaximumContractValue
FROM dbo.Branches b
INNER JOIN dbo.RentalContractHeaders h ON b.BranchId = h.BranchId
WHERE h.ContractStatus <> 'Cancelled'
GROUP BY 
    b.BranchId,
    b.BranchName
ORDER BY GrandTotalRevenue DESC;
GO

-- ============================================================================
-- CONSULTA 08: [GROUP BY 2 + HAVING 1: TARIFAS PROMEDIO POR CATEGORÍA]
-- Objetivo: Detectar categorías de maquinaria de alta gama que tengan al menos
--           2 modelos registrados y una tarifa diaria promedio superior a $1,500.
-- ============================================================================
PRINT N'--- CONSULTA 08: Categorías con tarifa diaria promedio > 1500 y >= 2 modelos ---';
SELECT 
    c.CategoryId,
    c.CategoryCode,
    c.CategoryName,
    COUNT(m.ModelId) AS ModelsCount,
    ROUND(AVG(m.DailyRentalRate), 2) AS AvgDailyRate,
    ROUND(AVG(m.SecurityDepositAmount), 2) AS AvgDepositAmount,
    ROUND(MAX(m.OperatingWeightKg), 2) AS MaxWeightKg
FROM dbo.MachineryCategories c
INNER JOIN dbo.MachineryModels m ON c.CategoryId = m.CategoryId
WHERE m.IsActive = 1
GROUP BY 
    c.CategoryId,
    c.CategoryCode,
    c.CategoryName
HAVING COUNT(m.ModelId) >= 2 
   AND AVG(m.DailyRentalRate) > 1500.00
ORDER BY AvgDailyRate DESC;
GO

-- ============================================================================
-- CONSULTA 09: [GROUP BY 3 + HAVING 2: CLIENTES RECURRENTES DE ALTO IMPACTO]
-- Objetivo: Identificar clientes que han colocado 2 o más contratos y cuya
--           facturación acumulada supera los $40,000.00.
-- ============================================================================
PRINT N'--- CONSULTA 09: Clientes recurrentes con facturación > 40,000 ---';
SELECT 
    c.CustomerId,
    c.CustomerCode,
    c.LegalName,
    COUNT(h.ContractId) AS ContractsCount,
    SUM(h.SubtotalAmount) AS TotalBaseRental,
    SUM(h.TaxAmount) AS TotalTaxPaid,
    SUM(h.TotalAmount) AS TotalBilled
FROM dbo.Customers c
INNER JOIN dbo.RentalContractHeaders h ON c.CustomerId = h.CustomerId
WHERE h.ContractStatus IN ('Active', 'Completed')
GROUP BY 
    c.CustomerId,
    c.CustomerCode,
    c.LegalName
HAVING COUNT(h.ContractId) >= 2 
   AND SUM(h.TotalAmount) >= 40000.00
ORDER BY TotalBilled DESC;
GO

-- ============================================================================
-- CONSULTA 10: [FUNCIONES INTEGRADAS: CONCAT, UPPER, FORMAT, COALESCE, ISNULL]
-- Objetivo: Generar listado directivo de plantilla de empleados formateando nombres,
--           salarios en formato moneda local y supervisor inmediato.
-- ============================================================================
PRINT N'--- CONSULTA 10: Directorio corporativo de empleados con funciones integradas ---';
SELECT 
    e.EmployeeId,
    e.EmployeeNumber,
    UPPER(CONCAT(e.LastName, N', ', e.FirstName)) AS FormattedFullName,
    e.JobTitle,
    b.BranchName,
    FORMAT(e.MonthlySalary, 'C', 'es-MX') AS FormattedSalary,
    COALESCE(CONCAT(sup.FirstName, N' ', sup.LastName), N'-- Director General / Sin Supervisor --') AS SupervisorName,
    ISNULL(e.Phone, N'Sin Teléfono') AS ContactPhone
FROM dbo.Employees e
INNER JOIN dbo.Branches b ON e.BranchId = b.BranchId
LEFT JOIN dbo.Employees sup ON e.SupervisorId = sup.EmployeeId
WHERE e.IsActive = 1
ORDER BY b.BranchName, e.LastName;
GO

-- ============================================================================
-- CONSULTA 11: [INNER JOIN MULTI-TABLA: UNIDADES CON MODELO, MARCA Y CATEGORÍA]
-- Objetivo: Ficha técnica detallada de flota operativa con especificaciones métricas.
-- ============================================================================
PRINT N'--- CONSULTA 11: Ficha técnica métrica de flota vehicular ---';
SELECT 
    u.UnitInternalCode,
    u.SerialNumber,
    m.ModelName,
    c.CategoryName,
    b.BrandName,
    m.PowerSource,
    CONCAT(CAST(m.OperatingWeightKg AS VARCHAR(15)), ' kg') AS WeightFormatted,
    CONCAT(CAST(m.FuelTankCapacityLiters AS VARCHAR(15)), ' L') AS FuelCapacityFormatted,
    CONCAT(CAST(u.CurrentHourMeter AS VARCHAR(15)), ' h') AS CurrentHoursFormatted,
    FORMAT(m.DailyRentalRate, 'C', 'es-MX') AS DailyRateFormatted,
    br.BranchName AS CurrentLocation
FROM dbo.MachineryUnits u
INNER JOIN dbo.MachineryModels m ON u.ModelId = m.ModelId
INNER JOIN dbo.MachineryCategories c ON m.CategoryId = c.CategoryId
INNER JOIN dbo.Brands b ON m.BrandId = b.BrandId
INNER JOIN dbo.Branches br ON u.CurrentBranchId = br.BranchId
WHERE u.IsActive = 1
ORDER BY c.CategoryName, m.OperatingWeightKg DESC;
GO

-- ============================================================================
-- CONSULTA 12: [INNER JOIN: 4 TABLAS EN EL PROCESO CONTRACTUAL]
-- Objetivo: Auditoría de contratos de renta vinculando encabezado, detalle de línea,
--           unidad asignada y método de pago.
-- ============================================================================
PRINT N'--- CONSULTA 12: Desglose contractual con detalles de maquinaria ---';
SELECT 
    h.ContractFolio,
    h.ContractDate,
    c.LegalName AS CustomerName,
    u.UnitInternalCode,
    m.ModelName,
    d.RentalDays,
    d.AppliedDailyRate,
    d.LineSubtotal,
    pm.MethodName AS PaymentMethod,
    d.IsReturned
FROM dbo.RentalContractHeaders h
INNER JOIN dbo.Customers c ON h.CustomerId = c.CustomerId
INNER JOIN dbo.RentalContractDetails d ON h.ContractId = d.ContractId
INNER JOIN dbo.MachineryUnits u ON d.UnitId = u.UnitId
INNER JOIN dbo.MachineryModels m ON u.ModelId = m.ModelId
INNER JOIN dbo.PaymentMethods pm ON h.PaymentMethodId = pm.PaymentMethodId
WHERE h.ContractStatus <> 'Cancelled'
ORDER BY h.ContractFolio, d.ContractDetailId;
GO

-- ============================================================================
-- CONSULTA 13: [LEFT JOIN: ENTIDADES SIN MOVIMIENTOS HISTÓRICOS]
-- Objetivo: Identificar clientes sin contratos y unidades que nunca han
--           requerido ingreso a taller de mantenimiento.
-- ============================================================================
PRINT N'--- CONSULTA 13: Clientes sin contratos y unidades sin historial de taller ---';
-- Parte A: Clientes sin contratos
SELECT 
    c.CustomerId,
    c.CustomerCode,
    c.LegalName,
    N'Cliente Nuevo Sin Contratos' AS ProspectStatus
FROM dbo.Customers c
LEFT JOIN dbo.RentalContractHeaders h ON c.CustomerId = h.CustomerId
WHERE h.ContractId IS NULL;

-- Parte B: Unidades de maquinaria sin órdenes de taller
SELECT 
    u.UnitId,
    u.UnitInternalCode,
    m.ModelName,
    u.CurrentHourMeter,
    N'Unidad con Cero Averías' AS MaintenanceRecordStatus
FROM dbo.MachineryUnits u
INNER JOIN dbo.MachineryModels m ON u.ModelId = m.ModelId
LEFT JOIN dbo.MaintenanceOrderHeaders mo ON u.UnitId = mo.UnitId
WHERE mo.MaintenanceOrderId IS NULL AND u.IsActive = 1;
GO

-- ============================================================================
-- CONSULTA 14: [JOIN DE 5 O MÁS TABLAS: 8 TABLAS RELACIONADAS EN INSPECCIÓN]
-- Objetivo: Trazabilidad integral de siniestros, daños y penalizaciones conectando
--           Inspección, Detalle, Contrato, Cliente, Unidad, Modelo, Severidad y Empleado.
-- ============================================================================
PRINT N'--- CONSULTA 14: Trazabilidad integral de daños en inspecciones (8 tablas) ---';
SELECT 
    ih.InspectionFolio,
    ih.InspectionDate,
    ch.ContractFolio,
    cust.LegalName AS CustomerName,
    u.UnitInternalCode,
    m.ModelName,
    cat.CategoryName,
    sev.SeverityName,
    sev.SurchargePercentage AS SeveritySurchargePct,
    id.ExcessHours,
    id.ExcessHoursCharge,
    id.FuelDeficitLiters,
    id.DamageDescription,
    id.EstimatedRepairCost,
    id.TotalLineExtraCharge,
    CONCAT(emp.FirstName, N' ', emp.LastName) AS InspectorName
FROM dbo.ReturnInspectionHeaders ih
INNER JOIN dbo.ReturnInspectionDetails id ON ih.InspectionId = id.InspectionId
INNER JOIN dbo.RentalContractHeaders ch ON ih.ContractId = ch.ContractId
INNER JOIN dbo.Customers cust ON ch.CustomerId = cust.CustomerId
INNER JOIN dbo.MachineryUnits u ON id.UnitId = u.UnitId
INNER JOIN dbo.MachineryModels m ON u.ModelId = m.ModelId
INNER JOIN dbo.MachineryCategories cat ON m.CategoryId = cat.CategoryId
INNER JOIN dbo.DamageSeverityLevels sev ON id.SeverityLevelId = sev.SeverityLevelId
INNER JOIN dbo.Employees emp ON ih.InspectorEmployeeId = emp.EmployeeId
ORDER BY id.TotalLineExtraCharge DESC;
GO

-- ============================================================================
-- CONSULTA 15: [SUBCONSULTAS: NORMAL ESCALAR + CORRELACIONADA CON EXISTS]
-- Objetivo: Demostrar subconsultas independientes y correlacionadas.
-- ============================================================================
PRINT N'--- CONSULTA 15A: Modelos con tarifa diaria superior al promedio general ---';
-- Subconsulta normal: modelos cuya tarifa diaria excede el promedio del mercado
SELECT 
    m.ModelId,
    m.ModelCode,
    m.ModelName,
    m.DailyRentalRate,
    (SELECT ROUND(AVG(DailyRentalRate), 2) FROM dbo.MachineryModels WHERE IsActive = 1) AS OverallAvgRate,
    (m.DailyRentalRate - (SELECT AVG(DailyRentalRate) FROM dbo.MachineryModels WHERE IsActive = 1)) AS DifferenceFromAvg
FROM dbo.MachineryModels m
WHERE m.IsActive = 1
  AND m.DailyRentalRate > (SELECT AVG(DailyRentalRate) FROM dbo.MachineryModels WHERE IsActive = 1)
ORDER BY m.DailyRentalRate DESC;

PRINT N'--- CONSULTA 15B: Clientes con al menos una penalización por daños (EXISTS) ---';
-- Subconsulta correlacionada: Clientes con registros en inspecciones de retorno con daño
SELECT 
    c.CustomerId,
    c.CustomerCode,
    c.LegalName,
    c.CreditLimit
FROM dbo.Customers c
WHERE EXISTS (
    SELECT 1
    FROM dbo.RentalContractHeaders h
    INNER JOIN dbo.ReturnInspectionHeaders ih ON h.ContractId = ih.ContractId
    INNER JOIN dbo.ReturnInspectionDetails id ON ih.InspectionId = id.InspectionId
    WHERE h.CustomerId = c.CustomerId
      AND id.TotalLineExtraCharge > 0.00
);
GO

-- ============================================================================
-- CONSULTA 16: [LOS 4 OPERADORES SET: UNION, UNION ALL, INTERSECT, EXCEPT]
-- Objetivo: Demostración comparativa de los operadores de teoría de conjuntos.
-- ============================================================================
PRINT N'--- CONSULTA 16A: UNION (Directorio unificado de contactos Clientes U Proveedores) ---';
SELECT ContactName, Phone, Email, N'Cliente' AS EntityType
FROM dbo.Customers
WHERE IsActive = 1
UNION
SELECT ContactName, Phone, Email, N'Proveedor' AS EntityType
FROM dbo.Suppliers
WHERE IsActive = 1
ORDER BY ContactName;

PRINT N'--- CONSULTA 16B: UNION ALL (Flujo combinado de Folios de Operación) ---';
SELECT ContractFolio AS FolioNumber, ContractDate AS EventDate, N'Renta' AS FlowType
FROM dbo.RentalContractHeaders
UNION ALL
SELECT PurchaseFolio AS FolioNumber, OrderDate AS EventDate, N'Compra' AS FlowType
FROM dbo.PurchaseOrderHeaders
ORDER BY EventDate DESC;

PRINT N'--- CONSULTA 16C: INTERSECT (Métodos de pago admitidos para Clientes Y Proveedores) ---';
SELECT pm.PaymentMethodId, pm.MethodCode, pm.MethodName
FROM dbo.PaymentMethods pm
INNER JOIN dbo.Customers c ON pm.PaymentMethodId = c.PreferredPaymentMethodId
INTERSECT
SELECT pm.PaymentMethodId, pm.MethodCode, pm.MethodName
FROM dbo.PaymentMethods pm
INNER JOIN dbo.Suppliers s ON pm.PaymentMethodId = s.PaymentMethodId;

PRINT N'--- CONSULTA 16D: EXCEPT (Sucursales con unidades pero SIN contratos vencidos) ---';
SELECT b.BranchId, b.BranchName
FROM dbo.Branches b
INNER JOIN dbo.MachineryUnits u ON b.BranchId = u.CurrentBranchId
EXCEPT
SELECT b.BranchId, b.BranchName
FROM dbo.Branches b
INNER JOIN dbo.RentalContractHeaders h ON b.BranchId = h.BranchId
WHERE h.ContractStatus = 'Overdue';
GO

PRINT N'Ejecución de las 16 consultas analíticas completada exitosamente.';
GO
