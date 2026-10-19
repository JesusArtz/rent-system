using System;
using System.Data;
using Microsoft.Data.SqlClient;
using MachineryRentalSystem.Models;

namespace MachineryRentalSystem.Data.Repositories
{
    /// <summary>
    /// Repositorio de modelos métricos de maquinaria, paquetes (kits), aditamentos compatibles,
    /// inventario físico de unidades, búsqueda multicriterio con SPs y TVFs, y bitácora de estado.
    /// </summary>
    public sealed class MachineryRepository
    {
        #region 1. Modelos de Maquinaria y Especificaciones Métricas

        public DataTable GetMachineryModels(int? categoryId = null, int? brandId = null, string? searchText = null, bool? onlyActive = null)
        {
            const string sql = @"
                SELECT 
                    m.ModelId,
                    m.ModelCode,
                    m.ModelName,
                    m.CategoryId,
                    c.CategoryName,
                    m.BrandId,
                    b.BrandName,
                    m.PowerSource,
                    m.OperatingWeightKg,
                    m.LengthMeters,
                    m.WidthMeters,
                    m.HeightMeters,
                    m.FuelTankCapacityLiters,
                    m.MaxLoadCapacityKg,
                    m.MaxDiggingDepthMeters,
                    m.DailyRentalRate,
                    m.HourlyRentalRate,
                    m.SecurityDepositAmount,
                    m.MaintenanceIntervalHours,
                    m.IsAttachmentOrKit,
                    m.IsActive,
                    m.CreatedAt
                FROM dbo.MachineryModels m
                INNER JOIN dbo.MachineryCategories c ON m.CategoryId = c.CategoryId
                INNER JOIN dbo.Brands b ON m.BrandId = b.BrandId
                WHERE (@CategoryId IS NULL OR m.CategoryId = @CategoryId)
                  AND (@BrandId IS NULL OR m.BrandId = @BrandId)
                  AND (@OnlyActive IS NULL OR m.IsActive = @OnlyActive)
                  AND (@SearchText IS NULL 
                       OR m.ModelCode LIKE @SearchText 
                       OR m.ModelName LIKE @SearchText 
                       OR c.CategoryName LIKE @SearchText 
                       OR b.BrandName LIKE @SearchText)
                ORDER BY m.ModelId;";

            var pCat = categoryId.HasValue && categoryId.Value > 0 ? (object)categoryId.Value : DBNull.Value;
            var pBrand = brandId.HasValue && brandId.Value > 0 ? (object)brandId.Value : DBNull.Value;
            var pActive = onlyActive.HasValue ? (object)onlyActive.Value : DBNull.Value;
            var pSearch = string.IsNullOrWhiteSpace(searchText) ? (object)DBNull.Value : "%" + searchText.Trim() + "%";

            return DatabaseConnectionFactory.ExecuteDataTable(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@CategoryId", SqlDbType.Int, pCat),
                DatabaseConnectionFactory.CreateParam("@BrandId", SqlDbType.Int, pBrand),
                DatabaseConnectionFactory.CreateParam("@OnlyActive", SqlDbType.Bit, pActive),
                DatabaseConnectionFactory.CreateParam("@SearchText", SqlDbType.NVarChar, pSearch)
            );
        }

