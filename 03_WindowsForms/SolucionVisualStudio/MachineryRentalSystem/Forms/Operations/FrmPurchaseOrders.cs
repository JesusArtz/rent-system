using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MachineryRentalSystem.Data.Repositories;
using MachineryRentalSystem.Services;
using MachineryRentalSystem.Utils.Helpers;

namespace MachineryRentalSystem.Forms.Operations
{
    /// <summary>
    /// Emisión y seguimiento de Órdenes de Compra de maquinaria y aditamentos (Maestro-Detalle),
    /// con flujo de aprobación (Pendiente → Aprobada → Recibida / Cancelada) y desglose de IVA.
    /// </summary>
    public sealed class FrmPurchaseOrders : Form
    {
        private readonly PurchaseOrderRepository _purchaseRepo;
        private readonly SupplierRepository _supplierRepo;
        private readonly CatalogRepository _catalogRepo;
        private readonly EmployeeRepository _employeeRepo;
        private readonly MachineryRepository _machineryRepo;
        private readonly ToolTip _toolTip = new();

        // Nueva orden
        private TextBox _txtPurchaseFolio = null!;
        private ComboBox _cboSupplier = null!;
        private ComboBox _cboBranch = null!;
        private ComboBox _cboBuyer = null!;
        private ComboBox _cboPaymentMethod = null!;
        private DateTimePicker _dtpExpectedDelivery = null!;
        private TextBox _txtNotes = null!;
        private Button _btnCreatePurchaseOrder = null!;

        // Partidas y flujo de estado
        private Panel _selectedOrderBanner = null!;
        private Label _lblSelectedOrderContext = null!;
        private ComboBox _cboModel = null!;
        private NumericUpDown _nudOrderedQuantity = null!;
        private NumericUpDown _nudUnitCost = null!;
        private NumericUpDown _nudTaxRatePct = null!;
        private Label _lblLinePreview = null!;
        private Button _btnAddDetailLine = null!;

        private Button _btnApproveOrder = null!;
        private Button _btnReceiveOrder = null!;
        private Button _btnCancelOrder = null!;

        // Grillas y filtros
        private ComboBox _cboStatusFilter = null!;
        private Button _btnRefresh = null!;
        private Button _btnExportCsv = null!;
        private DataGridView _dgvPurchaseOrders = null!;
        private DataGridView _dgvPurchaseDetails = null!;
        private Label _lblFinancialSummary = null!;
        private Label _lblOrdersCount = null!;
        private Label _lblDetailsHeader = null!;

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
            UpdateLinePreview();
        }

