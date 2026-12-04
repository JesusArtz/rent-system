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
    /// Gestión de Órdenes de Mantenimiento Preventivo y Correctivo (Maestro-Detalle),
    /// consumo de refacciones e insumos métricos y liberación técnica a patio.
    /// </summary>
    public sealed class FrmMaintenanceOrders : Form
    {
        private readonly MaintenanceRepository _maintRepo;
        private readonly MachineryRepository _machineryRepo;
        private readonly CatalogRepository _catalogRepo;
        private readonly EmployeeRepository _employeeRepo;
        private readonly SupplierRepository _supplierRepo;
        private readonly ToolTip _toolTip = new();

        // Nueva orden
        private TextBox _txtOrderFolio = null!;
        private ComboBox _cboUnit = null!;
        private ComboBox _cboMaintenanceType = null!;
        private ComboBox _cboTechnician = null!;
        private ComboBox _cboSupplier = null!;
        private DateTimePicker _dtpScheduledCompletion = null!;
        private NumericUpDown _nudHourMeterAtEntry = null!;
        private NumericUpDown _nudLaborCost = null!;
        private TextBox _txtTechnicalDiagnosis = null!;
        private Button _btnCreateOrder = null!;

        // Gestión de orden seleccionada
        private Panel _selectedOrderBanner = null!;
        private Label _lblSelectedOrderContext = null!;
        private TextBox _txtPartDescription = null!;
        private ComboBox _cboItemType = null!;
        private NumericUpDown _nudQuantity = null!;
        private ComboBox _cboMetricUnitCode = null!;
        private NumericUpDown _nudUnitCost = null!;
        private Label _lblLinePreview = null!;
        private Button _btnAddDetail = null!;

        private NumericUpDown _nudHourMeterAtExit = null!;
        private Button _btnCompleteOrder = null!;

        // Grillas y filtros
        private ComboBox _cboStatusFilter = null!;
        private Button _btnRefresh = null!;
        private Button _btnExportCsv = null!;
        private DataGridView _dgvMaintenanceOrders = null!;
        private DataGridView _dgvMaintenanceDetails = null!;
        private Label _lblSelectedOrderSummary = null!;
        private Label _lblOrdersCount = null!;
        private Label _lblDetailsHeader = null!;

        public FrmMaintenanceOrders(
            MaintenanceRepository? maintRepo = null,
            MachineryRepository? machineryRepo = null,
            CatalogRepository? catalogRepo = null,
            EmployeeRepository? employeeRepo = null,
            SupplierRepository? supplierRepo = null)
        {
            _maintRepo = maintRepo ?? new MaintenanceRepository();
            _machineryRepo = machineryRepo ?? new MachineryRepository();
            _catalogRepo = catalogRepo ?? new CatalogRepository();
            _employeeRepo = employeeRepo ?? new EmployeeRepository();
            _supplierRepo = supplierRepo ?? new SupplierRepository();

            InitializeComponent();
            LoadCatalogs();
            GenerateNextFolio();
            ApplySecurityPermissions();
            LoadMaintenanceOrders();
            UpdatePartLinePreview();
        }

        private void InitializeComponent()
        {
            UITheme.ConfigureModuleForm(
                this,
                "Taller y Mantenimiento",
                new Size(1360, 870),
                new Size(1120, 740));

            var headerPanel = UITheme.CreateModuleHeader(
                "Órdenes de Taller y Mantenimiento",
                "Abre servicios preventivos o correctivos, registra refacciones e insumos (PZA, L, KG, M, H) y libera equipos a patio.",
                badgeText: "Taller Mecánico");

            var readOnlyBanner = UITheme.CreateReadOnlyNoticeBanner();

            var bodyWrap = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16, 10, 16, 14),
                BackColor = UITheme.CanvasBg
            };

            var splitMain = UITheme.CreateSplitContainer(
                Orientation.Horizontal,
                initialDistance: 450,
                panel1Ratio: 0.57);

            var topGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = UITheme.CanvasBg
            };
            topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            topGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            // CARD 1: Nueva Orden de Taller
            var headerCard = UITheme.CreateCard(
                "1. Abrir Nueva Orden de Taller",
                out var headerBody,
                subtitle: "Al abrir la orden, la máquina pasará automáticamente a estado de mantenimiento.",
                accentColor: UITheme.Primary,
                bodyPadding: new Padding(12, 8, 12, 10));
            headerCard.Margin = new Padding(0, 0, 6, 0);

            var headerScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = UITheme.CardBg };

            var tlpHeader = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 320,
                ColumnCount = 2,
                RowCount = 6,
                Padding = new Padding(0, 2, 4, 2)
            };
            tlpHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            tlpHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            for (int r = 0; r < 6; r++)
                tlpHeader.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f));

            _txtOrderFolio = new TextBox { Font = UITheme.FontBodyBold, MaxLength = 25 };
            _cboUnit = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboUnit.SelectedIndexChanged += OnUnitChanged;

            _cboMaintenanceType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboMaintenanceType.SelectedIndexChanged += OnMaintenanceTypeChanged;

            _cboTechnician = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboSupplier = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _dtpScheduledCompletion = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(3) };
            _nudHourMeterAtEntry = new NumericUpDown { Minimum = 0m, Maximum = 999999m, DecimalPlaces = 2, ThousandsSeparator = true };
            _nudLaborCost = new NumericUpDown { Minimum = 0m, Maximum = 1000000m, DecimalPlaces = 2, Increment = 100m, ThousandsSeparator = true, Value = 1500.00m };
            _txtTechnicalDiagnosis = new TextBox { MaxLength = 300, PlaceholderText = "Ej. Cambio de filtros y aceite de 250 h, revisión de mangueras..." };

            tlpHeader.Controls.Add(UITheme.CreateStackedField("Folio de orden", _txtOrderFolio, required: true), 0, 0);
            tlpHeader.Controls.Add(UITheme.CreateStackedField("Unidad de maquinaria", _cboUnit, required: true), 1, 0);
            tlpHeader.Controls.Add(UITheme.CreateStackedField("Tipo de servicio", _cboMaintenanceType, required: true), 0, 1);
            tlpHeader.Controls.Add(UITheme.CreateStackedField("Técnico responsable", _cboTechnician), 1, 1);
            tlpHeader.Controls.Add(UITheme.CreateStackedField("Taller externo (opcional)", _cboSupplier), 0, 2);
            tlpHeader.Controls.Add(UITheme.CreateStackedField("Entrega estimada", _dtpScheduledCompletion), 1, 2);
            tlpHeader.Controls.Add(UITheme.CreateStackedField("Horómetro entrada (h)", _nudHourMeterAtEntry), 0, 3);
            tlpHeader.Controls.Add(UITheme.CreateStackedField("Mano de obra ($ MXN)", _nudLaborCost), 1, 3);

            var diagField = UITheme.CreateStackedField("Diagnóstico técnico / alcance", _txtTechnicalDiagnosis);
            tlpHeader.Controls.Add(diagField, 0, 4);
            tlpHeader.SetColumnSpan(diagField, 2);

            _btnCreateOrder = UITheme.CreateSuccessButton("Abrir Orden de Mantenimiento", 240, 36);
            _btnCreateOrder.Click += OnCreateOrderClicked;
            var createWrap = UITheme.CreateActionGrid(1, _btnCreateOrder);
            tlpHeader.Controls.Add(createWrap, 0, 5);
            tlpHeader.SetColumnSpan(createWrap, 2);

            headerScroll.Controls.Add(tlpHeader);
            headerBody.Controls.Add(headerScroll);
            topGrid.Controls.Add(headerCard, 0, 0);

            // CARD 2: Gestión de Orden Seleccionada (Refacciones + Cierre)
            var detailCard = UITheme.CreateCard(
                "2. Refacciones y Liberación de la Orden Seleccionada",
                out var detailBody,
                subtitle: "Selecciona una orden abierta en la tabla inferior para agregar insumos o concluirla.",
                accentColor: UITheme.WarningAccent,
                bodyPadding: new Padding(12, 8, 12, 10));
            detailCard.Margin = new Padding(6, 0, 0, 0);

            var detailScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = UITheme.CardBg };

            _selectedOrderBanner = UITheme.CreateBanner("Selecciona una orden en la tabla inferior para gestionarla.", BannerKind.Info, out _lblSelectedOrderContext, height: 34);

            var tlpDetails = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 328,
                ColumnCount = 2,
                RowCount = 6,
                Padding = new Padding(0, 6, 4, 2)
            };
            tlpDetails.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            tlpDetails.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            tlpDetails.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f)); // Descripción
            tlpDetails.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f)); // Tipo | Unidad métrica
            tlpDetails.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f)); // Cantidad | Costo
            tlpDetails.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f)); // Subtotal + Botón Agregar
            tlpDetails.RowStyles.Add(new RowStyle(SizeType.Absolute, 26f)); // Divisor Cierre
            tlpDetails.RowStyles.Add(new RowStyle(SizeType.Absolute, 56f)); // Horóm salida | Botón Concluir

            _txtPartDescription = new TextBox { MaxLength = 150, PlaceholderText = "Ej. Filtro de aceite 15W40, sello hidráulico..." };
            _cboItemType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboItemType.Items.AddRange(new object[]
            {
                new ComboOption("SparePart", "Refacción"),
                new ComboOption("LubricantLiters", "Lubricante / Fluido"),
                new ComboOption("LaborHours", "Mano de obra"),
                new ComboOption("ExternalService", "Servicio externo")
            });
            _cboItemType.SelectedIndex = 0;

            _cboMetricUnitCode = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboMetricUnitCode.Items.AddRange(new object[]
            {
                new ComboOption("PZA", "PZA — Pieza"),
                new ComboOption("L", "L — Litros"),
                new ComboOption("KG", "KG — Kilogramos"),
                new ComboOption("M", "M — Metros"),
                new ComboOption("H", "H — Horas")
            });
            _cboMetricUnitCode.SelectedIndex = 0;

            _nudQuantity = new NumericUpDown { Minimum = 0.01m, Maximum = 10000m, DecimalPlaces = 2, Value = 1.00m };
            _nudUnitCost = new NumericUpDown { Minimum = 0m, Maximum = 500000m, DecimalPlaces = 2, Increment = 50m, ThousandsSeparator = true, Value = 450.00m };
            _nudQuantity.ValueChanged += (_, _) => UpdatePartLinePreview();
            _nudUnitCost.ValueChanged += (_, _) => UpdatePartLinePreview();

            _lblLinePreview = new Label
            {
                Text = "Total partida: $450.00 MXN",
                Font = UITheme.FontBodyBold,
                ForeColor = UITheme.Primary,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(4, 0, 0, 0)
            };

            _btnAddDetail = UITheme.CreatePrimaryButton("+ Agregar a la Orden", 180, 34);
            _btnAddDetail.Dock = DockStyle.Fill;
            _btnAddDetail.Margin = new Padding(4, 4, 4, 4);
            _btnAddDetail.Click += OnAddDetailClicked;

            var closeDivider = UITheme.CreateSectionDivider("Cierre de Servicio y Liberación a Patio");

            _nudHourMeterAtExit = new NumericUpDown { Minimum = 0m, Maximum = 999999m, DecimalPlaces = 2, ThousandsSeparator = true };
            _btnCompleteOrder = UITheme.CreateWarningButton("Concluir y Liberar Unidad", 200, 36, _toolTip, "Cierra la orden seleccionada y regresa el equipo a estado Disponible");
            _btnCompleteOrder.Dock = DockStyle.Bottom;
            _btnCompleteOrder.Margin = new Padding(4, 0, 4, 4);
            _btnCompleteOrder.Click += OnCompleteOrderClicked;

            var descField = UITheme.CreateStackedField("Descripción de refacción o tarea", _txtPartDescription, required: true);
            tlpDetails.Controls.Add(descField, 0, 0);
            tlpDetails.SetColumnSpan(descField, 2);

            tlpDetails.Controls.Add(UITheme.CreateStackedField("Tipo de concepto", _cboItemType), 0, 1);
            tlpDetails.Controls.Add(UITheme.CreateStackedField("Unidad de medida", _cboMetricUnitCode), 1, 1);
            tlpDetails.Controls.Add(UITheme.CreateStackedField("Cantidad", _nudQuantity), 0, 2);
            tlpDetails.Controls.Add(UITheme.CreateStackedField("Costo unitario ($)", _nudUnitCost), 1, 2);
            tlpDetails.Controls.Add(_lblLinePreview, 0, 3);
            tlpDetails.Controls.Add(_btnAddDetail, 1, 3);
            tlpDetails.Controls.Add(closeDivider, 0, 4);
            tlpDetails.SetColumnSpan(closeDivider, 2);
            tlpDetails.Controls.Add(UITheme.CreateStackedField("Horómetro de salida (h)", _nudHourMeterAtExit), 0, 5);
            tlpDetails.Controls.Add(_btnCompleteOrder, 1, 5);

            detailScroll.Controls.Add(tlpDetails);
            detailScroll.Controls.Add(_selectedOrderBanner);
            detailBody.Controls.Add(detailScroll);
            topGrid.Controls.Add(detailCard, 1, 0);

            splitMain.Panel1.Controls.Add(topGrid);

            // INFERIOR: Maestro-Detalle de órdenes y partidas
            var ordersCard = UITheme.CreateCard("Órdenes de Taller y Partidas de Refacciones", out var ordersBody, bodyPadding: new Padding(12, 8, 12, 0));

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
                new ComboOption("Open", "Abierta"),
                new ComboOption("InProgress", "En Proceso"),
                new ComboOption("Completed", "Completada"),
                new ComboOption("Cancelled", "Cancelada")
            });
            _cboStatusFilter.SelectedIndex = 0;
            _cboStatusFilter.SelectedIndexChanged += (_, _) => LoadMaintenanceOrders();

            _btnRefresh = UITheme.CreatePrimaryButton("Actualizar", 96, 30);
            _btnRefresh.Margin = new Padding(0, 2, 6, 0);
            _btnRefresh.Click += (_, _) => LoadMaintenanceOrders();

            _btnExportCsv = UITheme.CreateSecondaryButton("Exportar CSV", 112, 30);
            _btnExportCsv.Margin = new Padding(0, 2, 12, 0);
            _btnExportCsv.Click += (_, _) => GridViewStyler.ExportDataGridViewToCsv(_dgvMaintenanceOrders, "Ordenes_Mantenimiento.csv");

            _lblSelectedOrderSummary = new Label
            {
                AutoSize = true,
                Margin = new Padding(4, 7, 4, 0),
                Font = UITheme.FontLabel,
                ForeColor = UITheme.Primary,
                Text = "Mano de obra: $0.00  ·  Refacciones: $0.00  ·  Total: $0.00 MXN"
            };

            pnlToolBar.Controls.AddRange(new Control[]
            {
                lblFilter, _cboStatusFilter, _btnRefresh, _btnExportCsv, _lblSelectedOrderSummary
            });

            var splitDetail = UITheme.CreateSplitContainer(
                Orientation.Vertical,
                initialDistance: 720,
                panel1Ratio: 0.62,
                backColor: UITheme.CardBg);

            _dgvMaintenanceOrders = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvMaintenanceOrders, readOnly: true);
            _dgvMaintenanceOrders.SelectionChanged += OnOrderSelectionChanged;

            _dgvMaintenanceDetails = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvMaintenanceDetails, readOnly: true);

            var pnlMasterWrap = new Panel { Dock = DockStyle.Fill };
            pnlMasterWrap.Controls.Add(_dgvMaintenanceOrders);
            pnlMasterWrap.Controls.Add(new Label { Dock = DockStyle.Top, Height = 22, Text = "Órdenes de servicio", Font = UITheme.FontLabel, ForeColor = UITheme.TextSecondary });

            var pnlDetailWrap = new Panel { Dock = DockStyle.Fill };
            _lblDetailsHeader = new Label { Dock = DockStyle.Top, Height = 22, Text = "Refacciones y servicios de la orden", Font = UITheme.FontLabel, ForeColor = UITheme.Primary };
            pnlDetailWrap.Controls.Add(_dgvMaintenanceDetails);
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

        private void UpdatePartLinePreview()
        {
            if (_lblLinePreview == null) return;
            decimal total = Math.Round(_nudQuantity.Value * _nudUnitCost.Value, 2);
            _lblLinePreview.Text = $"Total partida: {MetricUnitFormatter.FormatCurrency(total)}";
        }

        private void GenerateNextFolio()
        {
            _txtOrderFolio.Text = $"ORD-MNT-{DateTime.Now:yyyyMMdd}-{DateTime.Now:HHmmss}";
        }

        private void LoadCatalogs()
        {
            try
            {
                var dtUnits = _machineryRepo.GetAvailableMachineryUnitsView();
                _cboUnit.DisplayMember = "UnitInternalCode";
                _cboUnit.ValueMember = "UnitId";
                _cboUnit.DataSource = dtUnits;

                var dtTypes = _catalogRepo.GetMaintenanceTypes(onlyActive: true);
                _cboMaintenanceType.DisplayMember = "TypeName";
                _cboMaintenanceType.ValueMember = "MaintenanceTypeId";
                _cboMaintenanceType.DataSource = dtTypes;

                var dtTechs = _employeeRepo.GetEmployees();
                _cboTechnician.DisplayMember = "FullName";
                _cboTechnician.ValueMember = "EmployeeId";
                _cboTechnician.DataSource = dtTechs;

                if (SessionContext.CurrentEmployeeId > 0)
                    _cboTechnician.SelectedValue = SessionContext.CurrentEmployeeId;

                // Proveedor opcional: agregar opción de Taller Interno
                var dtSuppliers = _supplierRepo.GetSuppliers(onlyActive: true);
                var internalRow = dtSuppliers.NewRow();
                internalRow["SupplierId"] = 0;
                internalRow["CompanyName"] = "Taller interno (sin proveedor externo)";
                dtSuppliers.Rows.InsertAt(internalRow, 0);

                _cboSupplier.DisplayMember = "CompanyName";
                _cboSupplier.ValueMember = "SupplierId";
                _cboSupplier.DataSource = dtSuppliers;
                _cboSupplier.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Catálogos de Taller");
            }
        }

        private void OnUnitChanged(object? sender, EventArgs e)
        {
            if (_cboUnit.SelectedItem is DataRowView rowView &&
                rowView.Row.Table.Columns.Contains("CurrentHourMeter") &&
                rowView["CurrentHourMeter"] != DBNull.Value)
            {
                decimal currentHour = Convert.ToDecimal(rowView["CurrentHourMeter"]);
                _nudHourMeterAtEntry.Value = Math.Max(_nudHourMeterAtEntry.Minimum, currentHour);
                _nudHourMeterAtExit.Value = Math.Max(_nudHourMeterAtExit.Minimum, currentHour);
            }
        }

        private void OnMaintenanceTypeChanged(object? sender, EventArgs e)
        {
            if (_cboMaintenanceType.SelectedItem is DataRowView rowView &&
                rowView.Row.Table.Columns.Contains("BaseLaborCost") &&
                rowView["BaseLaborCost"] != DBNull.Value)
            {
                _nudLaborCost.Value = Convert.ToDecimal(rowView["BaseLaborCost"]);
            }
        }

        private void OnCreateOrderClicked(object? sender, EventArgs e)
        {
            try
            {
                if (!PermissionGuardService.CanManageMaintenanceAndPurchases())
                {
                    ErrorHandler.ShowWarning("Tu perfil actual no cuenta con permisos para crear órdenes de mantenimiento.", "Permiso Restringido");
                    return;
                }

                if (string.IsNullOrWhiteSpace(_txtOrderFolio.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa un folio para la orden.");
                    return;
                }

                if (_cboUnit.SelectedValue == null)
                {
                    ErrorHandler.ShowWarning("Selecciona una unidad de maquinaria.");
                    return;
                }

                if (_cboMaintenanceType.SelectedValue == null)
                {
                    ErrorHandler.ShowWarning("Selecciona el tipo de mantenimiento.");
                    return;
                }

                int unitId = Convert.ToInt32(_cboUnit.SelectedValue);
                int maintTypeId = Convert.ToInt32(_cboMaintenanceType.SelectedValue);
                int techId = _cboTechnician.SelectedValue != null ? Convert.ToInt32(_cboTechnician.SelectedValue) : SessionContext.CurrentEmployeeId;
                int? supplierId = _cboSupplier.SelectedValue != null && int.TryParse(_cboSupplier.SelectedValue.ToString(), out int sId) && sId > 0 ? sId : null;

                string diagnosis = string.IsNullOrWhiteSpace(_txtTechnicalDiagnosis.Text)
                    ? "Servicio programado en taller"
                    : _txtTechnicalDiagnosis.Text.Trim();

                int newOrderId = _maintRepo.CreateMaintenanceOrder(
                    orderFolio: _txtOrderFolio.Text.Trim(),
                    unitId: unitId,
                    maintenanceTypeId: maintTypeId,
                    technicianEmployeeId: techId,
                    supplierId: supplierId,
                    scheduledCompletionDate: _dtpScheduledCompletion.Value.Date,
                    hourMeterAtEntry: _nudHourMeterAtEntry.Value,
                    laborCost: _nudLaborCost.Value,
                    technicalDiagnosis: diagnosis);

                ErrorHandler.ShowInfo(
                    $"Orden #{newOrderId} ({_txtOrderFolio.Text.Trim()}) creada correctamente.\nLa unidad ingresó a taller.",
                    "Orden Abierta");

                GenerateNextFolio();
                _txtTechnicalDiagnosis.Clear();
                LoadCatalogs();
                LoadMaintenanceOrders();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Creación de Orden de Taller");
            }
        }

        private void OnAddDetailClicked(object? sender, EventArgs e)
        {
            try
            {
                if (!PermissionGuardService.CanManageMaintenanceAndPurchases())
                {
                    ErrorHandler.ShowWarning("Tu perfil actual no cuenta con permisos para modificar órdenes.");
                    return;
                }

                if (_dgvMaintenanceOrders.CurrentRow?.DataBoundItem is not DataRowView orderRow)
                {
                    ErrorHandler.ShowWarning("Selecciona primero una orden de mantenimiento en la tabla inferior.");
                    return;
                }

                int orderId = Convert.ToInt32(orderRow["MaintenanceOrderId"]);
                string status = orderRow["OrderStatus"]?.ToString() ?? string.Empty;

                if (string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(status, "Cancelled", StringComparison.OrdinalIgnoreCase))
                {
                    ErrorHandler.ShowWarning($"No es posible agregar partidas a una orden en estado '{UITheme.TranslateStatus(status)}'.");
                    return;
                }

                if (string.IsNullOrWhiteSpace(_txtPartDescription.Text))
                {
                    ErrorHandler.ShowWarning("Describe la refacción, lubricante o tarea a registrar.");
                    _txtPartDescription.Focus();
                    return;
                }

                string itemType = UITheme.GetSelectedComboValue(_cboItemType, "SparePart");
                string metricUnit = UITheme.GetSelectedComboValue(_cboMetricUnitCode, "PZA");

                int detailId = _maintRepo.AddMaintenanceOrderDetail(
                    maintenanceOrderId: orderId,
                    description: _txtPartDescription.Text.Trim(),
                    itemType: itemType,
                    quantity: _nudQuantity.Value,
                    metricUnitCode: metricUnit,
                    unitCost: _nudUnitCost.Value);

                ErrorHandler.ShowInfo($"Partida #{detailId} agregada correctamente. Los costos de la orden fueron recalculados.", "Partida Agregada");

                _txtPartDescription.Clear();
                LoadMaintenanceOrders();
                LoadOrderDetails(orderId);
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Agregar Partida de Taller");
            }
        }

        private void OnCompleteOrderClicked(object? sender, EventArgs e)
        {
            try
            {
                if (!PermissionGuardService.CanManageMaintenanceAndPurchases())
                {
                    ErrorHandler.ShowWarning("Tu perfil actual no cuenta con permisos para concluir órdenes.");
                    return;
                }

                if (_dgvMaintenanceOrders.CurrentRow?.DataBoundItem is not DataRowView orderRow)
                {
                    ErrorHandler.ShowWarning("Selecciona la orden de mantenimiento que deseas concluir.");
                    return;
                }

                int orderId = Convert.ToInt32(orderRow["MaintenanceOrderId"]);
                string status = orderRow["OrderStatus"]?.ToString() ?? string.Empty;

                if (string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase))
                {
                    ErrorHandler.ShowWarning("La orden seleccionada ya está completada.");
                    return;
                }

                decimal entryHour = Convert.ToDecimal(orderRow["HourMeterAtEntry"]);
                if (_nudHourMeterAtExit.Value < entryHour)
                {
                    ErrorHandler.ShowWarning($"El horómetro de salida ({_nudHourMeterAtExit.Value:N2} h) no puede ser menor al de entrada ({entryHour:N2} h).");
                    return;
                }

                string folio = orderRow["OrderFolio"]?.ToString() ?? $"#{orderId}";
                if (!ErrorHandler.ConfirmAction(
                    $"¿Concluir la orden {folio} y liberar la unidad {orderRow["UnitInternalCode"]} a Disponible en Patio con horómetro {_nudHourMeterAtExit.Value:N1} h?",
                    "Concluir Mantenimiento"))
                {
                    return;
                }

                _maintRepo.CompleteMaintenanceOrder(orderId, _nudHourMeterAtExit.Value);

                ErrorHandler.ShowInfo(
                    $"Orden {folio} concluida correctamente.\nLa unidad {orderRow["UnitInternalCode"]} volvió a estar Disponible en Patio.",
                    "Mantenimiento Concluido");

                LoadCatalogs();
                LoadMaintenanceOrders();
                LoadOrderDetails(orderId);
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Concluir Orden de Taller");
            }
        }

        private void LoadMaintenanceOrders()
        {
            try
            {
                string? statusFilter = UITheme.GetSelectedComboValue(_cboStatusFilter, "Todos");
                int? branchId = SessionContext.CurrentBranchId > 0 ? SessionContext.CurrentBranchId : null;

                var dt = _maintRepo.GetMaintenanceOrders(branchId, statusFilter);
                _dgvMaintenanceOrders.DataSource = dt;

                GridViewStyler.HideColumns(
                    _dgvMaintenanceOrders,
                    "UnitId", "SerialNumber", "ModelCode", "MaintenanceTypeId", "MaintenanceTypeCode",
                    "IsPreventive", "TechnicianEmployeeId", "SupplierId", "SupplierCompanyName",
                    "OriginInspectionId", "ScheduledCompletionDate", "ActualCompletionDate",
                    "TechnicalDiagnosis", "BranchId", "BranchName");

                GridViewStyler.FormatColumn(_dgvMaintenanceOrders, "MaintenanceOrderId", "ID", fillWeight: 38f);
                GridViewStyler.FormatColumn(_dgvMaintenanceOrders, "OrderFolio", "Folio", fillWeight: 98f);
                GridViewStyler.FormatColumn(_dgvMaintenanceOrders, "UnitInternalCode", "Unidad", fillWeight: 72f);
                GridViewStyler.FormatColumn(_dgvMaintenanceOrders, "ModelName", "Modelo", fillWeight: 130f);
                GridViewStyler.FormatColumn(_dgvMaintenanceOrders, "MaintenanceTypeName", "Servicio", fillWeight: 120f);
                GridViewStyler.FormatColumn(_dgvMaintenanceOrders, "TechnicianFullName", "Técnico", fillWeight: 105f);
                GridViewStyler.FormatColumn(_dgvMaintenanceOrders, "OpenedDate", "Apertura", fillWeight: 78f);
                GridViewStyler.FormatColumn(_dgvMaintenanceOrders, "OrderStatus", "Estado", fillWeight: 82f);
                GridViewStyler.FormatColumn(_dgvMaintenanceOrders, "HourMeterAtEntry", "Entrada (h)", "N1", alignRight: true, fillWeight: 74f);
                GridViewStyler.FormatColumn(_dgvMaintenanceOrders, "HourMeterAtExit", "Salida (h)", "N1", alignRight: true, fillWeight: 74f);
                GridViewStyler.FormatColumn(_dgvMaintenanceOrders, "LaborCost", "Mano Obra", "C2", alignRight: true, fillWeight: 82f);
                GridViewStyler.FormatColumn(_dgvMaintenanceOrders, "PartsCost", "Refacciones", "C2", alignRight: true, fillWeight: 82f);
                GridViewStyler.FormatColumn(_dgvMaintenanceOrders, "TotalMaintenanceCost", "Total", "C2", alignRight: true, fillWeight: 88f);

                UITheme.UpdateGridCount(_lblOrdersCount, dt.Rows.Count, "orden de mantenimiento", "órdenes de mantenimiento");
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Órdenes de Taller");
            }
        }

        private void OnOrderSelectionChanged(object? sender, EventArgs e)
        {
            if (_dgvMaintenanceOrders.CurrentRow?.DataBoundItem is DataRowView rowView)
            {
                int orderId = Convert.ToInt32(rowView["MaintenanceOrderId"]);
                string folio = rowView["OrderFolio"]?.ToString() ?? $"#{orderId}";
                string unitCode = rowView["UnitInternalCode"]?.ToString() ?? string.Empty;
                string status = rowView["OrderStatus"]?.ToString() ?? string.Empty;

                LoadOrderDetails(orderId);
                _lblDetailsHeader.Text = $"Refacciones y servicios de {folio}";

                decimal labor = Convert.ToDecimal(rowView["LaborCost"]);
                decimal parts = Convert.ToDecimal(rowView["PartsCost"]);
                decimal total = Convert.ToDecimal(rowView["TotalMaintenanceCost"]);

                _lblSelectedOrderSummary.Text = $"Mano de obra: {MetricUnitFormatter.FormatCurrency(labor)}  ·  Refacciones: {MetricUnitFormatter.FormatCurrency(parts)}  ·  Total: {MetricUnitFormatter.FormatCurrency(total)}";

                decimal entryHour = Convert.ToDecimal(rowView["HourMeterAtEntry"]);
                _nudHourMeterAtExit.Value = Math.Max(_nudHourMeterAtExit.Minimum, entryHour);

                bool isClosed = string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Cancelled", StringComparison.OrdinalIgnoreCase);
                bool canManage = PermissionGuardService.CanManageMaintenanceAndPurchases();
                _btnAddDetail.Enabled = !isClosed && canManage;
                _btnCompleteOrder.Enabled = !isClosed && canManage;

                _lblSelectedOrderContext.Text = isClosed
                    ? $"Orden {folio} ({unitCode}) — {UITheme.TranslateStatus(status)} (cerrada, sólo consulta)"
                    : $"Gestionando orden {folio} ({unitCode}) — {UITheme.TranslateStatus(status)}";

                _selectedOrderBanner.BackColor = isClosed ? UITheme.SubtleBg : UITheme.WarningTint;
                _lblSelectedOrderContext.ForeColor = isClosed ? UITheme.TextSecondary : UITheme.Warning;
                if (_selectedOrderBanner.Controls.Count > 1)
                    _selectedOrderBanner.Controls[1].BackColor = isClosed ? UITheme.BorderStrong : UITheme.WarningAccent;
            }
            else
            {
                _dgvMaintenanceDetails.DataSource = null;
                _lblDetailsHeader.Text = "Refacciones y servicios de la orden";
                _lblSelectedOrderSummary.Text = "Mano de obra: $0.00  ·  Refacciones: $0.00  ·  Total: $0.00 MXN";
                _lblSelectedOrderContext.Text = "Selecciona una orden en la tabla inferior para gestionarla.";
            }
        }

        private void LoadOrderDetails(int orderId)
        {
            try
            {
                var dtDetails = _maintRepo.GetMaintenanceOrderDetails(orderId);
                _dgvMaintenanceDetails.DataSource = dtDetails;

                GridViewStyler.HideColumns(_dgvMaintenanceDetails, "MaintenanceOrderId");
                GridViewStyler.FormatColumn(_dgvMaintenanceDetails, "MaintenanceDetailId", "#", fillWeight: 40f);
                GridViewStyler.FormatColumn(_dgvMaintenanceDetails, "TaskOrPartDescription", "Concepto", fillWeight: 155f);
                GridViewStyler.FormatColumn(_dgvMaintenanceDetails, "ItemType", "Tipo", fillWeight: 92f);
                GridViewStyler.FormatColumn(_dgvMaintenanceDetails, "Quantity", "Cant.", "N2", alignRight: true, fillWeight: 62f);
                GridViewStyler.FormatColumn(_dgvMaintenanceDetails, "MetricUnitCode", "Unidad", fillWeight: 56f);
                GridViewStyler.FormatColumn(_dgvMaintenanceDetails, "UnitCost", "Costo Unit.", "C2", alignRight: true, fillWeight: 85f);
                GridViewStyler.FormatColumn(_dgvMaintenanceDetails, "LineTotalCost", "Total", "C2", alignRight: true, fillWeight: 88f);
                GridViewStyler.FormatColumn(_dgvMaintenanceDetails, "IsCompleted", "Listo", fillWeight: 52f);
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Partidas de Taller");
            }
        }

        private void ApplySecurityPermissions()
        {
            bool canManage = PermissionGuardService.CanManageMaintenanceAndPurchases();
            _btnCreateOrder.Enabled = canManage;
            _btnAddDetail.Enabled = canManage;
            _btnCompleteOrder.Enabled = canManage;
        }
    }
}
