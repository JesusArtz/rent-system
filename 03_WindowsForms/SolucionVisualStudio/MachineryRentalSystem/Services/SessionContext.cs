using System;

namespace MachineryRentalSystem.Services
{
    /// <summary>
    /// Contexto global de la sesión autenticada del usuario y su rol SQL activo en la sucursal.
    /// </summary>
    public static class SessionContext
    {
        public static int CurrentEmployeeId { get; set; } = 1;
        public static string CurrentEmployeeNumber { get; set; } = "EMP-001";
        public static string CurrentUsername { get; set; } = "admin.general";
        public static string CurrentFullName { get; set; } = "Administrador General";
        public static string CurrentJobTitle { get; set; } = "Director de Operaciones";
        public static string CurrentRoleName { get; set; } = "Role_Admin";
        public static int CurrentBranchId { get; set; } = 1;
        public static string CurrentBranchName { get; set; } = "Sucursal CDMX Vallejo";
        public static bool CanApproveDiscounts { get; set; } = true;
        public static decimal MaxAllowedDiscountPct { get; set; } = 30.00m;
        public static bool IsAuthenticated { get; set; } = false;
        public static DateTime LoginTimestamp { get; set; } = DateTime.Now;

        public static void StartSession(
            int employeeId,
            string employeeNumber,
            string username,
            string fullName,
            string jobTitle,
            string roleName,
            int branchId,
            string branchName,
            bool canApproveDiscounts,
            decimal maxAllowedDiscountPct)
        {
            CurrentEmployeeId = employeeId;
            CurrentEmployeeNumber = employeeNumber ?? "EMP-001";
            CurrentUsername = username ?? string.Empty;
            CurrentFullName = fullName ?? string.Empty;
            CurrentJobTitle = jobTitle ?? string.Empty;
            CurrentRoleName = string.IsNullOrWhiteSpace(roleName) ? "Role_Operator" : roleName;
            CurrentBranchId = branchId > 0 ? branchId : 1;
            CurrentBranchName = string.IsNullOrWhiteSpace(branchName) ? "Sucursal Principal" : branchName;
            CanApproveDiscounts = canApproveDiscounts;
            MaxAllowedDiscountPct = maxAllowedDiscountPct;
            IsAuthenticated = true;
            LoginTimestamp = DateTime.Now;
        }

        public static void ClearSession()
        {
            CurrentEmployeeId = 0;
            CurrentEmployeeNumber = string.Empty;
            CurrentUsername = string.Empty;
            CurrentFullName = string.Empty;
            CurrentJobTitle = string.Empty;
            CurrentRoleName = "Role_ReadOnly";
            CurrentBranchId = 1;
            CurrentBranchName = string.Empty;
            CanApproveDiscounts = false;
            MaxAllowedDiscountPct = 0m;
            IsAuthenticated = false;
        }
    }
}
