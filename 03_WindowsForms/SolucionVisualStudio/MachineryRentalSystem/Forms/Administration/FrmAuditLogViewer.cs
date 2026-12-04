using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MachineryRentalSystem.Data.Repositories;
using MachineryRentalSystem.Utils.Helpers;

namespace MachineryRentalSystem.Forms.Administration
{
    /// <summary>
    /// Visor de bitácora inmutable de auditoría y trazabilidad histórica de cambios de estado de la flota.
    /// </summary>
    public sealed class FrmAuditLogViewer : Form
    {
        private readonly AdminAuditRepository _auditRepo;
        private readonly MachineryRepository _machineryRepo;
        private readonly ToolTip _toolTip = new();

        // Pestaña 1: Bitácora de Auditoría
        private ComboBox _cboTargetTable = null!;
        private ComboBox _cboOperationType = null!;
        private DateTimePicker _dtpAuditStart = null!;
        private DateTimePicker _dtpAuditEnd = null!;
        private Button _btnSearchAudit = null!;
        private Button _btnExportAuditCsv = null!;
        private DataGridView _dgvAuditLogs = null!;
        private Label _lblAuditCount = null!;
        private TextBox _txtOldValues = null!;
        private TextBox _txtNewValues = null!;

        // Pestaña 2: Historial de Estados de Flota
        private ComboBox _cboUnitSelector = null!;
        private DateTimePicker _dtpStatusStart = null!;
        private DateTimePicker _dtpStatusEnd = null!;
        private Button _btnSearchStatus = null!;
        private Button _btnExportStatusCsv = null!;
        private DataGridView _dgvStatusHistory = null!;
        private Label _lblStatusCount = null!;

        public FrmAuditLogViewer(AdminAuditRepository? auditRepo = null, MachineryRepository? machineryRepo = null)
        {
            _auditRepo = auditRepo ?? new AdminAuditRepository();
            _machineryRepo = machineryRepo ?? new MachineryRepository();
            InitializeComponent();
            LoadUnitsFilter();
            LoadAuditLogs();
            LoadStatusHistory();
        }

        private void InitializeComponent()
        {
            UITheme.ConfigureModuleForm(
                this,
                "Bitácora de Auditoría y Trazabilidad",
                new Size(1240, 760),
                new Size(980, 620));

            var headerPanel = UITheme.CreateModuleHeader(
                "Bitácora de Auditoría y Trazabilidad de Flota",
                "Registro inalterable de operaciones críticas (cancelaciones, ajustes de tarifa y cambios) e historial de horómetros.",
                badgeText: "Registro Inmutable",
                badgeBackColor: UITheme.DangerTint,
                badgeForeColor: UITheme.Danger);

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

            var tabAudit = new TabPage("Bitácora de Auditoría") { BackColor = UITheme.CanvasBg, Padding = new Padding(8) };
            BuildAuditTab(tabAudit);

            var tabStatus = new TabPage("Historial de Estados de Flota") { BackColor = UITheme.CanvasBg, Padding = new Padding(8) };
            BuildStatusHistoryTab(tabStatus);

            tabControl.TabPages.Add(tabAudit);
            tabControl.TabPages.Add(tabStatus);

            bodyWrap.Controls.Add(tabControl);

            Controls.Add(bodyWrap);
            Controls.Add(headerPanel);
        }

        private void BuildAuditTab(TabPage page)
        {
            var filterCard = UITheme.CreateCard("Filtros de Auditoría", out var filterBody, bodyPadding: new Padding(12, 8, 12, 8));
            filterCard.Dock = DockStyle.Top;
            filterCard.Height = 104;

            var filterLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 126f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 126f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 232f));

            _cboTargetTable = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboTargetTable.Items.AddRange(new object[]
            {
                new ComboOption("Todas", "Todos los módulos"),
                new ComboOption("MachineryModels", "Modelos de Maquinaria"),
                new ComboOption("Customers", "Clientes"),
                new ComboOption("MachineryUnits", "Unidades de Flota"),
                new ComboOption("RentalContractHeaders", "Contratos de Renta")
            });
            _cboTargetTable.SelectedIndex = 0;

            _cboOperationType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboOperationType.Items.AddRange(new object[]
            {
                new ComboOption("Todas", "Todas las acciones"),
                new ComboOption("INSERT", "Alta"),
                new ComboOption("UPDATE", "Actualización"),
                new ComboOption("DELETE", "Eliminación"),
                new ComboOption("ADJUSTMENT", "Ajuste / Baja"),
                new ComboOption("CANCELLATION", "Cancelación")
            });
            _cboOperationType.SelectedIndex = 0;

