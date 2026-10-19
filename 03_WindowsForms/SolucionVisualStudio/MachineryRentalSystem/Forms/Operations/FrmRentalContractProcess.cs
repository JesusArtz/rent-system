using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using MachineryRentalSystem.Data.Repositories;
using MachineryRentalSystem.Models;
using MachineryRentalSystem.Services;
using MachineryRentalSystem.Utils.Helpers;

namespace MachineryRentalSystem.Forms.Operations
{
    /// <summary>
    /// Formulario operativo transaccional para la apertura y gestión de contratos de renta maestro-detalle.
    /// Consume ufn_GetAvailableMachineryByDateRange (TVF), usp_RentalContractCreate, usp_RentalContractAddUnitDetail
    /// y vw_RentalContractsFullSummary.
    /// </summary>
    public sealed class FrmRentalContractProcess : Form
    {
        private static readonly CultureInfo EsMxCulture = new("es-MX");

        private readonly RentalContractRepository _contractRepo;
        private readonly MachineryRepository _machineryRepo;
        private readonly CustomerRepository _customerRepo;
        private readonly CatalogRepository _catalogRepo;
        private readonly EmployeeRepository _employeeRepo;
        private readonly RentalTransactionService _transactionService;

        // Controles de Encabezado de Contrato
        private TextBox _txtContractFolio = null!;
        private ComboBox _cboCustomer = null!;
        private Label _lblCustomerCreditStatus = null!;
        private ComboBox _cboBranch = null!;
        private ComboBox _cboPaymentMethod = null!;
        private ComboBox _cboSupervisor = null!;
        private DateTimePicker _dtpStartDate = null!;
        private DateTimePicker _dtpEndDate = null!;
        private TextBox _txtDeliveryAddress = null!;
        private NumericUpDown _nudDeliveryDistanceKm = null!;
        private TextBox _txtNotes = null!;

        // Controles de Disponibilidad y Desglose Financiero
        private Button _btnCheckAvailability = null!;
        private DataGridView _dgvAvailableUnits = null!;
        private Label _lblRentalDays = null!;
        private Label _lblBaseSubtotal = null!;
        private Label _lblCommercialDiscount = null!;
        private Label _lblTransportFee = null!;
        private Label _lblSecurityDeposit = null!;
        private Label _lblTax = null!;
        private Label _lblGrandTotal = null!;

        // Botonera de Acciones
        private Button _btnCreateContract = null!;
        private Button _btnAddAdditionalUnit = null!;
        private Button _btnRefreshContracts = null!;
        private Button _btnExportContractsCsv = null!;

        // Maestro-Detalle de Contratos Existentes
        private DataGridView _dgvContracts = null!;
        private DataGridView _dgvContractDetails = null!;
        private TextBox _txtSearchContracts = null!;
        private ComboBox _cboFilterStatus = null!;

        public FrmRentalContractProcess(
            RentalContractRepository? contractRepo = null,
            MachineryRepository? machineryRepo = null,
            CustomerRepository? customerRepo = null,
            CatalogRepository? catalogRepo = null,
            EmployeeRepository? employeeRepo = null,
            RentalTransactionService? transactionService = null)
        {
            _contractRepo = contractRepo ?? new RentalContractRepository();
            _machineryRepo = machineryRepo ?? new MachineryRepository();
            _customerRepo = customerRepo ?? new CustomerRepository();
            _catalogRepo = catalogRepo ?? new CatalogRepository();
            _employeeRepo = employeeRepo ?? new EmployeeRepository();
            _transactionService = transactionService ?? new RentalTransactionService(_contractRepo);

            InitializeComponent();
            LoadCatalogs();
            GenerateNextFolio();
            ApplySecurityPermissions();
            LoadContractsSummary();
        }

        private void InitializeComponent()
        {
            Text = "Apertura de Contratos de Renta (Maestro-Detalle Transaccional) — MachineryRentalDB";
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
                Text = "Apertura de Contratos de Renta (Maestro-Detalle Transaccional)",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 8)
            };

            var lblSubtitle = new Label
            {
                Text = "Emisión atómica de contratos con validación TVF de disponibilidad por fechas, límite de crédito, flete y tarifas métricas",
                ForeColor = Color.FromArgb(200, 215, 235),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                AutoSize = true,
                Location = new Point(18, 35)
            };

            headerPanel.Controls.Add(lblTitle);
            headerPanel.Controls.Add(lblSubtitle);