        public int UpsertMachineryModel(MachineryModelSpec model)
        {
            if (model == null) throw new ArgumentNullException(nameof(model));

            var pModelId = (model.ModelId.HasValue && model.ModelId.Value > 0)
                ? (object)model.ModelId.Value
                : DBNull.Value;

            var pDepth = model.MaxDiggingDepthMeters.HasValue
                ? (object)model.MaxDiggingDepthMeters.Value
                : DBNull.Value;

            var result = DatabaseConnectionFactory.ExecuteScalar(
                "dbo.usp_MachineryModelUpsert",
                CommandType.StoredProcedure,
                DatabaseConnectionFactory.CreateParam("@ModelId", SqlDbType.Int, pModelId),
                DatabaseConnectionFactory.CreateParam("@ModelCode", SqlDbType.VarChar, model.ModelCode.Trim().ToUpperInvariant()),
                DatabaseConnectionFactory.CreateParam("@ModelName", SqlDbType.NVarChar, model.ModelName.Trim()),
                DatabaseConnectionFactory.CreateParam("@CategoryId", SqlDbType.Int, model.CategoryId),
                DatabaseConnectionFactory.CreateParam("@BrandId", SqlDbType.Int, model.BrandId),
                DatabaseConnectionFactory.CreateParam("@PowerSource", SqlDbType.VarChar, model.PowerSource.Trim()),
                DatabaseConnectionFactory.CreateParam("@OperatingWeightKg", SqlDbType.Decimal, model.OperatingWeightKg),
                DatabaseConnectionFactory.CreateParam("@LengthMeters", SqlDbType.Decimal, model.LengthMeters),
                DatabaseConnectionFactory.CreateParam("@WidthMeters", SqlDbType.Decimal, model.WidthMeters),
                DatabaseConnectionFactory.CreateParam("@HeightMeters", SqlDbType.Decimal, model.HeightMeters),
                DatabaseConnectionFactory.CreateParam("@FuelTankCapacityLiters", SqlDbType.Decimal, model.FuelTankCapacityLiters),
                DatabaseConnectionFactory.CreateParam("@MaxLoadCapacityKg", SqlDbType.Decimal, model.MaxLoadCapacityKg),
                DatabaseConnectionFactory.CreateParam("@MaxDiggingDepthMeters", SqlDbType.Decimal, pDepth),
                DatabaseConnectionFactory.CreateParam("@DailyRentalRate", SqlDbType.Decimal, model.DailyRentalRate),
                DatabaseConnectionFactory.CreateParam("@HourlyRentalRate", SqlDbType.Decimal, model.HourlyRentalRate),
                DatabaseConnectionFactory.CreateParam("@SecurityDepositAmount", SqlDbType.Decimal, model.SecurityDepositAmount),
                DatabaseConnectionFactory.CreateParam("@MaintenanceIntervalHours", SqlDbType.Decimal, model.MaintenanceIntervalHours),
                DatabaseConnectionFactory.CreateParam("@IsAttachmentOrKit", SqlDbType.Bit, model.IsAttachmentOrKit),
                DatabaseConnectionFactory.CreateParam("@IsActive", SqlDbType.Bit, model.IsActive)
            );

            int savedId = Convert.ToInt32(result);
            model.ModelId = savedId;
            return savedId;
        }

        #endregion

        #region 2. Kits y Combos de Maquinaria (dbo.KitMachineryItems)

        public DataTable GetKitMachineryItems(int? kitModelId = null)
        {
            const string sql = @"
                SELECT 
                    k.KitItemId,
                    k.KitModelId,
                    km.ModelCode AS KitModelCode,
                    km.ModelName AS KitModelName,
                    k.ComponentModelId,
                    cm.ModelCode AS ComponentModelCode,
                    cm.ModelName AS ComponentModelName,
                    k.ComponentQuantity,
                    k.BundleDiscountPercentage,
                    k.IsMandatoryComponent,
                    k.CreatedAt
                FROM dbo.KitMachineryItems k
                INNER JOIN dbo.MachineryModels km ON k.KitModelId = km.ModelId
                INNER JOIN dbo.MachineryModels cm ON k.ComponentModelId = cm.ModelId
                WHERE (@KitModelId IS NULL OR k.KitModelId = @KitModelId)
                ORDER BY k.KitModelId, k.KitItemId;";

            var pKit = kitModelId.HasValue && kitModelId.Value > 0 ? (object)kitModelId.Value : DBNull.Value;

            return DatabaseConnectionFactory.ExecuteDataTable(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@KitModelId", SqlDbType.Int, pKit)
            );
        }

