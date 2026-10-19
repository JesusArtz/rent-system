using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MachineryRentalSystem.Data.Repositories;
using MachineryRentalSystem.Utils.Helpers;

namespace MachineryRentalSystem.Forms.Administration
{
    /// <summary>
    /// Visor de auditoría inmutable del sistema (dbo.AuditLogs)
    /// y trazabilidad de transiciones de estado de maquinaria (dbo.UnitStatusHistory).
    /// </summary>
    public sealed class FrmAuditLogViewer : Form
    {
        private readonly AdminAuditRepository _auditRepo;

        // Pestaña 1: Bitácora de Auditoría
        private ComboBox _cboTargetTable = null!;
        private ComboBox _cboOperationType = null!;
        private DateTimePicker _dtpAuditStart = null!;
        private DateTimePicker _dtpAuditEnd = null!;
        private Button _btnSearchAudit = null!;
        private Button _btnExportAuditCsv = null!;
        private DataGridView _dgvAuditLogs = null!;
        private TextBox _txtOldValues = null!;
        private TextBox _txtNewValues = null!;

        // Pestaña 2: Historial de Estados
        private NumericUpDown _nudUnitId = null!;
        private DateTimePicker _dtpStatusStart = null!;
        private DateTimePicker _dtpStatusEnd = null!;
        private Button _btnSearchStatus = null!;
        private Button _btnExportStatusCsv = null!;
        private DataGridView _dgvStatusHistory = null!;

        public FrmAuditLogViewer(AdminAuditRepository? auditRepo = null)
        {
            _auditRepo = auditRepo ?? new AdminAuditRepository();
            InitializeComponent();
            LoadAuditLogs();
            LoadStatusHistory();
        }

        private void InitializeComponent()
        {
            Text = "Bitácora de Auditoría Inmutable e Historial de Estados — MachineryRentalDB";
            Size = new Size(1150, 720);
            MinimumSize = new Size(950, 600);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9.25f, FontStyle.Regular);
            BackColor = GridViewStyler.CorporateSurfaceLight;

            // Encabezado
            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 60,
                BackColor = GridViewStyler.CorporateDarkNavy,
                Padding = new Padding(20, 10, 20, 10)
            };

