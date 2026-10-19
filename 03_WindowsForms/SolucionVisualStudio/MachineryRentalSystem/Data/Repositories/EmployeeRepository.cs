using System;
using System.Data;
using Microsoft.Data.SqlClient;
using MachineryRentalSystem.Models;

namespace MachineryRentalSystem.Data.Repositories
{
    /// <summary>
    /// Repositorio de empleados, jerarquías de supervisión y asignación de roles de seguridad por sucursal.
    /// Incluye manejo de seguridad a nivel de columna (DENY SELECT sobre MonthlySalary) para roles restringidos.
    /// </summary>
    public sealed class EmployeeRepository
    {
        public DataTable GetEmployees(int? branchId = null, string? roleFilter = null, string? searchText = null)
        {
            const string sqlWithSalary = @"
                SELECT 
                    e.EmployeeId,
                    e.EmployeeNumber,
                    e.FirstName,
                    e.LastName,
                    (e.FirstName + ' ' + e.LastName) AS FullName,
                    e.Email,
                    e.Phone,
                    e.JobTitle,
                    e.BranchId,
                    b.BranchName,
                    e.SupervisorId,
                    ISNULL(sup.FirstName + ' ' + sup.LastName, N'(Sin Supervisor)') AS SupervisorName,
                    e.HireDate,
                    e.MonthlySalary,
                    e.LoginUsername,
                    e.SqlRoleName,
                    e.IsActive,
                    e.CreatedAt
                FROM dbo.Employees e
                INNER JOIN dbo.Branches b ON e.BranchId = b.BranchId
                LEFT JOIN dbo.Employees sup ON e.SupervisorId = sup.EmployeeId
                WHERE (@BranchId IS NULL OR e.BranchId = @BranchId)
                  AND (@RoleFilter IS NULL OR e.SqlRoleName = @RoleFilter)
                  AND (@SearchText IS NULL 
                       OR e.EmployeeNumber LIKE @SearchText 
                       OR e.FirstName LIKE @SearchText 
                       OR e.LastName LIKE @SearchText 
                       OR e.Email LIKE @SearchText 
                       OR e.JobTitle LIKE @SearchText 
                       OR e.LoginUsername LIKE @SearchText)
                ORDER BY e.EmployeeId;";

            const string sqlWithoutSalary = @"
                SELECT 
                    e.EmployeeId,
                    e.EmployeeNumber,
                    e.FirstName,
                    e.LastName,
                    (e.FirstName + ' ' + e.LastName) AS FullName,
                    e.Email,
                    e.Phone,
                    e.JobTitle,
                    e.BranchId,
                    b.BranchName,
                    e.SupervisorId,
                    ISNULL(sup.FirstName + ' ' + sup.LastName, N'(Sin Supervisor)') AS SupervisorName,
                    e.HireDate,
                    CAST(NULL AS DECIMAL(18,2)) AS MonthlySalary,
                    e.LoginUsername,
                    e.SqlRoleName,
                    e.IsActive,
                    e.CreatedAt
                FROM dbo.Employees e
                INNER JOIN dbo.Branches b ON e.BranchId = b.BranchId
                LEFT JOIN dbo.Employees sup ON e.SupervisorId = sup.EmployeeId
                WHERE (@BranchId IS NULL OR e.BranchId = @BranchId)
                  AND (@RoleFilter IS NULL OR e.SqlRoleName = @RoleFilter)
                  AND (@SearchText IS NULL 
                       OR e.EmployeeNumber LIKE @SearchText 
                       OR e.FirstName LIKE @SearchText 
                       OR e.LastName LIKE @SearchText 
                       OR e.Email LIKE @SearchText 
                       OR e.JobTitle LIKE @SearchText 
                       OR e.LoginUsername LIKE @SearchText)
                ORDER BY e.EmployeeId;";

            var pBranch = branchId.HasValue && branchId.Value > 0 ? (object)branchId.Value : DBNull.Value;
            var pRole = string.IsNullOrWhiteSpace(roleFilter) ? (object)DBNull.Value : roleFilter.Trim();
            var pSearch = string.IsNullOrWhiteSpace(searchText) ? (object)DBNull.Value : "%" + searchText.Trim() + "%";

            try
            {
                return DatabaseConnectionFactory.ExecuteDataTable(
                    sqlWithSalary,
                    CommandType.Text,
                    DatabaseConnectionFactory.CreateParam("@BranchId", SqlDbType.Int, pBranch),
                    DatabaseConnectionFactory.CreateParam("@RoleFilter", SqlDbType.VarChar, pRole),
                    DatabaseConnectionFactory.CreateParam("@SearchText", SqlDbType.NVarChar, pSearch)
                );
            }
            catch (SqlException ex) when (ex.Number == 230) // Error 230: SELECT permission was denied on the column
            {
                // Fallback automático por permiso denegado en la columna MonthlySalary (Sección 3.3B)
                return DatabaseConnectionFactory.ExecuteDataTable(
                    sqlWithoutSalary,
                    CommandType.Text,
                    DatabaseConnectionFactory.CreateParam("@BranchId", SqlDbType.Int, pBranch),
                    DatabaseConnectionFactory.CreateParam("@RoleFilter", SqlDbType.VarChar, pRole),
                    DatabaseConnectionFactory.CreateParam("@SearchText", SqlDbType.NVarChar, pSearch)
                );
            }
        }

