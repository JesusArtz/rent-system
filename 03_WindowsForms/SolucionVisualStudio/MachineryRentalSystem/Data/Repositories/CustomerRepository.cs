using System;
using System.Data;
using Microsoft.Data.SqlClient;
using MachineryRentalSystem.Models;

namespace MachineryRentalSystem.Data.Repositories
{
    /// <summary>
    /// Repositorio de gestión de clientes, límites de crédito, clasificación por nivel (tier),
    /// historial de contratos y validación transaccional mediante dbo.usp_CustomerUpsert y funciones escalares.
    /// </summary>
    public sealed class CustomerRepository
    {
        public DataTable GetCustomersCreditSummary(string? searchText = null, bool? onlyActive = null)
        {
            const string sql = @"
                SELECT 
                    c.CustomerId,
                    c.CustomerCode,
                    c.CustomerType,
                    c.LegalName,
                    c.TaxId,
                    c.ContactName,
                    c.Email,
                    c.Phone,
                    c.AddressLine,
                    c.CreditLimit,
                    c.DiscountPercentage,
                    c.PreferredPaymentMethodId,
                    pm.MethodName AS PreferredPaymentMethodName,
                    c.RegisteredBranchId,
                    b.BranchName AS RegisteredBranchName,
                    c.HasInsurancePolicyVerified,
                    c.IsActive,
                    c.CreatedAt,
                    ISNULL(v.ActiveContractsCount, 0) AS ActiveContractsCount,
                    ISNULL(v.CommittedBalance, 0.00) AS CommittedBalance,
                    ISNULL(v.AvailableCredit, dbo.ufn_CalculateCustomerAvailableCredit(c.CustomerId)) AS AvailableCredit,
                    ISNULL(v.CustomerTier, dbo.ufn_GetCustomerTierClassification(c.CustomerId)) AS CustomerTier
                FROM dbo.Customers c
                LEFT JOIN dbo.vw_CustomerCreditAndBalanceStatus v ON c.CustomerId = v.CustomerId
                INNER JOIN dbo.Branches b ON c.RegisteredBranchId = b.BranchId
                INNER JOIN dbo.PaymentMethods pm ON c.PreferredPaymentMethodId = pm.PaymentMethodId
                WHERE (@OnlyActive IS NULL OR c.IsActive = @OnlyActive)
                  AND (@SearchText IS NULL 
                       OR c.CustomerCode LIKE @SearchText 
                       OR c.LegalName LIKE @SearchText 
                       OR c.TaxId LIKE @SearchText 
                       OR c.ContactName LIKE @SearchText 
                       OR c.Email LIKE @SearchText)
                ORDER BY c.CustomerId;";

            var pSearch = string.IsNullOrWhiteSpace(searchText) ? (object)DBNull.Value : "%" + searchText.Trim() + "%";
            var pActive = onlyActive.HasValue ? (object)onlyActive.Value : DBNull.Value;

            return DatabaseConnectionFactory.ExecuteDataTable(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@OnlyActive", SqlDbType.Bit, pActive),
                DatabaseConnectionFactory.CreateParam("@SearchText", SqlDbType.NVarChar, pSearch)
            );
        }

        public DataTable GetCustomerContractsHistory(int customerId)
        {
            const string sql = @"
                SELECT 
                    ContractId,
                    ContractFolio,
                    CustomerId,
                    CustomerName,
                    TaxId,
                    BranchId,
                    BranchName,
                    EmployeeId,
                    ExecutiveName,
                    PaymentMethodId,
                    MethodName,
                    PaymentMethodName,
                    ContractDate,
                    ScheduledStartDate,
                    ScheduledEndDate,
                    ActualClosedDate,
                    ContractStatus,
                    DeliveryDistanceKm,
                    TransportFee,
                    DepositAmount,
                    SubtotalAmount,
                    DiscountAmount,
                    TaxAmount,
                    TotalAmount,
                    TotalUnitsCount,
                    TotalUnitsDispatched,
                    TotalSurchargesAmount
                FROM dbo.vw_RentalContractsFullSummary
                WHERE CustomerId = @CustomerId
                ORDER BY ContractId DESC;";

            return DatabaseConnectionFactory.ExecuteDataTable(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@CustomerId", SqlDbType.Int, customerId)
            );
        }

