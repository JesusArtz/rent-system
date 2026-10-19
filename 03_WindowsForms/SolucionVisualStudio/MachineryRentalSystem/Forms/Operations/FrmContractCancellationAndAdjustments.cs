using System;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using MachineryRentalSystem.Data;
using MachineryRentalSystem.Data.Repositories;
using MachineryRentalSystem.Services;
using MachineryRentalSystem.Utils.Helpers;

namespace MachineryRentalSystem.Forms.Operations
{
    /// <summary>
    /// Formulario operativo y administrativo para la cancelación transaccional de contratos de renta
    /// (usp_RentalContractCancel) y el ajuste controlado de tarifas diarias/horarias (±25%) o baja técnica
    /// definitiva de unidades (usp_MachineryRateOrDecommissionAdjust).
    /// </summary>
    public sealed class FrmContractCancellationAndAdjustments : Form
    {
        private static readonly CultureInfo EsMxCulture = new("es-MX");

        private readonly RentalContractRepository _contractRepo;
        private readonly MachineryRepository _machineryRepo;
        private readonly RentalTransactionService _transactionService;

        // TabControl Principal
        private TabControl _tabControl = null!;
        private TabPage _tabCancellation = null!;
        private TabPage _tabAdjustments = null!;

        // --- CONTROLES TAB 1: CANCELACIÓN TRANSACCIONAL DE CONTRATOS ---
        private TextBox _txtSearchContracts = null!;
        private Button _btnRefreshContracts = null!;
        private DataGridView _dgvCancellableContracts = null!;
        private TextBox _txtSelectedContractInfo = null!;
        private TextBox _txtCancellationReason = null!;
        private Button _btnExecuteCancellation = null!;

        // --- CONTROLES TAB 2: AJUSTE DE TARIFAS (±25%) Y BAJA TÉCNICA ---
        private RadioButton _rdoRateAdjust = null!;
        private RadioButton _rdoDecommission = null!;
        private ComboBox _cboModel = null!;
        private Label _lblCurrentRates = null!;
        private Label _lblAllowedRateRange = null!;
        private NumericUpDown _nudNewDailyRate = null!;
        private NumericUpDown _nudNewHourlyRate = null!;
        private ComboBox _cboUnit = null!;
        private TextBox _txtJustificationReason = null!;
        private Button _btnApplyAdjustment = null!;
        private DataGridView _dgvAuditHistory = null!;

        // Valores en memoria del modelo seleccionado para validación de rango ±25%
        private decimal _currentDailyRate;
        private decimal _currentHourlyRate;

        public FrmContractCancellationAndAdjustments(
            RentalContractRepository? contractRepo = null,
            MachineryRepository? machineryRepo = null,
            RentalTransactionService? transactionService = null)
        {
            _contractRepo = contractRepo ?? new RentalContractRepository();
            _machineryRepo = machineryRepo ?? new MachineryRepository();
            _transactionService = transactionService ?? new RentalTransactionService(_contractRepo);

            InitializeComponent();
            ApplySecurityPermissions();
            LoadCancellableContracts();
            LoadModelsAndUnits();
            LoadAuditHistory();
        }

        private void InitializeComponent()
        {
            Text = "Cancelación de Contratos, Ajuste de Tarifas (±25%) y Bajas Técnicas — MachineryRentalDB";
            Size = new Size(1250, 800);
            MinimumSize = new Size(1050, 700);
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
                Text = "Cancelación de Contratos, Ajuste de Tarifas (±25%) y Bajas Técnicas",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 8)
            };

            var lblSubtitle = new Label
            {
                Text = "Módulo transaccional de supervisión: liberación de equipo en cancelación y auditoría estricta de cambios arancelarios",
                ForeColor = Color.FromArgb(200, 215, 235),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                AutoSize = true,
                Location = new Point(18, 35)
            };