        private void InitializeComponent()
        {
            UITheme.ConfigureModuleForm(
                this,
                "Órdenes de Compra",
                new Size(1360, 870),
                new Size(1120, 740));

            var headerPanel = UITheme.CreateModuleHeader(
                "Órdenes de Compra a Proveedores",
                "Gestiona adquisiciones de maquinaria nueva, agrega partidas con IVA y controla su ciclo de aprobación y recepción.",
                badgeText: "Adquisiciones");

            var readOnlyBanner = UITheme.CreateReadOnlyNoticeBanner();

            var bodyWrap = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16, 10, 16, 14),
                BackColor = UITheme.CanvasBg
            };

            var splitMain = UITheme.CreateSplitContainer(
                Orientation.Horizontal,
                initialDistance: 440,
                panel1Ratio: 0.56);

            var topGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = UITheme.CanvasBg
            };
            topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48f));
            topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52f));
            topGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            // CARD 1: Nueva Orden de Compra
            var headerCard = UITheme.CreateCard(
                "1. Nueva Orden de Compra",
                out var headerBody,
                subtitle: "La orden se crea en estado Pendiente para agregar sus partidas.",
                accentColor: UITheme.Primary,
                bodyPadding: new Padding(12, 8, 12, 10));
            headerCard.Margin = new Padding(0, 0, 6, 0);

            var headerScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = UITheme.CardBg };

            var tlpHeader = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 272,
                ColumnCount = 2,
                RowCount = 5,
                Padding = new Padding(0, 2, 4, 2)
            };
            tlpHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            tlpHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            for (int r = 0; r < 5; r++)
                tlpHeader.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f));

            _txtPurchaseFolio = new TextBox { Font = UITheme.FontBodyBold, MaxLength = 25 };
            _cboSupplier = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboBranch = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboBuyer = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboPaymentMethod = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _dtpExpectedDelivery = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(15) };
            _txtNotes = new TextBox { MaxLength = 250, PlaceholderText = "Condiciones de garantía, entrega o crédito (opcional)" };

            tlpHeader.Controls.Add(UITheme.CreateStackedField("Folio de compra", _txtPurchaseFolio, required: true), 0, 0);
            tlpHeader.Controls.Add(UITheme.CreateStackedField("Sucursal destino", _cboBranch, required: true), 1, 0);

            var suppField = UITheme.CreateStackedField("Proveedor", _cboSupplier, required: true);
            tlpHeader.Controls.Add(suppField, 0, 1);
            tlpHeader.SetColumnSpan(suppField, 2);

            tlpHeader.Controls.Add(UITheme.CreateStackedField("Comprador responsable", _cboBuyer), 0, 2);
            tlpHeader.Controls.Add(UITheme.CreateStackedField("Forma de pago", _cboPaymentMethod), 1, 2);

            tlpHeader.Controls.Add(UITheme.CreateStackedField("Entrega estimada", _dtpExpectedDelivery), 0, 3);
            tlpHeader.Controls.Add(UITheme.CreateStackedField("Notas y condiciones", _txtNotes), 1, 3);

            _btnCreatePurchaseOrder = UITheme.CreateSuccessButton("Crear Orden de Compra", 240, 36);
            _btnCreatePurchaseOrder.Click += OnCreatePurchaseOrderClicked;
            var createWrap = UITheme.CreateActionGrid(1, _btnCreatePurchaseOrder);
            tlpHeader.Controls.Add(createWrap, 0, 4);
            tlpHeader.SetColumnSpan(createWrap, 2);

            headerScroll.Controls.Add(tlpHeader);
            headerBody.Controls.Add(headerScroll);
            topGrid.Controls.Add(headerCard, 0, 0);

            // CARD 2: Partidas y Flujo de Aprobación
            var detailCard = UITheme.CreateCard(
                "2. Partidas y Flujo de Aprobación",
                out var detailBody,
                subtitle: "Flujo: Pendiente (agregar partidas) → Aprobada → Recibida en almacén.",
                accentColor: UITheme.AccentIndigo,
                bodyPadding: new Padding(12, 8, 12, 10));
            detailCard.Margin = new Padding(6, 0, 0, 0);

            var detailScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = UITheme.CardBg };

            _selectedOrderBanner = UITheme.CreateBanner("Selecciona una orden en la tabla inferior para agregar partidas o cambiar su estado.", BannerKind.Info, out _lblSelectedOrderContext, height: 34);

            var tlpDetails = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 278,
                ColumnCount = 3,
                RowCount = 5,
                Padding = new Padding(0, 6, 4, 2)
            };
            tlpDetails.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28f));
            tlpDetails.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44f));
            tlpDetails.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28f));
            tlpDetails.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f)); // Modelo
            tlpDetails.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f)); // Cant | Costo | IVA %
            tlpDetails.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f)); // Total línea + Botón Agregar
            tlpDetails.RowStyles.Add(new RowStyle(SizeType.Absolute, 26f)); // Divisor Flujo
            tlpDetails.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f)); // Botones Aprobar | Recibir | Cancelar

            _cboModel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _nudOrderedQuantity = new NumericUpDown { Minimum = 1, Maximum = 100, Value = 1 };
            _nudUnitCost = new NumericUpDown { Minimum = 100m, Maximum = 20000000m, DecimalPlaces = 2, Increment = 5000m, ThousandsSeparator = true, Value = 250000.00m };
            _nudTaxRatePct = new NumericUpDown { Minimum = 0m, Maximum = 50m, DecimalPlaces = 2, Value = 16.00m };

            _nudOrderedQuantity.ValueChanged += (_, _) => UpdateLinePreview();
            _nudUnitCost.ValueChanged += (_, _) => UpdateLinePreview();
            _nudTaxRatePct.ValueChanged += (_, _) => UpdateLinePreview();

            _lblLinePreview = new Label
            {
                Text = "Total partida (c/IVA): $290,000.00 MXN",
                Font = UITheme.FontBodyBold,
                ForeColor = UITheme.Primary,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(4, 0, 0, 0)
            };

            _btnAddDetailLine = UITheme.CreatePrimaryButton("+ Agregar Partida", 160, 34);
            _btnAddDetailLine.Dock = DockStyle.Fill;
            _btnAddDetailLine.Margin = new Padding(4, 4, 4, 4);
            _btnAddDetailLine.Click += OnAddDetailLineClicked;

            var flowDivider = UITheme.CreateSectionDivider("Cambiar Estado de la Orden Seleccionada");

            _btnApproveOrder = UITheme.CreatePrimaryButton("Aprobar Orden", 120, 36, _toolTip, "Pasa la orden de Pendiente a Aprobada");
            _btnApproveOrder.Click += (_, _) => ChangeOrderStatus("Approved");

            _btnReceiveOrder = UITheme.CreateSuccessButton("Marcar Recibida", 130, 36, _toolTip, "Registra la recepción física en almacén (requiere estado Aprobada)");
            _btnReceiveOrder.Click += (_, _) => ChangeOrderStatus("Received");

            _btnCancelOrder = UITheme.CreateDangerButton("Cancelar Orden", 120, 36, _toolTip, "Cancela definitivamente la orden");
            _btnCancelOrder.Click += (_, _) => ChangeOrderStatus("Cancelled");

            var statusActionGrid = UITheme.CreateActionGrid(3, _btnApproveOrder, _btnReceiveOrder, _btnCancelOrder);

            var modelField = UITheme.CreateStackedField("Modelo de maquinaria", _cboModel, required: true);
            tlpDetails.Controls.Add(modelField, 0, 0);
            tlpDetails.SetColumnSpan(modelField, 3);

            tlpDetails.Controls.Add(UITheme.CreateStackedField("Cantidad", _nudOrderedQuantity), 0, 1);
            tlpDetails.Controls.Add(UITheme.CreateStackedField("Costo unitario ($)", _nudUnitCost), 1, 1);
            tlpDetails.Controls.Add(UITheme.CreateStackedField("IVA (%)", _nudTaxRatePct), 2, 1);

            tlpDetails.Controls.Add(_lblLinePreview, 0, 2);
            tlpDetails.SetColumnSpan(_lblLinePreview, 2);
            tlpDetails.Controls.Add(_btnAddDetailLine, 2, 2);

            tlpDetails.Controls.Add(flowDivider, 0, 3);
            tlpDetails.SetColumnSpan(flowDivider, 3);

            tlpDetails.Controls.Add(statusActionGrid, 0, 4);
            tlpDetails.SetColumnSpan(statusActionGrid, 3);

            detailScroll.Controls.Add(tlpDetails);
            detailScroll.Controls.Add(_selectedOrderBanner);
            detailBody.Controls.Add(detailScroll);
            topGrid.Controls.Add(detailCard, 1, 0);

            splitMain.Panel1.Controls.Add(topGrid);

            // INFERIOR: Maestro-Detalle de órdenes y partidas
            var ordersCard = UITheme.CreateCard("Órdenes de Compra Registradas y Partidas", out var ordersBody, bodyPadding: new Padding(12, 8, 12, 0));

            var pnlToolBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 42,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 2, 0, 4)
            };

            var lblFilter = UITheme.CreateFieldLabel("Estado:");
            lblFilter.Margin = new Padding(2, 7, 4, 0);

            _cboStatusFilter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 148, Margin = new Padding(0, 3, 10, 0) };
            _cboStatusFilter.Items.AddRange(new object[]
            {
                new ComboOption("Todos", "Todos los estados"),
                new ComboOption("Pending", "Pendiente"),
                new ComboOption("Approved", "Aprobada"),
                new ComboOption("Received", "Recibida"),
                new ComboOption("Cancelled", "Cancelada")
            });
            _cboStatusFilter.SelectedIndex = 0;
            _cboStatusFilter.SelectedIndexChanged += (_, _) => LoadPurchaseOrders();

            _btnRefresh = UITheme.CreatePrimaryButton("Actualizar", 96, 30);
            _btnRefresh.Margin = new Padding(0, 2, 6, 0);
            _btnRefresh.Click += (_, _) => LoadPurchaseOrders();

            _btnExportCsv = UITheme.CreateSecondaryButton("Exportar CSV", 112, 30);
            _btnExportCsv.Margin = new Padding(0, 2, 12, 0);
            _btnExportCsv.Click += (_, _) => GridViewStyler.ExportDataGridViewToCsv(_dgvPurchaseOrders, "Ordenes_Compra.csv");

            _lblFinancialSummary = new Label
            {
                AutoSize = true,
                Margin = new Padding(4, 7, 4, 0),
                Font = UITheme.FontLabel,
                ForeColor = UITheme.Primary,
                Text = "Subtotal: $0.00  ·  IVA: $0.00  ·  Total: $0.00 MXN"
            };

            pnlToolBar.Controls.AddRange(new Control[]
            {
                lblFilter, _cboStatusFilter, _btnRefresh, _btnExportCsv, _lblFinancialSummary
            });

            var splitDetail = UITheme.CreateSplitContainer(
                Orientation.Vertical,
                initialDistance: 720,
                panel1Ratio: 0.62,
                backColor: UITheme.CardBg);

            _dgvPurchaseOrders = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvPurchaseOrders, readOnly: true);
            _dgvPurchaseOrders.SelectionChanged += OnOrderSelectionChanged;

            _dgvPurchaseDetails = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvPurchaseDetails, readOnly: true);

            var pnlMasterWrap = new Panel { Dock = DockStyle.Fill };
            pnlMasterWrap.Controls.Add(_dgvPurchaseOrders);
            pnlMasterWrap.Controls.Add(new Label { Dock = DockStyle.Top, Height = 22, Text = "Órdenes de compra", Font = UITheme.FontLabel, ForeColor = UITheme.TextSecondary });

            var pnlDetailWrap = new Panel { Dock = DockStyle.Fill };
            _lblDetailsHeader = new Label { Dock = DockStyle.Top, Height = 22, Text = "Partidas de la orden seleccionada", Font = UITheme.FontLabel, ForeColor = UITheme.Primary };
            pnlDetailWrap.Controls.Add(_dgvPurchaseDetails);
            pnlDetailWrap.Controls.Add(_lblDetailsHeader);

            splitDetail.Panel1.Controls.Add(pnlMasterWrap);
            splitDetail.Panel2.Controls.Add(pnlDetailWrap);

            var footer = UITheme.CreateGridFooter(out _lblOrdersCount);

            ordersBody.Controls.Add(splitDetail);
            ordersBody.Controls.Add(footer);
            ordersBody.Controls.Add(pnlToolBar);

            splitMain.Panel2.Controls.Add(ordersCard);
            bodyWrap.Controls.Add(splitMain);

            Controls.Add(bodyWrap);
            if (readOnlyBanner != null) Controls.Add(readOnlyBanner);
            Controls.Add(headerPanel);
        }

        private void UpdateLinePreview()
        {
            if (_lblLinePreview == null) return;
            decimal sub = Math.Round(_nudOrderedQuantity.Value * _nudUnitCost.Value, 2);
            decimal tax = Math.Round(sub * (_nudTaxRatePct.Value / 100m), 2);
            _lblLinePreview.Text = $"Total partida (c/IVA): {MetricUnitFormatter.FormatCurrency(sub + tax)}";
        }

        private void GenerateNextFolio()
        {
            _txtPurchaseFolio.Text = $"OC-{DateTime.Now:yyyyMMdd}-{DateTime.Now:HHmmss}";
        }

        private void LoadCatalogs()
        {
            try
            {
                var dtSuppliers = _supplierRepo.GetSuppliers(onlyActive: true);
                _cboSupplier.DisplayMember = "CompanyName";
                _cboSupplier.ValueMember = "SupplierId";
                _cboSupplier.DataSource = dtSuppliers;

                var dtBranches = _catalogRepo.GetBranches(onlyActive: true);
                _cboBranch.DisplayMember = "BranchName";
                _cboBranch.ValueMember = "BranchId";
                _cboBranch.DataSource = dtBranches;

                if (SessionContext.CurrentBranchId > 0)
                    _cboBranch.SelectedValue = SessionContext.CurrentBranchId;

                var dtBuyers = _employeeRepo.GetEmployees();
                _cboBuyer.DisplayMember = "FullName";
                _cboBuyer.ValueMember = "EmployeeId";
                _cboBuyer.DataSource = dtBuyers;

                if (SessionContext.CurrentEmployeeId > 0)
                    _cboBuyer.SelectedValue = SessionContext.CurrentEmployeeId;

                var dtPayment = _catalogRepo.GetPaymentMethods(onlyActive: true);
                _cboPaymentMethod.DisplayMember = "MethodName";
                _cboPaymentMethod.ValueMember = "PaymentMethodId";
                _cboPaymentMethod.DataSource = dtPayment;

                var dtModels = _machineryRepo.GetMachineryModels(onlyActive: true);
                _cboModel.DisplayMember = "ModelName";
                _cboModel.ValueMember = "ModelId";
                _cboModel.DataSource = dtModels;
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Catálogos de Compras");
            }
        }

        private void OnCreatePurchaseOrderClicked(object? sender, EventArgs e)
        {
            try
            {
                if (!PermissionGuardService.CanManageMaintenanceAndPurchases())
                {
                    ErrorHandler.ShowWarning("Tu perfil actual no cuenta con permisos para crear órdenes de compra.");
                    return;
                }

                if (string.IsNullOrWhiteSpace(_txtPurchaseFolio.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa un folio de orden de compra.");
                    return;
                }

                if (_cboSupplier.SelectedValue == null)
                {
                    ErrorHandler.ShowWarning("Selecciona un proveedor.");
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
                    $"Orden de compra #{newOrderId} ({_txtPurchaseFolio.Text.Trim()}) creada en estado Pendiente.\n" +
                    "Ahora puedes agregar las partidas de maquinaria en el panel derecho.",
                    "Orden Creada");

                GenerateNextFolio();
                _txtNotes.Clear();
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
                    ErrorHandler.ShowWarning("Tu perfil actual no cuenta con permisos para agregar partidas.");
                    return;
                }

                if (_dgvPurchaseOrders.CurrentRow?.DataBoundItem is not DataRowView orderRow)
                {
                    ErrorHandler.ShowWarning("Selecciona primero una orden de compra en la tabla inferior.");
                    return;
                }

                int orderId = Convert.ToInt32(orderRow["PurchaseOrderId"]);
                string status = orderRow["OrderStatus"]?.ToString() ?? string.Empty;

                if (!string.Equals(status, "Pending", StringComparison.OrdinalIgnoreCase))
                {
                    ErrorHandler.ShowWarning($"Sólo se pueden agregar partidas a órdenes en estado Pendiente (estado actual: {UITheme.TranslateStatus(status)}).");
                    return;
                }

                if (_cboModel.SelectedValue == null)
                {
                    ErrorHandler.ShowWarning("Selecciona un modelo de maquinaria.");
                    return;
                }

                int detailId = _purchaseRepo.AddPurchaseOrderDetail(
                    purchaseOrderId: orderId,
                    modelId: Convert.ToInt32(_cboModel.SelectedValue),
                    orderedQuantity: (int)_nudOrderedQuantity.Value,
                    unitCost: _nudUnitCost.Value,
                    taxRatePct: _nudTaxRatePct.Value);

                ErrorHandler.ShowInfo($"Partida #{detailId} agregada correctamente. Los totales e IVA de la orden fueron actualizados.", "Partida Agregada");

                LoadPurchaseOrders();
                LoadOrderDetails(orderId);
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Agregar Partida de Compra");
            }
        }

        private void ChangeOrderStatus(string newStatus)
        {
            try
            {
                if (!PermissionGuardService.CanManageMaintenanceAndPurchases())
                {
                    ErrorHandler.ShowWarning("Tu perfil actual no cuenta con permisos para cambiar el estado de órdenes.");
                    return;
                }

                if (_dgvPurchaseOrders.CurrentRow?.DataBoundItem is not DataRowView orderRow)
                {
                    ErrorHandler.ShowWarning("Selecciona una orden de compra en la tabla inferior.");
                    return;
                }

                int orderId = Convert.ToInt32(orderRow["PurchaseOrderId"]);
                string folio = orderRow["PurchaseFolio"]?.ToString() ?? $"#{orderId}";
                string currentStatus = orderRow["OrderStatus"]?.ToString() ?? string.Empty;

                if (string.Equals(currentStatus, newStatus, StringComparison.OrdinalIgnoreCase))
                {
                    ErrorHandler.ShowWarning($"La orden ya se encuentra en estado '{UITheme.TranslateStatus(newStatus)}'.");
                    return;
                }

                if (string.Equals(currentStatus, "Received", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(currentStatus, "Cancelled", StringComparison.OrdinalIgnoreCase))
                {
                    ErrorHandler.ShowWarning($"Una orden en estado final '{UITheme.TranslateStatus(currentStatus)}' no puede modificarse.");
                    return;
                }

                if (!ErrorHandler.ConfirmAction(
                    $"¿Cambiar el estado de la orden {folio} de '{UITheme.TranslateStatus(currentStatus)}' a '{UITheme.TranslateStatus(newStatus)}'?",
                    "Confirmar Cambio de Estado"))
                {
                    return;
                }

                _purchaseRepo.UpdatePurchaseOrderStatus(orderId, newStatus);

                string receiveNotice = string.Equals(newStatus, "Received", StringComparison.OrdinalIgnoreCase)
                    ? "\nSe registró la fecha de recepción y las cantidades recibidas en almacén."
                    : string.Empty;

                ErrorHandler.ShowInfo($"Estado de la orden {folio} actualizado a '{UITheme.TranslateStatus(newStatus)}'.{receiveNotice}", "Estado Actualizado");

                LoadPurchaseOrders();
                LoadOrderDetails(orderId);
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Cambio de Estado de Compra");
            }
        }

        private void LoadPurchaseOrders()
        {
            try
            {
                string? statusFilter = UITheme.GetSelectedComboValue(_cboStatusFilter, "Todos");
                int? branchId = SessionContext.CurrentBranchId > 0 ? SessionContext.CurrentBranchId : null;

                var dt = _purchaseRepo.GetPurchaseOrders(branchId, statusFilter);
                _dgvPurchaseOrders.DataSource = dt;

                GridViewStyler.HideColumns(
                    _dgvPurchaseOrders,
                    "SupplierId", "SupplierCode", "SupplierTaxId", "BranchId", "BranchCode",
                    "BuyerEmployeeId", "PaymentMethodId", "PaymentMethodName", "Notes");

                GridViewStyler.FormatColumn(_dgvPurchaseOrders, "PurchaseOrderId", "ID", fillWeight: 38f);
                GridViewStyler.FormatColumn(_dgvPurchaseOrders, "PurchaseFolio", "Folio", fillWeight: 95f);
                GridViewStyler.FormatColumn(_dgvPurchaseOrders, "SupplierCompanyName", "Proveedor", fillWeight: 145f);
                GridViewStyler.FormatColumn(_dgvPurchaseOrders, "BranchName", "Sucursal", fillWeight: 105f);
                GridViewStyler.FormatColumn(_dgvPurchaseOrders, "BuyerFullName", "Comprador", fillWeight: 105f);
                GridViewStyler.FormatColumn(_dgvPurchaseOrders, "OrderStatus", "Estado", fillWeight: 82f);
                GridViewStyler.FormatColumn(_dgvPurchaseOrders, "OrderDate", "Fecha", fillWeight: 78f);
                GridViewStyler.FormatColumn(_dgvPurchaseOrders, "ExpectedDeliveryDate", "Estimada", fillWeight: 78f);
                GridViewStyler.FormatColumn(_dgvPurchaseOrders, "ReceivedDate", "Recibida", fillWeight: 78f);
                GridViewStyler.FormatColumn(_dgvPurchaseOrders, "SubtotalAmount", "Subtotal", "C2", alignRight: true, fillWeight: 88f);
                GridViewStyler.FormatColumn(_dgvPurchaseOrders, "TaxAmount", "IVA", "C2", alignRight: true, fillWeight: 76f);
                GridViewStyler.FormatColumn(_dgvPurchaseOrders, "TotalPurchaseAmount", "Total", "C2", alignRight: true, fillWeight: 94f);

                UITheme.UpdateGridCount(_lblOrdersCount, dt.Rows.Count, "orden de compra", "órdenes de compra");
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Órdenes de Compra");
            }
        }

        private void OnOrderSelectionChanged(object? sender, EventArgs e)
        {
            if (_dgvPurchaseOrders.CurrentRow?.DataBoundItem is DataRowView rowView)
            {
                int orderId = Convert.ToInt32(rowView["PurchaseOrderId"]);
                string folio = rowView["PurchaseFolio"]?.ToString() ?? $"#{orderId}";
                string status = rowView["OrderStatus"]?.ToString() ?? string.Empty;

                LoadOrderDetails(orderId);
                _lblDetailsHeader.Text = $"Partidas de {folio}";

                decimal subtotal = Convert.ToDecimal(rowView["SubtotalAmount"]);
                decimal tax = Convert.ToDecimal(rowView["TaxAmount"]);
                decimal total = Convert.ToDecimal(rowView["TotalPurchaseAmount"]);

                _lblFinancialSummary.Text = $"Subtotal: {MetricUnitFormatter.FormatCurrency(subtotal)}  ·  IVA: {MetricUnitFormatter.FormatCurrency(tax)}  ·  Total: {MetricUnitFormatter.FormatCurrency(total)}";

                bool isPending = string.Equals(status, "Pending", StringComparison.OrdinalIgnoreCase);
                bool isApproved = string.Equals(status, "Approved", StringComparison.OrdinalIgnoreCase);
                bool canManage = PermissionGuardService.CanManageMaintenanceAndPurchases();

                _btnAddDetailLine.Enabled = isPending && canManage;
                _btnApproveOrder.Enabled = isPending && canManage;
                _btnReceiveOrder.Enabled = isApproved && canManage;
                _btnCancelOrder.Enabled = (isPending || isApproved) && canManage;

                string nextStep = isPending ? "Agrega partidas o aprueba la orden."
                    : isApproved ? "Lista para marcar como Recibida en almacén."
                    : "Orden en estado final (sólo consulta).";

                _lblSelectedOrderContext.Text = $"Orden {folio} · Estado: {UITheme.TranslateStatus(status)} — {nextStep}";
                _selectedOrderBanner.BackColor = isPending ? UITheme.WarningTint : (isApproved ? UITheme.PrimaryTint : UITheme.SubtleBg);
                _lblSelectedOrderContext.ForeColor = isPending ? UITheme.Warning : (isApproved ? UITheme.Primary : UITheme.TextSecondary);
                if (_selectedOrderBanner.Controls.Count > 1)
                    _selectedOrderBanner.Controls[1].BackColor = isPending ? UITheme.WarningAccent : (isApproved ? UITheme.Primary : UITheme.BorderStrong);
            }
            else
            {
                _dgvPurchaseDetails.DataSource = null;
                _lblDetailsHeader.Text = "Partidas de la orden seleccionada";
                _lblFinancialSummary.Text = "Subtotal: $0.00  ·  IVA: $0.00  ·  Total: $0.00 MXN";
                _lblSelectedOrderContext.Text = "Selecciona una orden en la tabla inferior para gestionarla.";
            }
        }

        private void LoadOrderDetails(int purchaseOrderId)
        {
            try
            {
                var dtDetails = _purchaseRepo.GetPurchaseOrderDetails(purchaseOrderId);
                _dgvPurchaseDetails.DataSource = dtDetails;

                GridViewStyler.HideColumns(_dgvPurchaseDetails, "PurchaseOrderId", "ModelId", "PowerSource", "OperatingWeightKg");
                GridViewStyler.FormatColumn(_dgvPurchaseDetails, "PurchaseDetailId", "#", fillWeight: 42f);
                GridViewStyler.FormatColumn(_dgvPurchaseDetails, "ModelCode", "Código", fillWeight: 78f);
                GridViewStyler.FormatColumn(_dgvPurchaseDetails, "ModelName", "Modelo", fillWeight: 145f);
                GridViewStyler.FormatColumn(_dgvPurchaseDetails, "OrderedQuantity", "Pedidas", "N0", alignRight: true, fillWeight: 62f);
                GridViewStyler.FormatColumn(_dgvPurchaseDetails, "ReceivedQuantity", "Recibidas", "N0", alignRight: true, fillWeight: 66f);
                GridViewStyler.FormatColumn(_dgvPurchaseDetails, "UnitCost", "Costo Unit.", "C2", alignRight: true, fillWeight: 92f);
                GridViewStyler.FormatColumn(_dgvPurchaseDetails, "TaxRatePercentage", "IVA %", "N1", alignRight: true, fillWeight: 56f);
                GridViewStyler.FormatColumn(_dgvPurchaseDetails, "LineSubtotal", "Subtotal", "C2", alignRight: true, fillWeight: 92f);
                GridViewStyler.FormatColumn(_dgvPurchaseDetails, "LineTotal", "Total", "C2", alignRight: true, fillWeight: 95f);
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
