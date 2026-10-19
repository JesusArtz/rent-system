using System;
using System.Data;
using Microsoft.Data.SqlClient;
using MachineryRentalSystem.Models;

namespace MachineryRentalSystem.Data.Repositories
{
    /// <summary>
    /// Repositorio de catálogos generales: Categorías, Marcas, Estados de Unidad,
    /// Métodos de Pago, Tipos de Mantenimiento, Severidades de Daño y Sucursales.
    /// Totalmente parametrizado con ADO.NET retornando DataTables para enlace directo a controles WinForms.
    /// </summary>
    public sealed class CatalogRepository
    {
        #region 1. Categorías de Maquinaria (dbo.MachineryCategories)

        public DataTable GetCategories(bool onlyActive = false, string? search = null)
        {
            const string sql = @"
                SELECT 
                    CategoryId,
                    CategoryCode,
                    CategoryName,
                    Description,
                    RequiresCertifiedOperator,
                    IsActive,
                    CreatedAt
                FROM dbo.MachineryCategories
                WHERE (@OnlyActive = 0 OR IsActive = 1)
                  AND (@Search IS NULL 
                       OR CategoryCode LIKE @Search 
                       OR CategoryName LIKE @Search 
                       OR Description LIKE @Search)
                ORDER BY CategoryId;";

            var pSearch = string.IsNullOrWhiteSpace(search) ? (object)DBNull.Value : "%" + search.Trim() + "%";

            return DatabaseConnectionFactory.ExecuteDataTable(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@OnlyActive", SqlDbType.Bit, onlyActive),
                DatabaseConnectionFactory.CreateParam("@Search", SqlDbType.NVarChar, pSearch)
            );
        }

        public int SaveCategory(MachineryCategoryModel model)
        {
            if (model == null) throw new ArgumentNullException(nameof(model));

            if (model.CategoryId <= 0)
            {
                const string sqlInsert = @"
                    INSERT INTO dbo.MachineryCategories (
                        CategoryCode,
                        CategoryName,
                        Description,
                        RequiresCertifiedOperator,
                        IsActive,
                        CreatedAt
                    )
                    VALUES (
                        @CategoryCode,
                        @CategoryName,
                        @Description,
                        @RequiresCertifiedOperator,
                        @IsActive,
                        SYSDATETIME()
                    );
                    SELECT CAST(SCOPE_IDENTITY() AS INT);";

                var result = DatabaseConnectionFactory.ExecuteScalar(
                    sqlInsert,
                    CommandType.Text,
                    DatabaseConnectionFactory.CreateParam("@CategoryCode", SqlDbType.VarChar, model.CategoryCode.Trim()),
                    DatabaseConnectionFactory.CreateParam("@CategoryName", SqlDbType.NVarChar, model.CategoryName.Trim()),
                    DatabaseConnectionFactory.CreateParam("@Description", SqlDbType.NVarChar, string.IsNullOrWhiteSpace(model.Description) ? (object)DBNull.Value : model.Description.Trim()),
                    DatabaseConnectionFactory.CreateParam("@RequiresCertifiedOperator", SqlDbType.Bit, model.RequiresCertifiedOperator),
                    DatabaseConnectionFactory.CreateParam("@IsActive", SqlDbType.Bit, model.IsActive)
                );

                int newId = Convert.ToInt32(result);
                model.CategoryId = newId;
                return newId;
            }
            else
            {
                const string sqlUpdate = @"
                    UPDATE dbo.MachineryCategories
                    SET CategoryCode              = @CategoryCode,
                        CategoryName              = @CategoryName,
                        Description               = @Description,
                        RequiresCertifiedOperator = @RequiresCertifiedOperator,
                        IsActive                  = @IsActive
                    WHERE CategoryId = @CategoryId;";

                DatabaseConnectionFactory.ExecuteNonQuery(
                    sqlUpdate,
                    CommandType.Text,
                    DatabaseConnectionFactory.CreateParam("@CategoryId", SqlDbType.Int, model.CategoryId),
                    DatabaseConnectionFactory.CreateParam("@CategoryCode", SqlDbType.VarChar, model.CategoryCode.Trim()),
                    DatabaseConnectionFactory.CreateParam("@CategoryName", SqlDbType.NVarChar, model.CategoryName.Trim()),
                    DatabaseConnectionFactory.CreateParam("@Description", SqlDbType.NVarChar, string.IsNullOrWhiteSpace(model.Description) ? (object)DBNull.Value : model.Description.Trim()),
                    DatabaseConnectionFactory.CreateParam("@RequiresCertifiedOperator", SqlDbType.Bit, model.RequiresCertifiedOperator),
                    DatabaseConnectionFactory.CreateParam("@IsActive", SqlDbType.Bit, model.IsActive)
                );

                return model.CategoryId;
            }
        }

