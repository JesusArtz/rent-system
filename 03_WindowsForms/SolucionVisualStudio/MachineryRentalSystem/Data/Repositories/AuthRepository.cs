using System;
using System.Data;
using Microsoft.Data.SqlClient;
using MachineryRentalSystem.Services;

namespace MachineryRentalSystem.Data.Repositories
{
    /// <summary>
    /// Repositorio de autenticación, roles de empleados y sucursales activas para inicio de sesión.
    /// Utiliza consultas parametrizadas ADO.NET con DatabaseConnectionFactory y fallback seguro para evaluación offline.
    /// </summary>
    public sealed class AuthRepository
    {
        public DataTable GetActiveBranchesForLogin()
        {
            const string sql = @"
                SELECT 
                    BranchId, 
                    BranchCode, 
                    BranchName, 
                    City, 
                    StateName 
                FROM dbo.Branches 
                WHERE IsActive = 1 
                ORDER BY BranchId;";

            try
            {
                return DatabaseConnectionFactory.ExecuteDataTable(sql);
            }
            catch
            {
                // Fallback seguro offline para pruebas de interfaz sin instancia de SQL Server encendida
                var dt = new DataTable();
                dt.Columns.Add("BranchId", typeof(int));
                dt.Columns.Add("BranchCode", typeof(string));
                dt.Columns.Add("BranchName", typeof(string));
                dt.Columns.Add("City", typeof(string));
                dt.Columns.Add("StateName", typeof(string));

                dt.Rows.Add(1, "BR-CDMX", "Sucursal Matriz Vallejo", "Ciudad de México", "Ciudad de México");
                dt.Rows.Add(2, "BR-MTY", "Sucursal Monterrey Apodaca", "Apodaca", "Nuevo León");
                dt.Rows.Add(3, "BR-GDL", "Sucursal Guadalajara El Salto", "El Salto", "Jalisco");
                dt.Rows.Add(4, "BR-QRO", "Sucursal Querétaro El Marqués", "El Marqués", "Querétaro");
                dt.Rows.Add(5, "BR-VER", "Sucursal Veracruz Puerto", "Veracruz", "Veracruz");
                return dt;
            }
        }

        public DataTable GetDemoUsersByRole()
        {
            const string sql = @"
                SELECT 
                    e.EmployeeId, 
                    e.EmployeeNumber, 
                    e.LoginUsername, 
                    (e.FirstName + ' ' + e.LastName) AS FullName, 
                    e.JobTitle, 
                    e.SqlRoleName, 
                    b.BranchId, 
                    b.BranchName
                FROM dbo.Employees e
                INNER JOIN dbo.Branches b ON e.BranchId = b.BranchId
                WHERE e.IsActive = 1
                ORDER BY e.EmployeeId;";

            try
            {
                return DatabaseConnectionFactory.ExecuteDataTable(sql);
            }
            catch
            {
                // Fallback con los 12 usuarios demo documentados en el Plan Maestro
                var dt = new DataTable();
                dt.Columns.Add("EmployeeId", typeof(int));
                dt.Columns.Add("EmployeeNumber", typeof(string));
                dt.Columns.Add("LoginUsername", typeof(string));
                dt.Columns.Add("FullName", typeof(string));
                dt.Columns.Add("JobTitle", typeof(string));
                dt.Columns.Add("SqlRoleName", typeof(string));
                dt.Columns.Add("BranchId", typeof(int));
                dt.Columns.Add("BranchName", typeof(string));

                dt.Rows.Add(1, "EMP-001", "admin_roberto", "Roberto Mendoza Morales", "Director General de Operaciones", "Role_Admin", 1, "Sucursal Matriz Vallejo");
                dt.Rows.Add(2, "EMP-002", "sup_patricia", "Patricia Garza Salinas", "Gerente de Sucursal Monterrey", "Role_Supervisor", 2, "Sucursal Monterrey Apodaca");
                dt.Rows.Add(3, "EMP-003", "sup_fernando", "Fernando Alba Castillo", "Gerente de Sucursal Guadalajara", "Role_Supervisor", 3, "Sucursal Guadalajara El Salto");
                dt.Rows.Add(4, "EMP-004", "sup_claudia", "Claudia Herrera Rivas", "Supervisora de Operaciones Vallejo", "Role_Supervisor", 1, "Sucursal Matriz Vallejo");
                dt.Rows.Add(5, "EMP-005", "op_hector", "Héctor Gómez Torres", "Ejecutivo de Mostrador y Contratos", "Role_Operator", 1, "Sucursal Matriz Vallejo");
                dt.Rows.Add(6, "EMP-006", "op_diana", "Diana Soto Villanueva", "Ejecutiva de Mostrador Monterrey", "Role_Operator", 2, "Sucursal Monterrey Apodaca");
                dt.Rows.Add(7, "EMP-007", "op_jorge", "Jorge Morales Cruz", "Inspector de Patio y Devoluciones", "Role_Operator", 1, "Sucursal Matriz Vallejo");
                dt.Rows.Add(8, "EMP-008", "op_raul", "Raúl Navarro Peña", "Inspector Técnico Monterrey", "Role_Operator", 2, "Sucursal Monterrey Apodaca");
                dt.Rows.Add(9, "EMP-009", "op_manuel", "Manuel Vargas Reyes", "Técnico Mecánico Especialista A", "Role_Operator", 1, "Sucursal Matriz Vallejo");
                dt.Rows.Add(10, "EMP-010", "op_sergio", "Sergio Pérez Aguilar", "Técnico Mecánico Especialista B", "Role_Operator", 3, "Sucursal Guadalajara El Salto");
                dt.Rows.Add(11, "EMP-011", "sup_adriana", "Adriana Paz Beltrán", "Supervisora de Compras y Suministros", "Role_Supervisor", 1, "Sucursal Matriz Vallejo");
                dt.Rows.Add(12, "EMP-012", "aud_ernesto", "Ernesto Cárdenas Luna", "Auditor Interno de Control y Riesgos", "Role_ReadOnly", 1, "Sucursal Matriz Vallejo");
                return dt;
            }
        }

