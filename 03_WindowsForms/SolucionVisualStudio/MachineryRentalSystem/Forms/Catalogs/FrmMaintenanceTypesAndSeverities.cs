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
    /// Formulario de administración de Tipos de Mantenimiento (Preventivo/Correctivo)
    /// y Niveles de Severidad de Daño para inspecciones de retorno.
    /// </summary>
    public sealed class FrmMaintenanceTypesAndSeverities : Form
    {
        private readonly CatalogRepository _catalogRepo;

        // Pestaña 1: Tipos de Mantenimiento
        private DataGridView _dgvMaintenanceTypes = null!;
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
        private TextBox _txtSeverityId = null!;
        private TextBox _txtSeverityCode = null!;
        private TextBox _txtSeverityName = null!;
        private NumericUpDown _nudSurchargePercentage = null!;
        private NumericUpDown _nudFixedPenaltyFee = null!;
        private CheckBox _chkRequiresImmediateMaint = null!;
        private CheckBox _chkBlocksAvailability = null!;
        private CheckBox _chkSeverityIsActive = null!;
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
        }

        private void InitializeComponent()
        {
            Text = "Catálogo de Tipos de Mantenimiento y Severidades de Daño — MachineryRentalDB";
            Size = new Size(1050, 700);
            MinimumSize = new Size(900, 600);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9.25f, FontStyle.Regular);
            BackColor = GridViewStyler.CorporateSurfaceLight;

            // Encabezado Corporativo
            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 60,
                BackColor = GridViewStyler.CorporateDarkNavy,
                Padding = new Padding(20, 10, 20, 10)
            };

            var lblTitle = new Label
            {
                Text = "Catálogos de Taller e Inspección Técnica de Maquinaria",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 8)
            };

            var lblSubtitle = new Label
            {
                Text = "Configuración de servicios preventivos/correctivos, intervalos en horas, mano de obra y penalizaciones por daño",
                ForeColor = Color.FromArgb(200, 215, 235),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                AutoSize = true,
                Location = new Point(18, 33)
            };

            headerPanel.Controls.Add(lblTitle);
            headerPanel.Controls.Add(lblSubtitle);

            // TabControl de 2 pestañas
            var tabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                Padding = new Point(12, 6),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };

            // PESTAÑA 1: Tipos de Mantenimiento
            var tabMaint = new TabPage("Tipos de Mantenimiento Preventivo y Correctivo")
            {
                BackColor = GridViewStyler.CorporateSurfaceLight,
                Padding = new Padding(10)
            };
            BuildMaintenanceTypeTab(tabMaint);

            // PESTAÑA 2: Severidades de Daño
            var tabSeverity = new TabPage("Niveles de Severidad de Daños y Penalizaciones")
            {
                BackColor = GridViewStyler.CorporateSurfaceLight,
                Padding = new Padding(10)
            };
            BuildSeverityLevelTab(tabSeverity);

            tabControl.TabPages.Add(tabMaint);
            tabControl.TabPages.Add(tabSeverity);

            Controls.Add(tabControl);
            Controls.Add(headerPanel);
        }

        private void BuildMaintenanceTypeTab(TabPage page)
        {
            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 620,
                FixedPanel = FixedPanel.Panel2
            };

            // Grilla
            _dgvMaintenanceTypes = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvMaintenanceTypes, readOnly: true);
            _dgvMaintenanceTypes.SelectionChanged += DgvMaintenanceTypes_SelectionChanged;
            split.Panel1.Controls.Add(_dgvMaintenanceTypes);

            // Panel Detalle
            var rightPanel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(8, 0, 0, 0) };

            var grp = new GroupBox
            {
                Text = "Detalle del Servicio de Taller",
                Dock = DockStyle.Top,
                Height = 360,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                Padding = new Padding(10)
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 7,
                Padding = new Padding(4)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));

            var lblId = new Label { Text = "ID Servicio:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 9f) };
            _txtMaintId = new TextBox { ReadOnly = true, BackColor = Color.FromArgb(235, 238, 242), Dock = DockStyle.Fill };

            var lblCode = new Label { Text = "Código Tipo *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 9f) };
            _txtMaintTypeCode = new TextBox { MaxLength = 20, Dock = DockStyle.Fill };

            var lblName = new Label { Text = "Nombre Servicio *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 9f) };
            _txtMaintTypeName = new TextBox { MaxLength = 80, Dock = DockStyle.Fill };

            _chkIsPreventive = new CheckBox { Text = "Es Mantenimiento Preventivo", AutoSize = true, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8.75f) };

            var lblInterval = new Label { Text = "Intervalo Horómetro (h):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _nudStandardIntervalHours = new NumericUpDown { DecimalPlaces = 2, Maximum = 10000m, Value = 250.00m, Dock = DockStyle.Fill };

            var lblDuration = new Label { Text = "Duración Estimada (h) *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _nudEstimatedDurationHours = new NumericUpDown { DecimalPlaces = 2, Maximum = 500m, Minimum = 0.5m, Value = 4.00m, Dock = DockStyle.Fill };

            var lblLabor = new Label { Text = "Mano de Obra Base ($):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _nudBaseLaborCost = new NumericUpDown { DecimalPlaces = 2, Maximum = 1000000m, Value = 1200.00m, Dock = DockStyle.Fill };

            _chkMaintIsActive = new CheckBox { Text = "Tipo Activo en Taller", AutoSize = true, Checked = true, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8.75f) };

            layout.Controls.Add(lblId, 0, 0);
            layout.Controls.Add(_txtMaintId, 1, 0);
            layout.Controls.Add(lblCode, 0, 1);
            layout.Controls.Add(_txtMaintTypeCode, 1, 1);
            layout.Controls.Add(lblName, 0, 2);
            layout.Controls.Add(_txtMaintTypeName, 1, 2);
            layout.Controls.Add(_chkIsPreventive, 1, 3);
            layout.Controls.Add(lblInterval, 0, 4);
            layout.Controls.Add(_nudStandardIntervalHours, 1, 4);
            layout.Controls.Add(lblDuration, 0, 5);
            layout.Controls.Add(_nudEstimatedDurationHours, 1, 5);
            layout.Controls.Add(lblLabor, 0, 6);
            layout.Controls.Add(_nudBaseLaborCost, 1, 6);

            grp.Controls.Add(layout);

            // Botones
            var actionPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 135,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(0, 10, 0, 0)
            };

            _btnMaintNew = GridViewStyler.CreateActionButton("Nuevo / Limpiar", GridViewStyler.CorporatePrimaryBlue, 340, 30);
            _btnMaintNew.Click += (s, e) => ClearMaintenanceEditor();

            _btnMaintSave = GridViewStyler.CreateActionButton("Guardar Tipo Mantenimiento", GridViewStyler.CorporateSuccessGreen, 340, 32);
            _btnMaintSave.Click += BtnMaintSave_Click;

            _btnMaintDelete = GridViewStyler.CreateActionButton("Eliminar Tipo Mantenimiento", GridViewStyler.CorporateDangerRed, 340, 30);
            _btnMaintDelete.Click += BtnMaintDelete_Click;

            _btnMaintExportCsv = GridViewStyler.CreateActionButton("Exportar CSV", GridViewStyler.CorporateDarkNavy, 340, 30);
            _btnMaintExportCsv.Click += (s, e) => GridViewStyler.ExportDataGridViewToCsv(_dgvMaintenanceTypes, "Tipos_Mantenimiento.csv");

            actionPanel.Controls.Add(_btnMaintNew);
            actionPanel.Controls.Add(_btnMaintSave);
            actionPanel.Controls.Add(_btnMaintDelete);
            actionPanel.Controls.Add(_btnMaintExportCsv);

            rightPanel.Controls.Add(actionPanel);
            rightPanel.Controls.Add(grp);
            split.Panel2.Controls.Add(rightPanel);

            page.Controls.Add(split);
        }

        private void BuildSeverityLevelTab(TabPage page)
        {
            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 620,
                FixedPanel = FixedPanel.Panel2
            };

            // Grilla
            _dgvSeverityLevels = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvSeverityLevels, readOnly: true);
            _dgvSeverityLevels.SelectionChanged += DgvSeverityLevels_SelectionChanged;
            split.Panel1.Controls.Add(_dgvSeverityLevels);

            // Panel Detalle
            var rightPanel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(8, 0, 0, 0) };

            var grp = new GroupBox
            {
                Text = "Detalle del Nivel de Severidad",
                Dock = DockStyle.Top,
                Height = 350,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                Padding = new Padding(10)
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 7,
                Padding = new Padding(4)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));

            var lblId = new Label { Text = "ID Severidad:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 9f) };
            _txtSeverityId = new TextBox { ReadOnly = true, BackColor = Color.FromArgb(235, 238, 242), Dock = DockStyle.Fill };

            var lblCode = new Label { Text = "Código *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 9f) };
            _txtSeverityCode = new TextBox { MaxLength = 20, Dock = DockStyle.Fill };

            var lblName = new Label { Text = "Nombre Nivel *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 9f) };
            _txtSeverityName = new TextBox { MaxLength = 60, Dock = DockStyle.Fill };

            var lblPct = new Label { Text = "Recargo Porcentual (%):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _nudSurchargePercentage = new NumericUpDown { DecimalPlaces = 2, Maximum = 100m, Value = 10.00m, Dock = DockStyle.Fill };

            var lblFee = new Label { Text = "Cargo Fijo Base ($):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _nudFixedPenaltyFee = new NumericUpDown { DecimalPlaces = 2, Maximum = 500000m, Value = 0.00m, Dock = DockStyle.Fill };

            _chkRequiresImmediateMaint = new CheckBox { Text = "Requiere Taller Inmediato", AutoSize = true, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8.75f) };
            _chkBlocksAvailability = new CheckBox { Text = "Bloquea Disponibilidad (Patio)", AutoSize = true, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8.75f) };
            _chkSeverityIsActive = new CheckBox { Text = "Severidad Activa", AutoSize = true, Checked = true, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8.75f) };

            layout.Controls.Add(lblId, 0, 0);
            layout.Controls.Add(_txtSeverityId, 1, 0);
            layout.Controls.Add(lblCode, 0, 1);
            layout.Controls.Add(_txtSeverityCode, 1, 1);
            layout.Controls.Add(lblName, 0, 2);
            layout.Controls.Add(_txtSeverityName, 1, 2);
            layout.Controls.Add(lblPct, 0, 3);
            layout.Controls.Add(_nudSurchargePercentage, 1, 3);
            layout.Controls.Add(lblFee, 0, 4);
            layout.Controls.Add(_nudFixedPenaltyFee, 1, 4);
            layout.Controls.Add(_chkRequiresImmediateMaint, 1, 5);
            layout.Controls.Add(_chkBlocksAvailability, 1, 6);

            grp.Controls.Add(layout);

            // Botones
            var actionPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 135,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(0, 10, 0, 0)
            };

            _btnSeverityNew = GridViewStyler.CreateActionButton("Nuevo / Limpiar", GridViewStyler.CorporatePrimaryBlue, 340, 30);
            _btnSeverityNew.Click += (s, e) => ClearSeverityEditor();

            _btnSeveritySave = GridViewStyler.CreateActionButton("Guardar Nivel Severidad", GridViewStyler.CorporateSuccessGreen, 340, 32);
            _btnSeveritySave.Click += BtnSeveritySave_Click;

            _btnSeverityDelete = GridViewStyler.CreateActionButton("Eliminar Nivel Severidad", GridViewStyler.CorporateDangerRed, 340, 30);
            _btnSeverityDelete.Click += BtnSeverityDelete_Click;

            _btnSeverityExportCsv = GridViewStyler.CreateActionButton("Exportar CSV", GridViewStyler.CorporateDarkNavy, 340, 30);
            _btnSeverityExportCsv.Click += (s, e) => GridViewStyler.ExportDataGridViewToCsv(_dgvSeverityLevels, "Severidades_Daños.csv");

            actionPanel.Controls.Add(_btnSeverityNew);
            actionPanel.Controls.Add(_btnSeveritySave);
            actionPanel.Controls.Add(_btnSeverityDelete);
            actionPanel.Controls.Add(_btnSeverityExportCsv);

            rightPanel.Controls.Add(actionPanel);
            rightPanel.Controls.Add(grp);
            split.Panel2.Controls.Add(rightPanel);

            page.Controls.Add(split);
        }

        private void ApplyPermissions()
        {
            PermissionGuardService.ApplyCrudPermissions(_btnMaintSave, _btnMaintDelete);
            PermissionGuardService.ApplyCrudPermissions(_btnSeveritySave, _btnSeverityDelete);
        }

        private void LoadMaintenanceTypes()
        {
            try
            {
                var table = _catalogRepo.GetMaintenanceTypes(false);
                _dgvMaintenanceTypes.DataSource = table;

                if (_dgvMaintenanceTypes.Columns.Contains("MaintenanceTypeId")) _dgvMaintenanceTypes.Columns["MaintenanceTypeId"].HeaderText = "ID";
                if (_dgvMaintenanceTypes.Columns.Contains("TypeCode")) _dgvMaintenanceTypes.Columns["TypeCode"].HeaderText = "Código";
                if (_dgvMaintenanceTypes.Columns.Contains("TypeName")) _dgvMaintenanceTypes.Columns["TypeName"].HeaderText = "Tipo Mantenimiento";
                if (_dgvMaintenanceTypes.Columns.Contains("IsPreventive")) _dgvMaintenanceTypes.Columns["IsPreventive"].HeaderText = "Preventivo";
                if (_dgvMaintenanceTypes.Columns.Contains("StandardIntervalHours")) _dgvMaintenanceTypes.Columns["StandardIntervalHours"].HeaderText = "Intervalo (h)";
                if (_dgvMaintenanceTypes.Columns.Contains("EstimatedDurationHours")) _dgvMaintenanceTypes.Columns["EstimatedDurationHours"].HeaderText = "Duración (h)";
                if (_dgvMaintenanceTypes.Columns.Contains("BaseLaborCost")) _dgvMaintenanceTypes.Columns["BaseLaborCost"].HeaderText = "Mano de Obra ($)";
                if (_dgvMaintenanceTypes.Columns.Contains("IsActive")) _dgvMaintenanceTypes.Columns["IsActive"].HeaderText = "Activo";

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
            if (_dgvMaintenanceTypes.CurrentRow == null || _dgvMaintenanceTypes.CurrentRow.DataBoundItem == null)
                return;

            if (_dgvMaintenanceTypes.CurrentRow.DataBoundItem is DataRowView rowView)
            {
                var row = rowView.Row;
                _txtMaintId.Text = row["MaintenanceTypeId"].ToString();
                _txtMaintTypeCode.Text = row["TypeCode"].ToString();
                _txtMaintTypeName.Text = row["TypeName"].ToString();
                _chkIsPreventive.Checked = row["IsPreventive"] != DBNull.Value && Convert.ToBoolean(row["IsPreventive"]);
                _nudStandardIntervalHours.Value = row["StandardIntervalHours"] != DBNull.Value ? Convert.ToDecimal(row["StandardIntervalHours"]) : 0m;
                _nudEstimatedDurationHours.Value = row["EstimatedDurationHours"] != DBNull.Value ? Convert.ToDecimal(row["EstimatedDurationHours"]) : 1.00m;
                _nudBaseLaborCost.Value = row["BaseLaborCost"] != DBNull.Value ? Convert.ToDecimal(row["BaseLaborCost"]) : 0m;
                _chkMaintIsActive.Checked = row["IsActive"] != DBNull.Value && Convert.ToBoolean(row["IsActive"]);
            }
        }

        private void ClearMaintenanceEditor()
        {
            _txtMaintId.Text = string.Empty;
            _txtMaintTypeCode.Text = string.Empty;
            _txtMaintTypeName.Text = string.Empty;
            _chkIsPreventive.Checked = false;
            _nudStandardIntervalHours.Value = 250m;
            _nudEstimatedDurationHours.Value = 4.00m;
            _nudBaseLaborCost.Value = 1200.00m;
            _chkMaintIsActive.Checked = true;
            _txtMaintTypeCode.Focus();
        }

        private void BtnMaintSave_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!ValidationHelper.IsNotEmpty(_txtMaintTypeCode.Text))
                {
                    ErrorHandler.ShowWarning("El código de tipo de mantenimiento es obligatorio.");
                    return;
                }
                if (!ValidationHelper.IsNotEmpty(_txtMaintTypeName.Text))
                {
                    ErrorHandler.ShowWarning("El nombre del servicio de mantenimiento es obligatorio.");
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
                ErrorHandler.ShowInfo($"Tipo de mantenimiento '{model.TypeName}' guardado exitosamente con ID {savedId}.");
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
                    ErrorHandler.ShowWarning("Seleccione un registro para eliminar.");
                    return;
                }

                if (!PermissionGuardService.CanDeleteCatalogRecords())
                {
                    ErrorHandler.ShowWarning("Sólo los administradores generales pueden eliminar tipos de mantenimiento.");
                    return;
                }

                if (ErrorHandler.ConfirmAction($"¿Eliminar definitivamente el tipo de mantenimiento '{_txtMaintTypeName.Text}'?"))
                {
                    _catalogRepo.DeleteMaintenanceType(id);
                    ErrorHandler.ShowInfo("Tipo de mantenimiento eliminado.");
                    LoadMaintenanceTypes();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Eliminación de Tipo de Mantenimiento");
            }
        }

        private void LoadSeverityLevels()
        {
            try
            {
                var table = _catalogRepo.GetDamageSeverityLevels(false);
                _dgvSeverityLevels.DataSource = table;

                if (_dgvSeverityLevels.Columns.Contains("SeverityLevelId")) _dgvSeverityLevels.Columns["SeverityLevelId"].HeaderText = "ID";
                if (_dgvSeverityLevels.Columns.Contains("SeverityCode")) _dgvSeverityLevels.Columns["SeverityCode"].HeaderText = "Código";
                if (_dgvSeverityLevels.Columns.Contains("SeverityName")) _dgvSeverityLevels.Columns["SeverityName"].HeaderText = "Nivel de Severidad";
                if (_dgvSeverityLevels.Columns.Contains("SurchargePercentage")) _dgvSeverityLevels.Columns["SurchargePercentage"].HeaderText = "Recargo (%)";
                if (_dgvSeverityLevels.Columns.Contains("FixedPenaltyFee")) _dgvSeverityLevels.Columns["FixedPenaltyFee"].HeaderText = "Cargo Fijo ($)";
                if (_dgvSeverityLevels.Columns.Contains("RequiresImmediateMaintenance")) _dgvSeverityLevels.Columns["RequiresImmediateMaintenance"].HeaderText = "Requiere Taller";
                if (_dgvSeverityLevels.Columns.Contains("BlocksUnitAvailability")) _dgvSeverityLevels.Columns["BlocksUnitAvailability"].HeaderText = "Bloquea Patio";
                if (_dgvSeverityLevels.Columns.Contains("IsActive")) _dgvSeverityLevels.Columns["IsActive"].HeaderText = "Activo";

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
            if (_dgvSeverityLevels.CurrentRow == null || _dgvSeverityLevels.CurrentRow.DataBoundItem == null)
                return;

            if (_dgvSeverityLevels.CurrentRow.DataBoundItem is DataRowView rowView)
            {
                var row = rowView.Row;
                _txtSeverityId.Text = row["SeverityLevelId"].ToString();
                _txtSeverityCode.Text = row["SeverityCode"].ToString();
                _txtSeverityName.Text = row["SeverityName"].ToString();
                _nudSurchargePercentage.Value = row["SurchargePercentage"] != DBNull.Value ? Convert.ToDecimal(row["SurchargePercentage"]) : 0m;
                _nudFixedPenaltyFee.Value = row["FixedPenaltyFee"] != DBNull.Value ? Convert.ToDecimal(row["FixedPenaltyFee"]) : 0m;
                _chkRequiresImmediateMaint.Checked = row["RequiresImmediateMaintenance"] != DBNull.Value && Convert.ToBoolean(row["RequiresImmediateMaintenance"]);
                _chkBlocksAvailability.Checked = row["BlocksUnitAvailability"] != DBNull.Value && Convert.ToBoolean(row["BlocksUnitAvailability"]);
                _chkSeverityIsActive.Checked = row["IsActive"] != DBNull.Value && Convert.ToBoolean(row["IsActive"]);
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
            _txtSeverityCode.Focus();
        }

        private void BtnSeveritySave_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!ValidationHelper.IsNotEmpty(_txtSeverityCode.Text))
                {
                    ErrorHandler.ShowWarning("El código de severidad es obligatorio.");
                    return;
                }
                if (!ValidationHelper.IsNotEmpty(_txtSeverityName.Text))
                {
                    ErrorHandler.ShowWarning("El nombre del nivel de severidad es obligatorio.");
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
                ErrorHandler.ShowInfo($"Nivel de severidad '{model.SeverityName}' guardado con ID {savedId}.");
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
                    ErrorHandler.ShowWarning("Seleccione un registro para eliminar.");
                    return;
                }

                if (!PermissionGuardService.CanDeleteCatalogRecords())
                {
                    ErrorHandler.ShowWarning("Sólo los administradores generales pueden eliminar niveles de severidad.");
                    return;
                }

                if (ErrorHandler.ConfirmAction($"¿Eliminar definitivamente el nivel de daño '{_txtSeverityName.Text}'?"))
                {
                    _catalogRepo.DeleteDamageSeverityLevel(id);
                    ErrorHandler.ShowInfo("Nivel de severidad eliminado.");
                    LoadSeverityLevels();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Eliminación de Nivel de Severidad");
            }
        }
    }
}