        public int DeleteCategory(int categoryId)
        {
            const string sql = "DELETE FROM dbo.MachineryCategories WHERE CategoryId = @CategoryId;";
            return DatabaseConnectionFactory.ExecuteNonQuery(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@CategoryId", SqlDbType.Int, categoryId)
            );
        }

        #endregion

        #region 2. Marcas y Fabricantes (dbo.Brands)

        public DataTable GetBrands(bool onlyActive = false, string? search = null)
        {
            const string sql = @"
                SELECT 
                    BrandId,
                    BrandName,
                    CountryOfOrigin,
                    SupportWebsite,
                    IsActive,
                    CreatedAt
                FROM dbo.Brands
                WHERE (@OnlyActive = 0 OR IsActive = 1)
                  AND (@Search IS NULL 
                       OR BrandName LIKE @Search 
                       OR CountryOfOrigin LIKE @Search)
                ORDER BY BrandName;";

            var pSearch = string.IsNullOrWhiteSpace(search) ? (object)DBNull.Value : "%" + search.Trim() + "%";

            return DatabaseConnectionFactory.ExecuteDataTable(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@OnlyActive", SqlDbType.Bit, onlyActive),
                DatabaseConnectionFactory.CreateParam("@Search", SqlDbType.NVarChar, pSearch)
            );
        }

        public int SaveBrand(BrandModel model)
        {
            if (model == null) throw new ArgumentNullException(nameof(model));

            if (model.BrandId <= 0)
            {
                const string sqlInsert = @"
                    INSERT INTO dbo.Brands (
                        BrandName,
                        CountryOfOrigin,
                        SupportWebsite,
                        IsActive,
                        CreatedAt
                    )
                    VALUES (
                        @BrandName,
                        @CountryOfOrigin,
                        @SupportWebsite,
                        @IsActive,
                        SYSDATETIME()
                    );
                    SELECT CAST(SCOPE_IDENTITY() AS INT);";

                var result = DatabaseConnectionFactory.ExecuteScalar(
                    sqlInsert,
                    CommandType.Text,
                    DatabaseConnectionFactory.CreateParam("@BrandName", SqlDbType.NVarChar, model.BrandName.Trim()),
                    DatabaseConnectionFactory.CreateParam("@CountryOfOrigin", SqlDbType.NVarChar, model.CountryOfOrigin.Trim()),
                    DatabaseConnectionFactory.CreateParam("@SupportWebsite", SqlDbType.VarChar, string.IsNullOrWhiteSpace(model.SupportWebsite) ? (object)DBNull.Value : model.SupportWebsite.Trim()),
                    DatabaseConnectionFactory.CreateParam("@IsActive", SqlDbType.Bit, model.IsActive)
                );

                int newId = Convert.ToInt32(result);
                model.BrandId = newId;
                return newId;
            }
            else
            {
                const string sqlUpdate = @"
                    UPDATE dbo.Brands
                    SET BrandName       = @BrandName,
                        CountryOfOrigin = @CountryOfOrigin,
                        SupportWebsite  = @SupportWebsite,
                        IsActive        = @IsActive
                    WHERE BrandId = @BrandId;";

                DatabaseConnectionFactory.ExecuteNonQuery(
                    sqlUpdate,
                    CommandType.Text,
                    DatabaseConnectionFactory.CreateParam("@BrandId", SqlDbType.Int, model.BrandId),
                    DatabaseConnectionFactory.CreateParam("@BrandName", SqlDbType.NVarChar, model.BrandName.Trim()),
                    DatabaseConnectionFactory.CreateParam("@CountryOfOrigin", SqlDbType.NVarChar, model.CountryOfOrigin.Trim()),
                    DatabaseConnectionFactory.CreateParam("@SupportWebsite", SqlDbType.VarChar, string.IsNullOrWhiteSpace(model.SupportWebsite) ? (object)DBNull.Value : model.SupportWebsite.Trim()),
                    DatabaseConnectionFactory.CreateParam("@IsActive", SqlDbType.Bit, model.IsActive)
                );

                return model.BrandId;
            }
        }