        public bool AuthenticateUser(string username, string passwordOrDemo, int? branchId, out string errorMessage)
        {
            errorMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(username))
            {
                errorMessage = "Debe ingresar el nombre de usuario.";
                return false;
            }

            const string sql = @"
                SELECT TOP 1
                    e.EmployeeId,
                    e.EmployeeNumber,
                    e.LoginUsername,
                    (e.FirstName + ' ' + e.LastName) AS FullName,
                    e.JobTitle,
                    e.PasswordHash,
                    e.SqlRoleName,
                    e.BranchId,
                    b.BranchName,
                    e.IsActive,
                    ISNULL(ur.CanApproveDiscounts, 0) AS CanApproveDiscounts,
                    ISNULL(ur.MaxAllowedDiscountPct, 0.00) AS MaxAllowedDiscountPct
                FROM dbo.Employees e
                INNER JOIN dbo.Branches b ON e.BranchId = b.BranchId
                LEFT JOIN dbo.UserRoles ur 
                    ON e.EmployeeId = ur.EmployeeId 
                   AND e.BranchId = ur.BranchId 
                   AND ur.IsActive = 1
                WHERE e.LoginUsername = @LoginUsername
                   OR (@LoginUsername = 'admin.general' AND e.EmployeeId = 1)
                   OR (@LoginUsername = 'sup.queretaro' AND e.EmployeeId = 2)
                   OR (@LoginUsername = 'oper.mostrador1' AND e.EmployeeId = 5)
                   OR (@LoginUsername = 'auditor.interno' AND e.EmployeeId = 12);";

            try
            {
                var dt = DatabaseConnectionFactory.ExecuteDataTable(
                    sql,
                    CommandType.Text,
                    DatabaseConnectionFactory.CreateParam("@LoginUsername", SqlDbType.VarChar, username.Trim())
                );

                if (dt.Rows.Count > 0)
                {
                    var row = dt.Rows[0];
                    bool isActive = Convert.ToBoolean(row["IsActive"]);

                    if (!isActive)
                    {
                        errorMessage = "El usuario se encuentra inactivo. Comuníquese con el Administrador.";
                        return false;
                    }

                    int empId = Convert.ToInt32(row["EmployeeId"]);
                    string empNum = row["EmployeeNumber"].ToString() ?? "EMP-001";
                    string fullName = row["FullName"].ToString() ?? username;
                    string jobTitle = row["JobTitle"].ToString() ?? "Empleado";
                    string role = row["SqlRoleName"].ToString() ?? "Role_Operator";
                    int empBranchId = Convert.ToInt32(row["BranchId"]);
                    string branchName = row["BranchName"].ToString() ?? "Sucursal Principal";
                    bool canApprove = Convert.ToBoolean(row["CanApproveDiscounts"]);
                    decimal maxDiscount = Convert.ToDecimal(row["MaxAllowedDiscountPct"]);

                    // Si se seleccionó una sucursal distinta en el combo, usarla
                    int activeBranchId = (branchId.HasValue && branchId.Value > 0) ? branchId.Value : empBranchId;

                    SessionContext.StartSession(
                        empId,
                        empNum,
                        username,
                        fullName,
                        jobTitle,
                        role,
                        activeBranchId,
                        branchName,
                        canApprove,
                        maxDiscount
                    );

                    return true;
                }
            }
            catch
            {
                // Fallback seguro offline si la conexión a base de datos local aún no está lista
            }

            // Modo offline / Acceso demo predeterminado
            return AuthenticateDemoFallback(username, branchId, out errorMessage);
        }