        public DataTable GetEmployeeUserRoles(int? employeeId = null)
        {
            const string sql = @"
                SELECT 
                    ur.UserRoleId,
                    ur.EmployeeId,
                    (e.FirstName + ' ' + e.LastName) AS EmployeeName,
                    ur.BranchId,
                    b.BranchName,
                    ur.RoleName,
                    ur.CanApproveDiscounts,
                    ur.MaxAllowedDiscountPct,
                    ur.GrantedByEmployeeId,
                    (g.FirstName + ' ' + g.LastName) AS GrantedByEmployeeName,
                    ur.AssignedAt,
                    ur.IsActive
                FROM dbo.UserRoles ur
                INNER JOIN dbo.Employees e ON ur.EmployeeId = e.EmployeeId
                INNER JOIN dbo.Branches b ON ur.BranchId = b.BranchId
                LEFT JOIN dbo.Employees g ON ur.GrantedByEmployeeId = g.EmployeeId
                WHERE (@EmployeeId IS NULL OR ur.EmployeeId = @EmployeeId)
                ORDER BY ur.UserRoleId;";

            var pEmp = employeeId.HasValue && employeeId.Value > 0 ? (object)employeeId.Value : DBNull.Value;

            return DatabaseConnectionFactory.ExecuteDataTable(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@EmployeeId", SqlDbType.Int, pEmp)
            );
        }

        public int SaveEmployee(EmployeeModel model)
        {
            if (model == null) throw new ArgumentNullException(nameof(model));

            if (model.MonthlySalary <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(model.MonthlySalary), "El salario mensual debe ser estrictamente positivo.");
            }

            var pSupervisor = (model.SupervisorId.HasValue && model.SupervisorId.Value > 0)
                ? (object)model.SupervisorId.Value
                : DBNull.Value;

