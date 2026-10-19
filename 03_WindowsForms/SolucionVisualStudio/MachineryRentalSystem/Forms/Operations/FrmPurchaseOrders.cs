using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using MachineryRentalSystem.Data.Repositories;
using MachineryRentalSystem.Services;
using MachineryRentalSystem.Utils.Helpers;

namespace MachineryRentalSystem.Forms.Operations
{
    /// <summary>
    /// Formulario operativo transaccional para la emisión de Órdenes de Compra a Proveedores de Maquinaria (Maestro-Detalle).
    /// Controla el flujo transaccional de estados ('Pending' -> 'Approved' -> 'Received' / 'Cancelled'),
    /// desglose de impuestos (IVA 16%), registro de partidas y control de inventario en almacén.
    /// </summary>
    public sealed class FrmPurchaseOrders : Form
    {
        private static readonly CultureInfo EsMxCulture = new("es-MX");

        private readonly PurchaseOrderRepository _purchaseRepo;
        private readonly SupplierRepository _supplierRepo;
        private readonly CatalogRepository _catalogRepo;
        private readonly EmployeeRepository _employeeRepo;
        private readonly MachineryRepository _machineryRepo;

        // Entradas del Encabezado (Maestro)
        private TextBox _txtPurchaseFolio = null!;
        private ComboBox _cboSupplier = null!;
        private ComboBox _cboBranch = null!;
        private ComboBox _cboBuyer = null!;
        private ComboBox _cboPaymentMethod = null!;
        private DateTimePicker _dtpExpectedDelivery = null!;
        private TextBox _txtNotes = null!;
        private Button _btnCreatePurchaseOrder = null!;

        // Entradas del Detalle (Partidas de Modelos de Maquinaria)
        private ComboBox _cboModel = null!;
        private NumericUpDown _nudOrderedQuantity = null!;
        private NumericUpDown _nudUnitCost = null!;
        private NumericUpDown _nudTaxRatePct = null!;
        private Button _btnAddDetailLine = null!;

        // Botones de Transición de Estado del Ciclo de Adquisiciones
        private Button _btnApproveOrder = null!;
        private Button _btnReceiveOrder = null!;
        private Button _btnCancelOrder = null!;

        // Grillas Maestro-Detalle y Filtros
        private ComboBox _cboStatusFilter = null!;
        private Button _btnRefresh = null!;
        private Button _btnExportCsv = null!;
        private DataGridView _dgvPurchaseOrders = null!;
        private DataGridView _dgvPurchaseDetails = null!;

        // Indicador de Totales Financieros de la Orden Seleccionada
        private Label _lblFinancialSummary = null!;

        public FrmPurchaseOrders(
            PurchaseOrderRepository? purchaseRepo = null,
            SupplierRepository? supplierRepo = null,
            CatalogRepository? catalogRepo = null,
            EmployeeRepository? employeeRepo = null,
            MachineryRepository? machineryRepo = null)
        {
            _purchaseRepo = purchaseRepo ?? new PurchaseOrderRepository();
            _supplierRepo = supplierRepo ?? new SupplierRepository();
            _catalogRepo = catalogRepo ?? new CatalogRepository();
            _employeeRepo = employeeRepo ?? new EmployeeRepository();
            _machineryRepo = machineryRepo ?? new MachineryRepository();

            InitializeComponent();
            LoadCatalogs();
            GenerateNextFolio();
            ApplySecurityPermissions();
            LoadPurchaseOrders();
        }

        private void InitializeComponent()
        {
            Text = "Órdenes de Compra de Maquinaria y Aditamentos a Proveedores (Maestro-Detalle) — MachineryRentalDB";
            Size = new Size(1300, 850);
            MinimumSize = new Size(1100, 750);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9.25f, FontStyle.Regular);
            BackColor = GridViewStyler.CorporateSurfaceLight;

            // 1. Encabezado Corporativo
            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 65,
                BackColor = GridViewStyler.CorporateDarkNavy,
                Padding = new Padding(20, 10, 20, 10)
            };

