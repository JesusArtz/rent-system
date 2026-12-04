using System;
using System.Windows.Forms;

namespace MachineryRentalSystem.Services
{
    /// <summary>
    /// Servicio de control de acceso basado en los 4 perfiles de SQL Server:
    /// Role_Admin, Role_Supervisor, Role_Operator, Role_ReadOnly.
    /// </summary>
    public static class PermissionGuardService
    {
        public static bool IsAdmin() =>
            string.Equals(SessionContext.CurrentRoleName, "Role_Admin", StringComparison.OrdinalIgnoreCase);

        public static bool IsSupervisor() =>
            string.Equals(SessionContext.CurrentRoleName, "Role_Supervisor", StringComparison.OrdinalIgnoreCase);

        public static bool IsOperator() =>
            string.Equals(SessionContext.CurrentRoleName, "Role_Operator", StringComparison.OrdinalIgnoreCase);

        public static bool IsReadOnly() =>
            string.Equals(SessionContext.CurrentRoleName, "Role_ReadOnly", StringComparison.OrdinalIgnoreCase);

        public static bool CanManageCatalogs() => IsAdmin() || IsSupervisor();

        public static bool CanDeleteCatalogRecords() => IsAdmin();

        public static bool CanManageMasterEntities() => IsAdmin() || IsSupervisor() || IsOperator();

        public static bool CanCreateContracts() => IsAdmin() || IsSupervisor() || IsOperator();

        public static bool CanProcessInspections() => IsAdmin() || IsSupervisor() || IsOperator();

        public static bool CanManageMaintenanceAndPurchases() => IsAdmin() || IsSupervisor() || IsOperator();

        public static bool CanCancelContracts() => IsAdmin() || IsSupervisor();

        public static bool CanApproveAdjustments() => IsAdmin() || IsSupervisor();

        public static bool CanViewAuditLogs() => IsAdmin() || IsSupervisor() || IsReadOnly();

        public static bool CanManageSystemConfig() => IsAdmin();

        public static string GetRoleDisplayName(string? roleName = null)
        {
            var r = roleName ?? SessionContext.CurrentRoleName;
            return r switch
            {
                "Role_Admin" => "Administrador General",
                "Role_Supervisor" => "Supervisor de Sucursal",
                "Role_Operator" => "Operador de Mostrador y Patio",
                "Role_ReadOnly" => "Auditor (Sólo Lectura)",
                _ => r
            };
        }

        public static string GetRoleShortLabel(string? roleName = null)
        {
            var r = roleName ?? SessionContext.CurrentRoleName;
            return r switch
            {
                "Role_Admin" => "Administrador",
                "Role_Supervisor" => "Supervisor",
                "Role_Operator" => "Operador",
                "Role_ReadOnly" => "Sólo Lectura",
                _ => r
            };
        }

        public static void ApplyCrudPermissions(Button? btnSave, Button? btnDelete, bool allowOperatorWrite = false)
        {
            bool canWrite = allowOperatorWrite
                ? (IsAdmin() || IsSupervisor() || IsOperator())
                : (IsAdmin() || IsSupervisor());

            if (btnSave != null)
                btnSave.Enabled = canWrite;

            if (btnDelete != null)
                btnDelete.Enabled = IsAdmin();
        }
    }
}