            if (!model.EmployeeId.HasValue || model.EmployeeId.Value <= 0)
            {
                const string sqlInsert = @"
                    INSERT INTO dbo.Employees (
                        EmployeeNumber,
                        FirstName,
                        LastName,
                        Email,
                        Phone,
                        JobTitle,
                        BranchId,
                        SupervisorId,
                        HireDate,
                        MonthlySalary,
                        LoginUsername,
                        PasswordHash,
                        SqlRoleName,
                        IsActive,
                        CreatedAt
                    )
                    VALUES (
                        @EmployeeNumber,
                        @FirstName,
                        @LastName,
                        @Email,
                        @Phone,
                        @JobTitle,
                        @BranchId,
                        @SupervisorId,
                        @HireDate,
                        @MonthlySalary,
                        @LoginUsername,
                        @PasswordHash,
                        @SqlRoleName,
                        @IsActive,
                        SYSDATETIME()
                    );
                    SELECT CAST(SCOPE_IDENTITY() AS INT);";

                var result = DatabaseConnectionFactory.ExecuteScalar(
                    sqlInsert,
                    CommandType.Text,
                    DatabaseConnectionFactory.CreateParam("@EmployeeNumber", SqlDbType.VarChar, model.EmployeeNumber.Trim()),
                    DatabaseConnectionFactory.CreateParam("@FirstName", SqlDbType.NVarChar, model.FirstName.Trim()),
                    DatabaseConnectionFactory.CreateParam("@LastName", SqlDbType.NVarChar, model.LastName.Trim()),
                    DatabaseConnectionFactory.CreateParam("@Email", SqlDbType.VarChar, model.Email.Trim()),
                    DatabaseConnectionFactory.CreateParam("@Phone", SqlDbType.VarChar, model.Phone.Trim()),
                    DatabaseConnectionFactory.CreateParam("@JobTitle", SqlDbType.NVarChar, model.JobTitle.Trim()),
                    DatabaseConnectionFactory.CreateParam("@BranchId", SqlDbType.Int, model.BranchId),
                    DatabaseConnectionFactory.CreateParam("@SupervisorId", SqlDbType.Int, pSupervisor),
                    DatabaseConnectionFactory.CreateParam("@HireDate", SqlDbType.Date, model.HireDate),
                    DatabaseConnectionFactory.CreateParam("@MonthlySalary", SqlDbType.Decimal, model.MonthlySalary),
                    DatabaseConnectionFactory.CreateParam("@LoginUsername", SqlDbType.VarChar, model.LoginUsername.Trim()),
                    DatabaseConnectionFactory.CreateParam("@PasswordHash", SqlDbType.VarChar, string.IsNullOrWhiteSpace(model.PasswordHash) ? "HASH_DEFAULT_2026" : model.PasswordHash.Trim()),
                    DatabaseConnectionFactory.CreateParam("@SqlRoleName", SqlDbType.VarChar, model.SqlRoleName.Trim()),
                    DatabaseConnectionFactory.CreateParam("@IsActive", SqlDbType.Bit, model.IsActive)
                );

                int newId = Convert.ToInt32(result);
                model.EmployeeId = newId;
                return newId;
            }
            else
            {
                const string sqlUpdate = @"
                    UPDATE dbo.Employees
                    SET EmployeeNumber = @EmployeeNumber,
                        FirstName      = @FirstName,
                        LastName       = @LastName,
                        Email          = @Email,
                        Phone          = @Phone,
                        JobTitle       = @JobTitle,
                        BranchId       = @BranchId,
                        SupervisorId   = @SupervisorId,
                        HireDate       = @HireDate,
                        MonthlySalary  = @MonthlySalary,
                        LoginUsername  = @LoginUsername,
                        SqlRoleName    = @SqlRoleName,
                        IsActive       = @IsActive
                    WHERE EmployeeId = @EmployeeId;";

                DatabaseConnectionFactory.ExecuteNonQuery(
                    sqlUpdate,
                    CommandType.Text,
                    DatabaseConnectionFactory.CreateParam("@EmployeeId", SqlDbType.Int, model.EmployeeId.Value),
                    DatabaseConnectionFactory.CreateParam("@EmployeeNumber", SqlDbType.VarChar, model.EmployeeNumber.Trim()),
                    DatabaseConnectionFactory.CreateParam("@FirstName", SqlDbType.NVarChar, model.FirstName.Trim()),
                    DatabaseConnectionFactory.CreateParam("@LastName", SqlDbType.NVarChar, model.LastName.Trim()),
                    DatabaseConnectionFactory.CreateParam("@Email", SqlDbType.VarChar, model.Email.Trim()),
                    DatabaseConnectionFactory.CreateParam("@Phone", SqlDbType.VarChar, model.Phone.Trim()),
                    DatabaseConnectionFactory.CreateParam("@JobTitle", SqlDbType.NVarChar, model.JobTitle.Trim()),
                    DatabaseConnectionFactory.CreateParam("@BranchId", SqlDbType.Int, model.BranchId),
                    DatabaseConnectionFactory.CreateParam("@SupervisorId", SqlDbType.Int, pSupervisor),
                    DatabaseConnectionFactory.CreateParam("@HireDate", SqlDbType.Date, model.HireDate),
                    DatabaseConnectionFactory.CreateParam("@MonthlySalary", SqlDbType.Decimal, model.MonthlySalary),
                    DatabaseConnectionFactory.CreateParam("@LoginUsername", SqlDbType.VarChar, model.LoginUsername.Trim()),
                    DatabaseConnectionFactory.CreateParam("@SqlRoleName", SqlDbType.VarChar, model.SqlRoleName.Trim()),
                    DatabaseConnectionFactory.CreateParam("@IsActive", SqlDbType.Bit, model.IsActive)
                );

                return model.EmployeeId.Value;
            }
        }