        public int AddKitMachineryItem(int kitModelId, int componentModelId, int quantity, decimal bundleDiscountPct, bool isMandatory)
        {
            if (kitModelId == componentModelId)
            {
                throw new InvalidOperationException("Un kit no puede contenerse a sí mismo como componente.");
            }

            const string sql = @"
                INSERT INTO dbo.KitMachineryItems (
                    KitModelId,
                    ComponentModelId,
                    ComponentQuantity,
                    BundleDiscountPercentage,
                    IsMandatoryComponent,
                    CreatedAt
                )
                VALUES (
                    @KitModelId,
                    @ComponentModelId,
                    @ComponentQuantity,
                    @BundleDiscountPercentage,
                    @IsMandatoryComponent,
                    SYSDATETIME()
                );
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            var result = DatabaseConnectionFactory.ExecuteScalar(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@KitModelId", SqlDbType.Int, kitModelId),
                DatabaseConnectionFactory.CreateParam("@ComponentModelId", SqlDbType.Int, componentModelId),
                DatabaseConnectionFactory.CreateParam("@ComponentQuantity", SqlDbType.Int, quantity),
                DatabaseConnectionFactory.CreateParam("@BundleDiscountPercentage", SqlDbType.Decimal, bundleDiscountPct),
                DatabaseConnectionFactory.CreateParam("@IsMandatoryComponent", SqlDbType.Bit, isMandatory)
            );

            return Convert.ToInt32(result);
        }

        public int DeleteKitMachineryItem(int kitItemId)
        {
            const string sql = "DELETE FROM dbo.KitMachineryItems WHERE KitItemId = @KitItemId;";

            return DatabaseConnectionFactory.ExecuteNonQuery(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@KitItemId", SqlDbType.Int, kitItemId)
            );
        }

        #endregion

        #region 3. Aditamentos Compatibles (dbo.ModelCompatibleAttachments)

        public DataTable GetModelCompatibleAttachments(int? baseModelId = null)
        {
            const string sql = @"
                SELECT 
                    a.CompatibilityId,
                    a.BaseModelId,
                    bm.ModelCode AS BaseModelCode,
                    bm.ModelName AS BaseModelName,
                    a.AttachmentModelId,
                    am.ModelCode AS AttachmentModelCode,
                    am.ModelName AS AttachmentModelName,
                    a.MaxHydraulicFlowLitersPerMin,
                    a.InstallationTimeMinutes,
                    a.SafetyNotes,
                    a.IsVerified
                FROM dbo.ModelCompatibleAttachments a
                INNER JOIN dbo.MachineryModels bm ON a.BaseModelId = bm.ModelId
                INNER JOIN dbo.MachineryModels am ON a.AttachmentModelId = am.ModelId
                WHERE (@BaseModelId IS NULL OR a.BaseModelId = @BaseModelId)
                ORDER BY a.BaseModelId, a.CompatibilityId;";

            var pBase = baseModelId.HasValue && baseModelId.Value > 0 ? (object)baseModelId.Value : DBNull.Value;

            return DatabaseConnectionFactory.ExecuteDataTable(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@BaseModelId", SqlDbType.Int, pBase)
            );
        }

        public int AddModelCompatibleAttachment(int baseModelId, int attachmentModelId, decimal maxHydraulicFlowLpm, int installationMinutes, string? safetyNotes, bool isVerified = true)
        {
            if (baseModelId == attachmentModelId)
            {
                throw new InvalidOperationException("Un modelo de maquinaria no puede ser aditamento de sí mismo.");
            }

            const string sql = @"
                INSERT INTO dbo.ModelCompatibleAttachments (
                    BaseModelId,
                    AttachmentModelId,
                    MaxHydraulicFlowLitersPerMin,
                    InstallationTimeMinutes,
                    SafetyNotes,
                    IsVerified
                )
                VALUES (
                    @BaseModelId,
                    @AttachmentModelId,
                    @MaxHydraulicFlowLitersPerMin,
                    @InstallationTimeMinutes,
                    @SafetyNotes,
                    @IsVerified
                );
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            var result = DatabaseConnectionFactory.ExecuteScalar(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@BaseModelId", SqlDbType.Int, baseModelId),
                DatabaseConnectionFactory.CreateParam("@AttachmentModelId", SqlDbType.Int, attachmentModelId),
                DatabaseConnectionFactory.CreateParam("@MaxHydraulicFlowLitersPerMin", SqlDbType.Decimal, maxHydraulicFlowLpm),
                DatabaseConnectionFactory.CreateParam("@InstallationTimeMinutes", SqlDbType.Int, installationMinutes),
                DatabaseConnectionFactory.CreateParam("@SafetyNotes", SqlDbType.NVarChar, string.IsNullOrWhiteSpace(safetyNotes) ? (object)DBNull.Value : safetyNotes.Trim()),
                DatabaseConnectionFactory.CreateParam("@IsVerified", SqlDbType.Bit, isVerified)
            );

            return Convert.ToInt32(result);
        }

