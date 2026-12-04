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
    /// Inspección técnica de devolución de maquinaria en patio, cálculo en vivo de recargos
    /// (horómetro, combustible, mora y daños), liquidación de garantía y envío a taller.
    /// </summary>
    public sealed class FrmReturnInspectionProcess : Form
    {
        private readonly RentalContractRepository _contractRepo;
        private readonly ReturnInspectionRepository _returnRepo;
        private readonly CatalogRepository _catalogRepo;
        private readonly EmployeeRepository _employeeRepo;
        private readonly ReturnInspectionService _inspectionService;
        private readonly ToolTip _toolTip = new();

        private ComboBox _cboContract = null!;
        private ComboBox _cboUnit = null!;
        private DataGridView _dgvUnreturnedUnits = null!;
        private Panel _unitReferenceBanner = null!;
        private Label _lblUnitReference = null!;

        private TextBox _txtInspectionFolio = null!;
        private ComboBox _cboInspector = null!;
        private ComboBox _cboSeverityLevel = null!;
        private NumericUpDown _nudReturnedHourMeter = null!;
        private NumericUpDown _nudReturnedFuelLiters = null!;
        private NumericUpDown _nudReturnedOdometerKm = null!;
        private NumericUpDown _nudEstimatedRepairCost = null!;
        private TextBox _txtDamageDescription = null!;
        private TextBox _txtInspectorComments = null!;
        private CheckBox _chkSendToMaintenance = null!;

        // Previsualización en vivo
        private Label _lblHoursUsed = null!;
        private Label _lblExcessHours = null!;
        private Label _lblExcessHoursCharge = null!;
        private Label _lblFuelDeficit = null!;
        private Label _lblFuelCharge = null!;
        private Label _lblLateDays = null!;
        private Label _lblLateCharge = null!;
        private Label _lblDamageCharge = null!;
        private Label _lblTotalExtraCharges = null!;
        private Label _lblDepositRefund = null!;
        private Label _lblContractTotalSurcharges = null!;

        private Button _btnProcessInspection = null!;
        private Button _btnRefresh = null!;
        private Button _btnExportCsv = null!;

        private DataGridView _dgvInspectionsHistory = null!;
        private TextBox _txtSearchHistory = null!;
        private Label _lblHistoryCount = null!;

        // Baseline de la unidad seleccionada
        private decimal _currentStartHourMeter;
        private decimal _currentDispatchedFuel;
        private int _currentRentalDays = 1;
        private decimal _currentIncludedHoursPerDay = 8.00m;
        private decimal _currentHourlyRate;
        private decimal _currentDailyRate;
        private decimal _currentDepositAmount;
        private DateTime _currentScheduledEndDate = DateTime.Today;

        public FrmReturnInspectionProcess(
            RentalContractRepository? contractRepo = null,
            ReturnInspectionRepository? returnRepo = null,
            CatalogRepository? catalogRepo = null,
            EmployeeRepository? employeeRepo = null,
            ReturnInspectionService? inspectionService = null)
        {
            _contractRepo = contractRepo ?? new RentalContractRepository();
            _returnRepo = returnRepo ?? new ReturnInspectionRepository();
            _catalogRepo = catalogRepo ?? new CatalogRepository();
            _employeeRepo = employeeRepo ?? new EmployeeRepository();
            _inspectionService = inspectionService ?? new ReturnInspectionService(_returnRepo);

            InitializeComponent();
            LoadCatalogs();
            GenerateNextFolio();
            ApplySecurityPermissions();
            LoadActiveContracts();
            LoadInspectionsHistory();
        }

        private void InitializeComponent()
        {
            UITheme.ConfigureModuleForm(
                this,
                "Inspección de Devolución y Recargos",
                new Size(1360, 870),
                new Size(1120, 740));

            var headerPanel = UITheme.CreateModuleHeader(
                "Inspección de Devolución de Maquinaria",
                "Compara lecturas de salida vs retorno, calcula recargos automáticamente, liquida garantía y deriva a taller si hay daño.",
                badgeText: "Recepción en Patio");

            var readOnlyBanner = UITheme.CreateReadOnlyNoticeBanner();

            var bodyWrap = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16, 10, 16, 14),
                BackColor = UITheme.CanvasBg
            };

            var splitMain = UITheme.CreateSplitContainer(
                Orientation.Horizontal,
                initialDistance: 480,
                panel1Ratio: 0.62);

            // SUPERIOR: 2 tarjetas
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

            // CARD 1: Formulario de inspección
            var formCard = UITheme.CreateCard(
                "1. Lecturas Físicas y Peritaje",
                out var formBody,
                subtitle: "Captura las mediciones reales del equipo al recibirlo en patio.",
                accentColor: UITheme.Primary,
                bodyPadding: new Padding(12, 8, 12, 10));
            formCard.Margin = new Padding(0, 0, 6, 0);

            var formScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = UITheme.CardBg };

            var tlpInputs = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 406,
                ColumnCount = 2,
                RowCount = 8,
                Padding = new Padding(0, 2, 4, 2)
            };
            tlpInputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            tlpInputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            tlpInputs.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f)); // Folio | Contrato
            tlpInputs.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f)); // Unidad | Inspector
            tlpInputs.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f)); // Banner referencia salida
            tlpInputs.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f)); // Horómetro | Diésel
            tlpInputs.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f)); // Odómetro | Severidad
            tlpInputs.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f)); // Reparación ($) | Check Taller
            tlpInputs.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f)); // Descripción daños
            tlpInputs.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f)); // Comentarios inspector

            _txtInspectionFolio = new TextBox { Font = UITheme.FontBodyBold, MaxLength = 25 };
            _cboContract = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboContract.SelectedIndexChanged += OnContractChanged;

            _cboUnit = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboUnit.SelectedIndexChanged += OnUnitSelectionChanged;

            _cboInspector = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };

            _unitReferenceBanner = UITheme.CreateBanner("Selecciona un contrato y una unidad para ver las lecturas de salida.", BannerKind.Info, out _lblUnitReference, height: 32);
            _unitReferenceBanner.Dock = DockStyle.Fill;
            _unitReferenceBanner.Margin = new Padding(4, 2, 4, 4);

            _nudReturnedHourMeter = new NumericUpDown { Minimum = 0m, Maximum = 999999m, DecimalPlaces = 2, ThousandsSeparator = true };
            _nudReturnedFuelLiters = new NumericUpDown { Minimum = 0m, Maximum = 5000m, DecimalPlaces = 2 };
            _nudReturnedHourMeter.ValueChanged += (_, _) => RecalculateReturnChargesPreview();
            _nudReturnedFuelLiters.ValueChanged += (_, _) => RecalculateReturnChargesPreview();

            _nudReturnedOdometerKm = new NumericUpDown { Minimum = 0m, Maximum = 9999999m, DecimalPlaces = 2, ThousandsSeparator = true };
            _cboSeverityLevel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboSeverityLevel.SelectedIndexChanged += (_, _) => RecalculateReturnChargesPreview();

            _nudEstimatedRepairCost = new NumericUpDown { Minimum = 0m, Maximum = 1000000m, DecimalPlaces = 2, Increment = 500m, ThousandsSeparator = true };
            _nudEstimatedRepairCost.ValueChanged += (_, _) => RecalculateReturnChargesPreview();

            _chkSendToMaintenance = new CheckBox
            {
                Text = "Enviar unidad a taller correctivo",
                AutoSize = true,
                Dock = DockStyle.Bottom,
                Margin = new Padding(6, 0, 4, 8),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                ForeColor = UITheme.Danger
            };

            _txtDamageDescription = new TextBox { MaxLength = 250, PlaceholderText = "Describe daños detectados o deja vacío si regresó en buen estado" };
            _txtInspectorComments = new TextBox { MaxLength = 250, PlaceholderText = "Observaciones de recepción en patio (opcional)" };

            tlpInputs.Controls.Add(UITheme.CreateStackedField("Folio de inspección", _txtInspectionFolio, required: true), 0, 0);
            tlpInputs.Controls.Add(UITheme.CreateStackedField("Contrato activo", _cboContract, required: true), 1, 0);
            tlpInputs.Controls.Add(UITheme.CreateStackedField("Unidad por devolver", _cboUnit, required: true), 0, 1);
            tlpInputs.Controls.Add(UITheme.CreateStackedField("Inspector de patio", _cboInspector), 1, 1);

            tlpInputs.Controls.Add(_unitReferenceBanner, 0, 2);
            tlpInputs.SetColumnSpan(_unitReferenceBanner, 2);

            tlpInputs.Controls.Add(UITheme.CreateStackedField("Horómetro de retorno (h)", _nudReturnedHourMeter, required: true), 0, 3);
            tlpInputs.Controls.Add(UITheme.CreateStackedField("Combustible devuelto (L)", _nudReturnedFuelLiters), 1, 3);
            tlpInputs.Controls.Add(UITheme.CreateStackedField("Odómetro de retorno (km)", _nudReturnedOdometerKm), 0, 4);
            tlpInputs.Controls.Add(UITheme.CreateStackedField("Severidad del daño", _cboSeverityLevel), 1, 4);
            tlpInputs.Controls.Add(UITheme.CreateStackedField("Costo estimado reparación ($)", _nudEstimatedRepairCost), 0, 5);
            tlpInputs.Controls.Add(_chkSendToMaintenance, 1, 5);

            var damageField = UITheme.CreateStackedField("Descripción de daños", _txtDamageDescription);
            tlpInputs.Controls.Add(damageField, 0, 6);
            tlpInputs.SetColumnSpan(damageField, 2);

            var commentField = UITheme.CreateStackedField("Comentarios del inspector", _txtInspectorComments);
            tlpInputs.Controls.Add(commentField, 0, 7);
            tlpInputs.SetColumnSpan(commentField, 2);

            _btnProcessInspection = UITheme.CreateSuccessButton("Registrar Devolución e Inspección", 260, 38, _toolTip, "Guarda la inspección, actualiza el estado de la unidad y liquida garantía");
            _btnProcessInspection.Click += OnProcessInspectionClicked;
            var actionWrap = UITheme.CreateActionGrid(1, _btnProcessInspection);

            formScroll.Controls.Add(actionWrap);
            formScroll.Controls.Add(tlpInputs);
            formBody.Controls.Add(formScroll);
            topGrid.Controls.Add(formCard, 0, 0);

            // CARD 2: Unidades pendientes + Liquidación en vivo
            var rightCard = UITheme.CreateCard(
                "2. Unidades Pendientes y Liquidación de Garantía",
                out var rightBody,
                subtitle: "Selecciona una unidad pendiente para cargar automáticamente sus lecturas de salida.",
                accentColor: UITheme.WarningAccent,
                bodyPadding: new Padding(12, 8, 12, 10));
            rightCard.Margin = new Padding(6, 0, 0, 0);

            _dgvUnreturnedUnits = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvUnreturnedUnits, readOnly: true);
            _dgvUnreturnedUnits.SelectionChanged += OnUnreturnedGridSelectionChanged;

            // Tarjeta de cálculo de recargos en vivo
            var pnlSurchargePreview = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 152,
                BackColor = UITheme.SubtleBg,
                Padding = new Padding(12, 8, 12, 8),
                Margin = new Padding(0, 8, 0, 0)
            };
            pnlSurchargePreview.Paint += (_, e) =>
            {
                using var pen = new Pen(UITheme.BorderStrong, 1f);
                e.Graphics.DrawRectangle(pen, 0, 0, pnlSurchargePreview.Width - 1, pnlSurchargePreview.Height - 1);
            };

            var tlpSurcharges = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 5,
                BackColor = Color.Transparent
            };
            tlpSurcharges.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            tlpSurcharges.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            tlpSurcharges.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.4f));
            tlpSurcharges.RowStyles.Add(new RowStyle(SizeType.Absolute, 22f));
            tlpSurcharges.RowStyles.Add(new RowStyle(SizeType.Absolute, 24f));
            tlpSurcharges.RowStyles.Add(new RowStyle(SizeType.Absolute, 24f));
            tlpSurcharges.RowStyles.Add(new RowStyle(SizeType.Absolute, 26f));
            tlpSurcharges.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var lblPrevTitle = new Label
            {
                Text = "CÁLCULO EN VIVO DE RECARGOS Y GARANTÍA",
                Font = UITheme.FontSectionHeader,
                ForeColor = UITheme.Primary,
                Dock = DockStyle.Fill
            };
            tlpSurcharges.Controls.Add(lblPrevTitle, 0, 0);
            tlpSurcharges.SetColumnSpan(lblPrevTitle, 3);

            _lblHoursUsed = new Label { Text = "Horas uso: 0.00 h", Dock = DockStyle.Fill, Font = UITheme.FontSmall, ForeColor = UITheme.TextPrimary };
            _lblExcessHours = new Label { Text = "Exceso: 0.00 h", Dock = DockStyle.Fill, Font = UITheme.FontSmall, ForeColor = UITheme.TextSecondary };
            _lblExcessHoursCharge = new Label { Text = "Cargo exceso: $0.00", Dock = DockStyle.Fill, Font = UITheme.FontSmall, ForeColor = UITheme.Danger };

            _lblFuelDeficit = new Label { Text = "Déficit diésel: 0.00 L", Dock = DockStyle.Fill, Font = UITheme.FontSmall, ForeColor = UITheme.TextPrimary };
            _lblFuelCharge = new Label { Text = "Cargo diésel: $0.00", Dock = DockStyle.Fill, Font = UITheme.FontSmall, ForeColor = UITheme.Danger };
            _lblLateDays = new Label { Text = "Atraso: 0 días", Dock = DockStyle.Fill, Font = UITheme.FontSmall, ForeColor = UITheme.TextSecondary };

            _lblLateCharge = new Label { Text = "Cargo mora: $0.00", Dock = DockStyle.Fill, Font = UITheme.FontSmall, ForeColor = UITheme.Danger };
            _lblDamageCharge = new Label { Text = "Cargo daños: $0.00", Dock = DockStyle.Fill, Font = UITheme.FontSmall, ForeColor = UITheme.Danger };
            _lblContractTotalSurcharges = new Label { Text = "Acum. contrato: $0.00", Dock = DockStyle.Fill, Font = UITheme.FontSmall, ForeColor = UITheme.TextSecondary };

            _lblTotalExtraCharges = new Label
            {
                Text = "Total recargos: $0.00 MXN",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = UITheme.Danger,
                TextAlign = ContentAlignment.BottomLeft
            };
            _lblDepositRefund = new Label
            {
                Text = "Reembolso garantía: $0.00 MXN",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = UITheme.Success,
                TextAlign = ContentAlignment.BottomRight
            };

            tlpSurcharges.Controls.Add(_lblHoursUsed, 0, 1);
            tlpSurcharges.Controls.Add(_lblExcessHours, 1, 1);
            tlpSurcharges.Controls.Add(_lblExcessHoursCharge, 2, 1);

            tlpSurcharges.Controls.Add(_lblFuelDeficit, 0, 2);
            tlpSurcharges.Controls.Add(_lblFuelCharge, 1, 2);
            tlpSurcharges.Controls.Add(_lblLateDays, 2, 2);

            tlpSurcharges.Controls.Add(_lblLateCharge, 0, 3);
            tlpSurcharges.Controls.Add(_lblDamageCharge, 1, 3);
            tlpSurcharges.Controls.Add(_lblContractTotalSurcharges, 2, 3);

            tlpSurcharges.Controls.Add(_lblTotalExtraCharges, 0, 4);
            tlpSurcharges.Controls.Add(_lblDepositRefund, 1, 4);
            tlpSurcharges.SetColumnSpan(_lblDepositRefund, 2);

            pnlSurchargePreview.Controls.Add(tlpSurcharges);

            rightBody.Controls.Add(_dgvUnreturnedUnits);
            rightBody.Controls.Add(pnlSurchargePreview);
            topGrid.Controls.Add(rightCard, 1, 0);

            splitMain.Panel1.Controls.Add(topGrid);

            // INFERIOR: Historial de inspecciones
            var historyCard = UITheme.CreateCard("Historial de Inspecciones Realizadas", out var historyBody, bodyPadding: new Padding(12, 8, 12, 0));

            var pnlHistoryBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 42,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 2, 0, 4)
            };

            _txtSearchHistory = UITheme.CreateSearchBox("Buscar por folio, contrato, cliente o unidad...", 260);
            _txtSearchHistory.TextChanged += (_, _) => LoadInspectionsHistory();

            _btnRefresh = UITheme.CreatePrimaryButton("Actualizar", 96, 30);
            _btnRefresh.Margin = new Padding(0, 2, 6, 0);
            _btnRefresh.Click += (_, _) => { LoadActiveContracts(); LoadInspectionsHistory(); };

            _btnExportCsv = UITheme.CreateSecondaryButton("Exportar CSV", 112, 30);
            _btnExportCsv.Margin = new Padding(0, 2, 0, 0);
            _btnExportCsv.Click += (_, _) => GridViewStyler.ExportDataGridViewToCsv(_dgvInspectionsHistory, "Inspecciones_Retorno.csv");

            pnlHistoryBar.Controls.AddRange(new Control[] { _txtSearchHistory, _btnRefresh, _btnExportCsv });

            _dgvInspectionsHistory = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvInspectionsHistory, readOnly: true);

            var footer = UITheme.CreateGridFooter(out _lblHistoryCount);

            historyBody.Controls.Add(_dgvInspectionsHistory);
            historyBody.Controls.Add(footer);
            historyBody.Controls.Add(pnlHistoryBar);

            splitMain.Panel2.Controls.Add(historyCard);
            bodyWrap.Controls.Add(splitMain);

            Controls.Add(bodyWrap);
            if (readOnlyBanner != null) Controls.Add(readOnlyBanner);
            Controls.Add(headerPanel);
        }

        private void GenerateNextFolio()
        {
            _txtInspectionFolio.Text = $"INSP-{DateTime.Now:yyyyMMdd}-{DateTime.Now:HHmmss}";
        }

        private void LoadCatalogs()
        {
            try
            {
                var dtEmployees = _employeeRepo.GetEmployees();
                _cboInspector.DisplayMember = "FullName";
                _cboInspector.ValueMember = "EmployeeId";
                _cboInspector.DataSource = dtEmployees;

                if (SessionContext.CurrentEmployeeId > 0)
                    _cboInspector.SelectedValue = SessionContext.CurrentEmployeeId;

                var dtSeverity = _catalogRepo.GetDamageSeverityLevels(onlyActive: true);
                _cboSeverityLevel.DisplayMember = "SeverityName";
                _cboSeverityLevel.ValueMember = "SeverityLevelId";
                _cboSeverityLevel.DataSource = dtSeverity;
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Catálogos de Inspección");
            }
        }

        private void LoadActiveContracts()
        {
            try
            {
                int? branchId = SessionContext.CurrentBranchId > 0 ? SessionContext.CurrentBranchId : null;
                var dtContracts = _contractRepo.GetActiveContractsForInspection(branchId);

                _cboContract.DisplayMember = "ContractFolio";
                _cboContract.ValueMember = "ContractId";
                _cboContract.DataSource = dtContracts;

                if (dtContracts.Rows.Count == 0)
                {
                    _cboUnit.DataSource = null;
                    _dgvUnreturnedUnits.DataSource = null;
                    _lblUnitReference.Text = "No hay contratos activos con unidades pendientes de devolución en esta sucursal.";
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Contratos Activos");
            }
        }

        private void OnContractChanged(object? sender, EventArgs e)
        {
            if (_cboContract.SelectedValue != null && int.TryParse(_cboContract.SelectedValue.ToString(), out int contractId))
            {
                try
                {
                    if (_cboContract.SelectedItem is DataRowView contractRow)
                    {
                        if (contractRow["ScheduledEndDate"] != DBNull.Value)
                            _currentScheduledEndDate = Convert.ToDateTime(contractRow["ScheduledEndDate"]);
                        if (contractRow["DepositAmount"] != DBNull.Value)
                            _currentDepositAmount = Convert.ToDecimal(contractRow["DepositAmount"]);
                    }

                    var dtUnits = _contractRepo.GetUnreturnedUnitsByContract(contractId);
                    _dgvUnreturnedUnits.DataSource = dtUnits;

                    _cboUnit.DisplayMember = "UnitInternalCode";
                    _cboUnit.ValueMember = "UnitId";
                    _cboUnit.DataSource = dtUnits;

                    GridViewStyler.HideColumns(_dgvUnreturnedUnits, "ContractDetailId", "ContractId", "UnitId", "ModelId", "ModelCode", "SerialNumber");

                    GridViewStyler.FormatColumn(_dgvUnreturnedUnits, "UnitInternalCode", "Unidad", fillWeight: 78f);
                    GridViewStyler.FormatColumn(_dgvUnreturnedUnits, "ModelName", "Modelo", fillWeight: 145f);
                    GridViewStyler.FormatColumn(_dgvUnreturnedUnits, "StartHourMeter", "Horóm. Salida", "N1", alignRight: true, fillWeight: 88f);
                    GridViewStyler.FormatColumn(_dgvUnreturnedUnits, "DispatchedFuelLiters", "Diésel Salida (L)", "N1", alignRight: true, fillWeight: 92f);
                    GridViewStyler.FormatColumn(_dgvUnreturnedUnits, "AppliedDailyRate", "Tarifa Día", "C2", alignRight: true, fillWeight: 88f);

                    decimal contractSurcharges = _contractRepo.GetContractTotalSurcharges(contractId);
                    _lblContractTotalSurcharges.Text = $"Acum. contrato: {MetricUnitFormatter.FormatCurrency(contractSurcharges)}";
                }
                catch (Exception ex)
                {
                    ErrorHandler.HandleException(ex, "Carga de Unidades Pendientes");
                }
            }
        }

        private void OnUnitSelectionChanged(object? sender, EventArgs e)
        {
            if (_cboUnit.SelectedItem is DataRowView unitRow)
                ApplyUnitRowToInspection(unitRow);
        }

        private void OnUnreturnedGridSelectionChanged(object? sender, EventArgs e)
        {
            if (_dgvUnreturnedUnits.CurrentRow?.DataBoundItem is DataRowView unitRow)
            {
                int unitId = Convert.ToInt32(unitRow["UnitId"]);
                _cboUnit.SelectedValue = unitId;
                ApplyUnitRowToInspection(unitRow);
            }
        }

        private void ApplyUnitRowToInspection(DataRowView unitRow)
        {
            try
            {
                _currentStartHourMeter = Convert.ToDecimal(unitRow["StartHourMeter"]);
                _currentDispatchedFuel = Convert.ToDecimal(unitRow["DispatchedFuelLiters"]);
                _currentRentalDays = Convert.ToInt32(unitRow["RentalDays"]);
                _currentIncludedHoursPerDay = Convert.ToDecimal(unitRow["IncludedHoursPerDay"]);
                _currentHourlyRate = Convert.ToDecimal(unitRow["HourlyRentalRate"]);
                _currentDailyRate = Convert.ToDecimal(unitRow["AppliedDailyRate"]);

                if (unitRow.Row.Table.Columns.Contains("LineDepositAmount") && unitRow["LineDepositAmount"] != DBNull.Value)
                    _currentDepositAmount = Convert.ToDecimal(unitRow["LineDepositAmount"]);

                decimal odo = 0m;
                if (unitRow.Row.Table.Columns.Contains("CurrentOdometerKm") && unitRow["CurrentOdometerKm"] != DBNull.Value)
                    odo = Convert.ToDecimal(unitRow["CurrentOdometerKm"]);

                _nudReturnedHourMeter.Value = Math.Max(_nudReturnedHourMeter.Minimum, _currentStartHourMeter);
                _nudReturnedFuelLiters.Value = Math.Max(_nudReturnedFuelLiters.Minimum, _currentDispatchedFuel);
                _nudReturnedOdometerKm.Value = Math.Max(_nudReturnedOdometerKm.Minimum, odo);

                _lblUnitReference.Text =
                    $"Salida → Horómetro: {_currentStartHourMeter:N1} h  ·  Diésel: {_currentDispatchedFuel:N1} L  ·  " +
                    $"Vence: {_currentScheduledEndDate:dd/MM/yyyy}  ·  Garantía: {MetricUnitFormatter.FormatCurrency(_currentDepositAmount)}";

                RecalculateReturnChargesPreview();
            }
            catch
            {
                // Silencioso en cambios rápidos de binding
            }
        }

        private void RecalculateReturnChargesPreview()
        {
            try
            {
                decimal severitySurchargePct = 0m;
                decimal severityFixedFee = 0m;

                if (_cboSeverityLevel.SelectedItem is DataRowView sevRow)
                {
                    if (sevRow.Row.Table.Columns.Contains("SurchargePercentage"))
                        severitySurchargePct = Convert.ToDecimal(sevRow["SurchargePercentage"]);
                    if (sevRow.Row.Table.Columns.Contains("FixedPenaltyFee"))
                        severityFixedFee = Convert.ToDecimal(sevRow["FixedPenaltyFee"]);

                    if (sevRow.Row.Table.Columns.Contains("RequiresImmediateMaintenance") &&
                        Convert.ToBoolean(sevRow["RequiresImmediateMaintenance"]))
                    {
                        _chkSendToMaintenance.Checked = true;
                    }
                }

                var charges = RentalBillingCalculatorService.CalculateReturnCharges(
                    startHourMeter: _currentStartHourMeter,
                    returnedHourMeter: _nudReturnedHourMeter.Value,
                    rentalDays: _currentRentalDays,
                    includedHoursPerDay: _currentIncludedHoursPerDay,
                    hourlyRate: _currentHourlyRate,
                    dispatchedFuelLiters: _currentDispatchedFuel,
                    returnedFuelLiters: _nudReturnedFuelLiters.Value,
                    scheduledEndDate: _currentScheduledEndDate,
                    inspectionDate: DateTime.Today,
                    appliedDailyRate: _currentDailyRate,
                    estimatedRepairCost: _nudEstimatedRepairCost.Value,
                    severitySurchargePct: severitySurchargePct,
                    severityFixedFee: severityFixedFee,
                    depositAmount: _currentDepositAmount);

                _lblHoursUsed.Text = $"Horas uso: {MetricUnitFormatter.FormatHours(charges.HoursUsed)}";
                _lblExcessHours.Text = $"Exceso: {MetricUnitFormatter.FormatHours(charges.ExcessHours)}";
                _lblExcessHoursCharge.Text = $"Cargo exceso: {MetricUnitFormatter.FormatCurrency(charges.ExcessHoursCharge)}";

                _lblFuelDeficit.Text = $"Déficit diésel: {MetricUnitFormatter.FormatVolumeLiters(charges.FuelDeficitLiters)}";
                _lblFuelCharge.Text = $"Cargo diésel: {MetricUnitFormatter.FormatCurrency(charges.FuelCharge)}";
                _lblLateDays.Text = $"Atraso: {charges.LateDays} día(s)";

                _lblLateCharge.Text = $"Cargo mora: {MetricUnitFormatter.FormatCurrency(charges.LateCharge)}";
                _lblDamageCharge.Text = $"Cargo daños: {MetricUnitFormatter.FormatCurrency(charges.DamageCharge)}";
                _lblTotalExtraCharges.Text = $"Total recargos: {MetricUnitFormatter.FormatCurrency(charges.TotalExtraCharges)}";
                _lblTotalExtraCharges.ForeColor = charges.TotalExtraCharges > 0m ? UITheme.Danger : UITheme.TextPrimary;

                _lblDepositRefund.Text = $"Reembolso garantía: {MetricUnitFormatter.FormatCurrency(charges.DepositRefund)}";
            }
            catch
            {
                // Ignorar excepciones de parseo transitorio
            }
        }

        private void OnProcessInspectionClicked(object? sender, EventArgs e)
        {
            try
            {
                if (!PermissionGuardService.CanProcessInspections())
                {
                    ErrorHandler.ShowWarning("Tu perfil actual no cuenta con permisos para procesar inspecciones de devolución.", "Permiso Restringido");
                    return;
                }

                if (string.IsNullOrWhiteSpace(_txtInspectionFolio.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa un folio de inspección válido.");
                    return;
                }

                if (_cboContract.SelectedValue == null)
                {
                    ErrorHandler.ShowWarning("Selecciona un contrato de renta activo.");
                    return;
                }

                if (_cboUnit.SelectedValue == null)
                {
                    ErrorHandler.ShowWarning("Selecciona la unidad devuelta.");
                    return;
                }

                int contractId = Convert.ToInt32(_cboContract.SelectedValue);
                int unitId = Convert.ToInt32(_cboUnit.SelectedValue);
                int inspectorId = _cboInspector.SelectedValue != null ? Convert.ToInt32(_cboInspector.SelectedValue) : SessionContext.CurrentEmployeeId;
                int severityId = _cboSeverityLevel.SelectedValue != null ? Convert.ToInt32(_cboSeverityLevel.SelectedValue) : 1;

                if (_nudReturnedHourMeter.Value < _currentStartHourMeter)
                {
                    ErrorHandler.ShowWarning($"El horómetro de retorno ({_nudReturnedHourMeter.Value:N2} h) no puede ser menor al de salida ({_currentStartHourMeter:N2} h).", "Validación de Horómetro");
                    return;
                }

                string damageText = string.IsNullOrWhiteSpace(_txtDamageDescription.Text)
                    ? "Sin daños reportados"
                    : _txtDamageDescription.Text.Trim();

                string commentsText = string.IsNullOrWhiteSpace(_txtInspectorComments.Text)
                    ? "Recepción registrada en patio"
                    : _txtInspectorComments.Text.Trim();

                var request = new ReturnInspectionRequest
                {
                    InspectionFolio = _txtInspectionFolio.Text.Trim(),
                    ContractId = contractId,
                    UnitId = unitId,
                    InspectorEmployeeId = inspectorId,
                    SeverityLevelId = severityId,
                    ReturnedHourMeter = _nudReturnedHourMeter.Value,
                    ReturnedFuelLiters = _nudReturnedFuelLiters.Value,
                    ReturnedOdometerKm = _nudReturnedOdometerKm.Value,
                    DamageDescription = damageText,
                    EstimatedRepairCost = _nudEstimatedRepairCost.Value,
                    SendToMaintenance = _chkSendToMaintenance.Checked,
                    InspectorComments = commentsText
                };

                int newInspectionId = _inspectionService.ProcessReturn(request);

                string maintMessage = _chkSendToMaintenance.Checked
                    ? "\nLa unidad fue derivada automáticamente a Taller Correctivo."
                    : "\nLa unidad fue liberada y quedó Disponible en Patio.";

                ErrorHandler.ShowInfo(
                    $"Inspección #{newInspectionId} ({request.InspectionFolio}) registrada correctamente.{maintMessage}",
                    "Devolución Registrada");

                GenerateNextFolio();
                _txtDamageDescription.Clear();
                _txtInspectorComments.Clear();
                _nudEstimatedRepairCost.Value = 0m;
                _chkSendToMaintenance.Checked = false;
                LoadActiveContracts();
                LoadInspectionsHistory();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Registro de Inspección de Devolución");
            }
        }

        private void LoadInspectionsHistory()
        {
            try
            {
                int? branchId = SessionContext.CurrentBranchId > 0 ? SessionContext.CurrentBranchId : null;
                string? search = _txtSearchHistory.Text.Trim();

                var dt = _returnRepo.GetReturnInspectionsWithDamages(branchId, null, null, search);
                _dgvInspectionsHistory.DataSource = dt;

                GridViewStyler.HideColumns(
                    _dgvInspectionsHistory,
                    "ContractId", "BranchId", "BranchName", "CustomerId", "UnitId", "ModelCode",
                    "InspectorEmployeeId", "LateReturnDays", "LateReturnPenaltyAmount",
                    "TotalFuelDeficitLiters", "FuelRefillChargeAmount", "SeverityCode",
                    "EstimatedRepairCost", "TotalDamageChargeAmount", "InspectorComments");

                GridViewStyler.FormatColumn(_dgvInspectionsHistory, "InspectionId", "ID", fillWeight: 38f);
                GridViewStyler.FormatColumn(_dgvInspectionsHistory, "InspectionFolio", "Folio Insp.", fillWeight: 95f);
                GridViewStyler.FormatColumn(_dgvInspectionsHistory, "ContractFolio", "Contrato", fillWeight: 95f);
                GridViewStyler.FormatColumn(_dgvInspectionsHistory, "LegalName", "Cliente", fillWeight: 140f);
                GridViewStyler.FormatColumn(_dgvInspectionsHistory, "UnitInternalCode", "Unidad", fillWeight: 72f);
                GridViewStyler.FormatColumn(_dgvInspectionsHistory, "ModelName", "Modelo", fillWeight: 125f);
                GridViewStyler.FormatColumn(_dgvInspectionsHistory, "InspectorFullName", "Inspector", fillWeight: 105f);
                GridViewStyler.FormatColumn(_dgvInspectionsHistory, "InspectionDate", "Fecha", fillWeight: 78f);
                GridViewStyler.FormatColumn(_dgvInspectionsHistory, "SeverityName", "Severidad", fillWeight: 95f);
                GridViewStyler.FormatColumn(_dgvInspectionsHistory, "TotalExtraChargeAmount", "Recargos", "C2", alignRight: true, fillWeight: 88f);
                GridViewStyler.FormatColumn(_dgvInspectionsHistory, "DepositRefundedAmount", "Reembolso", "C2", alignRight: true, fillWeight: 88f);
                GridViewStyler.FormatColumn(_dgvInspectionsHistory, "InspectionResultStatus", "Resultado", fillWeight: 105f);
                GridViewStyler.FormatColumn(_dgvInspectionsHistory, "RequiresMaintenance", "A Taller", fillWeight: 62f);

                UITheme.UpdateGridCount(_lblHistoryCount, dt.Rows.Count, "inspección", "inspecciones");
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Historial de Inspecciones");
            }
        }

        private void ApplySecurityPermissions()
        {
            _btnProcessInspection.Enabled = PermissionGuardService.CanProcessInspections();
        }
    }
}
