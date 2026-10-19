using System;
using System.Data;
using Microsoft.Data.SqlClient;
using MachineryRentalSystem.Models;

namespace MachineryRentalSystem.Data.Repositories
{
    /// <summary>
    /// Repositorio de proveedores y talleres mecánicos externos de refacciones y servicios.
    /// Implementa validación estricta de RatingScore (entre 1.00 y 5.00) y consultas parametrizadas.
    /// </summary>
    public sealed class SupplierRepository
    {
        public DataTable GetSuppliers(string? searchText = null, bool? onlyActive = null)
        {
            const string sql = @"
                SELECT 
                    s.SupplierId,
                    s.SupplierCode,
                    s.CompanyName,
                    s.TaxId,
                    s.ContactName,
                    s.Email,
                    s.Phone,
                    s.AddressLine,
                    s.PaymentMethodId,
                    pm.MethodName AS PaymentMethodName,
                    s.LeadTimeDays,
                    s.RatingScore,
                    s.IsActive,
                    s.CreatedAt
                FROM dbo.Suppliers s
                INNER JOIN dbo.PaymentMethods pm ON s.PaymentMethodId = pm.PaymentMethodId
                WHERE (@OnlyActive IS NULL OR s.IsActive = @OnlyActive)
                  AND (@SearchText IS NULL 
                       OR s.SupplierCode LIKE @SearchText 
                       OR s.CompanyName LIKE @SearchText 
                       OR s.TaxId LIKE @SearchText 
                       OR s.ContactName LIKE @SearchText 
                       OR s.Email LIKE @SearchText)
                ORDER BY s.SupplierId;";

            var pSearch = string.IsNullOrWhiteSpace(searchText) ? (object)DBNull.Value : "%" + searchText.Trim() + "%";
            var pActive = onlyActive.HasValue ? (object)onlyActive.Value : DBNull.Value;

            return DatabaseConnectionFactory.ExecuteDataTable(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@OnlyActive", SqlDbType.Bit, pActive),
                DatabaseConnectionFactory.CreateParam("@SearchText", SqlDbType.NVarChar, pSearch)
            );
        }

        public int SaveSupplier(SupplierModel model)
        {
            if (model == null) throw new ArgumentNullException(nameof(model));

            // Validación de regla de negocio y restricción CK_Suppliers_RatingScore_Range (1.00 a 5.00)
            if (model.RatingScore < 1.00m || model.RatingScore > 5.00m)
            {
                throw new ArgumentOutOfRangeException(nameof(model.RatingScore), "La calificación del proveedor debe estar entre 1.00 y 5.00 estrellas.");
            }

            if (model.LeadTimeDays < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(model.LeadTimeDays), "El tiempo de entrega en días debe ser no-negativo.");
            }