        public int DeleteModelCompatibleAttachment(int compatibilityId)
        {
            const string sql = "DELETE FROM dbo.ModelCompatibleAttachments WHERE CompatibilityId = @CompatibilityId;";

            return DatabaseConnectionFactory.ExecuteNonQuery(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@CompatibilityId", SqlDbType.Int, compatibilityId)
            );
        }

        #endregion

        #region 4. Inventario de Unidades Físicas (dbo.MachineryUnits) y Búsqueda Multicriterio

        public DataTable SearchMachineryUnits(int? branchId = null, int? categoryId = null, int? unitStatusId = null, decimal? minWeightKg = null, decimal? maxDailyRate = null, string? searchText = null)
        {
            var pBranch = branchId.HasValue && branchId.Value > 0 ? (object)branchId.Value : DBNull.Value;
            var pCat = categoryId.HasValue && categoryId.Value > 0 ? (object)categoryId.Value : DBNull.Value;
            var pStatus = unitStatusId.HasValue && unitStatusId.Value > 0 ? (object)unitStatusId.Value : DBNull.Value;
            var pWeight = minWeightKg.HasValue ? (object)minWeightKg.Value : DBNull.Value;
            var pRate = maxDailyRate.HasValue ? (object)maxDailyRate.Value : DBNull.Value;
            var pSearch = string.IsNullOrWhiteSpace(searchText) ? (object)DBNull.Value : searchText.Trim();

            return DatabaseConnectionFactory.ExecuteDataTable(
                "dbo.usp_MachineryUnitsSearch",
                CommandType.StoredProcedure,
                DatabaseConnectionFactory.CreateParam("@BranchId", SqlDbType.Int, pBranch),
                DatabaseConnectionFactory.CreateParam("@CategoryId", SqlDbType.Int, pCat),
                DatabaseConnectionFactory.CreateParam("@UnitStatusId", SqlDbType.Int, pStatus),
                DatabaseConnectionFactory.CreateParam("@MinWeightKg", SqlDbType.Decimal, pWeight),
                DatabaseConnectionFactory.CreateParam("@MaxDailyRate", SqlDbType.Decimal, pRate),
                DatabaseConnectionFactory.CreateParam("@SearchText", SqlDbType.NVarChar, pSearch)
            );
        }

        public DataTable GetAvailableMachineryUnitsView(int? branchId = null)
        {
            const string sql = @"
                SELECT 
                    UnitId,
                    UnitInternalCode,
                    SerialNumber,
                    ModelCode,
                    ModelName,
                    CategoryName,
                    BrandName,
                    OperatingWeightKg,
                    LengthMeters,
                    WidthMeters,
                    HeightMeters,
                    FuelTankCapacityLiters,
                    CurrentHourMeter,
                    CurrentOdometerKm,
                    DailyRentalRate,
                    HourlyRentalRate,
                    SecurityDepositAmount,
                    BranchId,
                    BranchName,
                    StatusCode,
                    StatusName
                FROM dbo.vw_AvailableMachineryUnits
                WHERE (@BranchId IS NULL OR BranchId = @BranchId)
                ORDER BY UnitId;";

            var pBranch = branchId.HasValue && branchId.Value > 0 ? (object)branchId.Value : DBNull.Value;

            return DatabaseConnectionFactory.ExecuteDataTable(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@BranchId", SqlDbType.Int, pBranch)
            );
        }

