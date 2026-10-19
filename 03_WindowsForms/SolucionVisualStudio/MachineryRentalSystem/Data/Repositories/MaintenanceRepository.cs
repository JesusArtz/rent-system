using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;

namespace MachineryRentalSystem.Data.Repositories
{
    /// <summary>
    /// Repositorio de acceso a datos para órdenes de servicio preventivo y correctivo,
    /// detalles de refacciones, insumos y seguimiento de alertas de mantenimiento.
    /// </summary>
    public sealed class MaintenanceRepository
    {
        /// <summary>
        /// Obtiene el catálogo de órdenes de mantenimiento con datos de la unidad, técnico y proveedor.
        /// </summary>
        public DataTable GetMaintenanceOrders(int? branchId = null, string? statusFilter = null)
        {
            var sql = @"
                SELECT 
                    moh.MaintenanceOrderId,
                    moh.OrderFolio,
                    moh.UnitId,
                    u.UnitInternalCode,
                    u.SerialNumber,
                    m.ModelCode,
                    m.ModelName,
                    moh.MaintenanceTypeId,
                    mt.TypeCode AS MaintenanceTypeCode,
                    mt.TypeName AS MaintenanceTypeName,
                    mt.IsPreventive,
                    moh.TechnicianEmployeeId,
                    e.FirstName + ' ' + e.LastName AS TechnicianFullName,
                    moh.SupplierId,
                    s.CompanyName AS SupplierCompanyName,
                    moh.OriginInspectionId,
                    moh.OpenedDate,
                    moh.ScheduledCompletionDate,
                    moh.ActualCompletionDate,
                    moh.HourMeterAtEntry,
                    moh.HourMeterAtExit,
                    moh.LaborCost,
                    moh.PartsCost,
                    moh.TotalMaintenanceCost,
                    moh.OrderStatus,
                    moh.TechnicalDiagnosis,
                    br.BranchId,
                    br.BranchName
                FROM dbo.MaintenanceOrderHeaders moh
                INNER JOIN dbo.MachineryUnits u ON moh.UnitId = u.UnitId
                INNER JOIN dbo.MachineryModels m ON u.ModelId = m.ModelId
                INNER JOIN dbo.MaintenanceTypes mt ON moh.MaintenanceTypeId = mt.MaintenanceTypeId
                INNER JOIN dbo.Branches br ON u.CurrentBranchId = br.BranchId
                INNER JOIN dbo.Employees e ON moh.TechnicianEmployeeId = e.EmployeeId
                LEFT JOIN dbo.Suppliers s ON moh.SupplierId = s.SupplierId
                WHERE 1 = 1 ";

            var parameters = new List<SqlParameter>();

            if (branchId.HasValue && branchId.Value > 0)
            {
                sql += " AND br.BranchId = @BranchId ";
                parameters.Add(DatabaseConnectionFactory.CreateParam("@BranchId", SqlDbType.Int, branchId.Value));
            }

            if (!string.IsNullOrWhiteSpace(statusFilter) && !string.Equals(statusFilter, "Todos", StringComparison.OrdinalIgnoreCase))
            {
                sql += " AND moh.OrderStatus = @OrderStatus ";
                parameters.Add(DatabaseConnectionFactory.CreateParam("@OrderStatus", SqlDbType.VarChar, statusFilter));
            }

            sql += " ORDER BY moh.MaintenanceOrderId DESC;";

            return DatabaseConnectionFactory.ExecuteDataTable(sql, CommandType.Text, parameters.ToArray());
        }

        /// <summary>
        /// Obtiene los conceptos de refacciones, lubricantes y mano de obra de una orden.
        /// </summary>
        public DataTable GetMaintenanceOrderDetails(int maintenanceOrderId)
        {
            const string sql = @"
                SELECT 
                    MaintenanceDetailId,
                    MaintenanceOrderId,
                    TaskOrPartDescription,
                    ItemType,
                    Quantity,
                    MetricUnitCode,
                    UnitCost,
                    LineTotalCost,
                    IsCompleted
                FROM dbo.MaintenanceOrderDetails
                WHERE MaintenanceOrderId = @MaintenanceOrderId
                ORDER BY MaintenanceDetailId ASC;";

            var param = DatabaseConnectionFactory.CreateParam("@MaintenanceOrderId", SqlDbType.Int, maintenanceOrderId);
            return DatabaseConnectionFactory.ExecuteDataTable(sql, CommandType.Text, param);
        }

