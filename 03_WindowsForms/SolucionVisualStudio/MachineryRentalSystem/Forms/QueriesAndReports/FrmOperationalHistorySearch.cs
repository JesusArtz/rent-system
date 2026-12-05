using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MachineryRentalSystem.Data.Repositories;
using MachineryRentalSystem.Utils.Helpers;

namespace MachineryRentalSystem.Forms.QueriesAndReports
{
    /// <summary>
    /// Consulta histórica multicriterio de contratos de renta e inspecciones de devolución.
    /// </summary>
    public sealed class FrmOperationalHistorySearch : Form
    {
        private readonly ReportRepository _reportRepo;
        private readonly CatalogRepository _catalogRepo;
        private readonly ToolTip _toolTip = new();

        private ComboBox _cboViewMode = null!;
        private DateTimePicker _dtpStartDate = null!;
        private DateTimePicker _dtpEndDate = null!;
        private ComboBox _cboBranch = null!;
        private ComboBox _cboStatus = null!;
        private TextBox _txtSearchText = null!;
        private Button _btnSearch = null!;
        private Button _btnClear = null!;
        private Button _btnExportCsv = null!;

        private DataGridView _dgvHistory = null!;
        private Label _lblTotalRecords = null!;
        private Label _lblTotalFinancialAmount = null!;
        private Label _lblAverageAmount = null!;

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
            UITheme.ConfigureModuleForm(
                this,
                "Historial Operativo",
                new Size(1240, 760),
                new Size(980, 620));

            var headerPanel = UITheme.CreateModuleHeader(
                "Historial Operativo de Contratos y Devoluciones",
                "Consulta histórica por rango de fechas, sucursal, estado y búsqueda rápida por folio, cliente o unidad.",
                badgeText: "Consulta Histórica");