        public int DeleteBrand(int brandId)
        {
            const string sql = "DELETE FROM dbo.Brands WHERE BrandId = @BrandId;";
            return DatabaseConnectionFactory.ExecuteNonQuery(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@BrandId", SqlDbType.Int, brandId)
            );
        }

        #endregion

        #region 3. Estados de Unidades (dbo.UnitStatuses)

        public DataTable GetUnitStatuses(bool onlyActive = false)
        {
            const string sql = @"
                SELECT 
                    UnitStatusId,
                    StatusCode,
                    StatusName,
                    IsRentable,
                    RequiresMaintenanceOrder,
                    DisplayColorHex,
                    IsActive
                FROM dbo.UnitStatuses
                WHERE (@OnlyActive = 0 OR IsActive = 1)
                ORDER BY UnitStatusId;";

            return DatabaseConnectionFactory.ExecuteDataTable(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@OnlyActive", SqlDbType.Bit, onlyActive)
            );
        }

        #endregion

        #region 4. Métodos de Pago (dbo.PaymentMethods)

        public DataTable GetPaymentMethods(bool onlyActive = false)
        {
            const string sql = @"
                SELECT 
                    PaymentMethodId,
                    MethodCode,
                    MethodName,
                    RequiresBankReference,
                    AllowsCreditTerm,
                    MaxCreditDays,
                    IsActive
                FROM dbo.PaymentMethods
                WHERE (@OnlyActive = 0 OR IsActive = 1)
                ORDER BY PaymentMethodId;";

            return DatabaseConnectionFactory.ExecuteDataTable(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@OnlyActive", SqlDbType.Bit, onlyActive)
            );
        }

        #endregion

        #region 5. Tipos de Mantenimiento (dbo.MaintenanceTypes)

        public DataTable GetMaintenanceTypes(bool onlyActive = false)
        {
            const string sql = @"
                SELECT 
                    MaintenanceTypeId,
                    TypeCode,
                    TypeName,
                    IsPreventive,
                    StandardIntervalHours,
                    EstimatedDurationHours,
                    BaseLaborCost,
                    IsActive
                FROM dbo.MaintenanceTypes
                WHERE (@OnlyActive = 0 OR IsActive = 1)
                ORDER BY MaintenanceTypeId;";

            return DatabaseConnectionFactory.ExecuteDataTable(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@OnlyActive", SqlDbType.Bit, onlyActive)
            );
        }