        public int AssignUserRole(int employeeId, int branchId, string roleName, bool canApproveDiscounts, decimal maxAllowedDiscountPct, int grantedByEmployeeId, bool isActive = true)
        {
            const string sql = @"
                IF EXISTS (
                    SELECT 1 
                    FROM dbo.UserRoles 
                    WHERE EmployeeId = @EmployeeId 
                      AND BranchId = @BranchId 
                      AND RoleName = @RoleName
                )
                BEGIN
                    UPDATE dbo.UserRoles
                    SET CanApproveDiscounts   = @CanApproveDiscounts,
                        MaxAllowedDiscountPct = @MaxAllowedDiscountPct,
                        GrantedByEmployeeId   = @GrantedByEmployeeId,
                        IsActive              = @IsActive
                    WHERE EmployeeId = @EmployeeId 
                      AND BranchId = @BranchId 
                      AND RoleName = @RoleName;

                    SELECT UserRoleId 
                    FROM dbo.UserRoles 
                    WHERE EmployeeId = @EmployeeId 
                      AND BranchId = @BranchId 
                      AND RoleName = @RoleName;
                END
                ELSE
                BEGIN
                    INSERT INTO dbo.UserRoles (
                        EmployeeId,
                        BranchId,
                        RoleName,
                        CanApproveDiscounts,
                        MaxAllowedDiscountPct,
                        GrantedByEmployeeId,
                        AssignedAt,
                        IsActive
                    )
                    VALUES (
                        @EmployeeId,
                        @BranchId,
                        @RoleName,
                        @CanApproveDiscounts,
                        @MaxAllowedDiscountPct,
                        @GrantedByEmployeeId,
                        SYSDATETIME(),
                        @IsActive
                    );
                    SELECT CAST(SCOPE_IDENTITY() AS INT);
                END";

            var result = DatabaseConnectionFactory.ExecuteScalar(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@EmployeeId", SqlDbType.Int, employeeId),
                DatabaseConnectionFactory.CreateParam("@BranchId", SqlDbType.Int, branchId),
                DatabaseConnectionFactory.CreateParam("@RoleName", SqlDbType.VarChar, roleName.Trim()),
                DatabaseConnectionFactory.CreateParam("@CanApproveDiscounts", SqlDbType.Bit, canApproveDiscounts),
                DatabaseConnectionFactory.CreateParam("@MaxAllowedDiscountPct", SqlDbType.Decimal, maxAllowedDiscountPct),
                DatabaseConnectionFactory.CreateParam("@GrantedByEmployeeId", SqlDbType.Int, grantedByEmployeeId),
                DatabaseConnectionFactory.CreateParam("@IsActive", SqlDbType.Bit, isActive)
            );

            return Convert.ToInt32(result);
        }
    }
}