        /// <summary>
        /// Obtiene las unidades que requieren mantenimiento preventivo desde dbo.vw_UnitsPendingPreventiveMaintenance.
        /// </summary>
        public DataTable GetUnitsPendingPreventiveMaintenance()
        {
            const string sql = @"
                SELECT 
                    UnitId,
                    UnitInternalCode,
                    SerialNumber,
                    ModelCode,
                    ModelName,
                    CategoryName,
                    BrandName,
                    BranchId,
                    BranchName,
                    CurrentHourMeter,
                    LastMaintenanceHourMeter,
                    HoursSinceLastMaintenance,
                    MaintenanceIntervalHours,
                    RemainingHoursBeforeService,
                    PctIntervalConsumed,
                    PreventiveAlertStatus
                FROM dbo.vw_UnitsPendingPreventiveMaintenance
                ORDER BY HoursSinceLastMaintenance DESC;";

            return DatabaseConnectionFactory.ExecuteDataTable(sql, CommandType.Text);
        }

        /// <summary>
        /// Crea una orden de mantenimiento preventivo o correctivo e ingresa la unidad a taller
        /// actualizando su estado a MAINT_PREV o MAINT_CORR.
        /// </summary>
        public int CreateMaintenanceOrder(
            string orderFolio,
            int unitId,
            int maintenanceTypeId,
            int technicianEmployeeId,
            int? supplierId,
            DateTime scheduledCompletionDate,
            decimal hourMeterAtEntry,
            decimal laborCost,
            string technicalDiagnosis)
        {
            const string sql = @"
                DECLARE @NewOrderId INT;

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
                    @OrderFolio,
                    @UnitId,
                    @MaintenanceTypeId,
                    @TechnicianEmployeeId,
                    @SupplierId,
                    NULL,
                    SYSDATETIME(),
                    @ScheduledCompletionDate,
                    NULL,
                    @HourMeterAtEntry,
                    NULL,
                    @LaborCost,
                    0.00,
                    @LaborCost,
                    'Open',
                    @TechnicalDiagnosis
                );

                SET @NewOrderId = SCOPE_IDENTITY();

                DECLARE @IsPrev BIT;
                SELECT @IsPrev = IsPreventive FROM dbo.MaintenanceTypes WHERE MaintenanceTypeId = @MaintenanceTypeId;

                DECLARE @NewStatusId INT;
                SELECT @NewStatusId = UnitStatusId 
                FROM dbo.UnitStatuses 
                WHERE StatusCode = CASE WHEN @IsPrev = 1 THEN 'MAINT_PREV' ELSE 'MAINT_CORR' END;

                UPDATE dbo.MachineryUnits 
                SET UnitStatusId = @NewStatusId 
                WHERE UnitId = @UnitId;

                SELECT @NewOrderId;";

            var pFolio = DatabaseConnectionFactory.CreateParam("@OrderFolio", SqlDbType.VarChar, orderFolio);
            var pUnit = DatabaseConnectionFactory.CreateParam("@UnitId", SqlDbType.Int, unitId);
            var pType = DatabaseConnectionFactory.CreateParam("@MaintenanceTypeId", SqlDbType.Int, maintenanceTypeId);
            var pTech = DatabaseConnectionFactory.CreateParam("@TechnicianEmployeeId", SqlDbType.Int, technicianEmployeeId);
            var pSupp = DatabaseConnectionFactory.CreateParam("@SupplierId", SqlDbType.Int, (object?)supplierId ?? DBNull.Value);
            var pSched = DatabaseConnectionFactory.CreateParam("@ScheduledCompletionDate", SqlDbType.Date, scheduledCompletionDate.Date);
            var pHour = DatabaseConnectionFactory.CreateParam("@HourMeterAtEntry", SqlDbType.Decimal, hourMeterAtEntry);
            var pLabor = DatabaseConnectionFactory.CreateParam("@LaborCost", SqlDbType.Decimal, laborCost);
            var pDiag = DatabaseConnectionFactory.CreateParam("@TechnicalDiagnosis", SqlDbType.NVarChar, technicalDiagnosis);

            var result = DatabaseConnectionFactory.ExecuteScalar(
                sql,
                CommandType.Text,
                pFolio, pUnit, pType, pTech, pSupp, pSched, pHour, pLabor, pDiag);

            return result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;
        }

