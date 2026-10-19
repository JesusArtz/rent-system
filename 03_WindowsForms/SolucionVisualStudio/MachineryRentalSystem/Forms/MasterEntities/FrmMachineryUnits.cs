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
    /// Formulario de inventario de unidades físicas de maquinaria por número de serie,
    /// horómetros de operación (h), odómetros (km), combustible (L), búsqueda multicriterio
    /// y bitácora histórica de transiciones de estado y mantenimiento.
    /// </summary>
    public sealed class FrmMachineryUnits : Form
    {
        private readonly MachineryRepository _machineryRepo;
        private readonly CatalogRepository _catalogRepo;

        // Barra de Búsqueda Multicriterio
        private ComboBox _cboFilterBranch = null!;
        private ComboBox _cboFilterCategory = null!;
        private ComboBox _cboFilterStatus = null!;
        private NumericUpDown _numFilterMinWeight = null!;
        private NumericUpDown _numFilterMaxDailyRate = null!;
        private TextBox _txtSearch = null!;
        private CheckBox _chkOnlyAvailableYard = null!;
        private Button _btnSearch = null!;

        // Grilla de Unidades
        private DataGridView _dgvUnits = null!;

        // Editor de Ficha de Unidad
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

        // Botonera de Acciones
        private Button _btnNewUnit = null!;
        private Button _btnSaveUnit = null!;
        private Button _btnAdjust = null!;
        private Button _btnExportCsv = null!;

        // Grilla de Historial de Estados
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
            Text = "Inventario de Unidades Físicas por Serie, Horómetro (h) y Odómetro (km) — MachineryRentalDB";
            Size = new Size(1350, 850);
            MinimumSize = new Size(1150, 720);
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
                Text = "Inventario de Unidades Físicas y Trazabilidad Operativa",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 8)
            };

            var lblSubtitle = new Label
            {
                Text = "Control de números de serie, horómetros (h), kilometraje (km), nivel de combustible (L), disponibilidad en patio y bitácora",
                ForeColor = Color.FromArgb(200, 220, 245),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                AutoSize = true,
                Location = new Point(18, 33)
            };

            headerPanel.Controls.Add(lblTitle);
            headerPanel.Controls.Add(lblSubtitle);

            // 2. Contenedor Dividido Principal
            var mainSplit = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 770,
                FixedPanel = FixedPanel.Panel2,
                Padding = new Padding(10)
            };

            // PANEL IZQUIERDO: Barra Multicriterio y Grilla de Unidades
            var leftPanel = new Panel { Dock = DockStyle.Fill };

            var filterBox = new GroupBox
            {
                Text = "Filtros de Búsqueda Multicriterio (usp_MachineryUnitsSearch / vw_AvailableMachineryUnits)",
                Dock = DockStyle.Top,
                Height = 100,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                ForeColor = GridViewStyler.CorporateDarkNavy,
                Padding = new Padding(8, 4, 8, 4)
            };

            var layoutFilters = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 6,
                RowCount = 2,
                Padding = new Padding(2)
            };
            layoutFilters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18f));
            layoutFilters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18f));
            layoutFilters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18f));
            layoutFilters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16f));
            layoutFilters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16f));
            layoutFilters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14f));

            var lblBranch = new Label { Text = "Sucursal:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.25f) };
            _cboFilterBranch = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8.25f) };

            var lblCat = new Label { Text = "Categoría:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.25f) };
            _cboFilterCategory = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8.25f) };

            var lblStatus = new Label { Text = "Estado:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.25f) };
            _cboFilterStatus = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8.25f) };

            var lblWeight = new Label { Text = "Peso Mín (kg):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.25f) };
            _numFilterMinWeight = new NumericUpDown { Minimum = 0, Maximum = 100000, Increment = 1000, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8.25f) };

            var lblRate = new Label { Text = "Tarifa Máx ($):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.25f) };
            _numFilterMaxDailyRate = new NumericUpDown { Minimum = 0, Maximum = 200000, Increment = 500, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8.25f) };

            _chkOnlyAvailableYard = new CheckBox
            {
                Text = "Sólo Patio",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
                ForeColor = GridViewStyler.CorporateSuccessGreen
            };
            _chkOnlyAvailableYard.CheckedChanged += (s, e) => LoadData();

            var lblSearch = new Label { Text = "Serie / Cód:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.25f) };
            _txtSearch = new TextBox { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8.25f) };
            _txtSearch.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) LoadData(); };

            _btnSearch = GridViewStyler.CreateActionButton("Buscar", GridViewStyler.CorporatePrimaryBlue, 90, 26);
            _btnSearch.Dock = DockStyle.Fill;
            _btnSearch.Click += (s, e) => LoadData();

            // Fila 1
            layoutFilters.Controls.Add(_cboFilterBranch, 0, 0);
            layoutFilters.Controls.Add(_cboFilterCategory, 1, 0);
            layoutFilters.Controls.Add(_cboFilterStatus, 2, 0);
            layoutFilters.Controls.Add(_numFilterMinWeight, 3, 0);
            layoutFilters.Controls.Add(_numFilterMaxDailyRate, 4, 0);
            layoutFilters.Controls.Add(_chkOnlyAvailableYard, 5, 0);

            // Fila 2
            layoutFilters.Controls.Add(_txtSearch, 0, 1);
            layoutFilters.SetColumnSpan(_txtSearch, 3);
            layoutFilters.Controls.Add(_btnSearch, 5, 1);

            filterBox.Controls.Add(layoutFilters);

            _dgvUnits = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvUnits, readOnly: true);
            _dgvUnits.SelectionChanged += DgvUnits_SelectionChanged;

            leftPanel.Controls.Add(_dgvUnits);
            leftPanel.Controls.Add(filterBox);
            mainSplit.Panel1.Controls.Add(leftPanel);

            // PANEL DERECHO: Editor de Ficha de Unidad y Bitácora Histórica
            var rightPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(6, 0, 0, 0)
            };

            var grpEditor = new GroupBox
            {
                Text = "Ficha de la Unidad de Maquinaria",
                Dock = DockStyle.Top,
                Height = 490,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                ForeColor = GridViewStyler.CorporateDarkNavy,
                Padding = new Padding(10)
            };

            var layoutEditor = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 15,
                Padding = new Padding(4)
            };
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));

            var lblId = new Label { Text = "ID Unidad:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _txtUnitId = new TextBox { ReadOnly = true, BackColor = Color.FromArgb(235, 238, 242), Dock = DockStyle.Fill };

            var lblCode = new Label { Text = "Código Interno *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _txtUnitInternalCode = new TextBox { MaxLength = 30, Dock = DockStyle.Fill };

            var lblSerial = new Label { Text = "No. de Serie *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _txtSerialNumber = new TextBox { MaxLength = 50, Dock = DockStyle.Fill };

            var lblModel = new Label { Text = "Modelo Base *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _cboModel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };

            var lblUnitStatus = new Label { Text = "Estado de Unidad *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _cboUnitStatus = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };

            var lblBranchUnit = new Label { Text = "Sucursal Actual *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _cboCurrentBranch = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };

            var lblYear = new Label { Text = "Año Fabricación *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _numManufactureYear = new NumericUpDown { Minimum = 2000, Maximum = 2030, DecimalPlaces = 0, Value = 2024, Dock = DockStyle.Fill };

            var lblAcqDate = new Label { Text = "Fecha Adquisición:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _dtpAcquisitionDate = new DateTimePicker { Format = DateTimePickerFormat.Short, Dock = DockStyle.Fill };

            var lblCost = new Label { Text = "Costo Adquisición ($):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _numAcquisitionCost = new NumericUpDown { Minimum = 0, Maximum = 20000000, DecimalPlaces = 2, Increment = 50000, Value = 1500000m, Dock = DockStyle.Fill };

            var lblHour = new Label { Text = "Horómetro Actual (h) *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _numCurrentHourMeter = new NumericUpDown { Minimum = 0, Maximum = 100000, DecimalPlaces = 2, Increment = 10, Value = 0m, Dock = DockStyle.Fill };

            var lblLastMaint = new Label { Text = "Último Mtto (h) *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _numLastMaintenanceHourMeter = new NumericUpDown { Minimum = 0, Maximum = 100000, DecimalPlaces = 2, Increment = 10, Value = 0m, Dock = DockStyle.Fill };

            var lblOdom = new Label { Text = "Odómetro Actual (km):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _numCurrentOdometerKm = new NumericUpDown { Minimum = 0, Maximum = 1000000, DecimalPlaces = 2, Increment = 50, Value = 0m, Dock = DockStyle.Fill };

            var lblFuel = new Label { Text = "Nivel Combustible (L):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _numCurrentFuelLevelLiters = new NumericUpDown { Minimum = 0, Maximum = 2000, DecimalPlaces = 2, Increment = 10, Value = 150m, Dock = DockStyle.Fill };

            var lblGps = new Label { Text = "ID Rastreador GPS:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _txtGpsTrackerId = new TextBox { MaxLength = 50, Dock = DockStyle.Fill };

            _chkIsActive = new CheckBox
            {
                Text = "Unidad Activa en Parque de Maquinaria",
                AutoSize = true,
                Checked = true,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 8.5f)
            };

            layoutEditor.Controls.Add(lblId, 0, 0);
            layoutEditor.Controls.Add(_txtUnitId, 1, 0);
            layoutEditor.Controls.Add(lblCode, 0, 1);
            layoutEditor.Controls.Add(_txtUnitInternalCode, 1, 1);
            layoutEditor.Controls.Add(lblSerial, 0, 2);
            layoutEditor.Controls.Add(_txtSerialNumber, 1, 2);
            layoutEditor.Controls.Add(lblModel, 0, 3);
            layoutEditor.Controls.Add(_cboModel, 1, 3);
            layoutEditor.Controls.Add(lblUnitStatus, 0, 4);
            layoutEditor.Controls.Add(_cboUnitStatus, 1, 4);
            layoutEditor.Controls.Add(lblBranchUnit, 0, 5);
            layoutEditor.Controls.Add(_cboCurrentBranch, 1, 5);
            layoutEditor.Controls.Add(lblYear, 0, 6);
            layoutEditor.Controls.Add(_numManufactureYear, 1, 6);
            layoutEditor.Controls.Add(lblAcqDate, 0, 7);
            layoutEditor.Controls.Add(_dtpAcquisitionDate, 1, 7);
            layoutEditor.Controls.Add(lblCost, 0, 8);
            layoutEditor.Controls.Add(_numAcquisitionCost, 1, 8);
            layoutEditor.Controls.Add(lblHour, 0, 9);
            layoutEditor.Controls.Add(_numCurrentHourMeter, 1, 9);
            layoutEditor.Controls.Add(lblLastMaint, 0, 10);
            layoutEditor.Controls.Add(_numLastMaintenanceHourMeter, 1, 10);
            layoutEditor.Controls.Add(lblOdom, 0, 11);
            layoutEditor.Controls.Add(_numCurrentOdometerKm, 1, 11);
            layoutEditor.Controls.Add(lblFuel, 0, 12);
            layoutEditor.Controls.Add(_numCurrentFuelLevelLiters, 1, 12);
            layoutEditor.Controls.Add(lblGps, 0, 13);
            layoutEditor.Controls.Add(_txtGpsTrackerId, 1, 13);
            layoutEditor.Controls.Add(_chkIsActive, 1, 14);

            grpEditor.Controls.Add(layoutEditor);

            // Botonera de Acciones
            var actionFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 145,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(0, 8, 0, 0)
            };

            _btnNewUnit = GridViewStyler.CreateActionButton("Nueva Unidad / Limpiar", GridViewStyler.CorporatePrimaryBlue, 420, 30);
            _btnNewUnit.Click += (s, e) => ClearUnitEditor();

            _btnSaveUnit = GridViewStyler.CreateActionButton("Guardar Unidad", GridViewStyler.CorporateSuccessGreen, 420, 32);
            _btnSaveUnit.Click += BtnSaveUnit_Click;

            _btnAdjust = GridViewStyler.CreateActionButton("Ajustar Tarifa / Baja Técnica (usp)", GridViewStyler.CorporateAccentAmber, 420, 30);
            _btnAdjust.Click += BtnAdjust_Click;

            _btnExportCsv = GridViewStyler.CreateActionButton("Exportar Unidades CSV", GridViewStyler.CorporateDarkNavy, 420, 30);
            _btnExportCsv.Click += (s, e) => GridViewStyler.ExportDataGridViewToCsv(_dgvUnits, "Inventario_Unidades_Maquinaria.csv");

            actionFlow.Controls.Add(_btnNewUnit);
            actionFlow.Controls.Add(_btnSaveUnit);
            actionFlow.Controls.Add(_btnAdjust);
            actionFlow.Controls.Add(_btnExportCsv);

            // Panel Inferior Derecho: Bitácora de Estados
            var grpHistory = new GroupBox
            {
                Text = "Bitácora Histórica de Estados y Horómetros (dbo.UnitStatusHistory)",
                Dock = DockStyle.Top,
                Height = 190,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = GridViewStyler.CorporateDarkNavy,
                Padding = new Padding(8)
            };

            _dgvStatusHistory = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvStatusHistory, readOnly: true);
            grpHistory.Controls.Add(_dgvStatusHistory);

            rightPanel.Controls.Add(grpHistory);
            rightPanel.Controls.Add(actionFlow);
            rightPanel.Controls.Add(grpEditor);
            mainSplit.Panel2.Controls.Add(rightPanel);

            Controls.Add(mainSplit);
            Controls.Add(headerPanel);
        }

        private void ApplyPermissions()
        {
            PermissionGuardService.ApplyCrudPermissions(_btnSaveUnit, null, allowOperatorWrite: true);
            _btnAdjust.Enabled = PermissionGuardService.IsAdmin() || PermissionGuardService.IsSupervisor();
        }

        private void LoadCombos()
        {
            try
            {
                var dtBranches = _catalogRepo.GetBranches(onlyActive: true);

                _cboCurrentBranch.DataSource = dtBranches.Copy();
                _cboCurrentBranch.DisplayMember = "BranchName";
                _cboCurrentBranch.ValueMember = "BranchId";

                var dtBranchFilter = dtBranches.Copy();
                var allBranch = dtBranchFilter.NewRow();
                allBranch["BranchId"] = 0;
                allBranch["BranchName"] = "(Todas las Sucursales)";
                dtBranchFilter.Rows.InsertAt(allBranch, 0);
                _cboFilterBranch.DataSource = dtBranchFilter;
                _cboFilterBranch.DisplayMember = "BranchName";
                _cboFilterBranch.ValueMember = "BranchId";
                _cboFilterBranch.SelectedIndex = 0;

                var dtCategories = _catalogRepo.GetCategories(onlyActive: true);
                var dtCatFilter = dtCategories.Copy();
                var allCat = dtCatFilter.NewRow();
                allCat["CategoryId"] = 0;
                allCat["CategoryName"] = "(Todas las Categorías)";
                dtCatFilter.Rows.InsertAt(allCat, 0);
                _cboFilterCategory.DataSource = dtCatFilter;
                _cboFilterCategory.DisplayMember = "CategoryName";
                _cboFilterCategory.ValueMember = "CategoryId";
                _cboFilterCategory.SelectedIndex = 0;

                var dtStatuses = _catalogRepo.GetUnitStatuses();
                _cboUnitStatus.DataSource = dtStatuses.Copy();
                _cboUnitStatus.DisplayMember = "StatusName";
                _cboUnitStatus.ValueMember = "UnitStatusId";

                var dtStatusFilter = dtStatuses.Copy();
                var allStat = dtStatusFilter.NewRow();
                allStat["UnitStatusId"] = 0;
                allStat["StatusName"] = "(Todos los Estados)";
                dtStatusFilter.Rows.InsertAt(allStat, 0);
                _cboFilterStatus.DataSource = dtStatusFilter;
                _cboFilterStatus.DisplayMember = "StatusName";
                _cboFilterStatus.ValueMember = "UnitStatusId";
                _cboFilterStatus.SelectedIndex = 0;

                var dtModels = _machineryRepo.GetMachineryModels(onlyActive: true);
                _cboModel.DataSource = dtModels;
                _cboModel.DisplayMember = "ModelName";
                _cboModel.ValueMember = "ModelId";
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

                DataTable table;
                if (_chkOnlyAvailableYard.Checked)
                {
                    table = _machineryRepo.GetAvailableMachineryUnitsView(branchId);
                }
                else
                {
                    table = _machineryRepo.SearchMachineryUnits(branchId, categoryId, statusId, minWeight, maxRate, search);
                }

                _dgvUnits.DataSource = table;

                if (_dgvUnits.Columns.Contains("UnitId")) _dgvUnits.Columns["UnitId"].HeaderText = "ID";
                if (_dgvUnits.Columns.Contains("UnitInternalCode")) _dgvUnits.Columns["UnitInternalCode"].HeaderText = "Cód. Interno";
                if (_dgvUnits.Columns.Contains("SerialNumber")) _dgvUnits.Columns["SerialNumber"].HeaderText = "No. Serie";
                if (_dgvUnits.Columns.Contains("ModelName")) _dgvUnits.Columns["ModelName"].HeaderText = "Modelo";
                if (_dgvUnits.Columns.Contains("CategoryName")) _dgvUnits.Columns["CategoryName"].HeaderText = "Categoría";
                if (_dgvUnits.Columns.Contains("StatusName")) _dgvUnits.Columns["StatusName"].HeaderText = "Estado";
                if (_dgvUnits.Columns.Contains("CurrentHourMeter")) _dgvUnits.Columns["CurrentHourMeter"].HeaderText = "Horómetro (h)";
                if (_dgvUnits.Columns.Contains("CurrentOdometerKm")) _dgvUnits.Columns["CurrentOdometerKm"].HeaderText = "Odómetro (km)";
                if (_dgvUnits.Columns.Contains("DailyRentalRate")) _dgvUnits.Columns["DailyRentalRate"].HeaderText = "Tarifa Día ($)";
                if (_dgvUnits.Columns.Contains("BranchName")) _dgvUnits.Columns["BranchName"].HeaderText = "Sucursal";

                // Ocultar columnas técnicas
                if (_dgvUnits.Columns.Contains("ModelId")) _dgvUnits.Columns["ModelId"].Visible = false;
                if (_dgvUnits.Columns.Contains("UnitStatusId")) _dgvUnits.Columns["UnitStatusId"].Visible = false;
                if (_dgvUnits.Columns.Contains("CurrentBranchId")) _dgvUnits.Columns["CurrentBranchId"].Visible = false;
                if (_dgvUnits.Columns.Contains("BranchId")) _dgvUnits.Columns["BranchId"].Visible = false;
                if (_dgvUnits.Columns.Contains("StatusCode")) _dgvUnits.Columns["StatusCode"].Visible = false;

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
            if (_dgvUnits.CurrentRow == null || _dgvUnits.CurrentRow.DataBoundItem == null)
                return;

            if (_dgvUnits.CurrentRow.DataBoundItem is DataRowView rowView)
            {
                var row = rowView.Row;
                int unitId = Convert.ToInt32(row["UnitId"]);

                _txtUnitId.Text = unitId.ToString();
                _txtUnitInternalCode.Text = row["UnitInternalCode"].ToString();
                _txtSerialNumber.Text = row["SerialNumber"].ToString();

                if (row.Table.Columns.Contains("ModelId") && row["ModelId"] != DBNull.Value)
                    _cboModel.SelectedValue = Convert.ToInt32(row["ModelId"]);

                if (row.Table.Columns.Contains("UnitStatusId") && row["UnitStatusId"] != DBNull.Value)
                    _cboUnitStatus.SelectedValue = Convert.ToInt32(row["UnitStatusId"]);

                if (row.Table.Columns.Contains("CurrentBranchId") && row["CurrentBranchId"] != DBNull.Value)
                    _cboCurrentBranch.SelectedValue = Convert.ToInt32(row["CurrentBranchId"]);
                else if (row.Table.Columns.Contains("BranchId") && row["BranchId"] != DBNull.Value)
                    _cboCurrentBranch.SelectedValue = Convert.ToInt32(row["BranchId"]);

                if (row.Table.Columns.Contains("ManufactureYear") && row["ManufactureYear"] != DBNull.Value)
                    _numManufactureYear.Value = Convert.ToDecimal(row["ManufactureYear"]);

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

                // Cargar bitácora histórica
                LoadUnitStatusHistory(unitId);
            }
        }

        private void LoadUnitStatusHistory(int unitId)
        {
            try
            {
                var historyTable = _machineryRepo.GetUnitStatusHistory(unitId);
                _dgvStatusHistory.DataSource = historyTable;

                if (_dgvStatusHistory.Columns.Contains("StatusHistoryId")) _dgvStatusHistory.Columns["StatusHistoryId"].HeaderText = "ID";
                if (_dgvStatusHistory.Columns.Contains("PreviousStatusName")) _dgvStatusHistory.Columns["PreviousStatusName"].HeaderText = "Estado Ant.";
                if (_dgvStatusHistory.Columns.Contains("NewStatusName")) _dgvStatusHistory.Columns["NewStatusName"].HeaderText = "Estado Nuevo";
                if (_dgvStatusHistory.Columns.Contains("HourMeterSnapshot")) _dgvStatusHistory.Columns["HourMeterSnapshot"].HeaderText = "Horómetro (h)";
                if (_dgvStatusHistory.Columns.Contains("ChangedByEmployeeName")) _dgvStatusHistory.Columns["ChangedByEmployeeName"].HeaderText = "Responsable";
                if (_dgvStatusHistory.Columns.Contains("ChangedAt")) _dgvStatusHistory.Columns["ChangedAt"].HeaderText = "Fecha / Hora";
                if (_dgvStatusHistory.Columns.Contains("ChangeReason")) _dgvStatusHistory.Columns["ChangeReason"].HeaderText = "Motivo de Transición";

                if (_dgvStatusHistory.Columns.Contains("UnitId")) _dgvStatusHistory.Columns["UnitId"].Visible = false;
                if (_dgvStatusHistory.Columns.Contains("UnitInternalCode")) _dgvStatusHistory.Columns["UnitInternalCode"].Visible = false;
                if (_dgvStatusHistory.Columns.Contains("SerialNumber")) _dgvStatusHistory.Columns["SerialNumber"].Visible = false;
                if (_dgvStatusHistory.Columns.Contains("PreviousStatusId")) _dgvStatusHistory.Columns["PreviousStatusId"].Visible = false;
                if (_dgvStatusHistory.Columns.Contains("NewStatusId")) _dgvStatusHistory.Columns["NewStatusId"].Visible = false;
                if (_dgvStatusHistory.Columns.Contains("ChangedByEmployeeId")) _dgvStatusHistory.Columns["ChangedByEmployeeId"].Visible = false;
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Historial de Estados de Unidad");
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
            _txtUnitInternalCode.Focus();
        }

        private void BtnSaveUnit_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!ValidationHelper.IsNotEmpty(_txtUnitInternalCode.Text))
                {
                    ErrorHandler.ShowWarning("El código interno de la unidad es obligatorio.", "Validación de Unidad");
                    _txtUnitInternalCode.Focus();
                    return;
                }

                if (!ValidationHelper.IsNotEmpty(_txtSerialNumber.Text))
                {
                    ErrorHandler.ShowWarning("El número de serie es obligatorio.", "Validación de Unidad");
                    _txtSerialNumber.Focus();
                    return;
                }

                if (_cboModel.SelectedValue == null || !int.TryParse(_cboModel.SelectedValue.ToString(), out int modelId) || modelId <= 0)
                {
                    ErrorHandler.ShowWarning("Seleccione el modelo correspondiente.", "Validación de Unidad");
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
                ErrorHandler.ShowInfo($"La unidad '{unit.UnitInternalCode}' (Serie: {unit.SerialNumber}) ha sido guardada exitosamente con ID {savedId}.", "Unidad Guardada");

                LoadData();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Guardar Unidad de Maquinaria");
            }
        }

        private void BtnAdjust_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!int.TryParse(_txtUnitId.Text, out int unitId) || unitId <= 0)
                {
                    ErrorHandler.ShowWarning("Seleccione una unidad existente de la grilla para ajustar o dar de baja.", "Ajuste Técnico");
                    return;
                }

                if (!PermissionGuardService.IsAdmin() && !PermissionGuardService.IsSupervisor())
                {
                    ErrorHandler.ShowWarning("Sólo administradores y supervisores pueden autorizar bajas técnicas o ajustes tarifarios.", "Permiso Denegado");
                    return;
                }

                // Cuadro de confirmación para Baja Técnica (Status 6 = Decommissioned / Fuera de Servicio)
                bool confirm = ErrorHandler.ConfirmAction(
                    $"¿Desea registrar la baja técnica justificada para la unidad '{_txtUnitInternalCode.Text}' (Serie: {_txtSerialNumber.Text}) mediante dbo.usp_MachineryRateOrDecommissionAdjust?",
                    "Confirmación de Baja Técnica");

                if (!confirm) return;

                int employeeId = SessionContext.CurrentEmployeeId > 0 ? SessionContext.CurrentEmployeeId : 1;
                string reason = $"Baja técnica autorizada por {SessionContext.CurrentFullName} ({SessionContext.CurrentRoleName}) por fin de vida útil y horómetro acumulado ({_numCurrentHourMeter.Value} h).";

                _machineryRepo.AdjustRateOrDecommission(
                    employeeId,
                    "DECOMMISSION",
                    modelId: null,
                    newDailyRate: null,
                    newHourlyRate: null,
                    unitId: unitId,
                    justificationReason: reason
                );

                ErrorHandler.ShowInfo("La unidad fue dada de baja técnica satisfactoriamente en la base de datos.", "Baja Técnica Exitosa");
                LoadData();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Ajuste Tarifario o Baja Técnica");
            }
        }
    }
}
