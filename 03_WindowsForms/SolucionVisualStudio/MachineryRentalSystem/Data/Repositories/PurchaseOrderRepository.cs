using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;

namespace MachineryRentalSystem.Data.Repositories
{
    /// <summary>
    /// Repositorio de acceso a datos para gestión de órdenes de compra a proveedores,
    /// adquisición de nueva maquinaria y recepción de embarques.
    /// </summary>
    public sealed class PurchaseOrderRepository
    {
        /// <summary>
        /// Obtiene el catálogo de órdenes de compra con datos de proveedor, sucursal, comprador y método de pago.
        /// </summary>
        public DataTable GetPurchaseOrders(int? branchId = null, string? statusFilter = null)
        {
            var sql = @"
                SELECT 
                    poh.PurchaseOrderId,
                    poh.PurchaseFolio,
                    poh.SupplierId,
                    s.SupplierCode,
                    s.CompanyName AS SupplierCompanyName,
                    s.TaxId AS SupplierTaxId,
                    poh.BranchId,
                    b.BranchCode,
                    b.BranchName,
                    poh.BuyerEmployeeId,
                    e.FirstName + ' ' + e.LastName AS BuyerFullName,
                    poh.PaymentMethodId,
                    pm.MethodName AS PaymentMethodName,
                    poh.OrderDate,
                    poh.ExpectedDeliveryDate,
                    poh.ReceivedDate,
                    poh.SubtotalAmount,
                    poh.TaxAmount,
                    poh.TotalPurchaseAmount,
                    poh.OrderStatus,
                    poh.Notes
                FROM dbo.PurchaseOrderHeaders poh
                INNER JOIN dbo.Suppliers s ON poh.SupplierId = s.SupplierId
                INNER JOIN dbo.Branches b ON poh.BranchId = b.BranchId
                INNER JOIN dbo.Employees e ON poh.BuyerEmployeeId = e.EmployeeId
                INNER JOIN dbo.PaymentMethods pm ON poh.PaymentMethodId = pm.PaymentMethodId
                WHERE 1 = 1 ";

            var parameters = new List<SqlParameter>();

            if (branchId.HasValue && branchId.Value > 0)
            {
                sql += " AND poh.BranchId = @BranchId ";
                parameters.Add(DatabaseConnectionFactory.CreateParam("@BranchId", SqlDbType.Int, branchId.Value));
            }

            if (!string.IsNullOrWhiteSpace(statusFilter) && !string.Equals(statusFilter, "Todos", StringComparison.OrdinalIgnoreCase))
            {
                sql += " AND poh.OrderStatus = @OrderStatus ";
                parameters.Add(DatabaseConnectionFactory.CreateParam("@OrderStatus", SqlDbType.VarChar, statusFilter));
            }

            sql += " ORDER BY poh.PurchaseOrderId DESC;";

            return DatabaseConnectionFactory.ExecuteDataTable(sql, CommandType.Text, parameters.ToArray());
        }

        /// <summary>
        /// Obtiene los conceptos de modelos de maquinaria incluidos en una orden de compra.
        /// </summary>
        public DataTable GetPurchaseOrderDetails(int purchaseOrderId)
        {
            const string sql = @"
                SELECT 
                    d.PurchaseDetailId,
                    d.PurchaseOrderId,
                    d.ModelId,
                    m.ModelCode,
                    m.ModelName,
                    m.PowerSource,
                    m.OperatingWeightKg,
                    d.OrderedQuantity,
                    d.ReceivedQuantity,
                    d.UnitCost,
                    d.TaxRatePercentage,
                    d.LineSubtotal,
                    d.LineTotal
                FROM dbo.PurchaseOrderDetails d
                INNER JOIN dbo.MachineryModels m ON d.ModelId = m.ModelId
                WHERE d.PurchaseOrderId = @PurchaseOrderId
                ORDER BY d.PurchaseDetailId ASC;";

            var param = DatabaseConnectionFactory.CreateParam("@PurchaseOrderId", SqlDbType.Int, purchaseOrderId);
            return DatabaseConnectionFactory.ExecuteDataTable(sql, CommandType.Text, param);
        }

        /// <summary>
        /// Crea un nuevo encabezado de orden de compra a proveedor.
        /// </summary>
        public int CreatePurchaseOrder(
            string purchaseFolio,
            int supplierId,
            int branchId,
            int buyerEmployeeId,
            int paymentMethodId,
            DateTime expectedDeliveryDate,
            string? notes)
        {
            const string sql = @"
                INSERT INTO dbo.PurchaseOrderHeaders (
                    PurchaseFolio,
                    SupplierId,
                    BranchId,
                    BuyerEmployeeId,
                    PaymentMethodId,
                    OrderDate,
                    ExpectedDeliveryDate,
                    ReceivedDate,
                    SubtotalAmount,
                    TaxAmount,
                    TotalPurchaseAmount,
                    OrderStatus,
                    Notes
                )
                VALUES (
                    @PurchaseFolio,
                    @SupplierId,
                    @BranchId,
                    @BuyerEmployeeId,
                    @PaymentMethodId,
                    SYSDATETIME(),
                    @ExpectedDeliveryDate,
                    NULL,
                    0.00,
                    0.00,
                    0.00,
                    'Pending',
                    @Notes
                );

                SELECT SCOPE_IDENTITY();";

            var pFolio = DatabaseConnectionFactory.CreateParam("@PurchaseFolio", SqlDbType.VarChar, purchaseFolio);
            var pSupp = DatabaseConnectionFactory.CreateParam("@SupplierId", SqlDbType.Int, supplierId);
            var pBranch = DatabaseConnectionFactory.CreateParam("@BranchId", SqlDbType.Int, branchId);
            var pBuyer = DatabaseConnectionFactory.CreateParam("@BuyerEmployeeId", SqlDbType.Int, buyerEmployeeId);
            var pPay = DatabaseConnectionFactory.CreateParam("@PaymentMethodId", SqlDbType.Int, paymentMethodId);
            var pExp = DatabaseConnectionFactory.CreateParam("@ExpectedDeliveryDate", SqlDbType.Date, expectedDeliveryDate.Date);
            var pNotes = DatabaseConnectionFactory.CreateParam("@Notes", SqlDbType.NVarChar, (object?)notes ?? DBNull.Value);

            var result = DatabaseConnectionFactory.ExecuteScalar(
                sql,
                CommandType.Text,
                pFolio, pSupp, pBranch, pBuyer, pPay, pExp, pNotes);

            return result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;
        }

