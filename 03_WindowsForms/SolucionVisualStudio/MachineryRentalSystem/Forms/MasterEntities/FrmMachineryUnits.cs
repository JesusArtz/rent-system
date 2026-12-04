using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MachineryRentalSystem.Data.Repositories;
using MachineryRentalSystem.Models;
using MachineryRentalSystem.Services;
using MachineryRentalSystem.Utils.Helpers;

namespace MachineryRentalSystem.Forms.MasterEntities
{
    /// <summary>
    /// Inventario físico de unidades de maquinaria por número de serie, horómetro (h),
    /// odómetro (km), combustible (L) y trazabilidad histórica de estados.
    /// </summary>
    public sealed class FrmMachineryUnits : Form
    {
        private readonly MachineryRepository _machineryRepo;
        private readonly CatalogRepository _catalogRepo;
        private readonly ToolTip _toolTip = new();

        // Filtros multicriterio (todos debidamente etiquetados)
        private ComboBox _cboFilterBranch = null!;
        private ComboBox _cboFilterCategory = null!;
        private ComboBox _cboFilterStatus = null!;
        private NumericUpDown _numFilterMinWeight = null!;
        private NumericUpDown _numFilterMaxDailyRate = null!;
        private TextBox _txtSearch = null!;
        private CheckBox _chkOnlyAvailableYard = null!;
        private Button _btnSearch = null!;
        private Button _btnClearFilters = null!;
        private Button _btnExportCsv = null!;

        private DataGridView _dgvUnits = null!;
        private Label _lblUnitsCount = null!;

        // Ficha de Unidad
        private Panel _modeBanner = null!;
        private Label _lblModeBanner = null!;
        private Panel _maintStatusBanner = null!;
        private Label _lblMaintStatus = null!;

        private TextBox _txtUnitId = null!;
        private TextBox _txtUnitInternalCode = null!;
        private TextBox _txtSerialNumber = null!;
        private ComboBox _cboModel = null!;
        private ComboBox _cboUnitStatus = null!;
        private ComboBox _cboCurrentBranch = null!;
        private NumericUpDown _numManufactureYear = null!;
        private DateTimePicker _dtpAcquisitionDate = null!;
        private NumericUpDown _numAcquisitionCost = null!;
        private NumericUpDown _numCurrentHourMeter = null!;
        private NumericUpDown _numLastMaintenanceHourMeter = null!;
        private NumericUpDown _numCurrentOdometerKm = null!;
        private NumericUpDown _numCurrentFuelLevelLiters = null!;
        private TextBox _txtGpsTrackerId = null!;
        private CheckBox _chkIsActive = null!;

        private Button _btnNewUnit = null!;
        private Button _btnSaveUnit = null!;
        private Button _btnAdjust = null!;

        private DataGridView _dgvStatusHistory = null!;

        public FrmMachineryUnits(MachineryRepository? machineryRepo = null, CatalogRepository? catalogRepo = null)
        {
            _machineryRepo = machineryRepo ?? new MachineryRepository();
            _catalogRepo = catalogRepo ?? new CatalogRepository();

            InitializeComponent();
            ApplyPermissions();
            LoadCombos();
            LoadData();
        }

        private void InitializeComponent()
        {
            UITheme.ConfigureModuleForm(
                this,
                "Inventario de Unidades de Flota",
                new Size(1360, 860),
                new Size(1150, 720));

            var headerPanel = UITheme.CreateModuleHeader(
                "Inventario de Unidades de Flota",
                "Control por número de serie, horómetro (h), odómetro (km), combustible (L), disponibilidad en patio e historial de estados.",
                badgeText: "Parque de Maquinaria");

            var readOnlyBanner = UITheme.CreateReadOnlyNoticeBanner();

            var bodyWrap = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16, 12, 16, 14),
                BackColor = UITheme.CanvasBg
            };

            var mainSplit = UITheme.CreateSplitContainer(
                Orientation.Vertical,
                initialDistance: 740,
                fixedPanel: FixedPanel.Panel2,
                fixedPanel2Size: 440);

            // IZQUIERDA: Filtros + Tabla de Unidades
            var leftWrap = new Panel { Dock = DockStyle.Fill, BackColor = UITheme.CanvasBg };

            var filterCard = UITheme.CreateCard("Filtros de Búsqueda", out var filterBody, bodyPadding: new Padding(12, 8, 12, 8));
            filterCard.Dock = DockStyle.Top;
            filterCard.Height = 160;
            filterCard.Margin = new Padding(0, 0, 0, 10);

