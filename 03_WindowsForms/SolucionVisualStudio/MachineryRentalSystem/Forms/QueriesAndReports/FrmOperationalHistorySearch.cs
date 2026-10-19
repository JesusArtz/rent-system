using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MachineryRentalSystem.Data.Repositories;
using MachineryRentalSystem.Utils.Helpers;

namespace MachineryRentalSystem.Forms.QueriesAndReports
{
    /// <summary>
    /// Formulario de consulta histórica multicriterio para contratos de renta e inspecciones de devolución.
    /// Consume vw_RentalContractsFullSummary y vw_ReturnInspectionsWithDamages.
    /// </summary>
    public sealed class FrmOperationalHistorySearch : Form
    {
        private readonly ReportRepository _reportRepo;
        private readonly CatalogRepository _catalogRepo;

        // Controles de Filtrado
        private ComboBox _cboViewMode = null!;
        private DateTimePicker _dtpStartDate = null!;
        private DateTimePicker _dtpEndDate = null!;
        private ComboBox _cboBranch = null!;
        private ComboBox _cboStatus = null!;
        private TextBox _txtSearchText = null!;
        private Button _btnSearch = null!;
        private Button _btnClear = null!;
        private Button _btnExportCsv = null!;

        // Grilla y Franja de Resumen KPI
        private DataGridView _dgvHistory = null!;
        private Label _lblTotalRecords = null!;
        private Label _lblTotalFinancialAmount = null!;

        public FrmOperationalHistorySearch(
            ReportRepository? reportRepo = null,
            CatalogRepository? catalogRepo = null)
        {
            _reportRepo = reportRepo ?? new ReportRepository();
            _catalogRepo = catalogRepo ?? new CatalogRepository();
            InitializeComponent();
            LoadBranches();
            PopulateStatusFilter();
            ExecuteSearch();
        }

        private void InitializeComponent()
        {
            Text = "Consulta Histórica Multicriterio de Contratos y Devoluciones — MachineryRentalDB";
            Size = new Size(1150, 720);
            MinimumSize = new Size(950, 600);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9.25f, FontStyle.Regular);
            BackColor = GridViewStyler.CorporateSurfaceLight;

            // 1. Encabezado Corporativo
            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 60,
                BackColor = GridViewStyler.CorporateDarkNavy,
                Padding = new Padding(20, 10, 20, 10)
            };

