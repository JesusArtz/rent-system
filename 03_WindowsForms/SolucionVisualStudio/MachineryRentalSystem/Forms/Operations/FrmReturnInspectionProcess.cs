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
    /// Formulario operativo transaccional para la inspección técnica de devolución de maquinaria,
    /// peritaje de daños físicos, cálculo de recargos (horómetro, combustible, mora) y envío opcional a taller.
    /// Consume usp_ReturnInspectionProcess, vw_ReturnInspectionsWithDamages y ufn_CalculateContractTotalSurcharges.
    /// </summary>
    public sealed class FrmReturnInspectionProcess : Form
    {
        private static readonly CultureInfo EsMxCulture = new("es-MX");

        private readonly RentalContractRepository _contractRepo;
        private readonly ReturnInspectionRepository _returnRepo;
        private readonly CatalogRepository _catalogRepo;
        private readonly EmployeeRepository _employeeRepo;
        private readonly ReturnInspectionService _inspectionService;

        // Selectores de Contrato y Unidad
        private ComboBox _cboContract = null!;
        private ComboBox _cboUnit = null!;
        private DataGridView _dgvUnreturnedUnits = null!;

        // Campos de Inspección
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

        // Panel de Previsualización de Recargos en Vivo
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

        // Botonera de Acciones
        private Button _btnProcessInspection = null!;
        private Button _btnRefresh = null!;
        private Button _btnExportCsv = null!;

        // Historial de Inspecciones
        private DataGridView _dgvInspectionsHistory = null!;
        private TextBox _txtSearchHistory = null!;

        // Datos en memoria de la unidad seleccionada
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
            Text = "Inspección de Devolución y Cálculo de Recargos (Maestro-Detalle) — MachineryRentalDB";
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
                Text = "Inspección de Devolución de Maquinaria y Recargos Operativos",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 8)
            };

            var lblSubtitle = new Label
            {
                Text = "Peritaje de daños en patio, lectura de horómetro/combustible, liquidación de depósito y derivación a mantenimiento",
                ForeColor = Color.FromArgb(200, 215, 235),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                AutoSize = true,
                Location = new Point(18, 35)
            };

            headerPanel.Controls.Add(lblTitle);
            headerPanel.Controls.Add(lblSubtitle);

            // 2. Contenedor Principal Dividido
            var splitMain = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterDistance = 470,
                Padding = new Padding(10)
            };

            // SECCIÓN SUPERIOR: Panel Izquierdo (Entradas y Contrato) / Panel Derecho (Unidades Pendientes y Previsualización)
            var topPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(0)
            };
            topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            topPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

            // Columna 1 Superior: Datos de Inspección y Lecturas Técnicas
            var grpInspectionForm = new GroupBox
            {
                Text = "Datos del Peritaje y Lecturas Físicas de Recepción",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                Padding = new Padding(12)
            };

            var tlpInputs = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 9,
                Font = new Font("Segoe UI", 9f, FontStyle.Regular)
            };
            tlpInputs.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150f));
            tlpInputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            for (int r = 0; r < 9; r++)
                tlpInputs.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));

            // Fila 0: Folio Inspección
            tlpInputs.Controls.Add(new Label { Text = "Folio Inspección:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 0);
            _txtInspectionFolio = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9f, FontStyle.Bold), MaxLength = 25 };
            tlpInputs.Controls.Add(_txtInspectionFolio, 1, 0);

            // Fila 1: Contrato de Renta Activo
            tlpInputs.Controls.Add(new Label { Text = "Contrato de Renta:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 1);
            _cboContract = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            _cboContract.SelectedIndexChanged += OnContractChanged;
            tlpInputs.Controls.Add(_cboContract, 1, 1);

            // Fila 2: Unidad a Devolver
            tlpInputs.Controls.Add(new Label { Text = "Unidad por Devolver:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 2);
            _cboUnit = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            _cboUnit.SelectedIndexChanged += OnUnitSelectionChanged;
            tlpInputs.Controls.Add(_cboUnit, 1, 2);

            // Fila 3: Inspector y Nivel de Severidad
            tlpInputs.Controls.Add(new Label { Text = "Inspector / Severidad:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 3);
            var pnlInspSev = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            pnlInspSev.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            pnlInspSev.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            _cboInspector = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            _cboSeverityLevel = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            _cboSeverityLevel.SelectedIndexChanged += (s, e) => RecalculateReturnChargesPreview();
            pnlInspSev.Controls.Add(_cboInspector, 0, 0);
            pnlInspSev.Controls.Add(_cboSeverityLevel, 1, 0);
            tlpInputs.Controls.Add(pnlInspSev, 1, 3);

            // Fila 4: Horómetro Retorno (h) y Combustible (L)
            tlpInputs.Controls.Add(new Label { Text = "Horómetro (h) / Diésel (L):", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 4);
            var pnlMeterFuel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            pnlMeterFuel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            pnlMeterFuel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            _nudReturnedHourMeter = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 0m, Maximum = 999999m, DecimalPlaces = 2 };
            _nudReturnedFuelLiters = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 0m, Maximum = 5000m, DecimalPlaces = 2 };
            _nudReturnedHourMeter.ValueChanged += (s, e) => RecalculateReturnChargesPreview();
            _nudReturnedFuelLiters.ValueChanged += (s, e) => RecalculateReturnChargesPreview();
            pnlMeterFuel.Controls.Add(_nudReturnedHourMeter, 0, 0);
            pnlMeterFuel.Controls.Add(_nudReturnedFuelLiters, 1, 0);
            tlpInputs.Controls.Add(pnlMeterFuel, 1, 4);

            // Fila 5: Odómetro (km) y Costo Estimado Reparación ($)
            tlpInputs.Controls.Add(new Label { Text = "Odómetro (km) / Reparación ($):", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 5);
            var pnlOdoCost = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            pnlOdoCost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            pnlOdoCost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            _nudReturnedOdometerKm = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 0m, Maximum = 9999999m, DecimalPlaces = 2 };
            _nudEstimatedRepairCost = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 0m, Maximum = 1000000m, DecimalPlaces = 2 };
            _nudEstimatedRepairCost.ValueChanged += (s, e) => RecalculateReturnChargesPreview();
            pnlOdoCost.Controls.Add(_nudReturnedOdometerKm, 0, 0);
            pnlOdoCost.Controls.Add(_nudEstimatedRepairCost, 1, 0);
            tlpInputs.Controls.Add(pnlOdoCost, 1, 5);

            // Fila 6: Descripción de Daños
            tlpInputs.Controls.Add(new Label { Text = "Descripción de Daños:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 6);
            _txtDamageDescription = new TextBox { Dock = DockStyle.Fill, MaxLength = 250, Text = "Sin daños estructurales ni fugas hidráulicas" };
            tlpInputs.Controls.Add(_txtDamageDescription, 1, 6);

            // Fila 7: Comentarios del Inspector y CheckBox Enviar a Taller
            tlpInputs.Controls.Add(new Label { Text = "Comentarios / Taller:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 7);
            var pnlCommentsMaint = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            pnlCommentsMaint.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60f));
            pnlCommentsMaint.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));
            _txtInspectorComments = new TextBox { Dock = DockStyle.Fill, MaxLength = 250, Text = "Recepción conforme en patio principal" };
            _chkSendToMaintenance = new CheckBox
            {
                Dock = DockStyle.Fill,
                Text = "Enviar a Taller (MAINT_CORR)",
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                ForeColor = GridViewStyler.CorporateDangerRed
            };
            pnlCommentsMaint.Controls.Add(_txtInspectorComments, 0, 0);
            pnlCommentsMaint.Controls.Add(_chkSendToMaintenance, 1, 0);
            tlpInputs.Controls.Add(pnlCommentsMaint, 1, 7);

            // Fila 8: Botón Procesar Inspección
            var pnlActionBtn = new Panel { Dock = DockStyle.Fill };
            _btnProcessInspection = GridViewStyler.CreateActionButton("Procesar Devolución e Inspección Transaccional (usp_ReturnInspectionProcess)", GridViewStyler.CorporateSuccessGreen, 360, 34);
            _btnProcessInspection.Click += OnProcessInspectionClicked;
            pnlActionBtn.Controls.Add(_btnProcessInspection);
            tlpInputs.Controls.Add(pnlActionBtn, 1, 8);

            grpInspectionForm.Controls.Add(tlpInputs);
            topPanel.Controls.Add(grpInspectionForm, 0, 0);

            // Columna 2 Superior: Grilla de Unidades Pendientes + Panel de Previsualización de Recargos
            var pnlRightTop = new Panel { Dock = DockStyle.Fill, Padding = new Padding(6, 0, 0, 0) };

            var grpUnreturned = new GroupBox
            {
                Text = "Unidades Pendientes de Devolución en el Contrato Seleccionado",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                Padding = new Padding(8)
            };

            _dgvUnreturnedUnits = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvUnreturnedUnits, readOnly: true);
            _dgvUnreturnedUnits.SelectionChanged += OnUnreturnedGridSelectionChanged;

            // Panel de Recargos en Vivo (Cálculo Financiero y Liquidación)
            var pnlSurchargePreview = new GroupBox
            {
                Text = "Previsualización Financiera de Recargos y Liquidación de Garantía",
                Dock = DockStyle.Bottom,
                Height = 150,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                BackColor = Color.FromArgb(240, 245, 252),
                Padding = new Padding(8)
            };

            var tlpSurcharges = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 4,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular)
            };
            tlpSurcharges.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            tlpSurcharges.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            tlpSurcharges.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.4f));

            _lblHoursUsed = new Label { Text = "Horas Uso: 0.00 h", AutoSize = true };
            _lblExcessHours = new Label { Text = "Horas Exceso: 0.00 h", AutoSize = true };
            _lblExcessHoursCharge = new Label { Text = "Cargo Exceso: $0.00", AutoSize = true, ForeColor = GridViewStyler.CorporateDangerRed };

            _lblFuelDeficit = new Label { Text = "Déficit Diésel: 0.00 L", AutoSize = true };
            _lblFuelCharge = new Label { Text = "Cargo Diésel: $0.00", AutoSize = true, ForeColor = GridViewStyler.CorporateDangerRed };
            _lblLateDays = new Label { Text = "Días Atraso: 0", AutoSize = true };

            _lblLateCharge = new Label { Text = "Cargo Mora: $0.00", AutoSize = true, ForeColor = GridViewStyler.CorporateDangerRed };
            _lblDamageCharge = new Label { Text = "Cargo Daños: $0.00", AutoSize = true, ForeColor = GridViewStyler.CorporateDangerRed };
            _lblTotalExtraCharges = new Label { Text = "Recargos Totales: $0.00", AutoSize = true, Font = new Font("Segoe UI", 8.75f, FontStyle.Bold), ForeColor = GridViewStyler.CorporateDangerRed };

            _lblDepositRefund = new Label { Text = "Reembolso Garantía: $0.00", AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold), ForeColor = GridViewStyler.CorporateSuccessGreen };
            _lblContractTotalSurcharges = new Label { Text = "Recargos Contrato (Acum): $0.00", AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = GridViewStyler.CorporateDarkNavy };

            tlpSurcharges.Controls.Add(_lblHoursUsed, 0, 0);
            tlpSurcharges.Controls.Add(_lblExcessHours, 1, 0);
            tlpSurcharges.Controls.Add(_lblExcessHoursCharge, 2, 0);

            tlpSurcharges.Controls.Add(_lblFuelDeficit, 0, 1);
            tlpSurcharges.Controls.Add(_lblFuelCharge, 1, 1);
            tlpSurcharges.Controls.Add(_lblLateDays, 2, 1);

            tlpSurcharges.Controls.Add(_lblLateCharge, 0, 2);
            tlpSurcharges.Controls.Add(_lblDamageCharge, 1, 2);
            tlpSurcharges.Controls.Add(_lblTotalExtraCharges, 2, 2);

            tlpSurcharges.Controls.Add(_lblDepositRefund, 0, 3);
            tlpSurcharges.Controls.Add(_lblContractTotalSurcharges, 1, 3);

            pnlSurchargePreview.Controls.Add(tlpSurcharges);

            grpUnreturned.Controls.Add(_dgvUnreturnedUnits);
            grpUnreturned.Controls.Add(pnlSurchargePreview);

            pnlRightTop.Controls.Add(grpUnreturned);
            topPanel.Controls.Add(pnlRightTop, 1, 0);

            splitMain.Panel1.Controls.Add(topPanel);

            // SECCIÓN INFERIOR: Historial de Inspecciones y Peritajes de Daños
            var grpHistory = new GroupBox
            {
                Text = "Historial de Inspecciones y Peritajes Técnicos de Daño (vw_ReturnInspectionsWithDamages)",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                Padding = new Padding(10)
            };

            var pnlHistoryBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 38,
                FlowDirection = FlowDirection.LeftToRight
            };

            pnlHistoryBar.Controls.Add(new Label { Text = "Buscar en Historial:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(4, 7, 4, 4) });
            _txtSearchHistory = new TextBox { Width = 220, Margin = new Padding(4, 4, 10, 4) };
            _txtSearchHistory.TextChanged += (s, e) => LoadInspectionsHistory();
            pnlHistoryBar.Controls.Add(_txtSearchHistory);

            _btnRefresh = GridViewStyler.CreateActionButton("Actualizar Historial", GridViewStyler.CorporatePrimaryBlue, 150, 28);
            _btnRefresh.Click += (s, e) => LoadInspectionsHistory();
            pnlHistoryBar.Controls.Add(_btnRefresh);

            _btnExportCsv = GridViewStyler.CreateActionButton("Exportar CSV", GridViewStyler.CorporateDarkNavy, 120, 28);
            _btnExportCsv.Click += (s, e) => GridViewStyler.ExportDataGridViewToCsv(_dgvInspectionsHistory, "Inspecciones_Retorno.csv");
            pnlHistoryBar.Controls.Add(_btnExportCsv);

            _dgvInspectionsHistory = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvInspectionsHistory, readOnly: true);

            grpHistory.Controls.Add(_dgvInspectionsHistory);
            grpHistory.Controls.Add(pnlHistoryBar);

            splitMain.Panel2.Controls.Add(grpHistory);

            Controls.Add(splitMain);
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
                // Empleados Inspectores
                var dtEmployees = _employeeRepo.GetEmployees();
                _cboInspector.DisplayMember = "FullName";
                _cboInspector.ValueMember = "EmployeeId";
                _cboInspector.DataSource = dtEmployees;

                if (SessionContext.CurrentEmployeeId > 0)
                {
                    _cboInspector.SelectedValue = SessionContext.CurrentEmployeeId;
                }

                // Niveles de Severidad de Daño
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

                    // Ocultar columnas internas en grilla
                    string[] hiddenCols = { "ContractDetailId", "ContractId", "UnitId", "ModelId", "ModelCode", "SerialNumber" };
                    foreach (var col in hiddenCols)
                    {
                        if (_dgvUnreturnedUnits.Columns.Contains(col))
                            _dgvUnreturnedUnits.Columns[col].Visible = false;
                    }

                    if (_dgvUnreturnedUnits.Columns.Contains("UnitInternalCode"))
                        _dgvUnreturnedUnits.Columns["UnitInternalCode"].HeaderText = "Código";
                    if (_dgvUnreturnedUnits.Columns.Contains("ModelName"))
                        _dgvUnreturnedUnits.Columns["ModelName"].HeaderText = "Modelo";
                    if (_dgvUnreturnedUnits.Columns.Contains("StartHourMeter"))
                        _dgvUnreturnedUnits.Columns["StartHourMeter"].HeaderText = "Horóm. Salida";
                    if (_dgvUnreturnedUnits.Columns.Contains("DispatchedFuelLiters"))
                        _dgvUnreturnedUnits.Columns["DispatchedFuelLiters"].HeaderText = "Diésel Salida";
                    if (_dgvUnreturnedUnits.Columns.Contains("AppliedDailyRate"))
                    {
                        _dgvUnreturnedUnits.Columns["AppliedDailyRate"].HeaderText = "Tarifa Diaria";
                        _dgvUnreturnedUnits.Columns["AppliedDailyRate"].DefaultCellStyle.Format = "C2";
                    }

                    // Total acumulado de recargos del contrato
                    decimal contractSurcharges = _contractRepo.GetContractTotalSurcharges(contractId);
                    _lblContractTotalSurcharges.Text = $"Recargos Contrato (Acum): {MetricUnitFormatter.FormatCurrency(contractSurcharges)}";
                }
                catch (Exception ex)
                {
                    ErrorHandler.HandleException(ex, "Carga de Unidades por Devolver");
                }
            }
        }

        private void OnUnitSelectionChanged(object? sender, EventArgs e)
        {
            if (_cboUnit.SelectedItem is DataRowView unitRow)
            {
                ApplyUnitRowToInspection(unitRow);
            }
        }

        private void OnUnreturnedGridSelectionChanged(object? sender, EventArgs e)
        {
            if (_dgvUnreturnedUnits.CurrentRow != null && _dgvUnreturnedUnits.CurrentRow.DataBoundItem is DataRowView unitRow)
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

                    if (sevRow.Row.Table.Columns.Contains("RequiresImmediateMaintenance"))
                    {
                        bool reqMaint = Convert.ToBoolean(sevRow["RequiresImmediateMaintenance"]);
                        if (reqMaint) _chkSendToMaintenance.Checked = true;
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

                _lblHoursUsed.Text = $"Horas Uso: {MetricUnitFormatter.FormatHours(charges.HoursUsed)}";
                _lblExcessHours.Text = $"Horas Exceso: {MetricUnitFormatter.FormatHours(charges.ExcessHours)}";
                _lblExcessHoursCharge.Text = $"Cargo Exceso: {MetricUnitFormatter.FormatCurrency(charges.ExcessHoursCharge)}";

                _lblFuelDeficit.Text = $"Déficit Diésel: {MetricUnitFormatter.FormatVolumeLiters(charges.FuelDeficitLiters)}";
                _lblFuelCharge.Text = $"Cargo Diésel: {MetricUnitFormatter.FormatCurrency(charges.FuelCharge)}";
                _lblLateDays.Text = $"Días Atraso: {charges.LateDays} días";

                _lblLateCharge.Text = $"Cargo Mora: {MetricUnitFormatter.FormatCurrency(charges.LateCharge)}";
                _lblDamageCharge.Text = $"Cargo Daños: {MetricUnitFormatter.FormatCurrency(charges.DamageCharge)}";
                _lblTotalExtraCharges.Text = $"Recargos Totales: {MetricUnitFormatter.FormatCurrency(charges.TotalExtraCharges)}";

                _lblDepositRefund.Text = $"Reembolso Garantía: {MetricUnitFormatter.FormatCurrency(charges.DepositRefund)}";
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
                    ErrorHandler.ShowWarning("El rol actual del usuario no cuenta con privilegios para procesar inspecciones de retorno.");
                    return;
                }

                if (string.IsNullOrWhiteSpace(_txtInspectionFolio.Text))
                {
                    ErrorHandler.ShowWarning("Debe proporcionar un folio de inspección válido.");
                    return;
                }

                if (_cboContract.SelectedValue == null)
                {
                    ErrorHandler.ShowWarning("Debe seleccionar un contrato de renta activo.");
                    return;
                }

                if (_cboUnit.SelectedValue == null)
                {
                    ErrorHandler.ShowWarning("Debe seleccionar la unidad de maquinaria devuelta.");
                    return;
                }

                int contractId = Convert.ToInt32(_cboContract.SelectedValue);
                int unitId = Convert.ToInt32(_cboUnit.SelectedValue);
                int inspectorId = _cboInspector.SelectedValue != null ? Convert.ToInt32(_cboInspector.SelectedValue) : SessionContext.CurrentEmployeeId;
                int severityId = _cboSeverityLevel.SelectedValue != null ? Convert.ToInt32(_cboSeverityLevel.SelectedValue) : 1;

                if (_nudReturnedHourMeter.Value < _currentStartHourMeter)
                {
                    ErrorHandler.ShowWarning($"El horómetro de retorno ({_nudReturnedHourMeter.Value:N2} h) no puede ser menor al de salida ({_currentStartHourMeter:N2} h).");
                    return;
                }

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
                    DamageDescription = _txtDamageDescription.Text.Trim(),
                    EstimatedRepairCost = _nudEstimatedRepairCost.Value,
                    SendToMaintenance = _chkSendToMaintenance.Checked,
                    InspectorComments = _txtInspectorComments.Text.Trim()
                };

                int newInspectionId = _inspectionService.ProcessReturn(request);

                string maintMessage = _chkSendToMaintenance.Checked
                    ? "\nLa unidad ha sido transferida automáticamente a Taller Correctivo (MAINT_CORR)."
                    : "\nLa unidad ha sido liberada y regresa a estado Disponible en Patio (AVAILABLE).";

                ErrorHandler.ShowInfo(
                    $"Inspección de devolución procesada exitosamente con ID #{newInspectionId} y Folio '{request.InspectionFolio}'.{maintMessage}",
                    "Inspección Concluida");

                GenerateNextFolio();
                LoadActiveContracts();
                LoadInspectionsHistory();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Procesamiento de Devolución e Inspección");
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

                if (_dgvInspectionsHistory.Columns.Contains("InspectionId"))
                    _dgvInspectionsHistory.Columns["InspectionId"].HeaderText = "ID";
                if (_dgvInspectionsHistory.Columns.Contains("InspectionFolio"))
                    _dgvInspectionsHistory.Columns["InspectionFolio"].HeaderText = "Folio Insp.";
                if (_dgvInspectionsHistory.Columns.Contains("ContractFolio"))
                    _dgvInspectionsHistory.Columns["ContractFolio"].HeaderText = "Folio Contrato";
                if (_dgvInspectionsHistory.Columns.Contains("LegalName"))
                    _dgvInspectionsHistory.Columns["LegalName"].HeaderText = "Cliente";
                if (_dgvInspectionsHistory.Columns.Contains("UnitInternalCode"))
                    _dgvInspectionsHistory.Columns["UnitInternalCode"].HeaderText = "Cód. Unidad";
                if (_dgvInspectionsHistory.Columns.Contains("ModelName"))
                    _dgvInspectionsHistory.Columns["ModelName"].HeaderText = "Modelo";
                if (_dgvInspectionsHistory.Columns.Contains("InspectorFullName"))
                    _dgvInspectionsHistory.Columns["InspectorFullName"].HeaderText = "Inspector";
                if (_dgvInspectionsHistory.Columns.Contains("InspectionDate"))
                    _dgvInspectionsHistory.Columns["InspectionDate"].HeaderText = "Fecha Insp.";
                if (_dgvInspectionsHistory.Columns.Contains("SeverityName"))
                    _dgvInspectionsHistory.Columns["SeverityName"].HeaderText = "Severidad";
                if (_dgvInspectionsHistory.Columns.Contains("TotalExtraChargeAmount"))
                {
                    _dgvInspectionsHistory.Columns["TotalExtraChargeAmount"].HeaderText = "Recargos Totales";
                    _dgvInspectionsHistory.Columns["TotalExtraChargeAmount"].DefaultCellStyle.Format = "C2";
                }
                if (_dgvInspectionsHistory.Columns.Contains("DepositRefundedAmount"))
                {
                    _dgvInspectionsHistory.Columns["DepositRefundedAmount"].HeaderText = "Garantía Reembolsada";
                    _dgvInspectionsHistory.Columns["DepositRefundedAmount"].DefaultCellStyle.Format = "C2";
                }
                if (_dgvInspectionsHistory.Columns.Contains("InspectionResultStatus"))
                    _dgvInspectionsHistory.Columns["InspectionResultStatus"].HeaderText = "Resultado";
                if (_dgvInspectionsHistory.Columns.Contains("RequiresMaintenance"))
                    _dgvInspectionsHistory.Columns["RequiresMaintenance"].HeaderText = "¿A Taller?";

                string[] hiddenCols = { "ContractId", "BranchId", "BranchName", "CustomerId", "UnitId", "ModelCode", "InspectorEmployeeId", "LateReturnDays", "LateReturnPenaltyAmount", "TotalFuelDeficitLiters", "FuelRefillChargeAmount", "SeverityCode", "EstimatedRepairCost", "TotalDamageChargeAmount", "InspectorComments" };
                foreach (var col in hiddenCols)
                {
                    if (_dgvInspectionsHistory.Columns.Contains(col))
                        _dgvInspectionsHistory.Columns[col].Visible = false;
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Historial de Inspecciones");
            }
        }

        private void ApplySecurityPermissions()
        {
            bool canInspect = PermissionGuardService.CanProcessInspections();
            _btnProcessInspection.Enabled = canInspect;
        }
    }
}