        /// <summary>
        /// Agrega una refacción, insumo o servicio de taller a una orden de mantenimiento
        /// y recalcula automáticamente los totales de refacciones y costo global.
        /// </summary>
        public int AddMaintenanceOrderDetail(
            int maintenanceOrderId,
            string description,
            string itemType,
            decimal quantity,
            string metricUnitCode,
            decimal unitCost)
        {
            const string sql = @"
                DECLARE @LineTotal DECIMAL(18,2) = ROUND(@Quantity * @UnitCost, 2);

                INSERT INTO dbo.MaintenanceOrderDetails (
                    MaintenanceOrderId,
                    TaskOrPartDescription,
                    ItemType,
                    Quantity,
                    MetricUnitCode,
                    UnitCost,
                    LineTotalCost,
                    IsCompleted
                )
                VALUES (
                    @MaintenanceOrderId,
                    @Description,
                    @ItemType,
                    @Quantity,
                    @MetricUnitCode,
                    @UnitCost,
                    @LineTotal,
                    1
                );

                DECLARE @NewDetailId INT = SCOPE_IDENTITY();

                UPDATE dbo.MaintenanceOrderHeaders
                SET PartsCost = (
                    SELECT ISNULL(SUM(LineTotalCost), 0.00) 
                    FROM dbo.MaintenanceOrderDetails 
                    WHERE MaintenanceOrderId = @MaintenanceOrderId
                ),
                TotalMaintenanceCost = LaborCost + (
                    SELECT ISNULL(SUM(LineTotalCost), 0.00) 
                    FROM dbo.MaintenanceOrderDetails 
                    WHERE MaintenanceOrderId = @MaintenanceOrderId
                )
                WHERE MaintenanceOrderId = @MaintenanceOrderId;

                SELECT @NewDetailId;";

            var pOrder = DatabaseConnectionFactory.CreateParam("@MaintenanceOrderId", SqlDbType.Int, maintenanceOrderId);
            var pDesc = DatabaseConnectionFactory.CreateParam("@Description", SqlDbType.NVarChar, description);
            var pItem = DatabaseConnectionFactory.CreateParam("@ItemType", SqlDbType.VarChar, itemType);
            var pQty = DatabaseConnectionFactory.CreateParam("@Quantity", SqlDbType.Decimal, quantity);
            var pMetric = DatabaseConnectionFactory.CreateParam("@MetricUnitCode", SqlDbType.VarChar, metricUnitCode);
            var pCost = DatabaseConnectionFactory.CreateParam("@UnitCost", SqlDbType.Decimal, unitCost);

            var result = DatabaseConnectionFactory.ExecuteScalar(sql, CommandType.Text, pOrder, pDesc, pItem, pQty, pMetric, pCost);
            return result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;
        }

        /// <summary>
        /// Finaliza una orden de mantenimiento, asienta el horómetro de salida,
        /// actualiza el horómetro de último servicio de la unidad y la libera a estado AVAILABLE.
        /// </summary>
        public void CompleteMaintenanceOrder(int maintenanceOrderId, decimal hourMeterAtExit)
        {
            const string sql = @"
                UPDATE dbo.MaintenanceOrderHeaders
                SET OrderStatus = 'Completed',
                    ActualCompletionDate = SYSDATETIME(),
                    HourMeterAtExit = @HourMeterAtExit
                WHERE MaintenanceOrderId = @MaintenanceOrderId;

                DECLARE @UnitId INT;
                SELECT @UnitId = UnitId FROM dbo.MaintenanceOrderHeaders WHERE MaintenanceOrderId = @MaintenanceOrderId;

                DECLARE @AvailStatusId INT;
                SELECT @AvailStatusId = UnitStatusId FROM dbo.UnitStatuses WHERE StatusCode = 'AVAILABLE';

                UPDATE dbo.MachineryUnits
                SET CurrentHourMeter = @HourMeterAtExit,
                    LastMaintenanceHourMeter = @HourMeterAtExit,
                    UnitStatusId = @AvailStatusId
                WHERE UnitId = @UnitId;";

            var pOrder = DatabaseConnectionFactory.CreateParam("@MaintenanceOrderId", SqlDbType.Int, maintenanceOrderId);
            var pHour = DatabaseConnectionFactory.CreateParam("@HourMeterAtExit", SqlDbType.Decimal, hourMeterAtExit);

            DatabaseConnectionFactory.ExecuteNonQuery(sql, CommandType.Text, pOrder, pHour);
        }
    }
}