            var lblTitle = new Label
            {
                Text = "Consulta Histórica Multicriterio de Operaciones",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 8)
            };

            var lblSubtitle = new Label
            {
                Text = "Trazabilidad completa de contratos de renta emitidos e inspecciones técnicas de retorno con cálculo de daños",
                ForeColor = Color.FromArgb(200, 215, 235),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                AutoSize = true,
                Location = new Point(18, 33)
            };

            headerPanel.Controls.Add(lblTitle);
            headerPanel.Controls.Add(lblSubtitle);

            // 2. Barra de Filtros
            var filterContainer = new GroupBox
            {
                Text = "Filtros de Búsqueda Multicriterio",
                Dock = DockStyle.Top,
                Height = 115,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                Padding = new Padding(10, 5, 10, 5)
            };

            var filterLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = 2,
                Padding = new Padding(4)
            };
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 15f));

            // Fila 1: Modo de Vista, Fechas Desde/Hasta, Botones
            _cboViewMode = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9f, FontStyle.Regular)
            };
            _cboViewMode.Items.Add("Contratos de Renta (vw_RentalContractsFullSummary)");
            _cboViewMode.Items.Add("Inspecciones de Devolución (vw_ReturnInspectionsWithDamages)");
            _cboViewMode.SelectedIndex = 0;
            _cboViewMode.SelectedIndexChanged += (s, e) => { PopulateStatusFilter(); ExecuteSearch(); };

            _dtpStartDate = new DateTimePicker
            {
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today.AddDays(-60),
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9f, FontStyle.Regular)
            };

            _dtpEndDate = new DateTimePicker
            {
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today.AddDays(1),
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9f, FontStyle.Regular)
            };

            _cboBranch = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9f, FontStyle.Regular)
            };

            _btnSearch = GridViewStyler.CreateActionButton("Buscar Historial", GridViewStyler.CorporatePrimaryBlue, 130, 28);
            _btnSearch.Click += (s, e) => ExecuteSearch();

            // Fila 2: Estatus, Texto libre, Limpiar, Exportar
            _cboStatus = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9f, FontStyle.Regular)
            };

            _txtSearchText = new TextBox
            {
                PlaceholderText = "Folio, Razón Social, RFC o Serie...",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9f, FontStyle.Regular)
            };
            _txtSearchText.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) ExecuteSearch(); };

            var buttonsFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Margin = new Padding(0)
            };

            _btnClear = GridViewStyler.CreateActionButton("Limpiar", GridViewStyler.CorporateDarkNavy, 85, 28);
            _btnClear.Click += (s, e) => ResetFilters();

            _btnExportCsv = GridViewStyler.CreateActionButton("Exportar CSV", GridViewStyler.CorporateSuccessGreen, 120, 28);
            _btnExportCsv.Click += (s, e) => GridViewStyler.ExportDataGridViewToCsv(_dgvHistory, "Historico_Operaciones.csv");

            buttonsFlow.Controls.Add(_btnClear);
            buttonsFlow.Controls.Add(_btnExportCsv);

            // Agregar a layout
            filterLayout.Controls.Add(new Label { Text = "Modo de Consulta:", AutoSize = true, Font = new Font("Segoe UI", 8.25f) }, 0, 0);
            filterLayout.Controls.Add(_cboViewMode, 0, 1);

            filterLayout.Controls.Add(new Label { Text = "Rango de Fechas (Desde / Hasta):", AutoSize = true, Font = new Font("Segoe UI", 8.25f) }, 1, 0);
            var dateFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Margin = new Padding(0) };
            _dtpStartDate.Width = 100;
            _dtpEndDate.Width = 100;
            dateFlow.Controls.Add(_dtpStartDate);
            dateFlow.Controls.Add(_dtpEndDate);
            filterLayout.Controls.Add(dateFlow, 1, 1);

            filterLayout.Controls.Add(new Label { Text = "Sucursal Operativa:", AutoSize = true, Font = new Font("Segoe UI", 8.25f) }, 2, 0);
            filterLayout.Controls.Add(_cboBranch, 2, 1);

            filterLayout.Controls.Add(new Label { Text = "Estatus y Filtro de Texto:", AutoSize = true, Font = new Font("Segoe UI", 8.25f) }, 3, 0);
            var filterTextFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Margin = new Padding(0) };
            _cboStatus.Width = 100;
            _txtSearchText.Width = 135;
            filterTextFlow.Controls.Add(_cboStatus);
            filterTextFlow.Controls.Add(_txtSearchText);
            filterLayout.Controls.Add(filterTextFlow, 3, 1);

            filterLayout.Controls.Add(_btnSearch, 4, 0);
            filterLayout.Controls.Add(buttonsFlow, 4, 1);

            filterContainer.Controls.Add(filterLayout);

            // 3. Franja KPI de Resumen
            var kpiPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 36,
                BackColor = Color.FromArgb(232, 238, 245),
                Padding = new Padding(16, 8, 16, 8)
            };

            _lblTotalRecords = new Label
            {
                Text = "Total de Registros: 0",
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = GridViewStyler.CorporateDarkNavy,
                Location = new Point(16, 8)
            };

            _lblTotalFinancialAmount = new Label
            {
                Text = "Importe Acumulado: $0.00 MXN",
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = GridViewStyler.CorporateSuccessGreen,
                Anchor = AnchorStyles.Right,
                Location = new Point(780, 8)
            };

            kpiPanel.Controls.Add(_lblTotalRecords);
            kpiPanel.Controls.Add(_lblTotalFinancialAmount);

            // 4. Grilla de Resultados
            _dgvHistory = new DataGridView
            {
                Dock = DockStyle.Fill
            };
            GridViewStyler.ApplyCorporateStyle(_dgvHistory, readOnly: true);

            var mainContainer = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12)
            };
            mainContainer.Controls.Add(_dgvHistory);
            mainContainer.Controls.Add(kpiPanel);
            mainContainer.Controls.Add(filterContainer);

            Controls.Add(mainContainer);
            Controls.Add(headerPanel);
        }

        private void LoadBranches()
        {
            try
            {
                var table = _catalogRepo.GetBranches(true);
                var rowAll = table.NewRow();
                rowAll["BranchId"] = 0;
                rowAll["BranchName"] = "-- Todas las Sucursales --";
                table.Rows.InsertAt(rowAll, 0);

                _cboBranch.DataSource = table;
                _cboBranch.DisplayMember = "BranchName";
                _cboBranch.ValueMember = "BranchId";
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Sucursales");
            }
        }

        private void PopulateStatusFilter()
        {
            _cboStatus.Items.Clear();
            _cboStatus.Items.Add("Todos");

            if (_cboViewMode.SelectedIndex == 0) // Contratos
            {
                _cboStatus.Items.Add("Draft");
                _cboStatus.Items.Add("Active");
                _cboStatus.Items.Add("Completed");
                _cboStatus.Items.Add("Cancelled");
                _cboStatus.Items.Add("Overdue");
            }
            else // Inspecciones
            {
                _cboStatus.Items.Add("ApprovedClean");
                _cboStatus.Items.Add("ApprovedWithCharges");
                _cboStatus.Items.Add("RequiresMaintenance");
            }

            _cboStatus.SelectedIndex = 0;
        }

        private void ResetFilters()
        {
            _dtpStartDate.Value = DateTime.Today.AddDays(-60);
            _dtpEndDate.Value = DateTime.Today.AddDays(1);
            if (_cboBranch.Items.Count > 0) _cboBranch.SelectedIndex = 0;
            _cboStatus.SelectedIndex = 0;
            _txtSearchText.Text = string.Empty;
            ExecuteSearch();
        }

        private void ExecuteSearch()
        {
            try
            {
                Cursor = Cursors.WaitCursor;

                string viewMode = _cboViewMode.SelectedIndex == 0 ? "CONTRACTS" : "INSPECTIONS";
                int? branchId = _cboBranch.SelectedValue is int bId && bId > 0 ? bId : null;
                string? status = _cboStatus.SelectedItem?.ToString();

                var table = _reportRepo.SearchOperationalHistory(
                    viewMode,
                    _dtpStartDate.Value,
                    _dtpEndDate.Value,
                    branchId,
                    status,
                    _txtSearchText.Text);

                _dgvHistory.DataSource = table;
                FormatGridHeaders(viewMode);

                // Calcular KPIs de la consulta
                _lblTotalRecords.Text = $"Total de Registros: {table.Rows.Count:N0}";

                decimal totalFinancial = 0m;
                if (viewMode == "CONTRACTS" && table.Columns.Contains("TotalAmount"))
                {
                    foreach (DataRow r in table.Rows)
                    {
                        if (r["TotalAmount"] != DBNull.Value)
                            totalFinancial += Convert.ToDecimal(r["TotalAmount"]);
                    }
                    _lblTotalFinancialAmount.Text = $"Importe Contratado: {MetricUnitFormatter.FormatCurrency(totalFinancial)}";
                }
                else if (viewMode == "INSPECTIONS" && table.Columns.Contains("TotalExtraChargeAmount"))
                {
                    foreach (DataRow r in table.Rows)
                    {
                        if (r["TotalExtraChargeAmount"] != DBNull.Value)
                            totalFinancial += Convert.ToDecimal(r["TotalExtraChargeAmount"]);
                    }
                    _lblTotalFinancialAmount.Text = $"Total Recargos/Daños: {MetricUnitFormatter.FormatCurrency(totalFinancial)}";
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Búsqueda Histórica de Operaciones");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void FormatGridHeaders(string viewMode)
        {
            if (viewMode == "CONTRACTS")
            {
                if (_dgvHistory.Columns.Contains("ContractId")) _dgvHistory.Columns["ContractId"].HeaderText = "ID";
                if (_dgvHistory.Columns.Contains("ContractFolio")) _dgvHistory.Columns["ContractFolio"].HeaderText = "Folio Contrato";
                if (_dgvHistory.Columns.Contains("CustomerCode")) _dgvHistory.Columns["CustomerCode"].HeaderText = "Cód. Cliente";
                if (_dgvHistory.Columns.Contains("LegalName")) _dgvHistory.Columns["LegalName"].HeaderText = "Cliente / Razón Social";
                if (_dgvHistory.Columns.Contains("BranchName")) _dgvHistory.Columns["BranchName"].HeaderText = "Sucursal";
                if (_dgvHistory.Columns.Contains("EmployeeFullName")) _dgvHistory.Columns["EmployeeFullName"].HeaderText = "Asesor Comercial";
                if (_dgvHistory.Columns.Contains("ContractDate")) _dgvHistory.Columns["ContractDate"].HeaderText = "Fecha Contrato";
                if (_dgvHistory.Columns.Contains("ScheduledStartDate")) _dgvHistory.Columns["ScheduledStartDate"].HeaderText = "Inicio";
                if (_dgvHistory.Columns.Contains("ScheduledEndDate")) _dgvHistory.Columns["ScheduledEndDate"].HeaderText = "Fin Programado";
                if (_dgvHistory.Columns.Contains("TotalUnitsRented")) _dgvHistory.Columns["TotalUnitsRented"].HeaderText = "Unidades";
                if (_dgvHistory.Columns.Contains("SubtotalAmount")) _dgvHistory.Columns["SubtotalAmount"].HeaderText = "Subtotal ($)";
                if (_dgvHistory.Columns.Contains("TransportFee")) _dgvHistory.Columns["TransportFee"].HeaderText = "Flete ($)";
                if (_dgvHistory.Columns.Contains("TaxAmount")) _dgvHistory.Columns["TaxAmount"].HeaderText = "IVA ($)";
                if (_dgvHistory.Columns.Contains("TotalAmount")) _dgvHistory.Columns["TotalAmount"].HeaderText = "Total ($)";
                if (_dgvHistory.Columns.Contains("ContractStatus")) _dgvHistory.Columns["ContractStatus"].HeaderText = "Estatus";
            }
            else
            {
                if (_dgvHistory.Columns.Contains("InspectionId")) _dgvHistory.Columns["InspectionId"].HeaderText = "ID";
                if (_dgvHistory.Columns.Contains("InspectionFolio")) _dgvHistory.Columns["InspectionFolio"].HeaderText = "Folio Inspección";
                if (_dgvHistory.Columns.Contains("ContractFolio")) _dgvHistory.Columns["ContractFolio"].HeaderText = "Contrato Origen";
                if (_dgvHistory.Columns.Contains("LegalName")) _dgvHistory.Columns["LegalName"].HeaderText = "Cliente";
                if (_dgvHistory.Columns.Contains("UnitInternalCode")) _dgvHistory.Columns["UnitInternalCode"].HeaderText = "Cód. Unidad";
                if (_dgvHistory.Columns.Contains("ModelName")) _dgvHistory.Columns["ModelName"].HeaderText = "Modelo";
                if (_dgvHistory.Columns.Contains("InspectorFullName")) _dgvHistory.Columns["InspectorFullName"].HeaderText = "Inspector";
                if (_dgvHistory.Columns.Contains("InspectionDate")) _dgvHistory.Columns["InspectionDate"].HeaderText = "Fecha Inspección";
                if (_dgvHistory.Columns.Contains("LateReturnDays")) _dgvHistory.Columns["LateReturnDays"].HeaderText = "Días Mora";
                if (_dgvHistory.Columns.Contains("TotalFuelDeficitLiters")) _dgvHistory.Columns["TotalFuelDeficitLiters"].HeaderText = "Diésel Faltante (L)";
                if (_dgvHistory.Columns.Contains("SeverityName")) _dgvHistory.Columns["SeverityName"].HeaderText = "Severidad Daño";
                if (_dgvHistory.Columns.Contains("TotalDamageChargeAmount")) _dgvHistory.Columns["TotalDamageChargeAmount"].HeaderText = "Cobro Daño ($)";
                if (_dgvHistory.Columns.Contains("TotalExtraChargeAmount")) _dgvHistory.Columns["TotalExtraChargeAmount"].HeaderText = "Total Recargos ($)";
                if (_dgvHistory.Columns.Contains("DepositRefundedAmount")) _dgvHistory.Columns["DepositRefundedAmount"].HeaderText = "Depósito Reembolsado ($)";
                if (_dgvHistory.Columns.Contains("InspectionResultStatus")) _dgvHistory.Columns["InspectionResultStatus"].HeaderText = "Resultado";
                if (_dgvHistory.Columns.Contains("RequiresMaintenance")) _dgvHistory.Columns["RequiresMaintenance"].HeaderText = "A Taller";
            }
        }
    }
}
