using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MachineryRentalSystem.Data.Repositories;
using MachineryRentalSystem.Models;
using MachineryRentalSystem.Services;
using MachineryRentalSystem.Utils.Helpers;

namespace MachineryRentalSystem.Forms.Operations
{
    /// <summary>
    /// Proceso operativo para apertura de contratos de renta maestro-detalle,
    /// consulta automática de disponibilidad por fechas y desglose financiero en tiempo real.
    /// </summary>
    public sealed class FrmRentalContractProcess : Form
    {
        private readonly RentalContractRepository _contractRepo;
        private readonly MachineryRepository _machineryRepo;
        private readonly CustomerRepository _customerRepo;
        private readonly CatalogRepository _catalogRepo;
        private readonly EmployeeRepository _employeeRepo;
        private readonly RentalTransactionService _transactionService;
        private readonly ToolTip _toolTip = new();

        private bool _isInitializing = true;
        private decimal _currentCustomerAvailableCredit;

        // Cabecera de contrato
        private TextBox _txtContractFolio = null!;
        private ComboBox _cboCustomer = null!;
        private Panel _creditStatusBanner = null!;
        private Label _lblCustomerCreditStatus = null!;
        private ComboBox _cboBranch = null!;
        private ComboBox _cboPaymentMethod = null!;
        private ComboBox _cboSupervisor = null!;
        private DateTimePicker _dtpStartDate = null!;
        private DateTimePicker _dtpEndDate = null!;
        private TextBox _txtDeliveryAddress = null!;
        private NumericUpDown _nudDeliveryDistanceKm = null!;
        private TextBox _txtNotes = null!;

        // Disponibilidad y cotización en vivo
        private Button _btnCheckAvailability = null!;
        private Button _btnAddAdditionalUnit = null!;
        private DataGridView _dgvAvailableUnits = null!;
        private Label _lblAvailableCount = null!;
        private Label _lblRentalDays = null!;
        private Label _lblBaseSubtotal = null!;
        private Label _lblCommercialDiscount = null!;
        private Label _lblTransportFee = null!;
        private Label _lblSecurityDeposit = null!;
        private Label _lblTax = null!;
        private Label _lblGrandTotal = null!;
        private Label _lblCreditCheckBadge = null!;

        private Button _btnCreateContract = null!;
        private Button _btnRefreshContracts = null!;
        private Button _btnExportContractsCsv = null!;

        // Maestro-Detalle de contratos existentes
        private DataGridView _dgvContracts = null!;
        private DataGridView _dgvContractDetails = null!;
        private TextBox _txtSearchContracts = null!;
        private ComboBox _cboFilterStatus = null!;
        private Label _lblContractsCount = null!;
        private Label _lblSelectedContractHeader = null!;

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
            _isInitializing = false;

            QueryAvailableMachinery(silent: true);
            LoadContractsSummary();
        }

