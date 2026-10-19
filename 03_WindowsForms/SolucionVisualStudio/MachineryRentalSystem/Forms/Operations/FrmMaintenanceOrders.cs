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
    /// Formulario operativo transaccional para la creación y gestión de Órdenes de Mantenimiento (Maestro-Detalle).
    /// Controla órdenes de servicio preventivo y correctivo, asignación de refacciones métricas (PZA, L, KG, M, H)
    /// y liberación técnica de la maquinaria a estado AVAILABLE con actualización de horómetro.
    /// </summary>
    public sealed class FrmMaintenanceOrders : Form
    {
        private static readonly CultureInfo EsMxCulture = new("es-MX");

        private readonly MaintenanceRepository _maintRepo;
        private readonly MachineryRepository _machineryRepo;
        private readonly CatalogRepository _catalogRepo;
        private readonly EmployeeRepository _employeeRepo;
        private readonly SupplierRepository _supplierRepo;

        // Entradas del Encabezado (Maestro)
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

        // Entradas del Detalle (Refacciones / Tareas)
        private TextBox _txtPartDescription = null!;
        private ComboBox _cboItemType = null!;
        private NumericUpDown _nudQuantity = null!;
        private ComboBox _cboMetricUnitCode = null!;
        private NumericUpDown _nudUnitCost = null!;
        private Button _btnAddDetail = null!;

        // Finalización / Cierre de Orden
        private NumericUpDown _nudHourMeterAtExit = null!;
        private Button _btnCompleteOrder = null!;

        // Grillas Maestro-Detalle y Filtros
        private ComboBox _cboStatusFilter = null!;
        private Button _btnRefresh = null!;
        private Button _btnExportCsv = null!;
        private DataGridView _dgvMaintenanceOrders = null!;
        private DataGridView _dgvMaintenanceDetails = null!;

        // Indicador de Totales de la Orden Seleccionada
        private Label _lblSelectedOrderSummary = null!;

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
        }

        private void InitializeComponent()
        {
            Text = "Órdenes de Mantenimiento Preventivo y Correctivo (Maestro-Detalle) — MachineryRentalDB";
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
                Text = "Órdenes de Mantenimiento Preventivo y Correctivo (Maestro-Detalle)",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 8)
            };

            var lblSubtitle = new Label
            {
                Text = "Gestión de taller, consumo métrico de refacciones e insumos (L, PZA, KG), diagnóstico técnico y liberación a disponible",
                ForeColor = Color.FromArgb(200, 215, 235),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                AutoSize = true,
                Location = new Point(18, 35)
            };

            headerPanel.Controls.Add(lblTitle);
            headerPanel.Controls.Add(lblSubtitle);

            // 2. Contenedor Dividido: Superior (Creación y Gestión) / Inferior (Grillas Maestro-Detalle)
            var splitMain = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterDistance = 440,
                Padding = new Padding(10)
            };

            // SECCIÓN SUPERIOR: Panel Izquierdo (Encabezado de Orden) / Panel Derecho (Detalles e Insumos + Cierre)
            var topPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(0)
            };
            topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

            // Columna 1 Superior: Encabezado de la Orden
            var grpHeader = new GroupBox
            {
                Text = "Creación de Encabezado de Orden de Mantenimiento",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                Padding = new Padding(12)
            };

            var tlpHeader = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 8,
                Font = new Font("Segoe UI", 9f, FontStyle.Regular)
            };
            tlpHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150f));
            tlpHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            for (int r = 0; r < 8; r++)
                tlpHeader.RowStyles.Add(new RowStyle(SizeType.Absolute, 35f));

            // Fila 0: Folio Orden
            tlpHeader.Controls.Add(new Label { Text = "Folio de Orden:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 0);
            _txtOrderFolio = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9f, FontStyle.Bold), MaxLength = 25 };
            tlpHeader.Controls.Add(_txtOrderFolio, 1, 0);

            // Fila 1: Unidad de Maquinaria
            tlpHeader.Controls.Add(new Label { Text = "Unidad de Maquinaria:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 1);
            _cboUnit = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            _cboUnit.SelectedIndexChanged += OnUnitChanged;
            tlpHeader.Controls.Add(_cboUnit, 1, 1);

            // Fila 2: Tipo de Mantenimiento
            tlpHeader.Controls.Add(new Label { Text = "Tipo Mantenimiento:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 2);
            _cboMaintenanceType = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            _cboMaintenanceType.SelectedIndexChanged += OnMaintenanceTypeChanged;
            tlpHeader.Controls.Add(_cboMaintenanceType, 1, 2);

            // Fila 3: Técnico Responsable
            tlpHeader.Controls.Add(new Label { Text = "Técnico Asignado:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 3);
            _cboTechnician = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            tlpHeader.Controls.Add(_cboTechnician, 1, 3);

            // Fila 4: Taller Externo / Proveedor (Opcional)
            tlpHeader.Controls.Add(new Label { Text = "Proveedor / Taller Ext.:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 4);
            _cboSupplier = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            tlpHeader.Controls.Add(_cboSupplier, 1, 4);

            // Fila 5: Fecha Estimada y Horómetro Entrada
            tlpHeader.Controls.Add(new Label { Text = "Fecha Est. / Horóm. (h):", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 5);
            var pnlDateHour = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            pnlDateHour.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));
            pnlDateHour.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));
            _dtpScheduledCompletion = new DateTimePicker { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(3) };
            _nudHourMeterAtEntry = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 0m, Maximum = 999999m, DecimalPlaces = 2 };
            pnlDateHour.Controls.Add(_dtpScheduledCompletion, 0, 0);
            pnlDateHour.Controls.Add(_nudHourMeterAtEntry, 1, 0);
            tlpHeader.Controls.Add(pnlDateHour, 1, 5);

            // Fila 6: Costo Mano de Obra y Diagnóstico
            tlpHeader.Controls.Add(new Label { Text = "Mano Obra ($) / Diag.:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 6);
            var pnlLaborDiag = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            pnlLaborDiag.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));
            pnlLaborDiag.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65f));
            _nudLaborCost = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 0m, Maximum = 1000000m, DecimalPlaces = 2, Value = 1500.00m };
            _txtTechnicalDiagnosis = new TextBox { Dock = DockStyle.Fill, MaxLength = 300, Text = "Servicio preventivo programado de 250 horas" };
            pnlLaborDiag.Controls.Add(_nudLaborCost, 0, 0);
            pnlLaborDiag.Controls.Add(_txtTechnicalDiagnosis, 1, 0);
            tlpHeader.Controls.Add(pnlLaborDiag, 1, 6);

            // Fila 7: Botón Crear Orden
            var pnlCreateBtn = new Panel { Dock = DockStyle.Fill };
            _btnCreateOrder = GridViewStyler.CreateActionButton("Crear Orden de Mantenimiento", GridViewStyler.CorporateSuccessGreen, 260, 32);
            _btnCreateOrder.Click += OnCreateOrderClicked;
            pnlCreateBtn.Controls.Add(_btnCreateOrder);
            tlpHeader.Controls.Add(pnlCreateBtn, 1, 7);

            grpHeader.Controls.Add(tlpHeader);
            topPanel.Controls.Add(grpHeader, 0, 0);

            // Columna 2 Superior: Detalle de Refacciones e Insumos + Cierre y Liberación
            var pnlRightTop = new Panel { Dock = DockStyle.Fill, Padding = new Padding(6, 0, 0, 0) };

            var grpDetails = new GroupBox
            {
                Text = "Gestión de Refacciones, Lubricantes y Conclusión de Servicio",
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
                tlpDetails.RowStyles.Add(new RowStyle(SizeType.Absolute, 35f));

            // Fila 0: Concepto / Refacción
            tlpDetails.Controls.Add(new Label { Text = "Refacción / Tarea:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 0);
            _txtPartDescription = new TextBox { Dock = DockStyle.Fill, MaxLength = 150, Text = "Filtro de Aceite de Motor 15W40" };
            tlpDetails.Controls.Add(_txtPartDescription, 1, 0);

            // Fila 1: Tipo de Ítem y Unidad Métrica
            tlpDetails.Controls.Add(new Label { Text = "Tipo Ítem / U. Métrica:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 1);
            var pnlItemUnit = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            pnlItemUnit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60f));
            pnlItemUnit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));
            _cboItemType = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            _cboItemType.Items.AddRange(new object[] { "SparePart", "LubricantLiters", "LaborHours", "ExternalService" });
            _cboItemType.SelectedIndex = 0;

            _cboMetricUnitCode = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            _cboMetricUnitCode.Items.AddRange(new object[] { "PZA", "L", "KG", "M", "H" });
            _cboMetricUnitCode.SelectedIndex = 0;

            pnlItemUnit.Controls.Add(_cboItemType, 0, 0);
            pnlItemUnit.Controls.Add(_cboMetricUnitCode, 1, 0);
            tlpDetails.Controls.Add(pnlItemUnit, 1, 1);

            // Fila 2: Cantidad y Costo Unitario
            tlpDetails.Controls.Add(new Label { Text = "Cantidad / Costo Unit.:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 2);
            var pnlQtyCost = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            pnlQtyCost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            pnlQtyCost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            _nudQuantity = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 0.01m, Maximum = 10000m, DecimalPlaces = 2, Value = 1.00m };
            _nudUnitCost = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 0m, Maximum = 500000m, DecimalPlaces = 2, Value = 450.00m };
            pnlQtyCost.Controls.Add(_nudQuantity, 0, 0);
            pnlQtyCost.Controls.Add(_nudUnitCost, 1, 0);
            tlpDetails.Controls.Add(pnlQtyCost, 1, 2);

            // Fila 3: Botón Agregar Detalle
            var pnlAddDetailBtn = new Panel { Dock = DockStyle.Fill };
            _btnAddDetail = GridViewStyler.CreateActionButton("Agregar Refacción / Tarea al Detalle", GridViewStyler.CorporatePrimaryBlue, 270, 32);
            _btnAddDetail.Click += OnAddDetailClicked;
            pnlAddDetailBtn.Controls.Add(_btnAddDetail);
            tlpDetails.Controls.Add(pnlAddDetailBtn, 1, 3);

            // Fila 4: Conclusión de Mantenimiento (Horómetro de Salida y Botón Liberar)
            tlpDetails.Controls.Add(new Label { Text = "Horóm. Salida (h):", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 4);
            _nudHourMeterAtExit = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 0m, Maximum = 999999m, DecimalPlaces = 2 };
            tlpDetails.Controls.Add(_nudHourMeterAtExit, 1, 4);

            // Fila 5: Botón Concluir y Liberar Unidad
            var pnlCompleteBtn = new Panel { Dock = DockStyle.Fill };
            _btnCompleteOrder = GridViewStyler.CreateActionButton("Concluir Mantenimiento y Liberar Unidad (AVAILABLE)", GridViewStyler.CorporateAccentAmber, 360, 32);
            _btnCompleteOrder.Click += OnCompleteOrderClicked;
            pnlCompleteBtn.Controls.Add(_btnCompleteOrder);
            tlpDetails.Controls.Add(pnlCompleteBtn, 1, 5);

            grpDetails.Controls.Add(tlpDetails);
            pnlRightTop.Controls.Add(grpDetails);
            topPanel.Controls.Add(pnlRightTop, 1, 0);

            splitMain.Panel1.Controls.Add(topPanel);

            // SECCIÓN INFERIOR: Maestro-Detalle de Órdenes y Partidas de Taller
            var grpOrdersGrid = new GroupBox
            {
                Text = "Órdenes de Mantenimiento Registradas y Partidas de Taller (Maestro-Detalle)",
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
            _cboStatusFilter.Items.AddRange(new object[] { "Todos", "Open", "InProgress", "Completed", "Cancelled" });
            _cboStatusFilter.SelectedIndex = 0;
            _cboStatusFilter.SelectedIndexChanged += (s, e) => LoadMaintenanceOrders();
            pnlToolBar.Controls.Add(_cboStatusFilter);

            _btnRefresh = GridViewStyler.CreateActionButton("Actualizar", GridViewStyler.CorporatePrimaryBlue, 110, 28);
            _btnRefresh.Click += (s, e) => LoadMaintenanceOrders();
            pnlToolBar.Controls.Add(_btnRefresh);

            _btnExportCsv = GridViewStyler.CreateActionButton("Exportar CSV", GridViewStyler.CorporateDarkNavy, 120, 28);
            _btnExportCsv.Click += (s, e) => GridViewStyler.ExportDataGridViewToCsv(_dgvMaintenanceOrders, "Ordenes_Mantenimiento.csv");
            pnlToolBar.Controls.Add(_btnExportCsv);

            _lblSelectedOrderSummary = new Label
            {
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(15, 7, 4, 4),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                ForeColor = GridViewStyler.CorporatePrimaryBlue,
                Text = "Mano de Obra: $0.00 | Refacciones: $0.00 | Total: $0.00 MXN"
            };
            pnlToolBar.Controls.Add(_lblSelectedOrderSummary);

            var splitDetail = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 680,
                Padding = new Padding(0)
            };

            _dgvMaintenanceOrders = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvMaintenanceOrders, readOnly: true);
            _dgvMaintenanceOrders.SelectionChanged += OnOrderSelectionChanged;

            _dgvMaintenanceDetails = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvMaintenanceDetails, readOnly: true);

            var pnlMasterWrap = new Panel { Dock = DockStyle.Fill };
            pnlMasterWrap.Controls.Add(_dgvMaintenanceOrders);
            pnlMasterWrap.Controls.Add(new Label { Dock = DockStyle.Top, Height = 20, Text = "Encabezados de Órdenes de Servicio (MaintenanceOrderHeaders):", Font = new Font("Segoe UI", 8.25f, FontStyle.Bold) });

            var pnlDetailWrap = new Panel { Dock = DockStyle.Fill };
            pnlDetailWrap.Controls.Add(_dgvMaintenanceDetails);
            pnlDetailWrap.Controls.Add(new Label { Dock = DockStyle.Top, Height = 20, Text = "Refacciones y Servicios de la Orden (MaintenanceOrderDetails):", Font = new Font("Segoe UI", 8.25f, FontStyle.Bold) });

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
            _txtOrderFolio.Text = $"ORD-MNT-{DateTime.Now:yyyyMMdd}-{DateTime.Now:HHmmss}";
        }

        private void LoadCatalogs()
        {
            try
            {
                // Unidades
                var dtUnits = _machineryRepo.GetAvailableMachineryUnitsView();
                _cboUnit.DisplayMember = "UnitInternalCode";
                _cboUnit.ValueMember = "UnitId";
                _cboUnit.DataSource = dtUnits;

                // Tipos de Mantenimiento
                var dtTypes = _catalogRepo.GetMaintenanceTypes(onlyActive: true);
                _cboMaintenanceType.DisplayMember = "TypeName";
                _cboMaintenanceType.ValueMember = "MaintenanceTypeId";
                _cboMaintenanceType.DataSource = dtTypes;

                // Técnicos
                var dtTechs = _employeeRepo.GetEmployees();
                _cboTechnician.DisplayMember = "FullName";
                _cboTechnician.ValueMember = "EmployeeId";
                _cboTechnician.DataSource = dtTechs;

                if (SessionContext.CurrentEmployeeId > 0)
                {
                    _cboTechnician.SelectedValue = SessionContext.CurrentEmployeeId;
                }

                // Proveedores
                var dtSuppliers = _supplierRepo.GetSuppliers(onlyActive: true);
                _cboSupplier.DisplayMember = "CompanyName";
                _cboSupplier.ValueMember = "SupplierId";
                _cboSupplier.DataSource = dtSuppliers;
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Catálogos de Mantenimiento");
            }
        }

        private void OnUnitChanged(object? sender, EventArgs e)
        {
            if (_cboUnit.SelectedItem is DataRowView rowView)
            {
                if (rowView.Row.Table.Columns.Contains("CurrentHourMeter") && rowView["CurrentHourMeter"] != DBNull.Value)
                {
                    decimal currentHour = Convert.ToDecimal(rowView["CurrentHourMeter"]);
                    _nudHourMeterAtEntry.Value = Math.Max(_nudHourMeterAtEntry.Minimum, currentHour);
                    _nudHourMeterAtExit.Value = Math.Max(_nudHourMeterAtExit.Minimum, currentHour);
                }
            }
        }

        private void OnMaintenanceTypeChanged(object? sender, EventArgs e)
        {
            if (_cboMaintenanceType.SelectedItem is DataRowView rowView)
            {
                if (rowView.Row.Table.Columns.Contains("BaseLaborCost") && rowView["BaseLaborCost"] != DBNull.Value)
                {
                    _nudLaborCost.Value = Convert.ToDecimal(rowView["BaseLaborCost"]);
                }
            }
        }

        private void OnCreateOrderClicked(object? sender, EventArgs e)
        {
            try
            {
                if (!PermissionGuardService.CanManageMaintenanceAndPurchases())
                {
                    ErrorHandler.ShowWarning("El rol actual del usuario no cuenta con privilegios para crear órdenes de mantenimiento.");
                    return;
                }

                if (string.IsNullOrWhiteSpace(_txtOrderFolio.Text))
                {
                    ErrorHandler.ShowWarning("Debe especificar un folio de orden de mantenimiento.");
                    return;
                }

                if (_cboUnit.SelectedValue == null)
                {
                    ErrorHandler.ShowWarning("Debe seleccionar una unidad de maquinaria para el mantenimiento.");
                    return;
                }

                if (_cboMaintenanceType.SelectedValue == null)
                {
                    ErrorHandler.ShowWarning("Debe seleccionar el tipo de mantenimiento a ejecutar.");
                    return;
                }

                int unitId = Convert.ToInt32(_cboUnit.SelectedValue);
                int maintTypeId = Convert.ToInt32(_cboMaintenanceType.SelectedValue);
                int techId = _cboTechnician.SelectedValue != null ? Convert.ToInt32(_cboTechnician.SelectedValue) : SessionContext.CurrentEmployeeId;

                int? supplierId = null;
                if (_cboSupplier.SelectedValue != null && int.TryParse(_cboSupplier.SelectedValue.ToString(), out int sId) && sId > 0)
                {
                    supplierId = sId;
                }

                int newOrderId = _maintRepo.CreateMaintenanceOrder(
                    orderFolio: _txtOrderFolio.Text.Trim(),
                    unitId: unitId,
                    maintenanceTypeId: maintTypeId,
                    technicianEmployeeId: techId,
                    supplierId: supplierId,
                    scheduledCompletionDate: _dtpScheduledCompletion.Value.Date,
                    hourMeterAtEntry: _nudHourMeterAtEntry.Value,
                    laborCost: _nudLaborCost.Value,
                    technicalDiagnosis: _txtTechnicalDiagnosis.Text.Trim());

                ErrorHandler.ShowInfo(
                    $"Orden de mantenimiento creada exitosamente con ID #{newOrderId} y Folio '{_txtOrderFolio.Text.Trim()}'.\n" +
                    "La unidad ha sido ingresada a taller y su estado actualizado a MAINT_PREV / MAINT_CORR.",
                    "Orden Aperturada");

                GenerateNextFolio();
                LoadMaintenanceOrders();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Creación de Orden de Mantenimiento");
            }
        }

        private void OnAddDetailClicked(object? sender, EventArgs e)
        {
            try
            {
                if (!PermissionGuardService.CanManageMaintenanceAndPurchases())
                {
                    ErrorHandler.ShowWarning("El rol actual del usuario no cuenta con privilegios para modificar órdenes de mantenimiento.");
                    return;
                }

                if (_dgvMaintenanceOrders.CurrentRow == null || _dgvMaintenanceOrders.CurrentRow.DataBoundItem is not DataRowView orderRow)
                {
                    ErrorHandler.ShowWarning("Debe seleccionar primero una orden de mantenimiento de la grilla inferior.");
                    return;
                }

                int orderId = Convert.ToInt32(orderRow["MaintenanceOrderId"]);
                string status = orderRow["OrderStatus"]?.ToString() ?? string.Empty;

                if (string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(status, "Cancelled", StringComparison.OrdinalIgnoreCase))
                {
                    ErrorHandler.ShowWarning($"No es posible agregar refacciones a una orden en estado '{status}'.");
                    return;
                }

                if (string.IsNullOrWhiteSpace(_txtPartDescription.Text))
                {
                    ErrorHandler.ShowWarning("Debe especificar la descripción de la refacción, lubricante o tarea.");
                    return;
                }

                string itemType = _cboItemType.SelectedItem?.ToString() ?? "SparePart";
                string metricUnit = _cboMetricUnitCode.SelectedItem?.ToString() ?? "PZA";

                int detailId = _maintRepo.AddMaintenanceOrderDetail(
                    maintenanceOrderId: orderId,
                    description: _txtPartDescription.Text.Trim(),
                    itemType: itemType,
                    quantity: _nudQuantity.Value,
                    metricUnitCode: metricUnit,
                    unitCost: _nudUnitCost.Value);

                ErrorHandler.ShowInfo(
                    $"Partida agregada exitosamente con ID #{detailId}.\nTotales de la orden #{orderId} recalculados.",
                    "Detalle Agregado");

                LoadMaintenanceOrders();
                LoadOrderDetails(orderId);
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Adición de Partida a Orden de Mantenimiento");
            }
        }

        private void OnCompleteOrderClicked(object? sender, EventArgs e)
        {
            try
            {
                if (!PermissionGuardService.CanManageMaintenanceAndPurchases())
                {
                    ErrorHandler.ShowWarning("El rol actual del usuario no cuenta con privilegios para concluir mantenimientos.");
                    return;
                }

                if (_dgvMaintenanceOrders.CurrentRow == null || _dgvMaintenanceOrders.CurrentRow.DataBoundItem is not DataRowView orderRow)
                {
                    ErrorHandler.ShowWarning("Debe seleccionar la orden de mantenimiento a concluir en la grilla inferior.");
                    return;
                }

                int orderId = Convert.ToInt32(orderRow["MaintenanceOrderId"]);
                string status = orderRow["OrderStatus"]?.ToString() ?? string.Empty;

                if (string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase))
                {
                    ErrorHandler.ShowWarning("La orden seleccionada ya se encuentra concluida.");
                    return;
                }

                decimal entryHour = Convert.ToDecimal(orderRow["HourMeterAtEntry"]);
                if (_nudHourMeterAtExit.Value < entryHour)
                {
                    ErrorHandler.ShowWarning($"El horómetro de salida ({_nudHourMeterAtExit.Value:N2} h) no puede ser menor al de entrada ({entryHour:N2} h).");
                    return;
                }

                if (!ErrorHandler.ConfirmAction(
                    $"¿Confirma concluir la orden #{orderId} y liberar la unidad {orderRow["UnitInternalCode"]} a estado AVAILABLE con horómetro {_nudHourMeterAtExit.Value:N2} h?",
                    "Confirmar Conclusión de Mantenimiento"))
                {
                    return;
                }

                _maintRepo.CompleteMaintenanceOrder(orderId, _nudHourMeterAtExit.Value);

                ErrorHandler.ShowInfo(
                    $"Orden de mantenimiento #{orderId} concluida exitosamente.\n" +
                    $"La unidad {orderRow["UnitInternalCode"]} ha sido liberada a patio (AVAILABLE) y su último servicio actualizado.",
                    "Mantenimiento Concluido");

                LoadMaintenanceOrders();
                LoadOrderDetails(orderId);
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Conclusión de Orden de Mantenimiento");
            }
        }

        private void LoadMaintenanceOrders()
        {
            try
            {
                string? statusFilter = _cboStatusFilter.SelectedItem?.ToString();
                int? branchId = SessionContext.CurrentBranchId > 0 ? SessionContext.CurrentBranchId : null;

                var dt = _maintRepo.GetMaintenanceOrders(branchId, statusFilter);
                _dgvMaintenanceOrders.DataSource = dt;

                if (_dgvMaintenanceOrders.Columns.Contains("MaintenanceOrderId"))
                    _dgvMaintenanceOrders.Columns["MaintenanceOrderId"].HeaderText = "ID";
                if (_dgvMaintenanceOrders.Columns.Contains("OrderFolio"))
                    _dgvMaintenanceOrders.Columns["OrderFolio"].HeaderText = "Folio";
                if (_dgvMaintenanceOrders.Columns.Contains("UnitInternalCode"))
                    _dgvMaintenanceOrders.Columns["UnitInternalCode"].HeaderText = "Código Unidad";
                if (_dgvMaintenanceOrders.Columns.Contains("ModelName"))
                    _dgvMaintenanceOrders.Columns["ModelName"].HeaderText = "Modelo";
                if (_dgvMaintenanceOrders.Columns.Contains("MaintenanceTypeName"))
                    _dgvMaintenanceOrders.Columns["MaintenanceTypeName"].HeaderText = "Tipo Servicio";
                if (_dgvMaintenanceOrders.Columns.Contains("TechnicianFullName"))
                    _dgvMaintenanceOrders.Columns["TechnicianFullName"].HeaderText = "Técnico";
                if (_dgvMaintenanceOrders.Columns.Contains("OpenedDate"))
                    _dgvMaintenanceOrders.Columns["OpenedDate"].HeaderText = "Fecha Apertura";
                if (_dgvMaintenanceOrders.Columns.Contains("OrderStatus"))
                    _dgvMaintenanceOrders.Columns["OrderStatus"].HeaderText = "Estado";
                if (_dgvMaintenanceOrders.Columns.Contains("HourMeterAtEntry"))
                {
                    _dgvMaintenanceOrders.Columns["HourMeterAtEntry"].HeaderText = "Horóm. Entrada";
                    _dgvMaintenanceOrders.Columns["HourMeterAtEntry"].DefaultCellStyle.Format = "N2";
                }
                if (_dgvMaintenanceOrders.Columns.Contains("HourMeterAtExit"))
                {
                    _dgvMaintenanceOrders.Columns["HourMeterAtExit"].HeaderText = "Horóm. Salida";
                    _dgvMaintenanceOrders.Columns["HourMeterAtExit"].DefaultCellStyle.Format = "N2";
                }
                if (_dgvMaintenanceOrders.Columns.Contains("LaborCost"))
                {
                    _dgvMaintenanceOrders.Columns["LaborCost"].HeaderText = "Mano de Obra";
                    _dgvMaintenanceOrders.Columns["LaborCost"].DefaultCellStyle.Format = "C2";
                }
                if (_dgvMaintenanceOrders.Columns.Contains("PartsCost"))
                {
                    _dgvMaintenanceOrders.Columns["PartsCost"].HeaderText = "Refacciones";
                    _dgvMaintenanceOrders.Columns["PartsCost"].DefaultCellStyle.Format = "C2";
                }
                if (_dgvMaintenanceOrders.Columns.Contains("TotalMaintenanceCost"))
                {
                    _dgvMaintenanceOrders.Columns["TotalMaintenanceCost"].HeaderText = "Costo Total";
                    _dgvMaintenanceOrders.Columns["TotalMaintenanceCost"].DefaultCellStyle.Format = "C2";
                }

                string[] hiddenCols = { "UnitId", "SerialNumber", "ModelCode", "MaintenanceTypeId", "MaintenanceTypeCode", "IsPreventive", "TechnicianEmployeeId", "SupplierId", "SupplierCompanyName", "OriginInspectionId", "ScheduledCompletionDate", "ActualCompletionDate", "TechnicalDiagnosis", "BranchId", "BranchName" };
                foreach (var col in hiddenCols)
                {
                    if (_dgvMaintenanceOrders.Columns.Contains(col))
                        _dgvMaintenanceOrders.Columns[col].Visible = false;
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Órdenes de Mantenimiento");
            }
        }

        private void OnOrderSelectionChanged(object? sender, EventArgs e)
        {
            if (_dgvMaintenanceOrders.CurrentRow != null && _dgvMaintenanceOrders.CurrentRow.DataBoundItem is DataRowView rowView)
            {
                int orderId = Convert.ToInt32(rowView["MaintenanceOrderId"]);
                LoadOrderDetails(orderId);

                decimal labor = Convert.ToDecimal(rowView["LaborCost"]);
                decimal parts = Convert.ToDecimal(rowView["PartsCost"]);
                decimal total = Convert.ToDecimal(rowView["TotalMaintenanceCost"]);

                _lblSelectedOrderSummary.Text = $"Mano de Obra: {MetricUnitFormatter.FormatCurrency(labor)} | Refacciones: {MetricUnitFormatter.FormatCurrency(parts)} | Total: {MetricUnitFormatter.FormatCurrency(total)}";

                decimal entryHour = Convert.ToDecimal(rowView["HourMeterAtEntry"]);
                _nudHourMeterAtExit.Value = Math.Max(_nudHourMeterAtExit.Minimum, entryHour);

                string status = rowView["OrderStatus"]?.ToString() ?? string.Empty;
                bool isClosed = string.Equals(status, "Completed", StringComparison.OrdinalIgnoreCase) || string.Equals(status, "Cancelled", StringComparison.OrdinalIgnoreCase);
                _btnAddDetail.Enabled = !isClosed && PermissionGuardService.CanManageMaintenanceAndPurchases();
                _btnCompleteOrder.Enabled = !isClosed && PermissionGuardService.CanManageMaintenanceAndPurchases();
            }
            else
            {
                _dgvMaintenanceDetails.DataSource = null;
                _lblSelectedOrderSummary.Text = "Mano de Obra: $0.00 | Refacciones: $0.00 | Total: $0.00 MXN";
            }
        }

        private void LoadOrderDetails(int orderId)
        {
            try
            {
                var dtDetails = _maintRepo.GetMaintenanceOrderDetails(orderId);
                _dgvMaintenanceDetails.DataSource = dtDetails;

                if (_dgvMaintenanceDetails.Columns.Contains("MaintenanceDetailId"))
                    _dgvMaintenanceDetails.Columns["MaintenanceDetailId"].HeaderText = "Partida #";
                if (_dgvMaintenanceDetails.Columns.Contains("TaskOrPartDescription"))
                    _dgvMaintenanceDetails.Columns["TaskOrPartDescription"].HeaderText = "Descripción";
                if (_dgvMaintenanceDetails.Columns.Contains("ItemType"))
                    _dgvMaintenanceDetails.Columns["ItemType"].HeaderText = "Tipo";
                if (_dgvMaintenanceDetails.Columns.Contains("Quantity"))
                {
                    _dgvMaintenanceDetails.Columns["Quantity"].HeaderText = "Cantidad";
                    _dgvMaintenanceDetails.Columns["Quantity"].DefaultCellStyle.Format = "N2";
                }
                if (_dgvMaintenanceDetails.Columns.Contains("MetricUnitCode"))
                    _dgvMaintenanceDetails.Columns["MetricUnitCode"].HeaderText = "U. Métrica";
                if (_dgvMaintenanceDetails.Columns.Contains("UnitCost"))
                {
                    _dgvMaintenanceDetails.Columns["UnitCost"].HeaderText = "Costo Unit.";
                    _dgvMaintenanceDetails.Columns["UnitCost"].DefaultCellStyle.Format = "C2";
                }
                if (_dgvMaintenanceDetails.Columns.Contains("LineTotalCost"))
                {
                    _dgvMaintenanceDetails.Columns["LineTotalCost"].HeaderText = "Total Línea";
                    _dgvMaintenanceDetails.Columns["LineTotalCost"].DefaultCellStyle.Format = "C2";
                }
                if (_dgvMaintenanceDetails.Columns.Contains("IsCompleted"))
                    _dgvMaintenanceDetails.Columns["IsCompleted"].HeaderText = "Completado";

                if (_dgvMaintenanceDetails.Columns.Contains("MaintenanceOrderId"))
                    _dgvMaintenanceDetails.Columns["MaintenanceOrderId"].Visible = false;
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Detalles de Orden");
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
