using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MachineryRentalSystem.Data.Repositories;
using MachineryRentalSystem.Utils.Helpers;

namespace MachineryRentalSystem.Forms.QueriesAndReports
{
    /// <summary>
    /// Centro de 5 Reportes Ejecutivos con filtros inteligentes según la pestaña activa,
    /// tarjetas KPI dinámicas y exportación directa a CSV.
    /// </summary>
    public sealed class FrmReportsCenter : Form
    {
        private readonly ReportRepository _reportRepo;
        private readonly CatalogRepository _catalogRepo;
        private readonly ToolTip _toolTip = new();

        private DateTimePicker _dtpStartDate = null!;
        private DateTimePicker _dtpEndDate = null!;
        private ComboBox _cboBranch = null!;
        private ComboBox _cboCategory = null!;
        private NumericUpDown _nudYear = null!;
        private Button _btnRefresh = null!;
        private Button _btnExportCsv = null!;
        private Label _lblFilterHint = null!;

        // KPIs dinámicos por pestaña
        private Label _lblKpi1Title = null!;
        private Label _lblKpi1Value = null!;
        private Label _lblKpi2Title = null!;
        private Label _lblKpi2Value = null!;
        private Label _lblKpi3Title = null!;
        private Label _lblKpi3Value = null!;

        private TabControl _tabReports = null!;
        private DataGridView _dgvReport1 = null!;
        private DataGridView _dgvReport2 = null!;
        private DataGridView _dgvReport3 = null!;
        private DataGridView _dgvReport4 = null!;
        private DataGridView _dgvReport5 = null!;

        public FrmReportsCenter(
            ReportRepository? reportRepo = null,
            CatalogRepository? catalogRepo = null)
        {
            _reportRepo = reportRepo ?? new ReportRepository();
            _catalogRepo = catalogRepo ?? new CatalogRepository();
            InitializeComponent();
            LoadCatalogs();
            UpdateFilterContextForActiveTab();
            LoadCurrentTabReport();
        }

        private void InitializeComponent()
        {
            UITheme.ConfigureModuleForm(
                this,
                "Reportes Ejecutivos",
                new Size(1280, 790),
                new Size(1040, 640));

            var headerPanel = UITheme.CreateModuleHeader(
                "Centro de Reportes Ejecutivos",
                "Analítica de ingresos por sucursal, rentabilidad por modelo, productividad de personal, alertas de taller y utilización mensual.",
                badgeText: "Inteligencia de Negocio",
                badgeBackColor: Color.FromArgb(224, 231, 255),
                badgeForeColor: UITheme.AccentIndigo);

            var bodyWrap = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16, 12, 16, 14),
                BackColor = UITheme.CanvasBg
            };

            // 1. Barra de filtros contextual
            var filterCard = UITheme.CreateCard("Filtros del Reporte", out var filterBody, bodyPadding: new Padding(12, 8, 12, 8));
            filterCard.Dock = DockStyle.Top;
            filterCard.Height = 128;