        public DataTable GetAvailableMachineryByDateRange(DateTime startDate, DateTime endDate, int? branchId = null, int? categoryId = null)
        {
            const string sql = @"
                SELECT 
                    UnitId,
                    UnitInternalCode,
                    SerialNumber,
                    ModelId,
                    ModelCode,
                    ModelName,
                    CategoryId,
                    CategoryName,
                    BrandId,
                    BrandName,
                    CurrentBranchId,
                    BranchName,
                    DailyRentalRate,
                    HourlyRentalRate,
                    SecurityDepositAmount,
                    CurrentHourMeter,
                    CurrentOdometerKm,
                    CurrentFuelLevelLiters
                FROM dbo.ufn_GetAvailableMachineryByDateRange(@StartDate, @EndDate, @BranchId, @CategoryId)
                ORDER BY ModelName, UnitInternalCode;";

            var pBranch = branchId.HasValue && branchId.Value > 0 ? (object)branchId.Value : DBNull.Value;
            var pCat = categoryId.HasValue && categoryId.Value > 0 ? (object)categoryId.Value : DBNull.Value;

            return DatabaseConnectionFactory.ExecuteDataTable(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@StartDate", SqlDbType.Date, startDate.Date),
                DatabaseConnectionFactory.CreateParam("@EndDate", SqlDbType.Date, endDate.Date),
                DatabaseConnectionFactory.CreateParam("@BranchId", SqlDbType.Int, pBranch),
                DatabaseConnectionFactory.CreateParam("@CategoryId", SqlDbType.Int, pCat)
            );
        }

