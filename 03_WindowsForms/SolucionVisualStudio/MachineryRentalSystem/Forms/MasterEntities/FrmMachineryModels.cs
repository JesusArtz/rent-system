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
    /// Catálogo maestro de modelos de maquinaria en Sistema Métrico SI (kg, m, L, h),
    /// paquetes / kits de obra y compatibilidad de aditamentos hidráulicos.
    /// </summary>
    public sealed class FrmMachineryModels : Form
    {
        private readonly MachineryRepository _machineryRepo;
        private readonly CatalogRepository _catalogRepo;
        private readonly ToolTip _toolTip = new();

        // Pestaña 1: Catálogo Maestro de Modelos
        private ComboBox _cboFilterCategory = null!;
        private ComboBox _cboFilterBrand = null!;
        private TextBox _txtSearch = null!;
        private CheckBox _chkOnlyActive = null!;
        private Button _btnSearch = null!;
        private Button _btnExportModelsCsv = null!;
        private DataGridView _dgvModels = null!;
        private Label _lblModelsCount = null!;

        private Panel _modelModeBanner = null!;
        private Label _lblModelMode = null!;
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

        // Pestaña 2: Kits y Paquetes de Obra
        private ComboBox _cboParentKitModel = null!;
        private DataGridView _dgvKitItems = null!;
        private Label _lblKitCount = null!;
        private ComboBox _cboComponentModel = null!;
        private NumericUpDown _numComponentQuantity = null!;
        private NumericUpDown _numBundleDiscountPercentage = null!;
        private CheckBox _chkIsMandatoryComponent = null!;
        private Button _btnAddKitItem = null!;
        private Button _btnDeleteKitItem = null!;
        private Button _btnExportKitCsv = null!;

        // Pestaña 3: Aditamentos Hidráulicos Compatibles
        private ComboBox _cboBaseModel = null!;
        private DataGridView _dgvCompatibleAttachments = null!;
        private Label _lblAttCount = null!;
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
            UITheme.ConfigureModuleForm(
                this,
                "Modelos, Kits de Obra y Aditamentos",
                new Size(1360, 860),
                new Size(1150, 740));

            var headerPanel = UITheme.CreateModuleHeader(
                "Modelos, Kits de Obra y Aditamentos",
                "Especificaciones técnicas en unidades métricas (kg, m, L, h), tarifas base, paquetes combinados y acoplamientos.",
                badgeText: "Catálogo Técnico SI");

            var readOnlyBanner = UITheme.CreateReadOnlyNoticeBanner();

            var bodyWrap = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16, 10, 16, 14),
                BackColor = UITheme.CanvasBg
            };

            var tabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = UITheme.FontCardTitle,
                Padding = new Point(14, 6)
            };

            var tabModels = new TabPage { Text = "Catálogo de Modelos", BackColor = UITheme.CanvasBg, Padding = new Padding(8) };
            var tabKits = new TabPage { Text = "Paquetes y Kits de Obra", BackColor = UITheme.CanvasBg, Padding = new Padding(8) };
            var tabAttachments = new TabPage { Text = "Aditamentos Compatibles", BackColor = UITheme.CanvasBg, Padding = new Padding(8) };

            BuildModelsTab(tabModels);
            BuildKitsTab(tabKits);
            BuildAttachmentsTab(tabAttachments);

            tabControl.TabPages.Add(tabModels);
            tabControl.TabPages.Add(tabKits);
            tabControl.TabPages.Add(tabAttachments);

            tabControl.SelectedIndexChanged += (_, _) =>
            {
                if (tabControl.SelectedTab == tabKits) LoadKitItemsForSelectedParent();
                else if (tabControl.SelectedTab == tabAttachments) LoadAttachmentsForSelectedBase();
            };

            bodyWrap.Controls.Add(tabControl);

            Controls.Add(bodyWrap);
            if (readOnlyBanner != null) Controls.Add(readOnlyBanner);
            Controls.Add(headerPanel);
        }

        private void BuildModelsTab(TabPage page)
        {
            var split = UITheme.CreateSplitContainer(
                Orientation.Vertical,
                initialDistance: 740,
                fixedPanel: FixedPanel.Panel2,
                fixedPanel2Size: 440);

            // IZQUIERDA: Filtros + Tabla de Modelos
            var listCard = UITheme.CreateCard("Modelos Registrados", out var leftBody, bodyPadding: new Padding(12, 8, 12, 0));

            var filterLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 62,
                ColumnCount = 6,
                RowCount = 1,
                Padding = new Padding(0, 2, 0, 4)
            };
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 86f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110f));

            _cboFilterCategory = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboFilterCategory.SelectedIndexChanged += (_, _) => LoadModelsData();

            _cboFilterBrand = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboFilterBrand.SelectedIndexChanged += (_, _) => LoadModelsData();

            _txtSearch = new TextBox { PlaceholderText = "Código o nombre..." };
            _txtSearch.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) LoadModelsData(); };

            _chkOnlyActive = new CheckBox
            {
                Text = "Activos",
                AutoSize = true,
                Font = UITheme.FontBody,
                Dock = DockStyle.Bottom,
                Margin = new Padding(4, 0, 4, 8)
            };
            _chkOnlyActive.CheckedChanged += (_, _) => LoadModelsData();

            _btnSearch = UITheme.CreatePrimaryButton("Buscar", 76, 30);
            _btnSearch.Dock = DockStyle.Bottom;
            _btnSearch.Margin = new Padding(2, 0, 4, 4);
            _btnSearch.Click += (_, _) => LoadModelsData();

            _btnExportModelsCsv = UITheme.CreateSecondaryButton("Exportar CSV", 104, 30);
            _btnExportModelsCsv.Dock = DockStyle.Bottom;
            _btnExportModelsCsv.Margin = new Padding(2, 0, 0, 4);
            _btnExportModelsCsv.Click += (_, _) => GridViewStyler.ExportDataGridViewToCsv(_dgvModels, "Modelos_Maquinaria.csv");

            filterLayout.Controls.Add(UITheme.CreateStackedField("Categoría", _cboFilterCategory), 0, 0);
            filterLayout.Controls.Add(UITheme.CreateStackedField("Marca", _cboFilterBrand), 1, 0);
            filterLayout.Controls.Add(UITheme.CreateStackedField("Búsqueda", _txtSearch), 2, 0);
            filterLayout.Controls.Add(_chkOnlyActive, 3, 0);
            filterLayout.Controls.Add(_btnSearch, 4, 0);
            filterLayout.Controls.Add(_btnExportModelsCsv, 5, 0);

            _dgvModels = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvModels, readOnly: true);
            _dgvModels.SelectionChanged += DgvModels_SelectionChanged;

            var footer = UITheme.CreateGridFooter(out _lblModelsCount);

            leftBody.Controls.Add(_dgvModels);
            leftBody.Controls.Add(footer);
            leftBody.Controls.Add(filterLayout);
            split.Panel1.Controls.Add(listCard);

            // DERECHA: Ficha Técnica organizada en 3 sub-secciones claras
            var editorCard = UITheme.CreateCard(
                "Ficha Técnica y Tarifaria",
                out var rightBody,
                subtitle: "Organizada en identificación, medidas métricas y tarifas base.",
                accentColor: UITheme.Primary,
                bodyPadding: new Padding(14, 10, 14, 12));

            var rightScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = UITheme.CardBg };
            _modelModeBanner = UITheme.CreateEditorModeBanner(out _lblModelMode);

            var layoutEditor = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 768,
                ColumnCount = 2,
                RowCount = 22,
                Padding = new Padding(0, 4, 6, 4)
            };
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160f));
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            int[] heights =
            {
                28, 34, 34, 34, 34, 34, 34, // Sec 1 + 6 campos
                28, 34, 34, 34, 34, 34, 34, 34, // Sec 2 + 7 campos SI
                28, 34, 34, 34, 34, 28, 28  // Sec 3 + 4 campos + 2 checks
            };
            foreach (int h in heights)
                layoutEditor.RowStyles.Add(new RowStyle(SizeType.Absolute, h));

            // Sección 1: Identificación
            var sec1 = UITheme.CreateSectionDivider("1. Identificación y Clasificación");
            layoutEditor.Controls.Add(sec1, 0, 0);
            layoutEditor.SetColumnSpan(sec1, 2);

            _txtModelId = new TextBox { ReadOnly = true, BackColor = UITheme.ReadOnlyBg, Dock = DockStyle.Fill, PlaceholderText = "Automático" };
            _txtModelCode = new TextBox { MaxLength = 20, Dock = DockStyle.Fill, CharacterCasing = CharacterCasing.Upper, PlaceholderText = "Ej. MOD-EXC-320" };
            _txtModelName = new TextBox { MaxLength = 100, Dock = DockStyle.Fill, PlaceholderText = "Ej. Excavadora CAT 320 GC" };
            _cboCategory = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            _cboBrand = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            _cboPowerSource = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            _cboPowerSource.Items.AddRange(new object[] { "Diesel", "Gasolina", "Eléctrico", "Híbrido", "Gas LP", "Hidráulico" });
            _cboPowerSource.SelectedIndex = 0;

            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("ID Modelo:"), 0, 1);
            layoutEditor.Controls.Add(_txtModelId, 1, 1);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Código", required: true), 0, 2);
            layoutEditor.Controls.Add(_txtModelCode, 1, 2);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Nombre comercial", required: true), 0, 3);
            layoutEditor.Controls.Add(_txtModelName, 1, 3);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Categoría", required: true), 0, 4);
            layoutEditor.Controls.Add(_cboCategory, 1, 4);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Marca", required: true), 0, 5);
            layoutEditor.Controls.Add(_cboBrand, 1, 5);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Fuente energía", required: true), 0, 6);
            layoutEditor.Controls.Add(_cboPowerSource, 1, 6);

            // Sección 2: Dimensiones y Capacidades (SI)
            var sec2 = UITheme.CreateSectionDivider("2. Dimensiones y Capacidades (SI)");
            layoutEditor.Controls.Add(sec2, 0, 7);
            layoutEditor.SetColumnSpan(sec2, 2);

            _numOperatingWeightKg = CreateMetricNumeric(0, 100000, 2, 500, 15000);
            _numLengthMeters = CreateMetricNumeric(0, 50, 2, 0.5m, 6.5m);
            _numWidthMeters = CreateMetricNumeric(0, 20, 2, 0.25m, 2.5m);
            _numHeightMeters = CreateMetricNumeric(0, 20, 2, 0.25m, 3.2m);
            _numFuelTankCapacityLiters = CreateMetricNumeric(0, 2000, 2, 20, 250);
            _numMaxLoadCapacityKg = CreateMetricNumeric(0, 100000, 2, 500, 5000);
            _numMaxDiggingDepthMeters = CreateMetricNumeric(0, 30, 2, 0.5m, 0);

            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Peso operativo (kg)", required: true), 0, 8);
            layoutEditor.Controls.Add(_numOperatingWeightKg, 1, 8);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Largo (m):"), 0, 9);
            layoutEditor.Controls.Add(_numLengthMeters, 1, 9);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Ancho (m):"), 0, 10);
            layoutEditor.Controls.Add(_numWidthMeters, 1, 10);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Alto (m):"), 0, 11);
            layoutEditor.Controls.Add(_numHeightMeters, 1, 11);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Tanque combustible (L):"), 0, 12);
            layoutEditor.Controls.Add(_numFuelTankCapacityLiters, 1, 12);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Carga máxima (kg):"), 0, 13);
            layoutEditor.Controls.Add(_numMaxLoadCapacityKg, 1, 13);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Prof. excavación (m):"), 0, 14);
            layoutEditor.Controls.Add(_numMaxDiggingDepthMeters, 1, 14);

            // Sección 3: Tarifas y Mantenimiento
            var sec3 = UITheme.CreateSectionDivider("3. Tarifas y Servicio Preventivo");
            layoutEditor.Controls.Add(sec3, 0, 15);
            layoutEditor.SetColumnSpan(sec3, 2);

            _numDailyRentalRate = CreateMetricNumeric(0, 500000, 2, 200, 3500);
            _numHourlyRentalRate = CreateMetricNumeric(0, 50000, 2, 50, 450);
            _numSecurityDepositAmount = CreateMetricNumeric(0, 1000000, 2, 1000, 15000);
            _numMaintenanceIntervalHours = CreateMetricNumeric(10, 2000, 2, 50, 250);

            _chkIsAttachmentOrKit = new CheckBox { Text = "Es aditamento o paquete (kit) de obra", AutoSize = true, Anchor = AnchorStyles.Left, Font = UITheme.FontBody };
            _chkIsActive = new CheckBox { Text = "Modelo disponible para renta", AutoSize = true, Checked = true, Anchor = AnchorStyles.Left, Font = UITheme.FontBody };

            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Tarifa diaria ($ MXN)", required: true), 0, 16);
            layoutEditor.Controls.Add(_numDailyRentalRate, 1, 16);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Tarifa horaria ($ MXN):"), 0, 17);
            layoutEditor.Controls.Add(_numHourlyRentalRate, 1, 17);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Depósito garantía ($):"), 0, 18);
            layoutEditor.Controls.Add(_numSecurityDepositAmount, 1, 18);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Intervalo servicio (h):"), 0, 19);
            layoutEditor.Controls.Add(_numMaintenanceIntervalHours, 1, 19);
            layoutEditor.Controls.Add(_chkIsAttachmentOrKit, 1, 20);
            layoutEditor.Controls.Add(_chkIsActive, 1, 21);

            _btnNewModel = UITheme.CreateSecondaryButton("+ Nuevo Modelo", 140, 36);
            _btnNewModel.Click += (_, _) => ClearModelEditor();

            _btnSaveModel = UITheme.CreateSuccessButton("Guardar Modelo", 140, 36);
            _btnSaveModel.Click += BtnSaveModel_Click;

            var actions = UITheme.CreateActionGrid(2, _btnNewModel, _btnSaveModel);

            rightScroll.Controls.Add(actions);
            rightScroll.Controls.Add(layoutEditor);
            rightScroll.Controls.Add(_modelModeBanner);
            rightBody.Controls.Add(rightScroll);

            split.Panel2.Controls.Add(editorCard);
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
                ThousandsSeparator = true,
                Dock = DockStyle.Fill,
                Value = defaultValue
            };
        }

        private void BuildKitsTab(TabPage page)
        {
            var split = UITheme.CreateSplitContainer(
                Orientation.Vertical,
                initialDistance: 740,
                fixedPanel: FixedPanel.Panel2,
                fixedPanel2Size: 440);

            var listCard = UITheme.CreateCard(
                "Componentes del Paquete o Kit",
                out var leftBody,
                subtitle: "Elige un paquete principal para consultar los equipos incluidos y sus descuentos.",
                bodyPadding: new Padding(12, 8, 12, 0));

            var topSelector = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 4, 0, 4)
            };

            var lblParent = UITheme.CreateFieldLabel("Paquete principal:");
            lblParent.Margin = new Padding(2, 7, 6, 0);

            _cboParentKitModel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 340, Margin = new Padding(0, 3, 8, 0) };
            _cboParentKitModel.SelectedIndexChanged += (_, _) => LoadKitItemsForSelectedParent();

            var btnReloadKit = UITheme.CreatePrimaryButton("Actualizar", 96, 30);
            btnReloadKit.Margin = new Padding(2, 2, 6, 0);
            btnReloadKit.Click += (_, _) => LoadKitItemsForSelectedParent();

            _btnExportKitCsv = UITheme.CreateSecondaryButton("Exportar CSV", 112, 30);
            _btnExportKitCsv.Margin = new Padding(2, 2, 0, 0);
            _btnExportKitCsv.Click += (_, _) => GridViewStyler.ExportDataGridViewToCsv(_dgvKitItems, "Componentes_Kit_Maquinaria.csv");

            topSelector.Controls.AddRange(new Control[] { lblParent, _cboParentKitModel, btnReloadKit, _btnExportKitCsv });

            _dgvKitItems = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvKitItems, readOnly: true);

            var footer = UITheme.CreateGridFooter(out _lblKitCount);

            leftBody.Controls.Add(_dgvKitItems);
            leftBody.Controls.Add(footer);
            leftBody.Controls.Add(topSelector);
            split.Panel1.Controls.Add(listCard);

            // Editor derecho de componente
            var editorCard = UITheme.CreateCard(
                "Agregar Componente al Paquete",
                out var rightBody,
                subtitle: "Asocia un modelo componente, su cantidad y el porcentaje de descuento de paquete.",
                accentColor: UITheme.Primary,
                bodyPadding: new Padding(14, 12, 14, 14));

            var rightScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = UITheme.CardBg };

            var layoutKit = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 160,
                ColumnCount = 2,
                RowCount = 4,
                Padding = new Padding(0, 4, 0, 8)
            };
            layoutKit.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145f));
            layoutKit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            for (int r = 0; r < 4; r++)
                layoutKit.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));

            _cboComponentModel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            _numComponentQuantity = new NumericUpDown { Minimum = 1, Maximum = 50, DecimalPlaces = 0, Increment = 1, Value = 1, Dock = DockStyle.Fill };
            _numBundleDiscountPercentage = new NumericUpDown { Minimum = 0, Maximum = 30, DecimalPlaces = 2, Increment = 0.5m, Value = 10m, Dock = DockStyle.Fill };
            _chkIsMandatoryComponent = new CheckBox { Text = "Componente obligatorio en el paquete", AutoSize = true, Checked = true, Anchor = AnchorStyles.Left, Font = UITheme.FontBody };

            layoutKit.Controls.Add(UITheme.CreateFieldLabel("Modelo componente", required: true), 0, 0);
            layoutKit.Controls.Add(_cboComponentModel, 1, 0);
            layoutKit.Controls.Add(UITheme.CreateFieldLabel("Cantidad", required: true), 0, 1);
            layoutKit.Controls.Add(_numComponentQuantity, 1, 1);
            layoutKit.Controls.Add(UITheme.CreateFieldLabel("Descuento kit (%):"), 0, 2);
            layoutKit.Controls.Add(_numBundleDiscountPercentage, 1, 2);
            layoutKit.Controls.Add(_chkIsMandatoryComponent, 1, 3);

            _btnAddKitItem = UITheme.CreateSuccessButton("Agregar al Paquete", 180, 36);
            _btnAddKitItem.Click += BtnAddKitItem_Click;

            _btnDeleteKitItem = UITheme.CreateDangerButton("Quitar Seleccionado", 180, 36, _toolTip, "Sólo disponible para Administradores");
            _btnDeleteKitItem.Click += BtnDeleteKitItem_Click;

            var actions = UITheme.CreateActionGrid(2, _btnAddKitItem, _btnDeleteKitItem);

            rightScroll.Controls.Add(actions);
            rightScroll.Controls.Add(layoutKit);
            rightBody.Controls.Add(rightScroll);

            split.Panel2.Controls.Add(editorCard);
            page.Controls.Add(split);
        }

        private void BuildAttachmentsTab(TabPage page)
        {
            var split = UITheme.CreateSplitContainer(
                Orientation.Vertical,
                initialDistance: 740,
                fixedPanel: FixedPanel.Panel2,
                fixedPanel2Size: 440);

            var listCard = UITheme.CreateCard(
                "Aditamentos Hidráulicos Compatibles",
                out var leftBody,
                subtitle: "Selecciona una máquina base para ver qué martillos, cucharones o aditamentos puede montar.",
                bodyPadding: new Padding(12, 8, 12, 0));

            var topSelector = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 4, 0, 4)
            };

            var lblBase = UITheme.CreateFieldLabel("Máquina base:");
            lblBase.Margin = new Padding(2, 7, 6, 0);

            _cboBaseModel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 340, Margin = new Padding(0, 3, 8, 0) };
            _cboBaseModel.SelectedIndexChanged += (_, _) => LoadAttachmentsForSelectedBase();

            var btnReloadAtt = UITheme.CreatePrimaryButton("Actualizar", 96, 30);
            btnReloadAtt.Margin = new Padding(2, 2, 6, 0);
            btnReloadAtt.Click += (_, _) => LoadAttachmentsForSelectedBase();

            _btnExportAttachmentsCsv = UITheme.CreateSecondaryButton("Exportar CSV", 112, 30);
            _btnExportAttachmentsCsv.Margin = new Padding(2, 2, 0, 0);
            _btnExportAttachmentsCsv.Click += (_, _) => GridViewStyler.ExportDataGridViewToCsv(_dgvCompatibleAttachments, "Compatibilidad_Aditamentos.csv");

            topSelector.Controls.AddRange(new Control[] { lblBase, _cboBaseModel, btnReloadAtt, _btnExportAttachmentsCsv });

            _dgvCompatibleAttachments = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvCompatibleAttachments, readOnly: true);

            var footer = UITheme.CreateGridFooter(out _lblAttCount);

            leftBody.Controls.Add(_dgvCompatibleAttachments);
            leftBody.Controls.Add(footer);
            leftBody.Controls.Add(topSelector);
            split.Panel1.Controls.Add(listCard);

            // Editor derecho de compatibilidad
            var editorCard = UITheme.CreateCard(
                "Asociar Aditamento Compatible",
                out var rightBody,
                subtitle: "Especifica el flujo hidráulico requerido, tiempo de montaje y notas de seguridad.",
                accentColor: UITheme.Primary,
                bodyPadding: new Padding(14, 12, 14, 14));

            var rightScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = UITheme.CardBg };

            var layoutAtt = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 235,
                ColumnCount = 2,
                RowCount = 5,
                Padding = new Padding(0, 4, 0, 8)
            };
            layoutAtt.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 148f));
            layoutAtt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            layoutAtt.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
            layoutAtt.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
            layoutAtt.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
            layoutAtt.RowStyles.Add(new RowStyle(SizeType.Absolute, 76f));
            layoutAtt.RowStyles.Add(new RowStyle(SizeType.Absolute, 32f));

            _cboAttachmentModel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            _numMaxHydraulicFlowLpm = new NumericUpDown { Minimum = 0, Maximum = 1000, DecimalPlaces = 2, Increment = 10, Value = 120m, Dock = DockStyle.Fill };
            _numInstallationTimeMinutes = new NumericUpDown { Minimum = 0, Maximum = 480, DecimalPlaces = 0, Increment = 5, Value = 45m, Dock = DockStyle.Fill };
            _txtSafetyNotes = new TextBox
            {
                Multiline = true,
                MaxLength = 250,
                Dock = DockStyle.Fill,
                ScrollBars = ScrollBars.Vertical,
                PlaceholderText = "Indicaciones de presión hidráulica, pines de acople o seguridad..."
            };
            _chkIsVerified = new CheckBox { Text = "Acople verificado por taller", AutoSize = true, Checked = true, Anchor = AnchorStyles.Left, Font = UITheme.FontBody };

            layoutAtt.Controls.Add(UITheme.CreateFieldLabel("Aditamento", required: true), 0, 0);
            layoutAtt.Controls.Add(_cboAttachmentModel, 1, 0);
            layoutAtt.Controls.Add(UITheme.CreateFieldLabel("Flujo (L/min):"), 0, 1);
            layoutAtt.Controls.Add(_numMaxHydraulicFlowLpm, 1, 1);
            layoutAtt.Controls.Add(UITheme.CreateFieldLabel("Montaje (min):"), 0, 2);
            layoutAtt.Controls.Add(_numInstallationTimeMinutes, 1, 2);
            layoutAtt.Controls.Add(UITheme.CreateFieldLabel("Notas seguridad:"), 0, 3);
            layoutAtt.Controls.Add(_txtSafetyNotes, 1, 3);
            layoutAtt.Controls.Add(_chkIsVerified, 1, 4);

            _btnAddAttachment = UITheme.CreateSuccessButton("Asociar Aditamento", 180, 36);
            _btnAddAttachment.Click += BtnAddAttachment_Click;

            _btnDeleteAttachment = UITheme.CreateDangerButton("Quitar Enlace", 180, 36, _toolTip, "Sólo disponible para Administradores");
            _btnDeleteAttachment.Click += BtnDeleteAttachment_Click;

            var actions = UITheme.CreateActionGrid(2, _btnAddAttachment, _btnDeleteAttachment);

            rightScroll.Controls.Add(actions);
            rightScroll.Controls.Add(layoutAtt);
            rightBody.Controls.Add(rightScroll);

            split.Panel2.Controls.Add(editorCard);
            page.Controls.Add(split);
        }

        private void ApplyPermissions()
        {
            PermissionGuardService.ApplyCrudPermissions(_btnSaveModel, null, allowOperatorWrite: true);
            _btnNewModel.Enabled = _btnSaveModel.Enabled;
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
                UITheme.BindCombo(_cboCategory, dtCategories.Copy(), "CategoryName", "CategoryId");

                var dtCatFilter = dtCategories.Copy();
                foreach (System.Data.DataColumn col in dtCatFilter.Columns) col.AllowDBNull = true;
                var allCat = dtCatFilter.NewRow();
                allCat["CategoryId"] = 0;
                allCat["CategoryName"] = "Todas las categorías";
                dtCatFilter.Rows.InsertAt(allCat, 0);
                UITheme.BindCombo(_cboFilterCategory, dtCatFilter, "CategoryName", "CategoryId");
                _cboFilterCategory.SelectedIndex = 0;

                var dtBrands = _catalogRepo.GetBrands(onlyActive: true);
                UITheme.BindCombo(_cboBrand, dtBrands.Copy(), "BrandName", "BrandId");

                var dtBrandFilter = dtBrands.Copy();
                foreach (System.Data.DataColumn col in dtBrandFilter.Columns) col.AllowDBNull = true;
                var allBrand = dtBrandFilter.NewRow();
                allBrand["BrandId"] = 0;
                allBrand["BrandName"] = "Todas las marcas";
                dtBrandFilter.Rows.InsertAt(allBrand, 0);
                UITheme.BindCombo(_cboFilterBrand, dtBrandFilter, "BrandName", "BrandId");
                _cboFilterBrand.SelectedIndex = 0;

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

                _cboParentKitModel.DataSource = dtModels.Copy();
                _cboParentKitModel.DisplayMember = "ModelName";
                _cboParentKitModel.ValueMember = "ModelId";

                _cboComponentModel.DataSource = dtModels.Copy();
                _cboComponentModel.DisplayMember = "ModelName";
                _cboComponentModel.ValueMember = "ModelId";

                _cboBaseModel.DataSource = dtModels.Copy();
                _cboBaseModel.DisplayMember = "ModelName";
                _cboBaseModel.ValueMember = "ModelId";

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

                GridViewStyler.HideColumns(
                    _dgvModels,
                    "CategoryId", "BrandId", "LengthMeters", "WidthMeters", "HeightMeters",
                    "FuelTankCapacityLiters", "MaxLoadCapacityKg", "MaxDiggingDepthMeters",
                    "MaintenanceIntervalHours", "IsAttachmentOrKit", "CreatedAt");

                GridViewStyler.FormatColumn(_dgvModels, "ModelId", "ID", fillWeight: 36f);
                GridViewStyler.FormatColumn(_dgvModels, "ModelCode", "Código", fillWeight: 82f);
                GridViewStyler.FormatColumn(_dgvModels, "ModelName", "Modelo", fillWeight: 150f);
                GridViewStyler.FormatColumn(_dgvModels, "CategoryName", "Categoría", fillWeight: 110f);
                GridViewStyler.FormatColumn(_dgvModels, "BrandName", "Marca", fillWeight: 85f);
                GridViewStyler.FormatColumn(_dgvModels, "PowerSource", "Energía", fillWeight: 72f);
                GridViewStyler.FormatColumn(_dgvModels, "OperatingWeightKg", "Peso (kg)", "N0", alignRight: true, fillWeight: 80f);
                GridViewStyler.FormatColumn(_dgvModels, "DailyRentalRate", "Tarifa Día", "C2", alignRight: true, fillWeight: 92f);
                GridViewStyler.FormatColumn(_dgvModels, "HourlyRentalRate", "Tarifa Hora", "C2", alignRight: true, fillWeight: 85f);
                GridViewStyler.FormatColumn(_dgvModels, "SecurityDepositAmount", "Depósito", "C2", alignRight: true, fillWeight: 90f);
                GridViewStyler.FormatColumn(_dgvModels, "IsActive", "Activo", fillWeight: 52f);

                UITheme.UpdateGridCount(_lblModelsCount, table.Rows.Count, "modelo", "modelos");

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
            if (_dgvModels.CurrentRow?.DataBoundItem is DataRowView rowView)
            {
                var row = rowView.Row;
                int modelId = Convert.ToInt32(row["ModelId"]);
                string code = row["ModelCode"].ToString() ?? string.Empty;
                string name = row["ModelName"].ToString() ?? string.Empty;

                _txtModelId.Text = modelId.ToString();
                _txtModelCode.Text = code;
                _txtModelName.Text = name;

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
                _numMaintenanceIntervalHours.Value = row["MaintenanceIntervalHours"] != DBNull.Value ? Math.Max(10m, Convert.ToDecimal(row["MaintenanceIntervalHours"])) : 250m;

                _chkIsAttachmentOrKit.Checked = row["IsAttachmentOrKit"] != DBNull.Value && Convert.ToBoolean(row["IsAttachmentOrKit"]);
                _chkIsActive.Checked = row["IsActive"] != DBNull.Value && Convert.ToBoolean(row["IsActive"]);

                UITheme.SetEditorMode(_modelModeBanner, _lblModelMode, isNew: false, $"{code} · {name}");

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
            UITheme.SetEditorMode(_modelModeBanner, _lblModelMode, isNew: true);
            _txtModelCode.Focus();
        }

        private void BtnSaveModel_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!ValidationHelper.IsNotEmpty(_txtModelCode.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa el código del modelo.", "Campo Obligatorio");
                    _txtModelCode.Focus();
                    return;
                }

                if (!ValidationHelper.IsNotEmpty(_txtModelName.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa el nombre comercial del modelo.", "Campo Obligatorio");
                    _txtModelName.Focus();
                    return;
                }

                if (_numOperatingWeightKg.Value <= 0)
                {
                    ErrorHandler.ShowWarning("El peso operativo (kg) debe ser mayor a cero.", "Validación Métrica");
                    _numOperatingWeightKg.Focus();
                    return;
                }

                if (_numDailyRentalRate.Value <= 0)
                {
                    ErrorHandler.ShowWarning("La tarifa diaria debe ser mayor a cero.", "Validación Tarifaria");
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
                ErrorHandler.ShowInfo($"El modelo '{spec.ModelName}' ({spec.ModelCode}) se guardó correctamente (ID #{savedId}).", "Modelo Guardado");

                ReloadModelsListCombos();
                LoadModelsData();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Guardar Modelo");
            }
        }

        private void LoadKitItemsForSelectedParent()
        {
            try
            {
                int? parentId = _cboParentKitModel.SelectedValue != null && int.TryParse(_cboParentKitModel.SelectedValue.ToString(), out int pId) && pId > 0 ? pId : null;

                var table = _machineryRepo.GetKitMachineryItems(parentId);
                _dgvKitItems.DataSource = table;

                GridViewStyler.HideColumns(_dgvKitItems, "KitModelId", "KitModelCode", "ComponentModelId", "CreatedAt");
                GridViewStyler.FormatColumn(_dgvKitItems, "KitItemId", "ID", fillWeight: 42f);
                GridViewStyler.FormatColumn(_dgvKitItems, "KitModelName", "Paquete / Kit", fillWeight: 145f);
                GridViewStyler.FormatColumn(_dgvKitItems, "ComponentModelCode", "Cód. Comp.", fillWeight: 82f);
                GridViewStyler.FormatColumn(_dgvKitItems, "ComponentModelName", "Componente", fillWeight: 150f);
                GridViewStyler.FormatColumn(_dgvKitItems, "ComponentQuantity", "Cantidad", "N0", alignRight: true, fillWeight: 68f);
                GridViewStyler.FormatColumn(_dgvKitItems, "BundleDiscountPercentage", "Desc. (%)", "N1", alignRight: true, fillWeight: 72f);
                GridViewStyler.FormatColumn(_dgvKitItems, "IsMandatoryComponent", "Obligatorio", fillWeight: 72f);

                UITheme.UpdateGridCount(_lblKitCount, table.Rows.Count, "componente", "componentes");
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Componentes del Paquete");
            }
        }

        private void BtnAddKitItem_Click(object? sender, EventArgs e)
        {
            try
            {
                if (_cboParentKitModel.SelectedValue == null || !int.TryParse(_cboParentKitModel.SelectedValue.ToString(), out int parentId) || parentId <= 0)
                {
                    ErrorHandler.ShowWarning("Selecciona el paquete o kit principal.");
                    return;
                }

                if (_cboComponentModel.SelectedValue == null || !int.TryParse(_cboComponentModel.SelectedValue.ToString(), out int compId) || compId <= 0)
                {
                    ErrorHandler.ShowWarning("Selecciona el modelo componente a incluir.");
                    return;
                }

                if (parentId == compId)
                {
                    ErrorHandler.ShowWarning("Un modelo no puede agregarse a sí mismo como componente.");
                    return;
                }

                int kitItemId = _machineryRepo.AddKitMachineryItem(
                    parentId,
                    compId,
                    Convert.ToInt32(_numComponentQuantity.Value),
                    _numBundleDiscountPercentage.Value,
                    _chkIsMandatoryComponent.Checked);

                ErrorHandler.ShowInfo($"Componente agregado correctamente al paquete (Registro #{kitItemId}).", "Paquete Actualizado");
                LoadKitItemsForSelectedParent();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Agregar Componente al Paquete");
            }
        }

        private void BtnDeleteKitItem_Click(object? sender, EventArgs e)
        {
            try
            {
                if (_dgvKitItems.CurrentRow?.DataBoundItem is not DataRowView rowView)
                {
                    ErrorHandler.ShowWarning("Selecciona un componente de la lista para quitarlo.");
                    return;
                }

                int kitItemId = Convert.ToInt32(rowView.Row["KitItemId"]);
                string compName = rowView.Row["ComponentModelName"].ToString() ?? "Componente";

                if (!ErrorHandler.ConfirmAction($"¿Deseas quitar '{compName}' del paquete?", "Quitar Componente"))
                    return;

                int affected = _machineryRepo.DeleteKitMachineryItem(kitItemId);
                if (affected > 0)
                {
                    ErrorHandler.ShowInfo("Componente removido del paquete.");
                    LoadKitItemsForSelectedParent();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Quitar Componente");
            }
        }

        private void LoadAttachmentsForSelectedBase()
        {
            try
            {
                int? baseId = _cboBaseModel.SelectedValue != null && int.TryParse(_cboBaseModel.SelectedValue.ToString(), out int bId) && bId > 0 ? bId : null;

                var table = _machineryRepo.GetModelCompatibleAttachments(baseId);
                _dgvCompatibleAttachments.DataSource = table;

                GridViewStyler.HideColumns(_dgvCompatibleAttachments, "BaseModelId", "BaseModelCode", "AttachmentModelId");
                GridViewStyler.FormatColumn(_dgvCompatibleAttachments, "CompatibilityId", "ID", fillWeight: 40f);
                GridViewStyler.FormatColumn(_dgvCompatibleAttachments, "BaseModelName", "Máquina Base", fillWeight: 135f);
                GridViewStyler.FormatColumn(_dgvCompatibleAttachments, "AttachmentModelCode", "Cód. Adit.", fillWeight: 82f);
                GridViewStyler.FormatColumn(_dgvCompatibleAttachments, "AttachmentModelName", "Aditamento", fillWeight: 140f);
                GridViewStyler.FormatColumn(_dgvCompatibleAttachments, "MaxHydraulicFlowLitersPerMin", "Flujo (L/min)", "N1", alignRight: true, fillWeight: 82f);
                GridViewStyler.FormatColumn(_dgvCompatibleAttachments, "InstallationTimeMinutes", "Montaje (min)", "N0", alignRight: true, fillWeight: 80f);
                GridViewStyler.FormatColumn(_dgvCompatibleAttachments, "IsVerified", "Verificado", fillWeight: 68f);
                GridViewStyler.FormatColumn(_dgvCompatibleAttachments, "SafetyNotes", "Notas de Seguridad", fillWeight: 155f);

                UITheme.UpdateGridCount(_lblAttCount, table.Rows.Count, "aditamento compatible", "aditamentos compatibles");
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
                    ErrorHandler.ShowWarning("Selecciona la máquina base.");
                    return;
                }

                if (_cboAttachmentModel.SelectedValue == null || !int.TryParse(_cboAttachmentModel.SelectedValue.ToString(), out int attId) || attId <= 0)
                {
                    ErrorHandler.ShowWarning("Selecciona el aditamento a asociar.");
                    return;
                }

                if (baseId == attId)
                {
                    ErrorHandler.ShowWarning("Una máquina no puede ser aditamento de sí misma.");
                    return;
                }

                int compatId = _machineryRepo.AddModelCompatibleAttachment(
                    baseId,
                    attId,
                    _numMaxHydraulicFlowLpm.Value,
                    Convert.ToInt32(_numInstallationTimeMinutes.Value),
                    _txtSafetyNotes.Text,
                    _chkIsVerified.Checked);

                ErrorHandler.ShowInfo($"Compatibilidad registrada correctamente (Registro #{compatId}).", "Compatibilidad Guardada");
                LoadAttachmentsForSelectedBase();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Asociar Aditamento");
            }
        }

        private void BtnDeleteAttachment_Click(object? sender, EventArgs e)
        {
            try
            {
                if (_dgvCompatibleAttachments.CurrentRow?.DataBoundItem is not DataRowView rowView)
                {
                    ErrorHandler.ShowWarning("Selecciona un registro de la lista para quitar la compatibilidad.");
                    return;
                }

                int compatId = Convert.ToInt32(rowView.Row["CompatibilityId"]);
                string attName = rowView.Row["AttachmentModelName"].ToString() ?? "Aditamento";

                if (!ErrorHandler.ConfirmAction($"¿Deseas eliminar la compatibilidad con '{attName}'?", "Quitar Compatibilidad"))
                    return;

                int affected = _machineryRepo.DeleteModelCompatibleAttachment(compatId);
                if (affected > 0)
                {
                    ErrorHandler.ShowInfo("Compatibilidad eliminada correctamente.");
                    LoadAttachmentsForSelectedBase();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Eliminar Compatibilidad");
            }
        }
    }
}