            // 2. Contenedor Principal Dividido: Superior (Formulario de Emisión) / Inferior (Historial Maestro-Detalle)
            var splitMain = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterDistance = 450,
                Padding = new Padding(10)
            };

            // SECCIÓN SUPERIOR: Datos del Contrato + Grilla de Disponibilidad + Desglose Financiero
            var topPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(0)
            };
            topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48f));
            topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52f));

            // Columna 1 Superior: Entradas del Encabezado
            var grpHeader = new GroupBox
            {
                Text = "Datos de Cabecera del Contrato de Renta",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                Padding = new Padding(12)
            };

            var tlpInputs = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 8,
                Font = new Font("Segoe UI", 9f, FontStyle.Regular)
            };
            tlpInputs.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130f));
            tlpInputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            for (int r = 0; r < 8; r++)
                tlpInputs.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));

            // Fila 0: Folio
            tlpInputs.Controls.Add(new Label { Text = "Folio Contrato:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 0);
            _txtContractFolio = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9f, FontStyle.Bold), MaxLength = 25 };
            tlpInputs.Controls.Add(_txtContractFolio, 1, 0);

            // Fila 1: Cliente y Badge de Crédito
            tlpInputs.Controls.Add(new Label { Text = "Cliente:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 1);
            var pnlCustomer = new Panel { Dock = DockStyle.Fill };
            _cboCustomer = new ComboBox { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList, Height = 25 };
            _cboCustomer.SelectedIndexChanged += OnCustomerChanged;

            _lblCustomerCreditStatus = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 18,
                Text = "Crédito Disponible: $0.00 MXN",
                Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
                ForeColor = GridViewStyler.CorporatePrimaryBlue
            };
            pnlCustomer.Controls.Add(_cboCustomer);
            pnlCustomer.Controls.Add(_lblCustomerCreditStatus);
            tlpInputs.Controls.Add(pnlCustomer, 1, 1);

            // Fila 2: Sucursal y Supervisor
            tlpInputs.Controls.Add(new Label { Text = "Sucursal / Supervisor:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 2);
            var pnlBranchSup = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            pnlBranchSup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            pnlBranchSup.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            _cboBranch = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            _cboSupervisor = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            pnlBranchSup.Controls.Add(_cboBranch, 0, 0);
            pnlBranchSup.Controls.Add(_cboSupervisor, 1, 0);
            tlpInputs.Controls.Add(pnlBranchSup, 1, 2);

            // Fila 3: Rango de Fechas
            tlpInputs.Controls.Add(new Label { Text = "Fechas (Inicio / Fin):", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 3);
            var pnlDates = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            pnlDates.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            pnlDates.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            _dtpStartDate = new DateTimePicker { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            _dtpEndDate = new DateTimePicker { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(5) };
            _dtpStartDate.ValueChanged += (s, e) => RecalculateBillingEstimate();
            _dtpEndDate.ValueChanged += (s, e) => RecalculateBillingEstimate();
            pnlDates.Controls.Add(_dtpStartDate, 0, 0);
            pnlDates.Controls.Add(_dtpEndDate, 1, 0);
            tlpInputs.Controls.Add(pnlDates, 1, 3);

            // Fila 4: Forma de Pago y Distancia Km
            tlpInputs.Controls.Add(new Label { Text = "Pago / Distancia (km):", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 4);
            var pnlPayKm = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            pnlPayKm.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60f));
            pnlPayKm.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));
            _cboPaymentMethod = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            _nudDeliveryDistanceKm = new NumericUpDown
            {
                Dock = DockStyle.Fill,
                Minimum = 0m,
                Maximum = 5000m,
                DecimalPlaces = 2,
                Value = 15.00m
            };
            _nudDeliveryDistanceKm.ValueChanged += (s, e) => RecalculateBillingEstimate();
            pnlPayKm.Controls.Add(_cboPaymentMethod, 0, 0);
            pnlPayKm.Controls.Add(_nudDeliveryDistanceKm, 1, 0);
            tlpInputs.Controls.Add(pnlPayKm, 1, 4);

            // Fila 5: Dirección de Entrega
            tlpInputs.Controls.Add(new Label { Text = "Dirección de Entrega:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 5);
            _txtDeliveryAddress = new TextBox { Dock = DockStyle.Fill, MaxLength = 350, Text = "Sitio de Obra / Frente 1" };
            tlpInputs.Controls.Add(_txtDeliveryAddress, 1, 5);

            // Fila 6: Notas / Observaciones
            tlpInputs.Controls.Add(new Label { Text = "Observaciones:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 6);
            _txtNotes = new TextBox { Dock = DockStyle.Fill, MaxLength = 250, Text = "Apertura estándar sujeta a inspección física en sitio" };
            tlpInputs.Controls.Add(_txtNotes, 1, 6);

            // Fila 7: Botón de Apertura Transaccional
            var pnlCreateBtn = new Panel { Dock = DockStyle.Fill };
            _btnCreateContract = GridViewStyler.CreateActionButton("Aperturar Contrato Transaccional (usp_RentalContractCreate)", GridViewStyler.CorporateSuccessGreen, 320, 36);
            _btnCreateContract.Click += OnCreateContractClicked;
            pnlCreateBtn.Controls.Add(_btnCreateContract);
            tlpInputs.Controls.Add(pnlCreateBtn, 1, 7);

            grpHeader.Controls.Add(tlpInputs);
            topPanel.Controls.Add(grpHeader, 0, 0);

            // Columna 2 Superior: Consulta de Disponibilidad TVF + Grilla + Desglose Financiero
            var pnlAvailabilityAndBilling = new Panel { Dock = DockStyle.Fill, Padding = new Padding(6, 0, 0, 0) };

            var grpAvailability = new GroupBox
            {
                Text = "Maquinaria Disponible en Rango de Fechas — Función TVF ufn_GetAvailableMachineryByDateRange",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                Padding = new Padding(10)
            };

            var pnlQueryBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 40,
                FlowDirection = FlowDirection.LeftToRight
            };

            _btnCheckAvailability = GridViewStyler.CreateActionButton("Consultar Maquinaria Disponible (TVF)", GridViewStyler.CorporatePrimaryBlue, 260, 32);
            _btnCheckAvailability.Click += (s, e) => QueryAvailableMachinery();

            _btnAddAdditionalUnit = GridViewStyler.CreateActionButton("Agregar Unidad a Contrato Activo", GridViewStyler.CorporateAccentAmber, 230, 32);
            _btnAddAdditionalUnit.Click += OnAddAdditionalUnitClicked;

            pnlQueryBar.Controls.Add(_btnCheckAvailability);
            pnlQueryBar.Controls.Add(_btnAddAdditionalUnit);

            _dgvAvailableUnits = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvAvailableUnits, readOnly: true);
            _dgvAvailableUnits.SelectionChanged += (s, e) => RecalculateBillingEstimate();

            // Panel Inferior del Grupo: Tarjeta de Desglose Financiero
            var pnlBillingBreakdown = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 85,
                BackColor = Color.FromArgb(240, 244, 250),
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(8)
            };

            var flpBreakdown = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight
            };

            _lblRentalDays = new Label { AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = Color.FromArgb(30, 45, 65), Margin = new Padding(4, 4, 12, 4), Text = "Días: 5" };
            _lblBaseSubtotal = new Label { AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Regular), ForeColor = Color.FromArgb(30, 45, 65), Margin = new Padding(4, 4, 12, 4), Text = "Subtotal: $0.00" };
            _lblCommercialDiscount = new Label { AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Regular), ForeColor = Color.FromArgb(180, 50, 30), Margin = new Padding(4, 4, 12, 4), Text = "Descuento: $0.00" };
            _lblTransportFee = new Label { AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Regular), ForeColor = Color.FromArgb(30, 45, 65), Margin = new Padding(4, 4, 12, 4), Text = "Flete: $0.00" };
            _lblSecurityDeposit = new Label { AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Regular), ForeColor = Color.FromArgb(30, 45, 65), Margin = new Padding(4, 4, 12, 4), Text = "Garantía: $0.00" };
            _lblTax = new Label { AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Regular), ForeColor = Color.FromArgb(30, 45, 65), Margin = new Padding(4, 4, 12, 4), Text = "IVA 16%: $0.00" };
            _lblGrandTotal = new Label { AutoSize = true, Font = new Font("Segoe UI", 10.5f, FontStyle.Bold), ForeColor = GridViewStyler.CorporateSuccessGreen, Margin = new Padding(4, 2, 12, 4), Text = "Total: $0.00 MXN" };

            flpBreakdown.Controls.Add(_lblRentalDays);
            flpBreakdown.Controls.Add(_lblBaseSubtotal);
            flpBreakdown.Controls.Add(_lblCommercialDiscount);
            flpBreakdown.Controls.Add(_lblTransportFee);
            flpBreakdown.Controls.Add(_lblSecurityDeposit);
            flpBreakdown.Controls.Add(_lblTax);
            flpBreakdown.Controls.Add(_lblGrandTotal);

            pnlBillingBreakdown.Controls.Add(flpBreakdown);

            grpAvailability.Controls.Add(_dgvAvailableUnits);
            grpAvailability.Controls.Add(pnlBillingBreakdown);
            grpAvailability.Controls.Add(pnlQueryBar);

            pnlAvailabilityAndBilling.Controls.Add(grpAvailability);
            topPanel.Controls.Add(pnlAvailabilityAndBilling, 1, 0);

            splitMain.Panel1.Controls.Add(topPanel);

            // SECCIÓN INFERIOR: Maestro-Detalle de Contratos Activos y sus Unidades
            var grpContracts = new GroupBox
            {
                Text = "Contratos de Renta Registrados y Desglose de Unidades (Maestro-Detalle)",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                Padding = new Padding(10)
            };

            var pnlContractFilters = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 38,
                FlowDirection = FlowDirection.LeftToRight
            };

            pnlContractFilters.Controls.Add(new Label { Text = "Buscar Folio/Cliente:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(4, 7, 4, 4) });
            _txtSearchContracts = new TextBox { Width = 180, Margin = new Padding(4, 4, 10, 4) };
            _txtSearchContracts.TextChanged += (s, e) => LoadContractsSummary();

            pnlContractFilters.Controls.Add(_txtSearchContracts);

            pnlContractFilters.Controls.Add(new Label { Text = "Estado:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(4, 7, 4, 4) });
            _cboFilterStatus = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120, Margin = new Padding(4, 4, 10, 4) };
            _cboFilterStatus.Items.AddRange(new object[] { "Todos", "Draft", "Active", "Overdue", "Completed", "Cancelled" });
            _cboFilterStatus.SelectedIndex = 0;
            _cboFilterStatus.SelectedIndexChanged += (s, e) => LoadContractsSummary();
            pnlContractFilters.Controls.Add(_cboFilterStatus);

            _btnRefreshContracts = GridViewStyler.CreateActionButton("Actualizar", GridViewStyler.CorporatePrimaryBlue, 100, 28);
            _btnRefreshContracts.Click += (s, e) => LoadContractsSummary();
            pnlContractFilters.Controls.Add(_btnRefreshContracts);

            _btnExportContractsCsv = GridViewStyler.CreateActionButton("Exportar CSV", GridViewStyler.CorporateDarkNavy, 120, 28);
            _btnExportContractsCsv.Click += (s, e) => GridViewStyler.ExportDataGridViewToCsv(_dgvContracts, "Contratos_Renta.csv");
            pnlContractFilters.Controls.Add(_btnExportContractsCsv);

            var splitDetail = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 650,
                Padding = new Padding(0)
            };

            _dgvContracts = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvContracts, readOnly: true);
            _dgvContracts.SelectionChanged += OnContractSelectionChanged;

            _dgvContractDetails = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvContractDetails, readOnly: true);

            var pnlMasterWrap = new Panel { Dock = DockStyle.Fill };
            pnlMasterWrap.Controls.Add(_dgvContracts);
            pnlMasterWrap.Controls.Add(new Label { Dock = DockStyle.Top, Height = 20, Text = "Encabezados de Contratos (vw_RentalContractsFullSummary):", Font = new Font("Segoe UI", 8.25f, FontStyle.Bold) });

            var pnlDetailWrap = new Panel { Dock = DockStyle.Fill };
            pnlDetailWrap.Controls.Add(_dgvContractDetails);
            pnlDetailWrap.Controls.Add(new Label { Dock = DockStyle.Top, Height = 20, Text = "Detalles de Maquinaria en el Contrato Seleccionado:", Font = new Font("Segoe UI", 8.25f, FontStyle.Bold) });

            splitDetail.Panel1.Controls.Add(pnlMasterWrap);
            splitDetail.Panel2.Controls.Add(pnlDetailWrap);

            grpContracts.Controls.Add(splitDetail);
            grpContracts.Controls.Add(pnlContractFilters);

            splitMain.Panel2.Controls.Add(grpContracts);

            Controls.Add(splitMain);
            Controls.Add(headerPanel);
        }

        private void GenerateNextFolio()
        {
            _txtContractFolio.Text = $"REN-{DateTime.Now:yyyyMMdd}-{DateTime.Now:HHmmss}";
        }

        private void LoadCatalogs()
        {
            try
            {
                // Clientes
                var dtCustomers = _customerRepo.GetCustomersCreditSummary(onlyActive: true);
                _cboCustomer.DisplayMember = "LegalName";
                _cboCustomer.ValueMember = "CustomerId";
                _cboCustomer.DataSource = dtCustomers;

                // Sucursales
                var dtBranches = _catalogRepo.GetBranches(onlyActive: true);
                _cboBranch.DisplayMember = "BranchName";
                _cboBranch.ValueMember = "BranchId";
                _cboBranch.DataSource = dtBranches;

                if (SessionContext.CurrentBranchId > 0)
                {
                    _cboBranch.SelectedValue = SessionContext.CurrentBranchId;
                }

                // Formas de Pago
                var dtPayment = _catalogRepo.GetPaymentMethods(onlyActive: true);
                _cboPaymentMethod.DisplayMember = "MethodName";
                _cboPaymentMethod.ValueMember = "PaymentMethodId";
                _cboPaymentMethod.DataSource = dtPayment;

                // Supervisores / Empleados
                var dtEmployees = _employeeRepo.GetEmployees();
                _cboSupervisor.DisplayMember = "FullName";
                _cboSupervisor.ValueMember = "EmployeeId";
                _cboSupervisor.DataSource = dtEmployees;

                if (SessionContext.CurrentEmployeeId > 0)
                {
                    _cboSupervisor.SelectedValue = SessionContext.CurrentEmployeeId;
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Catálogos de Contratos");
            }
        }

        private void OnCustomerChanged(object? sender, EventArgs e)
        {
            if (_cboCustomer.SelectedValue != null && int.TryParse(_cboCustomer.SelectedValue.ToString(), out int customerId))
            {
                try
                {
                    decimal availableCredit = _customerRepo.GetCustomerAvailableCredit(customerId);
                    string tier = _customerRepo.GetCustomerTier(customerId);

                    _lblCustomerCreditStatus.Text = $"Nivel: {tier} | Crédito Disp: {MetricUnitFormatter.FormatCurrency(availableCredit)}";
                    _lblCustomerCreditStatus.ForeColor = availableCredit > 0m
                        ? GridViewStyler.CorporateSuccessGreen
                        : GridViewStyler.CorporateDangerRed;

                    RecalculateBillingEstimate();
                }
                catch
                {
                    _lblCustomerCreditStatus.Text = "Crédito Disponible: $0.00 MXN";
                }
            }
        }

        private void QueryAvailableMachinery()
        {
            try
            {
                if (!ValidationHelper.IsValidDateRange(_dtpStartDate.Value, _dtpEndDate.Value))
                {
                    ErrorHandler.ShowWarning("La fecha de fin debe ser posterior o igual a la fecha de inicio.");
                    return;
                }

                int? branchId = null;
                if (_cboBranch.SelectedValue != null && int.TryParse(_cboBranch.SelectedValue.ToString(), out int bId))
                {
                    branchId = bId;
                }

                var dt = _machineryRepo.GetAvailableMachineryByDateRange(_dtpStartDate.Value, _dtpEndDate.Value, branchId, null);
                _dgvAvailableUnits.DataSource = dt;

                if (_dgvAvailableUnits.Columns.Contains("UnitId"))
                    _dgvAvailableUnits.Columns["UnitId"].Visible = false;
                if (_dgvAvailableUnits.Columns.Contains("ModelId"))
                    _dgvAvailableUnits.Columns["ModelId"].Visible = false;
                if (_dgvAvailableUnits.Columns.Contains("CategoryId"))
                    _dgvAvailableUnits.Columns["CategoryId"].Visible = false;
                if (_dgvAvailableUnits.Columns.Contains("BrandId"))
                    _dgvAvailableUnits.Columns["BrandId"].Visible = false;
                if (_dgvAvailableUnits.Columns.Contains("CurrentBranchId"))
                    _dgvAvailableUnits.Columns["CurrentBranchId"].Visible = false;

                if (_dgvAvailableUnits.Columns.Contains("UnitInternalCode"))
                    _dgvAvailableUnits.Columns["UnitInternalCode"].HeaderText = "Código Unidad";
                if (_dgvAvailableUnits.Columns.Contains("ModelName"))
                    _dgvAvailableUnits.Columns["ModelName"].HeaderText = "Modelo";
                if (_dgvAvailableUnits.Columns.Contains("CategoryName"))
                    _dgvAvailableUnits.Columns["CategoryName"].HeaderText = "Categoría";
                if (_dgvAvailableUnits.Columns.Contains("DailyRentalRate"))
                {
                    _dgvAvailableUnits.Columns["DailyRentalRate"].HeaderText = "Tarifa Diaria";
                    _dgvAvailableUnits.Columns["DailyRentalRate"].DefaultCellStyle.Format = "C2";
                }
                if (_dgvAvailableUnits.Columns.Contains("HourlyRentalRate"))
                {
                    _dgvAvailableUnits.Columns["HourlyRentalRate"].HeaderText = "Tarifa Horaria";
                    _dgvAvailableUnits.Columns["HourlyRentalRate"].DefaultCellStyle.Format = "C2";
                }
                if (_dgvAvailableUnits.Columns.Contains("SecurityDepositAmount"))
                {
                    _dgvAvailableUnits.Columns["SecurityDepositAmount"].HeaderText = "Depósito";
                    _dgvAvailableUnits.Columns["SecurityDepositAmount"].DefaultCellStyle.Format = "C2";
                }
                if (_dgvAvailableUnits.Columns.Contains("CurrentHourMeter"))
                {
                    _dgvAvailableUnits.Columns["CurrentHourMeter"].HeaderText = "Horómetro (h)";
                    _dgvAvailableUnits.Columns["CurrentHourMeter"].DefaultCellStyle.Format = "N2";
                }

                RecalculateBillingEstimate();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Consulta de Disponibilidad TVF");
            }
        }

        private void RecalculateBillingEstimate()
        {
            try
            {
                if (_dgvAvailableUnits.CurrentRow == null || _dgvAvailableUnits.CurrentRow.DataBoundItem == null)
                {
                    ResetBillingLabels();
                    return;
                }

                var rowView = (DataRowView)_dgvAvailableUnits.CurrentRow.DataBoundItem;
                decimal dailyRate = Convert.ToDecimal(rowView["DailyRentalRate"]);
                decimal deposit = Convert.ToDecimal(rowView["SecurityDepositAmount"]);

                decimal discountPct = 0m;
                if (_cboCustomer.SelectedItem is DataRowView custRow && custRow.Row.Table.Columns.Contains("DiscountPercentage"))
                {
                    discountPct = Convert.ToDecimal(custRow["DiscountPercentage"]);
                }

                var estimate = RentalBillingCalculatorService.CalculateContractEstimate(
                    _dtpStartDate.Value,
                    _dtpEndDate.Value,
                    dailyRate,
                    deposit,
                    _nudDeliveryDistanceKm.Value,
                    discountPct);

                _lblRentalDays.Text = $"Días: {estimate.RentalDays}";
                _lblBaseSubtotal.Text = $"Subtotal: {MetricUnitFormatter.FormatCurrency(estimate.BaseSubtotal)}";
                _lblCommercialDiscount.Text = $"Descuento ({discountPct:N1}%): {MetricUnitFormatter.FormatCurrency(estimate.DiscountAmount)}";
                _lblTransportFee.Text = $"Flete ({MetricUnitFormatter.FormatDistanceKm(_nudDeliveryDistanceKm.Value)}): {MetricUnitFormatter.FormatCurrency(estimate.TransportFee)}";
                _lblSecurityDeposit.Text = $"Garantía: {MetricUnitFormatter.FormatCurrency(estimate.DepositAmount)}";
                _lblTax.Text = $"IVA 16%: {MetricUnitFormatter.FormatCurrency(estimate.TaxAmount)}";
                _lblGrandTotal.Text = $"Total: {MetricUnitFormatter.FormatCurrency(estimate.TotalAmount)}";
            }
            catch
            {
                ResetBillingLabels();
            }
        }

        private void ResetBillingLabels()
        {
            _lblRentalDays.Text = "Días: 0";
            _lblBaseSubtotal.Text = "Subtotal: $0.00";
            _lblCommercialDiscount.Text = "Descuento: $0.00";
            _lblTransportFee.Text = "Flete: $0.00";
            _lblSecurityDeposit.Text = "Garantía: $0.00";
            _lblTax.Text = "IVA 16%: $0.00";
            _lblGrandTotal.Text = "Total: $0.00 MXN";
        }

        private void OnCreateContractClicked(object? sender, EventArgs e)
        {
            try
            {
                if (!PermissionGuardService.CanCreateContracts())
                {
                    ErrorHandler.ShowWarning("El rol actual del usuario no cuenta con privilegios para aperturar contratos de renta.");
                    return;
                }

                if (string.IsNullOrWhiteSpace(_txtContractFolio.Text))
                {
                    ErrorHandler.ShowWarning("Debe especificar un folio de contrato válido.");
                    return;
                }

                if (_cboCustomer.SelectedValue == null)
                {
                    ErrorHandler.ShowWarning("Debe seleccionar un cliente del catálogo.");
                    return;
                }

                if (_dgvAvailableUnits.CurrentRow == null || _dgvAvailableUnits.CurrentRow.DataBoundItem == null)
                {
                    ErrorHandler.ShowWarning("Debe seleccionar al menos una unidad de maquinaria disponible de la lista antes de aperturar el contrato.");
                    return;
                }

                var rowView = (DataRowView)_dgvAvailableUnits.CurrentRow.DataBoundItem;
                int unitId = Convert.ToInt32(rowView["UnitId"]);

                int customerId = Convert.ToInt32(_cboCustomer.SelectedValue);
                int branchId = _cboBranch.SelectedValue != null ? Convert.ToInt32(_cboBranch.SelectedValue) : SessionContext.CurrentBranchId;
                int paymentMethodId = _cboPaymentMethod.SelectedValue != null ? Convert.ToInt32(_cboPaymentMethod.SelectedValue) : 1;
                int employeeId = SessionContext.CurrentEmployeeId > 0 ? SessionContext.CurrentEmployeeId : 1;

                int? supervisorId = null;
                if (_cboSupervisor.SelectedValue != null && int.TryParse(_cboSupervisor.SelectedValue.ToString(), out int supId))
                {
                    supervisorId = supId;
                }

                var request = new RentalContractRequest
                {
                    ContractFolio = _txtContractFolio.Text.Trim(),
                    CustomerId = customerId,
                    BranchId = branchId,
                    EmployeeId = employeeId,
                    PaymentMethodId = paymentMethodId,
                    ScheduledStartDate = _dtpStartDate.Value.Date,
                    ScheduledEndDate = _dtpEndDate.Value.Date,
                    DeliveryAddress = _txtDeliveryAddress.Text.Trim(),
                    DeliveryDistanceKm = _nudDeliveryDistanceKm.Value,
                    PrimaryUnitId = unitId,
                    ApprovedBySupervisorId = supervisorId,
                    Notes = _txtNotes.Text.Trim()
                };

                int newContractId = _transactionService.CreateMasterDetailContract(request);

                ErrorHandler.ShowInfo(
                    $"Contrato transaccional aperturado exitosamente con ID #{newContractId} y Folio '{request.ContractFolio}'.\n" +
                    $"La unidad interna {rowView["UnitInternalCode"]} ha quedado asignada y pasa a estado RENTED.",
                    "Contrato Generado");

                GenerateNextFolio();
                QueryAvailableMachinery();
                LoadContractsSummary();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Apertura Transaccional de Contrato");
            }
        }

        private void OnAddAdditionalUnitClicked(object? sender, EventArgs e)
        {
            try
            {
                if (!PermissionGuardService.CanCreateContracts())
                {
                    ErrorHandler.ShowWarning("El rol actual del usuario no cuenta con privilegios para modificar contratos.");
                    return;
                }

                if (_dgvContracts.CurrentRow == null || _dgvContracts.CurrentRow.DataBoundItem == null)
                {
                    ErrorHandler.ShowWarning("Seleccione primero un contrato activo de la grilla inferior al cual agregar la unidad complementaria.");
                    return;
                }

                if (_dgvAvailableUnits.CurrentRow == null || _dgvAvailableUnits.CurrentRow.DataBoundItem == null)
                {
                    ErrorHandler.ShowWarning("Seleccione la unidad disponible en la grilla superior que desea agregar al contrato.");
                    return;
                }

                var contractRow = (DataRowView)_dgvContracts.CurrentRow.DataBoundItem;
                int contractId = Convert.ToInt32(contractRow["ContractId"]);
                string status = contractRow["ContractStatus"]?.ToString() ?? string.Empty;

                if (!string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(status, "Draft", StringComparison.OrdinalIgnoreCase))
                {
                    ErrorHandler.ShowWarning($"No es posible agregar unidades a un contrato en estado '{status}'. Debe ser Active o Draft.");
                    return;
                }

                var unitRow = (DataRowView)_dgvAvailableUnits.CurrentRow.DataBoundItem;
                int unitId = Convert.ToInt32(unitRow["UnitId"]);

                if (!ErrorHandler.ConfirmAction(
                    $"¿Confirma agregar la unidad {unitRow["UnitInternalCode"]} ({unitRow["ModelName"]}) al contrato #{contractId}?",
                    "Confirmar Adición de Unidad"))
                {
                    return;
                }

                _contractRepo.AddUnitToContract(contractId, unitId);

                ErrorHandler.ShowInfo(
                    $"Unidad agregada exitosamente al contrato #{contractId}.\nTotales del contrato actualizados y estado de unidad cambiado a RENTED.",
                    "Unidad Agregada");

                QueryAvailableMachinery();
                LoadContractsSummary();
                LoadContractDetails(contractId);
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Adición de Unidad a Contrato");
            }
        }

        private void LoadContractsSummary()
        {
            try
            {
                string? statusFilter = _cboFilterStatus.SelectedItem?.ToString();
                string? searchText = _txtSearchContracts.Text.Trim();

                int? branchId = null;
                if (_cboBranch.SelectedValue != null && int.TryParse(_cboBranch.SelectedValue.ToString(), out int bId))
                {
                    branchId = bId;
                }

                var dt = _contractRepo.GetContractsSummary(branchId, statusFilter, null, null, searchText);
                _dgvContracts.DataSource = dt;

                if (_dgvContracts.Columns.Contains("ContractId"))
                    _dgvContracts.Columns["ContractId"].HeaderText = "ID";
                if (_dgvContracts.Columns.Contains("ContractFolio"))
                    _dgvContracts.Columns["ContractFolio"].HeaderText = "Folio";
                if (_dgvContracts.Columns.Contains("CustomerCode"))
                    _dgvContracts.Columns["CustomerCode"].HeaderText = "Cód. Cliente";
                if (_dgvContracts.Columns.Contains("LegalName"))
                    _dgvContracts.Columns["LegalName"].HeaderText = "Razón Social";
                if (_dgvContracts.Columns.Contains("BranchName"))
                    _dgvContracts.Columns["BranchName"].HeaderText = "Sucursal";
                if (_dgvContracts.Columns.Contains("ContractStatus"))
                    _dgvContracts.Columns["ContractStatus"].HeaderText = "Estado";
                if (_dgvContracts.Columns.Contains("ScheduledStartDate"))
                    _dgvContracts.Columns["ScheduledStartDate"].HeaderText = "F. Inicio";
                if (_dgvContracts.Columns.Contains("ScheduledEndDate"))
                    _dgvContracts.Columns["ScheduledEndDate"].HeaderText = "F. Fin";
                if (_dgvContracts.Columns.Contains("TotalAmount"))
                {
                    _dgvContracts.Columns["TotalAmount"].HeaderText = "Monto Total";
                    _dgvContracts.Columns["TotalAmount"].DefaultCellStyle.Format = "C2";
                }
                if (_dgvContracts.Columns.Contains("DepositAmount"))
                {
                    _dgvContracts.Columns["DepositAmount"].HeaderText = "Depósito";
                    _dgvContracts.Columns["DepositAmount"].DefaultCellStyle.Format = "C2";
                }
                if (_dgvContracts.Columns.Contains("TotalUnitsRented"))
                    _dgvContracts.Columns["TotalUnitsRented"].HeaderText = "Unidades";

                // Ocultar columnas secundarias para mejorar legibilidad
                string[] hiddenCols = { "CustomerId", "TaxId", "BranchId", "EmployeeId", "EmployeeFullName", "PaymentMethodId", "MethodName", "ContractDate", "ActualClosedDate", "DeliveryAddress", "DeliveryDistanceKm", "TransportFee", "SubtotalAmount", "DiscountAmount", "TaxAmount", "AdditionalChargesAmount", "TotalExtraSurcharges" };
                foreach (var col in hiddenCols)
                {
                    if (_dgvContracts.Columns.Contains(col))
                        _dgvContracts.Columns[col].Visible = false;
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Resumen de Contratos");
            }
        }

        private void OnContractSelectionChanged(object? sender, EventArgs e)
        {
            if (_dgvContracts.CurrentRow != null && _dgvContracts.CurrentRow.DataBoundItem is DataRowView rowView)
            {
                int contractId = Convert.ToInt32(rowView["ContractId"]);
                LoadContractDetails(contractId);
            }
            else
            {
                _dgvContractDetails.DataSource = null;
            }
        }

        private void LoadContractDetails(int contractId)
        {
            try
            {
                var dtDetails = _contractRepo.GetContractDetails(contractId);
                _dgvContractDetails.DataSource = dtDetails;

                if (_dgvContractDetails.Columns.Contains("ContractDetailId"))
                    _dgvContractDetails.Columns["ContractDetailId"].HeaderText = "Detalle #";
                if (_dgvContractDetails.Columns.Contains("UnitInternalCode"))
                    _dgvContractDetails.Columns["UnitInternalCode"].HeaderText = "Código Unidad";
                if (_dgvContractDetails.Columns.Contains("ModelName"))
                    _dgvContractDetails.Columns["ModelName"].HeaderText = "Modelo";
                if (_dgvContractDetails.Columns.Contains("RentalDays"))
                    _dgvContractDetails.Columns["RentalDays"].HeaderText = "Días Renta";
                if (_dgvContractDetails.Columns.Contains("AppliedDailyRate"))
                {
                    _dgvContractDetails.Columns["AppliedDailyRate"].HeaderText = "Tarifa Diaria";
                    _dgvContractDetails.Columns["AppliedDailyRate"].DefaultCellStyle.Format = "C2";
                }
                if (_dgvContractDetails.Columns.Contains("StartHourMeter"))
                {
                    _dgvContractDetails.Columns["StartHourMeter"].HeaderText = "Horóm. Inicio";
                    _dgvContractDetails.Columns["StartHourMeter"].DefaultCellStyle.Format = "N2";
                }
                if (_dgvContractDetails.Columns.Contains("EndHourMeter"))
                {
                    _dgvContractDetails.Columns["EndHourMeter"].HeaderText = "Horóm. Fin";
                    _dgvContractDetails.Columns["EndHourMeter"].DefaultCellStyle.Format = "N2";
                }
                if (_dgvContractDetails.Columns.Contains("LineSubtotal"))
                {
                    _dgvContractDetails.Columns["LineSubtotal"].HeaderText = "Subtotal Línea";
                    _dgvContractDetails.Columns["LineSubtotal"].DefaultCellStyle.Format = "C2";
                }
                if (_dgvContractDetails.Columns.Contains("IsReturned"))
                    _dgvContractDetails.Columns["IsReturned"].HeaderText = "Devuelta";

                string[] hiddenCols = { "ContractId", "UnitId", "SerialNumber", "ModelId", "ModelCode", "PowerSource", "OperatingWeightKg", "IncludedHoursPerDay", "DispatchedFuelLiters", "LineDepositAmount" };
                foreach (var col in hiddenCols)
                {
                    if (_dgvContractDetails.Columns.Contains(col))
                        _dgvContractDetails.Columns[col].Visible = false;
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Detalles de Contrato");
            }
        }

        private void ApplySecurityPermissions()
        {
            bool canCreate = PermissionGuardService.CanCreateContracts();
            _btnCreateContract.Enabled = canCreate;
            _btnAddAdditionalUnit.Enabled = canCreate;
        }
    }
}