        public int SaveMachineryUnit(MachineryUnitModel unit)
        {
            if (unit == null) throw new ArgumentNullException(nameof(unit));

            if (unit.ManufactureYear < 2000 || unit.ManufactureYear > 2030)
            {
                throw new ArgumentOutOfRangeException(nameof(unit.ManufactureYear), "El año de fabricación debe estar entre 2000 y 2030.");
            }

            if (unit.CurrentHourMeter < unit.LastMaintenanceHourMeter)
            {
                throw new InvalidOperationException("El horómetro actual no puede ser menor al del último mantenimiento.");
            }

            if (!unit.UnitId.HasValue || unit.UnitId.Value <= 0)
            {
                const string sqlInsert = @"
                    INSERT INTO dbo.MachineryUnits (
                        UnitInternalCode,
                        SerialNumber,
                        ModelId,
                        UnitStatusId,
                        CurrentBranchId,
                        ManufactureYear,
                        AcquisitionDate,
                        AcquisitionCost,
                        CurrentHourMeter,
                        LastMaintenanceHourMeter,
                        CurrentOdometerKm,
                        CurrentFuelLevelLiters,
                        GpsTrackerId,
                        IsActive,
                        CreatedAt
                    )
                    VALUES (
                        @UnitInternalCode,
                        @SerialNumber,
                        @ModelId,
                        @UnitStatusId,
                        @CurrentBranchId,
                        @ManufactureYear,
                        @AcquisitionDate,
                        @AcquisitionCost,
                        @CurrentHourMeter,
                        @LastMaintenanceHourMeter,
                        @CurrentOdometerKm,
                        @CurrentFuelLevelLiters,
                        @GpsTrackerId,
                        @IsActive,
                        SYSDATETIME()
                    );
                    SELECT CAST(SCOPE_IDENTITY() AS INT);";

                var result = DatabaseConnectionFactory.ExecuteScalar(
                    sqlInsert,
                    CommandType.Text,
                    DatabaseConnectionFactory.CreateParam("@UnitInternalCode", SqlDbType.VarChar, unit.UnitInternalCode.Trim()),
                    DatabaseConnectionFactory.CreateParam("@SerialNumber", SqlDbType.VarChar, unit.SerialNumber.Trim()),
                    DatabaseConnectionFactory.CreateParam("@ModelId", SqlDbType.Int, unit.ModelId),
                    DatabaseConnectionFactory.CreateParam("@UnitStatusId", SqlDbType.Int, unit.UnitStatusId),
                    DatabaseConnectionFactory.CreateParam("@CurrentBranchId", SqlDbType.Int, unit.CurrentBranchId),
                    DatabaseConnectionFactory.CreateParam("@ManufactureYear", SqlDbType.Int, unit.ManufactureYear),
                    DatabaseConnectionFactory.CreateParam("@AcquisitionDate", SqlDbType.Date, unit.AcquisitionDate.Date),
                    DatabaseConnectionFactory.CreateParam("@AcquisitionCost", SqlDbType.Decimal, unit.AcquisitionCost),
                    DatabaseConnectionFactory.CreateParam("@CurrentHourMeter", SqlDbType.Decimal, unit.CurrentHourMeter),
                    DatabaseConnectionFactory.CreateParam("@LastMaintenanceHourMeter", SqlDbType.Decimal, unit.LastMaintenanceHourMeter),
                    DatabaseConnectionFactory.CreateParam("@CurrentOdometerKm", SqlDbType.Decimal, unit.CurrentOdometerKm),
                    DatabaseConnectionFactory.CreateParam("@CurrentFuelLevelLiters", SqlDbType.Decimal, unit.CurrentFuelLevelLiters),
                    DatabaseConnectionFactory.CreateParam("@GpsTrackerId", SqlDbType.VarChar, string.IsNullOrWhiteSpace(unit.GpsTrackerId) ? (object)DBNull.Value : unit.GpsTrackerId.Trim()),
                    DatabaseConnectionFactory.CreateParam("@IsActive", SqlDbType.Bit, unit.IsActive)
                );

                int newId = Convert.ToInt32(result);
                unit.UnitId = newId;
                return newId;
            }
            else
            {
                const string sqlUpdate = @"
                    UPDATE dbo.MachineryUnits
                    SET UnitInternalCode         = @UnitInternalCode,
                        SerialNumber             = @SerialNumber,
                        ModelId                  = @ModelId,
                        UnitStatusId             = @UnitStatusId,
                        CurrentBranchId          = @CurrentBranchId,
                        ManufactureYear          = @ManufactureYear,
                        AcquisitionDate          = @AcquisitionDate,
                        AcquisitionCost          = @AcquisitionCost,
                        CurrentHourMeter         = @CurrentHourMeter,
                        LastMaintenanceHourMeter = @LastMaintenanceHourMeter,
                        CurrentOdometerKm        = @CurrentOdometerKm,
                        CurrentFuelLevelLiters   = @CurrentFuelLevelLiters,
                        GpsTrackerId             = @GpsTrackerId,
                        IsActive                 = @IsActive
                    WHERE UnitId = @UnitId;";

                DatabaseConnectionFactory.ExecuteNonQuery(
                    sqlUpdate,
                    CommandType.Text,
                    DatabaseConnectionFactory.CreateParam("@UnitId", SqlDbType.Int, unit.UnitId.Value),
                    DatabaseConnectionFactory.CreateParam("@UnitInternalCode", SqlDbType.VarChar, unit.UnitInternalCode.Trim()),
                    DatabaseConnectionFactory.CreateParam("@SerialNumber", SqlDbType.VarChar, unit.SerialNumber.Trim()),
                    DatabaseConnectionFactory.CreateParam("@ModelId", SqlDbType.Int, unit.ModelId),
                    DatabaseConnectionFactory.CreateParam("@UnitStatusId", SqlDbType.Int, unit.UnitStatusId),
                    DatabaseConnectionFactory.CreateParam("@CurrentBranchId", SqlDbType.Int, unit.CurrentBranchId),
                    DatabaseConnectionFactory.CreateParam("@ManufactureYear", SqlDbType.Int, unit.ManufactureYear),
                    DatabaseConnectionFactory.CreateParam("@AcquisitionDate", SqlDbType.Date, unit.AcquisitionDate.Date),
                    DatabaseConnectionFactory.CreateParam("@AcquisitionCost", SqlDbType.Decimal, unit.AcquisitionCost),
                    DatabaseConnectionFactory.CreateParam("@CurrentHourMeter", SqlDbType.Decimal, unit.CurrentHourMeter),
                    DatabaseConnectionFactory.CreateParam("@LastMaintenanceHourMeter", SqlDbType.Decimal, unit.LastMaintenanceHourMeter),
                    DatabaseConnectionFactory.CreateParam("@CurrentOdometerKm", SqlDbType.Decimal, unit.CurrentOdometerKm),
                    DatabaseConnectionFactory.CreateParam("@CurrentFuelLevelLiters", SqlDbType.Decimal, unit.CurrentFuelLevelLiters),
                    DatabaseConnectionFactory.CreateParam("@GpsTrackerId", SqlDbType.VarChar, string.IsNullOrWhiteSpace(unit.GpsTrackerId) ? (object)DBNull.Value : unit.GpsTrackerId.Trim()),
                    DatabaseConnectionFactory.CreateParam("@IsActive", SqlDbType.Bit, unit.IsActive)
                );

                return unit.UnitId.Value;
            }
        }

