using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MachineryRentalSystem.Data.Repositories;
using MachineryRentalSystem.Utils.Helpers;

namespace MachineryRentalSystem.Forms.QueriesAndReports
{
    /// <summary>
    /// Centro Integral de 5 Reportes Ejecutivos e Indicadores de Negocio (Sección 4.2).
    /// </summary>
    public sealed class FrmReportsCenter : Form
    {
        private readonly ReportRepository _reportRepo;
        private readonly CatalogRepository _catalogRepo;

        // Barra de Filtros Globales
        private DateTimePicker _dtpStartDate = null!;
        private DateTimePicker _dtpEndDate = null!;
        private ComboBox _cboBranch = null!;
        private ComboBox _cboCategory = null!;
        private NumericUpDown _nudYear = null!;
        private Button _btnRefresh = null!;
        private Button _btnExportCsv = null!;

        // TabControl y Grillas de los 5 Reportes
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
            LoadCurrentTabReport();
        }

        private void InitializeComponent()
        {
            Text = "Centro de 5 Reportes Ejecutivos e Indicadores de Negocio — MachineryRentalDB";
            Size = new Size(1200, 750);
            MinimumSize = new Size(1000, 600);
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
                Text = "Centro de Inteligencia de Negocios y Reportes Ejecutivos",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 8)
            };

            var lblSubtitle = new Label
            {
                Text = "Consolidado financiero por sucursal, rentabilidad neta por modelo, productividad de personal y alertas de horómetro",
                ForeColor = Color.FromArgb(200, 215, 235),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                AutoSize = true,
                Location = new Point(18, 33)
            };

            headerPanel.Controls.Add(lblTitle);
            headerPanel.Controls.Add(lblSubtitle);

            // Filtros Superiores
            var filterPanel = new GroupBox
            {
                Text = "Parámetros y Filtros de Reporte",
                Dock = DockStyle.Top,
                Height = 78,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                Padding = new Padding(10, 4, 10, 4)
            };

            var filterFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoScroll = true
            };

            // Rango de fechas
            filterFlow.Controls.Add(new Label { Text = "Desde:", AutoSize = true, Margin = new Padding(4, 8, 2, 0), Font = new Font("Segoe UI", 8.75f) });
            _dtpStartDate = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = new DateTime(DateTime.Today.Year, 1, 1), Width = 100, Margin = new Padding(2, 5, 8, 0) };
            filterFlow.Controls.Add(_dtpStartDate);

            filterFlow.Controls.Add(new Label { Text = "Hasta:", AutoSize = true, Margin = new Padding(4, 8, 2, 0), Font = new Font("Segoe UI", 8.75f) });
            _dtpEndDate = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(1), Width = 100, Margin = new Padding(2, 5, 8, 0) };
            filterFlow.Controls.Add(_dtpEndDate);

            // Sucursal
            filterFlow.Controls.Add(new Label { Text = "Sucursal:", AutoSize = true, Margin = new Padding(4, 8, 2, 0), Font = new Font("Segoe UI", 8.75f) });
            _cboBranch = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160, Margin = new Padding(2, 5, 8, 0) };
            filterFlow.Controls.Add(_cboBranch);

            // Categoría
            filterFlow.Controls.Add(new Label { Text = "Categoría:", AutoSize = true, Margin = new Padding(4, 8, 2, 0), Font = new Font("Segoe UI", 8.75f) });
            _cboCategory = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150, Margin = new Padding(2, 5, 8, 0) };
            filterFlow.Controls.Add(_cboCategory);

            // Año
            filterFlow.Controls.Add(new Label { Text = "Año:", AutoSize = true, Margin = new Padding(4, 8, 2, 0), Font = new Font("Segoe UI", 8.75f) });
            _nudYear = new NumericUpDown { Minimum = 2020m, Maximum = 2035m, Value = DateTime.Today.Year, Width = 65, Margin = new Padding(2, 5, 12, 0) };
            filterFlow.Controls.Add(_nudYear);

            // Botones
            _btnRefresh = GridViewStyler.CreateActionButton("Actualizar Reportes", GridViewStyler.CorporatePrimaryBlue, 150, 28);
            _btnRefresh.Click += (s, e) => LoadCurrentTabReport();
            filterFlow.Controls.Add(_btnRefresh);

            _btnExportCsv = GridViewStyler.CreateActionButton("Exportar Pestaña CSV", GridViewStyler.CorporateSuccessGreen, 160, 28);
            _btnExportCsv.Click += BtnExportCsv_Click;
            filterFlow.Controls.Add(_btnExportCsv);

            filterPanel.Controls.Add(filterFlow);

            // TabControl Principal con los 5 Reportes
            _tabReports = new TabControl
            {
                Dock = DockStyle.Fill,
                Padding = new Point(12, 6),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            _tabReports.SelectedIndexChanged += (s, e) => LoadCurrentTabReport();

            // Pestaña 1
            var tab1 = new TabPage("Reporte 1: Ingresos por Periodo y Sucursal (SP)");
            _dgvReport1 = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvReport1, readOnly: true);
            tab1.Controls.Add(_dgvReport1);

            // Pestaña 2
            var tab2 = new TabPage("Reporte 2: Rentabilidad de Modelos vs Taller (Vista)");
            _dgvReport2 = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvReport2, readOnly: true);
            tab2.Controls.Add(_dgvReport2);

            // Pestaña 3
            var tab3 = new TabPage("Reporte 3: Productividad de Personal (Vista)");
            _dgvReport3 = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvReport3, readOnly: true);
            tab3.Controls.Add(_dgvReport3);

            // Pestaña 4
            var tab4 = new TabPage("Reporte 4: Alertas de Mantenimiento y Backlog (SP)");
            _dgvReport4 = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvReport4, readOnly: true);
            tab4.Controls.Add(_dgvReport4);

            // Pestaña 5
            var tab5 = new TabPage("Reporte 5: Utilización Mensual por Sucursal (Vista)");
            _dgvReport5 = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvReport5, readOnly: true);
            tab5.Controls.Add(_dgvReport5);

            _tabReports.TabPages.Add(tab1);
            _tabReports.TabPages.Add(tab2);
            _tabReports.TabPages.Add(tab3);
            _tabReports.TabPages.Add(tab4);
            _tabReports.TabPages.Add(tab5);

            var mainContainer = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12) };
            mainContainer.Controls.Add(_tabReports);
            mainContainer.Controls.Add(filterPanel);

            Controls.Add(mainContainer);
            Controls.Add(headerPanel);
        }

        private void LoadCatalogs()
        {
            try
            {
                // Sucursales
                var dtBranches = _catalogRepo.GetBranches(true);
                var rowBranch = dtBranches.NewRow();
                rowBranch["BranchId"] = 0;
                rowBranch["BranchName"] = "-- Todas las Sucursales --";
                dtBranches.Rows.InsertAt(rowBranch, 0);
                _cboBranch.DataSource = dtBranches;
                _cboBranch.DisplayMember = "BranchName";
                _cboBranch.ValueMember = "BranchId";

                // Categorías
                var dtCategories = _catalogRepo.GetCategories(true);
                var rowCat = dtCategories.NewRow();
                rowCat["CategoryId"] = 0;
                rowCat["CategoryName"] = "-- Todas las Categorías --";
                dtCategories.Rows.InsertAt(rowCat, 0);
                _cboCategory.DataSource = dtCategories;
                _cboCategory.DisplayMember = "CategoryName";
                _cboCategory.ValueMember = "CategoryId";
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Catálogos para Filtros de Reportes");
            }
        }

        private void LoadCurrentTabReport()
        {
            try
            {
                Cursor = Cursors.WaitCursor;

                int? branchId = _cboBranch.SelectedValue is int bId && bId > 0 ? bId : null;
                int? categoryId = _cboCategory.SelectedValue is int cId && cId > 0 ? cId : null;
                string? branchName = _cboBranch.SelectedIndex > 0 ? _cboBranch.Text : null;
                int year = Convert.ToInt32(_nudYear.Value);

                switch (_tabReports.SelectedIndex)
                {
                    case 0:
                        var dt1 = _reportRepo.GetReport1RevenueByPeriodAndBranch(_dtpStartDate.Value, _dtpEndDate.Value, branchId, categoryId);
                        _dgvReport1.DataSource = dt1;
                        FormatReport1Headers();
                        break;

                    case 1:
                        var dt2 = _reportRepo.GetReport2TopMachineryModelsProfitability();
                        _dgvReport2.DataSource = dt2;
                        FormatReport2Headers();
                        break;

                    case 2:
                        var dt3 = _reportRepo.GetReport3EmployeeOperationalPerformance(branchName);
                        _dgvReport3.DataSource = dt3;
                        FormatReport3Headers();
                        break;

                    case 3:
                        var dt4 = _reportRepo.GetReport4MaintenanceAlertsAndBacklog(branchId, includeOpenOrders: true);
                        _dgvReport4.DataSource = dt4;
                        FormatReport4Headers();
                        break;

                    case 4:
                        var dt5 = _reportRepo.GetReport5MonthlyUtilizationAndCustomerTiers(year, branchId);
                        _dgvReport5.DataSource = dt5;
                        FormatReport5Headers();
                        break;
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, $"Ejecución del {_tabReports.SelectedTab?.Text}");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void FormatReport1Headers()
        {
            if (_dgvReport1.Columns.Contains("BranchName")) _dgvReport1.Columns["BranchName"].HeaderText = "Sucursal";
            if (_dgvReport1.Columns.Contains("CategoryName")) _dgvReport1.Columns["CategoryName"].HeaderText = "Categoría";
            if (_dgvReport1.Columns.Contains("ContractsCount")) _dgvReport1.Columns["ContractsCount"].HeaderText = "No. Contratos";
            if (_dgvReport1.Columns.Contains("UnitsRentedCount")) _dgvReport1.Columns["UnitsRentedCount"].HeaderText = "Máquinas Rentadas";
            if (_dgvReport1.Columns.Contains("BaseRentalRevenue")) _dgvReport1.Columns["BaseRentalRevenue"].HeaderText = "Renta Base ($)";
            if (_dgvReport1.Columns.Contains("TransportRevenue")) _dgvReport1.Columns["TransportRevenue"].HeaderText = "Fletes ($)";
            if (_dgvReport1.Columns.Contains("SurchargesRevenue")) _dgvReport1.Columns["SurchargesRevenue"].HeaderText = "Recargos ($)";
            if (_dgvReport1.Columns.Contains("TaxTotal")) _dgvReport1.Columns["TaxTotal"].HeaderText = "IVA ($)";
            if (_dgvReport1.Columns.Contains("GrandTotalRevenue")) _dgvReport1.Columns["GrandTotalRevenue"].HeaderText = "Ingreso Total ($)";
        }

        private void FormatReport2Headers()
        {
            if (_dgvReport2.Columns.Contains("ModelCode")) _dgvReport2.Columns["ModelCode"].HeaderText = "Código Modelo";
            if (_dgvReport2.Columns.Contains("ModelName")) _dgvReport2.Columns["ModelName"].HeaderText = "Modelo";
            if (_dgvReport2.Columns.Contains("CategoryName")) _dgvReport2.Columns["CategoryName"].HeaderText = "Categoría";
            if (_dgvReport2.Columns.Contains("BrandName")) _dgvReport2.Columns["BrandName"].HeaderText = "Marca";
            if (_dgvReport2.Columns.Contains("TotalDaysRented")) _dgvReport2.Columns["TotalDaysRented"].HeaderText = "Días Rentados";
            if (_dgvReport2.Columns.Contains("GrossRentalRevenue")) _dgvReport2.Columns["GrossRentalRevenue"].HeaderText = "Ingreso Bruto ($)";
            if (_dgvReport2.Columns.Contains("TotalMaintenanceCost")) _dgvReport2.Columns["TotalMaintenanceCost"].HeaderText = "Costo Taller ($)";
            if (_dgvReport2.Columns.Contains("NetProfit")) _dgvReport2.Columns["NetProfit"].HeaderText = "Utilidad Neta ($)";
        }

        private void FormatReport3Headers()
        {
            if (_dgvReport3.Columns.Contains("EmployeeNumber")) _dgvReport3.Columns["EmployeeNumber"].HeaderText = "No. Empleado";
            if (_dgvReport3.Columns.Contains("FullName")) _dgvReport3.Columns["FullName"].HeaderText = "Colaborador";
            if (_dgvReport3.Columns.Contains("JobTitle")) _dgvReport3.Columns["JobTitle"].HeaderText = "Puesto";
            if (_dgvReport3.Columns.Contains("BranchName")) _dgvReport3.Columns["BranchName"].HeaderText = "Sucursal";
            if (_dgvReport3.Columns.Contains("ContractsCreatedCount")) _dgvReport3.Columns["ContractsCreatedCount"].HeaderText = "Contratos Emitidos";
            if (_dgvReport3.Columns.Contains("TotalContractRevenue")) _dgvReport3.Columns["TotalContractRevenue"].HeaderText = "Ingreso Facturado ($)";
            if (_dgvReport3.Columns.Contains("InspectionsPerformedCount")) _dgvReport3.Columns["InspectionsPerformedCount"].HeaderText = "Inspecciones Realizadas";
            if (_dgvReport3.Columns.Contains("MaintenanceOrdersHandledCount")) _dgvReport3.Columns["MaintenanceOrdersHandledCount"].HeaderText = "Órdenes de Taller Atendidas";
        }

        private void FormatReport4Headers()
        {
            if (_dgvReport4.Columns.Contains("UnitInternalCode")) _dgvReport4.Columns["UnitInternalCode"].HeaderText = "Cód. Unidad";
            if (_dgvReport4.Columns.Contains("ModelName")) _dgvReport4.Columns["ModelName"].HeaderText = "Modelo";
            if (_dgvReport4.Columns.Contains("BranchName")) _dgvReport4.Columns["BranchName"].HeaderText = "Sucursal";
            if (_dgvReport4.Columns.Contains("CurrentHourMeter")) _dgvReport4.Columns["CurrentHourMeter"].HeaderText = "Horómetro Actual (h)";
            if (_dgvReport4.Columns.Contains("HoursSinceLastMaintenance")) _dgvReport4.Columns["HoursSinceLastMaintenance"].HeaderText = "Horas desde Serv. (h)";
            if (_dgvReport4.Columns.Contains("RemainingHoursBeforeService")) _dgvReport4.Columns["RemainingHoursBeforeService"].HeaderText = "Horas Remanentes (h)";
            if (_dgvReport4.Columns.Contains("PctIntervalConsumed")) _dgvReport4.Columns["PctIntervalConsumed"].HeaderText = "% Consumido";
            if (_dgvReport4.Columns.Contains("PreventiveAlertStatus")) _dgvReport4.Columns["PreventiveAlertStatus"].HeaderText = "Alerta Preventiva";
            if (_dgvReport4.Columns.Contains("OrderFolio")) _dgvReport4.Columns["OrderFolio"].HeaderText = "Folio Orden Taller";
            if (_dgvReport4.Columns.Contains("OrderStatus")) _dgvReport4.Columns["OrderStatus"].HeaderText = "Estatus Taller";
            if (_dgvReport4.Columns.Contains("TechnicianName")) _dgvReport4.Columns["TechnicianName"].HeaderText = "Técnico";
        }

        private void FormatReport5Headers()
        {
            if (_dgvReport5.Columns.Contains("ContractYear")) _dgvReport5.Columns["ContractYear"].HeaderText = "Año";
            if (_dgvReport5.Columns.Contains("ContractMonth")) _dgvReport5.Columns["ContractMonth"].HeaderText = "Mes";
            if (_dgvReport5.Columns.Contains("BranchName")) _dgvReport5.Columns["BranchName"].HeaderText = "Sucursal";
            if (_dgvReport5.Columns.Contains("ContractsCount")) _dgvReport5.Columns["ContractsCount"].HeaderText = "Contratos";
            if (_dgvReport5.Columns.Contains("BaseRentalRevenue")) _dgvReport5.Columns["BaseRentalRevenue"].HeaderText = "Renta Base ($)";
            if (_dgvReport5.Columns.Contains("TransportRevenue")) _dgvReport5.Columns["TransportRevenue"].HeaderText = "Fletes ($)";
            if (_dgvReport5.Columns.Contains("SurchargesRevenue")) _dgvReport5.Columns["SurchargesRevenue"].HeaderText = "Recargos ($)";
            if (_dgvReport5.Columns.Contains("TaxTotal")) _dgvReport5.Columns["TaxTotal"].HeaderText = "IVA ($)";
            if (_dgvReport5.Columns.Contains("GrandTotalRevenue")) _dgvReport5.Columns["GrandTotalRevenue"].HeaderText = "Total Ingresos ($)";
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