        public int SaveMaintenanceType(MaintenanceTypeModel model)
        {
            if (model == null) throw new ArgumentNullException(nameof(model));

            if (model.MaintenanceTypeId <= 0)
            {
                const string sqlInsert = @"
                    INSERT INTO dbo.MaintenanceTypes (
                        TypeCode,
                        TypeName,
                        IsPreventive,
                        StandardIntervalHours,
                        EstimatedDurationHours,
                        BaseLaborCost,
                        IsActive
                    )
                    VALUES (
                        @TypeCode,
                        @TypeName,
                        @IsPreventive,
                        @StandardIntervalHours,
                        @EstimatedDurationHours,
                        @BaseLaborCost,
                        @IsActive
                    );
                    SELECT CAST(SCOPE_IDENTITY() AS INT);";

                var result = DatabaseConnectionFactory.ExecuteScalar(
                    sqlInsert,
                    CommandType.Text,
                    DatabaseConnectionFactory.CreateParam("@TypeCode", SqlDbType.VarChar, model.TypeCode.Trim()),
                    DatabaseConnectionFactory.CreateParam("@TypeName", SqlDbType.NVarChar, model.TypeName.Trim()),
                    DatabaseConnectionFactory.CreateParam("@IsPreventive", SqlDbType.Bit, model.IsPreventive),
                    DatabaseConnectionFactory.CreateParam("@StandardIntervalHours", SqlDbType.Decimal, model.StandardIntervalHours.HasValue ? (object)model.StandardIntervalHours.Value : DBNull.Value),
                    DatabaseConnectionFactory.CreateParam("@EstimatedDurationHours", SqlDbType.Decimal, model.EstimatedDurationHours),
                    DatabaseConnectionFactory.CreateParam("@BaseLaborCost", SqlDbType.Decimal, model.BaseLaborCost),
                    DatabaseConnectionFactory.CreateParam("@IsActive", SqlDbType.Bit, model.IsActive)
                );

                int newId = Convert.ToInt32(result);
                model.MaintenanceTypeId = newId;
                return newId;
            }
            else
            {
                const string sqlUpdate = @"
                    UPDATE dbo.MaintenanceTypes
                    SET TypeCode               = @TypeCode,
                        TypeName               = @TypeName,
                        IsPreventive           = @IsPreventive,
                        StandardIntervalHours  = @StandardIntervalHours,
                        EstimatedDurationHours = @EstimatedDurationHours,
                        BaseLaborCost          = @BaseLaborCost,
                        IsActive               = @IsActive
                    WHERE MaintenanceTypeId = @MaintenanceTypeId;";

                DatabaseConnectionFactory.ExecuteNonQuery(
                    sqlUpdate,
                    CommandType.Text,
                    DatabaseConnectionFactory.CreateParam("@MaintenanceTypeId", SqlDbType.Int, model.MaintenanceTypeId),
                    DatabaseConnectionFactory.CreateParam("@TypeCode", SqlDbType.VarChar, model.TypeCode.Trim()),
                    DatabaseConnectionFactory.CreateParam("@TypeName", SqlDbType.NVarChar, model.TypeName.Trim()),
                    DatabaseConnectionFactory.CreateParam("@IsPreventive", SqlDbType.Bit, model.IsPreventive),
                    DatabaseConnectionFactory.CreateParam("@StandardIntervalHours", SqlDbType.Decimal, model.StandardIntervalHours.HasValue ? (object)model.StandardIntervalHours.Value : DBNull.Value),
                    DatabaseConnectionFactory.CreateParam("@EstimatedDurationHours", SqlDbType.Decimal, model.EstimatedDurationHours),
                    DatabaseConnectionFactory.CreateParam("@BaseLaborCost", SqlDbType.Decimal, model.BaseLaborCost),
                    DatabaseConnectionFactory.CreateParam("@IsActive", SqlDbType.Bit, model.IsActive)
                );

                return model.MaintenanceTypeId;
            }
        }

        public int DeleteMaintenanceType(int maintenanceTypeId)
        {
            const string sql = "DELETE FROM dbo.MaintenanceTypes WHERE MaintenanceTypeId = @MaintenanceTypeId;";
            return DatabaseConnectionFactory.ExecuteNonQuery(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@MaintenanceTypeId", SqlDbType.Int, maintenanceTypeId)
            );
        }

        #endregion

        #region 6. Severidades de Daño (dbo.DamageSeverityLevels)

        public DataTable GetDamageSeverityLevels(bool onlyActive = false)
        {
            const string sql = @"
                SELECT 
                    SeverityLevelId,
                    SeverityCode,
                    SeverityName,
                    SurchargePercentage,
                    FixedPenaltyFee,
                    RequiresImmediateMaintenance,
                    BlocksUnitAvailability,
                    IsActive
                FROM dbo.DamageSeverityLevels
                WHERE (@OnlyActive = 0 OR IsActive = 1)
                ORDER BY SeverityLevelId;";

            return DatabaseConnectionFactory.ExecuteDataTable(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@OnlyActive", SqlDbType.Bit, onlyActive)
            );
        }