            headerPanel.Controls.Add(lblTitle);
            headerPanel.Controls.Add(lblSubtitle);

            // 2. TabControl con 2 Pestañas Especializadas
            _tabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                Padding = new Point(16, 8),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };

            _tabCancellation = new TabPage
            {
                Text = "  Cancelación Transaccional de Contratos (usp_RentalContractCancel)  ",
                BackColor = Color.White,
                Padding = new Padding(12)
            };

            _tabAdjustments = new TabPage
            {
                Text = "  Ajuste de Tarifas (±25%) y Baja Técnica Definitiva (usp_MachineryRateOrDecommissionAdjust)  ",
                BackColor = Color.White,
                Padding = new Padding(12)
            };

            BuildCancellationTab();
            BuildAdjustmentsTab();

            _tabControl.TabPages.Add(_tabCancellation);
            _tabControl.TabPages.Add(_tabAdjustments);

            Controls.Add(_tabControl);
            Controls.Add(headerPanel);
        }

        #region TAB 1: Cancelación Transaccional de Contratos

        private void BuildCancellationTab()
        {
            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 750,
                Padding = new Padding(0)
            };

            // Panel Izquierdo: Grilla de Contratos Cancelables y Filtros
            var pnlLeft = new Panel { Dock = DockStyle.Fill };

            var grpContracts = new GroupBox
            {
                Text = "Contratos de Renta Activos o en Borrador Disponibles para Cancelación",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                Padding = new Padding(10)
            };

            var pnlFilterBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 38,
                FlowDirection = FlowDirection.LeftToRight
            };

            pnlFilterBar.Controls.Add(new Label { Text = "Buscar Contrato:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(4, 7, 4, 4), Font = new Font("Segoe UI", 9f, FontStyle.Regular) });
            _txtSearchContracts = new TextBox { Width = 220, Margin = new Padding(4, 4, 10, 4), Font = new Font("Segoe UI", 9f, FontStyle.Regular) };
            _txtSearchContracts.TextChanged += (s, e) => LoadCancellableContracts();
            pnlFilterBar.Controls.Add(_txtSearchContracts);

            _btnRefreshContracts = GridViewStyler.CreateActionButton("Actualizar", GridViewStyler.CorporatePrimaryBlue, 110, 28);
            _btnRefreshContracts.Click += (s, e) => LoadCancellableContracts();
            pnlFilterBar.Controls.Add(_btnRefreshContracts);

            _dgvCancellableContracts = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvCancellableContracts, readOnly: true);
            _dgvCancellableContracts.SelectionChanged += OnCancellableContractSelectionChanged;

            grpContracts.Controls.Add(_dgvCancellableContracts);
            grpContracts.Controls.Add(pnlFilterBar);
            pnlLeft.Controls.Add(grpContracts);

            // Panel Derecho: Panel de Confirmación, Motivo y Botón de Ejecución
            var pnlRight = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 0, 0, 0) };

            var grpAction = new GroupBox
            {
                Text = "Ejecución de Cancelación y Liberación de Maquinaria",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                Padding = new Padding(12)
            };

            var tlpAction = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                Font = new Font("Segoe UI", 9f, FontStyle.Regular)
            };
            tlpAction.RowStyles.Add(new RowStyle(SizeType.Absolute, 110f)); // Info del contrato
            tlpAction.RowStyles.Add(new RowStyle(SizeType.Absolute, 30f));  // Etiqueta motivo
            tlpAction.RowStyles.Add(new RowStyle(SizeType.Absolute, 90f));  // TextBox motivo
            tlpAction.RowStyles.Add(new RowStyle(SizeType.Absolute, 50f));  // Botón cancelar
            tlpAction.RowStyles.Add(new RowStyle(SizeType.Percent, 100f)); // Espacio / nota legal

            _txtSelectedContractInfo = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                BackColor = Color.FromArgb(245, 248, 252),
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                Text = "Seleccione un contrato de la grilla para visualizar su resumen y habilitar la cancelación."
            };
            tlpAction.Controls.Add(_txtSelectedContractInfo, 0, 0);

            tlpAction.Controls.Add(new Label
            {
                Text = "Motivo de Cancelación Obligatorio (Auditoría AuditLogs):",
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Anchor = AnchorStyles.Left,
                AutoSize = true
            }, 0, 1);

            _txtCancellationReason = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                MaxLength = 250,
                Text = "Cancelación solicitada por el cliente antes del inicio de obra sin afectación física"
            };
            tlpAction.Controls.Add(_txtCancellationReason, 0, 2);

            _btnExecuteCancellation = GridViewStyler.CreateActionButton("Ejecutar Cancelación y Liberar Maquinaria", GridViewStyler.CorporateDangerRed, 340, 36);
            _btnExecuteCancellation.Click += OnExecuteCancellationClicked;
            tlpAction.Controls.Add(_btnExecuteCancellation, 0, 3);

            var pnlNotice = new Panel { Dock = DockStyle.Fill, Padding = new Padding(4) };
            var lblNotice = new Label
            {
                Dock = DockStyle.Fill,
                Text = "Nota de Seguridad:\n\n• La cancelación revierte todas las unidades asignadas a estado 'AVAILABLE'.\n• Registra automáticamente un evento de tipo 'CANCELLATION' en AuditLogs.\n• Si el contrato ya posee inspecciones de devolución registradas o está completado, la base de datos abortará la transacción con error THROW 50031.",
                Font = new Font("Segoe UI", 8.25f, FontStyle.Italic),
                ForeColor = Color.FromArgb(90, 100, 115)
            };
            pnlNotice.Controls.Add(lblNotice);
            tlpAction.Controls.Add(pnlNotice, 0, 4);

            grpAction.Controls.Add(tlpAction);
            pnlRight.Controls.Add(grpAction);

            split.Panel1.Controls.Add(pnlLeft);
            split.Panel2.Controls.Add(pnlRight);
            _tabCancellation.Controls.Add(split);
        }

        private void LoadCancellableContracts()
        {
            try
            {
                string? search = _txtSearchContracts.Text.Trim();
                int? branchId = SessionContext.CurrentBranchId > 0 ? SessionContext.CurrentBranchId : null;

                // Solo contratos Active o Draft son cancelables
                var dt = _contractRepo.GetContractsSummary(branchId, null, null, null, search);

                var view = dt.DefaultView;
                view.RowFilter = "ContractStatus IN ('Active', 'Draft')";
                var dtFiltered = view.ToTable();

                _dgvCancellableContracts.DataSource = dtFiltered;

                if (_dgvCancellableContracts.Columns.Contains("ContractId"))
                    _dgvCancellableContracts.Columns["ContractId"].HeaderText = "ID";
                if (_dgvCancellableContracts.Columns.Contains("ContractFolio"))
                    _dgvCancellableContracts.Columns["ContractFolio"].HeaderText = "Folio Contrato";
                if (_dgvCancellableContracts.Columns.Contains("LegalName"))
                    _dgvCancellableContracts.Columns["LegalName"].HeaderText = "Cliente";
                if (_dgvCancellableContracts.Columns.Contains("ContractStatus"))
                    _dgvCancellableContracts.Columns["ContractStatus"].HeaderText = "Estado";
                if (_dgvCancellableContracts.Columns.Contains("TotalAmount"))
                {
                    _dgvCancellableContracts.Columns["TotalAmount"].HeaderText = "Total";
                    _dgvCancellableContracts.Columns["TotalAmount"].DefaultCellStyle.Format = "C2";
                }
                if (_dgvCancellableContracts.Columns.Contains("TotalUnitsRented"))
                    _dgvCancellableContracts.Columns["TotalUnitsRented"].HeaderText = "Máquinas";

                string[] hiddenCols = { "CustomerId", "CustomerCode", "TaxId", "BranchId", "BranchName", "EmployeeId", "EmployeeFullName", "PaymentMethodId", "MethodName", "ContractDate", "ScheduledStartDate", "ScheduledEndDate", "ActualClosedDate", "DeliveryAddress", "DeliveryDistanceKm", "TransportFee", "DepositAmount", "SubtotalAmount", "DiscountAmount", "TaxAmount", "AdditionalChargesAmount", "TotalExtraSurcharges" };
                foreach (var col in hiddenCols)
                {
                    if (_dgvCancellableContracts.Columns.Contains(col))
                        _dgvCancellableContracts.Columns[col].Visible = false;
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Contratos Cancelables");
            }
        }

        private void OnCancellableContractSelectionChanged(object? sender, EventArgs e)
        {
            if (_dgvCancellableContracts.CurrentRow != null && _dgvCancellableContracts.CurrentRow.DataBoundItem is DataRowView rowView)
            {
                int contractId = Convert.ToInt32(rowView["ContractId"]);
                string folio = rowView["ContractFolio"]?.ToString() ?? string.Empty;
                string customer = rowView["LegalName"]?.ToString() ?? string.Empty;
                string status = rowView["ContractStatus"]?.ToString() ?? string.Empty;
                decimal total = Convert.ToDecimal(rowView["TotalAmount"]);
                int units = Convert.ToInt32(rowView["TotalUnitsRented"]);

                _txtSelectedContractInfo.Text =
                    $"Contrato Seleccionado: #{contractId} ({folio})\r\n" +
                    $"Cliente: {customer}\r\n" +
                    $"Estado Actual: {status} | Unidades en Renta: {units}\r\n" +
                    $"Importe Contratado: {MetricUnitFormatter.FormatCurrency(total)}";

                _btnExecuteCancellation.Enabled = PermissionGuardService.CanCancelContracts();
            }
            else
            {
                _txtSelectedContractInfo.Text = "Seleccione un contrato de la grilla para visualizar su resumen.";
                _btnExecuteCancellation.Enabled = false;
            }
        }

        private void OnExecuteCancellationClicked(object? sender, EventArgs e)
        {
            try
            {
                if (!PermissionGuardService.CanCancelContracts())
                {
                    ErrorHandler.ShowWarning("El rol actual del usuario no cuenta con privilegios para cancelar contratos de renta.");
                    return;
                }

                if (_dgvCancellableContracts.CurrentRow == null || _dgvCancellableContracts.CurrentRow.DataBoundItem is not DataRowView rowView)
                {
                    ErrorHandler.ShowWarning("Debe seleccionar un contrato de la lista para cancelar.");
                    return;
                }

                if (string.IsNullOrWhiteSpace(_txtCancellationReason.Text))
                {
                    ErrorHandler.ShowWarning("Debe ingresar obligatoriamente una justificación para la cancelación.");
                    return;
                }

                int contractId = Convert.ToInt32(rowView["ContractId"]);
                string folio = rowView["ContractFolio"]?.ToString() ?? string.Empty;

                if (!ErrorHandler.ConfirmAction(
                    $"¿Está seguro de que desea CANCELAR de forma definitiva el contrato {folio} (#{contractId})?\n\n" +
                    "Todas las unidades de maquinaria asociadas serán liberadas a estado AVAILABLE.",
                    "Confirmación de Cancelación Transaccional"))
                {
                    return;
                }

                int employeeId = SessionContext.CurrentEmployeeId > 0 ? SessionContext.CurrentEmployeeId : 1;
                _transactionService.CancelContract(contractId, employeeId, _txtCancellationReason.Text.Trim());

                ErrorHandler.ShowInfo(
                    $"El contrato {folio} ha sido cancelado exitosamente.\n" +
                    "Las unidades de maquinaria asociadas quedaron liberadas y el evento fue registrado en la bitácora de auditoría.",
                    "Cancelación Ejecutada");

                LoadCancellableContracts();
                LoadAuditHistory();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Cancelación de Contrato");
            }
        }

        #endregion

        #region TAB 2: Ajuste de Tarifas (±25%) y Baja Técnica Definitiva

        private void BuildAdjustmentsTab()
        {
            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 580,
                Padding = new Padding(0)
            };

            // Panel Izquierdo: Formulario de Acción (RATE_ADJUST o DECOMMISSION)
            var pnlFormWrap = new Panel { Dock = DockStyle.Fill };

            var grpAction = new GroupBox
            {
                Text = "Parámetros de Ajuste de Tarifa o Baja Técnica",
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
            tlpInputs.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160f));
            tlpInputs.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            for (int r = 0; r < 8; r++)
                tlpInputs.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));

            // Fila 0: Tipo de Acción
            tlpInputs.Controls.Add(new Label { Text = "Acción a Ejecutar:", Anchor = AnchorStyles.Left, AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold) }, 0, 0);
            var pnlRadio = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
            _rdoRateAdjust = new RadioButton { Text = "Ajuste de Tarifas (±25%)", Checked = true, AutoSize = true, Margin = new Padding(0, 8, 15, 0) };
            _rdoDecommission = new RadioButton { Text = "Baja Técnica Definitiva", AutoSize = true, Margin = new Padding(0, 8, 0, 0) };
            _rdoRateAdjust.CheckedChanged += OnActionTypeChanged;
            _rdoDecommission.CheckedChanged += OnActionTypeChanged;
            pnlRadio.Controls.Add(_rdoRateAdjust);
            pnlRadio.Controls.Add(_rdoDecommission);
            tlpInputs.Controls.Add(pnlRadio, 1, 0);

            // Fila 1: Modelo de Maquinaria
            tlpInputs.Controls.Add(new Label { Text = "Modelo de Maquinaria:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 1);
            _cboModel = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
            _cboModel.SelectedIndexChanged += OnModelChanged;
            tlpInputs.Controls.Add(_cboModel, 1, 1);

            // Fila 2: Tarifas Actuales y Rango Permitido
            tlpInputs.Controls.Add(new Label { Text = "Tarifa Actual / Rango:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 2);
            var pnlRatesInfo = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            pnlRatesInfo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            pnlRatesInfo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            _lblCurrentRates = new Label { Text = "Diaria: $0.00 | Horaria: $0.00", AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = GridViewStyler.CorporatePrimaryBlue, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            _lblAllowedRateRange = new Label { Text = "Rango permitido (±25%): $0 - $0", AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = GridViewStyler.CorporateDarkNavy, Font = new Font("Segoe UI", 8.25f, FontStyle.Italic) };
            pnlRatesInfo.Controls.Add(_lblCurrentRates, 0, 0);
            pnlRatesInfo.Controls.Add(_lblAllowedRateRange, 1, 0);
            tlpInputs.Controls.Add(pnlRatesInfo, 1, 2);

            // Fila 3: Nueva Tarifa Diaria y Nueva Tarifa Horaria
            tlpInputs.Controls.Add(new Label { Text = "Nueva Diaria / Horaria ($):", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 3);
            var pnlNewRates = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            pnlNewRates.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            pnlNewRates.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            _nudNewDailyRate = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 1m, Maximum = 1000000m, DecimalPlaces = 2 };
            _nudNewHourlyRate = new NumericUpDown { Dock = DockStyle.Fill, Minimum = 1m, Maximum = 100000m, DecimalPlaces = 2 };
            pnlNewRates.Controls.Add(_nudNewDailyRate, 0, 0);
            pnlNewRates.Controls.Add(_nudNewHourlyRate, 1, 0);
            tlpInputs.Controls.Add(pnlNewRates, 1, 3);

            // Fila 4: Selector de Unidad Físca (para Baja Técnica)
            tlpInputs.Controls.Add(new Label { Text = "Unidad para Baja Técnica:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 4);
            _cboUnit = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Enabled = false };
            tlpInputs.Controls.Add(_cboUnit, 1, 4);

            // Fila 5: Justificación Técnica / Dictamen de Ajuste
            tlpInputs.Controls.Add(new Label { Text = "Dictamen / Justificación:", Anchor = AnchorStyles.Left, AutoSize = true }, 0, 5);
            _txtJustificationReason = new TextBox
            {
                Dock = DockStyle.Fill,
                MaxLength = 250,
                Text = "Ajuste inflacionario trimestral autorizado por gerencia técnica"
            };
            tlpInputs.Controls.Add(_txtJustificationReason, 1, 5);

            // Fila 6: Botón de Aplicación
            var pnlApplyBtn = new Panel { Dock = DockStyle.Fill };
            _btnApplyAdjustment = GridViewStyler.CreateActionButton("Aplicar Ajuste / Baja Técnica con Auditoría", GridViewStyler.CorporateSuccessGreen, 340, 34);
            _btnApplyAdjustment.Click += OnApplyAdjustmentClicked;
            pnlApplyBtn.Controls.Add(_btnApplyAdjustment);
            tlpInputs.Controls.Add(pnlApplyBtn, 1, 6);

            grpAction.Controls.Add(tlpInputs);
            pnlFormWrap.Controls.Add(grpAction);

            // Panel Derecho: Grilla de Bitácora de Auditoría en Tiempo Real
            var pnlRight = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8, 0, 0, 0) };

            var grpAudit = new GroupBox
            {
                Text = "Bitácora Inmutable de Ajustes y Bajas Recientes (dbo.AuditLogs)",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                Padding = new Padding(10)
            };

            _dgvAuditHistory = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvAuditHistory, readOnly: true);

            grpAudit.Controls.Add(_dgvAuditHistory);
            pnlRight.Controls.Add(grpAudit);

            split.Panel1.Controls.Add(pnlFormWrap);
            split.Panel2.Controls.Add(pnlRight);
            _tabAdjustments.Controls.Add(split);
        }

        private void OnActionTypeChanged(object? sender, EventArgs e)
        {
            bool isRateAdjust = _rdoRateAdjust.Checked;

            _cboModel.Enabled = isRateAdjust;
            _nudNewDailyRate.Enabled = isRateAdjust;
            _nudNewHourlyRate.Enabled = isRateAdjust;

            _cboUnit.Enabled = !isRateAdjust;

            if (isRateAdjust)
            {
                _btnApplyAdjustment.Text = "Aplicar Ajuste de Tarifa (usp_MachineryRateOrDecommissionAdjust)";
                _txtJustificationReason.Text = "Ajuste inflacionario trimestral de tarifa autorizado por supervisión";
            }
            else
            {
                _btnApplyAdjustment.Text = "Ejecutar Baja Técnica Definitiva (DECOMMISSIONED)";
                _txtJustificationReason.Text = "Baja técnica por siniestro irreparable o fin de vida útil operativa";
            }
        }

        private void LoadModelsAndUnits()
        {
            try
            {
                // Modelos
                var dtModels = _machineryRepo.GetMachineryModels(onlyActive: true);
                _cboModel.DisplayMember = "ModelName";
                _cboModel.ValueMember = "ModelId";
                _cboModel.DataSource = dtModels;

                // Unidades para baja
                var dtUnits = _machineryRepo.SearchMachineryUnits();
                _cboUnit.DisplayMember = "UnitInternalCode";
                _cboUnit.ValueMember = "UnitId";
                _cboUnit.DataSource = dtUnits;
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Modelos y Unidades");
            }
        }

        private void OnModelChanged(object? sender, EventArgs e)
        {
            if (_cboModel.SelectedItem is DataRowView rowView)
            {
                try
                {
                    _currentDailyRate = Convert.ToDecimal(rowView["DailyRentalRate"]);
                    _currentHourlyRate = Convert.ToDecimal(rowView["HourlyRentalRate"]);

                    _lblCurrentRates.Text = $"Diaria: {MetricUnitFormatter.FormatCurrency(_currentDailyRate)} | Horaria: {MetricUnitFormatter.FormatCurrency(_currentHourlyRate)}";

                    decimal minDaily = Math.Round(_currentDailyRate * 0.75m, 2);
                    decimal maxDaily = Math.Round(_currentDailyRate * 1.25m, 2);
                    _lblAllowedRateRange.Text = $"Rango permitido (±25%): {MetricUnitFormatter.FormatCurrency(minDaily)} a {MetricUnitFormatter.FormatCurrency(maxDaily)}";

                    _nudNewDailyRate.Value = _currentDailyRate;
                    _nudNewHourlyRate.Value = _currentHourlyRate;
                }
                catch
                {
                    _lblCurrentRates.Text = "Diaria: $0.00 | Horaria: $0.00";
                    _lblAllowedRateRange.Text = "Rango: N/A";
                }
            }
        }

        private void OnApplyAdjustmentClicked(object? sender, EventArgs e)
        {
            try
            {
                if (!PermissionGuardService.CanApproveAdjustments())
                {
                    ErrorHandler.ShowWarning("El usuario actual no cuenta con privilegios administrativos o de supervisión para realizar ajustes o bajas técnicas.");
                    return;
                }

                if (string.IsNullOrWhiteSpace(_txtJustificationReason.Text))
                {
                    ErrorHandler.ShowWarning("Debe ingresar obligatoriamente una justificación o dictamen técnico.");
                    return;
                }

                int employeeId = SessionContext.CurrentEmployeeId > 0 ? SessionContext.CurrentEmployeeId : 1;
                string actionType = _rdoRateAdjust.Checked ? "RATE_ADJUST" : "DECOMMISSION";

                if (_rdoRateAdjust.Checked)
                {
                    if (_cboModel.SelectedValue == null)
                    {
                        ErrorHandler.ShowWarning("Debe seleccionar un modelo de maquinaria.");
                        return;
                    }

                    int modelId = Convert.ToInt32(_cboModel.SelectedValue);
                    decimal newDaily = _nudNewDailyRate.Value;
                    decimal newHourly = _nudNewHourlyRate.Value;

                    // Validación del 25% antes de enviar
                    if (!ValidationHelper.IsValidRateAdjustment(_currentDailyRate, newDaily))
                    {
                        decimal deltaPct = Math.Abs((newDaily - _currentDailyRate) / _currentDailyRate) * 100m;
                        ErrorHandler.ShowWarning($"El nuevo valor diario representa una variación de {deltaPct:N1}%, excediendo el límite del ±25.00% estipulado en la regla RN-12.");
                        return;
                    }

                    if (!ErrorHandler.ConfirmAction(
                        $"¿Confirma actualizar las tarifas del modelo con tarifa diaria {MetricUnitFormatter.FormatCurrency(newDaily)} y horaria {MetricUnitFormatter.FormatCurrency(newHourly)}?",
                        "Confirmar Ajuste Arancelario"))
                    {
                        return;
                    }

                    _machineryRepo.AdjustRateOrDecommission(
                        employeeId: employeeId,
                        actionType: actionType,
                        modelId: modelId,
                        newDailyRate: newDaily,
                        newHourlyRate: newHourly,
                        unitId: null,
                        justificationReason: _txtJustificationReason.Text.Trim());

                    ErrorHandler.ShowInfo(
                        $"Tarifas del modelo actualizadas correctamente.\nEl cambio fue registrado de manera inmutable en AuditLogs.",
                        "Ajuste de Tarifa Aplicado");

                    LoadModelsAndUnits();
                }
                else
                {
                    // DECOMMISSION
                    if (_cboUnit.SelectedValue == null)
                    {
                        ErrorHandler.ShowWarning("Debe seleccionar la unidad de maquinaria a dar de baja definitiva.");
                        return;
                    }

                    int unitId = Convert.ToInt32(_cboUnit.SelectedValue);

                    if (!ErrorHandler.ConfirmAction(
                        $"¿Confirma dar de BAJA TÉCNICA DEFINITIVA a la unidad #{unitId}?\n" +
                        "La máquina pasará a estado DECOMMISSIONED, se inactivará y no podrá volver a rentarse.",
                        "Confirmar Baja Técnica Definitiva"))
                    {
                        return;
                    }

                    _machineryRepo.AdjustRateOrDecommission(
                        employeeId: employeeId,
                        actionType: actionType,
                        modelId: null,
                        newDailyRate: null,
                        newHourlyRate: null,
                        unitId: unitId,
                        justificationReason: _txtJustificationReason.Text.Trim());

                    ErrorHandler.ShowInfo(
                        $"Unidad #{unitId} dada de baja técnica satisfactoriamente (DECOMMISSIONED).\nEvento asentado en AuditLogs y UnitStatusHistory.",
                        "Baja Técnica Concluida");

                    LoadModelsAndUnits();
                }

                LoadAuditHistory();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Ajuste o Baja Técnica");
            }
        }

        private void LoadAuditHistory()
        {
            try
            {
                // Consultar últimos eventos de ajuste y cancelación en AuditLogs
                const string sql = @"
                    SELECT TOP 50
                        AuditLogId,
                        EventDateTime,
                        SqlLoginName,
                        OperationType,
                        TargetTable,
                        AffectedRecordId,
                        OldValues,
                        NewValues
                    FROM dbo.AuditLogs
                    WHERE OperationType IN ('ADJUSTMENT', 'CANCELLATION', 'UPDATE')
                    ORDER BY AuditLogId DESC;";

                var dt = DatabaseConnectionFactory.ExecuteDataTable(sql, CommandType.Text);
                _dgvAuditHistory.DataSource = dt;

                if (_dgvAuditHistory.Columns.Contains("AuditLogId"))
                    _dgvAuditHistory.Columns["AuditLogId"].HeaderText = "ID";
                if (_dgvAuditHistory.Columns.Contains("EventDateTime"))
                    _dgvAuditHistory.Columns["EventDateTime"].HeaderText = "Fecha / Hora";
                if (_dgvAuditHistory.Columns.Contains("OperationType"))
                    _dgvAuditHistory.Columns["OperationType"].HeaderText = "Operación";
                if (_dgvAuditHistory.Columns.Contains("TargetTable"))
                    _dgvAuditHistory.Columns["TargetTable"].HeaderText = "Tabla Afectada";
                if (_dgvAuditHistory.Columns.Contains("AffectedRecordId"))
                    _dgvAuditHistory.Columns["AffectedRecordId"].HeaderText = "ID Registro";
                if (_dgvAuditHistory.Columns.Contains("NewValues"))
                    _dgvAuditHistory.Columns["NewValues"].HeaderText = "Valores / Dictamen";

                if (_dgvAuditHistory.Columns.Contains("SqlLoginName"))
                    _dgvAuditHistory.Columns["SqlLoginName"].Visible = false;
                if (_dgvAuditHistory.Columns.Contains("OldValues"))
                    _dgvAuditHistory.Columns["OldValues"].Visible = false;
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Bitácora de Auditoría");
            }
        }

        #endregion

        private void ApplySecurityPermissions()
        {
            bool canCancel = PermissionGuardService.CanCancelContracts();
            bool canAdjust = PermissionGuardService.CanApproveAdjustments();

            _btnExecuteCancellation.Enabled = canCancel;
            _btnApplyAdjustment.Enabled = canAdjust;
        }
    }
}
