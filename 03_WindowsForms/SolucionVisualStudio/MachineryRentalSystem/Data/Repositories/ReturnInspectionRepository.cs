using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using MachineryRentalSystem.Models;

namespace MachineryRentalSystem.Data.Repositories
{
    /// <summary>
    /// Repositorio de acceso a datos para inspecciones de retorno de maquinaria,
    /// peritaje de daños y cobro de recargos.
    /// </summary>
    public sealed class ReturnInspectionRepository
    {
        /// <summary>
        /// Obtiene el historial de inspecciones con daños desde dbo.vw_ReturnInspectionsWithDamages.
        /// </summary>
        public DataTable GetReturnInspectionsWithDamages(
            int? branchId = null,
            DateTime? startDate = null,
            DateTime? endDate = null,
            string? searchText = null)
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
                WHERE 1 = 1 ";

            var parameters = new List<SqlParameter>();

            if (branchId.HasValue && branchId.Value > 0)
            {
                sql += " AND BranchId = @BranchId ";
                parameters.Add(DatabaseConnectionFactory.CreateParam("@BranchId", SqlDbType.Int, branchId.Value));
            }

            if (startDate.HasValue)
            {
                sql += " AND CAST(InspectionDate AS DATE) >= @StartDate ";
                parameters.Add(DatabaseConnectionFactory.CreateParam("@StartDate", SqlDbType.Date, startDate.Value.Date));
            }

            if (endDate.HasValue)
            {
                sql += " AND CAST(InspectionDate AS DATE) <= @EndDate ";
                parameters.Add(DatabaseConnectionFactory.CreateParam("@EndDate", SqlDbType.Date, endDate.Value.Date));
            }

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                sql += " AND (InspectionFolio LIKE @SearchText OR ContractFolio LIKE @SearchText OR LegalName LIKE @SearchText OR UnitInternalCode LIKE @SearchText) ";
                parameters.Add(DatabaseConnectionFactory.CreateParam("@SearchText", SqlDbType.NVarChar, "%" + searchText.Trim() + "%"));
            }

            sql += " ORDER BY InspectionId DESC;";

            return DatabaseConnectionFactory.ExecuteDataTable(sql, CommandType.Text, parameters.ToArray());
        }

        /// <summary>
        /// Procesa la devolución e inspección técnica de una unidad mediante dbo.usp_ReturnInspectionProcess.
        /// </summary>
        public int ProcessReturnInspection(ReturnInspectionRequest request)
        {
            var pFolio = DatabaseConnectionFactory.CreateParam("@InspectionFolio", SqlDbType.VarChar, request.InspectionFolio);
            var pContractId = DatabaseConnectionFactory.CreateParam("@ContractId", SqlDbType.Int, request.ContractId);
            var pUnitId = DatabaseConnectionFactory.CreateParam("@UnitId", SqlDbType.Int, request.UnitId);
            var pInspector = DatabaseConnectionFactory.CreateParam("@InspectorEmployeeId", SqlDbType.Int, request.InspectorEmployeeId);
            var pSeverity = DatabaseConnectionFactory.CreateParam("@SeverityLevelId", SqlDbType.Int, request.SeverityLevelId);
            var pHourMeter = DatabaseConnectionFactory.CreateParam("@ReturnedHourMeter", SqlDbType.Decimal, request.ReturnedHourMeter);
            var pFuel = DatabaseConnectionFactory.CreateParam("@ReturnedFuelLiters", SqlDbType.Decimal, request.ReturnedFuelLiters);
            var pOdometer = DatabaseConnectionFactory.CreateParam("@ReturnedOdometerKm", SqlDbType.Decimal, request.ReturnedOdometerKm);
            var pDamage = DatabaseConnectionFactory.CreateParam("@DamageDescription", SqlDbType.NVarChar, (object?)request.DamageDescription ?? DBNull.Value);
            var pRepairCost = DatabaseConnectionFactory.CreateParam("@EstimatedRepairCost", SqlDbType.Decimal, request.EstimatedRepairCost);
            var pSendMaint = DatabaseConnectionFactory.CreateParam("@SendToMaintenance", SqlDbType.Bit, request.SendToMaintenance);
            var pComments = DatabaseConnectionFactory.CreateParam("@InspectorComments", SqlDbType.NVarChar, (object?)request.InspectorComments ?? DBNull.Value);
            var pOut = new SqlParameter("@NewInspectionId", SqlDbType.Int) { Direction = ParameterDirection.Output };

            var table = DatabaseConnectionFactory.ExecuteDataTable(
                "dbo.usp_ReturnInspectionProcess",
                CommandType.StoredProcedure,
                pFolio,
                pContractId,
                pUnitId,
                pInspector,
                pSeverity,
                pHourMeter,
                pFuel,
                pOdometer,
                pDamage,
                pRepairCost,
                pSendMaint,
                pComments,
                pOut);

            if (pOut.Value != null && pOut.Value != DBNull.Value)
            {
                return Convert.ToInt32(pOut.Value);
            }

            if (table.Rows.Count > 0 && table.Columns.Contains("InspectionId"))
            {
                return Convert.ToInt32(table.Rows[0]["InspectionId"]);
            }

            return 0;
        }
    }
}