            var filterLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 6,
                RowCount = 2,
                BackColor = Color.Transparent
            };
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 124f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 124f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 236f));
            filterLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));
            filterLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24f));

            _dtpStartDate = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = new DateTime(DateTime.Today.Year, 1, 1) };
            _dtpEndDate = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(1) };
            _cboBranch = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboCategory = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _nudYear = new NumericUpDown { Minimum = 2020m, Maximum = 2035m, Value = DateTime.Today.Year };

            var btnFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Padding = new Padding(0, 16, 0, 0)
            };

            _btnExportCsv = UITheme.CreateSecondaryButton("Exportar CSV", 112, 30, _toolTip, "Exportar el reporte de la pestaña actual a CSV");
            _btnExportCsv.Margin = new Padding(6, 0, 0, 0);
            _btnExportCsv.Click += BtnExportCsv_Click;

            _btnRefresh = UITheme.CreatePrimaryButton("Actualizar", 108, 30);
            _btnRefresh.Margin = new Padding(0);
            _btnRefresh.Click += (_, _) => LoadCurrentTabReport();

            btnFlow.Controls.Add(_btnExportCsv);
            btnFlow.Controls.Add(_btnRefresh);

            _lblFilterHint = new Label
            {
                Text = "Los filtros inactivos no aplican para la vista seleccionada.",
                ForeColor = UITheme.TextMuted,
                Font = UITheme.FontSmall,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(4, 2, 0, 0)
            };

            filterLayout.Controls.Add(UITheme.CreateStackedField("Desde", _dtpStartDate), 0, 0);
            filterLayout.Controls.Add(UITheme.CreateStackedField("Hasta", _dtpEndDate), 1, 0);
            filterLayout.Controls.Add(UITheme.CreateStackedField("Sucursal", _cboBranch), 2, 0);
            filterLayout.Controls.Add(UITheme.CreateStackedField("Categoría", _cboCategory), 3, 0);
            filterLayout.Controls.Add(UITheme.CreateStackedField("Año", _nudYear), 4, 0);
            filterLayout.Controls.Add(btnFlow, 5, 0);

            filterLayout.Controls.Add(_lblFilterHint, 0, 1);
            filterLayout.SetColumnSpan(_lblFilterHint, 6);

            filterBody.Controls.Add(filterLayout);

            // 2. Franja de 3 KPIs dinámicos del reporte activo
            var kpiRow = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 84,
                ColumnCount = 3,
                RowCount = 1,
                Padding = new Padding(0, 10, 0, 10),
                BackColor = UITheme.CanvasBg
            };
            kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.4f));

            kpiRow.Controls.Add(BuildDynamicKpiTile(UITheme.Primary, out _lblKpi1Title, out _lblKpi1Value, new Padding(0, 0, 6, 0)), 0, 0);
            kpiRow.Controls.Add(BuildDynamicKpiTile(UITheme.Success, out _lblKpi2Title, out _lblKpi2Value, new Padding(4, 0, 4, 0)), 1, 0);
            kpiRow.Controls.Add(BuildDynamicKpiTile(UITheme.WarningAccent, out _lblKpi3Title, out _lblKpi3Value, new Padding(6, 0, 0, 0)), 2, 0);

            // 3. Pestañas de los 5 Reportes Ejecutivos
            _tabReports = new TabControl
            {
                Dock = DockStyle.Fill,
                Padding = new Point(14, 6),
                Font = UITheme.FontCardTitle
            };
            _tabReports.SelectedIndexChanged += (_, _) =>
            {
                UpdateFilterContextForActiveTab();
                LoadCurrentTabReport();
            };

            _tabReports.TabPages.Add(CreateReportTab("1. Ingresos por Sucursal", out _dgvReport1));
            _tabReports.TabPages.Add(CreateReportTab("2. Rentabilidad por Modelo", out _dgvReport2));
            _tabReports.TabPages.Add(CreateReportTab("3. Productividad de Personal", out _dgvReport3));
            _tabReports.TabPages.Add(CreateReportTab("4. Alertas y Backlog Taller", out _dgvReport4));
            _tabReports.TabPages.Add(CreateReportTab("5. Utilización Mensual", out _dgvReport5));

            bodyWrap.Controls.Add(_tabReports);
            bodyWrap.Controls.Add(kpiRow);
            bodyWrap.Controls.Add(filterCard);

            Controls.Add(bodyWrap);
            Controls.Add(headerPanel);
        }

        private static Panel BuildDynamicKpiTile(Color accent, out Label titleLabel, out Label valueLabel, Padding margin)
        {
            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.CardBg,
                Margin = margin,
                Padding = new Padding(1)
            };
            card.Paint += (_, e) =>
            {
                using var pen = new Pen(UITheme.BorderSubtle, 1f);
                e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            };

            var stripe = new Panel { Dock = DockStyle.Left, Width = 4, BackColor = accent };
            var content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 8, 10, 6) };

            titleLabel = new Label
            {
                Text = "INDICADOR",
                Dock = DockStyle.Top,
                Height = 18,
                Font = UITheme.FontSectionHeader,
                ForeColor = UITheme.TextMuted
            };
            valueLabel = new Label
            {
                Text = "—",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary,
                TextAlign = ContentAlignment.MiddleLeft
            };

            content.Controls.Add(valueLabel);
            content.Controls.Add(titleLabel);
            card.Controls.Add(content);
            card.Controls.Add(stripe);
            return card;
        }

        private static TabPage CreateReportTab(string title, out DataGridView grid)
        {
            var tab = new TabPage(title)
            {
                BackColor = UITheme.CanvasBg,
                Padding = new Padding(6)
            };

            var card = UITheme.CreateCard(null, out var body, bodyPadding: new Padding(8));
            grid = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(grid, readOnly: true);
            body.Controls.Add(grid);
            tab.Controls.Add(card);
            return tab;
        }

        private void UpdateFilterContextForActiveTab()
        {
            int idx = _tabReports.SelectedIndex;
            _dtpStartDate.Enabled = idx == 0;
            _dtpEndDate.Enabled = idx == 0;
            _cboBranch.Enabled = idx is 0 or 2 or 3 or 4;
            _cboCategory.Enabled = idx == 0;
            _nudYear.Enabled = idx == 4;

            _lblFilterHint.Text = idx switch
            {
                0 => "Filtros activos para Ingresos: Desde, Hasta, Sucursal y Categoría.",
                1 => "Comparativo global de rentabilidad neta por modelo (Ingresos de renta menos costos de taller).",
                2 => "Filtros activos para Productividad: Sucursal.",
                3 => "Filtros activos para Alertas y Backlog: Sucursal (incluye órdenes de taller abiertas).",
                4 => "Filtros activos para Utilización Mensual: Sucursal y Año.",
                _ => string.Empty
            };
        }

        private void LoadCatalogs()
        {
            try
            {
                var dtBranches = _catalogRepo.GetBranches(true);
                var rowBranch = dtBranches.NewRow();
                rowBranch["BranchId"] = 0;
                rowBranch["BranchName"] = "Todas las sucursales";
                dtBranches.Rows.InsertAt(rowBranch, 0);
                UITheme.BindCombo(_cboBranch, dtBranches, "BranchName", "BranchId");

                var dtCategories = _catalogRepo.GetCategories(true);
                var rowCat = dtCategories.NewRow();
                rowCat["CategoryId"] = 0;
                rowCat["CategoryName"] = "Todas las categorías";
                dtCategories.Rows.InsertAt(rowCat, 0);
                UITheme.BindCombo(_cboCategory, dtCategories, "CategoryName", "CategoryId");
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Catálogos de Reportes");
            }
        }

        private void LoadCurrentTabReport()
        {
            try
            {
                Cursor = Cursors.WaitCursor;

                int? branchId = _cboBranch.SelectedValue != null && int.TryParse(_cboBranch.SelectedValue.ToString(), out int bId) && bId > 0 ? bId : null;
                int? categoryId = _cboCategory.SelectedValue != null && int.TryParse(_cboCategory.SelectedValue.ToString(), out int cId) && cId > 0 ? cId : null;
                string? branchName = _cboBranch.SelectedIndex > 0 ? _cboBranch.Text : null;
                int year = Convert.ToInt32(_nudYear.Value);

                switch (_tabReports.SelectedIndex)
                {
                    case 0:
                        var dt1 = _reportRepo.GetReport1RevenueByPeriodAndBranch(_dtpStartDate.Value, _dtpEndDate.Value, branchId, categoryId);
                        _dgvReport1.DataSource = dt1;
                        FormatReport1Headers();
                        UpdateKpis(
                            "FILAS / AGRUPACIONES", $"{dt1.Rows.Count:N0}",
                            "INGRESO TOTAL PERIODO", MetricUnitFormatter.FormatCurrency(SumColumn(dt1, "GrandTotalRevenue")),
                            "CONTRATOS DEL PERIODO", $"{SumColumn(dt1, "ContractsCount"):N0}");
                        break;

                    case 1:
                        var dt2 = _reportRepo.GetReport2TopMachineryModelsProfitability();
                        _dgvReport2.DataSource = dt2;
                        FormatReport2Headers();
                        UpdateKpis(
                            "MODELOS EVALUADOS", $"{dt2.Rows.Count:N0}",
                            "UTILIDAD NETA ACUMULADA", MetricUnitFormatter.FormatCurrency(SumColumn(dt2, "NetProfit")),
                            "COSTO TOTAL TALLER", MetricUnitFormatter.FormatCurrency(SumColumn(dt2, "TotalMaintenanceCost")));
                        break;

                    case 2:
                        var dt3 = _reportRepo.GetReport3EmployeeOperationalPerformance(branchName);
                        _dgvReport3.DataSource = dt3;
                        FormatReport3Headers();
                        UpdateKpis(
                            "COLABORADORES", $"{dt3.Rows.Count:N0}",
                            "INGRESO FACTURADO", MetricUnitFormatter.FormatCurrency(SumColumn(dt3, "TotalContractRevenue")),
                            "CONTRATOS EMITIDOS", $"{SumColumn(dt3, "ContractsCreatedCount"):N0}");
                        break;

                    case 3:
                        var dt4 = _reportRepo.GetReport4MaintenanceAlertsAndBacklog(branchId, includeOpenOrders: true);
                        _dgvReport4.DataSource = dt4;
                        FormatReport4Headers();
                        int urgentCount = CountUrgentAlerts(dt4);
                        UpdateKpis(
                            "REGISTROS EN BACKLOG", $"{dt4.Rows.Count:N0}",
                            "ALERTAS URGENTES (≥ 90%)", $"{urgentCount:N0} unidad(es)",
                            "EN SEGUIMIENTO PREVENTIVO", $"{Math.Max(0, dt4.Rows.Count - urgentCount):N0}");
                        break;

                    case 4:
                        var dt5 = _reportRepo.GetReport5MonthlyUtilizationAndCustomerTiers(year, branchId);
                        _dgvReport5.DataSource = dt5;
                        FormatReport5Headers();
                        UpdateKpis(
                            "MESES-SUCURSAL", $"{dt5.Rows.Count:N0}",
                            $"FACTURACIÓN {year}", MetricUnitFormatter.FormatCurrency(SumColumn(dt5, "GrandTotalRevenue")),
                            "CONTRATOS DEL AÑO", $"{SumColumn(dt5, "ContractsCount"):N0}");
                        break;
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, $"Ejecución de {_tabReports.SelectedTab?.Text}");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void UpdateKpis(string t1, string v1, string t2, string v2, string t3, string v3)
        {
            _lblKpi1Title.Text = t1;
            _lblKpi1Value.Text = v1;
            _lblKpi2Title.Text = t2;
            _lblKpi2Value.Text = v2;
            _lblKpi3Title.Text = t3;
            _lblKpi3Value.Text = v3;
        }

        private static decimal SumColumn(DataTable dt, string colName)
        {
            if (!dt.Columns.Contains(colName)) return 0m;
            decimal sum = 0m;
            foreach (DataRow row in dt.Rows)
            {
                if (row[colName] != DBNull.Value && decimal.TryParse(row[colName].ToString(), out decimal val))
                    sum += val;
            }
            return sum;
        }

        private static int CountUrgentAlerts(DataTable dt)
        {
            if (!dt.Columns.Contains("PctIntervalConsumed")) return 0;
            int count = 0;
            foreach (DataRow row in dt.Rows)
            {
                if (row["PctIntervalConsumed"] != DBNull.Value &&
                    decimal.TryParse(row["PctIntervalConsumed"].ToString(), out decimal pct) &&
                    pct >= 90m)
                {
                    count++;
                }
            }
            return count;
        }

        private void FormatReport1Headers()
        {
            GridViewStyler.HideColumns(_dgvReport1, "BranchId", "CategoryId");
            GridViewStyler.FormatColumn(_dgvReport1, "BranchName", "Sucursal", fillWeight: 125f);
            GridViewStyler.FormatColumn(_dgvReport1, "CategoryName", "Categoría", fillWeight: 125f);
            GridViewStyler.FormatColumn(_dgvReport1, "ContractsCount", "Contratos", "N0", alignRight: true, fillWeight: 72f);
            GridViewStyler.FormatColumn(_dgvReport1, "UnitsRentedCount", "Equipos", "N0", alignRight: true, fillWeight: 68f);
            GridViewStyler.FormatColumn(_dgvReport1, "BaseRentalRevenue", "Renta Base", "C2", alignRight: true, fillWeight: 95f);
            GridViewStyler.FormatColumn(_dgvReport1, "TransportRevenue", "Fletes", "C2", alignRight: true, fillWeight: 82f);
            GridViewStyler.FormatColumn(_dgvReport1, "SurchargesRevenue", "Recargos", "C2", alignRight: true, fillWeight: 82f);
            GridViewStyler.FormatColumn(_dgvReport1, "TaxTotal", "IVA", "C2", alignRight: true, fillWeight: 80f);
            GridViewStyler.FormatColumn(_dgvReport1, "GrandTotalRevenue", "Ingreso Total", "C2", alignRight: true, fillWeight: 105f);
        }

        private void FormatReport2Headers()
        {
            GridViewStyler.HideColumns(_dgvReport2, "ModelId");
            GridViewStyler.FormatColumn(_dgvReport2, "ModelCode", "Código", fillWeight: 82f);
            GridViewStyler.FormatColumn(_dgvReport2, "ModelName", "Modelo", fillWeight: 150f);
            GridViewStyler.FormatColumn(_dgvReport2, "CategoryName", "Categoría", fillWeight: 115f);
            GridViewStyler.FormatColumn(_dgvReport2, "BrandName", "Marca", fillWeight: 88f);
            GridViewStyler.FormatColumn(_dgvReport2, "TotalDaysRented", "Días Rentados", "N0", alignRight: true, fillWeight: 80f);
            GridViewStyler.FormatColumn(_dgvReport2, "GrossRentalRevenue", "Ingreso Bruto", "C2", alignRight: true, fillWeight: 100f);
            GridViewStyler.FormatColumn(_dgvReport2, "TotalMaintenanceCost", "Costo Taller", "C2", alignRight: true, fillWeight: 95f);
            GridViewStyler.FormatColumn(_dgvReport2, "NetProfit", "Utilidad Neta", "C2", alignRight: true, fillWeight: 105f);
        }

        private void FormatReport3Headers()
        {
            GridViewStyler.HideColumns(_dgvReport3, "EmployeeId");
            GridViewStyler.FormatColumn(_dgvReport3, "EmployeeNumber", "No. Emp", fillWeight: 74f);
            GridViewStyler.FormatColumn(_dgvReport3, "FullName", "Colaborador", fillWeight: 150f);
            GridViewStyler.FormatColumn(_dgvReport3, "JobTitle", "Puesto", fillWeight: 145f);
            GridViewStyler.FormatColumn(_dgvReport3, "BranchName", "Sucursal", fillWeight: 120f);
            GridViewStyler.FormatColumn(_dgvReport3, "ContractsCreatedCount", "Contratos", "N0", alignRight: true, fillWeight: 75f);
            GridViewStyler.FormatColumn(_dgvReport3, "TotalContractRevenue", "Facturación", "C2", alignRight: true, fillWeight: 105f);
            GridViewStyler.FormatColumn(_dgvReport3, "InspectionsPerformedCount", "Inspecciones", "N0", alignRight: true, fillWeight: 82f);
            GridViewStyler.FormatColumn(_dgvReport3, "MaintenanceOrdersHandledCount", "Órdenes Taller", "N0", alignRight: true, fillWeight: 85f);
        }

        private void FormatReport4Headers()
        {
            GridViewStyler.HideColumns(_dgvReport4, "UnitId", "BranchId");
            GridViewStyler.FormatColumn(_dgvReport4, "UnitInternalCode", "Unidad", fillWeight: 74f);
            GridViewStyler.FormatColumn(_dgvReport4, "ModelName", "Modelo", fillWeight: 135f);
            GridViewStyler.FormatColumn(_dgvReport4, "BranchName", "Sucursal", fillWeight: 105f);
            GridViewStyler.FormatColumn(_dgvReport4, "CurrentHourMeter", "Horóm. (h)", "N1", alignRight: true, fillWeight: 78f);
            GridViewStyler.FormatColumn(_dgvReport4, "HoursSinceLastMaintenance", "Uso (h)", "N1", alignRight: true, fillWeight: 72f);
            GridViewStyler.FormatColumn(_dgvReport4, "RemainingHoursBeforeService", "Rest. (h)", "N1", alignRight: true, fillWeight: 72f);
            GridViewStyler.FormatColumn(_dgvReport4, "PctIntervalConsumed", "% Uso", null, alignRight: true, fillWeight: 76f);
            GridViewStyler.FormatColumn(_dgvReport4, "PreventiveAlertStatus", "Prioridad", fillWeight: 112f);
            GridViewStyler.FormatColumn(_dgvReport4, "OrderFolio", "Orden Taller", fillWeight: 95f);
            GridViewStyler.FormatColumn(_dgvReport4, "OrderStatus", "Estado Taller", fillWeight: 85f);
            GridViewStyler.FormatColumn(_dgvReport4, "TechnicianName", "Técnico", fillWeight: 105f);
        }

        private void FormatReport5Headers()
        {
            GridViewStyler.HideColumns(_dgvReport5, "BranchId");
            GridViewStyler.FormatColumn(_dgvReport5, "ContractYear", "Año", "N0", alignRight: true, fillWeight: 56f);
            GridViewStyler.FormatColumn(_dgvReport5, "ContractMonth", "Mes", "N0", alignRight: true, fillWeight: 52f);
            GridViewStyler.FormatColumn(_dgvReport5, "BranchName", "Sucursal", fillWeight: 135f);
            GridViewStyler.FormatColumn(_dgvReport5, "ContractsCount", "Contratos", "N0", alignRight: true, fillWeight: 75f);
            GridViewStyler.FormatColumn(_dgvReport5, "BaseRentalRevenue", "Renta Base", "C2", alignRight: true, fillWeight: 95f);
            GridViewStyler.FormatColumn(_dgvReport5, "TransportRevenue", "Fletes", "C2", alignRight: true, fillWeight: 82f);
            GridViewStyler.FormatColumn(_dgvReport5, "SurchargesRevenue", "Recargos", "C2", alignRight: true, fillWeight: 82f);
            GridViewStyler.FormatColumn(_dgvReport5, "TaxTotal", "IVA", "C2", alignRight: true, fillWeight: 80f);
            GridViewStyler.FormatColumn(_dgvReport5, "GrandTotalRevenue", "Total Ingresos", "C2", alignRight: true, fillWeight: 105f);
        }

        private void BtnExportCsv_Click(object? sender, EventArgs e)
        {
            DataGridView currentGrid = _tabReports.SelectedIndex switch
            {
                0 => _dgvReport1,
                1 => _dgvReport2,
                2 => _dgvReport3,
                3 => _dgvReport4,
                4 => _dgvReport5,
                _ => _dgvReport1
            };

            string fileName = $"Reporte_{_tabReports.SelectedIndex + 1}_{DateTime.Now:yyyyMMdd_HHmm}.csv";
            GridViewStyler.ExportDataGridViewToCsv(currentGrid, fileName);
        }
    }
}
