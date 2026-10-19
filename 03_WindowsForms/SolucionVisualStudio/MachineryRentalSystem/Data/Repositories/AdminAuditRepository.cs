using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;

namespace MachineryRentalSystem.Data.Repositories
{
    /// <summary>
    /// Repositorio de acceso a datos para auditoría inmutable, trazabilidad de estados de maquinaria,
    /// administración de configuraciones del sistema y matriz de roles y permisos.
    /// </summary>
    public sealed class AdminAuditRepository
    {
        /// <summary>
        /// Obtiene los eventos de auditoría desde dbo.AuditLogs con filtros de tabla, operación y fecha.
        /// </summary>
        public DataTable GetAuditLogs(
            string? targetTable = null,
            string? operationType = null,
            DateTime? startDate = null,
            DateTime? endDate = null)
        {
            var sql = @"
                SELECT 
                    a.AuditLogId,
                    a.EventDateTime,
                    a.SqlLoginName,
                    a.EmployeeId,
                    e.EmployeeNumber,
                    e.FirstName + ' ' + e.LastName AS EmployeeFullName,
                    a.TargetTable,
                    a.OperationType,
                    a.AffectedRecordId,
                    a.OldValues,
                    a.NewValues,
                    a.HostName
                FROM dbo.AuditLogs a
                LEFT JOIN dbo.Employees e ON a.EmployeeId = e.EmployeeId
                WHERE 1 = 1 ";

            var parameters = new List<SqlParameter>();

            if (!string.IsNullOrWhiteSpace(targetTable) && !string.Equals(targetTable, "Todas", StringComparison.OrdinalIgnoreCase))
            {
                sql += " AND a.TargetTable = @TargetTable ";
                parameters.Add(DatabaseConnectionFactory.CreateParam("@TargetTable", SqlDbType.NVarChar, targetTable));
            }

            if (!string.IsNullOrWhiteSpace(operationType) && !string.Equals(operationType, "Todas", StringComparison.OrdinalIgnoreCase))
            {
                sql += " AND a.OperationType = @OperationType ";
                parameters.Add(DatabaseConnectionFactory.CreateParam("@OperationType", SqlDbType.VarChar, operationType));
            }

            if (startDate.HasValue)
            {
                sql += " AND CAST(a.EventDateTime AS DATE) >= @StartDate ";
                parameters.Add(DatabaseConnectionFactory.CreateParam("@StartDate", SqlDbType.Date, startDate.Value.Date));
            }

            if (endDate.HasValue)
            {
                sql += " AND CAST(a.EventDateTime AS DATE) <= @EndDate ";
                parameters.Add(DatabaseConnectionFactory.CreateParam("@EndDate", SqlDbType.Date, endDate.Value.Date));
            }

            sql += " ORDER BY a.AuditLogId DESC;";

            return DatabaseConnectionFactory.ExecuteDataTable(sql, CommandType.Text, parameters.ToArray());
        }

        /// <summary>
        /// Obtiene la trazabilidad de transiciones de estado de maquinaria desde dbo.UnitStatusHistory.
        /// </summary>
        public DataTable GetUnitStatusHistory(
            int? unitId = null,
            DateTime? startDate = null,
            DateTime? endDate = null)
        {
            var sql = @"
                SELECT 
                    h.StatusHistoryId,
                    h.UnitId,
                    u.UnitInternalCode,
                    u.SerialNumber,
                    h.PreviousStatusId,
                    ps.StatusCode AS PreviousStatusCode,
                    ps.StatusName AS PreviousStatusName,
                    h.NewStatusId,
                    ns.StatusCode AS NewStatusCode,
                    ns.StatusName AS NewStatusName,
                    h.ChangedByEmployeeId,
                    e.FirstName + ' ' + e.LastName AS ChangedByEmployeeFullName,
                    h.ChangedAt,
                    h.HourMeterSnapshot,
                    h.ChangeReason
                FROM dbo.UnitStatusHistory h
                INNER JOIN dbo.MachineryUnits u ON h.UnitId = u.UnitId
                INNER JOIN dbo.UnitStatuses ns ON h.NewStatusId = ns.UnitStatusId
                LEFT JOIN dbo.UnitStatuses ps ON h.PreviousStatusId = ps.UnitStatusId
                LEFT JOIN dbo.Employees e ON h.ChangedByEmployeeId = e.EmployeeId
                WHERE 1 = 1 ";

            var parameters = new List<SqlParameter>();

            if (unitId.HasValue && unitId.Value > 0)
            {
                sql += " AND h.UnitId = @UnitId ";
                parameters.Add(DatabaseConnectionFactory.CreateParam("@UnitId", SqlDbType.Int, unitId.Value));
            }

            if (startDate.HasValue)
            {
                sql += " AND CAST(h.ChangedAt AS DATE) >= @StartDate ";
                parameters.Add(DatabaseConnectionFactory.CreateParam("@StartDate", SqlDbType.Date, startDate.Value.Date));
            }

            if (endDate.HasValue)
            {
                sql += " AND CAST(h.ChangedAt AS DATE) <= @EndDate ";
                parameters.Add(DatabaseConnectionFactory.CreateParam("@EndDate", SqlDbType.Date, endDate.Value.Date));
            }

            sql += " ORDER BY h.StatusHistoryId DESC;";

            return DatabaseConnectionFactory.ExecuteDataTable(sql, CommandType.Text, parameters.ToArray());
        }

