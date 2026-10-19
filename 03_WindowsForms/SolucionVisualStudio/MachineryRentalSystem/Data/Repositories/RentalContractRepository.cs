using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using MachineryRentalSystem.Models;

namespace MachineryRentalSystem.Data.Repositories
{
    /// <summary>
    /// Repositorio de acceso a datos para gestión de contratos de renta, detalles de maquinaria,
    /// cotizaciones, adición de unidades y cancelaciones.
    /// </summary>
    public sealed class RentalContractRepository
    {
        /// <summary>
        /// Obtiene el resumen de contratos de renta desde dbo.vw_RentalContractsFullSummary
        /// con filtros opcionales de sucursal, estado, rango de fechas y texto.
        /// </summary>
        public DataTable GetContractsSummary(
            int? branchId = null,
            string? statusFilter = null,
            DateTime? startDate = null,
            DateTime? endDate = null,
            string? searchText = null)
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
                WHERE 1 = 1 ";

            var parameters = new List<SqlParameter>();

            if (branchId.HasValue && branchId.Value > 0)
            {
                sql += " AND BranchId = @BranchId ";
                parameters.Add(DatabaseConnectionFactory.CreateParam("@BranchId", SqlDbType.Int, branchId.Value));
            }

            if (!string.IsNullOrWhiteSpace(statusFilter) && !string.Equals(statusFilter, "Todos", StringComparison.OrdinalIgnoreCase))
            {
                sql += " AND ContractStatus = @ContractStatus ";
                parameters.Add(DatabaseConnectionFactory.CreateParam("@ContractStatus", SqlDbType.VarChar, statusFilter));
            }

            if (startDate.HasValue)
            {
                sql += " AND CAST(ContractDate AS DATE) >= @StartDate ";
                parameters.Add(DatabaseConnectionFactory.CreateParam("@StartDate", SqlDbType.Date, startDate.Value.Date));
            }

            if (endDate.HasValue)
            {
                sql += " AND CAST(ContractDate AS DATE) <= @EndDate ";
                parameters.Add(DatabaseConnectionFactory.CreateParam("@EndDate", SqlDbType.Date, endDate.Value.Date));
            }

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                sql += " AND (ContractFolio LIKE @SearchText OR LegalName LIKE @SearchText OR CustomerCode LIKE @SearchText) ";
                parameters.Add(DatabaseConnectionFactory.CreateParam("@SearchText", SqlDbType.NVarChar, "%" + searchText.Trim() + "%"));
            }

            sql += " ORDER BY ContractId DESC;";