        public int SaveDamageSeverityLevel(DamageSeverityLevelModel model)
        {
            if (model == null) throw new ArgumentNullException(nameof(model));

            if (model.SeverityLevelId <= 0)
            {
                const string sqlInsert = @"
                    INSERT INTO dbo.DamageSeverityLevels (
                        SeverityCode,
                        SeverityName,
                        SurchargePercentage,
                        FixedPenaltyFee,
                        RequiresImmediateMaintenance,
                        BlocksUnitAvailability,
                        IsActive
                    )
                    VALUES (
                        @SeverityCode,
                        @SeverityName,
                        @SurchargePercentage,
                        @FixedPenaltyFee,
                        @RequiresImmediateMaintenance,
                        @BlocksUnitAvailability,
                        @IsActive
                    );
                    SELECT CAST(SCOPE_IDENTITY() AS INT);";

                var result = DatabaseConnectionFactory.ExecuteScalar(
                    sqlInsert,
                    CommandType.Text,
                    DatabaseConnectionFactory.CreateParam("@SeverityCode", SqlDbType.VarChar, model.SeverityCode.Trim()),
                    DatabaseConnectionFactory.CreateParam("@SeverityName", SqlDbType.NVarChar, model.SeverityName.Trim()),
                    DatabaseConnectionFactory.CreateParam("@SurchargePercentage", SqlDbType.Decimal, model.SurchargePercentage),
                    DatabaseConnectionFactory.CreateParam("@FixedPenaltyFee", SqlDbType.Decimal, model.FixedPenaltyFee),
                    DatabaseConnectionFactory.CreateParam("@RequiresImmediateMaintenance", SqlDbType.Bit, model.RequiresImmediateMaintenance),
                    DatabaseConnectionFactory.CreateParam("@BlocksUnitAvailability", SqlDbType.Bit, model.BlocksUnitAvailability),
                    DatabaseConnectionFactory.CreateParam("@IsActive", SqlDbType.Bit, model.IsActive)
                );

                int newId = Convert.ToInt32(result);
                model.SeverityLevelId = newId;
                return newId;
            }
            else
            {
                const string sqlUpdate = @"
                    UPDATE dbo.DamageSeverityLevels
                    SET SeverityCode                 = @SeverityCode,
                        SeverityName                 = @SeverityName,
                        SurchargePercentage          = @SurchargePercentage,
                        FixedPenaltyFee              = @FixedPenaltyFee,
                        RequiresImmediateMaintenance = @RequiresImmediateMaintenance,
                        BlocksUnitAvailability       = @BlocksUnitAvailability,
                        IsActive                     = @IsActive
                    WHERE SeverityLevelId = @SeverityLevelId;";

                DatabaseConnectionFactory.ExecuteNonQuery(
                    sqlUpdate,
                    CommandType.Text,
                    DatabaseConnectionFactory.CreateParam("@SeverityLevelId", SqlDbType.Int, model.SeverityLevelId),
                    DatabaseConnectionFactory.CreateParam("@SeverityCode", SqlDbType.VarChar, model.SeverityCode.Trim()),
                    DatabaseConnectionFactory.CreateParam("@SeverityName", SqlDbType.NVarChar, model.SeverityName.Trim()),
                    DatabaseConnectionFactory.CreateParam("@SurchargePercentage", SqlDbType.Decimal, model.SurchargePercentage),
                    DatabaseConnectionFactory.CreateParam("@FixedPenaltyFee", SqlDbType.Decimal, model.FixedPenaltyFee),
                    DatabaseConnectionFactory.CreateParam("@RequiresImmediateMaintenance", SqlDbType.Bit, model.RequiresImmediateMaintenance),
                    DatabaseConnectionFactory.CreateParam("@BlocksUnitAvailability", SqlDbType.Bit, model.BlocksUnitAvailability),
                    DatabaseConnectionFactory.CreateParam("@IsActive", SqlDbType.Bit, model.IsActive)
                );

                return model.SeverityLevelId;
            }
        }

        public int DeleteDamageSeverityLevel(int severityLevelId)
        {
            const string sql = "DELETE FROM dbo.DamageSeverityLevels WHERE SeverityLevelId = @SeverityLevelId;";
            return DatabaseConnectionFactory.ExecuteNonQuery(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@SeverityLevelId", SqlDbType.Int, severityLevelId)
            );
        }

        #endregion

        #region 7. Sucursales (dbo.Branches)

        public DataTable GetBranches(bool onlyActive = false)
        {
            const string sql = @"
                SELECT 
                    BranchId,
                    BranchCode,
                    BranchName,
                    City,
                    StateName,
                    AddressLine,
                    Phone,
                    YardAreaSquareMeters,
                    MaxUnitCapacity,
                    IsActive,
                    CreatedAt
                FROM dbo.Branches
                WHERE (@OnlyActive = 0 OR IsActive = 1)
                ORDER BY BranchId;";

            return DatabaseConnectionFactory.ExecuteDataTable(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@OnlyActive", SqlDbType.Bit, onlyActive)
            );
        }

        #endregion
    }
}