            _dtpAuditStart = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(-60) };
            _dtpAuditEnd = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(1) };

            var btnFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Padding = new Padding(0, 16, 0, 0)
            };

            _btnExportAuditCsv = UITheme.CreateSecondaryButton("Exportar CSV", 110, 30);
            _btnExportAuditCsv.Margin = new Padding(6, 0, 0, 0);
            _btnExportAuditCsv.Click += (_, _) => GridViewStyler.ExportDataGridViewToCsv(_dgvAuditLogs, "Bitacora_Auditoria.csv");

            _btnSearchAudit = UITheme.CreatePrimaryButton("Consultar", 104, 30);
            _btnSearchAudit.Margin = new Padding(0);
            _btnSearchAudit.Click += (_, _) => LoadAuditLogs();

            btnFlow.Controls.Add(_btnExportAuditCsv);
            btnFlow.Controls.Add(_btnSearchAudit);

            filterLayout.Controls.Add(UITheme.CreateStackedField("Módulo afectado", _cboTargetTable), 0, 0);
            filterLayout.Controls.Add(UITheme.CreateStackedField("Tipo de acción", _cboOperationType), 1, 0);
            filterLayout.Controls.Add(UITheme.CreateStackedField("Desde", _dtpAuditStart), 2, 0);
            filterLayout.Controls.Add(UITheme.CreateStackedField("Hasta", _dtpAuditEnd), 3, 0);
            filterLayout.Controls.Add(btnFlow, 4, 0);

            filterBody.Controls.Add(filterLayout);

            var spacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UITheme.CanvasBg };

            var split = UITheme.CreateSplitContainer(
                Orientation.Horizontal,
                initialDistance: 360,
                fixedPanel: FixedPanel.Panel2,
                fixedPanel2Size: 210);

            var gridCard = UITheme.CreateCard("Eventos Registrados", out var gridBody, bodyPadding: new Padding(12, 8, 12, 0));
            _dgvAuditLogs = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvAuditLogs, readOnly: true);
            _dgvAuditLogs.SelectionChanged += DgvAuditLogs_SelectionChanged;
            var footer = UITheme.CreateGridFooter(out _lblAuditCount);

            gridBody.Controls.Add(_dgvAuditLogs);
            gridBody.Controls.Add(footer);
            split.Panel1.Controls.Add(gridCard);

            // Panel comparativo Antes vs Después
            var diffCard = UITheme.CreateCard(
                "Comparativo del Cambio Seleccionado (Antes vs Después)",
                out var diffBody,
                bodyPadding: new Padding(12, 8, 12, 10));

            var detailsTable = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                BackColor = Color.Transparent
            };
            detailsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            detailsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            detailsTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 24f));
            detailsTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var oldHeader = new Label { Text = "Valor Anterior", Dock = DockStyle.Fill, Font = UITheme.FontLabel, ForeColor = UITheme.TextSecondary };
            var newHeader = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };
            var lblNewTitle = new Label { Text = "Valor Nuevo / Dictamen", AutoSize = true, Font = UITheme.FontLabel, ForeColor = UITheme.Primary, Margin = new Padding(0, 2, 12, 0) };
            var btnCopy = UITheme.CreateSecondaryButton("Copiar detalle", 104, 22, _toolTip, "Copiar valores anterior y nuevo al portapapeles");
            btnCopy.Font = new Font("Segoe UI", 7.75f, FontStyle.Bold);
            btnCopy.Margin = new Padding(0);
            btnCopy.Click += (_, _) =>
            {
                Clipboard.SetText($"ANTERIOR:\n{_txtOldValues.Text}\n\nNUEVO:\n{_txtNewValues.Text}");
                ErrorHandler.ShowInfo("Detalle copiado al portapapeles.", "Copiado");
            };
            newHeader.Controls.Add(lblNewTitle);
            newHeader.Controls.Add(btnCopy);

            _txtOldValues = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                Dock = DockStyle.Fill,
                ScrollBars = ScrollBars.Vertical,
                BackColor = UITheme.SubtleBg,
                Font = new Font("Consolas", 9f),
                Margin = new Padding(0, 2, 6, 0)
            };
            _txtNewValues = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                Dock = DockStyle.Fill,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.White,
                Font = new Font("Consolas", 9f),
                Margin = new Padding(6, 2, 0, 0)
            };

            detailsTable.Controls.Add(oldHeader, 0, 0);
            detailsTable.Controls.Add(newHeader, 1, 0);
            detailsTable.Controls.Add(_txtOldValues, 0, 1);
            detailsTable.Controls.Add(_txtNewValues, 1, 1);

            diffBody.Controls.Add(detailsTable);
            split.Panel2.Controls.Add(diffCard);

            page.Controls.Add(split);
            page.Controls.Add(spacer);
            page.Controls.Add(filterCard);
        }

        private void BuildStatusHistoryTab(TabPage page)
        {
            var filterCard = UITheme.CreateCard("Filtros de Historial de Flota", out var filterBody, bodyPadding: new Padding(12, 8, 12, 8));
            filterCard.Dock = DockStyle.Top;
            filterCard.Height = 104;

            var filterLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 232f));

            _cboUnitSelector = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _dtpStatusStart = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(-60) };
            _dtpStatusEnd = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(1) };

            var btnFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Padding = new Padding(0, 16, 0, 0)
            };

            _btnExportStatusCsv = UITheme.CreateSecondaryButton("Exportar CSV", 110, 30);
            _btnExportStatusCsv.Margin = new Padding(6, 0, 0, 0);
            _btnExportStatusCsv.Click += (_, _) => GridViewStyler.ExportDataGridViewToCsv(_dgvStatusHistory, "Historial_Estados_Unidades.csv");

            _btnSearchStatus = UITheme.CreatePrimaryButton("Consultar", 104, 30);
            _btnSearchStatus.Margin = new Padding(0);
            _btnSearchStatus.Click += (_, _) => LoadStatusHistory();

            btnFlow.Controls.Add(_btnExportStatusCsv);
            btnFlow.Controls.Add(_btnSearchStatus);

            filterLayout.Controls.Add(UITheme.CreateStackedField("Unidad de maquinaria", _cboUnitSelector), 0, 0);
            filterLayout.Controls.Add(UITheme.CreateStackedField("Desde", _dtpStatusStart), 1, 0);
            filterLayout.Controls.Add(UITheme.CreateStackedField("Hasta", _dtpStatusEnd), 2, 0);
            filterLayout.Controls.Add(btnFlow, 3, 0);

            filterBody.Controls.Add(filterLayout);

            var spacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = UITheme.CanvasBg };

            var gridCard = UITheme.CreateCard("Transiciones de Estado y Horómetro", out var gridBody, bodyPadding: new Padding(12, 8, 12, 0));
            _dgvStatusHistory = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvStatusHistory, readOnly: true);
            var footer = UITheme.CreateGridFooter(out _lblStatusCount);

            gridBody.Controls.Add(_dgvStatusHistory);
            gridBody.Controls.Add(footer);

            page.Controls.Add(gridCard);
            page.Controls.Add(spacer);
            page.Controls.Add(filterCard);
        }

        private void LoadUnitsFilter()
        {
            try
            {
                var dtUnits = _machineryRepo.SearchMachineryUnits();
                var displayTable = new DataTable();
                displayTable.Columns.Add("UnitId", typeof(int));
                displayTable.Columns.Add("DisplayLabel", typeof(string));
                displayTable.Rows.Add(0, "Todas las unidades de la flota");

                foreach (DataRow row in dtUnits.Rows)
                {
                    int id = Convert.ToInt32(row["UnitId"]);
                    string code = row["UnitInternalCode"]?.ToString() ?? $"#{id}";
                    string model = dtUnits.Columns.Contains("ModelName") ? row["ModelName"]?.ToString() ?? string.Empty : string.Empty;
                    displayTable.Rows.Add(id, string.IsNullOrWhiteSpace(model) ? code : $"{code} — {model}");
                }

                _cboUnitSelector.DisplayMember = "DisplayLabel";
                _cboUnitSelector.ValueMember = "UnitId";
                _cboUnitSelector.DataSource = displayTable;
                _cboUnitSelector.SelectedIndex = 0;
            }
            catch
            {
                var fallback = new DataTable();
                fallback.Columns.Add("UnitId", typeof(int));
                fallback.Columns.Add("DisplayLabel", typeof(string));
                fallback.Rows.Add(0, "Todas las unidades de la flota");
                _cboUnitSelector.DisplayMember = "DisplayLabel";
                _cboUnitSelector.ValueMember = "UnitId";
                _cboUnitSelector.DataSource = fallback;
            }
        }

        private void LoadAuditLogs()
        {
            try
            {
                Cursor = Cursors.WaitCursor;

                string tableVal = UITheme.GetSelectedComboValue(_cboTargetTable, "Todas");
                string opVal = UITheme.GetSelectedComboValue(_cboOperationType, "Todas");
                string? table = string.Equals(tableVal, "Todas", StringComparison.OrdinalIgnoreCase) ? null : tableVal;
                string? op = string.Equals(opVal, "Todas", StringComparison.OrdinalIgnoreCase) ? null : opVal;

                var dt = _auditRepo.GetAuditLogs(table, op, _dtpAuditStart.Value, _dtpAuditEnd.Value);
                _dgvAuditLogs.DataSource = dt;

                GridViewStyler.HideColumns(_dgvAuditLogs, "OldValues", "NewValues", "EmployeeId", "EmployeeNumber");
                GridViewStyler.FormatColumn(_dgvAuditLogs, "AuditLogId", "ID", fillWeight: 42f);
                GridViewStyler.FormatColumn(_dgvAuditLogs, "EventDateTime", "Fecha y Hora", fillWeight: 105f);
                GridViewStyler.FormatColumn(_dgvAuditLogs, "SqlLoginName", "Usuario SQL", fillWeight: 105f);
                GridViewStyler.FormatColumn(_dgvAuditLogs, "EmployeeFullName", "Responsable", fillWeight: 130f);
                GridViewStyler.FormatColumn(_dgvAuditLogs, "TargetTable", "Módulo", fillWeight: 120f);
                GridViewStyler.FormatColumn(_dgvAuditLogs, "OperationType", "Acción", fillWeight: 85f);
                GridViewStyler.FormatColumn(_dgvAuditLogs, "AffectedRecordId", "Reg. #", fillWeight: 56f);
                GridViewStyler.FormatColumn(_dgvAuditLogs, "HostName", "Equipo", fillWeight: 95f);

                UITheme.UpdateGridCount(_lblAuditCount, dt.Rows.Count, "evento auditado", "eventos auditados");

                if (dt.Rows.Count > 0)
                {
                    _dgvAuditLogs.Rows[0].Selected = true;
                    DgvAuditLogs_SelectionChanged(null, EventArgs.Empty);
                }
                else
                {
                    _txtOldValues.Text = string.Empty;
                    _txtNewValues.Text = string.Empty;
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Consulta de Bitácora de Auditoría");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void DgvAuditLogs_SelectionChanged(object? sender, EventArgs e)
        {
            if (_dgvAuditLogs.CurrentRow?.DataBoundItem is DataRowView rowView)
            {
                var row = rowView.Row;
                _txtOldValues.Text = row["OldValues"] != DBNull.Value && !string.IsNullOrWhiteSpace(row["OldValues"].ToString())
                    ? row["OldValues"].ToString()
                    : "(Sin valores anteriores)";
                _txtNewValues.Text = row["NewValues"] != DBNull.Value && !string.IsNullOrWhiteSpace(row["NewValues"].ToString())
                    ? row["NewValues"].ToString()
                    : "(Sin valores nuevos)";
            }
        }

        private void LoadStatusHistory()
        {
            try
            {
                Cursor = Cursors.WaitCursor;

                int? unitId = _cboUnitSelector.SelectedValue != null && int.TryParse(_cboUnitSelector.SelectedValue.ToString(), out int uId) && uId > 0
                    ? uId
                    : null;

                var dt = _auditRepo.GetUnitStatusHistory(unitId, _dtpStatusStart.Value, _dtpStatusEnd.Value);
                _dgvStatusHistory.DataSource = dt;

                GridViewStyler.HideColumns(
                    _dgvStatusHistory,
                    "UnitId", "PreviousStatusId", "PreviousStatusCode", "NewStatusId", "NewStatusCode", "ChangedByEmployeeId");

                GridViewStyler.FormatColumn(_dgvStatusHistory, "StatusHistoryId", "ID", fillWeight: 40f);
                GridViewStyler.FormatColumn(_dgvStatusHistory, "UnitInternalCode", "Unidad", fillWeight: 78f);
                GridViewStyler.FormatColumn(_dgvStatusHistory, "SerialNumber", "No. Serie", fillWeight: 95f);
                GridViewStyler.FormatColumn(_dgvStatusHistory, "PreviousStatusName", "Estado Anterior", fillWeight: 95f);
                GridViewStyler.FormatColumn(_dgvStatusHistory, "NewStatusName", "Nuevo Estado", fillWeight: 95f);
                GridViewStyler.FormatColumn(_dgvStatusHistory, "HourMeterSnapshot", "Horómetro (h)", "N1", alignRight: true, fillWeight: 82f);
                GridViewStyler.FormatColumn(_dgvStatusHistory, "ChangeReason", "Motivo", fillWeight: 165f);
                GridViewStyler.FormatColumn(_dgvStatusHistory, "ChangedByEmployeeFullName", "Responsable", fillWeight: 115f);
                GridViewStyler.FormatColumn(_dgvStatusHistory, "ChangedAt", "Fecha y Hora", fillWeight: 96f);

                UITheme.UpdateGridCount(_lblStatusCount, dt.Rows.Count, "transición registrada", "transiciones registradas");
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Consulta de Historial de Estados");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }
    }
}