            var lblTitle = new Label
            {
                Text = "Módulo de Auditoría Inmutable y Trazabilidad de Inventario",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 8)
            };

            var lblSubtitle = new Label
            {
                Text = "Registro inalterable de operaciones críticas DDL/DML, cancelaciones, ajustes de tarifa y evolución de horómetros",
                ForeColor = Color.FromArgb(200, 215, 235),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                AutoSize = true,
                Location = new Point(18, 33)
            };

            headerPanel.Controls.Add(lblTitle);
            headerPanel.Controls.Add(lblSubtitle);

            // TabControl
            var tabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                Padding = new Point(12, 6),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };

            // Pestaña 1: AuditLogs
            var tabAudit = new TabPage("Bitácora de Auditoría Inmutable (dbo.AuditLogs)")
            {
                BackColor = GridViewStyler.CorporateSurfaceLight,
                Padding = new Padding(10)
            };
            BuildAuditTab(tabAudit);

            // Pestaña 2: UnitStatusHistory
            var tabStatus = new TabPage("Historial de Estados y Horómetro (dbo.UnitStatusHistory)")
            {
                BackColor = GridViewStyler.CorporateSurfaceLight,
                Padding = new Padding(10)
            };
            BuildStatusHistoryTab(tabStatus);

            tabControl.TabPages.Add(tabAudit);
            tabControl.TabPages.Add(tabStatus);

            var mainContainer = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12) };
            mainContainer.Controls.Add(tabControl);

            Controls.Add(mainContainer);
            Controls.Add(headerPanel);
        }

        private void BuildAuditTab(TabPage page)
        {
            var filterPanel = new GroupBox
            {
                Text = "Filtros de Auditoría",
                Dock = DockStyle.Top,
                Height = 75,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                Padding = new Padding(8, 4, 8, 4)
            };

            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoScroll = true
            };

            flow.Controls.Add(new Label { Text = "Tabla:", AutoSize = true, Margin = new Padding(4, 8, 2, 0), Font = new Font("Segoe UI", 8.75f) });
            _cboTargetTable = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150, Margin = new Padding(2, 5, 8, 0) };
            _cboTargetTable.Items.AddRange(new object[] { "Todas", "MachineryModels", "Customers", "MachineryUnits", "RentalContractHeaders" });
            _cboTargetTable.SelectedIndex = 0;
            flow.Controls.Add(_cboTargetTable);

            flow.Controls.Add(new Label { Text = "Operación:", AutoSize = true, Margin = new Padding(4, 8, 2, 0), Font = new Font("Segoe UI", 8.75f) });
            _cboOperationType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130, Margin = new Padding(2, 5, 8, 0) };
            _cboOperationType.Items.AddRange(new object[] { "Todas", "INSERT", "UPDATE", "DELETE", "ADJUSTMENT", "CANCELLATION" });
            _cboOperationType.SelectedIndex = 0;
            flow.Controls.Add(_cboOperationType);

            flow.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Margin = new Padding(4, 8, 2, 0), Font = new Font("Segoe UI", 8.75f) });
            _dtpAuditStart = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(-60), Width = 100, Margin = new Padding(2, 5, 8, 0) };
            flow.Controls.Add(_dtpAuditStart);

            flow.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Margin = new Padding(4, 8, 2, 0), Font = new Font("Segoe UI", 8.75f) });
            _dtpAuditEnd = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(1), Width = 100, Margin = new Padding(2, 5, 8, 0) };
            flow.Controls.Add(_dtpAuditEnd);

            _btnSearchAudit = GridViewStyler.CreateActionButton("Consultar Bitácora", GridViewStyler.CorporatePrimaryBlue, 150, 28);
            _btnSearchAudit.Click += (s, e) => LoadAuditLogs();
            flow.Controls.Add(_btnSearchAudit);

            _btnExportAuditCsv = GridViewStyler.CreateActionButton("Exportar CSV", GridViewStyler.CorporateSuccessGreen, 120, 28);
            _btnExportAuditCsv.Click += (s, e) => GridViewStyler.ExportDataGridViewToCsv(_dgvAuditLogs, "Bitacora_Auditoria.csv");
            flow.Controls.Add(_btnExportAuditCsv);

            filterPanel.Controls.Add(flow);

            // Split para Grilla (Arriba) y Detalles JSON/Texto (Abajo)
            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterDistance = 330,
                FixedPanel = FixedPanel.Panel2
            };

            _dgvAuditLogs = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvAuditLogs, readOnly: true);
            _dgvAuditLogs.SelectionChanged += DgvAuditLogs_SelectionChanged;
            split.Panel1.Controls.Add(_dgvAuditLogs);

            // Panel inferior con Valores Anteriores y Valores Nuevos
            var detailsTable = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                Padding = new Padding(4)
            };
            detailsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            detailsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

            detailsTable.Controls.Add(new Label { Text = "Valores Anteriores (OldValues):", AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) }, 0, 0);
            detailsTable.Controls.Add(new Label { Text = "Valores Nuevos (NewValues):", AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) }, 1, 0);

            _txtOldValues = new TextBox { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical, BackColor = Color.White };
            _txtNewValues = new TextBox { Multiline = true, ReadOnly = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical, BackColor = Color.White };

            detailsTable.Controls.Add(_txtOldValues, 0, 1);
            detailsTable.Controls.Add(_txtNewValues, 1, 1);

            split.Panel2.Controls.Add(detailsTable);

            page.Controls.Add(split);
            page.Controls.Add(filterPanel);
        }

        private void BuildStatusHistoryTab(TabPage page)
        {
            var filterPanel = new GroupBox
            {
                Text = "Filtros de Historial de Estados",
                Dock = DockStyle.Top,
                Height = 75,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                Padding = new Padding(8, 4, 8, 4)
            };

            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoScroll = true
            };

            flow.Controls.Add(new Label { Text = "ID Unidad (0 = Todas):", AutoSize = true, Margin = new Padding(4, 8, 2, 0), Font = new Font("Segoe UI", 8.75f) });
            _nudUnitId = new NumericUpDown { Minimum = 0m, Maximum = 999999m, Value = 0m, Width = 80, Margin = new Padding(2, 5, 8, 0) };
            flow.Controls.Add(_nudUnitId);

            flow.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Margin = new Padding(4, 8, 2, 0), Font = new Font("Segoe UI", 8.75f) });
            _dtpStatusStart = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(-60), Width = 100, Margin = new Padding(2, 5, 8, 0) };
            flow.Controls.Add(_dtpStatusStart);

            flow.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Margin = new Padding(4, 8, 2, 0), Font = new Font("Segoe UI", 8.75f) });
            _dtpStatusEnd = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(1), Width = 100, Margin = new Padding(2, 5, 8, 0) };
            flow.Controls.Add(_dtpStatusEnd);

            _btnSearchStatus = GridViewStyler.CreateActionButton("Consultar Historial", GridViewStyler.CorporatePrimaryBlue, 150, 28);
            _btnSearchStatus.Click += (s, e) => LoadStatusHistory();
            flow.Controls.Add(_btnSearchStatus);

            _btnExportStatusCsv = GridViewStyler.CreateActionButton("Exportar CSV", GridViewStyler.CorporateSuccessGreen, 120, 28);
            _btnExportStatusCsv.Click += (s, e) => GridViewStyler.ExportDataGridViewToCsv(_dgvStatusHistory, "Historial_Estados_Unidades.csv");
            flow.Controls.Add(_btnExportStatusCsv);

            filterPanel.Controls.Add(flow);

            _dgvStatusHistory = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvStatusHistory, readOnly: true);

            page.Controls.Add(_dgvStatusHistory);
            page.Controls.Add(filterPanel);
        }

        private void LoadAuditLogs()
        {
            try
            {
                Cursor = Cursors.WaitCursor;

                string? table = _cboTargetTable.SelectedIndex > 0 ? _cboTargetTable.SelectedItem?.ToString() : null;
                string? op = _cboOperationType.SelectedIndex > 0 ? _cboOperationType.SelectedItem?.ToString() : null;

                var dt = _auditRepo.GetAuditLogs(table, op, _dtpAuditStart.Value, _dtpAuditEnd.Value);
                _dgvAuditLogs.DataSource = dt;

                if (_dgvAuditLogs.Columns.Contains("AuditLogId")) _dgvAuditLogs.Columns["AuditLogId"].HeaderText = "ID Evento";
                if (_dgvAuditLogs.Columns.Contains("EventDateTime")) _dgvAuditLogs.Columns["EventDateTime"].HeaderText = "Fecha y Hora";
                if (_dgvAuditLogs.Columns.Contains("SqlLoginName")) _dgvAuditLogs.Columns["SqlLoginName"].HeaderText = "Login SQL";
                if (_dgvAuditLogs.Columns.Contains("EmployeeFullName")) _dgvAuditLogs.Columns["EmployeeFullName"].HeaderText = "Empleado Responsable";
                if (_dgvAuditLogs.Columns.Contains("TargetTable")) _dgvAuditLogs.Columns["TargetTable"].HeaderText = "Tabla Afectada";
                if (_dgvAuditLogs.Columns.Contains("OperationType")) _dgvAuditLogs.Columns["OperationType"].HeaderText = "Operación";
                if (_dgvAuditLogs.Columns.Contains("AffectedRecordId")) _dgvAuditLogs.Columns["AffectedRecordId"].HeaderText = "ID Registro";
                if (_dgvAuditLogs.Columns.Contains("HostName")) _dgvAuditLogs.Columns["HostName"].HeaderText = "Equipo Cliente";
                if (_dgvAuditLogs.Columns.Contains("OldValues")) _dgvAuditLogs.Columns["OldValues"].Visible = false;
                if (_dgvAuditLogs.Columns.Contains("NewValues")) _dgvAuditLogs.Columns["NewValues"].Visible = false;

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
            if (_dgvAuditLogs.CurrentRow == null || _dgvAuditLogs.CurrentRow.DataBoundItem == null)
                return;

            if (_dgvAuditLogs.CurrentRow.DataBoundItem is DataRowView rowView)
            {
                var row = rowView.Row;
                _txtOldValues.Text = row["OldValues"] != DBNull.Value ? row["OldValues"].ToString() : "(Sin valores previos)";
                _txtNewValues.Text = row["NewValues"] != DBNull.Value ? row["NewValues"].ToString() : "(Sin valores nuevos)";
            }
        }

        private void LoadStatusHistory()
        {
            try
            {
                Cursor = Cursors.WaitCursor;

                int? unitId = _nudUnitId.Value > 0 ? Convert.ToInt32(_nudUnitId.Value) : null;
                var dt = _auditRepo.GetUnitStatusHistory(unitId, _dtpStatusStart.Value, _dtpStatusEnd.Value);
                _dgvStatusHistory.DataSource = dt;

                if (_dgvStatusHistory.Columns.Contains("StatusHistoryId")) _dgvStatusHistory.Columns["StatusHistoryId"].HeaderText = "ID Historial";
                if (_dgvStatusHistory.Columns.Contains("UnitInternalCode")) _dgvStatusHistory.Columns["UnitInternalCode"].HeaderText = "Cód. Unidad";
                if (_dgvStatusHistory.Columns.Contains("SerialNumber")) _dgvStatusHistory.Columns["SerialNumber"].HeaderText = "No. Serie";
                if (_dgvStatusHistory.Columns.Contains("PreviousStatusName")) _dgvStatusHistory.Columns["PreviousStatusName"].HeaderText = "Estado Anterior";
                if (_dgvStatusHistory.Columns.Contains("NewStatusName")) _dgvStatusHistory.Columns["NewStatusName"].HeaderText = "Nuevo Estado";
                if (_dgvStatusHistory.Columns.Contains("HourMeterSnapshot")) _dgvStatusHistory.Columns["HourMeterSnapshot"].HeaderText = "Horómetro (h)";
                if (_dgvStatusHistory.Columns.Contains("ChangeReason")) _dgvStatusHistory.Columns["ChangeReason"].HeaderText = "Motivo de Transición";
                if (_dgvStatusHistory.Columns.Contains("ChangedByEmployeeFullName")) _dgvStatusHistory.Columns["ChangedByEmployeeFullName"].HeaderText = "Operador / Empleado";
                if (_dgvStatusHistory.Columns.Contains("ChangedAt")) _dgvStatusHistory.Columns["ChangedAt"].HeaderText = "Fecha y Hora";
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Consulta de Historial de Estados de Maquinaria");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }
    }
}