        /// <summary>
        /// Agrega un modelo de maquinaria y cantidad a una orden de compra, recalculando
        /// automáticamente los montos de subtotal, IVA y total de la orden.
        /// </summary>
        public int AddPurchaseOrderDetail(
            int purchaseOrderId,
            int modelId,
            int orderedQuantity,
            decimal unitCost,
            decimal taxRatePct = 16.00m)
        {
            const string sql = @"
                DECLARE @LineSubtotal DECIMAL(18,2) = ROUND(@OrderedQuantity * @UnitCost, 2);
                DECLARE @LineTotal DECIMAL(18,2) = ROUND(@LineSubtotal * (1.0 + (@TaxRatePct / 100.0)), 2);

                INSERT INTO dbo.PurchaseOrderDetails (
                    PurchaseOrderId,
                    ModelId,
                    OrderedQuantity,
                    ReceivedQuantity,
                    UnitCost,
                    TaxRatePercentage,
                    LineSubtotal,
                    LineTotal
                )
                VALUES (
                    @PurchaseOrderId,
                    @ModelId,
                    @OrderedQuantity,
                    0,
                    @UnitCost,
                    @TaxRatePct,
                    @LineSubtotal,
                    @LineTotal
                );

                DECLARE @NewDetailId INT = SCOPE_IDENTITY();

                UPDATE dbo.PurchaseOrderHeaders
                SET SubtotalAmount = (
                    SELECT ISNULL(SUM(LineSubtotal), 0.00) 
                    FROM dbo.PurchaseOrderDetails 
                    WHERE PurchaseOrderId = @PurchaseOrderId
                ),
                TaxAmount = (
                    SELECT ISNULL(SUM(LineTotal - LineSubtotal), 0.00) 
                    FROM dbo.PurchaseOrderDetails 
                    WHERE PurchaseOrderId = @PurchaseOrderId
                ),
                TotalPurchaseAmount = (
                    SELECT ISNULL(SUM(LineTotal), 0.00) 
                    FROM dbo.PurchaseOrderDetails 
                    WHERE PurchaseOrderId = @PurchaseOrderId
                )
                WHERE PurchaseOrderId = @PurchaseOrderId;

                SELECT @NewDetailId;";

            var pOrder = DatabaseConnectionFactory.CreateParam("@PurchaseOrderId", SqlDbType.Int, purchaseOrderId);
            var pModel = DatabaseConnectionFactory.CreateParam("@ModelId", SqlDbType.Int, modelId);
            var pQty = DatabaseConnectionFactory.CreateParam("@OrderedQuantity", SqlDbType.Int, orderedQuantity);
            var pCost = DatabaseConnectionFactory.CreateParam("@UnitCost", SqlDbType.Decimal, unitCost);
            var pTax = DatabaseConnectionFactory.CreateParam("@TaxRatePct", SqlDbType.Decimal, taxRatePct);

            var result = DatabaseConnectionFactory.ExecuteScalar(sql, CommandType.Text, pOrder, pModel, pQty, pCost, pTax);
            return result != null && result != DBNull.Value ? Convert.ToInt32(result) : 0;
        }

        /// <summary>
        /// Modifica el estatus de la orden de compra ('Approved', 'Received', 'Cancelled').
        /// Si se marca como Received, asienta la fecha de recepción y actualiza ReceivedQuantity en detalles.
        /// </summary>
        public void UpdatePurchaseOrderStatus(int purchaseOrderId, string newStatus)
        {
            string sql;
            if (string.Equals(newStatus, "Received", StringComparison.OrdinalIgnoreCase))
            {
                sql = @"
                    UPDATE dbo.PurchaseOrderHeaders
                    SET OrderStatus = @NewStatus,
                        ReceivedDate = CAST(SYSDATETIME() AS DATE)
                    WHERE PurchaseOrderId = @PurchaseOrderId;

                    UPDATE dbo.PurchaseOrderDetails
                    SET ReceivedQuantity = OrderedQuantity
                    WHERE PurchaseOrderId = @PurchaseOrderId;";
            }
            else
            {
                sql = @"
                    UPDATE dbo.PurchaseOrderHeaders
                    SET OrderStatus = @NewStatus
                    WHERE PurchaseOrderId = @PurchaseOrderId;";
            }

            var pOrder = DatabaseConnectionFactory.CreateParam("@PurchaseOrderId", SqlDbType.Int, purchaseOrderId);
            var pStatus = DatabaseConnectionFactory.CreateParam("@NewStatus", SqlDbType.VarChar, newStatus);

            DatabaseConnectionFactory.ExecuteNonQuery(sql, CommandType.Text, pOrder, pStatus);
        }
    }
}
