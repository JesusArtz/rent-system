using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;

namespace MachineryRentalSystem.Data.Repositories
{
    /// <summary>
    /// Repositorio de acceso a datos para los 5 reportes ejecutivos del sistema,
    /// indicadores del panel de control (Dashboard) y búsqueda histórica multicriterio.
    /// </summary>
    public sealed class ReportRepository
    {
        /// <summary>
        /// Obtiene los indicadores clave de desempeño (KPIs) para las tarjetas del FrmMainDashboard.
        /// </summary>
        public DataTable GetDashboardKpis(int? branchId = null)
        {
            var sql = @"
                SELECT 
                    (
                        SELECT COUNT(*) 
                        FROM dbo.MachineryUnits u 
                        INNER JOIN dbo.UnitStatuses s ON u.UnitStatusId = s.UnitStatusId 
                        WHERE s.StatusCode = 'AVAILABLE' 
                          AND u.IsActive = 1 
                          AND (@BranchId IS NULL OR u.CurrentBranchId = @BranchId)
                    ) AS AvailableUnitsCount,
                    (
                        SELECT COUNT(*) 
                        FROM dbo.RentalContractHeaders 
                        WHERE ContractStatus = 'Active' 
                          AND (@BranchId IS NULL OR BranchId = @BranchId)
                    ) AS ActiveContractsCount,
                    (
                        SELECT COUNT(*) 
                        FROM dbo.MaintenanceOrderHeaders moh 
                        INNER JOIN dbo.MachineryUnits u ON moh.UnitId = u.UnitId 
                        WHERE moh.OrderStatus IN ('Open', 'InProgress') 
                          AND (@BranchId IS NULL OR u.CurrentBranchId = @BranchId)
                    ) AS OpenMaintenanceCount,
                    (
                        SELECT COUNT(*) 
                        FROM dbo.MaintenanceOrderHeaders moh 
                        INNER JOIN dbo.MachineryUnits u ON moh.UnitId = u.UnitId 
                        WHERE moh.OrderStatus IN ('Open', 'InProgress') 
                          AND (@BranchId IS NULL OR u.CurrentBranchId = @BranchId)
                    ) AS OpenMaintenanceOrdersCount,
                    (
                        SELECT ISNULL(SUM(TotalAmount), 0.00) 
                        FROM dbo.RentalContractHeaders 
                        WHERE MONTH(ContractDate) = MONTH(SYSDATETIME()) 
                          AND YEAR(ContractDate) = YEAR(SYSDATETIME()) 
                          AND ContractStatus IN ('Active', 'Completed', 'Overdue') 
                          AND (@BranchId IS NULL OR BranchId = @BranchId)
                    ) AS MonthTotalRevenue,
                    (
                        SELECT ISNULL(SUM(TotalAmount), 0.00) 
                        FROM dbo.RentalContractHeaders 
                        WHERE MONTH(ContractDate) = MONTH(SYSDATETIME()) 
                          AND YEAR(ContractDate) = YEAR(SYSDATETIME()) 
                          AND ContractStatus IN ('Active', 'Completed', 'Overdue') 
                          AND (@BranchId IS NULL OR BranchId = @BranchId)
                    ) AS MonthlyRevenueAmount,
                    (
                        SELECT COUNT(*) 
                        FROM dbo.RentalContractHeaders 
                        WHERE ContractStatus = 'Overdue' 
                          AND (@BranchId IS NULL OR BranchId = @BranchId)
                    ) AS OverdueContractsCount;";

            var param = DatabaseConnectionFactory.CreateParam("@BranchId", SqlDbType.Int, (object?)branchId ?? DBNull.Value);
            return DatabaseConnectionFactory.ExecuteDataTable(sql, CommandType.Text, param);
        }

        /// <summary>
        /// REPORTE 1: Ingresos por Renta, Transporte, Recargos e IVA por Sucursal.
        /// Ejecuta el procedimiento almacenado dbo.usp_ReportRevenueByPeriodAndBranch.
        /// </summary>
        public DataTable GetReport1RevenueByPeriodAndBranch(
            DateTime startDate,
            DateTime endDate,
            int? branchId = null,
            int? categoryId = null)
        {
            var pStart = DatabaseConnectionFactory.CreateParam("@StartDate", SqlDbType.Date, startDate.Date);
            var pEnd = DatabaseConnectionFactory.CreateParam("@EndDate", SqlDbType.Date, endDate.Date);
            var pBranch = DatabaseConnectionFactory.CreateParam("@BranchId", SqlDbType.Int, (object?)branchId ?? DBNull.Value);
            var pCat = DatabaseConnectionFactory.CreateParam("@CategoryId", SqlDbType.Int, (object?)categoryId ?? DBNull.Value);

            return DatabaseConnectionFactory.ExecuteDataTable(
                "dbo.usp_ReportRevenueByPeriodAndBranch",
                CommandType.StoredProcedure,
                pStart, pEnd, pBranch, pCat);
        }

