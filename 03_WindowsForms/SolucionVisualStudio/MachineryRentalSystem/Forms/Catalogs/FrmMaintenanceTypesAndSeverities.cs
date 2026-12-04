using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MachineryRentalSystem.Data.Repositories;
using MachineryRentalSystem.Models;
using MachineryRentalSystem.Services;
using MachineryRentalSystem.Utils.Helpers;

namespace MachineryRentalSystem.Forms.Catalogs
{
    /// <summary>
    /// Administración de Tipos de Mantenimiento (Preventivo / Correctivo)
    /// y Niveles de Severidad de Daño para inspecciones de devolución.
    /// </summary>
    public sealed class FrmMaintenanceTypesAndSeverities : Form
    {
        private readonly CatalogRepository _catalogRepo;
        private readonly ToolTip _toolTip = new();

        // Pestaña 1: Tipos de Mantenimiento
        private DataGridView _dgvMaintenanceTypes = null!;
        private Label _lblMaintCount = null!;
        private Panel _maintModeBanner = null!;
        private Label _lblMaintMode = null!;
        private TextBox _txtMaintId = null!;
        private TextBox _txtMaintTypeCode = null!;
        private TextBox _txtMaintTypeName = null!;
        private CheckBox _chkIsPreventive = null!;
        private NumericUpDown _nudStandardIntervalHours = null!;
        private NumericUpDown _nudEstimatedDurationHours = null!;
        private NumericUpDown _nudBaseLaborCost = null!;
        private CheckBox _chkMaintIsActive = null!;
        private Button _btnMaintNew = null!;
        private Button _btnMaintSave = null!;
        private Button _btnMaintDelete = null!;
        private Button _btnMaintExportCsv = null!;

        // Pestaña 2: Severidades de Daño
        private DataGridView _dgvSeverityLevels = null!;
        private Label _lblSeverityCount = null!;
        private Panel _severityModeBanner = null!;
        private Label _lblSeverityMode = null!;
        private TextBox _txtSeverityId = null!;
        private TextBox _txtSeverityCode = null!;
        private TextBox _txtSeverityName = null!;
        private NumericUpDown _nudSurchargePercentage = null!;
        private NumericUpDown _nudFixedPenaltyFee = null!;
        private CheckBox _chkRequiresImmediateMaint = null!;
        private CheckBox _chkBlocksAvailability = null!;
        private CheckBox _chkSeverityIsActive = null!;
        private Label _lblPenaltyPreview = null!;
        private Button _btnSeverityNew = null!;
        private Button _btnSeveritySave = null!;
        private Button _btnSeverityDelete = null!;
        private Button _btnSeverityExportCsv = null!;

        public FrmMaintenanceTypesAndSeverities(CatalogRepository? catalogRepo = null)
        {
            _catalogRepo = catalogRepo ?? new CatalogRepository();
            InitializeComponent();
            ApplyPermissions();
            LoadMaintenanceTypes();
            LoadSeverityLevels();
            UpdatePenaltyPreview();
        }

        private void InitializeComponent()
        {
            UITheme.ConfigureModuleForm(
                this,
                "Servicios de Taller y Severidades de Daño",
                new Size(1120, 720),
                new Size(920, 600));

            var headerPanel = UITheme.CreateModuleHeader(
                "Servicios de Taller y Severidades de Daño",
                "Configura los servicios preventivos/correctivos, intervalos en horas y las reglas de penalización por daños.",
                badgeText: "Catálogo Técnico");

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
                Padding = new Point(14, 6),
                Font = UITheme.FontCardTitle
            };

            var tabMaint = new TabPage("Tipos de Mantenimiento")
            {
                BackColor = UITheme.CanvasBg,
                Padding = new Padding(8)
            };
            BuildMaintenanceTypeTab(tabMaint);

            var tabSeverity = new TabPage("Severidades de Daño y Penalizaciones")
            {
                BackColor = UITheme.CanvasBg,
                Padding = new Padding(8)
            };
            BuildSeverityLevelTab(tabSeverity);

            tabControl.TabPages.Add(tabMaint);
            tabControl.TabPages.Add(tabSeverity);

            bodyWrap.Controls.Add(tabControl);

            Controls.Add(bodyWrap);
            if (readOnlyBanner != null) Controls.Add(readOnlyBanner);
            Controls.Add(headerPanel);
        }