        /// <summary>
        /// Obtiene el catálogo de parámetros de configuración del sistema desde dbo.SystemConfigurations.
        /// </summary>
        public DataTable GetSystemConfigurations()
        {
            const string sql = @"
                SELECT 
                    sc.ConfigId,
                    sc.ConfigKey,
                    sc.ConfigValue,
                    sc.DataType,
                    sc.MetricUnit,
                    sc.Description,
                    sc.UpdatedByEmployeeId,
                    e.FirstName + ' ' + e.LastName AS UpdatedByEmployeeFullName,
                    sc.UpdatedAt
                FROM dbo.SystemConfigurations sc
                LEFT JOIN dbo.Employees e ON sc.UpdatedByEmployeeId = e.EmployeeId
                ORDER BY sc.ConfigId ASC;";

            return DatabaseConnectionFactory.ExecuteDataTable(sql, CommandType.Text);
        }

        /// <summary>
        /// Actualiza el valor de un parámetro de configuración del sistema y asienta la auditoría de cambio.
        /// </summary>
        public int UpdateSystemConfiguration(string configKey, string configValue, int updatedByEmployeeId)
        {
            const string sql = @"
                UPDATE dbo.SystemConfigurations
                SET ConfigValue = @ConfigValue,
                    UpdatedByEmployeeId = @EmployeeId,
                    UpdatedAt = SYSDATETIME()
                WHERE ConfigKey = @ConfigKey;";

            var pKey = DatabaseConnectionFactory.CreateParam("@ConfigKey", SqlDbType.VarChar, configKey);
            var pVal = DatabaseConnectionFactory.CreateParam("@ConfigValue", SqlDbType.NVarChar, configValue);
            var pEmp = DatabaseConnectionFactory.CreateParam("@EmployeeId", SqlDbType.Int, updatedByEmployeeId);

            return DatabaseConnectionFactory.ExecuteNonQuery(sql, CommandType.Text, pKey, pVal, pEmp);
        }

        /// <summary>
        /// Obtiene la asignación de roles de usuario por sucursal y capacidades de descuento.
        /// </summary>
        public DataTable GetDatabaseRoleMatrix()
        {
            const string sql = @"
                SELECT 
                    ur.UserRoleId,
                    ur.EmployeeId,
                    e.EmployeeNumber,
                    e.FirstName + ' ' + e.LastName AS EmployeeFullName,
                    e.LoginUsername,
                    ur.BranchId,
                    br.BranchCode,
                    br.BranchName,
                    ur.RoleName,
                    ur.CanApproveDiscounts,
                    ur.MaxAllowedDiscountPct,
                    ur.GrantedByEmployeeId,
                    g.FirstName + ' ' + g.LastName AS GrantedByFullName,
                    ur.AssignedAt,
                    ur.IsActive
                FROM dbo.UserRoles ur
                INNER JOIN dbo.Employees e ON ur.EmployeeId = e.EmployeeId
                INNER JOIN dbo.Branches br ON ur.BranchId = br.BranchId
                LEFT JOIN dbo.Employees g ON ur.GrantedByEmployeeId = g.EmployeeId
                ORDER BY ur.UserRoleId ASC;";

            return DatabaseConnectionFactory.ExecuteDataTable(sql, CommandType.Text);
        }
    }
}