        private void InitializeComponent()
        {
            UITheme.ConfigureModuleForm(
                this,
                "Contratos de Renta",
                new Size(1360, 870),
                new Size(1120, 740));

            var headerPanel = UITheme.CreateModuleHeader(
                "Contratos de Renta de Maquinaria",
                "Verifica disponibilidad por fechas, cotiza flete e IVA automáticamente y asigna equipos en un solo paso.",
                badgeText: "Operación Diaria");

            var readOnlyBanner = UITheme.CreateReadOnlyNoticeBanner();

            var bodyWrap = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16, 10, 16, 14),
                BackColor = UITheme.CanvasBg
            };

            var splitMain = UITheme.CreateSplitContainer(
                Orientation.Horizontal,
                initialDistance: 460,
                panel1Ratio: 0.58);

            // SUPERIOR: Paso 1 (Datos del Contrato) + Paso 2 (Equipo Disponible y Cotización)
            var topGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = UITheme.CanvasBg
            };
            topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 47f));
            topGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 53f));
            topGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            // CARD 1: Datos del Contrato
            var headerCard = UITheme.CreateCard(
                "1. Datos del Nuevo Contrato",
                out var headerBody,
                subtitle: "El crédito del cliente y la disponibilidad se validan en tiempo real.",
                accentColor: UITheme.Primary,
                bodyPadding: new Padding(12, 8, 12, 10));
            headerCard.Margin = new Padding(0, 0, 6, 0);

            var headerScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = UITheme.CardBg };

            var tlpInputs = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 368,
                ColumnCount = 2,
                RowCount = 7,
                Padding = new Padding(0, 2, 4, 2)
            };
            tlpInputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            tlpInputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            tlpInputs.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f)); // Folio | Sucursal
            tlpInputs.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f)); // Cliente
            tlpInputs.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f)); // Banner Crédito
            tlpInputs.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f)); // Inicio | Fin
            tlpInputs.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f)); // Pago | Distancia km
            tlpInputs.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f)); // Supervisor | Dirección
            tlpInputs.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f)); // Observaciones

            _txtContractFolio = new TextBox { Font = UITheme.FontBodyBold, MaxLength = 25, PlaceholderText = "REN-YYYYMMDD-HHMMSS" };
            _cboBranch = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboBranch.SelectedIndexChanged += (_, _) =>
            {
                if (!_isInitializing)
                {
                    QueryAvailableMachinery(silent: true);
                    LoadContractsSummary();
                }
            };

            _cboCustomer = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboCustomer.SelectedIndexChanged += OnCustomerChanged;

            _creditStatusBanner = UITheme.CreateBanner("Selecciona un cliente para consultar su crédito disponible.", BannerKind.Info, out _lblCustomerCreditStatus, height: 30);
            _creditStatusBanner.Dock = DockStyle.Fill;
            _creditStatusBanner.Margin = new Padding(4, 2, 4, 4);

            _dtpStartDate = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today };
            _dtpEndDate = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(5) };
            _dtpStartDate.ValueChanged += (_, _) => OnDatesChanged();
            _dtpEndDate.ValueChanged += (_, _) => OnDatesChanged();

            _cboPaymentMethod = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _nudDeliveryDistanceKm = new NumericUpDown
            {
                Minimum = 0m,
                Maximum = 5000m,
                DecimalPlaces = 2,
                Increment = 5m,
                Value = 15.00m
            };
            _nudDeliveryDistanceKm.ValueChanged += (_, _) => RecalculateBillingEstimate();

            _cboSupervisor = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _txtDeliveryAddress = new TextBox { MaxLength = 350, PlaceholderText = "Ej. Obra Periférico Norte Km 14, Frente 2" };
            _txtNotes = new TextBox { MaxLength = 250, PlaceholderText = "Observaciones de entrega o condiciones especiales (opcional)" };

            tlpInputs.Controls.Add(UITheme.CreateStackedField("Folio del contrato", _txtContractFolio, required: true), 0, 0);
            tlpInputs.Controls.Add(UITheme.CreateStackedField("Sucursal de salida", _cboBranch, required: true), 1, 0);

            var customerField = UITheme.CreateStackedField("Cliente", _cboCustomer, required: true);
            tlpInputs.Controls.Add(customerField, 0, 1);
            tlpInputs.SetColumnSpan(customerField, 2);

            tlpInputs.Controls.Add(_creditStatusBanner, 0, 2);
            tlpInputs.SetColumnSpan(_creditStatusBanner, 2);

            tlpInputs.Controls.Add(UITheme.CreateStackedField("Fecha de inicio", _dtpStartDate, required: true), 0, 3);
            tlpInputs.Controls.Add(UITheme.CreateStackedField("Fecha fin programada", _dtpEndDate, required: true), 1, 3);

            tlpInputs.Controls.Add(UITheme.CreateStackedField("Forma de pago", _cboPaymentMethod), 0, 4);
            tlpInputs.Controls.Add(UITheme.CreateStackedField("Distancia de flete (km)", _nudDeliveryDistanceKm), 1, 4);

            tlpInputs.Controls.Add(UITheme.CreateStackedField("Supervisor que autoriza", _cboSupervisor), 0, 5);
            tlpInputs.Controls.Add(UITheme.CreateStackedField("Dirección de entrega", _txtDeliveryAddress, required: true), 1, 5);

            var notesField = UITheme.CreateStackedField("Observaciones", _txtNotes);
            tlpInputs.Controls.Add(notesField, 0, 6);
            tlpInputs.SetColumnSpan(notesField, 2);

            _btnCreateContract = UITheme.CreateSuccessButton("Crear Contrato con Unidad Seleccionada", 260, 38, _toolTip, "Registra el contrato y asigna la unidad seleccionada en el panel derecho");
            _btnCreateContract.Click += OnCreateContractClicked;
            var createActionWrap = UITheme.CreateActionGrid(1, _btnCreateContract);

            headerScroll.Controls.Add(createActionWrap);
            headerScroll.Controls.Add(tlpInputs);
            headerBody.Controls.Add(headerScroll);
            topGrid.Controls.Add(headerCard, 0, 0);

            // CARD 2: Equipo Disponible y Cotización
            var availCard = UITheme.CreateCard(
                "2. Selecciona Equipo Disponible y Revisa Cotización",
                out var availBody,
                subtitle: "Haz clic en una máquina disponible para previsualizar el importe total antes de crear el contrato.",
                accentColor: UITheme.Success,
                bodyPadding: new Padding(12, 8, 12, 10));
            availCard.Margin = new Padding(6, 0, 0, 0);

            var pnlQueryBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 40,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 2, 0, 4)
            };

            _btnCheckAvailability = UITheme.CreatePrimaryButton("Actualizar Disponibilidad", 185, 32, _toolTip, "Consultar unidades libres para la sucursal y fechas elegidas");
            _btnCheckAvailability.Margin = new Padding(0, 0, 8, 0);
            _btnCheckAvailability.Click += (_, _) => QueryAvailableMachinery(silent: false);

            _btnAddAdditionalUnit = UITheme.CreateWarningButton("+ Agregar a Contrato Activo", 205, 32, _toolTip, "Agrega la máquina seleccionada a un contrato activo elegido en la tabla inferior");
            _btnAddAdditionalUnit.Margin = new Padding(0);
            _btnAddAdditionalUnit.Click += OnAddAdditionalUnitClicked;

            _lblAvailableCount = new Label
            {
                Text = "0 disponibles",
                ForeColor = UITheme.TextMuted,
                Font = UITheme.FontBadge,
                AutoSize = true,
                Margin = new Padding(10, 8, 0, 0)
            };

            pnlQueryBar.Controls.AddRange(new Control[] { _btnCheckAvailability, _btnAddAdditionalUnit, _lblAvailableCount });

            _dgvAvailableUnits = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvAvailableUnits, readOnly: true);
            _dgvAvailableUnits.SelectionChanged += (_, _) => RecalculateBillingEstimate();

            // Tarjeta de cotización financiera en vivo
            var pnlBilling = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 104,
                BackColor = UITheme.SubtleBg,
                Padding = new Padding(12, 8, 12, 8),
                Margin = new Padding(0, 8, 0, 0)
            };
            pnlBilling.Paint += (_, e) =>
            {
                using var pen = new Pen(UITheme.BorderStrong, 1f);
                e.Graphics.DrawRectangle(pen, 0, 0, pnlBilling.Width - 1, pnlBilling.Height - 1);
            };

            var tlpBill = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 3,
                BackColor = Color.Transparent
            };
            tlpBill.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            tlpBill.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            tlpBill.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.4f));
            tlpBill.RowStyles.Add(new RowStyle(SizeType.Absolute, 24f));
            tlpBill.RowStyles.Add(new RowStyle(SizeType.Absolute, 24f));
            tlpBill.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _lblRentalDays = new Label { Dock = DockStyle.Fill, Font = UITheme.FontLabel, ForeColor = UITheme.TextPrimary, Text = "Duración: 5 días" };
            _lblBaseSubtotal = new Label { Dock = DockStyle.Fill, Font = UITheme.FontSmall, ForeColor = UITheme.TextSecondary, Text = "Subtotal renta: $0.00" };
            _lblCommercialDiscount = new Label { Dock = DockStyle.Fill, Font = UITheme.FontSmall, ForeColor = UITheme.Danger, Text = "Descuento: $0.00" };
            _lblTransportFee = new Label { Dock = DockStyle.Fill, Font = UITheme.FontSmall, ForeColor = UITheme.TextSecondary, Text = "Flete: $0.00" };
            _lblSecurityDeposit = new Label { Dock = DockStyle.Fill, Font = UITheme.FontSmall, ForeColor = UITheme.TextSecondary, Text = "Garantía: $0.00" };
            _lblTax = new Label { Dock = DockStyle.Fill, Font = UITheme.FontSmall, ForeColor = UITheme.TextSecondary, Text = "IVA (16%): $0.00" };

            _lblGrandTotal = new Label
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                ForeColor = UITheme.Success,
                TextAlign = ContentAlignment.BottomLeft,
                Text = "Total estimado: $0.00 MXN"
            };

            _lblCreditCheckBadge = new Label
            {
                Dock = DockStyle.Fill,
                Font = UITheme.FontBadge,
                ForeColor = UITheme.TextMuted,
                TextAlign = ContentAlignment.BottomRight,
                Text = "Selecciona una máquina para cotizar"
            };

            tlpBill.Controls.Add(_lblRentalDays, 0, 0);
            tlpBill.Controls.Add(_lblBaseSubtotal, 1, 0);
            tlpBill.Controls.Add(_lblCommercialDiscount, 2, 0);
            tlpBill.Controls.Add(_lblTransportFee, 0, 1);
            tlpBill.Controls.Add(_lblSecurityDeposit, 1, 1);
            tlpBill.Controls.Add(_lblTax, 2, 1);
            tlpBill.Controls.Add(_lblGrandTotal, 0, 2);
            tlpBill.SetColumnSpan(_lblGrandTotal, 2);
            tlpBill.Controls.Add(_lblCreditCheckBadge, 2, 2);

            pnlBilling.Controls.Add(tlpBill);

            availBody.Controls.Add(_dgvAvailableUnits);
            availBody.Controls.Add(pnlBilling);
            availBody.Controls.Add(pnlQueryBar);
            topGrid.Controls.Add(availCard, 1, 0);

            splitMain.Panel1.Controls.Add(topGrid);

            // INFERIOR: Maestro-Detalle de contratos existentes
            var contractsCard = UITheme.CreateCard(
                "Contratos Registrados y Equipos Asignados",
                out var contractsBody,
                bodyPadding: new Padding(12, 8, 12, 0));

            var pnlContractFilters = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 42,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 2, 0, 4)
            };

            _txtSearchContracts = UITheme.CreateSearchBox("Buscar por folio o cliente...", 220);
            _txtSearchContracts.TextChanged += (_, _) => LoadContractsSummary();

            var lblStatus = UITheme.CreateFieldLabel("Estado:");
            lblStatus.Margin = new Padding(6, 7, 4, 0);

            _cboFilterStatus = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140, Margin = new Padding(0, 3, 10, 0) };
            _cboFilterStatus.Items.AddRange(new object[]
            {
                new ComboOption("Todos", "Todos los estados"),
                new ComboOption("Draft", "Borrador"),
                new ComboOption("Active", "Activo"),
                new ComboOption("Overdue", "Vencido"),
                new ComboOption("Completed", "Completado"),
                new ComboOption("Cancelled", "Cancelado")
            });
            _cboFilterStatus.SelectedIndex = 0;
            _cboFilterStatus.SelectedIndexChanged += (_, _) => LoadContractsSummary();

            _btnRefreshContracts = UITheme.CreatePrimaryButton("Actualizar", 96, 30);
            _btnRefreshContracts.Margin = new Padding(0, 2, 6, 0);
            _btnRefreshContracts.Click += (_, _) => LoadContractsSummary();

            _btnExportContractsCsv = UITheme.CreateSecondaryButton("Exportar CSV", 112, 30);
            _btnExportContractsCsv.Margin = new Padding(0, 2, 0, 0);
            _btnExportContractsCsv.Click += (_, _) => GridViewStyler.ExportDataGridViewToCsv(_dgvContracts, "Contratos_Renta.csv");

            pnlContractFilters.Controls.AddRange(new Control[]
            {
                _txtSearchContracts, lblStatus, _cboFilterStatus, _btnRefreshContracts, _btnExportContractsCsv
            });

            var splitDetail = UITheme.CreateSplitContainer(
                Orientation.Vertical,
                initialDistance: 720,
                panel1Ratio: 0.60,
                backColor: UITheme.CardBg);

            _dgvContracts = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvContracts, readOnly: true);
            _dgvContracts.SelectionChanged += OnContractSelectionChanged;

            _dgvContractDetails = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvContractDetails, readOnly: true);

            var pnlMasterWrap = new Panel { Dock = DockStyle.Fill };
            pnlMasterWrap.Controls.Add(_dgvContracts);
            pnlMasterWrap.Controls.Add(new Label
            {
                Dock = DockStyle.Top,
                Height = 22,
                Text = "Contratos de la sucursal",
                Font = UITheme.FontLabel,
                ForeColor = UITheme.TextSecondary
            });

            var pnlDetailWrap = new Panel { Dock = DockStyle.Fill };
            _lblSelectedContractHeader = new Label
            {
                Dock = DockStyle.Top,
                Height = 22,
                Text = "Equipos incluidos en el contrato seleccionado",
                Font = UITheme.FontLabel,
                ForeColor = UITheme.Primary
            };
            pnlDetailWrap.Controls.Add(_dgvContractDetails);
            pnlDetailWrap.Controls.Add(_lblSelectedContractHeader);

            splitDetail.Panel1.Controls.Add(pnlMasterWrap);
            splitDetail.Panel2.Controls.Add(pnlDetailWrap);

            var footer = UITheme.CreateGridFooter(out _lblContractsCount);

            contractsBody.Controls.Add(splitDetail);
            contractsBody.Controls.Add(footer);
            contractsBody.Controls.Add(pnlContractFilters);

            splitMain.Panel2.Controls.Add(contractsCard);
            bodyWrap.Controls.Add(splitMain);

            Controls.Add(bodyWrap);
            if (readOnlyBanner != null) Controls.Add(readOnlyBanner);
            Controls.Add(headerPanel);
        }

        private void OnDatesChanged()
        {
            RecalculateBillingEstimate();
            if (!_isInitializing && ValidationHelper.IsValidDateRange(_dtpStartDate.Value, _dtpEndDate.Value))
            {
                QueryAvailableMachinery(silent: true);
            }
        }

        private void GenerateNextFolio()
        {
            _txtContractFolio.Text = $"REN-{DateTime.Now:yyyyMMdd}-{DateTime.Now:HHmmss}";
        }

        private void LoadCatalogs()
        {
            try
            {
                var dtCustomers = _customerRepo.GetCustomersCreditSummary(onlyActive: true);
                _cboCustomer.DisplayMember = "LegalName";
                _cboCustomer.ValueMember = "CustomerId";
                _cboCustomer.DataSource = dtCustomers;

                var dtBranches = _catalogRepo.GetBranches(onlyActive: true);
                _cboBranch.DisplayMember = "BranchName";
                _cboBranch.ValueMember = "BranchId";
                _cboBranch.DataSource = dtBranches;

                if (SessionContext.CurrentBranchId > 0)
                    _cboBranch.SelectedValue = SessionContext.CurrentBranchId;

                var dtPayment = _catalogRepo.GetPaymentMethods(onlyActive: true);
                _cboPaymentMethod.DisplayMember = "MethodName";
                _cboPaymentMethod.ValueMember = "PaymentMethodId";
                _cboPaymentMethod.DataSource = dtPayment;

                var dtEmployees = _employeeRepo.GetEmployees();
                _cboSupervisor.DisplayMember = "FullName";
                _cboSupervisor.ValueMember = "EmployeeId";
                _cboSupervisor.DataSource = dtEmployees;

                if (SessionContext.CurrentEmployeeId > 0)
                    _cboSupervisor.SelectedValue = SessionContext.CurrentEmployeeId;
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
                    _currentCustomerAvailableCredit = _customerRepo.GetCustomerAvailableCredit(customerId);
                    string tier = _customerRepo.GetCustomerTier(customerId);

                    _lblCustomerCreditStatus.Text = $"Nivel: {tier}  ·  Crédito disponible: {MetricUnitFormatter.FormatCurrency(_currentCustomerAvailableCredit)}";
                    if (_currentCustomerAvailableCredit > 0m)
                    {
                        _creditStatusBanner.BackColor = UITheme.SuccessTint;
                        _lblCustomerCreditStatus.ForeColor = UITheme.Success;
                        if (_creditStatusBanner.Controls.Count > 1) _creditStatusBanner.Controls[1].BackColor = UITheme.Success;
                    }
                    else
                    {
                        _creditStatusBanner.BackColor = UITheme.DangerTint;
                        _lblCustomerCreditStatus.ForeColor = UITheme.Danger;
                        if (_creditStatusBanner.Controls.Count > 1) _creditStatusBanner.Controls[1].BackColor = UITheme.Danger;
                    }

                    RecalculateBillingEstimate();
                }
                catch
                {
                    _currentCustomerAvailableCredit = 0m;
                    _lblCustomerCreditStatus.Text = "Crédito disponible: $0.00 MXN";
                }
            }
        }

        private void QueryAvailableMachinery(bool silent = false)
        {
            try
            {
                if (!ValidationHelper.IsValidDateRange(_dtpStartDate.Value, _dtpEndDate.Value))
                {
                    if (!silent)
                        ErrorHandler.ShowWarning("La fecha de fin debe ser igual o posterior a la fecha de inicio.", "Rango de Fechas");
                    return;
                }

                int? branchId = _cboBranch.SelectedValue != null && int.TryParse(_cboBranch.SelectedValue.ToString(), out int bId) ? bId : null;

                var dt = _machineryRepo.GetAvailableMachineryByDateRange(_dtpStartDate.Value, _dtpEndDate.Value, branchId, null);
                _dgvAvailableUnits.DataSource = dt;

                GridViewStyler.HideColumns(_dgvAvailableUnits, "UnitId", "ModelId", "CategoryId", "BrandId", "CurrentBranchId");

                GridViewStyler.FormatColumn(_dgvAvailableUnits, "UnitInternalCode", "Cód. Unidad", fillWeight: 82f);
                GridViewStyler.FormatColumn(_dgvAvailableUnits, "ModelName", "Modelo", fillWeight: 145f);
                GridViewStyler.FormatColumn(_dgvAvailableUnits, "CategoryName", "Categoría", fillWeight: 105f);
                GridViewStyler.FormatColumn(_dgvAvailableUnits, "DailyRentalRate", "Tarifa Día", "C2", alignRight: true, fillWeight: 88f);
                GridViewStyler.FormatColumn(_dgvAvailableUnits, "HourlyRentalRate", "Tarifa Hora", "C2", alignRight: true, fillWeight: 82f);
                GridViewStyler.FormatColumn(_dgvAvailableUnits, "SecurityDepositAmount", "Garantía", "C2", alignRight: true, fillWeight: 88f);
                GridViewStyler.FormatColumn(_dgvAvailableUnits, "CurrentHourMeter", "Horóm. (h)", "N1", alignRight: true, fillWeight: 78f);

                _lblAvailableCount.Text = dt.Rows.Count == 1 ? "1 unidad disponible" : $"{dt.Rows.Count} unidades disponibles";
                _lblAvailableCount.ForeColor = dt.Rows.Count > 0 ? UITheme.Success : UITheme.Danger;

                RecalculateBillingEstimate();
            }
            catch (Exception ex)
            {
                if (!silent)
                    ErrorHandler.HandleException(ex, "Consulta de Disponibilidad");
            }
        }

        private void RecalculateBillingEstimate()
        {
            try
            {
                if (_dgvAvailableUnits.CurrentRow?.DataBoundItem is not DataRowView rowView)
                {
                    ResetBillingLabels();
                    return;
                }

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

                _lblRentalDays.Text = $"Duración: {estimate.RentalDays} día(s)";
                _lblBaseSubtotal.Text = $"Subtotal renta: {MetricUnitFormatter.FormatCurrency(estimate.BaseSubtotal)}";
                _lblCommercialDiscount.Text = $"Descuento ({discountPct:N1}%): -{MetricUnitFormatter.FormatCurrency(estimate.DiscountAmount)}";
                _lblTransportFee.Text = $"Flete ({_nudDeliveryDistanceKm.Value:N1} km): {MetricUnitFormatter.FormatCurrency(estimate.TransportFee)}";
                _lblSecurityDeposit.Text = $"Garantía: {MetricUnitFormatter.FormatCurrency(estimate.DepositAmount)}";
                _lblTax.Text = $"IVA (16%): {MetricUnitFormatter.FormatCurrency(estimate.TaxAmount)}";
                _lblGrandTotal.Text = $"Total estimado: {MetricUnitFormatter.FormatCurrency(estimate.TotalAmount)}";

                if (_currentCustomerAvailableCredit <= 0m || estimate.TotalAmount <= _currentCustomerAvailableCredit)
                {
                    _lblCreditCheckBadge.Text = "✓ Crédito suficiente";
                    _lblCreditCheckBadge.ForeColor = UITheme.Success;
                }
                else
                {
                    _lblCreditCheckBadge.Text = "⚠ Excede crédito disponible";
                    _lblCreditCheckBadge.ForeColor = UITheme.Danger;
                }
            }
            catch
            {
                ResetBillingLabels();
            }
        }

        private void ResetBillingLabels()
        {
            _lblRentalDays.Text = "Duración: 0 días";
            _lblBaseSubtotal.Text = "Subtotal renta: $0.00";
            _lblCommercialDiscount.Text = "Descuento: $0.00";
            _lblTransportFee.Text = "Flete: $0.00";
            _lblSecurityDeposit.Text = "Garantía: $0.00";
            _lblTax.Text = "IVA (16%): $0.00";
            _lblGrandTotal.Text = "Total estimado: $0.00 MXN";
            _lblCreditCheckBadge.Text = "Selecciona una unidad";
            _lblCreditCheckBadge.ForeColor = UITheme.TextMuted;
        }

        private void OnCreateContractClicked(object? sender, EventArgs e)
        {
            try
            {
                if (!PermissionGuardService.CanCreateContracts())
                {
                    ErrorHandler.ShowWarning("Tu perfil actual no cuenta con permisos para crear contratos de renta.", "Permiso Restringido");
                    return;
                }

                if (string.IsNullOrWhiteSpace(_txtContractFolio.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa un folio válido para el contrato.", "Campo Obligatorio");
                    _txtContractFolio.Focus();
                    return;
                }

                if (_cboCustomer.SelectedValue == null)
                {
                    ErrorHandler.ShowWarning("Selecciona un cliente.", "Campo Obligatorio");
                    return;
                }

                if (!ValidationHelper.IsValidDateRange(_dtpStartDate.Value, _dtpEndDate.Value))
                {
                    ErrorHandler.ShowWarning("La fecha de fin debe ser igual o posterior a la fecha de inicio.", "Rango de Fechas");
                    return;
                }

                if (_dgvAvailableUnits.CurrentRow?.DataBoundItem is not DataRowView rowView)
                {
                    ErrorHandler.ShowWarning("Selecciona una unidad disponible en el panel derecho antes de crear el contrato.", "Unidad Requerida");
                    return;
                }

                string deliveryAddress = string.IsNullOrWhiteSpace(_txtDeliveryAddress.Text)
                    ? "Entrega en obra (por confirmar)"
                    : _txtDeliveryAddress.Text.Trim();

                int unitId = Convert.ToInt32(rowView["UnitId"]);
                int customerId = Convert.ToInt32(_cboCustomer.SelectedValue);
                int branchId = _cboBranch.SelectedValue != null ? Convert.ToInt32(_cboBranch.SelectedValue) : SessionContext.CurrentBranchId;
                int paymentMethodId = _cboPaymentMethod.SelectedValue != null ? Convert.ToInt32(_cboPaymentMethod.SelectedValue) : 1;
                int employeeId = SessionContext.CurrentEmployeeId > 0 ? SessionContext.CurrentEmployeeId : 1;
                int? supervisorId = _cboSupervisor.SelectedValue != null && int.TryParse(_cboSupervisor.SelectedValue.ToString(), out int supId) ? supId : null;

                var request = new RentalContractRequest
                {
                    ContractFolio = _txtContractFolio.Text.Trim(),
                    CustomerId = customerId,
                    BranchId = branchId,
                    EmployeeId = employeeId,
                    PaymentMethodId = paymentMethodId,
                    ScheduledStartDate = _dtpStartDate.Value.Date,
                    ScheduledEndDate = _dtpEndDate.Value.Date,
                    DeliveryAddress = deliveryAddress,
                    DeliveryDistanceKm = _nudDeliveryDistanceKm.Value,
                    PrimaryUnitId = unitId,
                    ApprovedBySupervisorId = supervisorId,
                    Notes = _txtNotes.Text.Trim()
                };

                int newContractId = _transactionService.CreateMasterDetailContract(request);

                ErrorHandler.ShowInfo(
                    $"Contrato #{newContractId} ({request.ContractFolio}) creado correctamente.\n" +
                    $"La unidad {rowView["UnitInternalCode"]} quedó asignada y pasó a estado En Renta.",
                    "Contrato Creado");

                GenerateNextFolio();
                _txtDeliveryAddress.Clear();
                _txtNotes.Clear();
                QueryAvailableMachinery(silent: true);
                LoadContractsSummary();
                OnCustomerChanged(null, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Creación de Contrato");
            }
        }

        private void OnAddAdditionalUnitClicked(object? sender, EventArgs e)
        {
            try
            {
                if (!PermissionGuardService.CanCreateContracts())
                {
                    ErrorHandler.ShowWarning("Tu perfil actual no cuenta con permisos para modificar contratos.");
                    return;
                }

                if (_dgvContracts.CurrentRow?.DataBoundItem is not DataRowView contractRow)
                {
                    ErrorHandler.ShowWarning("Selecciona primero un contrato activo en la tabla inferior.");
                    return;
                }

                if (_dgvAvailableUnits.CurrentRow?.DataBoundItem is not DataRowView unitRow)
                {
                    ErrorHandler.ShowWarning("Selecciona la unidad disponible que deseas agregar al contrato.");
                    return;
                }

                int contractId = Convert.ToInt32(contractRow["ContractId"]);
                string status = contractRow["ContractStatus"]?.ToString() ?? string.Empty;

                if (!string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(status, "Draft", StringComparison.OrdinalIgnoreCase))
                {
                    ErrorHandler.ShowWarning($"No se pueden agregar equipos a un contrato en estado '{UITheme.TranslateStatus(status)}'. Debe estar Activo o en Borrador.");
                    return;
                }

                int unitId = Convert.ToInt32(unitRow["UnitId"]);
                string folio = contractRow["ContractFolio"]?.ToString() ?? $"#{contractId}";

                if (!ErrorHandler.ConfirmAction(
                    $"¿Agregar la unidad {unitRow["UnitInternalCode"]} ({unitRow["ModelName"]}) al contrato {folio}?",
                    "Agregar Equipo a Contrato"))
                {
                    return;
                }

                _contractRepo.AddUnitToContract(contractId, unitId);

                ErrorHandler.ShowInfo(
                    $"Unidad agregada al contrato {folio}.\nLos totales se recalcularon y el equipo pasó a estado En Renta.",
                    "Equipo Agregado");

                QueryAvailableMachinery(silent: true);
                LoadContractsSummary();
                LoadContractDetails(contractId);
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Agregar Equipo a Contrato");
            }
        }

        private void LoadContractsSummary()
        {
            try
            {
                string? statusFilter = UITheme.GetSelectedComboValue(_cboFilterStatus, "Todos");
                string? searchText = _txtSearchContracts.Text.Trim();
                int? branchId = _cboBranch.SelectedValue != null && int.TryParse(_cboBranch.SelectedValue.ToString(), out int bId) ? bId : null;

                var dt = _contractRepo.GetContractsSummary(branchId, statusFilter, null, null, searchText);
                _dgvContracts.DataSource = dt;

                GridViewStyler.HideColumns(
                    _dgvContracts,
                    "CustomerId", "TaxId", "BranchId", "EmployeeId", "EmployeeFullName",
                    "PaymentMethodId", "MethodName", "ContractDate", "ActualClosedDate",
                    "DeliveryAddress", "DeliveryDistanceKm", "TransportFee", "SubtotalAmount",
                    "DiscountAmount", "TaxAmount", "AdditionalChargesAmount", "TotalExtraSurcharges");

                GridViewStyler.FormatColumn(_dgvContracts, "ContractId", "ID", fillWeight: 38f);
                GridViewStyler.FormatColumn(_dgvContracts, "ContractFolio", "Folio", fillWeight: 100f);
                GridViewStyler.FormatColumn(_dgvContracts, "CustomerCode", "Cód. Cli.", fillWeight: 68f);
                GridViewStyler.FormatColumn(_dgvContracts, "LegalName", "Cliente", fillWeight: 155f);
                GridViewStyler.FormatColumn(_dgvContracts, "BranchName", "Sucursal", fillWeight: 105f);
                GridViewStyler.FormatColumn(_dgvContracts, "ContractStatus", "Estado", fillWeight: 82f);
                GridViewStyler.FormatColumn(_dgvContracts, "ScheduledStartDate", "Inicio", fillWeight: 78f);
                GridViewStyler.FormatColumn(_dgvContracts, "ScheduledEndDate", "Fin", fillWeight: 78f);
                GridViewStyler.FormatColumn(_dgvContracts, "TotalAmount", "Total", "C2", alignRight: true, fillWeight: 95f);
                GridViewStyler.FormatColumn(_dgvContracts, "DepositAmount", "Garantía", "C2", alignRight: true, fillWeight: 85f);
                GridViewStyler.FormatColumn(_dgvContracts, "TotalUnitsRented", "Equipos", "N0", alignRight: true, fillWeight: 58f);

                UITheme.UpdateGridCount(_lblContractsCount, dt.Rows.Count, "contrato", "contratos");
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Contratos");
            }
        }

        private void OnContractSelectionChanged(object? sender, EventArgs e)
        {
            if (_dgvContracts.CurrentRow?.DataBoundItem is DataRowView rowView)
            {
                int contractId = Convert.ToInt32(rowView["ContractId"]);
                string folio = rowView["ContractFolio"]?.ToString() ?? $"#{contractId}";
                _lblSelectedContractHeader.Text = $"Equipos incluidos en {folio}";
                LoadContractDetails(contractId);
            }
            else
            {
                _dgvContractDetails.DataSource = null;
                _lblSelectedContractHeader.Text = "Equipos incluidos en el contrato seleccionado";
            }
        }

        private void LoadContractDetails(int contractId)
        {
            try
            {
                var dtDetails = _contractRepo.GetContractDetails(contractId);
                _dgvContractDetails.DataSource = dtDetails;

                GridViewStyler.HideColumns(
                    _dgvContractDetails,
                    "ContractId", "UnitId", "SerialNumber", "ModelId", "ModelCode",
                    "PowerSource", "OperatingWeightKg", "IncludedHoursPerDay",
                    "DispatchedFuelLiters", "LineDepositAmount");

                GridViewStyler.FormatColumn(_dgvContractDetails, "ContractDetailId", "#", fillWeight: 42f);
                GridViewStyler.FormatColumn(_dgvContractDetails, "UnitInternalCode", "Unidad", fillWeight: 78f);
                GridViewStyler.FormatColumn(_dgvContractDetails, "ModelName", "Modelo", fillWeight: 135f);
                GridViewStyler.FormatColumn(_dgvContractDetails, "RentalDays", "Días", "N0", alignRight: true, fillWeight: 52f);
                GridViewStyler.FormatColumn(_dgvContractDetails, "AppliedDailyRate", "Tarifa Día", "C2", alignRight: true, fillWeight: 88f);
                GridViewStyler.FormatColumn(_dgvContractDetails, "StartHourMeter", "Horóm. Ini.", "N1", alignRight: true, fillWeight: 78f);
                GridViewStyler.FormatColumn(_dgvContractDetails, "EndHourMeter", "Horóm. Fin", "N1", alignRight: true, fillWeight: 78f);
                GridViewStyler.FormatColumn(_dgvContractDetails, "LineSubtotal", "Subtotal", "C2", alignRight: true, fillWeight: 92f);
                GridViewStyler.FormatColumn(_dgvContractDetails, "IsReturned", "Devuelta", fillWeight: 65f);
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Equipos del Contrato");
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