        /// <summary>
        /// REPORTE 2: Top Modelos de Maquinaria Más Rentables vs Costo de Mantenimiento.
        /// Consulta dbo.vw_TopMachineryModelsProfitability ordenado por utilidad neta.
        /// </summary>
        public DataTable GetReport2TopMachineryModelsProfitability()
        {
            const string sql = @"
                SELECT 
                    ModelId,
                    ModelCode,
                    ModelName,
                    CategoryName,
                    BrandName,
                    TotalDaysRented,
                    GrossRentalRevenue,
                    TotalMaintenanceCost,
                    NetProfit
                FROM dbo.vw_TopMachineryModelsProfitability
                ORDER BY NetProfit DESC;";

            return DatabaseConnectionFactory.ExecuteDataTable(sql, CommandType.Text);
        }

        /// <summary>
        /// REPORTE 3: Desempeño Operativo de Empleados, Inspectores y Técnicos.
        /// Consulta dbo.vw_EmployeeOperationalPerformance con filtro opcional de sucursal.
        /// </summary>
        public DataTable GetReport3EmployeeOperationalPerformance(string? branchName = null)
        {
            var sql = @"
                SELECT 
                    EmployeeId,
                    EmployeeNumber,
                    FullName,
                    JobTitle,
                    BranchName,
                    ContractsCreatedCount,
                    TotalContractRevenue,
                    InspectionsPerformedCount,
                    MaintenanceOrdersHandledCount
                FROM dbo.vw_EmployeeOperationalPerformance
                WHERE 1 = 1 ";

            var parameters = new List<SqlParameter>();
            if (!string.IsNullOrWhiteSpace(branchName) && !string.Equals(branchName, "Todas", StringComparison.OrdinalIgnoreCase))
            {
                sql += " AND BranchName = @BranchName ";
                parameters.Add(DatabaseConnectionFactory.CreateParam("@BranchName", SqlDbType.NVarChar, branchName));
            }

            sql += " ORDER BY TotalContractRevenue DESC;";

            return DatabaseConnectionFactory.ExecuteDataTable(sql, CommandType.Text, parameters.ToArray());
        }

        /// <summary>
        /// REPORTE 4: Alertas de Mantenimiento Preventivo por Horómetro y Backlog de Taller.
        /// Ejecuta el procedimiento almacenado dbo.usp_ReportMaintenanceAlertsAndBacklog.
        /// </summary>
        public DataTable GetReport4MaintenanceAlertsAndBacklog(int? branchId = null, bool includeOpenOrders = true)
        {
            var pBranch = DatabaseConnectionFactory.CreateParam("@BranchId", SqlDbType.Int, (object?)branchId ?? DBNull.Value);
            var pOpen = DatabaseConnectionFactory.CreateParam("@IncludeOpenOrders", SqlDbType.Bit, includeOpenOrders);

            return DatabaseConnectionFactory.ExecuteDataTable(
                "dbo.usp_ReportMaintenanceAlertsAndBacklog",
                CommandType.StoredProcedure,
                pBranch, pOpen);
        }

        /// <summary>
        /// REPORTE 5: Comparativo Mensual de Utilización e Ingresos por Sucursal.
        /// Consulta dbo.vw_MonthlyRevenueAndUtilizationByBranch.
        /// </summary>
        public DataTable GetReport5MonthlyUtilizationAndCustomerTiers(int? year = null, int? branchId = null)
        {
            var sql = @"
                SELECT 
                    ContractYear,
                    ContractMonth,
                    BranchId,
                    BranchName,
                    ContractsCount,
                    BaseRentalRevenue,
                    TransportRevenue,
                    SurchargesRevenue,
                    TaxTotal,
                    GrandTotalRevenue
                FROM dbo.vw_MonthlyRevenueAndUtilizationByBranch
                WHERE 1 = 1 ";

            var parameters = new List<SqlParameter>();

            if (year.HasValue && year.Value > 0)
            {
                sql += " AND ContractYear = @Year ";
                parameters.Add(DatabaseConnectionFactory.CreateParam("@Year", SqlDbType.Int, year.Value));
            }

            if (branchId.HasValue && branchId.Value > 0)
            {
                sql += " AND BranchId = @BranchId ";
                parameters.Add(DatabaseConnectionFactory.CreateParam("@BranchId", SqlDbType.Int, branchId.Value));
            }

            sql += " ORDER BY ContractYear DESC, ContractMonth DESC, BranchName ASC;";

            return DatabaseConnectionFactory.ExecuteDataTable(sql, CommandType.Text, parameters.ToArray());
        }