            var layoutFilters = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = 2,
                Padding = new Padding(0)
            };
            layoutFilters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22f));
            layoutFilters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22f));
            layoutFilters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
            layoutFilters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18f));
            layoutFilters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18f));
            layoutFilters.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));
            layoutFilters.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));

            _cboFilterBranch = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboFilterBranch.SelectedIndexChanged += (_, _) => LoadData();

            _cboFilterCategory = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboFilterCategory.SelectedIndexChanged += (_, _) => LoadData();

            _cboFilterStatus = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboFilterStatus.SelectedIndexChanged += (_, _) => LoadData();

            _numFilterMinWeight = new NumericUpDown { Minimum = 0, Maximum = 100000, Increment = 1000, ThousandsSeparator = true };
            _numFilterMaxDailyRate = new NumericUpDown { Minimum = 0, Maximum = 200000, Increment = 500, ThousandsSeparator = true };

            _txtSearch = new TextBox { PlaceholderText = "Código interno, número de serie o modelo..." };
            _txtSearch.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) LoadData(); };

            _chkOnlyAvailableYard = new CheckBox
            {
                Text = "Sólo disponibles en patio",
                AutoSize = true,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                ForeColor = UITheme.Success,
                Dock = DockStyle.Bottom,
                Margin = new Padding(4, 0, 4, 8)
            };
            _chkOnlyAvailableYard.CheckedChanged += (_, _) => LoadData();

            var filterBtnFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Padding = new Padding(0, 16, 0, 0)
            };

            _btnExportCsv = UITheme.CreateSecondaryButton("CSV", 66, 30, _toolTip, "Exportar inventario actual a CSV");
            _btnExportCsv.Margin = new Padding(4, 0, 0, 0);
            _btnExportCsv.Click += (_, _) => GridViewStyler.ExportDataGridViewToCsv(_dgvUnits, "Inventario_Unidades_Maquinaria.csv");

            _btnClearFilters = UITheme.CreateSecondaryButton("Limpiar", 76, 30, _toolTip, "Restablecer todos los filtros");
            _btnClearFilters.Margin = new Padding(4, 0, 0, 0);
            _btnClearFilters.Click += (_, _) => ResetFilters();

            _btnSearch = UITheme.CreatePrimaryButton("Buscar", 80, 30);
            _btnSearch.Margin = new Padding(0);
            _btnSearch.Click += (_, _) => LoadData();

            filterBtnFlow.Controls.Add(_btnExportCsv);
            filterBtnFlow.Controls.Add(_btnClearFilters);
            filterBtnFlow.Controls.Add(_btnSearch);

            // Fila 1: 5 filtros con etiquetas claras
            layoutFilters.Controls.Add(UITheme.CreateStackedField("Sucursal", _cboFilterBranch), 0, 0);
            layoutFilters.Controls.Add(UITheme.CreateStackedField("Categoría", _cboFilterCategory), 1, 0);
            layoutFilters.Controls.Add(UITheme.CreateStackedField("Estado", _cboFilterStatus), 2, 0);
            layoutFilters.Controls.Add(UITheme.CreateStackedField("Peso mín. (kg)", _numFilterMinWeight), 3, 0);
            layoutFilters.Controls.Add(UITheme.CreateStackedField("Tarifa máx. ($)", _numFilterMaxDailyRate), 4, 0);

            // Fila 2: Texto + checkbox patio + botones
            var searchField = UITheme.CreateStackedField("Buscar por serie, código o modelo", _txtSearch);
            layoutFilters.Controls.Add(searchField, 0, 1);
            layoutFilters.SetColumnSpan(searchField, 2);
            layoutFilters.Controls.Add(_chkOnlyAvailableYard, 2, 1);
            layoutFilters.Controls.Add(filterBtnFlow, 3, 1);
            layoutFilters.SetColumnSpan(filterBtnFlow, 2);

            filterBody.Controls.Add(layoutFilters);

            var gridCard = UITheme.CreateCard("Unidades en Flota", out var gridBody, bodyPadding: new Padding(12, 8, 12, 0));
            gridCard.Margin = new Padding(0, 10, 0, 0);

            _dgvUnits = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvUnits, readOnly: true);
            _dgvUnits.SelectionChanged += DgvUnits_SelectionChanged;

            var footer = UITheme.CreateGridFooter(out _lblUnitsCount);

            gridBody.Controls.Add(_dgvUnits);
            gridBody.Controls.Add(footer);

            var spacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UITheme.CanvasBg };

            leftWrap.Controls.Add(gridCard);
            leftWrap.Controls.Add(spacer);
            leftWrap.Controls.Add(filterCard);
            mainSplit.Panel1.Controls.Add(leftWrap);

            // DERECHA: Ficha de Unidad + Historial de Estados
            var editorCard = UITheme.CreateCard(
                "Ficha de la Unidad",
                out var rightBody,
                subtitle: "Lecturas métricas en tiempo real e historial de movimientos de estado.",
                accentColor: UITheme.Primary,
                bodyPadding: new Padding(14, 10, 14, 12));

            var rightScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = UITheme.CardBg };
            _modeBanner = UITheme.CreateEditorModeBanner(out _lblModeBanner);
            _maintStatusBanner = UITheme.CreateBanner("Horas acumuladas desde último servicio: 0.0 h", BannerKind.Neutral, out _lblMaintStatus, height: 32);

            var layoutEditor = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 640,
                ColumnCount = 2,
                RowCount = 18,
                Padding = new Padding(0, 4, 6, 4)
            };
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 146f));
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            int[] heights =
            {
                28, 34, 34, 34, 34, 34, 34, // Sec 1 + 6
                28, 34, 34, 34,             // Sec 2 + 3
                28, 34, 34, 34, 34, 34, 28  // Sec 3 + 5 + check
            };
            foreach (int h in heights)
                layoutEditor.RowStyles.Add(new RowStyle(SizeType.Absolute, h));

            var sec1 = UITheme.CreateSectionDivider("1. Identificación y Ubicación");
            layoutEditor.Controls.Add(sec1, 0, 0);
            layoutEditor.SetColumnSpan(sec1, 2);

            _txtUnitId = new TextBox { ReadOnly = true, BackColor = UITheme.ReadOnlyBg, Dock = DockStyle.Fill, PlaceholderText = "Automático" };
            _txtUnitInternalCode = new TextBox { MaxLength = 30, Dock = DockStyle.Fill, CharacterCasing = CharacterCasing.Upper, PlaceholderText = "Ej. UNI-042" };
            _txtSerialNumber = new TextBox { MaxLength = 50, Dock = DockStyle.Fill, CharacterCasing = CharacterCasing.Upper, PlaceholderText = "Número de serie del fabricante" };
            _cboModel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            _cboUnitStatus = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            _cboCurrentBranch = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };

            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("ID Unidad:"), 0, 1);
            layoutEditor.Controls.Add(_txtUnitId, 1, 1);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Código interno", required: true), 0, 2);
            layoutEditor.Controls.Add(_txtUnitInternalCode, 1, 2);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("No. de serie", required: true), 0, 3);
            layoutEditor.Controls.Add(_txtSerialNumber, 1, 3);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Modelo", required: true), 0, 4);
            layoutEditor.Controls.Add(_cboModel, 1, 4);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Estado actual", required: true), 0, 5);
            layoutEditor.Controls.Add(_cboUnitStatus, 1, 5);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Sucursal", required: true), 0, 6);
            layoutEditor.Controls.Add(_cboCurrentBranch, 1, 6);

            var sec2 = UITheme.CreateSectionDivider("2. Datos de Adquisición");
            layoutEditor.Controls.Add(sec2, 0, 7);
            layoutEditor.SetColumnSpan(sec2, 2);

            _numManufactureYear = new NumericUpDown { Minimum = 2000, Maximum = 2030, DecimalPlaces = 0, Value = 2024, Dock = DockStyle.Fill };
            _dtpAcquisitionDate = new DateTimePicker { Format = DateTimePickerFormat.Short, Dock = DockStyle.Fill };
            _numAcquisitionCost = new NumericUpDown { Minimum = 0, Maximum = 20000000, DecimalPlaces = 2, Increment = 50000, ThousandsSeparator = true, Value = 1500000m, Dock = DockStyle.Fill };

            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Año fabricación", required: true), 0, 8);
            layoutEditor.Controls.Add(_numManufactureYear, 1, 8);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Fecha compra:"), 0, 9);
            layoutEditor.Controls.Add(_dtpAcquisitionDate, 1, 9);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Costo ($ MXN):"), 0, 10);
            layoutEditor.Controls.Add(_numAcquisitionCost, 1, 10);

            var sec3 = UITheme.CreateSectionDivider("3. Lecturas Técnicas y Rastreo (SI)");
            layoutEditor.Controls.Add(sec3, 0, 11);
            layoutEditor.SetColumnSpan(sec3, 2);

            _numCurrentHourMeter = new NumericUpDown { Minimum = 0, Maximum = 100000, DecimalPlaces = 2, Increment = 10, ThousandsSeparator = true, Value = 0m, Dock = DockStyle.Fill };
            _numCurrentHourMeter.ValueChanged += (_, _) => UpdateMaintenanceBanner();

            _numLastMaintenanceHourMeter = new NumericUpDown { Minimum = 0, Maximum = 100000, DecimalPlaces = 2, Increment = 10, ThousandsSeparator = true, Value = 0m, Dock = DockStyle.Fill };
            _numLastMaintenanceHourMeter.ValueChanged += (_, _) => UpdateMaintenanceBanner();

            _numCurrentOdometerKm = new NumericUpDown { Minimum = 0, Maximum = 1000000, DecimalPlaces = 2, Increment = 50, ThousandsSeparator = true, Value = 0m, Dock = DockStyle.Fill };
            _numCurrentFuelLevelLiters = new NumericUpDown { Minimum = 0, Maximum = 2000, DecimalPlaces = 2, Increment = 10, Value = 150m, Dock = DockStyle.Fill };
            _txtGpsTrackerId = new TextBox { MaxLength = 50, Dock = DockStyle.Fill, PlaceholderText = "ID de rastreador GPS (opcional)" };
            _chkIsActive = new CheckBox { Text = "Unidad activa en parque de maquinaria", AutoSize = true, Checked = true, Anchor = AnchorStyles.Left, Font = UITheme.FontBody };

            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Horómetro (h)", required: true), 0, 12);
            layoutEditor.Controls.Add(_numCurrentHourMeter, 1, 12);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Último mtto. (h)", required: true), 0, 13);
            layoutEditor.Controls.Add(_numLastMaintenanceHourMeter, 1, 13);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Odómetro (km):"), 0, 14);
            layoutEditor.Controls.Add(_numCurrentOdometerKm, 1, 14);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Combustible (L):"), 0, 15);
            layoutEditor.Controls.Add(_numCurrentFuelLevelLiters, 1, 15);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Rastreador GPS:"), 0, 16);
            layoutEditor.Controls.Add(_txtGpsTrackerId, 1, 16);
            layoutEditor.Controls.Add(_chkIsActive, 1, 17);

            _btnNewUnit = UITheme.CreateSecondaryButton("+ Nueva Unidad", 140, 36);
            _btnNewUnit.Click += (_, _) => ClearUnitEditor();

            _btnSaveUnit = UITheme.CreateSuccessButton("Guardar Unidad", 140, 36);
            _btnSaveUnit.Click += BtnSaveUnit_Click;

            _btnAdjust = UITheme.CreateDangerButton("Registrar Baja Técnica", 160, 36, _toolTip, "Da de baja definitiva la unidad seleccionada (Supervisores y Administradores)");
            _btnAdjust.Click += BtnAdjust_Click;

            var actions = UITheme.CreateActionGrid(2, _btnNewUnit, _btnSaveUnit, _btnAdjust);

            // Historial de estados al pie del panel derecho
            var historyHeader = UITheme.CreateSectionDivider("Historial de Cambios de Estado");
            historyHeader.Dock = DockStyle.Top;

            var historyWrap = new Panel
            {
                Dock = DockStyle.Top,
                Height = 195,
                Padding = new Padding(0, 4, 0, 4)
            };
            _dgvStatusHistory = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvStatusHistory, readOnly: true);
            historyWrap.Controls.Add(_dgvStatusHistory);

            rightScroll.Controls.Add(historyWrap);
            rightScroll.Controls.Add(historyHeader);
            rightScroll.Controls.Add(actions);
            rightScroll.Controls.Add(layoutEditor);
            rightScroll.Controls.Add(_maintStatusBanner);
            rightScroll.Controls.Add(_modeBanner);
            rightBody.Controls.Add(rightScroll);

            mainSplit.Panel2.Controls.Add(editorCard);
            bodyWrap.Controls.Add(mainSplit);

            Controls.Add(bodyWrap);
            if (readOnlyBanner != null) Controls.Add(readOnlyBanner);
            Controls.Add(headerPanel);
        }

        private void UpdateMaintenanceBanner()
        {
            if (_maintStatusBanner == null || _lblMaintStatus == null) return;
            decimal diff = _numCurrentHourMeter.Value - _numLastMaintenanceHourMeter.Value;

            if (diff < 0m)
            {
                _maintStatusBanner.BackColor = UITheme.DangerTint;
                _lblMaintStatus.ForeColor = UITheme.Danger;
                _lblMaintStatus.Text = "⚠ El horómetro actual no puede ser menor al del último servicio.";
                if (_maintStatusBanner.Controls.Count > 1) _maintStatusBanner.Controls[1].BackColor = UITheme.Danger;
            }
            else if (diff >= 225m)
            {
                _maintStatusBanner.BackColor = UITheme.DangerTint;
                _lblMaintStatus.ForeColor = UITheme.Danger;
                _lblMaintStatus.Text = $"⚠ {diff:N1} h desde el último servicio — Requiere mantenimiento preventivo pronto.";
                if (_maintStatusBanner.Controls.Count > 1) _maintStatusBanner.Controls[1].BackColor = UITheme.Danger;
            }
            else if (diff >= 180m)
            {
                _maintStatusBanner.BackColor = UITheme.WarningTint;
                _lblMaintStatus.ForeColor = UITheme.Warning;
                _lblMaintStatus.Text = $"● {diff:N1} h trabajadas desde el último servicio — Próxima a revisión.";
                if (_maintStatusBanner.Controls.Count > 1) _maintStatusBanner.Controls[1].BackColor = UITheme.WarningAccent;
            }
            else
            {
                _maintStatusBanner.BackColor = UITheme.SuccessTint;
                _lblMaintStatus.ForeColor = UITheme.Success;
                _lblMaintStatus.Text = $"✓ {diff:N1} h trabajadas desde el último mantenimiento preventivo.";
                if (_maintStatusBanner.Controls.Count > 1) _maintStatusBanner.Controls[1].BackColor = UITheme.Success;
            }
        }

        private void ResetFilters()
        {
            if (_cboFilterBranch.Items.Count > 0) _cboFilterBranch.SelectedIndex = 0;
            if (_cboFilterCategory.Items.Count > 0) _cboFilterCategory.SelectedIndex = 0;
            if (_cboFilterStatus.Items.Count > 0) _cboFilterStatus.SelectedIndex = 0;
            _numFilterMinWeight.Value = 0;
            _numFilterMaxDailyRate.Value = 0;
            _txtSearch.Text = string.Empty;
            _chkOnlyAvailableYard.Checked = false;
            LoadData();
        }

        private void ApplyPermissions()
        {
            PermissionGuardService.ApplyCrudPermissions(_btnSaveUnit, null, allowOperatorWrite: true);
            _btnNewUnit.Enabled = _btnSaveUnit.Enabled;
            _btnAdjust.Enabled = PermissionGuardService.IsAdmin() || PermissionGuardService.IsSupervisor();
        }

        private void LoadCombos()
        {
            try
            {
                var dtBranches = _catalogRepo.GetBranches(onlyActive: true);
                UITheme.BindCombo(_cboCurrentBranch, dtBranches.Copy(), "BranchName", "BranchId");

                var dtBranchFilter = dtBranches.Copy();
                var allBranch = dtBranchFilter.NewRow();
                allBranch["BranchId"] = 0;
                allBranch["BranchName"] = "Todas las sucursales";
                dtBranchFilter.Rows.InsertAt(allBranch, 0);
                UITheme.BindCombo(_cboFilterBranch, dtBranchFilter, "BranchName", "BranchId");
                _cboFilterBranch.SelectedIndex = 0;

                var dtCategories = _catalogRepo.GetCategories(onlyActive: true);
                var dtCatFilter = dtCategories.Copy();
                var allCat = dtCatFilter.NewRow();
                allCat["CategoryId"] = 0;
                allCat["CategoryName"] = "Todas las categorías";
                dtCatFilter.Rows.InsertAt(allCat, 0);
                UITheme.BindCombo(_cboFilterCategory, dtCatFilter, "CategoryName", "CategoryId");
                _cboFilterCategory.SelectedIndex = 0;

                var dtStatuses = _catalogRepo.GetUnitStatuses();
                UITheme.BindCombo(_cboUnitStatus, dtStatuses.Copy(), "StatusName", "UnitStatusId");

                var dtStatusFilter = dtStatuses.Copy();
                var allStat = dtStatusFilter.NewRow();
                allStat["UnitStatusId"] = 0;
                allStat["StatusName"] = "Todos los estados";
                dtStatusFilter.Rows.InsertAt(allStat, 0);
                UITheme.BindCombo(_cboFilterStatus, dtStatusFilter, "StatusName", "UnitStatusId");
                _cboFilterStatus.SelectedIndex = 0;

                var dtModels = _machineryRepo.GetMachineryModels(onlyActive: true);
                UITheme.BindCombo(_cboModel, dtModels, "ModelName", "ModelId");
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Catálogos de Unidades");
            }
        }

        private void LoadData()
        {
            try
            {
                Cursor = Cursors.WaitCursor;

                int? branchId = _cboFilterBranch.SelectedValue != null && int.TryParse(_cboFilterBranch.SelectedValue.ToString(), out int bId) && bId > 0 ? bId : null;
                int? categoryId = _cboFilterCategory.SelectedValue != null && int.TryParse(_cboFilterCategory.SelectedValue.ToString(), out int cId) && cId > 0 ? cId : null;
                int? statusId = _cboFilterStatus.SelectedValue != null && int.TryParse(_cboFilterStatus.SelectedValue.ToString(), out int sId) && sId > 0 ? sId : null;
                decimal? minWeight = _numFilterMinWeight.Value > 0 ? _numFilterMinWeight.Value : null;
                decimal? maxRate = _numFilterMaxDailyRate.Value > 0 ? _numFilterMaxDailyRate.Value : null;
                string? search = string.IsNullOrWhiteSpace(_txtSearch.Text) ? null : _txtSearch.Text.Trim();

                DataTable table = _chkOnlyAvailableYard.Checked
                    ? _machineryRepo.GetAvailableMachineryUnitsView(branchId)
                    : _machineryRepo.SearchMachineryUnits(branchId, categoryId, statusId, minWeight, maxRate, search);

                _dgvUnits.DataSource = table;

                GridViewStyler.HideColumns(_dgvUnits, "ModelId", "UnitStatusId", "CurrentBranchId", "BranchId", "StatusCode");

                GridViewStyler.FormatColumn(_dgvUnits, "UnitId", "ID", fillWeight: 36f);
                GridViewStyler.FormatColumn(_dgvUnits, "UnitInternalCode", "Cód. Interno", fillWeight: 82f);
                GridViewStyler.FormatColumn(_dgvUnits, "SerialNumber", "No. Serie", fillWeight: 98f);
                GridViewStyler.FormatColumn(_dgvUnits, "ModelName", "Modelo", fillWeight: 140f);
                GridViewStyler.FormatColumn(_dgvUnits, "CategoryName", "Categoría", fillWeight: 105f);
                GridViewStyler.FormatColumn(_dgvUnits, "StatusName", "Estado", fillWeight: 95f);
                GridViewStyler.FormatColumn(_dgvUnits, "CurrentHourMeter", "Horómetro (h)", "N1", alignRight: true, fillWeight: 85f);
                GridViewStyler.FormatColumn(_dgvUnits, "CurrentOdometerKm", "Odóm. (km)", "N0", alignRight: true, fillWeight: 78f);
                GridViewStyler.FormatColumn(_dgvUnits, "DailyRentalRate", "Tarifa Día", "C2", alignRight: true, fillWeight: 92f);
                GridViewStyler.FormatColumn(_dgvUnits, "BranchName", "Sucursal", fillWeight: 110f);

                UITheme.UpdateGridCount(_lblUnitsCount, table.Rows.Count, "unidad", "unidades");

                if (table.Rows.Count > 0)
                {
                    _dgvUnits.Rows[0].Selected = true;
                    DgvUnits_SelectionChanged(null, EventArgs.Empty);
                }
                else
                {
                    ClearUnitEditor();
                    _dgvStatusHistory.DataSource = null;
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Inventario de Unidades");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void DgvUnits_SelectionChanged(object? sender, EventArgs e)
        {
            if (_dgvUnits.CurrentRow?.DataBoundItem is DataRowView rowView)
            {
                var row = rowView.Row;
                int unitId = Convert.ToInt32(row["UnitId"]);
                string code = row["UnitInternalCode"].ToString() ?? string.Empty;
                string serial = row["SerialNumber"].ToString() ?? string.Empty;

                _txtUnitId.Text = unitId.ToString();
                _txtUnitInternalCode.Text = code;
                _txtSerialNumber.Text = serial;

                if (row.Table.Columns.Contains("ModelId") && row["ModelId"] != DBNull.Value)
                    _cboModel.SelectedValue = Convert.ToInt32(row["ModelId"]);

                if (row.Table.Columns.Contains("UnitStatusId") && row["UnitStatusId"] != DBNull.Value)
                    _cboUnitStatus.SelectedValue = Convert.ToInt32(row["UnitStatusId"]);

                if (row.Table.Columns.Contains("CurrentBranchId") && row["CurrentBranchId"] != DBNull.Value)
                    _cboCurrentBranch.SelectedValue = Convert.ToInt32(row["CurrentBranchId"]);
                else if (row.Table.Columns.Contains("BranchId") && row["BranchId"] != DBNull.Value)
                    _cboCurrentBranch.SelectedValue = Convert.ToInt32(row["BranchId"]);

                if (row.Table.Columns.Contains("ManufactureYear") && row["ManufactureYear"] != DBNull.Value)
                    _numManufactureYear.Value = Math.Clamp(Convert.ToDecimal(row["ManufactureYear"]), 2000m, 2030m);

                if (row.Table.Columns.Contains("AcquisitionDate") && row["AcquisitionDate"] != DBNull.Value)
                    _dtpAcquisitionDate.Value = Convert.ToDateTime(row["AcquisitionDate"]);

                if (row.Table.Columns.Contains("AcquisitionCost") && row["AcquisitionCost"] != DBNull.Value)
                    _numAcquisitionCost.Value = Convert.ToDecimal(row["AcquisitionCost"]);

                if (row["CurrentHourMeter"] != DBNull.Value)
                    _numCurrentHourMeter.Value = Convert.ToDecimal(row["CurrentHourMeter"]);

                if (row.Table.Columns.Contains("LastMaintenanceHourMeter") && row["LastMaintenanceHourMeter"] != DBNull.Value)
                    _numLastMaintenanceHourMeter.Value = Convert.ToDecimal(row["LastMaintenanceHourMeter"]);

                if (row["CurrentOdometerKm"] != DBNull.Value)
                    _numCurrentOdometerKm.Value = Convert.ToDecimal(row["CurrentOdometerKm"]);

                if (row.Table.Columns.Contains("CurrentFuelLevelLiters") && row["CurrentFuelLevelLiters"] != DBNull.Value)
                    _numCurrentFuelLevelLiters.Value = Convert.ToDecimal(row["CurrentFuelLevelLiters"]);

                if (row.Table.Columns.Contains("GpsTrackerId"))
                    _txtGpsTrackerId.Text = row["GpsTrackerId"] != DBNull.Value ? row["GpsTrackerId"].ToString() : string.Empty;

                if (row.Table.Columns.Contains("IsActive"))
                    _chkIsActive.Checked = row["IsActive"] != DBNull.Value && Convert.ToBoolean(row["IsActive"]);

                UITheme.SetEditorMode(_modeBanner, _lblModeBanner, isNew: false, $"{code} · Serie {serial}");
                UpdateMaintenanceBanner();
                LoadUnitStatusHistory(unitId);
            }
        }

        private void LoadUnitStatusHistory(int unitId)
        {
            try
            {
                var historyTable = _machineryRepo.GetUnitStatusHistory(unitId);
                _dgvStatusHistory.DataSource = historyTable;

                GridViewStyler.HideColumns(
                    _dgvStatusHistory,
                    "UnitId", "UnitInternalCode", "SerialNumber", "PreviousStatusId", "NewStatusId", "ChangedByEmployeeId");

                GridViewStyler.FormatColumn(_dgvStatusHistory, "StatusHistoryId", "ID", fillWeight: 38f);
                GridViewStyler.FormatColumn(_dgvStatusHistory, "PreviousStatusName", "Anterior", fillWeight: 85f);
                GridViewStyler.FormatColumn(_dgvStatusHistory, "NewStatusName", "Nuevo", fillWeight: 85f);
                GridViewStyler.FormatColumn(_dgvStatusHistory, "HourMeterSnapshot", "Horóm. (h)", "N1", alignRight: true, fillWeight: 72f);
                GridViewStyler.FormatColumn(_dgvStatusHistory, "ChangedByEmployeeName", "Responsable", fillWeight: 100f);
                GridViewStyler.FormatColumn(_dgvStatusHistory, "ChangedAt", "Fecha", fillWeight: 90f);
                GridViewStyler.FormatColumn(_dgvStatusHistory, "ChangeReason", "Motivo", fillWeight: 140f);
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Historial de Estados");
            }
        }

        private void ClearUnitEditor()
        {
            _txtUnitId.Text = string.Empty;
            _txtUnitInternalCode.Text = string.Empty;
            _txtSerialNumber.Text = string.Empty;
            if (_cboModel.Items.Count > 0) _cboModel.SelectedIndex = 0;
            if (_cboUnitStatus.Items.Count > 0) _cboUnitStatus.SelectedIndex = 0;
            if (_cboCurrentBranch.Items.Count > 0) _cboCurrentBranch.SelectedIndex = 0;
            _numManufactureYear.Value = 2024m;
            _dtpAcquisitionDate.Value = DateTime.Today;
            _numAcquisitionCost.Value = 1500000m;
            _numCurrentHourMeter.Value = 0m;
            _numLastMaintenanceHourMeter.Value = 0m;
            _numCurrentOdometerKm.Value = 0m;
            _numCurrentFuelLevelLiters.Value = 150m;
            _txtGpsTrackerId.Text = string.Empty;
            _chkIsActive.Checked = true;
            UITheme.SetEditorMode(_modeBanner, _lblModeBanner, isNew: true);
            UpdateMaintenanceBanner();
            _txtUnitInternalCode.Focus();
        }

        private void BtnSaveUnit_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!ValidationHelper.IsNotEmpty(_txtUnitInternalCode.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa el código interno de la unidad.", "Campo Obligatorio");
                    _txtUnitInternalCode.Focus();
                    return;
                }

                if (!ValidationHelper.IsNotEmpty(_txtSerialNumber.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa el número de serie del fabricante.", "Campo Obligatorio");
                    _txtSerialNumber.Focus();
                    return;
                }

                if (_cboModel.SelectedValue == null || !int.TryParse(_cboModel.SelectedValue.ToString(), out int modelId) || modelId <= 0)
                {
                    ErrorHandler.ShowWarning("Selecciona el modelo de la unidad.", "Campo Obligatorio");
                    _cboModel.Focus();
                    return;
                }

                if (_numCurrentHourMeter.Value < _numLastMaintenanceHourMeter.Value)
                {
                    ErrorHandler.ShowWarning("El horómetro actual no puede ser menor al horómetro del último mantenimiento.", "Validación Métrica");
                    _numCurrentHourMeter.Focus();
                    return;
                }

                int? unitId = int.TryParse(_txtUnitId.Text, out int id) && id > 0 ? id : null;
                int unitStatusId = _cboUnitStatus.SelectedValue != null && int.TryParse(_cboUnitStatus.SelectedValue.ToString(), out int statId) ? statId : 1;
                int branchId = _cboCurrentBranch.SelectedValue != null && int.TryParse(_cboCurrentBranch.SelectedValue.ToString(), out int bId) ? bId : 1;

                var unit = new MachineryUnitModel
                {
                    UnitId = unitId,
                    UnitInternalCode = _txtUnitInternalCode.Text.Trim().ToUpperInvariant(),
                    SerialNumber = _txtSerialNumber.Text.Trim().ToUpperInvariant(),
                    ModelId = modelId,
                    UnitStatusId = unitStatusId,
                    CurrentBranchId = branchId,
                    ManufactureYear = Convert.ToInt32(_numManufactureYear.Value),
                    AcquisitionDate = _dtpAcquisitionDate.Value.Date,
                    AcquisitionCost = _numAcquisitionCost.Value,
                    CurrentHourMeter = _numCurrentHourMeter.Value,
                    LastMaintenanceHourMeter = _numLastMaintenanceHourMeter.Value,
                    CurrentOdometerKm = _numCurrentOdometerKm.Value,
                    CurrentFuelLevelLiters = _numCurrentFuelLevelLiters.Value,
                    GpsTrackerId = string.IsNullOrWhiteSpace(_txtGpsTrackerId.Text) ? null : _txtGpsTrackerId.Text.Trim(),
                    IsActive = _chkIsActive.Checked
                };

                int savedId = _machineryRepo.SaveMachineryUnit(unit);
                ErrorHandler.ShowInfo($"La unidad '{unit.UnitInternalCode}' (Serie: {unit.SerialNumber}) se guardó correctamente (ID #{savedId}).", "Unidad Guardada");

                LoadData();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Guardar Unidad");
            }
        }

        private void BtnAdjust_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!int.TryParse(_txtUnitId.Text, out int unitId) || unitId <= 0)
                {
                    ErrorHandler.ShowWarning("Selecciona una unidad existente de la lista para darla de baja técnica.", "Baja Técnica");
                    return;
                }

                if (!PermissionGuardService.IsAdmin() && !PermissionGuardService.IsSupervisor())
                {
                    ErrorHandler.ShowWarning("Sólo Supervisores y Administradores pueden autorizar bajas técnicas.", "Permiso Restringido");
                    return;
                }

                bool confirm = ErrorHandler.ConfirmAction(
                    $"¿Deseas registrar la baja técnica definitiva de la unidad '{_txtUnitInternalCode.Text}' (Serie: {_txtSerialNumber.Text})?\n\nLa unidad quedará fuera de servicio y no volverá a aparecer disponible para renta.",
                    "Confirmar Baja Técnica");

                if (!confirm) return;

                int employeeId = SessionContext.CurrentEmployeeId > 0 ? SessionContext.CurrentEmployeeId : 1;
                string reason = $"Baja técnica autorizada por {SessionContext.CurrentFullName} ({PermissionGuardService.GetRoleShortLabel()}) con horómetro acumulado de {_numCurrentHourMeter.Value:N1} h.";

                _machineryRepo.AdjustRateOrDecommission(
                    employeeId,
                    "DECOMMISSION",
                    modelId: null,
                    newDailyRate: null,
                    newHourlyRate: null,
                    unitId: unitId,
                    justificationReason: reason
                );

                ErrorHandler.ShowInfo("La unidad fue dada de baja técnica correctamente.", "Baja Técnica Completada");
                LoadData();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Baja Técnica");
            }
        }
    }
}