        public DataTable GetUnitStatusHistory(int? unitId = null)
        {
            const string sql = @"
                SELECT 
                    h.StatusHistoryId,
                    h.UnitId,
                    u.UnitInternalCode,
                    u.SerialNumber,
                    h.PreviousStatusId,
                    ps.StatusName AS PreviousStatusName,
                    h.NewStatusId,
                    ns.StatusName AS NewStatusName,
                    h.ChangedByEmployeeId,
                    ISNULL(e.FirstName + ' ' + e.LastName, N'(Sistema / Automático)') AS ChangedByEmployeeName,
                    h.ChangedAt,
                    h.HourMeterSnapshot,
                    h.ChangeReason
                FROM dbo.UnitStatusHistory h
                INNER JOIN dbo.MachineryUnits u ON h.UnitId = u.UnitId
                LEFT JOIN dbo.UnitStatuses ps ON h.PreviousStatusId = ps.UnitStatusId
                INNER JOIN dbo.UnitStatuses ns ON h.NewStatusId = ns.UnitStatusId
                LEFT JOIN dbo.Employees e ON h.ChangedByEmployeeId = e.EmployeeId
                WHERE (@UnitId IS NULL OR h.UnitId = @UnitId)
                ORDER BY h.StatusHistoryId DESC;";

            var pUnit = unitId.HasValue && unitId.Value > 0 ? (object)unitId.Value : DBNull.Value;

            return DatabaseConnectionFactory.ExecuteDataTable(
                sql,
                CommandType.Text,
                DatabaseConnectionFactory.CreateParam("@UnitId", SqlDbType.Int, pUnit)
            );
        }

        #endregion

        #region 5. Transacción Administrativa: Ajuste de Tarifa o Baja Técnica

        public void AdjustRateOrDecommission(
            int employeeId,
            string actionType,
            int? modelId,
            decimal? newDailyRate,
            decimal? newHourlyRate,
            int? unitId,
            string justificationReason)
        {
            var pModel = modelId.HasValue && modelId.Value > 0 ? (object)modelId.Value : DBNull.Value;
            var pDaily = newDailyRate.HasValue ? (object)newDailyRate.Value : DBNull.Value;
            var pHourly = newHourlyRate.HasValue ? (object)newHourlyRate.Value : DBNull.Value;
            var pUnit = unitId.HasValue && unitId.Value > 0 ? (object)unitId.Value : DBNull.Value;

            DatabaseConnectionFactory.ExecuteNonQuery(
                "dbo.usp_MachineryRateOrDecommissionAdjust",
                CommandType.StoredProcedure,
                DatabaseConnectionFactory.CreateParam("@EmployeeId", SqlDbType.Int, employeeId),
                DatabaseConnectionFactory.CreateParam("@ActionType", SqlDbType.VarChar, actionType.Trim().ToUpperInvariant()),
                DatabaseConnectionFactory.CreateParam("@ModelId", SqlDbType.Int, pModel),
                DatabaseConnectionFactory.CreateParam("@NewDailyRentalRate", SqlDbType.Decimal, pDaily),
                DatabaseConnectionFactory.CreateParam("@NewHourlyRentalRate", SqlDbType.Decimal, pHourly),
                DatabaseConnectionFactory.CreateParam("@UnitId", SqlDbType.Int, pUnit),
                DatabaseConnectionFactory.CreateParam("@JustificationReason", SqlDbType.NVarChar, justificationReason.Trim())
            );
        }

        #endregion
    }
}