        /// <summary>
        /// Búsqueda histórica multicriterio para el formulario FrmOperationalHistorySearch.
        /// Permite alternar entre historial de contratos de renta e historial de devoluciones e inspecciones.
        /// </summary>
        public DataTable SearchOperationalHistory(
            string viewMode,
            DateTime startDate,
            DateTime endDate,
            int? branchId = null,
            string? statusFilter = null,
            string? searchText = null)
        {
            if (string.Equals(viewMode, "INSPECTIONS", StringComparison.OrdinalIgnoreCase))
            {
                var sql = @"
                    SELECT 
                        InspectionId,
                        InspectionFolio,
                        ContractId,
                        ContractFolio,
                        BranchId,
                        BranchName,
                        CustomerId,
                        LegalName,
                        UnitId,
                        UnitInternalCode,
                        ModelCode,
                        ModelName,
                        InspectorEmployeeId,
                        InspectorFullName,
                        InspectionDate,
                        LateReturnDays,
                        LateReturnPenaltyAmount,
                        TotalFuelDeficitLiters,
                        FuelRefillChargeAmount,
                        SeverityCode,
                        SeverityName,
                        EstimatedRepairCost,
                        TotalDamageChargeAmount,
                        TotalExtraChargeAmount,
                        DepositRefundedAmount,
                        InspectionResultStatus,
                        RequiresMaintenance,
                        InspectorComments
                    FROM dbo.vw_ReturnInspectionsWithDamages
                    WHERE CAST(InspectionDate AS DATE) BETWEEN @StartDate AND @EndDate ";

                var parameters = new List<SqlParameter>
                {
                    DatabaseConnectionFactory.CreateParam("@StartDate", SqlDbType.Date, startDate.Date),
                    DatabaseConnectionFactory.CreateParam("@EndDate", SqlDbType.Date, endDate.Date)
                };

                if (branchId.HasValue && branchId.Value > 0)
                {
                    sql += " AND BranchId = @BranchId ";
                    parameters.Add(DatabaseConnectionFactory.CreateParam("@BranchId", SqlDbType.Int, branchId.Value));
                }

                if (!string.IsNullOrWhiteSpace(statusFilter) && !string.Equals(statusFilter, "Todos", StringComparison.OrdinalIgnoreCase))
                {
                    sql += " AND InspectionResultStatus = @StatusFilter ";
                    parameters.Add(DatabaseConnectionFactory.CreateParam("@StatusFilter", SqlDbType.VarChar, statusFilter));
                }

                if (!string.IsNullOrWhiteSpace(searchText))
                {
                    sql += " AND (InspectionFolio LIKE @SearchText OR ContractFolio LIKE @SearchText OR LegalName LIKE @SearchText OR UnitInternalCode LIKE @SearchText) ";
                    parameters.Add(DatabaseConnectionFactory.CreateParam("@SearchText", SqlDbType.NVarChar, "%" + searchText.Trim() + "%"));
                }

                sql += " ORDER BY InspectionId DESC;";

                return DatabaseConnectionFactory.ExecuteDataTable(sql, CommandType.Text, parameters.ToArray());
            }
            else
            {
                var sql = @"
                    SELECT 
                        ContractId,
                        ContractFolio,
                        CustomerId,
                        CustomerCode,
                        LegalName,
                        TaxId,
                        BranchId,
                        BranchName,
                        EmployeeId,
                        EmployeeFullName,
                        PaymentMethodId,
                        MethodName,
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
                        TotalUnitsRented,
                        TotalExtraSurcharges
                    FROM dbo.vw_RentalContractsFullSummary
                    WHERE CAST(ContractDate AS DATE) BETWEEN @StartDate AND @EndDate ";

                var parameters = new List<SqlParameter>
                {
                    DatabaseConnectionFactory.CreateParam("@StartDate", SqlDbType.Date, startDate.Date),
                    DatabaseConnectionFactory.CreateParam("@EndDate", SqlDbType.Date, endDate.Date)
                };

                if (branchId.HasValue && branchId.Value > 0)
                {
                    sql += " AND BranchId = @BranchId ";
                    parameters.Add(DatabaseConnectionFactory.CreateParam("@BranchId", SqlDbType.Int, branchId.Value));
                }

                if (!string.IsNullOrWhiteSpace(statusFilter) && !string.Equals(statusFilter, "Todos", StringComparison.OrdinalIgnoreCase))
                {
                    sql += " AND ContractStatus = @StatusFilter ";
                    parameters.Add(DatabaseConnectionFactory.CreateParam("@StatusFilter", SqlDbType.VarChar, statusFilter));
                }

                if (!string.IsNullOrWhiteSpace(searchText))
                {
                    sql += " AND (ContractFolio LIKE @SearchText OR LegalName LIKE @SearchText OR CustomerCode LIKE @SearchText) ";
                    parameters.Add(DatabaseConnectionFactory.CreateParam("@SearchText", SqlDbType.NVarChar, "%" + searchText.Trim() + "%"));
                }

                sql += " ORDER BY ContractId DESC;";

                return DatabaseConnectionFactory.ExecuteDataTable(sql, CommandType.Text, parameters.ToArray());
            }
        }
    }
}