            var lblTitle = new Label
            {
                Text = "Órdenes de Compra de Maquinaria y Aditamentos (Maestro-Detalle)",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 8)
            };

            var lblSubtitle = new Label
            {
                Text = "Gestión de adquisiciones a proveedores, partidas por modelo, ciclo de aprobación (Pending -> Approved -> Received) e IVA",
                ForeColor = Color.FromArgb(200, 215, 235),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                AutoSize = true,
                Location = new Point(18, 35)
            };

            headerPanel.Controls.Add(lblTitle);
            headerPanel.Controls.Add(lblSubtitle);

            // 2. Contenedor Principal Dividido: Superior (Formularios) / Inferior (Grillas)
            var splitMain = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterDistance = 440,
                Padding = new Padding(10)
            };

            // SECCIÓN SUPERIOR: Panel Izquierdo (Encabezado de Compra) / Panel Derecho (Partidas y Acciones de Estatus)
            var topPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(0)
            };
            topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

            // Columna 1 Superior: Encabezado de la Orden de Compra
            var grpHeader = new GroupBox
            {
                Text = "Creación de Encabezado de Orden de Compra",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                Padding = new Padding(12)
            };

            var tlpHeader = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 7,
                Font = new Font("Segoe UI", 9f, FontStyle.Regular)
            };
            tlpHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150f));
            tlpHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            for (int r = 0; r < 7; r++)
                tlpHeader.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));

            // Fila 0: Folio de Compra
            tlpHeader.Controls.Add(new Label { Text = "Folio Orden Compra:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 0);
            _txtPurchaseFolio = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9f, FontStyle.Bold), MaxLength = 25 };
            tlpHeader.Controls.Add(_txtPurchaseFolio, 1, 0);

            // Fila 1: Proveedor
            tlpHeader.Controls.Add(new Label { Text = "Proveedor:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 1);
            _cboSupplier = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            tlpHeader.Controls.Add(_cboSupplier, 1, 1);

            // Fila 2: Sucursal Receptora
            tlpHeader.Controls.Add(new Label { Text = "Sucursal Destino:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 2);
            _cboBranch = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            tlpHeader.Controls.Add(_cboBranch, 1, 2);

            // Fila 3: Comprador y Forma de Pago
            tlpHeader.Controls.Add(new Label { Text = "Comprador / Pago:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 3);
            var pnlBuyerPay = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            pnlBuyerPay.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));
            pnlBuyerPay.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));
            _cboBuyer = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            _cboPaymentMethod = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            pnlBuyerPay.Controls.Add(_cboBuyer, 0, 0);
            pnlBuyerPay.Controls.Add(_cboPaymentMethod, 1, 0);
            tlpHeader.Controls.Add(pnlBuyerPay, 1, 3);

            // Fila 4: Fecha de Entrega Estimada
            tlpHeader.Controls.Add(new Label { Text = "Fecha Entrega Estimada:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 4);
            _dtpExpectedDelivery = new DateTimePicker { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(15) };
            tlpHeader.Controls.Add(_dtpExpectedDelivery, 1, 4);

            // Fila 5: Notas / Observaciones
            tlpHeader.Controls.Add(new Label { Text = "Notas / Condiciones:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 5);
            _txtNotes = new TextBox { Dock = DockStyle.Fill, MaxLength = 250, Text = "Adquisición de maquinaria nueva con garantía directa de fábrica" };
            tlpHeader.Controls.Add(_txtNotes, 1, 5);

            // Fila 6: Botón Crear Encabezado
            var pnlCreateBtn = new Panel { Dock = DockStyle.Fill };
            _btnCreatePurchaseOrder = GridViewStyler.CreateActionButton("Crear Encabezado de Orden de Compra", GridViewStyler.CorporateSuccessGreen, 300, 32);
            _btnCreatePurchaseOrder.Click += OnCreatePurchaseOrderClicked;
            pnlCreateBtn.Controls.Add(_btnCreatePurchaseOrder);
            tlpHeader.Controls.Add(pnlCreateBtn, 1, 6);

            grpHeader.Controls.Add(tlpHeader);
            topPanel.Controls.Add(grpHeader, 0, 0);

            // Columna 2 Superior: Partidas de la Orden y Botonera de Estado
            var pnlRightTop = new Panel { Dock = DockStyle.Fill, Padding = new Padding(6, 0, 0, 0) };

            var grpDetails = new GroupBox
            {
                Text = "Partidas de Maquinaria y Transiciones de Estado",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                Padding = new Padding(12)
            };

            var tlpDetails = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 6,
                Font = new Font("Segoe UI", 9f, FontStyle.Regular)
            };
            tlpDetails.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140f));
            tlpDetails.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            for (int r = 0; r < 6; r++)
                tlpDetails.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));

            // Fila 0: Modelo de Maquinaria
            tlpDetails.Controls.Add(new Label { Text = "Modelo Maquinaria:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 0);
            _cboModel = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            tlpDetails.Controls.Add(_cboModel, 1, 0);

            // Fila 1: Cantidad Ordenada
            tlpDetails.Controls.Add(new Label { Text = "Cantidad Unidades:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 1);
            _nudOrderedQuantity = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 1, Maximum = 100, Value = 1 };
            tlpDetails.Controls.Add(_nudOrderedQuantity, 1, 1);

            // Fila 2: Costo Unitario e IVA %
            tlpDetails.Controls.Add(new Label { Text = "Costo Unit. ($) / IVA %:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 2);
            var pnlCostTax = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            pnlCostTax.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65f));
            pnlCostTax.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));
            _nudUnitCost = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 100m, Maximum = 20000000m, DecimalPlaces = 2, Value = 250000.00m };
            _nudTaxRatePct = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 0m, Maximum = 50m, DecimalPlaces = 2, Value = 16.00m };
            pnlCostTax.Controls.Add(_nudUnitCost, 0, 0);
            pnlCostTax.Controls.Add(_nudTaxRatePct, 1, 0);
            tlpDetails.Controls.Add(pnlCostTax, 1, 2);

            // Fila 3: Botón Agregar Partida
            var pnlAddLineBtn = new Panel { Dock = DockStyle.Fill };
            _btnAddDetailLine = GridViewStyler.CreateActionButton("Agregar Línea a Orden de Compra", GridViewStyler.CorporatePrimaryBlue, 260, 32);
            _btnAddDetailLine.Click += OnAddDetailLineClicked;
            pnlAddLineBtn.Controls.Add(_btnAddDetailLine);
            tlpDetails.Controls.Add(pnlAddLineBtn, 1, 3);

            // Fila 4: Etiqueta de Transición de Estados
            tlpDetails.Controls.Add(new Label { Text = "Transición de Estado:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 4);
            var flpStatusButtons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
            _btnApproveOrder = GridViewStyler.CreateActionButton("Aprobar Orden", GridViewStyler.CorporatePrimaryBlue, 125, 30);
            _btnApproveOrder.Click += (s, e) => ChangeOrderStatus("Approved");

            _btnReceiveOrder = GridViewStyler.CreateActionButton("Marcar como Recibida", GridViewStyler.CorporateSuccessGreen, 155, 30);
            _btnReceiveOrder.Click += (s, e) => ChangeOrderStatus("Received");

            _btnCancelOrder = GridViewStyler.CreateActionButton("Cancelar Orden", GridViewStyler.CorporateDangerRed, 125, 30);
            _btnCancelOrder.Click += (s, e) => ChangeOrderStatus("Cancelled");

            flpStatusButtons.Controls.Add(_btnApproveOrder);
            flpStatusButtons.Controls.Add(_btnReceiveOrder);
            flpStatusButtons.Controls.Add(_btnCancelOrder);
            tlpDetails.Controls.Add(flpStatusButtons, 1, 4);

            grpDetails.Controls.Add(tlpDetails);
            pnlRightTop.Controls.Add(grpDetails);
            topPanel.Controls.Add(pnlRightTop, 1, 0);

            splitMain.Panel1.Controls.Add(topPanel);

            // SECCIÓN INFERIOR: Maestro-Detalle de Órdenes de Compra y Líneas Adquiridas
            var grpOrdersGrid = new GroupBox
            {
                Text = "Órdenes de Compra Registradas y Partidas Adquiridas (Maestro-Detalle)",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                Padding = new Padding(10)
            };

            var pnlToolBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 38,
                FlowDirection = FlowDirection.LeftToRight
            };

            pnlToolBar.Controls.Add(new Label { Text = "Filtrar por Estado:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(4, 7, 4, 4) });
            _cboStatusFilter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140, Margin = new Padding(4, 4, 10, 4) };
            _cboStatusFilter.Items.AddRange(new object[] { "Todos", "Pending", "Approved", "Received", "Cancelled" });
            _cboStatusFilter.SelectedIndex = 0;
            _cboStatusFilter.SelectedIndexChanged += (s, e) => LoadPurchaseOrders();
            pnlToolBar.Controls.Add(_cboStatusFilter);

            _btnRefresh = GridViewStyler.CreateActionButton("Actualizar", GridViewStyler.CorporatePrimaryBlue, 110, 28);
            _btnRefresh.Click += (s, e) => LoadPurchaseOrders();
            pnlToolBar.Controls.Add(_btnRefresh);

            _btnExportCsv = GridViewStyler.CreateActionButton("Exportar CSV", GridViewStyler.CorporateDarkNavy, 120, 28);
            _btnExportCsv.Click += (s, e) => GridViewStyler.ExportDataGridViewToCsv(_dgvPurchaseOrders, "Ordenes_Compra.csv");
            pnlToolBar.Controls.Add(_btnExportCsv);

            _lblFinancialSummary = new Label
            {
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(15, 7, 4, 4),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                ForeColor = GridViewStyler.CorporatePrimaryBlue,
                Text = "Subtotal: $0.00 | IVA: $0.00 | Total Compra: $0.00 MXN"
            };
            pnlToolBar.Controls.Add(_lblFinancialSummary);

            var splitDetail = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 680,
                Padding = new Padding(0)
            };

            _dgvPurchaseOrders = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvPurchaseOrders, readOnly: true);
            _dgvPurchaseOrders.SelectionChanged += OnOrderSelectionChanged;

            _dgvPurchaseDetails = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvPurchaseDetails, readOnly: true);

            var pnlMasterWrap = new Panel { Dock = DockStyle.Fill };
            pnlMasterWrap.Controls.Add(_dgvPurchaseOrders);
            pnlMasterWrap.Controls.Add(new Label { Dock = DockStyle.Top, Height = 20, Text = "Encabezados de Órdenes de Compra (PurchaseOrderHeaders):", Font = new Font("Segoe UI", 8.25f, FontStyle.Bold) });

            var pnlDetailWrap = new Panel { Dock = DockStyle.Fill };
            pnlDetailWrap.Controls.Add(_dgvPurchaseDetails);
            pnlDetailWrap.Controls.Add(new Label { Dock = DockStyle.Top, Height = 20, Text = "Partidas de Maquinaria y Equipos (PurchaseOrderDetails):", Font = new Font("Segoe UI", 8.25f, FontStyle.Bold) });

            splitDetail.Panel1.Controls.Add(pnlMasterWrap);
            splitDetail.Panel2.Controls.Add(pnlDetailWrap);

            grpOrdersGrid.Controls.Add(splitDetail);
            grpOrdersGrid.Controls.Add(pnlToolBar);

            splitMain.Panel2.Controls.Add(grpOrdersGrid);

            Controls.Add(splitMain);
            Controls.Add(headerPanel);
        }

        private void GenerateNextFolio()
        {
            _txtPurchaseFolio.Text = $"OC-{DateTime.Now:yyyyMMdd}-{DateTime.Now:HHmmss}";
        }

        private void LoadCatalogs()
        {
            try
            {
                // Proveedores
                var dtSuppliers = _supplierRepo.GetSuppliers(onlyActive: true);
                _cboSupplier.DisplayMember = "CompanyName";
                _cboSupplier.ValueMember = "SupplierId";
                _cboSupplier.DataSource = dtSuppliers;

                // Sucursales
                var dtBranches = _catalogRepo.GetBranches(onlyActive: true);
                _cboBranch.DisplayMember = "BranchName";
                _cboBranch.ValueMember = "BranchId";
                _cboBranch.DataSource = dtBranches;

                if (SessionContext.CurrentBranchId > 0)
                {
                    _cboBranch.SelectedValue = SessionContext.CurrentBranchId;
                }

                // Compradores
                var dtBuyers = _employeeRepo.GetEmployees();
                _cboBuyer.DisplayMember = "FullName";
                _cboBuyer.ValueMember = "EmployeeId";
                _cboBuyer.DataSource = dtBuyers;

                if (SessionContext.CurrentEmployeeId > 0)
                {
                    _cboBuyer.SelectedValue = SessionContext.CurrentEmployeeId;
                }

                // Formas de Pago
                var dtPayment = _catalogRepo.GetPaymentMethods(onlyActive: true);
                _cboPaymentMethod.DisplayMember = "MethodName";
                _cboPaymentMethod.ValueMember = "PaymentMethodId";
                _cboPaymentMethod.DataSource = dtPayment;

                // Modelos de Maquinaria
                var dtModels = _machineryRepo.GetMachineryModels(onlyActive: true);
                _cboModel.DisplayMember = "ModelName";
                _cboModel.ValueMember = "ModelId";
                _cboModel.DataSource = dtModels;
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Catálogos de Compra");
            }
        }

        private void OnCreatePurchaseOrderClicked(object? sender, EventArgs e)
        {
            try
            {
                if (!PermissionGuardService.CanManageMaintenanceAndPurchases())
                {
                    ErrorHandler.ShowWarning("El rol actual del usuario no cuenta con privilegios para registrar órdenes de compra.");
                    return;
                }

                if (string.IsNullOrWhiteSpace(_txtPurchaseFolio.Text))
                {
                    ErrorHandler.ShowWarning("Debe especificar un folio de orden de compra.");
                    return;
                }

                if (_cboSupplier.SelectedValue == null)
                {
                    ErrorHandler.ShowWarning("Debe seleccionar un proveedor del catálogo.");
                    return;
                }

                int supplierId = Convert.ToInt32(_cboSupplier.SelectedValue);
                int branchId = _cboBranch.SelectedValue != null ? Convert.ToInt32(_cboBranch.SelectedValue) : SessionContext.CurrentBranchId;
                int buyerId = _cboBuyer.SelectedValue != null ? Convert.ToInt32(_cboBuyer.SelectedValue) : SessionContext.CurrentEmployeeId;
                int paymentId = _cboPaymentMethod.SelectedValue != null ? Convert.ToInt32(_cboPaymentMethod.SelectedValue) : 1;

                int newOrderId = _purchaseRepo.CreatePurchaseOrder(
                    purchaseFolio: _txtPurchaseFolio.Text.Trim(),
                    supplierId: supplierId,
                    branchId: branchId,
                    buyerEmployeeId: buyerId,
                    paymentMethodId: paymentId,
                    expectedDeliveryDate: _dtpExpectedDelivery.Value.Date,
                    notes: _txtNotes.Text.Trim());

                ErrorHandler.ShowInfo(
                    $"Orden de compra aperturada exitosamente con ID #{newOrderId} y Folio '{_txtPurchaseFolio.Text.Trim()}'.\n" +
                    "Proceda ahora a agregar las líneas de modelos y cantidades en la sección de partidas.",
                    "Orden de Compra Creada");

                GenerateNextFolio();
                LoadPurchaseOrders();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Creación de Orden de Compra");
            }
        }

        private void OnAddDetailLineClicked(object? sender, EventArgs e)
        {
            try
            {
                if (!PermissionGuardService.CanManageMaintenanceAndPurchases())
                {
                    ErrorHandler.ShowWarning("El rol actual del usuario no cuenta con privilegios para agregar partidas a órdenes de compra.");
                    return;
                }

                if (_dgvPurchaseOrders.CurrentRow == null || _dgvPurchaseOrders.CurrentRow.DataBoundItem is not DataRowView orderRow)
                {
                    ErrorHandler.ShowWarning("Debe seleccionar una orden de compra en la grilla inferior antes de agregar partidas.");
                    return;
                }

                int orderId = Convert.ToInt32(orderRow["PurchaseOrderId"]);
                string status = orderRow["OrderStatus"]?.ToString() ?? string.Empty;

                if (!string.Equals(status, "Pending", StringComparison.OrdinalIgnoreCase))
                {
                    ErrorHandler.ShowWarning($"No es posible agregar líneas a una orden de compra en estado '{status}'. Sólo se permite en estado 'Pending'.");
                    return;
                }

                if (_cboModel.SelectedValue == null)
                {
                    ErrorHandler.ShowWarning("Debe seleccionar un modelo de maquinaria.");
                    return;
                }

                int modelId = Convert.ToInt32(_cboModel.SelectedValue);
                int qty = (int)_nudOrderedQuantity.Value;
                decimal unitCost = _nudUnitCost.Value;
                decimal taxRate = _nudTaxRatePct.Value;

                int detailId = _purchaseRepo.AddPurchaseOrderDetail(
                    purchaseOrderId: orderId,
                    modelId: modelId,
                    orderedQuantity: qty,
                    unitCost: unitCost,
                    taxRatePct: taxRate);

                ErrorHandler.ShowInfo(
                    $"Partida de compra agregada exitosamente con ID #{detailId}.\nTotales de la orden #{orderId} recalculados con IVA.",
                    "Partida Agregada");

                LoadPurchaseOrders();
                LoadOrderDetails(orderId);
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Adición de Partida a Orden de Compra");
            }
        }

        private void ChangeOrderStatus(string newStatus)
        {
            try
            {
                if (!PermissionGuardService.CanManageMaintenanceAndPurchases())
                {
                    ErrorHandler.ShowWarning("El rol actual del usuario no cuenta con privilegios para modificar el estado de órdenes de compra.");
                    return;
                }

                if (_dgvPurchaseOrders.CurrentRow == null || _dgvPurchaseOrders.CurrentRow.DataBoundItem is not DataRowView orderRow)
                {
                    ErrorHandler.ShowWarning("Debe seleccionar una orden de compra de la grilla inferior.");
                    return;
                }

                int orderId = Convert.ToInt32(orderRow["PurchaseOrderId"]);
                string currentStatus = orderRow["OrderStatus"]?.ToString() ?? string.Empty;

                if (string.Equals(currentStatus, newStatus, StringComparison.OrdinalIgnoreCase))
                {
                    ErrorHandler.ShowWarning($"La orden ya se encuentra en estado '{newStatus}'.");
                    return;
                }

                if (string.Equals(currentStatus, "Received", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(currentStatus, "Cancelled", StringComparison.OrdinalIgnoreCase))
                {
                    ErrorHandler.ShowWarning($"Una orden en estado final '{currentStatus}' no puede cambiar de estatus.");
                    return;
                }

                if (!ErrorHandler.ConfirmAction(
                    $"¿Confirma cambiar el estado de la orden de compra #{orderId} de '{currentStatus}' a '{newStatus}'?",
                    "Confirmar Cambio de Estado"))
                {
                    return;
                }

                _purchaseRepo.UpdatePurchaseOrderStatus(orderId, newStatus);

                string receiveNotice = string.Equals(newStatus, "Received", StringComparison.OrdinalIgnoreCase)
                    ? "\nSe ha asentado la fecha de recepción en almacén y actualizado las cantidades recibidas en las partidas."
                    : string.Empty;

                ErrorHandler.ShowInfo(
                    $"Estado de orden de compra #{orderId} actualizado a '{newStatus}'.{receiveNotice}",
                    "Estado Actualizado");

                LoadPurchaseOrders();
                LoadOrderDetails(orderId);
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Transición de Estado de Compra");
            }
        }

        private void LoadPurchaseOrders()
        {
            try
            {
                string? statusFilter = _cboStatusFilter.SelectedItem?.ToString();
                int? branchId = SessionContext.CurrentBranchId > 0 ? SessionContext.CurrentBranchId : null;

                var dt = _purchaseRepo.GetPurchaseOrders(branchId, statusFilter);
                _dgvPurchaseOrders.DataSource = dt;

                if (_dgvPurchaseOrders.Columns.Contains("PurchaseOrderId"))
                    _dgvPurchaseOrders.Columns["PurchaseOrderId"].HeaderText = "ID";
                if (_dgvPurchaseOrders.Columns.Contains("PurchaseFolio"))
                    _dgvPurchaseOrders.Columns["PurchaseFolio"].HeaderText = "Folio Compra";
                if (_dgvPurchaseOrders.Columns.Contains("SupplierCompanyName"))
                    _dgvPurchaseOrders.Columns["SupplierCompanyName"].HeaderText = "Proveedor";
                if (_dgvPurchaseOrders.Columns.Contains("BranchName"))
                    _dgvPurchaseOrders.Columns["BranchName"].HeaderText = "Sucursal";
                if (_dgvPurchaseOrders.Columns.Contains("BuyerFullName"))
                    _dgvPurchaseOrders.Columns["BuyerFullName"].HeaderText = "Comprador";
                if (_dgvPurchaseOrders.Columns.Contains("OrderStatus"))
                    _dgvPurchaseOrders.Columns["OrderStatus"].HeaderText = "Estado";
                if (_dgvPurchaseOrders.Columns.Contains("OrderDate"))
                    _dgvPurchaseOrders.Columns["OrderDate"].HeaderText = "Fecha Orden";
                if (_dgvPurchaseOrders.Columns.Contains("ExpectedDeliveryDate"))
                    _dgvPurchaseOrders.Columns["ExpectedDeliveryDate"].HeaderText = "F. Estimada";
                if (_dgvPurchaseOrders.Columns.Contains("ReceivedDate"))
                    _dgvPurchaseOrders.Columns["ReceivedDate"].HeaderText = "F. Recibida";
                if (_dgvPurchaseOrders.Columns.Contains("SubtotalAmount"))
                {
                    _dgvPurchaseOrders.Columns["SubtotalAmount"].HeaderText = "Subtotal";
                    _dgvPurchaseOrders.Columns["SubtotalAmount"].DefaultCellStyle.Format = "C2";
                }
                if (_dgvPurchaseOrders.Columns.Contains("TaxAmount"))
                {
                    _dgvPurchaseOrders.Columns["TaxAmount"].HeaderText = "IVA";
                    _dgvPurchaseOrders.Columns["TaxAmount"].DefaultCellStyle.Format = "C2";
                }
                if (_dgvPurchaseOrders.Columns.Contains("TotalPurchaseAmount"))
                {
                    _dgvPurchaseOrders.Columns["TotalPurchaseAmount"].HeaderText = "Total Compra";
                    _dgvPurchaseOrders.Columns["TotalPurchaseAmount"].DefaultCellStyle.Format = "C2";
                }

                string[] hiddenCols = { "SupplierId", "SupplierCode", "SupplierTaxId", "BranchId", "BranchCode", "BuyerEmployeeId", "PaymentMethodId", "PaymentMethodName", "Notes" };
                foreach (var col in hiddenCols)
                {
                    if (_dgvPurchaseOrders.Columns.Contains(col))
                        _dgvPurchaseOrders.Columns[col].Visible = false;
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Órdenes de Compra");
            }
        }

        private void OnOrderSelectionChanged(object? sender, EventArgs e)
        {
            if (_dgvPurchaseOrders.CurrentRow != null && _dgvPurchaseOrders.CurrentRow.DataBoundItem is DataRowView rowView)
            {
                int orderId = Convert.ToInt32(rowView["PurchaseOrderId"]);
                LoadOrderDetails(orderId);

                decimal subtotal = Convert.ToDecimal(rowView["SubtotalAmount"]);
                decimal tax = Convert.ToDecimal(rowView["TaxAmount"]);
                decimal total = Convert.ToDecimal(rowView["TotalPurchaseAmount"]);

                _lblFinancialSummary.Text = $"Subtotal: {MetricUnitFormatter.FormatCurrency(subtotal)} | IVA: {MetricUnitFormatter.FormatCurrency(tax)} | Total Compra: {MetricUnitFormatter.FormatCurrency(total)}";

                string status = rowView["OrderStatus"]?.ToString() ?? string.Empty;
                bool isPending = string.Equals(status, "Pending", StringComparison.OrdinalIgnoreCase);
                bool isApproved = string.Equals(status, "Approved", StringComparison.OrdinalIgnoreCase);

                bool canManage = PermissionGuardService.CanManageMaintenanceAndPurchases();
                _btnAddDetailLine.Enabled = isPending && canManage;
                _btnApproveOrder.Enabled = isPending && canManage;
                _btnReceiveOrder.Enabled = isApproved && canManage;
                _btnCancelOrder.Enabled = (isPending || isApproved) && canManage;
            }
            else
            {
                _dgvPurchaseDetails.DataSource = null;
                _lblFinancialSummary.Text = "Subtotal: $0.00 | IVA: $0.00 | Total Compra: $0.00 MXN";
            }
        }

        private void LoadOrderDetails(int purchaseOrderId)
        {
            try
            {
                var dtDetails = _purchaseRepo.GetPurchaseOrderDetails(purchaseOrderId);
                _dgvPurchaseDetails.DataSource = dtDetails;

                if (_dgvPurchaseDetails.Columns.Contains("PurchaseDetailId"))
                    _dgvPurchaseDetails.Columns["PurchaseDetailId"].HeaderText = "Partida #";
                if (_dgvPurchaseDetails.Columns.Contains("ModelCode"))
                    _dgvPurchaseDetails.Columns["ModelCode"].HeaderText = "Cód. Modelo";
                if (_dgvPurchaseDetails.Columns.Contains("ModelName"))
                    _dgvPurchaseDetails.Columns["ModelName"].HeaderText = "Modelo";
                if (_dgvPurchaseDetails.Columns.Contains("OrderedQuantity"))
                    _dgvPurchaseDetails.Columns["OrderedQuantity"].HeaderText = "Cant. Ordenada";
                if (_dgvPurchaseDetails.Columns.Contains("ReceivedQuantity"))
                    _dgvPurchaseDetails.Columns["ReceivedQuantity"].HeaderText = "Cant. Recibida";
                if (_dgvPurchaseDetails.Columns.Contains("UnitCost"))
                {
                    _dgvPurchaseDetails.Columns["UnitCost"].HeaderText = "Costo Unit.";
                    _dgvPurchaseDetails.Columns["UnitCost"].DefaultCellStyle.Format = "C2";
                }
                if (_dgvPurchaseDetails.Columns.Contains("TaxRatePercentage"))
                {
                    _dgvPurchaseDetails.Columns["TaxRatePercentage"].HeaderText = "IVA %";
                    _dgvPurchaseDetails.Columns["TaxRatePercentage"].DefaultCellStyle.Format = "N2";
                }
                if (_dgvPurchaseDetails.Columns.Contains("LineSubtotal"))
                {
                    _dgvPurchaseDetails.Columns["LineSubtotal"].HeaderText = "Subtotal";
                    _dgvPurchaseDetails.Columns["LineSubtotal"].DefaultCellStyle.Format = "C2";
                }
                if (_dgvPurchaseDetails.Columns.Contains("LineTotal"))
                {
                    _dgvPurchaseDetails.Columns["LineTotal"].HeaderText = "Total Línea";
                    _dgvPurchaseDetails.Columns["LineTotal"].DefaultCellStyle.Format = "C2";
                }

                string[] hiddenCols = { "PurchaseOrderId", "ModelId", "PowerSource", "OperatingWeightKg" };
                foreach (var col in hiddenCols)
                {
                    if (_dgvPurchaseDetails.Columns.Contains(col))
                        _dgvPurchaseDetails.Columns[col].Visible = false;
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Partidas de Compra");
            }
        }

        private void ApplySecurityPermissions()
        {
            bool canManage = PermissionGuardService.CanManageMaintenanceAndPurchases();
            _btnCreatePurchaseOrder.Enabled = canManage;
            _btnAddDetailLine.Enabled = canManage;
            _btnApproveOrder.Enabled = canManage;
            _btnReceiveOrder.Enabled = canManage;
            _btnCancelOrder.Enabled = canManage;
        }
    }
}