        private void BuildMaintenanceTypeTab(TabPage page)
        {
            var split = UITheme.CreateSplitContainer(
                Orientation.Vertical,
                initialDistance: 740,
                fixedPanel: FixedPanel.Panel2,
                fixedPanel2Size: 410);

            var listCard = UITheme.CreateCard("Catálogo de Servicios de Taller", out var leftBody, bodyPadding: new Padding(12, 8, 12, 0));

            var topBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 40,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(0, 2, 0, 4)
            };
            _btnMaintExportCsv = UITheme.CreateSecondaryButton("Exportar CSV", 116, 30);
            _btnMaintExportCsv.Click += (_, _) => GridViewStyler.ExportDataGridViewToCsv(_dgvMaintenanceTypes, "Tipos_Mantenimiento.csv");
            topBar.Controls.Add(_btnMaintExportCsv);

            _dgvMaintenanceTypes = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvMaintenanceTypes, readOnly: true);
            _dgvMaintenanceTypes.SelectionChanged += DgvMaintenanceTypes_SelectionChanged;

            var footer = UITheme.CreateGridFooter(out _lblMaintCount);

            leftBody.Controls.Add(_dgvMaintenanceTypes);
            leftBody.Controls.Add(footer);
            leftBody.Controls.Add(topBar);
            split.Panel1.Controls.Add(listCard);

            // Editor derecho
            var editorCard = UITheme.CreateCard(
                "Detalle del Servicio",
                out var rightBody,
                subtitle: "Activa 'Preventivo' para habilitar el intervalo por horómetro (h).",
                accentColor: UITheme.Primary,
                bodyPadding: new Padding(14, 10, 14, 14));

            var rightScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = UITheme.CardBg };
            _maintModeBanner = UITheme.CreateEditorModeBanner(out _lblMaintMode);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 304,
                ColumnCount = 2,
                RowCount = 8,
                Padding = new Padding(0, 10, 0, 6)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 152f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            for (int r = 0; r < 8; r++)
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));

            _txtMaintId = new TextBox { ReadOnly = true, BackColor = UITheme.ReadOnlyBg, Dock = DockStyle.Fill, PlaceholderText = "Automático" };
            _txtMaintTypeCode = new TextBox { MaxLength = 20, Dock = DockStyle.Fill, CharacterCasing = CharacterCasing.Upper, PlaceholderText = "Ej. PREV-250H" };
            _txtMaintTypeName = new TextBox { MaxLength = 80, Dock = DockStyle.Fill, PlaceholderText = "Ej. Servicio preventivo 250 h" };
            _chkIsPreventive = new CheckBox
            {
                Text = "Es mantenimiento preventivo",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = UITheme.FontBody,
                ForeColor = UITheme.TextPrimary
            };
            _chkIsPreventive.CheckedChanged += (_, _) => _nudStandardIntervalHours.Enabled = _chkIsPreventive.Checked;

            _nudStandardIntervalHours = new NumericUpDown { DecimalPlaces = 2, Maximum = 10000m, Value = 250.00m, Dock = DockStyle.Fill, Enabled = false };
            _nudEstimatedDurationHours = new NumericUpDown { DecimalPlaces = 2, Maximum = 500m, Minimum = 0.5m, Value = 4.00m, Dock = DockStyle.Fill };
            _nudBaseLaborCost = new NumericUpDown { DecimalPlaces = 2, Maximum = 1000000m, Increment = 100m, ThousandsSeparator = true, Value = 1200.00m, Dock = DockStyle.Fill };
            _chkMaintIsActive = new CheckBox
            {
                Text = "Servicio activo en taller",
                AutoSize = true,
                Checked = true,
                Anchor = AnchorStyles.Left,
                Font = UITheme.FontBody,
                ForeColor = UITheme.TextPrimary
            };

            layout.Controls.Add(UITheme.CreateFieldLabel("ID Servicio:"), 0, 0);
            layout.Controls.Add(_txtMaintId, 1, 0);
            layout.Controls.Add(UITheme.CreateFieldLabel("Código", required: true), 0, 1);
            layout.Controls.Add(_txtMaintTypeCode, 1, 1);
            layout.Controls.Add(UITheme.CreateFieldLabel("Nombre", required: true), 0, 2);
            layout.Controls.Add(_txtMaintTypeName, 1, 2);
            layout.Controls.Add(_chkIsPreventive, 1, 3);
            layout.Controls.Add(UITheme.CreateFieldLabel("Intervalo horóm. (h):"), 0, 4);
            layout.Controls.Add(_nudStandardIntervalHours, 1, 4);
            layout.Controls.Add(UITheme.CreateFieldLabel("Duración est. (h)", required: true), 0, 5);
            layout.Controls.Add(_nudEstimatedDurationHours, 1, 5);
            layout.Controls.Add(UITheme.CreateFieldLabel("Mano de obra ($):"), 0, 6);
            layout.Controls.Add(_nudBaseLaborCost, 1, 6);
            layout.Controls.Add(_chkMaintIsActive, 1, 7);

            _btnMaintNew = UITheme.CreateSecondaryButton("+ Nuevo Servicio", 140, 36);
            _btnMaintNew.Click += (_, _) => ClearMaintenanceEditor();

            _btnMaintSave = UITheme.CreateSuccessButton("Guardar Servicio", 140, 36);
            _btnMaintSave.Click += BtnMaintSave_Click;

            _btnMaintDelete = UITheme.CreateDangerButton("Eliminar Servicio", 140, 36, _toolTip, "Sólo disponible para Administradores");
            _btnMaintDelete.Click += BtnMaintDelete_Click;

            var actions = UITheme.CreateActionGrid(2, _btnMaintNew, _btnMaintSave, _btnMaintDelete);

            rightScroll.Controls.Add(actions);
            rightScroll.Controls.Add(layout);
            rightScroll.Controls.Add(_maintModeBanner);
            rightBody.Controls.Add(rightScroll);

            split.Panel2.Controls.Add(editorCard);
            page.Controls.Add(split);
        }

        private void BuildSeverityLevelTab(TabPage page)
        {
            var split = UITheme.CreateSplitContainer(
                Orientation.Vertical,
                initialDistance: 740,
                fixedPanel: FixedPanel.Panel2,
                fixedPanel2Size: 410);

            var listCard = UITheme.CreateCard("Catálogo de Severidades de Daño", out var leftBody, bodyPadding: new Padding(12, 8, 12, 0));

            var topBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 40,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(0, 2, 0, 4)
            };
            _btnSeverityExportCsv = UITheme.CreateSecondaryButton("Exportar CSV", 116, 30);
            _btnSeverityExportCsv.Click += (_, _) => GridViewStyler.ExportDataGridViewToCsv(_dgvSeverityLevels, "Severidades_Daños.csv");
            topBar.Controls.Add(_btnSeverityExportCsv);

            _dgvSeverityLevels = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvSeverityLevels, readOnly: true);
            _dgvSeverityLevels.SelectionChanged += DgvSeverityLevels_SelectionChanged;

            var footer = UITheme.CreateGridFooter(out _lblSeverityCount);

            leftBody.Controls.Add(_dgvSeverityLevels);
            leftBody.Controls.Add(footer);
            leftBody.Controls.Add(topBar);
            split.Panel1.Controls.Add(listCard);

            // Editor derecho
            var editorCard = UITheme.CreateCard(
                "Reglas de Severidad y Penalización",
                out var rightBody,
                subtitle: "Define el recargo aplicado durante la inspección de retorno de equipo.",
                accentColor: UITheme.WarningAccent,
                bodyPadding: new Padding(14, 10, 14, 14));

            var rightScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = UITheme.CardBg };
            _severityModeBanner = UITheme.CreateEditorModeBanner(out _lblSeverityMode);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 294,
                ColumnCount = 2,
                RowCount = 8,
                Padding = new Padding(0, 10, 0, 6)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 148f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            for (int r = 0; r < 8; r++)
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));

            _txtSeverityId = new TextBox { ReadOnly = true, BackColor = UITheme.ReadOnlyBg, Dock = DockStyle.Fill, PlaceholderText = "Automático" };
            _txtSeverityCode = new TextBox { MaxLength = 20, Dock = DockStyle.Fill, CharacterCasing = CharacterCasing.Upper, PlaceholderText = "Ej. HOSE_BURST" };
            _txtSeverityName = new TextBox { MaxLength = 60, Dock = DockStyle.Fill, PlaceholderText = "Ej. Fuga hidráulica crítica" };
            _nudSurchargePercentage = new NumericUpDown { DecimalPlaces = 2, Maximum = 100m, Value = 10.00m, Dock = DockStyle.Fill };
            _nudSurchargePercentage.ValueChanged += (_, _) => UpdatePenaltyPreview();

            _nudFixedPenaltyFee = new NumericUpDown { DecimalPlaces = 2, Maximum = 500000m, Increment = 250m, ThousandsSeparator = true, Value = 0.00m, Dock = DockStyle.Fill };
            _nudFixedPenaltyFee.ValueChanged += (_, _) => UpdatePenaltyPreview();

            _chkRequiresImmediateMaint = new CheckBox { Text = "Enviar automáticamente a taller", AutoSize = true, Anchor = AnchorStyles.Left, Font = UITheme.FontBody };
            _chkBlocksAvailability = new CheckBox { Text = "Bloquear disponibilidad en patio", AutoSize = true, Anchor = AnchorStyles.Left, Font = UITheme.FontBody };
            _chkSeverityIsActive = new CheckBox { Text = "Severidad activa en inspecciones", AutoSize = true, Checked = true, Anchor = AnchorStyles.Left, Font = UITheme.FontBody };

            layout.Controls.Add(UITheme.CreateFieldLabel("ID Severidad:"), 0, 0);
            layout.Controls.Add(_txtSeverityId, 1, 0);
            layout.Controls.Add(UITheme.CreateFieldLabel("Código", required: true), 0, 1);
            layout.Controls.Add(_txtSeverityCode, 1, 1);
            layout.Controls.Add(UITheme.CreateFieldLabel("Nombre", required: true), 0, 2);
            layout.Controls.Add(_txtSeverityName, 1, 2);
            layout.Controls.Add(UITheme.CreateFieldLabel("Recargo (%):"), 0, 3);
            layout.Controls.Add(_nudSurchargePercentage, 1, 3);
            layout.Controls.Add(UITheme.CreateFieldLabel("Cargo fijo ($):"), 0, 4);
            layout.Controls.Add(_nudFixedPenaltyFee, 1, 4);
            layout.Controls.Add(_chkRequiresImmediateMaint, 1, 5);
            layout.Controls.Add(_chkBlocksAvailability, 1, 6);
            layout.Controls.Add(_chkSeverityIsActive, 1, 7);

            // Simulador rápido de penalización
            var previewBanner = UITheme.CreateBanner(
                "Simulación sobre daño de $10,000 MXN: —",
                BannerKind.Neutral,
                out _lblPenaltyPreview,
                height: 44);

            _btnSeverityNew = UITheme.CreateSecondaryButton("+ Nuevo Nivel", 140, 36);
            _btnSeverityNew.Click += (_, _) => ClearSeverityEditor();

            _btnSeveritySave = UITheme.CreateSuccessButton("Guardar Nivel", 140, 36);
            _btnSeveritySave.Click += BtnSeveritySave_Click;

            _btnSeverityDelete = UITheme.CreateDangerButton("Eliminar Nivel", 140, 36, _toolTip, "Sólo disponible para Administradores");
            _btnSeverityDelete.Click += BtnSeverityDelete_Click;

            var actions = UITheme.CreateActionGrid(2, _btnSeverityNew, _btnSeveritySave, _btnSeverityDelete);

            rightScroll.Controls.Add(actions);
            rightScroll.Controls.Add(previewBanner);
            rightScroll.Controls.Add(layout);
            rightScroll.Controls.Add(_severityModeBanner);
            rightBody.Controls.Add(rightScroll);

            split.Panel2.Controls.Add(editorCard);
            page.Controls.Add(split);
        }

        private void UpdatePenaltyPreview()
        {
            if (_lblPenaltyPreview == null) return;
            const decimal sampleRepair = 10000m;
            decimal total = _nudFixedPenaltyFee.Value + Math.Round(sampleRepair * (1m + _nudSurchargePercentage.Value / 100m), 2);
            _lblPenaltyPreview.Text = $"Ejemplo: en reparación de $10,000 MXN el cobro total sería {MetricUnitFormatter.FormatCurrency(total)}.";
        }

        private void ApplyPermissions()
        {
            PermissionGuardService.ApplyCrudPermissions(_btnMaintSave, _btnMaintDelete);
            PermissionGuardService.ApplyCrudPermissions(_btnSeveritySave, _btnSeverityDelete);
            _btnMaintNew.Enabled = _btnMaintSave.Enabled;
            _btnSeverityNew.Enabled = _btnSeveritySave.Enabled;
        }

        private void LoadMaintenanceTypes()
        {
            try
            {
                var table = _catalogRepo.GetMaintenanceTypes(false);
                _dgvMaintenanceTypes.DataSource = table;

                GridViewStyler.FormatColumn(_dgvMaintenanceTypes, "MaintenanceTypeId", "ID", fillWeight: 38f);
                GridViewStyler.FormatColumn(_dgvMaintenanceTypes, "TypeCode", "Código", fillWeight: 82f);
                GridViewStyler.FormatColumn(_dgvMaintenanceTypes, "TypeName", "Servicio", fillWeight: 145f);
                GridViewStyler.FormatColumn(_dgvMaintenanceTypes, "IsPreventive", "Preventivo", fillWeight: 70f);
                GridViewStyler.FormatColumn(_dgvMaintenanceTypes, "StandardIntervalHours", "Intervalo (h)", "N1", alignRight: true, fillWeight: 82f);
                GridViewStyler.FormatColumn(_dgvMaintenanceTypes, "EstimatedDurationHours", "Duración (h)", "N1", alignRight: true, fillWeight: 78f);
                GridViewStyler.FormatColumn(_dgvMaintenanceTypes, "BaseLaborCost", "Mano Obra", "C2", alignRight: true, fillWeight: 90f);
                GridViewStyler.FormatColumn(_dgvMaintenanceTypes, "IsActive", "Activo", fillWeight: 55f);

                UITheme.UpdateGridCount(_lblMaintCount, table.Rows.Count, "servicio de taller", "servicios de taller");

                if (table.Rows.Count > 0)
                {
                    _dgvMaintenanceTypes.Rows[0].Selected = true;
                    DgvMaintenanceTypes_SelectionChanged(null, EventArgs.Empty);
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Tipos de Mantenimiento");
            }
        }

        private void DgvMaintenanceTypes_SelectionChanged(object? sender, EventArgs e)
        {
            if (_dgvMaintenanceTypes.CurrentRow?.DataBoundItem is DataRowView rowView)
            {
                var row = rowView.Row;
                string code = row["TypeCode"].ToString() ?? string.Empty;
                string name = row["TypeName"].ToString() ?? string.Empty;

                _txtMaintId.Text = row["MaintenanceTypeId"].ToString();
                _txtMaintTypeCode.Text = code;
                _txtMaintTypeName.Text = name;
                _chkIsPreventive.Checked = row["IsPreventive"] != DBNull.Value && Convert.ToBoolean(row["IsPreventive"]);
                _nudStandardIntervalHours.Value = row["StandardIntervalHours"] != DBNull.Value ? Convert.ToDecimal(row["StandardIntervalHours"]) : 0m;
                _nudStandardIntervalHours.Enabled = _chkIsPreventive.Checked;
                _nudEstimatedDurationHours.Value = row["EstimatedDurationHours"] != DBNull.Value ? Math.Max(0.5m, Convert.ToDecimal(row["EstimatedDurationHours"])) : 1.00m;
                _nudBaseLaborCost.Value = row["BaseLaborCost"] != DBNull.Value ? Convert.ToDecimal(row["BaseLaborCost"]) : 0m;
                _chkMaintIsActive.Checked = row["IsActive"] != DBNull.Value && Convert.ToBoolean(row["IsActive"]);

                UITheme.SetEditorMode(_maintModeBanner, _lblMaintMode, isNew: false, $"{code} · {name}");
            }
        }

        private void ClearMaintenanceEditor()
        {
            _txtMaintId.Text = string.Empty;
            _txtMaintTypeCode.Text = string.Empty;
            _txtMaintTypeName.Text = string.Empty;
            _chkIsPreventive.Checked = true;
            _nudStandardIntervalHours.Value = 250m;
            _nudStandardIntervalHours.Enabled = true;
            _nudEstimatedDurationHours.Value = 4.00m;
            _nudBaseLaborCost.Value = 1200.00m;
            _chkMaintIsActive.Checked = true;
            UITheme.SetEditorMode(_maintModeBanner, _lblMaintMode, isNew: true);
            _txtMaintTypeCode.Focus();
        }

        private void BtnMaintSave_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!ValidationHelper.IsNotEmpty(_txtMaintTypeCode.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa el código del tipo de mantenimiento.", "Campo Obligatorio");
                    _txtMaintTypeCode.Focus();
                    return;
                }
                if (!ValidationHelper.IsNotEmpty(_txtMaintTypeName.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa el nombre del servicio de taller.", "Campo Obligatorio");
                    _txtMaintTypeName.Focus();
                    return;
                }

                int id = int.TryParse(_txtMaintId.Text, out int parsedId) ? parsedId : 0;
                var model = new MaintenanceTypeModel
                {
                    MaintenanceTypeId = id,
                    TypeCode = _txtMaintTypeCode.Text.Trim().ToUpperInvariant(),
                    TypeName = _txtMaintTypeName.Text.Trim(),
                    IsPreventive = _chkIsPreventive.Checked,
                    StandardIntervalHours = _chkIsPreventive.Checked ? _nudStandardIntervalHours.Value : null,
                    EstimatedDurationHours = _nudEstimatedDurationHours.Value,
                    BaseLaborCost = _nudBaseLaborCost.Value,
                    IsActive = _chkMaintIsActive.Checked
                };

                int savedId = _catalogRepo.SaveMaintenanceType(model);
                ErrorHandler.ShowInfo($"Servicio '{model.TypeName}' guardado correctamente (ID #{savedId}).", "Servicio Guardado");
                LoadMaintenanceTypes();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Guardar Tipo de Mantenimiento");
            }
        }

        private void BtnMaintDelete_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!int.TryParse(_txtMaintId.Text, out int id) || id <= 0)
                {
                    ErrorHandler.ShowWarning("Selecciona un servicio de la lista para eliminarlo.");
                    return;
                }

                if (!PermissionGuardService.CanDeleteCatalogRecords())
                {
                    ErrorHandler.ShowWarning("Sólo los Administradores pueden eliminar tipos de mantenimiento.", "Permiso Restringido");
                    return;
                }

                if (ErrorHandler.ConfirmAction($"¿Eliminar definitivamente el servicio '{_txtMaintTypeName.Text}'?"))
                {
                    _catalogRepo.DeleteMaintenanceType(id);
                    ErrorHandler.ShowInfo("Tipo de mantenimiento eliminado.");
                    LoadMaintenanceTypes();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Eliminar Tipo de Mantenimiento");
            }
        }

        private void LoadSeverityLevels()
        {
            try
            {
                var table = _catalogRepo.GetDamageSeverityLevels(false);
                _dgvSeverityLevels.DataSource = table;

                GridViewStyler.FormatColumn(_dgvSeverityLevels, "SeverityLevelId", "ID", fillWeight: 38f);
                GridViewStyler.FormatColumn(_dgvSeverityLevels, "SeverityCode", "Código", fillWeight: 95f);
                GridViewStyler.FormatColumn(_dgvSeverityLevels, "SeverityName", "Nivel de Severidad", fillWeight: 140f);
                GridViewStyler.FormatColumn(_dgvSeverityLevels, "SurchargePercentage", "Recargo %", "N1", alignRight: true, fillWeight: 72f);
                GridViewStyler.FormatColumn(_dgvSeverityLevels, "FixedPenaltyFee", "Cargo Fijo", "C2", alignRight: true, fillWeight: 88f);
                GridViewStyler.FormatColumn(_dgvSeverityLevels, "RequiresImmediateMaintenance", "A Taller", fillWeight: 65f);
                GridViewStyler.FormatColumn(_dgvSeverityLevels, "BlocksUnitAvailability", "Bloquea", fillWeight: 65f);
                GridViewStyler.FormatColumn(_dgvSeverityLevels, "IsActive", "Activo", fillWeight: 55f);

                UITheme.UpdateGridCount(_lblSeverityCount, table.Rows.Count, "nivel de severidad", "niveles de severidad");

                if (table.Rows.Count > 0)
                {
                    _dgvSeverityLevels.Rows[0].Selected = true;
                    DgvSeverityLevels_SelectionChanged(null, EventArgs.Empty);
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Severidades de Daño");
            }
        }

        private void DgvSeverityLevels_SelectionChanged(object? sender, EventArgs e)
        {
            if (_dgvSeverityLevels.CurrentRow?.DataBoundItem is DataRowView rowView)
            {
                var row = rowView.Row;
                string code = row["SeverityCode"].ToString() ?? string.Empty;
                string name = row["SeverityName"].ToString() ?? string.Empty;

                _txtSeverityId.Text = row["SeverityLevelId"].ToString();
                _txtSeverityCode.Text = code;
                _txtSeverityName.Text = name;
                _nudSurchargePercentage.Value = row["SurchargePercentage"] != DBNull.Value ? Convert.ToDecimal(row["SurchargePercentage"]) : 0m;
                _nudFixedPenaltyFee.Value = row["FixedPenaltyFee"] != DBNull.Value ? Convert.ToDecimal(row["FixedPenaltyFee"]) : 0m;
                _chkRequiresImmediateMaint.Checked = row["RequiresImmediateMaintenance"] != DBNull.Value && Convert.ToBoolean(row["RequiresImmediateMaintenance"]);
                _chkBlocksAvailability.Checked = row["BlocksUnitAvailability"] != DBNull.Value && Convert.ToBoolean(row["BlocksUnitAvailability"]);
                _chkSeverityIsActive.Checked = row["IsActive"] != DBNull.Value && Convert.ToBoolean(row["IsActive"]);

                UITheme.SetEditorMode(_severityModeBanner, _lblSeverityMode, isNew: false, $"{code} · {name}");
                UpdatePenaltyPreview();
            }
        }

        private void ClearSeverityEditor()
        {
            _txtSeverityId.Text = string.Empty;
            _txtSeverityCode.Text = string.Empty;
            _txtSeverityName.Text = string.Empty;
            _nudSurchargePercentage.Value = 10.00m;
            _nudFixedPenaltyFee.Value = 0.00m;
            _chkRequiresImmediateMaint.Checked = false;
            _chkBlocksAvailability.Checked = false;
            _chkSeverityIsActive.Checked = true;
            UITheme.SetEditorMode(_severityModeBanner, _lblSeverityMode, isNew: true);
            UpdatePenaltyPreview();
            _txtSeverityCode.Focus();
        }

        private void BtnSeveritySave_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!ValidationHelper.IsNotEmpty(_txtSeverityCode.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa el código del nivel de severidad.", "Campo Obligatorio");
                    _txtSeverityCode.Focus();
                    return;
                }
                if (!ValidationHelper.IsNotEmpty(_txtSeverityName.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa el nombre del nivel de severidad.", "Campo Obligatorio");
                    _txtSeverityName.Focus();
                    return;
                }

                int id = int.TryParse(_txtSeverityId.Text, out int parsedId) ? parsedId : 0;
                var model = new DamageSeverityLevelModel
                {
                    SeverityLevelId = id,
                    SeverityCode = _txtSeverityCode.Text.Trim().ToUpperInvariant(),
                    SeverityName = _txtSeverityName.Text.Trim(),
                    SurchargePercentage = _nudSurchargePercentage.Value,
                    FixedPenaltyFee = _nudFixedPenaltyFee.Value,
                    RequiresImmediateMaintenance = _chkRequiresImmediateMaint.Checked,
                    BlocksUnitAvailability = _chkBlocksAvailability.Checked,
                    IsActive = _chkSeverityIsActive.Checked
                };

                int savedId = _catalogRepo.SaveDamageSeverityLevel(model);
                ErrorHandler.ShowInfo($"Nivel de severidad '{model.SeverityName}' guardado correctamente (ID #{savedId}).", "Nivel Guardado");
                LoadSeverityLevels();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Guardar Severidad de Daño");
            }
        }

        private void BtnSeverityDelete_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!int.TryParse(_txtSeverityId.Text, out int id) || id <= 0)
                {
                    ErrorHandler.ShowWarning("Selecciona un nivel de severidad de la lista para eliminarlo.");
                    return;
                }

                if (!PermissionGuardService.CanDeleteCatalogRecords())
                {
                    ErrorHandler.ShowWarning("Sólo los Administradores pueden eliminar niveles de severidad.", "Permiso Restringido");
                    return;
                }

                if (ErrorHandler.ConfirmAction($"¿Eliminar definitivamente el nivel de severidad '{_txtSeverityName.Text}'?"))
                {
                    _catalogRepo.DeleteDamageSeverityLevel(id);
                    ErrorHandler.ShowInfo("Nivel de severidad eliminado.");
                    LoadSeverityLevels();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Eliminar Nivel de Severidad");
            }
        }
    }
}
