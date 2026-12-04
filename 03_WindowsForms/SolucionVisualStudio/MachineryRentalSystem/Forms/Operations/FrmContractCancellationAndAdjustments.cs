using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MachineryRentalSystem.Data;
using MachineryRentalSystem.Data.Repositories;
using MachineryRentalSystem.Services;
using MachineryRentalSystem.Utils.Helpers;

namespace MachineryRentalSystem.Forms.Operations
{
    /// <summary>
    /// Módulo de supervisión para cancelación de contratos con liberación automática de flota,
    /// ajuste controlado de tarifas (±25%) con previsualización en vivo y bajas técnicas definitivas.
    /// </summary>
    public sealed class FrmContractCancellationAndAdjustments : Form
    {
        private readonly RentalContractRepository _contractRepo;
        private readonly MachineryRepository _machineryRepo;
        private readonly RentalTransactionService _transactionService;
        private readonly ToolTip _toolTip = new();

        private TabControl _tabControl = null!;
        private TabPage _tabCancellation = null!;
        private TabPage _tabAdjustments = null!;

        // Tab 1: Cancelación de contratos
        private TextBox _txtSearchContracts = null!;
        private Button _btnRefreshContracts = null!;
        private DataGridView _dgvCancellableContracts = null!;
        private Label _lblCancellableCount = null!;
        private TextBox _txtSelectedContractInfo = null!;
        private TextBox _txtCancellationReason = null!;
        private Button _btnExecuteCancellation = null!;

        // Tab 2: Ajuste de tarifas (±25%) y baja técnica
        private RadioButton _rdoRateAdjust = null!;
        private RadioButton _rdoDecommission = null!;
        private Panel _pnlRateControls = null!;
        private Panel _pnlDecommissionControls = null!;
        private ComboBox _cboModel = null!;
        private Label _lblCurrentRates = null!;
        private Label _lblAllowedRateRange = null!;
        private NumericUpDown _nudNewDailyRate = null!;
        private NumericUpDown _nudNewHourlyRate = null!;
        private Panel _deltaBanner = null!;
        private Label _lblDeltaStatus = null!;
        private ComboBox _cboUnit = null!;
        private TextBox _txtJustificationReason = null!;
        private Button _btnApplyAdjustment = null!;
        private DataGridView _dgvAuditHistory = null!;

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
            UITheme.ConfigureModuleForm(
                this,
                "Cancelaciones, Ajustes de Tarifa y Bajas Técnicas",
                new Size(1280, 820),
                new Size(1060, 700));

            var headerPanel = UITheme.CreateModuleHeader(
                "Cancelaciones, Ajustes de Tarifa y Bajas Técnicas",
                "Operaciones de supervisión con registro automático en bitácora de auditoría y control de variación arancelaria (±25%).",
                badgeText: "Supervisión y Control",
                badgeBackColor: UITheme.WarningTint,
                badgeForeColor: UITheme.Warning);

            var readOnlyBanner = UITheme.CreateReadOnlyNoticeBanner();