            var bodyWrap = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16, 12, 16, 14),
                BackColor = UITheme.CanvasBg
            };

            // 1. Tarjeta de Filtros (2 filas limpias, sin recortes)
            var filterCard = UITheme.CreateCard("Filtros de Búsqueda", out var filterBody, bodyPadding: new Padding(12, 8, 12, 8));
            filterCard.Dock = DockStyle.Top;
            filterCard.Height = 160;

            var filterLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 2,
                BackColor = Color.Transparent
            };
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32f));
            filterLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));
            filterLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));

            _cboViewMode = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboViewMode.Items.AddRange(new object[]
            {
                new ComboOption("CONTRACTS", "Contratos de Renta"),
                new ComboOption("INSPECTIONS", "Inspecciones de Devolución")
            });
            _cboViewMode.SelectedIndex = 0;
            _cboViewMode.SelectedIndexChanged += (_, _) => { PopulateStatusFilter(); ExecuteSearch(); };

            _dtpStartDate = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(-60) };
            _dtpEndDate = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(1) };

            _cboBranch = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboStatus = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };

            _txtSearchText = new TextBox { PlaceholderText = "Folio, razón social, RFC o unidad..." };
            _txtSearchText.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) ExecuteSearch(); };

            var buttonsFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Padding = new Padding(0, 16, 0, 0)
            };

            _btnExportCsv = UITheme.CreateSecondaryButton("Exportar CSV", 110, 30, _toolTip, "Exportar resultados a CSV");
            _btnExportCsv.Margin = new Padding(6, 0, 0, 0);
            _btnExportCsv.Click += (_, _) => GridViewStyler.ExportDataGridViewToCsv(_dgvHistory, "Historico_Operaciones.csv");

            _btnClear = UITheme.CreateSecondaryButton("Limpiar", 80, 30, _toolTip, "Restablecer filtros");
            _btnClear.Margin = new Padding(6, 0, 0, 0);
            _btnClear.Click += (_, _) => ResetFilters();

            _btnSearch = UITheme.CreatePrimaryButton("Buscar", 92, 30);
            _btnSearch.Margin = new Padding(0);
            _btnSearch.Click += (_, _) => ExecuteSearch();

            buttonsFlow.Controls.Add(_btnExportCsv);
            buttonsFlow.Controls.Add(_btnClear);
            buttonsFlow.Controls.Add(_btnSearch);

            filterLayout.Controls.Add(UITheme.CreateStackedField("Tipo de consulta", _cboViewMode), 0, 0);
            filterLayout.Controls.Add(UITheme.CreateStackedField("Fecha desde", _dtpStartDate), 1, 0);
            filterLayout.Controls.Add(UITheme.CreateStackedField("Fecha hasta", _dtpEndDate), 2, 0);
            filterLayout.Controls.Add(UITheme.CreateStackedField("Sucursal", _cboBranch), 3, 0);

            filterLayout.Controls.Add(UITheme.CreateStackedField("Estado", _cboStatus), 0, 1);
            var textField = UITheme.CreateStackedField("Búsqueda rápida", _txtSearchText);
            filterLayout.Controls.Add(textField, 1, 1);
            filterLayout.SetColumnSpan(textField, 2);
            filterLayout.Controls.Add(buttonsFlow, 3, 1);

            filterBody.Controls.Add(filterLayout);

            // 2. Franja de KPIs de resumen (TableLayoutPanel seguro en High-DPI y resize)
            var kpiRow = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 82,
                ColumnCount = 3,
                RowCount = 1,
                Padding = new Padding(0, 10, 0, 10),
                BackColor = UITheme.CanvasBg
            };
            kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30f));
            kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38f));
            kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32f));

            var c1 = UITheme.CreateKpiCard("Registros Encontrados", "0", "Resultados con los filtros actuales", UITheme.Primary, out _lblTotalRecords, out _);
            c1.Margin = new Padding(0, 0, 6, 0);
            _lblTotalRecords.Font = new Font("Segoe UI", 13.5f, FontStyle.Bold);

            var c2 = UITheme.CreateKpiCard("Importe Acumulado", "$0.00 MXN", "Suma del periodo consultado", UITheme.Success, out _lblTotalFinancialAmount, out _);
            c2.Margin = new Padding(4, 0, 4, 0);
            _lblTotalFinancialAmount.Font = new Font("Segoe UI", 13.5f, FontStyle.Bold);

            var c3 = UITheme.CreateKpiCard("Promedio por Operación", "$0.00 MXN", "Ticket promedio del listado", UITheme.AccentIndigo, out _lblAverageAmount, out _);
            c3.Margin = new Padding(6, 0, 0, 0);
            _lblAverageAmount.Font = new Font("Segoe UI", 13.5f, FontStyle.Bold);

            kpiRow.Controls.Add(c1, 0, 0);
            kpiRow.Controls.Add(c2, 1, 0);
            kpiRow.Controls.Add(c3, 2, 0);

            // 3. Tarjeta de resultados
            var resultsCard = UITheme.CreateCard("Resultados de la Consulta", out var resultsBody, bodyPadding: new Padding(12, 8, 12, 10));
            _dgvHistory = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvHistory, readOnly: true);
            resultsBody.Controls.Add(_dgvHistory);

            bodyWrap.Controls.Add(resultsCard);
            bodyWrap.Controls.Add(kpiRow);
            bodyWrap.Controls.Add(filterCard);

            Controls.Add(bodyWrap);
            Controls.Add(headerPanel);
        }

        private void LoadBranches()
        {
            try
            {
                var table = _catalogRepo.GetBranches(true);
                foreach (System.Data.DataColumn col in table.Columns) col.AllowDBNull = true;
                var rowAll = table.NewRow();
                rowAll["BranchId"] = 0;
                rowAll["BranchName"] = "Todas las sucursales";
                table.Rows.InsertAt(rowAll, 0);

                UITheme.BindCombo(_cboBranch, table, "BranchName", "BranchId");
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Sucursales");
            }
        }

        private void PopulateStatusFilter()
        {
            _cboStatus.Items.Clear();
            _cboStatus.Items.Add(new ComboOption("Todos", "Todos los estados"));

            if (_cboViewMode.SelectedIndex == 0)
            {
                _cboStatus.Items.Add(new ComboOption("Draft", "Borrador"));
                _cboStatus.Items.Add(new ComboOption("Active", "Activo"));
                _cboStatus.Items.Add(new ComboOption("Completed", "Completado"));
                _cboStatus.Items.Add(new ComboOption("Cancelled", "Cancelado"));
                _cboStatus.Items.Add(new ComboOption("Overdue", "Vencido"));
            }
            else
            {
                _cboStatus.Items.Add(new ComboOption("ApprovedClean", "Aprobada sin cargos"));
                _cboStatus.Items.Add(new ComboOption("ApprovedWithCharges", "Aprobada con recargos"));
                _cboStatus.Items.Add(new ComboOption("RequiresMaintenance", "Requiere taller"));
            }

            _cboStatus.SelectedIndex = 0;
        }

        private void ResetFilters()
        {
            _dtpStartDate.Value = DateTime.Today.AddDays(-60);
            _dtpEndDate.Value = DateTime.Today.AddDays(1);
            if (_cboBranch.Items.Count > 0) _cboBranch.SelectedIndex = 0;
            if (_cboStatus.Items.Count > 0) _cboStatus.SelectedIndex = 0;
            _txtSearchText.Text = string.Empty;
            ExecuteSearch();
        }

        private void ExecuteSearch()
        {
            try
            {
                Cursor = Cursors.WaitCursor;

                string viewMode = UITheme.GetSelectedComboValue(_cboViewMode, "CONTRACTS");
                int? branchId = _cboBranch.SelectedValue is int bId && bId > 0 ? bId : null;
                string? status = UITheme.GetSelectedComboValue(_cboStatus, "Todos");

                var table = _reportRepo.SearchOperationalHistory(
                    viewMode,
                    _dtpStartDate.Value,
                    _dtpEndDate.Value,
                    branchId,
                    status,
                    _txtSearchText.Text);

                _dgvHistory.DataSource = table;
                FormatGridHeaders(viewMode);

                int count = table.Rows.Count;
                _lblTotalRecords.Text = $"{count:N0}";

                decimal totalFinancial = 0m;
                string amountCol = viewMode == "CONTRACTS" ? "TotalAmount" : "TotalExtraChargeAmount";
                if (table.Columns.Contains(amountCol))
                {
                    foreach (DataRow r in table.Rows)
                    {
                        if (r[amountCol] != DBNull.Value)
                            totalFinancial += Convert.ToDecimal(r[amountCol]);
                    }
                }

                _lblTotalFinancialAmount.Text = MetricUnitFormatter.FormatCurrency(totalFinancial);
                decimal avg = count > 0 ? Math.Round(totalFinancial / count, 2) : 0m;
                _lblAverageAmount.Text = MetricUnitFormatter.FormatCurrency(avg);
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Consulta de Historial Operativo");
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
                GridViewStyler.HideColumns(
                    _dgvHistory,
                    "CustomerId", "TaxId", "BranchId", "EmployeeId", "PaymentMethodId",
                    "MethodName", "ActualClosedDate", "DeliveryAddress", "DeliveryDistanceKm",
                    "DepositAmount", "DiscountAmount", "AdditionalChargesAmount", "TotalExtraSurcharges");

                GridViewStyler.FormatColumn(_dgvHistory, "ContractId", "ID", fillWeight: 36f);
                GridViewStyler.FormatColumn(_dgvHistory, "ContractFolio", "Folio", fillWeight: 95f);
                GridViewStyler.FormatColumn(_dgvHistory, "CustomerCode", "Cód. Cli.", fillWeight: 68f);
                GridViewStyler.FormatColumn(_dgvHistory, "LegalName", "Cliente", fillWeight: 150f);
                GridViewStyler.FormatColumn(_dgvHistory, "BranchName", "Sucursal", fillWeight: 105f);
                GridViewStyler.FormatColumn(_dgvHistory, "EmployeeFullName", "Asesor", fillWeight: 105f);
                GridViewStyler.FormatColumn(_dgvHistory, "ContractDate", "Fecha", fillWeight: 78f);
                GridViewStyler.FormatColumn(_dgvHistory, "ScheduledStartDate", "Inicio", fillWeight: 78f);
                GridViewStyler.FormatColumn(_dgvHistory, "ScheduledEndDate", "Fin", fillWeight: 78f);
                GridViewStyler.FormatColumn(_dgvHistory, "TotalUnitsRented", "Equipos", "N0", alignRight: true, fillWeight: 56f);
                GridViewStyler.FormatColumn(_dgvHistory, "SubtotalAmount", "Subtotal", "C2", alignRight: true, fillWeight: 88f);
                GridViewStyler.FormatColumn(_dgvHistory, "TransportFee", "Flete", "C2", alignRight: true, fillWeight: 76f);
                GridViewStyler.FormatColumn(_dgvHistory, "TaxAmount", "IVA", "C2", alignRight: true, fillWeight: 76f);
                GridViewStyler.FormatColumn(_dgvHistory, "TotalAmount", "Total", "C2", alignRight: true, fillWeight: 96f);
                GridViewStyler.FormatColumn(_dgvHistory, "ContractStatus", "Estado", fillWeight: 82f);
            }
            else
            {
                GridViewStyler.HideColumns(
                    _dgvHistory,
                    "ContractId", "BranchId", "BranchName", "CustomerId", "UnitId", "ModelCode",
                    "InspectorEmployeeId", "LateReturnPenaltyAmount", "FuelRefillChargeAmount",
                    "SeverityCode", "EstimatedRepairCost", "InspectorComments");

                GridViewStyler.FormatColumn(_dgvHistory, "InspectionId", "ID", fillWeight: 36f);
                GridViewStyler.FormatColumn(_dgvHistory, "InspectionFolio", "Folio Insp.", fillWeight: 95f);
                GridViewStyler.FormatColumn(_dgvHistory, "ContractFolio", "Contrato", fillWeight: 95f);
                GridViewStyler.FormatColumn(_dgvHistory, "LegalName", "Cliente", fillWeight: 140f);
                GridViewStyler.FormatColumn(_dgvHistory, "UnitInternalCode", "Unidad", fillWeight: 72f);
                GridViewStyler.FormatColumn(_dgvHistory, "ModelName", "Modelo", fillWeight: 120f);
                GridViewStyler.FormatColumn(_dgvHistory, "InspectorFullName", "Inspector", fillWeight: 100f);
                GridViewStyler.FormatColumn(_dgvHistory, "InspectionDate", "Fecha", fillWeight: 78f);
                GridViewStyler.FormatColumn(_dgvHistory, "LateReturnDays", "Mora (d)", "N0", alignRight: true, fillWeight: 60f);
                GridViewStyler.FormatColumn(_dgvHistory, "TotalFuelDeficitLiters", "Diésel (L)", "N1", alignRight: true, fillWeight: 70f);
                GridViewStyler.FormatColumn(_dgvHistory, "SeverityName", "Severidad", fillWeight: 90f);
                GridViewStyler.FormatColumn(_dgvHistory, "TotalDamageChargeAmount", "Daños", "C2", alignRight: true, fillWeight: 82f);
                GridViewStyler.FormatColumn(_dgvHistory, "TotalExtraChargeAmount", "Recargos", "C2", alignRight: true, fillWeight: 88f);
                GridViewStyler.FormatColumn(_dgvHistory, "DepositRefundedAmount", "Reembolso", "C2", alignRight: true, fillWeight: 88f);
                GridViewStyler.FormatColumn(_dgvHistory, "InspectionResultStatus", "Resultado", fillWeight: 105f);
                GridViewStyler.FormatColumn(_dgvHistory, "RequiresMaintenance", "A Taller", fillWeight: 62f);
            }
        }
    }
}