            if (!model.SupplierId.HasValue || model.SupplierId.Value <= 0)
            {
                const string sqlInsert = @"
                    INSERT INTO dbo.Suppliers (
                        SupplierCode,
                        CompanyName,
                        TaxId,
                        ContactName,
                        Email,
                        Phone,
                        AddressLine,
                        PaymentMethodId,
                        LeadTimeDays,
                        RatingScore,
                        IsActive,
                        CreatedAt
                    )
                    VALUES (
                        @SupplierCode,
                        @CompanyName,
                        @TaxId,
                        @ContactName,
                        @Email,
                        @Phone,
                        @AddressLine,
                        @PaymentMethodId,
                        @LeadTimeDays,
                        @RatingScore,
                        @IsActive,
                        SYSDATETIME()
                    );
                    SELECT CAST(SCOPE_IDENTITY() AS INT);";

                var result = DatabaseConnectionFactory.ExecuteScalar(
                    sqlInsert,
                    CommandType.Text,
                    DatabaseConnectionFactory.CreateParam("@SupplierCode", SqlDbType.VarChar, model.SupplierCode.Trim()),
                    DatabaseConnectionFactory.CreateParam("@CompanyName", SqlDbType.NVarChar, model.CompanyName.Trim()),
                    DatabaseConnectionFactory.CreateParam("@TaxId", SqlDbType.VarChar, model.TaxId.Trim().ToUpperInvariant()),
                    DatabaseConnectionFactory.CreateParam("@ContactName", SqlDbType.NVarChar, model.ContactName.Trim()),
                    DatabaseConnectionFactory.CreateParam("@Email", SqlDbType.VarChar, model.Email.Trim()),
                    DatabaseConnectionFactory.CreateParam("@Phone", SqlDbType.VarChar, model.Phone.Trim()),
                    DatabaseConnectionFactory.CreateParam("@AddressLine", SqlDbType.NVarChar, model.AddressLine.Trim()),
                    DatabaseConnectionFactory.CreateParam("@PaymentMethodId", SqlDbType.Int, model.PaymentMethodId),
                    DatabaseConnectionFactory.CreateParam("@LeadTimeDays", SqlDbType.Int, model.LeadTimeDays),
                    DatabaseConnectionFactory.CreateParam("@RatingScore", SqlDbType.Decimal, model.RatingScore),
                    DatabaseConnectionFactory.CreateParam("@IsActive", SqlDbType.Bit, model.IsActive)
                );

                int newId = Convert.ToInt32(result);
                model.SupplierId = newId;
                return newId;
            }
            else
            {
                const string sqlUpdate = @"
                    UPDATE dbo.Suppliers
                    SET SupplierCode    = @SupplierCode,
                        CompanyName     = @CompanyName,
                        TaxId           = @TaxId,
                        ContactName     = @ContactName,
                        Email           = @Email,
                        Phone           = @Phone,
                        AddressLine     = @AddressLine,
                        PaymentMethodId = @PaymentMethodId,
                        LeadTimeDays    = @LeadTimeDays,
                        RatingScore     = @RatingScore,
                        IsActive        = @IsActive
                    WHERE SupplierId = @SupplierId;";

                DatabaseConnectionFactory.ExecuteNonQuery(
                    sqlUpdate,
                    CommandType.Text,
                    DatabaseConnectionFactory.CreateParam("@SupplierId", SqlDbType.Int, model.SupplierId.Value),
                    DatabaseConnectionFactory.CreateParam("@SupplierCode", SqlDbType.VarChar, model.SupplierCode.Trim()),
                    DatabaseConnectionFactory.CreateParam("@CompanyName", SqlDbType.NVarChar, model.CompanyName.Trim()),
                    DatabaseConnectionFactory.CreateParam("@TaxId", SqlDbType.VarChar, model.TaxId.Trim().ToUpperInvariant()),
                    DatabaseConnectionFactory.CreateParam("@ContactName", SqlDbType.NVarChar, model.ContactName.Trim()),
                    DatabaseConnectionFactory.CreateParam("@Email", SqlDbType.VarChar, model.Email.Trim()),
                    DatabaseConnectionFactory.CreateParam("@Phone", SqlDbType.VarChar, model.Phone.Trim()),
                    DatabaseConnectionFactory.CreateParam("@AddressLine", SqlDbType.NVarChar, model.AddressLine.Trim()),
                    DatabaseConnectionFactory.CreateParam("@PaymentMethodId", SqlDbType.Int, model.PaymentMethodId),
                    DatabaseConnectionFactory.CreateParam("@LeadTimeDays", SqlDbType.Int, model.LeadTimeDays),
                    DatabaseConnectionFactory.CreateParam("@RatingScore", SqlDbType.Decimal, model.RatingScore),
                    DatabaseConnectionFactory.CreateParam("@IsActive", SqlDbType.Bit, model.IsActive)
                );

                return model.SupplierId.Value;
            }
        }

        public int DeactivateSupplier(int supplierId)
        {
            const string sql = "UPDATE dbo.Suppliers SET IsActive = 0 WHERE SupplierId = @SupplierId;";

            return DatabaseConnectionFactory.ExecuteNonQuery(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@SupplierId", SqlDbType.Int, supplierId)
            );
        }
    }
}