            var bodyWrap = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16, 10, 16, 14),
                BackColor = UITheme.CanvasBg
            };

            _tabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                Padding = new Point(16, 8),
                Font = UITheme.FontCardTitle
            };

            _tabCancellation = new TabPage
            {
                Text = "Cancelación de Contratos",
                BackColor = UITheme.CanvasBg,
                Padding = new Padding(8)
            };

            _tabAdjustments = new TabPage
            {
                Text = "Ajuste de Tarifas (±25%) y Baja Técnica",
                BackColor = UITheme.CanvasBg,
                Padding = new Padding(8)
            };

            BuildCancellationTab();
            BuildAdjustmentsTab();

            _tabControl.TabPages.Add(_tabCancellation);
            _tabControl.TabPages.Add(_tabAdjustments);

            bodyWrap.Controls.Add(_tabControl);

            Controls.Add(bodyWrap);
            if (readOnlyBanner != null) Controls.Add(readOnlyBanner);
            Controls.Add(headerPanel);
        }

        private void BuildCancellationTab()
        {
            var split = UITheme.CreateSplitContainer(
                Orientation.Vertical,
                initialDistance: 740,
                fixedPanel: FixedPanel.Panel2,
                fixedPanel2Size: 430);

            var leftCard = UITheme.CreateCard(
                "Contratos Cancelables (Activos o en Borrador)",
                out var leftBody,
                subtitle: "Selecciona el contrato que deseas cancelar para revisar su resumen a la derecha.",
                bodyPadding: new Padding(12, 8, 12, 0));

            var pnlFilterBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 42,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 2, 0, 4)
            };

            _txtSearchContracts = UITheme.CreateSearchBox("Buscar por folio o cliente...", 250);
            _txtSearchContracts.TextChanged += (_, _) => LoadCancellableContracts();

            _btnRefreshContracts = UITheme.CreatePrimaryButton("Actualizar", 96, 30);
            _btnRefreshContracts.Margin = new Padding(0, 2, 0, 0);
            _btnRefreshContracts.Click += (_, _) => LoadCancellableContracts();

            pnlFilterBar.Controls.AddRange(new Control[] { _txtSearchContracts, _btnRefreshContracts });

            _dgvCancellableContracts = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvCancellableContracts, readOnly: true);
            _dgvCancellableContracts.SelectionChanged += OnCancellableContractSelectionChanged;

            var footer = UITheme.CreateGridFooter(out _lblCancellableCount);

            leftBody.Controls.Add(_dgvCancellableContracts);
            leftBody.Controls.Add(footer);
            leftBody.Controls.Add(pnlFilterBar);
            split.Panel1.Controls.Add(leftCard);

            // Panel derecho
            var rightCard = UITheme.CreateCard(
                "Confirmación de Cancelación",
                out var rightBody,
                subtitle: "Todas las máquinas asignadas volverán automáticamente a Disponible en Patio.",
                accentColor: UITheme.Danger,
                bodyPadding: new Padding(14, 12, 14, 14));

            var tlpAction = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                BackColor = Color.Transparent
            };
            tlpAction.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            tlpAction.RowStyles.Add(new RowStyle(SizeType.Absolute, 108f));
            tlpAction.RowStyles.Add(new RowStyle(SizeType.Absolute, 26f));
            tlpAction.RowStyles.Add(new RowStyle(SizeType.Absolute, 96f));
            tlpAction.RowStyles.Add(new RowStyle(SizeType.Absolute, 48f));
            tlpAction.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _txtSelectedContractInfo = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                BackColor = UITheme.SubtleBg,
                ForeColor = UITheme.TextPrimary,
                Font = UITheme.FontBody,
                Text = "Selecciona un contrato de la lista para ver su resumen."
            };

            var lblReason = UITheme.CreateFieldLabel("Motivo de cancelación (obligatorio para auditoría)", required: true);
            lblReason.Dock = DockStyle.Bottom;

            _txtCancellationReason = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                MaxLength = 250,
                ScrollBars = ScrollBars.Vertical,
                PlaceholderText = "Ej. Cancelación solicitada por el cliente previo a despacho de equipos..."
            };

            _btnExecuteCancellation = UITheme.CreateDangerButton("Cancelar Contrato y Liberar Equipos", 300, 38);
            _btnExecuteCancellation.Dock = DockStyle.Fill;
            _btnExecuteCancellation.Margin = new Padding(0, 6, 0, 4);
            _btnExecuteCancellation.Click += OnExecuteCancellationClicked;

            var policyBanner = UITheme.CreateBanner(
                "Reglas automáticas:\n• Los equipos asociados regresan a estado Disponible en Patio.\n• El motivo queda registrado en la bitácora inmutable de auditoría.\n• No se pueden cancelar contratos que ya tengan devoluciones registradas.",
                BannerKind.Neutral,
                out var lblPolicy,
                height: 110);
            lblPolicy.Font = UITheme.FontSmall;
            policyBanner.Dock = DockStyle.Top;
            policyBanner.Margin = new Padding(0, 10, 0, 0);

            tlpAction.Controls.Add(_txtSelectedContractInfo, 0, 0);
            tlpAction.Controls.Add(lblReason, 0, 1);
            tlpAction.Controls.Add(_txtCancellationReason, 0, 2);
            tlpAction.Controls.Add(_btnExecuteCancellation, 0, 3);
            tlpAction.Controls.Add(policyBanner, 0, 4);

            rightBody.Controls.Add(tlpAction);
            split.Panel2.Controls.Add(rightCard);
            _tabCancellation.Controls.Add(split);
        }

        private void BuildAdjustmentsTab()
        {
            var split = UITheme.CreateSplitContainer(
                Orientation.Vertical,
                initialDistance: 560,
                panel1Ratio: 0.47);

            var leftCard = UITheme.CreateCard(
                "Ajuste Tarifario o Baja Técnica",
                out var leftBody,
                subtitle: "Elige el tipo de operación. Todo cambio requiere dictamen y queda auditado.",
                accentColor: UITheme.WarningAccent,
                bodyPadding: new Padding(14, 12, 14, 14));

            var leftScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = UITheme.CardBg };

            // Selector de modo
            var modeBox = new Panel
            {
                Dock = DockStyle.Top,
                Height = 46,
                BackColor = UITheme.SubtleBg,
                Padding = new Padding(12, 8, 12, 8),
                Margin = new Padding(0, 0, 0, 10)
            };
            var modeFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
            _rdoRateAdjust = new RadioButton { Text = "Ajuste de tarifas (±25%)", Checked = true, AutoSize = true, Font = UITheme.FontBodyBold, ForeColor = UITheme.Primary, Margin = new Padding(0, 4, 24, 0) };
            _rdoDecommission = new RadioButton { Text = "Baja técnica definitiva de unidad", AutoSize = true, Font = UITheme.FontBodyBold, ForeColor = UITheme.Danger, Margin = new Padding(0, 4, 0, 0) };
            _rdoRateAdjust.CheckedChanged += OnActionTypeChanged;
            _rdoDecommission.CheckedChanged += OnActionTypeChanged;
            modeFlow.Controls.Add(_rdoRateAdjust);
            modeFlow.Controls.Add(_rdoDecommission);
            modeBox.Controls.Add(modeFlow);

            // Panel 1: Controles de Ajuste de Tarifas
            _pnlRateControls = new Panel
            {
                Dock = DockStyle.Top,
                Height = 258,
                Padding = new Padding(0, 6, 0, 6)
            };

            var tlpRates = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 5,
                BackColor = Color.Transparent
            };
            tlpRates.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            tlpRates.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            tlpRates.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f)); // Modelo
            tlpRates.RowStyles.Add(new RowStyle(SizeType.Absolute, 42f)); // Tarifas actuales y rango
            tlpRates.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f)); // Atajos rápidos -10/-5/+5/+10%
            tlpRates.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f)); // Nueva diaria | Nueva horaria
            tlpRates.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f)); // Banner validación delta

            _cboModel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboModel.SelectedIndexChanged += OnModelChanged;
            var modelField = UITheme.CreateStackedField("Modelo a ajustar", _cboModel, required: true);
            tlpRates.Controls.Add(modelField, 0, 0);
            tlpRates.SetColumnSpan(modelField, 2);

            var currentInfoWrap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(4, 2, 4, 2) };
            _lblCurrentRates = new Label { Text = "Tarifa actual: —", Dock = DockStyle.Top, Height = 19, Font = UITheme.FontLabel, ForeColor = UITheme.TextPrimary };
            _lblAllowedRateRange = new Label { Text = "Rango autorizado (±25%): —", Dock = DockStyle.Top, Height = 18, Font = UITheme.FontSmall, ForeColor = UITheme.TextSecondary };
            currentInfoWrap.Controls.Add(_lblAllowedRateRange);
            currentInfoWrap.Controls.Add(_lblCurrentRates);
            tlpRates.Controls.Add(currentInfoWrap, 0, 1);
            tlpRates.SetColumnSpan(currentInfoWrap, 2);

            var presetFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Padding = new Padding(2, 2, 0, 0) };
            presetFlow.Controls.Add(new Label { Text = "Ajuste rápido:", AutoSize = true, Font = UITheme.FontSmall, ForeColor = UITheme.TextMuted, Margin = new Padding(2, 6, 6, 0) });
            foreach (decimal pct in new[] { -10m, -5m, 5m, 10m })
            {
                decimal capturedPct = pct;
                string label = pct > 0 ? $"+{pct:0}%" : $"{pct:0}%";
                var btnPreset = UITheme.CreateSecondaryButton(label, 58, 26, _toolTip, $"Aplicar variación de {label} sobre las tarifas actuales");
                btnPreset.Margin = new Padding(2, 1, 4, 0);
                btnPreset.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
                btnPreset.Click += (_, _) => ApplyRatePreset(capturedPct);
                presetFlow.Controls.Add(btnPreset);
            }
            tlpRates.Controls.Add(presetFlow, 0, 2);
            tlpRates.SetColumnSpan(presetFlow, 2);

            _nudNewDailyRate = new NumericUpDown { Minimum = 1m, Maximum = 1000000m, DecimalPlaces = 2, Increment = 100m, ThousandsSeparator = true };
            _nudNewHourlyRate = new NumericUpDown { Minimum = 1m, Maximum = 100000m, DecimalPlaces = 2, Increment = 25m, ThousandsSeparator = true };
            _nudNewDailyRate.ValueChanged += (_, _) => UpdateRateDeltaFeedback();
            _nudNewHourlyRate.ValueChanged += (_, _) => UpdateRateDeltaFeedback();

            tlpRates.Controls.Add(UITheme.CreateStackedField("Nueva tarifa diaria ($ MXN)", _nudNewDailyRate, required: true), 0, 3);
            tlpRates.Controls.Add(UITheme.CreateStackedField("Nueva tarifa horaria ($ MXN)", _nudNewHourlyRate, required: true), 1, 3);

            _deltaBanner = UITheme.CreateBanner("Sin variación respecto a la tarifa vigente.", BannerKind.Neutral, out _lblDeltaStatus, height: 34);
            _deltaBanner.Dock = DockStyle.Fill;
            _deltaBanner.Margin = new Padding(4, 2, 4, 2);
            tlpRates.Controls.Add(_deltaBanner, 0, 4);
            tlpRates.SetColumnSpan(_deltaBanner, 2);

            _pnlRateControls.Controls.Add(tlpRates);

            // Panel 2: Controles de Baja Técnica
            _pnlDecommissionControls = new Panel
            {
                Dock = DockStyle.Top,
                Height = 128,
                Visible = false,
                Padding = new Padding(0, 6, 0, 6)
            };
            _cboUnit = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            var unitField = UITheme.CreateStackedField("Unidad física a dar de baja definitiva", _cboUnit, required: true);
            unitField.Dock = DockStyle.Top;

            var decommWarn = UITheme.CreateBanner(
                "Atención: La unidad pasará a estado Baja Técnica, quedará inactiva y no podrá volver a rentarse.",
                BannerKind.Danger,
                out _,
                height: 46);
            decommWarn.Dock = DockStyle.Top;
            decommWarn.Margin = new Padding(4, 8, 4, 0);

            _pnlDecommissionControls.Controls.Add(decommWarn);
            _pnlDecommissionControls.Controls.Add(unitField);

            // Justificación y botón común
            var reasonWrap = new Panel { Dock = DockStyle.Top, Height = 108, Padding = new Padding(4, 6, 4, 6) };
            var lblJust = UITheme.CreateFieldLabel("Dictamen / justificación obligatoria", required: true);
            lblJust.Dock = DockStyle.Top;
            _txtJustificationReason = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                MaxLength = 250,
                ScrollBars = ScrollBars.Vertical,
                PlaceholderText = "Ej. Ajuste trimestral autorizado por gerencia o dictamen de fin de vida útil..."
            };
            reasonWrap.Controls.Add(_txtJustificationReason);
            reasonWrap.Controls.Add(lblJust);

            _btnApplyAdjustment = UITheme.CreateSuccessButton("Aplicar Ajuste de Tarifa", 260, 38);
            _btnApplyAdjustment.Click += OnApplyAdjustmentClicked;
            var applyWrap = UITheme.CreateActionGrid(1, _btnApplyAdjustment);

            leftScroll.Controls.Add(applyWrap);
            leftScroll.Controls.Add(reasonWrap);
            leftScroll.Controls.Add(_pnlDecommissionControls);
            leftScroll.Controls.Add(_pnlRateControls);
            leftScroll.Controls.Add(modeBox);
            leftBody.Controls.Add(leftScroll);

            // Panel derecho: Bitácora reciente
            var rightCard = UITheme.CreateCard(
                "Últimos Ajustes y Cancelaciones Registrados",
                out var rightBody,
                subtitle: "Historial inmutable de auditoría para trazabilidad de decisiones.",
                bodyPadding: new Padding(12, 8, 12, 10));

            _dgvAuditHistory = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvAuditHistory, readOnly: true);
            rightBody.Controls.Add(_dgvAuditHistory);

            split.Panel1.Controls.Add(leftCard);
            split.Panel2.Controls.Add(rightCard);
            _tabAdjustments.Controls.Add(split);
        }

        private void ApplyRatePreset(decimal pctDelta)
        {
            if (_currentDailyRate <= 0m) return;
            decimal factor = 1m + (pctDelta / 100m);
            _nudNewDailyRate.Value = Math.Clamp(Math.Round(_currentDailyRate * factor, 2), _nudNewDailyRate.Minimum, _nudNewDailyRate.Maximum);
            if (_currentHourlyRate > 0m)
                _nudNewHourlyRate.Value = Math.Clamp(Math.Round(_currentHourlyRate * factor, 2), _nudNewHourlyRate.Minimum, _nudNewHourlyRate.Maximum);
            UpdateRateDeltaFeedback();
        }

        private void UpdateRateDeltaFeedback()
        {
            if (_deltaBanner == null || _currentDailyRate <= 0m) return;

            decimal deltaPct = ((_nudNewDailyRate.Value - _currentDailyRate) / _currentDailyRate) * 100m;
            bool isValid = Math.Abs(deltaPct) <= 25.00m;
            string sign = deltaPct > 0m ? "+" : string.Empty;

            if (Math.Abs(deltaPct) < 0.01m)
            {
                UITheme.UpdateBanner(
                    _deltaBanner,
                    _lblDeltaStatus,
                    "Sin cambios en tarifa diaria respecto al valor vigente.",
                    BannerKind.Neutral);
            }
            else if (isValid)
            {
                UITheme.UpdateBanner(
                    _deltaBanner,
                    _lblDeltaStatus,
                    $"[Válido] Variación: {sign}{deltaPct:N1}% — Dentro del margen autorizado (±25%).",
                    BannerKind.Success);
            }
            else
            {
                UITheme.UpdateBanner(
                    _deltaBanner,
                    _lblDeltaStatus,
                    $"[Fuera de rango] Variación: {sign}{deltaPct:N1}% — Excede el límite permitido de ±25%.",
                    BannerKind.Danger);
            }
        }

        private void OnActionTypeChanged(object? sender, EventArgs e)
        {
            bool isRateAdjust = _rdoRateAdjust.Checked;
            _pnlRateControls.Visible = isRateAdjust;
            _pnlDecommissionControls.Visible = !isRateAdjust;

            if (isRateAdjust)
            {
                _btnApplyAdjustment.Text = "Aplicar Ajuste de Tarifa";
                _btnApplyAdjustment.BackColor = UITheme.Primary;
                _btnApplyAdjustment.ForeColor = Color.White;
                _btnApplyAdjustment.FlatAppearance.BorderColor = UITheme.PrimaryHover;
                _btnApplyAdjustment.FlatAppearance.MouseOverBackColor = UITheme.PrimaryHover;
            }
            else
            {
                _btnApplyAdjustment.Text = "Confirmar Baja Técnica Definitiva";
                _btnApplyAdjustment.BackColor = UITheme.DangerTint;
                _btnApplyAdjustment.ForeColor = UITheme.Danger;
                _btnApplyAdjustment.FlatAppearance.BorderColor = UITheme.Danger;
                _btnApplyAdjustment.FlatAppearance.MouseOverBackColor = UITheme.SecondaryHover;
            }
        }

        private void LoadCancellableContracts()
        {
            try
            {
                string? search = _txtSearchContracts.Text.Trim();
                int? branchId = SessionContext.CurrentBranchId > 0 ? SessionContext.CurrentBranchId : null;

                var dt = _contractRepo.GetContractsSummary(branchId, null, null, null, search);
                var view = dt.DefaultView;
                view.RowFilter = "ContractStatus IN ('Active', 'Draft')";
                var dtFiltered = view.ToTable();

                _dgvCancellableContracts.DataSource = dtFiltered;

                GridViewStyler.HideColumns(
                    _dgvCancellableContracts,
                    "CustomerId", "CustomerCode", "TaxId", "BranchId", "BranchName",
                    "EmployeeId", "EmployeeFullName", "PaymentMethodId", "MethodName",
                    "ContractDate", "ScheduledStartDate", "ScheduledEndDate", "ActualClosedDate",
                    "DeliveryAddress", "DeliveryDistanceKm", "TransportFee", "DepositAmount",
                    "SubtotalAmount", "DiscountAmount", "TaxAmount", "AdditionalChargesAmount", "TotalExtraSurcharges");

                GridViewStyler.FormatColumn(_dgvCancellableContracts, "ContractId", "ID", fillWeight: 38f);
                GridViewStyler.FormatColumn(_dgvCancellableContracts, "ContractFolio", "Folio", fillWeight: 105f);
                GridViewStyler.FormatColumn(_dgvCancellableContracts, "LegalName", "Cliente", fillWeight: 165f);
                GridViewStyler.FormatColumn(_dgvCancellableContracts, "ContractStatus", "Estado", fillWeight: 85f);
                GridViewStyler.FormatColumn(_dgvCancellableContracts, "TotalAmount", "Importe Total", "C2", alignRight: true, fillWeight: 100f);
                GridViewStyler.FormatColumn(_dgvCancellableContracts, "TotalUnitsRented", "Equipos", "N0", alignRight: true, fillWeight: 62f);

                UITheme.UpdateGridCount(_lblCancellableCount, dtFiltered.Rows.Count, "contrato cancelable", "contratos cancelables");
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Contratos Cancelables");
            }
        }

        private void OnCancellableContractSelectionChanged(object? sender, EventArgs e)
        {
            if (_dgvCancellableContracts.CurrentRow?.DataBoundItem is DataRowView rowView)
            {
                int contractId = Convert.ToInt32(rowView["ContractId"]);
                string folio = rowView["ContractFolio"]?.ToString() ?? string.Empty;
                string customer = rowView["LegalName"]?.ToString() ?? string.Empty;
                string status = rowView["ContractStatus"]?.ToString() ?? string.Empty;
                decimal total = Convert.ToDecimal(rowView["TotalAmount"]);
                int units = Convert.ToInt32(rowView["TotalUnitsRented"]);

                _txtSelectedContractInfo.Text =
                    $"Contrato: {folio} (#{contractId})\r\n" +
                    $"Cliente: {customer}\r\n" +
                    $"Estado actual: {UITheme.TranslateStatus(status)}  ·  Equipos en renta: {units}\r\n" +
                    $"Importe contratado: {MetricUnitFormatter.FormatCurrency(total)}";

                _btnExecuteCancellation.Enabled = PermissionGuardService.CanCancelContracts();
            }
            else
            {
                _txtSelectedContractInfo.Text = "Selecciona un contrato de la lista para ver su resumen.";
                _btnExecuteCancellation.Enabled = false;
            }
        }

        private void OnExecuteCancellationClicked(object? sender, EventArgs e)
        {
            try
            {
                if (!PermissionGuardService.CanCancelContracts())
                {
                    ErrorHandler.ShowWarning("Tu perfil actual no cuenta con permisos para cancelar contratos.");
                    return;
                }

                if (_dgvCancellableContracts.CurrentRow?.DataBoundItem is not DataRowView rowView)
                {
                    ErrorHandler.ShowWarning("Selecciona un contrato de la lista.");
                    return;
                }

                if (string.IsNullOrWhiteSpace(_txtCancellationReason.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa el motivo de la cancelación para el registro de auditoría.", "Motivo Obligatorio");
                    _txtCancellationReason.Focus();
                    return;
                }

                int contractId = Convert.ToInt32(rowView["ContractId"]);
                string folio = rowView["ContractFolio"]?.ToString() ?? string.Empty;

                if (!ErrorHandler.ConfirmAction(
                    $"¿Confirmas CANCELAR definitivamente el contrato {folio}?\n\nTodas las máquinas asociadas volverán a estado Disponible en Patio.",
                    "Confirmar Cancelación"))
                {
                    return;
                }

                int employeeId = SessionContext.CurrentEmployeeId > 0 ? SessionContext.CurrentEmployeeId : 1;
                _transactionService.CancelContract(contractId, employeeId, _txtCancellationReason.Text.Trim());

                ErrorHandler.ShowInfo(
                    $"Contrato {folio} cancelado correctamente.\nLos equipos fueron liberados y el movimiento quedó registrado en auditoría.",
                    "Cancelación Completada");

                _txtCancellationReason.Clear();
                LoadCancellableContracts();
                LoadAuditHistory();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Cancelación de Contrato");
            }
        }

        private void LoadModelsAndUnits()
        {
            try
            {
                var dtModels = _machineryRepo.GetMachineryModels(onlyActive: true);
                _cboModel.DisplayMember = "ModelName";
                _cboModel.ValueMember = "ModelId";
                _cboModel.DataSource = dtModels;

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

                    _lblCurrentRates.Text = $"Vigente → Diaria: {MetricUnitFormatter.FormatCurrency(_currentDailyRate)}  ·  Horaria: {MetricUnitFormatter.FormatCurrency(_currentHourlyRate)}";

                    decimal minDaily = Math.Round(_currentDailyRate * 0.75m, 2);
                    decimal maxDaily = Math.Round(_currentDailyRate * 1.25m, 2);
                    _lblAllowedRateRange.Text = $"Rango autorizado (±25%): {MetricUnitFormatter.FormatCurrency(minDaily)} a {MetricUnitFormatter.FormatCurrency(maxDaily)}";

                    _nudNewDailyRate.Value = Math.Clamp(_currentDailyRate, _nudNewDailyRate.Minimum, _nudNewDailyRate.Maximum);
                    _nudNewHourlyRate.Value = Math.Clamp(_currentHourlyRate, _nudNewHourlyRate.Minimum, _nudNewHourlyRate.Maximum);
                    UpdateRateDeltaFeedback();
                }
                catch
                {
                    _lblCurrentRates.Text = "Tarifa actual: —";
                    _lblAllowedRateRange.Text = "Rango autorizado: —";
                }
            }
        }

        private void OnApplyAdjustmentClicked(object? sender, EventArgs e)
        {
            try
            {
                if (!PermissionGuardService.CanApproveAdjustments())
                {
                    ErrorHandler.ShowWarning("Sólo Supervisores y Administradores pueden autorizar ajustes o bajas técnicas.");
                    return;
                }

                if (string.IsNullOrWhiteSpace(_txtJustificationReason.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa un dictamen o justificación técnica obligatoria.", "Justificación Obligatoria");
                    _txtJustificationReason.Focus();
                    return;
                }

                int employeeId = SessionContext.CurrentEmployeeId > 0 ? SessionContext.CurrentEmployeeId : 1;
                string actionType = _rdoRateAdjust.Checked ? "RATE_ADJUST" : "DECOMMISSION";

                if (_rdoRateAdjust.Checked)
                {
                    if (_cboModel.SelectedValue == null)
                    {
                        ErrorHandler.ShowWarning("Selecciona un modelo de maquinaria.");
                        return;
                    }

                    int modelId = Convert.ToInt32(_cboModel.SelectedValue);
                    decimal newDaily = _nudNewDailyRate.Value;
                    decimal newHourly = _nudNewHourlyRate.Value;

                    if (!ValidationHelper.IsValidRateAdjustment(_currentDailyRate, newDaily))
                    {
                        decimal deltaPct = Math.Abs((newDaily - _currentDailyRate) / _currentDailyRate) * 100m;
                        ErrorHandler.ShowWarning($"La variación diaria ({deltaPct:N1}%) supera el límite autorizado de ±25%.", "Fuera de Rango");
                        return;
                    }

                    if (!ErrorHandler.ConfirmAction(
                        $"¿Confirmas actualizar las tarifas de '{_cboModel.Text}' a:\n• Diaria: {MetricUnitFormatter.FormatCurrency(newDaily)}\n• Horaria: {MetricUnitFormatter.FormatCurrency(newHourly)}?",
                        "Confirmar Ajuste de Tarifa"))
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

                    ErrorHandler.ShowInfo("Tarifas actualizadas correctamente. El cambio quedó asentado en la bitácora de auditoría.", "Ajuste Aplicado");
                }
                else
                {
                    if (_cboUnit.SelectedValue == null)
                    {
                        ErrorHandler.ShowWarning("Selecciona la unidad a dar de baja definitiva.");
                        return;
                    }

                    int unitId = Convert.ToInt32(_cboUnit.SelectedValue);
                    string unitCode = _cboUnit.Text;

                    if (!ErrorHandler.ConfirmAction(
                        $"¿Confirmas dar de BAJA TÉCNICA DEFINITIVA a la unidad {unitCode}?\n\nLa máquina quedará inactiva y no podrá volver a rentarse.",
                        "Confirmar Baja Técnica"))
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

                    ErrorHandler.ShowInfo($"La unidad {unitCode} fue dada de baja técnica correctamente.", "Baja Técnica Registrada");
                }

                _txtJustificationReason.Clear();
                LoadModelsAndUnits();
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

                GridViewStyler.HideColumns(_dgvAuditHistory, "SqlLoginName", "OldValues");
                GridViewStyler.FormatColumn(_dgvAuditHistory, "AuditLogId", "ID", fillWeight: 38f);
                GridViewStyler.FormatColumn(_dgvAuditHistory, "EventDateTime", "Fecha / Hora", fillWeight: 92f);
                GridViewStyler.FormatColumn(_dgvAuditHistory, "OperationType", "Acción", fillWeight: 82f);
                GridViewStyler.FormatColumn(_dgvAuditHistory, "TargetTable", "Módulo", fillWeight: 105f);
                GridViewStyler.FormatColumn(_dgvAuditHistory, "AffectedRecordId", "Reg. #", fillWeight: 52f);
                GridViewStyler.FormatColumn(_dgvAuditHistory, "NewValues", "Detalle / Dictamen", fillWeight: 185f);
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Historial de Ajustes");
            }
        }

        private void ApplySecurityPermissions()
        {
            _btnExecuteCancellation.Enabled = PermissionGuardService.CanCancelContracts();
            _btnApplyAdjustment.Enabled = PermissionGuardService.CanApproveAdjustments();
        }
    }
}