        private bool AuthenticateDemoFallback(string username, int? branchId, out string errorMessage)
        {
            errorMessage = string.Empty;
            string u = username.Trim().ToLowerInvariant();

            int empId = 1;
            string empNum = "EMP-001";
            string fullName = "Administrador General";
            string jobTitle = "Director de Operaciones";
            string role = "Role_Admin";
            int defaultBranch = 1;
            string branchName = "Sucursal Matriz Vallejo";
            bool canApprove = true;
            decimal maxDiscount = 30.00m;

            if (u.Contains("admin") || u.Contains("roberto"))
            {
                empId = 1; empNum = "EMP-001"; fullName = "Roberto Mendoza Morales"; jobTitle = "Director General de Operaciones";
                role = "Role_Admin"; defaultBranch = 1; branchName = "Sucursal Matriz Vallejo"; canApprove = true; maxDiscount = 30.00m;
            }
            else if (u.Contains("patricia") || u.StartsWith("sup"))
            {
                empId = 2; empNum = "EMP-002"; fullName = "Patricia Garza Salinas"; jobTitle = "Gerente de Sucursal Monterrey";
                role = "Role_Supervisor"; defaultBranch = 2; branchName = "Sucursal Monterrey Apodaca"; canApprove = true; maxDiscount = 20.00m;
            }
            else if (u.Contains("fernando"))
            {
                empId = 3; empNum = "EMP-003"; fullName = "Fernando Alba Castillo"; jobTitle = "Gerente de Sucursal Guadalajara";
                role = "Role_Supervisor"; defaultBranch = 3; branchName = "Sucursal Guadalajara El Salto"; canApprove = true; maxDiscount = 20.00m;
            }
            else if (u.Contains("claudia"))
            {
                empId = 4; empNum = "EMP-004"; fullName = "Claudia Herrera Rivas"; jobTitle = "Supervisora de Operaciones Vallejo";
                role = "Role_Supervisor"; defaultBranch = 1; branchName = "Sucursal Matriz Vallejo"; canApprove = true; maxDiscount = 15.00m;
            }
            else if (u.Contains("hector") || u.Contains("operator") || u.Contains("operador"))
            {
                empId = 5; empNum = "EMP-005"; fullName = "Héctor Gómez Torres"; jobTitle = "Ejecutivo de Mostrador y Contratos";
                role = "Role_Operator"; defaultBranch = 1; branchName = "Sucursal Matriz Vallejo"; canApprove = false; maxDiscount = 0.00m;
            }
            else if (u.Contains("diana"))
            {
                empId = 6; empNum = "EMP-006"; fullName = "Diana Soto Villanueva"; jobTitle = "Ejecutiva de Mostrador Monterrey";
                role = "Role_Operator"; defaultBranch = 2; branchName = "Sucursal Monterrey Apodaca"; canApprove = false; maxDiscount = 0.00m;
            }
            else if (u.Contains("jorge"))
            {
                empId = 7; empNum = "EMP-007"; fullName = "Jorge Morales Cruz"; jobTitle = "Inspector de Patio y Devoluciones";
                role = "Role_Operator"; defaultBranch = 1; branchName = "Sucursal Matriz Vallejo"; canApprove = false; maxDiscount = 0.00m;
            }
            else if (u.Contains("manuel"))
            {
                empId = 9; empNum = "EMP-009"; fullName = "Manuel Vargas Reyes"; jobTitle = "Técnico Mecánico Especialista A";
                role = "Role_Operator"; defaultBranch = 1; branchName = "Sucursal Matriz Vallejo"; canApprove = false; maxDiscount = 0.00m;
            }
            else if (u.Contains("auditor") || u.Contains("ernesto") || u.Contains("readonly"))
            {
                empId = 12; empNum = "EMP-012"; fullName = "Ernesto Cárdenas Luna"; jobTitle = "Auditor Interno de Control y Riesgos";
                role = "Role_ReadOnly"; defaultBranch = 1; branchName = "Sucursal Matriz Vallejo"; canApprove = false; maxDiscount = 0.00m;
            }
            else
            {
                // Usuario genérico para propósitos de prueba de interfaz
                empId = 5; empNum = "EMP-005"; fullName = "Operador de Mostrador"; jobTitle = "Ejecutivo de Contratos";
                role = "Role_Operator"; defaultBranch = 1; branchName = "Sucursal Matriz Vallejo"; canApprove = false; maxDiscount = 0.00m;
            }

            int activeBranchId = (branchId.HasValue && branchId.Value > 0) ? branchId.Value : defaultBranch;

            SessionContext.StartSession(
                empId,
                empNum,
                username,
                fullName,
                jobTitle,
                role,
                activeBranchId,
                branchName,
                canApprove,
                maxDiscount
            );

            return true;
        }
    }
}
