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
    /// Formulario maestro de especificaciones técnicas métricas (kg, m, L, km, h),
    /// composición de kits de obra y compatibilidad de aditamentos hidráulicos.
    /// </summary>
    public sealed class FrmMachineryModels : Form
    {
        private readonly MachineryRepository _machineryRepo;
        private readonly CatalogRepository _catalogRepo;

        // Pestaña 1: Catálogo Maestro de Modelos Métricos
        private ComboBox _cboFilterCategory = null!;
        private ComboBox _cboFilterBrand = null!;
        private TextBox _txtSearch = null!;
        private CheckBox _chkOnlyActive = null!;
        private Button _btnSearch = null!;
        private DataGridView _dgvModels = null!;

        // Editor de Modelo
        private TextBox _txtModelId = null!;
        private TextBox _txtModelCode = null!;
        private TextBox _txtModelName = null!;
        private ComboBox _cboCategory = null!;
        private ComboBox _cboBrand = null!;
        private ComboBox _cboPowerSource = null!;
        private NumericUpDown _numOperatingWeightKg = null!;
        private NumericUpDown _numLengthMeters = null!;
        private NumericUpDown _numWidthMeters = null!;
        private NumericUpDown _numHeightMeters = null!;
        private NumericUpDown _numFuelTankCapacityLiters = null!;
        private NumericUpDown _numMaxLoadCapacityKg = null!;
        private NumericUpDown _numMaxDiggingDepthMeters = null!;
        private NumericUpDown _numDailyRentalRate = null!;
        private NumericUpDown _numHourlyRentalRate = null!;
        private NumericUpDown _numSecurityDepositAmount = null!;
        private NumericUpDown _numMaintenanceIntervalHours = null!;
        private CheckBox _chkIsAttachmentOrKit = null!;
        private CheckBox _chkIsActive = null!;

        private Button _btnNewModel = null!;
        private Button _btnSaveModel = null!;
        private Button _btnExportModelsCsv = null!;

        // Pestaña 2: Composición de Paquetes y Kits (dbo.KitMachineryItems)
        private ComboBox _cboParentKitModel = null!;
        private DataGridView _dgvKitItems = null!;
        private ComboBox _cboComponentModel = null!;
        private NumericUpDown _numComponentQuantity = null!;
        private NumericUpDown _numBundleDiscountPercentage = null!;
        private CheckBox _chkIsMandatoryComponent = null!;
        private Button _btnAddKitItem = null!;
        private Button _btnDeleteKitItem = null!;
        private Button _btnExportKitCsv = null!;

        // Pestaña 3: Aditamentos Hidráulicos Compatibles (dbo.ModelCompatibleAttachments)
        private ComboBox _cboBaseModel = null!;
        private DataGridView _dgvCompatibleAttachments = null!;
        private ComboBox _cboAttachmentModel = null!;
        private NumericUpDown _numMaxHydraulicFlowLpm = null!;
        private NumericUpDown _numInstallationTimeMinutes = null!;
        private TextBox _txtSafetyNotes = null!;
        private CheckBox _chkIsVerified = null!;
        private Button _btnAddAttachment = null!;
        private Button _btnDeleteAttachment = null!;
        private Button _btnExportAttachmentsCsv = null!;

        public FrmMachineryModels(MachineryRepository? machineryRepo = null, CatalogRepository? catalogRepo = null)
        {
            _machineryRepo = machineryRepo ?? new MachineryRepository();
            _catalogRepo = catalogRepo ?? new CatalogRepository();

            InitializeComponent();
            ApplyPermissions();
            LoadCatalogs();
            LoadModelsData();
        }

        private void InitializeComponent()
        {
            Text = "Modelos de Maquinaria, Especificaciones Métricas (kg, m, L) y Kits — MachineryRentalDB";
            Size = new Size(1350, 850);
            MinimumSize = new Size(1150, 750);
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
                Text = "Catálogo Maestro de Modelos Métricos, Kits y Aditamentos",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 8)
            };

            var lblSubtitle = new Label
            {
                Text = "Especificaciones físicas y volumétricas en Sistema Métrico Decimal (kg, m, L, h), paquetes de obra y acoplamientos compatibles",
                ForeColor = Color.FromArgb(200, 220, 245),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                AutoSize = true,
                Location = new Point(18, 33)
            };

            headerPanel.Controls.Add(lblTitle);
            headerPanel.Controls.Add(lblSubtitle);

            // 2. TabControl Principal con 3 Pestañas
            var tabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Padding = new Point(14, 6)
            };

            var tabModels = new TabPage { Text = "Catálogo Maestro de Modelos Métricos", BackColor = GridViewStyler.CorporateSurfaceLight };
            var tabKits = new TabPage { Text = "Composición de Paquetes y Kits de Obra (N:M)", BackColor = GridViewStyler.CorporateSurfaceLight };
            var tabAttachments = new TabPage { Text = "Aditamentos Hidráulicos Compatibles (N:M)", BackColor = GridViewStyler.CorporateSurfaceLight };

            BuildModelsTab(tabModels);
            BuildKitsTab(tabKits);
            BuildAttachmentsTab(tabAttachments);

            tabControl.TabPages.Add(tabModels);
            tabControl.TabPages.Add(tabKits);
            tabControl.TabPages.Add(tabAttachments);

            tabControl.SelectedIndexChanged += (s, e) =>
            {
                if (tabControl.SelectedTab == tabKits) LoadKitItemsForSelectedParent();
                else if (tabControl.SelectedTab == tabAttachments) LoadAttachmentsForSelectedBase();
            };

            Controls.Add(tabControl);
            Controls.Add(headerPanel);
        }

        private void BuildModelsTab(TabPage page)
        {
            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 770,
                FixedPanel = FixedPanel.Panel2,
                Padding = new Padding(8)
            };

            // PANEL IZQUIERDO: Filtros y Grilla de Modelos
            var leftPanel = new Panel { Dock = DockStyle.Fill };

            var searchPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 4, 0, 4)
            };

            var lblCat = new Label { Text = "Categoría:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(2, 6, 4, 0), Font = new Font("Segoe UI", 8.75f, FontStyle.Bold) };
            _cboFilterCategory = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150, Anchor = AnchorStyles.Left };
            _cboFilterCategory.SelectedIndexChanged += (s, e) => LoadModelsData();

            var lblBrand = new Label { Text = "Marca:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(6, 6, 4, 0), Font = new Font("Segoe UI", 8.75f, FontStyle.Bold) };
            _cboFilterBrand = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130, Anchor = AnchorStyles.Left };
            _cboFilterBrand.SelectedIndexChanged += (s, e) => LoadModelsData();

            var lblSearch = new Label { Text = "Buscar:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(6, 6, 4, 0), Font = new Font("Segoe UI", 8.75f, FontStyle.Bold) };
            _txtSearch = new TextBox { Width = 140, Anchor = AnchorStyles.Left };
            _txtSearch.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) LoadModelsData(); };

            _chkOnlyActive = new CheckBox { Text = "Activos", AutoSize = true, Checked = false, Anchor = AnchorStyles.Left, Margin = new Padding(4, 6, 4, 0) };
            _chkOnlyActive.CheckedChanged += (s, e) => LoadModelsData();

            _btnSearch = GridViewStyler.CreateActionButton("Filtrar", GridViewStyler.CorporatePrimaryBlue, 75, 28);
            _btnSearch.Click += (s, e) => LoadModelsData();

            searchPanel.Controls.Add(lblCat);
            searchPanel.Controls.Add(_cboFilterCategory);
            searchPanel.Controls.Add(lblBrand);
            searchPanel.Controls.Add(_cboFilterBrand);
            searchPanel.Controls.Add(lblSearch);
            searchPanel.Controls.Add(_txtSearch);
            searchPanel.Controls.Add(_chkOnlyActive);
            searchPanel.Controls.Add(_btnSearch);

            _dgvModels = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvModels, readOnly: true);
            _dgvModels.SelectionChanged += DgvModels_SelectionChanged;

            leftPanel.Controls.Add(_dgvModels);
            leftPanel.Controls.Add(searchPanel);
            split.Panel1.Controls.Add(leftPanel);

            // PANEL DERECHO: Editor de Especificaciones Métricas
            var rightPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(6, 0, 0, 0)
            };

            var grpEditor = new GroupBox
            {
                Text = "Ficha Técnica y Tarifaria del Modelo",
                Dock = DockStyle.Top,
                Height = 610,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                ForeColor = GridViewStyler.CorporateDarkNavy,
                Padding = new Padding(10)
            };

            var layoutEditor = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 17,
                Padding = new Padding(4)
            };
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44f));
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56f));

            var lblId = new Label { Text = "ID Modelo:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _txtModelId = new TextBox { ReadOnly = true, BackColor = Color.FromArgb(235, 238, 242), Dock = DockStyle.Fill };

            var lblCode = new Label { Text = "Código *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _txtModelCode = new TextBox { MaxLength = 20, Dock = DockStyle.Fill };

            var lblName = new Label { Text = "Nombre Comercial *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _txtModelName = new TextBox { MaxLength = 100, Dock = DockStyle.Fill };

            var lblCategory = new Label { Text = "Categoría *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _cboCategory = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };

            var lblBrandSel = new Label { Text = "Marca *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _cboBrand = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };

            var lblPower = new Label { Text = "Fuente de Energía *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _cboPowerSource = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            _cboPowerSource.Items.AddRange(new object[] { "Diesel", "Gasolina", "Eléctrico", "Híbrido", "Gas LP", "Hidráulico" });
            _cboPowerSource.SelectedIndex = 0;

            var lblWeight = new Label { Text = "Peso Operativo (kg):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _numOperatingWeightKg = CreateMetricNumeric(0, 100000, 2, 500, 15000);

            var lblLength = new Label { Text = "Largo (m):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _numLengthMeters = CreateMetricNumeric(0, 50, 2, 0.5m, 6.5m);

            var lblWidth = new Label { Text = "Ancho (m):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _numWidthMeters = CreateMetricNumeric(0, 20, 2, 0.25m, 2.5m);

            var lblHeight = new Label { Text = "Alto (m):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _numHeightMeters = CreateMetricNumeric(0, 20, 2, 0.25m, 3.2m);

            var lblFuel = new Label { Text = "Tanque Combustible (L):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _numFuelTankCapacityLiters = CreateMetricNumeric(0, 2000, 2, 20, 250);

            var lblLoad = new Label { Text = "Carga Máxima (kg):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _numMaxLoadCapacityKg = CreateMetricNumeric(0, 100000, 2, 500, 5000);

            var lblDig = new Label { Text = "Profundidad Excav. (m):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _numMaxDiggingDepthMeters = CreateMetricNumeric(0, 30, 2, 0.5m, 0);

            var lblDaily = new Label { Text = "Tarifa Diaria ($ MXN):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _numDailyRentalRate = CreateMetricNumeric(0, 500000, 2, 200, 3500);

            var lblHourly = new Label { Text = "Tarifa Horaria ($ MXN):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _numHourlyRentalRate = CreateMetricNumeric(0, 50000, 2, 50, 450);

            var lblDeposit = new Label { Text = "Depósito Garantía ($):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _numSecurityDepositAmount = CreateMetricNumeric(0, 1000000, 2, 1000, 15000);

            var lblInterval = new Label { Text = "Intervalo Mtto (h):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.5f) };
            _numMaintenanceIntervalHours = CreateMetricNumeric(10, 2000, 2, 50, 250);

            layoutEditor.Controls.Add(lblId, 0, 0);
            layoutEditor.Controls.Add(_txtModelId, 1, 0);
            layoutEditor.Controls.Add(lblCode, 0, 1);
            layoutEditor.Controls.Add(_txtModelCode, 1, 1);
            layoutEditor.Controls.Add(lblName, 0, 2);
            layoutEditor.Controls.Add(_txtModelName, 1, 2);
            layoutEditor.Controls.Add(lblCategory, 0, 3);
            layoutEditor.Controls.Add(_cboCategory, 1, 3);
            layoutEditor.Controls.Add(lblBrandSel, 0, 4);
            layoutEditor.Controls.Add(_cboBrand, 1, 4);
            layoutEditor.Controls.Add(lblPower, 0, 5);
            layoutEditor.Controls.Add(_cboPowerSource, 1, 5);
            layoutEditor.Controls.Add(lblWeight, 0, 6);
            layoutEditor.Controls.Add(_numOperatingWeightKg, 1, 6);
            layoutEditor.Controls.Add(lblLength, 0, 7);
            layoutEditor.Controls.Add(_numLengthMeters, 1, 7);
            layoutEditor.Controls.Add(lblWidth, 0, 8);
            layoutEditor.Controls.Add(_numWidthMeters, 1, 8);
            layoutEditor.Controls.Add(lblHeight, 0, 9);
            layoutEditor.Controls.Add(_numHeightMeters, 1, 9);
            layoutEditor.Controls.Add(lblFuel, 0, 10);
            layoutEditor.Controls.Add(_numFuelTankCapacityLiters, 1, 10);
            layoutEditor.Controls.Add(lblLoad, 0, 11);
            layoutEditor.Controls.Add(_numMaxLoadCapacityKg, 1, 11);
            layoutEditor.Controls.Add(lblDig, 0, 12);
            layoutEditor.Controls.Add(_numMaxDiggingDepthMeters, 1, 12);
            layoutEditor.Controls.Add(lblDaily, 0, 13);
            layoutEditor.Controls.Add(_numDailyRentalRate, 1, 13);
            layoutEditor.Controls.Add(lblHourly, 0, 14);
            layoutEditor.Controls.Add(_numHourlyRentalRate, 1, 14);
            layoutEditor.Controls.Add(lblDeposit, 0, 15);
            layoutEditor.Controls.Add(_numSecurityDepositAmount, 1, 15);
            layoutEditor.Controls.Add(lblInterval, 0, 16);
            layoutEditor.Controls.Add(_numMaintenanceIntervalHours, 1, 16);

            grpEditor.Controls.Add(layoutEditor);

            // Botonera de Acciones
            var bottomActions = new Panel
            {
                Dock = DockStyle.Top,
                Height = 175,
                Padding = new Padding(0, 8, 0, 0)
            };

            var chkPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 32,
                FlowDirection = FlowDirection.LeftToRight
            };

            _chkIsAttachmentOrKit = new CheckBox
            {
                Text = "Es Aditamento o Kit de Obra",
                AutoSize = true,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 8.75f)
            };

            _chkIsActive = new CheckBox
            {
                Text = "Modelo Activo en Renta",
                AutoSize = true,
                Checked = true,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 8.75f)
            };

            chkPanel.Controls.Add(_chkIsAttachmentOrKit);
            chkPanel.Controls.Add(_chkIsActive);

            var actionFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 130,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(0, 6, 0, 0)
            };

            _btnNewModel = GridViewStyler.CreateActionButton("Nuevo / Limpiar", GridViewStyler.CorporatePrimaryBlue, 420, 30);
            _btnNewModel.Click += (s, e) => ClearModelEditor();

            _btnSaveModel = GridViewStyler.CreateActionButton("Guardar Modelo (usp_MachineryModelUpsert)", GridViewStyler.CorporateSuccessGreen, 420, 32);
            _btnSaveModel.Click += BtnSaveModel_Click;

            _btnExportModelsCsv = GridViewStyler.CreateActionButton("Exportar CSV", GridViewStyler.CorporateDarkNavy, 420, 30);
            _btnExportModelsCsv.Click += (s, e) => GridViewStyler.ExportDataGridViewToCsv(_dgvModels, "Modelos_Maquinaria.csv");

            actionFlow.Controls.Add(_btnNewModel);
            actionFlow.Controls.Add(_btnSaveModel);
            actionFlow.Controls.Add(_btnExportModelsCsv);

            bottomActions.Controls.Add(actionFlow);
            bottomActions.Controls.Add(chkPanel);

            rightPanel.Controls.Add(bottomActions);
            rightPanel.Controls.Add(grpEditor);
            split.Panel2.Controls.Add(rightPanel);

            page.Controls.Add(split);
        }

        private static NumericUpDown CreateMetricNumeric(decimal min, decimal max, int decimals, decimal increment, decimal defaultValue)
        {
            return new NumericUpDown
            {
                Minimum = min,
                Maximum = max,
                DecimalPlaces = decimals,
                Increment = increment,
                Dock = DockStyle.Fill,
                Value = defaultValue
            };
        }

        private void BuildKitsTab(TabPage page)
        {
            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 770,
                FixedPanel = FixedPanel.Panel2,
                Padding = new Padding(8)
            };

            // PANEL IZQUIERDO: Selector de Kit y Grilla de Componentes
            var leftPanel = new Panel { Dock = DockStyle.Fill };

            var topSelector = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 4, 0, 4)
            };

            var lblParent = new Label
            {
                Text = "Kit / Paquete Principal:",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(2, 6, 4, 0),
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold)
            };

            _cboParentKitModel = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 380,
                Anchor = AnchorStyles.Left
            };
            _cboParentKitModel.SelectedIndexChanged += (s, e) => LoadKitItemsForSelectedParent();

            var btnReloadKit = GridViewStyler.CreateActionButton("Actualizar", GridViewStyler.CorporatePrimaryBlue, 110, 28);
            btnReloadKit.Click += (s, e) => LoadKitItemsForSelectedParent();

            topSelector.Controls.Add(lblParent);
            topSelector.Controls.Add(_cboParentKitModel);
            topSelector.Controls.Add(btnReloadKit);

            _dgvKitItems = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvKitItems, readOnly: true);

            leftPanel.Controls.Add(_dgvKitItems);
            leftPanel.Controls.Add(topSelector);
            split.Panel1.Controls.Add(leftPanel);

            // PANEL DERECHO: Agregar Componente al Kit
            var rightPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(6, 0, 0, 0)
            };

            var grpAddKit = new GroupBox
            {
                Text = "Agregar Componente al Kit de Obra",
                Dock = DockStyle.Top,
                Height = 310,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                ForeColor = GridViewStyler.CorporateDarkNavy,
                Padding = new Padding(12)
            };

            var layoutKit = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 4,
                Padding = new Padding(4)
            };
            layoutKit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));
            layoutKit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));

            var lblComp = new Label { Text = "Modelo Componente *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _cboComponentModel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };

            var lblQty = new Label { Text = "Cantidad *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _numComponentQuantity = new NumericUpDown { Minimum = 1, Maximum = 50, DecimalPlaces = 0, Increment = 1, Value = 1, Dock = DockStyle.Fill };

            var lblKitDiscount = new Label { Text = "Descuento Paquete (%):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _numBundleDiscountPercentage = new NumericUpDown { Minimum = 0, Maximum = 30, DecimalPlaces = 2, Increment = 0.5m, Value = 10m, Dock = DockStyle.Fill };

            _chkIsMandatoryComponent = new CheckBox
            {
                Text = "Componente Obligatorio en el Paquete",
                AutoSize = true,
                Checked = true,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 8.75f)
            };

            layoutKit.Controls.Add(lblComp, 0, 0);
            layoutKit.Controls.Add(_cboComponentModel, 1, 0);
            layoutKit.Controls.Add(lblQty, 0, 1);
            layoutKit.Controls.Add(_numComponentQuantity, 1, 1);
            layoutKit.Controls.Add(lblKitDiscount, 0, 2);
            layoutKit.Controls.Add(_numBundleDiscountPercentage, 1, 2);
            layoutKit.Controls.Add(_chkIsMandatoryComponent, 1, 3);

            grpAddKit.Controls.Add(layoutKit);

            var actionFlowKit = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 145,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(0, 8, 0, 0)
            };

            _btnAddKitItem = GridViewStyler.CreateActionButton("Agregar Componente al Kit", GridViewStyler.CorporateSuccessGreen, 420, 32);
            _btnAddKitItem.Click += BtnAddKitItem_Click;

            _btnDeleteKitItem = GridViewStyler.CreateActionButton("Quitar Componente Seleccionado", GridViewStyler.CorporateDangerRed, 420, 30);
            _btnDeleteKitItem.Click += BtnDeleteKitItem_Click;

            _btnExportKitCsv = GridViewStyler.CreateActionButton("Exportar Componentes CSV", GridViewStyler.CorporateDarkNavy, 420, 30);
            _btnExportKitCsv.Click += (s, e) => GridViewStyler.ExportDataGridViewToCsv(_dgvKitItems, "Componentes_Kit_Maquinaria.csv");

            actionFlowKit.Controls.Add(_btnAddKitItem);
            actionFlowKit.Controls.Add(_btnDeleteKitItem);
            actionFlowKit.Controls.Add(_btnExportKitCsv);

            rightPanel.Controls.Add(actionFlowKit);
            rightPanel.Controls.Add(grpAddKit);
            split.Panel2.Controls.Add(rightPanel);

            page.Controls.Add(split);
        }

        private void BuildAttachmentsTab(TabPage page)
        {
            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 770,
                FixedPanel = FixedPanel.Panel2,
                Padding = new Padding(8)
            };

            // PANEL IZQUIERDO: Selector de Maquinaria Base y Grilla de Aditamentos Compatibles
            var leftPanel = new Panel { Dock = DockStyle.Fill };

            var topSelector = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 4, 0, 4)
            };

            var lblBase = new Label
            {
                Text = "Máquina Base (Excavadora / Retro):",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(2, 6, 4, 0),
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold)
            };

            _cboBaseModel = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 350,
                Anchor = AnchorStyles.Left
            };
            _cboBaseModel.SelectedIndexChanged += (s, e) => LoadAttachmentsForSelectedBase();

            var btnReloadAtt = GridViewStyler.CreateActionButton("Actualizar", GridViewStyler.CorporatePrimaryBlue, 110, 28);
            btnReloadAtt.Click += (s, e) => LoadAttachmentsForSelectedBase();

            topSelector.Controls.Add(lblBase);
            topSelector.Controls.Add(_cboBaseModel);
            topSelector.Controls.Add(btnReloadAtt);

            _dgvCompatibleAttachments = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvCompatibleAttachments, readOnly: true);

            leftPanel.Controls.Add(_dgvCompatibleAttachments);
            leftPanel.Controls.Add(topSelector);
            split.Panel1.Controls.Add(leftPanel);

            // PANEL DERECHO: Editor de Compatibilidad de Aditamento
            var rightPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(6, 0, 0, 0)
            };

            var grpAtt = new GroupBox
            {
                Text = "Asociar Aditamento Hidráulico",
                Dock = DockStyle.Top,
                Height = 350,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                ForeColor = GridViewStyler.CorporateDarkNavy,
                Padding = new Padding(12)
            };

            var layoutAtt = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 5,
                Padding = new Padding(4)
            };
            layoutAtt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));
            layoutAtt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));

            var lblAttModel = new Label { Text = "Aditamento *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _cboAttachmentModel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };

            var lblFlow = new Label { Text = "Flujo Hidráulico (L/min):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _numMaxHydraulicFlowLpm = new NumericUpDown { Minimum = 0, Maximum = 1000, DecimalPlaces = 2, Increment = 10, Value = 120m, Dock = DockStyle.Fill };

            var lblTime = new Label { Text = "Tiempo Montaje (min):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _numInstallationTimeMinutes = new NumericUpDown { Minimum = 0, Maximum = 480, DecimalPlaces = 0, Increment = 5, Value = 45m, Dock = DockStyle.Fill };

            var lblNotes = new Label { Text = "Notas de Seguridad:", AutoSize = true, Anchor = AnchorStyles.Top, Font = new Font("Segoe UI", 8.75f) };
            _txtSafetyNotes = new TextBox { Multiline = true, Height = 55, MaxLength = 250, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical };

            _chkIsVerified = new CheckBox
            {
                Text = "Compatibilidad y Acople Verificados por Taller",
                AutoSize = true,
                Checked = true,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 8.75f)
            };

            layoutAtt.Controls.Add(lblAttModel, 0, 0);
            layoutAtt.Controls.Add(_cboAttachmentModel, 1, 0);
            layoutAtt.Controls.Add(lblFlow, 0, 1);
            layoutAtt.Controls.Add(_numMaxHydraulicFlowLpm, 1, 1);
            layoutAtt.Controls.Add(lblTime, 0, 2);
            layoutAtt.Controls.Add(_numInstallationTimeMinutes, 1, 2);
            layoutAtt.Controls.Add(lblNotes, 0, 3);
            layoutAtt.Controls.Add(_txtSafetyNotes, 1, 3);
            layoutAtt.Controls.Add(_chkIsVerified, 1, 4);

            grpAtt.Controls.Add(layoutAtt);

            var actionFlowAtt = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 145,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(0, 8, 0, 0)
            };

            _btnAddAttachment = GridViewStyler.CreateActionButton("Asociar Aditamento Compatible", GridViewStyler.CorporateSuccessGreen, 420, 32);
            _btnAddAttachment.Click += BtnAddAttachment_Click;

            _btnDeleteAttachment = GridViewStyler.CreateActionButton("Eliminar Compatibilidad", GridViewStyler.CorporateDangerRed, 420, 30);
            _btnDeleteAttachment.Click += BtnDeleteAttachment_Click;

            _btnExportAttachmentsCsv = GridViewStyler.CreateActionButton("Exportar Compatibilidades CSV", GridViewStyler.CorporateDarkNavy, 420, 30);
            _btnExportAttachmentsCsv.Click += (s, e) => GridViewStyler.ExportDataGridViewToCsv(_dgvCompatibleAttachments, "Compatibilidad_Aditamentos.csv");

            actionFlowAtt.Controls.Add(_btnAddAttachment);
            actionFlowAtt.Controls.Add(_btnDeleteAttachment);
            actionFlowAtt.Controls.Add(_btnExportAttachmentsCsv);

            rightPanel.Controls.Add(actionFlowAtt);
            rightPanel.Controls.Add(grpAtt);
            split.Panel2.Controls.Add(rightPanel);

            page.Controls.Add(split);
        }

        private void ApplyPermissions()
        {
            PermissionGuardService.ApplyCrudPermissions(_btnSaveModel, null, allowOperatorWrite: true);
            bool canManage = PermissionGuardService.IsAdmin() || PermissionGuardService.IsSupervisor();
            _btnAddKitItem.Enabled = canManage;
            _btnDeleteKitItem.Enabled = PermissionGuardService.IsAdmin();
            _btnAddAttachment.Enabled = canManage;
            _btnDeleteAttachment.Enabled = PermissionGuardService.IsAdmin();
        }

        private void LoadCatalogs()
        {
            try
            {
                var dtCategories = _catalogRepo.GetCategories(onlyActive: true);
                _cboCategory.DataSource = dtCategories.Copy();
                _cboCategory.DisplayMember = "CategoryName";
                _cboCategory.ValueMember = "CategoryId";

                var dtCatFilter = dtCategories.Copy();
                var allCat = dtCatFilter.NewRow();
                allCat["CategoryId"] = 0;
                allCat["CategoryName"] = "(Todas las Categorías)";
                dtCatFilter.Rows.InsertAt(allCat, 0);
                _cboFilterCategory.DataSource = dtCatFilter;
                _cboFilterCategory.DisplayMember = "CategoryName";
                _cboFilterCategory.ValueMember = "CategoryId";
                _cboFilterCategory.SelectedIndex = 0;

                var dtBrands = _catalogRepo.GetBrands(onlyActive: true);
                _cboBrand.DataSource = dtBrands.Copy();
                _cboBrand.DisplayMember = "BrandName";
                _cboBrand.ValueMember = "BrandId";

                var dtBrandFilter = dtBrands.Copy();
                var allBrand = dtBrandFilter.NewRow();
                allBrand["BrandId"] = 0;
                allBrand["BrandName"] = "(Todas las Marcas)";
                dtBrandFilter.Rows.InsertAt(allBrand, 0);
                _cboFilterBrand.DataSource = dtBrandFilter;
                _cboFilterBrand.DisplayMember = "BrandName";
                _cboFilterBrand.ValueMember = "BrandId";
                _cboFilterBrand.SelectedIndex = 0;

                // Cargar listas para combos de kits y aditamentos
                ReloadModelsListCombos();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Catálogos de Modelos");
            }
        }

        private void ReloadModelsListCombos()
        {
            try
            {
                var dtModels = _machineryRepo.GetMachineryModels(onlyActive: true);

                // Combo Kit padre
                _cboParentKitModel.DataSource = dtModels.Copy();
                _cboParentKitModel.DisplayMember = "ModelName";
                _cboParentKitModel.ValueMember = "ModelId";

                // Combo Componente
                _cboComponentModel.DataSource = dtModels.Copy();
                _cboComponentModel.DisplayMember = "ModelName";
                _cboComponentModel.ValueMember = "ModelId";

                // Combo Máquina Base
                _cboBaseModel.DataSource = dtModels.Copy();
                _cboBaseModel.DisplayMember = "ModelName";
                _cboBaseModel.ValueMember = "ModelId";

                // Combo Aditamento
                _cboAttachmentModel.DataSource = dtModels.Copy();
                _cboAttachmentModel.DisplayMember = "ModelName";
                _cboAttachmentModel.ValueMember = "ModelId";
            }
            catch
            {
                // Silencioso antes de cargar datos completos
            }
        }

        private void LoadModelsData()
        {
            try
            {
                Cursor = Cursors.WaitCursor;

                int? catId = _cboFilterCategory.SelectedValue != null && int.TryParse(_cboFilterCategory.SelectedValue.ToString(), out int cId) && cId > 0 ? cId : null;
                int? brandId = _cboFilterBrand.SelectedValue != null && int.TryParse(_cboFilterBrand.SelectedValue.ToString(), out int bId) && bId > 0 ? bId : null;
                bool? onlyActive = _chkOnlyActive.Checked ? true : null;

                var table = _machineryRepo.GetMachineryModels(catId, brandId, _txtSearch.Text, onlyActive);
                _dgvModels.DataSource = table;

                if (_dgvModels.Columns.Contains("ModelId")) _dgvModels.Columns["ModelId"].HeaderText = "ID";
                if (_dgvModels.Columns.Contains("ModelCode")) _dgvModels.Columns["ModelCode"].HeaderText = "Código";
                if (_dgvModels.Columns.Contains("ModelName")) _dgvModels.Columns["ModelName"].HeaderText = "Modelo";
                if (_dgvModels.Columns.Contains("CategoryName")) _dgvModels.Columns["CategoryName"].HeaderText = "Categoría";
                if (_dgvModels.Columns.Contains("BrandName")) _dgvModels.Columns["BrandName"].HeaderText = "Marca";
                if (_dgvModels.Columns.Contains("PowerSource")) _dgvModels.Columns["PowerSource"].HeaderText = "Energía";
                if (_dgvModels.Columns.Contains("OperatingWeightKg")) _dgvModels.Columns["OperatingWeightKg"].HeaderText = "Peso (kg)";
                if (_dgvModels.Columns.Contains("DailyRentalRate")) _dgvModels.Columns["DailyRentalRate"].HeaderText = "Tarifa Día ($)";
                if (_dgvModels.Columns.Contains("HourlyRentalRate")) _dgvModels.Columns["HourlyRentalRate"].HeaderText = "Tarifa Hora ($)";
                if (_dgvModels.Columns.Contains("SecurityDepositAmount")) _dgvModels.Columns["SecurityDepositAmount"].HeaderText = "Depósito ($)";
                if (_dgvModels.Columns.Contains("IsActive")) _dgvModels.Columns["IsActive"].HeaderText = "Activo";

                // Ocultar columnas detalladas en la grilla principal
                if (_dgvModels.Columns.Contains("CategoryId")) _dgvModels.Columns["CategoryId"].Visible = false;
                if (_dgvModels.Columns.Contains("BrandId")) _dgvModels.Columns["BrandId"].Visible = false;
                if (_dgvModels.Columns.Contains("LengthMeters")) _dgvModels.Columns["LengthMeters"].Visible = false;
                if (_dgvModels.Columns.Contains("WidthMeters")) _dgvModels.Columns["WidthMeters"].Visible = false;
                if (_dgvModels.Columns.Contains("HeightMeters")) _dgvModels.Columns["HeightMeters"].Visible = false;
                if (_dgvModels.Columns.Contains("FuelTankCapacityLiters")) _dgvModels.Columns["FuelTankCapacityLiters"].Visible = false;
                if (_dgvModels.Columns.Contains("MaxLoadCapacityKg")) _dgvModels.Columns["MaxLoadCapacityKg"].Visible = false;
                if (_dgvModels.Columns.Contains("MaxDiggingDepthMeters")) _dgvModels.Columns["MaxDiggingDepthMeters"].Visible = false;
                if (_dgvModels.Columns.Contains("MaintenanceIntervalHours")) _dgvModels.Columns["MaintenanceIntervalHours"].Visible = false;
                if (_dgvModels.Columns.Contains("IsAttachmentOrKit")) _dgvModels.Columns["IsAttachmentOrKit"].Visible = false;
                if (_dgvModels.Columns.Contains("CreatedAt")) _dgvModels.Columns["CreatedAt"].Visible = false;

                if (table.Rows.Count > 0)
                {
                    _dgvModels.Rows[0].Selected = true;
                    DgvModels_SelectionChanged(null, EventArgs.Empty);
                }
                else
                {
                    ClearModelEditor();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Modelos de Maquinaria");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void DgvModels_SelectionChanged(object? sender, EventArgs e)
        {
            if (_dgvModels.CurrentRow == null || _dgvModels.CurrentRow.DataBoundItem == null)
                return;

            if (_dgvModels.CurrentRow.DataBoundItem is DataRowView rowView)
            {
                var row = rowView.Row;
                int modelId = Convert.ToInt32(row["ModelId"]);
                _txtModelId.Text = modelId.ToString();
                _txtModelCode.Text = row["ModelCode"].ToString();
                _txtModelName.Text = row["ModelName"].ToString();

                if (row["CategoryId"] != DBNull.Value) _cboCategory.SelectedValue = Convert.ToInt32(row["CategoryId"]);
                if (row["BrandId"] != DBNull.Value) _cboBrand.SelectedValue = Convert.ToInt32(row["BrandId"]);

                string power = row["PowerSource"].ToString() ?? "Diesel";
                int idxPower = _cboPowerSource.Items.IndexOf(power);
                _cboPowerSource.SelectedIndex = idxPower >= 0 ? idxPower : 0;

                _numOperatingWeightKg.Value = row["OperatingWeightKg"] != DBNull.Value ? Convert.ToDecimal(row["OperatingWeightKg"]) : 0m;
                _numLengthMeters.Value = row["LengthMeters"] != DBNull.Value ? Convert.ToDecimal(row["LengthMeters"]) : 0m;
                _numWidthMeters.Value = row["WidthMeters"] != DBNull.Value ? Convert.ToDecimal(row["WidthMeters"]) : 0m;
                _numHeightMeters.Value = row["HeightMeters"] != DBNull.Value ? Convert.ToDecimal(row["HeightMeters"]) : 0m;
                _numFuelTankCapacityLiters.Value = row["FuelTankCapacityLiters"] != DBNull.Value ? Convert.ToDecimal(row["FuelTankCapacityLiters"]) : 0m;
                _numMaxLoadCapacityKg.Value = row["MaxLoadCapacityKg"] != DBNull.Value ? Convert.ToDecimal(row["MaxLoadCapacityKg"]) : 0m;
                _numMaxDiggingDepthMeters.Value = row["MaxDiggingDepthMeters"] != DBNull.Value ? Convert.ToDecimal(row["MaxDiggingDepthMeters"]) : 0m;
                _numDailyRentalRate.Value = row["DailyRentalRate"] != DBNull.Value ? Convert.ToDecimal(row["DailyRentalRate"]) : 0m;
                _numHourlyRentalRate.Value = row["HourlyRentalRate"] != DBNull.Value ? Convert.ToDecimal(row["HourlyRentalRate"]) : 0m;
                _numSecurityDepositAmount.Value = row["SecurityDepositAmount"] != DBNull.Value ? Convert.ToDecimal(row["SecurityDepositAmount"]) : 0m;
                _numMaintenanceIntervalHours.Value = row["MaintenanceIntervalHours"] != DBNull.Value ? Convert.ToDecimal(row["MaintenanceIntervalHours"]) : 250m;

                _chkIsAttachmentOrKit.Checked = row["IsAttachmentOrKit"] != DBNull.Value && Convert.ToBoolean(row["IsAttachmentOrKit"]);
                _chkIsActive.Checked = row["IsActive"] != DBNull.Value && Convert.ToBoolean(row["IsActive"]);

                // Preseleccionar en las pestañas de Kits y Aditamentos si aplica
                if (_cboParentKitModel.Items.Count > 0) _cboParentKitModel.SelectedValue = modelId;
                if (_cboBaseModel.Items.Count > 0) _cboBaseModel.SelectedValue = modelId;
            }
        }

        private void ClearModelEditor()
        {
            _txtModelId.Text = string.Empty;
            _txtModelCode.Text = string.Empty;
            _txtModelName.Text = string.Empty;
            if (_cboCategory.Items.Count > 0) _cboCategory.SelectedIndex = 0;
            if (_cboBrand.Items.Count > 0) _cboBrand.SelectedIndex = 0;
            _cboPowerSource.SelectedIndex = 0;
            _numOperatingWeightKg.Value = 15000m;
            _numLengthMeters.Value = 6.5m;
            _numWidthMeters.Value = 2.5m;
            _numHeightMeters.Value = 3.2m;
            _numFuelTankCapacityLiters.Value = 250m;
            _numMaxLoadCapacityKg.Value = 5000m;
            _numMaxDiggingDepthMeters.Value = 0m;
            _numDailyRentalRate.Value = 3500m;
            _numHourlyRentalRate.Value = 450m;
            _numSecurityDepositAmount.Value = 15000m;
            _numMaintenanceIntervalHours.Value = 250m;
            _chkIsAttachmentOrKit.Checked = false;
            _chkIsActive.Checked = true;
            _txtModelCode.Focus();
        }

        private void BtnSaveModel_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!ValidationHelper.IsNotEmpty(_txtModelCode.Text))
                {
                    ErrorHandler.ShowWarning("El código del modelo es obligatorio.", "Validación de Modelo");
                    _txtModelCode.Focus();
                    return;
                }

                if (!ValidationHelper.IsNotEmpty(_txtModelName.Text))
                {
                    ErrorHandler.ShowWarning("El nombre del modelo es obligatorio.", "Validación de Modelo");
                    _txtModelName.Focus();
                    return;
                }

                if (_numOperatingWeightKg.Value <= 0)
                {
                    ErrorHandler.ShowWarning("El peso operativo (kg) debe ser estrictamente positivo.", "Validación Métrica");
                    _numOperatingWeightKg.Focus();
                    return;
                }

                if (_numDailyRentalRate.Value <= 0)
                {
                    ErrorHandler.ShowWarning("La tarifa de renta diaria debe ser estrictamente positiva.", "Validación Tarifaria");
                    _numDailyRentalRate.Focus();
                    return;
                }

                int? modelId = int.TryParse(_txtModelId.Text, out int id) && id > 0 ? id : null;
                int categoryId = _cboCategory.SelectedValue != null && int.TryParse(_cboCategory.SelectedValue.ToString(), out int cId) ? cId : 1;
                int brandId = _cboBrand.SelectedValue != null && int.TryParse(_cboBrand.SelectedValue.ToString(), out int bId) ? bId : 1;

                var spec = new MachineryModelSpec
                {
                    ModelId = modelId,
                    ModelCode = _txtModelCode.Text.Trim().ToUpperInvariant(),
                    ModelName = _txtModelName.Text.Trim(),
                    CategoryId = categoryId,
                    BrandId = brandId,
                    PowerSource = _cboPowerSource.SelectedItem?.ToString() ?? "Diesel",
                    OperatingWeightKg = _numOperatingWeightKg.Value,
                    LengthMeters = _numLengthMeters.Value,
                    WidthMeters = _numWidthMeters.Value,
                    HeightMeters = _numHeightMeters.Value,
                    FuelTankCapacityLiters = _numFuelTankCapacityLiters.Value,
                    MaxLoadCapacityKg = _numMaxLoadCapacityKg.Value,
                    MaxDiggingDepthMeters = _numMaxDiggingDepthMeters.Value > 0 ? _numMaxDiggingDepthMeters.Value : null,
                    DailyRentalRate = _numDailyRentalRate.Value,
                    HourlyRentalRate = _numHourlyRentalRate.Value,
                    SecurityDepositAmount = _numSecurityDepositAmount.Value,
                    MaintenanceIntervalHours = _numMaintenanceIntervalHours.Value,
                    IsAttachmentOrKit = _chkIsAttachmentOrKit.Checked,
                    IsActive = _chkIsActive.Checked
                };

                int savedId = _machineryRepo.UpsertMachineryModel(spec);
                ErrorHandler.ShowInfo($"El modelo '{spec.ModelName}' ({spec.ModelCode}) ha sido guardado exitosamente con ID {savedId}.", "Modelo Guardado");

                ReloadModelsListCombos();
                LoadModelsData();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Guardar Modelo de Maquinaria");
            }
        }

        private void LoadKitItemsForSelectedParent()
        {
            try
            {
                int? parentId = _cboParentKitModel.SelectedValue != null && int.TryParse(_cboParentKitModel.SelectedValue.ToString(), out int pId) && pId > 0 ? pId : null;

                var table = _machineryRepo.GetKitMachineryItems(parentId);
                _dgvKitItems.DataSource = table;

                if (_dgvKitItems.Columns.Contains("KitItemId")) _dgvKitItems.Columns["KitItemId"].HeaderText = "ID Enlace";
                if (_dgvKitItems.Columns.Contains("KitModelName")) _dgvKitItems.Columns["KitModelName"].HeaderText = "Kit / Paquete";
                if (_dgvKitItems.Columns.Contains("ComponentModelCode")) _dgvKitItems.Columns["ComponentModelCode"].HeaderText = "Cód. Comp";
                if (_dgvKitItems.Columns.Contains("ComponentModelName")) _dgvKitItems.Columns["ComponentModelName"].HeaderText = "Componente";
                if (_dgvKitItems.Columns.Contains("ComponentQuantity")) _dgvKitItems.Columns["ComponentQuantity"].HeaderText = "Cantidad";
                if (_dgvKitItems.Columns.Contains("BundleDiscountPercentage")) _dgvKitItems.Columns["BundleDiscountPercentage"].HeaderText = "Desc. Kit (%)";
                if (_dgvKitItems.Columns.Contains("IsMandatoryComponent")) _dgvKitItems.Columns["IsMandatoryComponent"].HeaderText = "Obligatorio";

                if (_dgvKitItems.Columns.Contains("KitModelId")) _dgvKitItems.Columns["KitModelId"].Visible = false;
                if (_dgvKitItems.Columns.Contains("KitModelCode")) _dgvKitItems.Columns["KitModelCode"].Visible = false;
                if (_dgvKitItems.Columns.Contains("ComponentModelId")) _dgvKitItems.Columns["ComponentModelId"].Visible = false;
                if (_dgvKitItems.Columns.Contains("CreatedAt")) _dgvKitItems.Columns["CreatedAt"].Visible = false;
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Componentes de Kit");
            }
        }

        private void BtnAddKitItem_Click(object? sender, EventArgs e)
        {
            try
            {
                if (_cboParentKitModel.SelectedValue == null || !int.TryParse(_cboParentKitModel.SelectedValue.ToString(), out int parentId) || parentId <= 0)
                {
                    ErrorHandler.ShowWarning("Seleccione el modelo que funge como Kit principal.", "Validación de Kit");
                    return;
                }

                if (_cboComponentModel.SelectedValue == null || !int.TryParse(_cboComponentModel.SelectedValue.ToString(), out int compId) || compId <= 0)
                {
                    ErrorHandler.ShowWarning("Seleccione el modelo componente que integrará el Kit.", "Validación de Kit");
                    return;
                }

                if (parentId == compId)
                {
                    ErrorHandler.ShowWarning("Un modelo no puede agregarse a sí mismo como componente.", "Validación de Kit");
                    return;
                }

                int qty = Convert.ToInt32(_numComponentQuantity.Value);
                decimal discount = _numBundleDiscountPercentage.Value;
                bool isMandatory = _chkIsMandatoryComponent.Checked;

                int kitItemId = _machineryRepo.AddKitMachineryItem(parentId, compId, qty, discount, isMandatory);
                ErrorHandler.ShowInfo($"Componente agregado exitosamente al kit con ID de enlace {kitItemId}.", "Kit Actualizado");

                LoadKitItemsForSelectedParent();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Agregar Componente al Kit");
            }
        }

        private void BtnDeleteKitItem_Click(object? sender, EventArgs e)
        {
            try
            {
                if (_dgvKitItems.CurrentRow?.DataBoundItem is not DataRowView rowView)
                {
                    ErrorHandler.ShowWarning("Seleccione un componente de la grilla para eliminar.", "Quitar Componente");
                    return;
                }

                int kitItemId = Convert.ToInt32(rowView.Row["KitItemId"]);
                string compName = rowView.Row["ComponentModelName"].ToString() ?? "Componente";

                bool confirm = ErrorHandler.ConfirmAction(
                    $"¿Está seguro de remover '{compName}' del paquete?",
                    "Confirmar Eliminación de Componente");

                if (!confirm) return;

                int affected = _machineryRepo.DeleteKitMachineryItem(kitItemId);
                if (affected > 0)
                {
                    ErrorHandler.ShowInfo("Componente removido exitosamente del paquete.", "Componente Removido");
                    LoadKitItemsForSelectedParent();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Eliminación de Componente de Kit");
            }
        }

        private void LoadAttachmentsForSelectedBase()
        {
            try
            {
                int? baseId = _cboBaseModel.SelectedValue != null && int.TryParse(_cboBaseModel.SelectedValue.ToString(), out int bId) && bId > 0 ? bId : null;

                var table = _machineryRepo.GetModelCompatibleAttachments(baseId);
                _dgvCompatibleAttachments.DataSource = table;

                if (_dgvCompatibleAttachments.Columns.Contains("CompatibilityId")) _dgvCompatibleAttachments.Columns["CompatibilityId"].HeaderText = "ID Enlace";
                if (_dgvCompatibleAttachments.Columns.Contains("BaseModelName")) _dgvCompatibleAttachments.Columns["BaseModelName"].HeaderText = "Máquina Base";
                if (_dgvCompatibleAttachments.Columns.Contains("AttachmentModelCode")) _dgvCompatibleAttachments.Columns["AttachmentModelCode"].HeaderText = "Cód. Aditamento";
                if (_dgvCompatibleAttachments.Columns.Contains("AttachmentModelName")) _dgvCompatibleAttachments.Columns["AttachmentModelName"].HeaderText = "Aditamento";
                if (_dgvCompatibleAttachments.Columns.Contains("MaxHydraulicFlowLitersPerMin")) _dgvCompatibleAttachments.Columns["MaxHydraulicFlowLitersPerMin"].HeaderText = "Flujo (L/min)";
                if (_dgvCompatibleAttachments.Columns.Contains("InstallationTimeMinutes")) _dgvCompatibleAttachments.Columns["InstallationTimeMinutes"].HeaderText = "Montaje (min)";
                if (_dgvCompatibleAttachments.Columns.Contains("IsVerified")) _dgvCompatibleAttachments.Columns["IsVerified"].HeaderText = "Verificado";
                if (_dgvCompatibleAttachments.Columns.Contains("SafetyNotes")) _dgvCompatibleAttachments.Columns["SafetyNotes"].HeaderText = "Notas de Seguridad";

                if (_dgvCompatibleAttachments.Columns.Contains("BaseModelId")) _dgvCompatibleAttachments.Columns["BaseModelId"].Visible = false;
                if (_dgvCompatibleAttachments.Columns.Contains("BaseModelCode")) _dgvCompatibleAttachments.Columns["BaseModelCode"].Visible = false;
                if (_dgvCompatibleAttachments.Columns.Contains("AttachmentModelId")) _dgvCompatibleAttachments.Columns["AttachmentModelId"].Visible = false;
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Aditamentos Compatibles");
            }
        }

        private void BtnAddAttachment_Click(object? sender, EventArgs e)
        {
            try
            {
                if (_cboBaseModel.SelectedValue == null || !int.TryParse(_cboBaseModel.SelectedValue.ToString(), out int baseId) || baseId <= 0)
                {
                    ErrorHandler.ShowWarning("Seleccione el modelo de máquina base.", "Validación de Compatibilidad");
                    return;
                }

                if (_cboAttachmentModel.SelectedValue == null || !int.TryParse(_cboAttachmentModel.SelectedValue.ToString(), out int attId) || attId <= 0)
                {
                    ErrorHandler.ShowWarning("Seleccione el aditamento a asociar.", "Validación de Compatibilidad");
                    return;
                }

                if (baseId == attId)
                {
                    ErrorHandler.ShowWarning("Una máquina no puede ser aditamento de sí misma.", "Validación de Compatibilidad");
                    return;
                }

                decimal flow = _numMaxHydraulicFlowLpm.Value;
                int time = Convert.ToInt32(_numInstallationTimeMinutes.Value);
                string notes = _txtSafetyNotes.Text;
                bool verified = _chkIsVerified.Checked;

                int compatId = _machineryRepo.AddModelCompatibleAttachment(baseId, attId, flow, time, notes, verified);
                ErrorHandler.ShowInfo($"Compatibilidad de aditamento registrada con ID {compatId}.", "Compatibilidad Registrada");

                LoadAttachmentsForSelectedBase();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Asociar Aditamento Compatible");
            }
        }

        private void BtnDeleteAttachment_Click(object? sender, EventArgs e)
        {
            try
            {
                if (_dgvCompatibleAttachments.CurrentRow?.DataBoundItem is not DataRowView rowView)
                {
                    ErrorHandler.ShowWarning("Seleccione un registro de la grilla para eliminar la compatibilidad.", "Eliminar Compatibilidad");
                    return;
                }

                int compatId = Convert.ToInt32(rowView.Row["CompatibilityId"]);
                string attName = rowView.Row["AttachmentModelName"].ToString() ?? "Aditamento";

                bool confirm = ErrorHandler.ConfirmAction(
                    $"¿Está seguro de eliminar la compatibilidad con el aditamento '{attName}'?",
                    "Confirmar Eliminación");

                if (!confirm) return;

                int affected = _machineryRepo.DeleteModelCompatibleAttachment(compatId);
                if (affected > 0)
                {
                    ErrorHandler.ShowInfo("La compatibilidad fue eliminada exitosamente.", "Registro Eliminado");
                    LoadAttachmentsForSelectedBase();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Eliminación de Compatibilidad");
            }
        }
    }
}