            return DatabaseConnectionFactory.ExecuteDataTable(sql, CommandType.Text, parameters.ToArray());
        }

        /// <summary>
        /// Obtiene los detalles de unidades asociadas a un contrato de renta específico.
        /// </summary>
        public DataTable GetContractDetails(int contractId)
        {
            const string sql = @"
                SELECT 
                    d.ContractDetailId,
                    d.ContractId,
                    d.UnitId,
                    u.UnitInternalCode,
                    u.SerialNumber,
                    m.ModelId,
                    m.ModelCode,
                    m.ModelName,
                    m.PowerSource,
                    m.OperatingWeightKg,
                    d.RentalDays,
                    d.AppliedDailyRate,
                    d.IncludedHoursPerDay,
                    d.StartHourMeter,
                    d.EndHourMeter,
                    d.DispatchedFuelLiters,
                    d.LineDepositAmount,
                    d.LineSubtotal,
                    d.IsReturned
                FROM dbo.RentalContractDetails d
                INNER JOIN dbo.MachineryUnits u ON d.UnitId = u.UnitId
                INNER JOIN dbo.MachineryModels m ON u.ModelId = m.ModelId
                WHERE d.ContractId = @ContractId
                ORDER BY d.ContractDetailId ASC;";

            var param = DatabaseConnectionFactory.CreateParam("@ContractId", SqlDbType.Int, contractId);
            return DatabaseConnectionFactory.ExecuteDataTable(sql, CommandType.Text, param);
        }

        /// <summary>
        /// Obtiene los contratos en estado Active u Overdue listos para proceso de inspección y devolución.
        /// </summary>
        public DataTable GetActiveContractsForInspection(int? branchId = null)
        {
            var sql = @"
                SELECT 
                    h.ContractId,
                    h.ContractFolio,
                    h.CustomerId,
                    c.CustomerCode,
                    c.LegalName AS CustomerLegalName,
                    h.BranchId,
                    h.ScheduledStartDate,
                    h.ScheduledEndDate,
                    h.DepositAmount,
                    h.TotalAmount,
                    h.ContractStatus
                FROM dbo.RentalContractHeaders h
                INNER JOIN dbo.Customers c ON h.CustomerId = c.CustomerId
                WHERE h.ContractStatus IN ('Active', 'Overdue') ";

            var parameters = new List<SqlParameter>();
            if (branchId.HasValue && branchId.Value > 0)
            {
                sql += " AND h.BranchId = @BranchId ";
                parameters.Add(DatabaseConnectionFactory.CreateParam("@BranchId", SqlDbType.Int, branchId.Value));
            }

            sql += " ORDER BY h.ContractId DESC;";

            return DatabaseConnectionFactory.ExecuteDataTable(sql, CommandType.Text, parameters.ToArray());
        }

        /// <summary>
        /// Obtiene las unidades aún pendientes de devolución (IsReturned = 0) para un contrato.
        /// </summary>
        public DataTable GetUnreturnedUnitsByContract(int contractId)
        {
            const string sql = @"
                SELECT 
                    d.ContractDetailId,
                    d.ContractId,
                    d.UnitId,
                    u.UnitInternalCode,
                    u.SerialNumber,
                    m.ModelId,
                    m.ModelCode,
                    m.ModelName,
                    m.HourlyRentalRate,
                    d.RentalDays,
                    d.AppliedDailyRate,
                    d.IncludedHoursPerDay,
                    d.StartHourMeter,
                    d.DispatchedFuelLiters,
                    d.LineDepositAmount,
                    d.LineSubtotal,
                    u.CurrentOdometerKm,
                    u.CurrentFuelLevelLiters
                FROM dbo.RentalContractDetails d
                INNER JOIN dbo.MachineryUnits u ON d.UnitId = u.UnitId
                INNER JOIN dbo.MachineryModels m ON u.ModelId = m.ModelId
                WHERE d.ContractId = @ContractId 
                  AND d.IsReturned = 0
                ORDER BY d.ContractDetailId ASC;";

            var param = DatabaseConnectionFactory.CreateParam("@ContractId", SqlDbType.Int, contractId);
            return DatabaseConnectionFactory.ExecuteDataTable(sql, CommandType.Text, param);
        }

        /// <summary>
        /// Invoca el procedimiento almacenado transaccional dbo.usp_RentalContractCreate
        /// y retorna el ID del contrato recién creado.
        /// </summary>
        public int CreateRentalContract(RentalContractRequest request)
        {
            var pContractFolio = DatabaseConnectionFactory.CreateParam("@ContractFolio", SqlDbType.VarChar, request.ContractFolio);
            var pCustomerId = DatabaseConnectionFactory.CreateParam("@CustomerId", SqlDbType.Int, request.CustomerId);
            var pBranchId = DatabaseConnectionFactory.CreateParam("@BranchId", SqlDbType.Int, request.BranchId);
            var pEmployeeId = DatabaseConnectionFactory.CreateParam("@EmployeeId", SqlDbType.Int, request.EmployeeId);
            var pPaymentMethodId = DatabaseConnectionFactory.CreateParam("@PaymentMethodId", SqlDbType.Int, request.PaymentMethodId);
            var pStartDate = DatabaseConnectionFactory.CreateParam("@ScheduledStartDate", SqlDbType.Date, request.ScheduledStartDate.Date);
            var pEndDate = DatabaseConnectionFactory.CreateParam("@ScheduledEndDate", SqlDbType.Date, request.ScheduledEndDate.Date);
            var pAddress = DatabaseConnectionFactory.CreateParam("@DeliveryAddress", SqlDbType.NVarChar, request.DeliveryAddress);
            var pDistance = DatabaseConnectionFactory.CreateParam("@DeliveryDistanceKm", SqlDbType.Decimal, request.DeliveryDistanceKm);
            var pUnitId = DatabaseConnectionFactory.CreateParam("@UnitId", SqlDbType.Int, request.PrimaryUnitId);
            var pSupervisor = DatabaseConnectionFactory.CreateParam("@ApprovedBySupervisorId", SqlDbType.Int, (object?)request.ApprovedBySupervisorId ?? DBNull.Value);
            var pNotes = DatabaseConnectionFactory.CreateParam("@Notes", SqlDbType.NVarChar, (object?)request.Notes ?? DBNull.Value);
            var pOut = new SqlParameter("@NewContractId", SqlDbType.Int) { Direction = ParameterDirection.Output };

            var table = DatabaseConnectionFactory.ExecuteDataTable(
                "dbo.usp_RentalContractCreate",
                CommandType.StoredProcedure,
                pContractFolio,
                pCustomerId,
                pBranchId,
                pEmployeeId,
                pPaymentMethodId,
                pStartDate,
                pEndDate,
                pAddress,
                pDistance,
                pUnitId,
                pSupervisor,
                pNotes,
                pOut);

            if (pOut.Value != null && pOut.Value != DBNull.Value)
            {
                return Convert.ToInt32(pOut.Value);
            }

            if (table.Rows.Count > 0 && table.Columns.Contains("ContractId"))
            {
                return Convert.ToInt32(table.Rows[0]["ContractId"]);
            }

            return 0;
        }

        /// <summary>
        /// Agrega una unidad adicional a un contrato borrador o activo mediante dbo.usp_RentalContractAddUnitDetail.
        /// </summary>
        public void AddUnitToContract(int contractId, int unitId)
        {
            var pContractId = DatabaseConnectionFactory.CreateParam("@ContractId", SqlDbType.Int, contractId);
            var pUnitId = DatabaseConnectionFactory.CreateParam("@UnitId", SqlDbType.Int, unitId);

            DatabaseConnectionFactory.ExecuteNonQuery(
                "dbo.usp_RentalContractAddUnitDetail",
                CommandType.StoredProcedure,
                pContractId,
                pUnitId);
        }

        /// <summary>
        /// Cancela un contrato borrador o activo sin devoluciones mediante dbo.usp_RentalContractCancel.
        /// </summary>
        public void CancelRentalContract(int contractId, int employeeId, string cancellationReason)
        {
            var pContractId = DatabaseConnectionFactory.CreateParam("@ContractId", SqlDbType.Int, contractId);
            var pEmployeeId = DatabaseConnectionFactory.CreateParam("@EmployeeId", SqlDbType.Int, employeeId);
            var pReason = DatabaseConnectionFactory.CreateParam("@CancellationReason", SqlDbType.NVarChar, cancellationReason);

            DatabaseConnectionFactory.ExecuteNonQuery(
                "dbo.usp_RentalContractCancel",
                CommandType.StoredProcedure,
                pContractId,
                pEmployeeId,
                pReason);
        }

        /// <summary>
        /// Consulta el total acumulado o estimado de recargos del contrato mediante la función ufn_CalculateContractTotalSurcharges.
        /// </summary>
        public decimal GetContractTotalSurcharges(int contractId)
        {
            const string sql = "SELECT dbo.ufn_CalculateContractTotalSurcharges(@ContractId);";
            var param = DatabaseConnectionFactory.CreateParam("@ContractId", SqlDbType.Int, contractId);
            var result = DatabaseConnectionFactory.ExecuteScalar(sql, CommandType.Text, param);

            return result != null && result != DBNull.Value ? Convert.ToDecimal(result) : 0.00m;
        }
    }
}