        public decimal GetCustomerAvailableCredit(int customerId)
        {
            const string sql = "SELECT dbo.ufn_CalculateCustomerAvailableCredit(@CustomerId);";

            var result = DatabaseConnectionFactory.ExecuteScalar(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@CustomerId", SqlDbType.Int, customerId)
            );

            return result != null && result != DBNull.Value ? Convert.ToDecimal(result) : 0.00m;
        }

        public string GetCustomerTier(int customerId)
        {
            const string sql = "SELECT dbo.ufn_GetCustomerTierClassification(@CustomerId);";

            var result = DatabaseConnectionFactory.ExecuteScalar(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@CustomerId", SqlDbType.Int, customerId)
            );

            return result?.ToString() ?? "Cliente Estándar";
        }

        public int UpsertCustomer(CustomerModel model)
        {
            if (model == null) throw new ArgumentNullException(nameof(model));

            var pCustomerId = (model.CustomerId.HasValue && model.CustomerId.Value > 0)
                ? (object)model.CustomerId.Value
                : DBNull.Value;

            var result = DatabaseConnectionFactory.ExecuteScalar(
                "dbo.usp_CustomerUpsert",
                CommandType.StoredProcedure,
                DatabaseConnectionFactory.CreateParam("@CustomerId", SqlDbType.Int, pCustomerId),
                DatabaseConnectionFactory.CreateParam("@CustomerCode", SqlDbType.VarChar, model.CustomerCode.Trim()),
                DatabaseConnectionFactory.CreateParam("@CustomerType", SqlDbType.VarChar, model.CustomerType.Trim()),
                DatabaseConnectionFactory.CreateParam("@LegalName", SqlDbType.NVarChar, model.LegalName.Trim()),
                DatabaseConnectionFactory.CreateParam("@TaxId", SqlDbType.VarChar, model.TaxId.Trim().ToUpperInvariant()),
                DatabaseConnectionFactory.CreateParam("@ContactName", SqlDbType.NVarChar, model.ContactName.Trim()),
                DatabaseConnectionFactory.CreateParam("@Email", SqlDbType.VarChar, model.Email.Trim()),
                DatabaseConnectionFactory.CreateParam("@Phone", SqlDbType.VarChar, model.Phone.Trim()),
                DatabaseConnectionFactory.CreateParam("@AddressLine", SqlDbType.NVarChar, model.AddressLine.Trim()),
                DatabaseConnectionFactory.CreateParam("@CreditLimit", SqlDbType.Decimal, model.CreditLimit),
                DatabaseConnectionFactory.CreateParam("@DiscountPercentage", SqlDbType.Decimal, model.DiscountPercentage),
                DatabaseConnectionFactory.CreateParam("@PreferredPaymentMethodId", SqlDbType.Int, model.PreferredPaymentMethodId),
                DatabaseConnectionFactory.CreateParam("@RegisteredBranchId", SqlDbType.Int, model.RegisteredBranchId),
                DatabaseConnectionFactory.CreateParam("@HasInsurancePolicyVerified", SqlDbType.Bit, model.HasInsurancePolicyVerified),
                DatabaseConnectionFactory.CreateParam("@IsActive", SqlDbType.Bit, model.IsActive)
            );

            int savedId = Convert.ToInt32(result);
            model.CustomerId = savedId;
            return savedId;
        }

        public int DeactivateCustomer(int customerId)
        {
            const string sql = "UPDATE dbo.Customers SET IsActive = 0 WHERE CustomerId = @CustomerId;";

            return DatabaseConnectionFactory.ExecuteNonQuery(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@CustomerId", SqlDbType.Int, customerId)
            );
        }
    }
}
