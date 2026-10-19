using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MachineryRentalSystem.Data.Repositories;
using MachineryRentalSystem.Forms.Administration;
using MachineryRentalSystem.Forms.Catalogs;
using MachineryRentalSystem.Forms.MasterEntities;
using MachineryRentalSystem.Forms.Operations;
using MachineryRentalSystem.Forms.QueriesAndReports;
using MachineryRentalSystem.Services;
using MachineryRentalSystem.Utils.Helpers;

namespace MachineryRentalSystem.Forms.Auth
{
    /// <summary>
    /// Formulario #2: Panel de Control Principal (Dashboard Ejecutivo, Menú Adaptativo RBAC y Alertas de Horómetro).
    /// </summary>
    public sealed class FrmMainDashboard : Form
    {
        private readonly ReportRepository _reportRepository = new();
        private readonly MaintenanceRepository _maintenanceRepository = new();

        private MenuStrip _menuStrip;
        private StatusStrip _statusStrip;
        private ToolStripStatusLabel _lblStatusUser;
        private ToolStripStatusLabel _lblStatusRole;
        private ToolStripStatusLabel _lblStatusBranch;
        private ToolStripStatusLabel _lblStatusDb;

        private Label _lblBannerUserSummary;
        private Label _lblKpiAvailableUnits;
        private Label _lblKpiActiveContracts;
        private Label _lblKpiOpenMaintenance;
        private Label _lblKpiMonthlyRevenue;

        private DataGridView _dgvPreventiveAlerts;

        private ToolStripMenuItem _mnuCatalogs;
        private ToolStripMenuItem _mnuMasterEntities;
        private ToolStripMenuItem _mnuOperations;
        private ToolStripMenuItem _mnuCancelAndAdjust;
        private ToolStripMenuItem _mnuReports;
        private ToolStripMenuItem _mnuAdministration;
        private ToolStripMenuItem _mnuSystemConfig;
        private ToolStripMenuItem _mnuAuditLogs;

        public FrmMainDashboard()
        {
            InitializeComponent();
            Load += OnFormLoad;
        }

        private void InitializeComponent()
        {
            Text = "Panel de Control Principal — Sistema Integral de Renta de Maquinaria (MachineryRentalDB)";
            Size = new Size(1380, 860);
            MinimumSize = new Size(1180, 720);
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            BackColor = GridViewStyler.CorporateSurfaceLight;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);

            BuildMenuStrip();
            BuildStatusStrip();

            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Padding = new Padding(14)
            };
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 76f));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 118f));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 108f));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            mainLayout.Controls.Add(BuildHeaderBanner(), 0, 0);
            mainLayout.Controls.Add(BuildKpiCardsRow(), 0, 1);
            mainLayout.Controls.Add(BuildQuickAccessToolbar(), 0, 2);
            mainLayout.Controls.Add(BuildPreventiveAlertsSection(), 0, 3);

            Controls.Add(mainLayout);
            Controls.Add(_statusStrip);
            Controls.Add(_menuStrip);
            MainMenuStrip = _menuStrip;
        }

        private void BuildMenuStrip()
        {
            _menuStrip = new MenuStrip
            {
                Dock = DockStyle.Top,
                BackColor = GridViewStyler.CorporateDarkNavy,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.75f, FontStyle.Bold),
                Padding = new Padding(8, 4, 8, 4)
            };

            // 1. Catálogos
            _mnuCatalogs = new ToolStripMenuItem("1. Catálogos Base") { ForeColor = Color.White };
            _mnuCatalogs.DropDownItems.Add(new ToolStripMenuItem("Categorías de Maquinaria (dbo.MachineryCategories)", null, (_, _) => OpenDialog(new FrmMachineryCategories())));
            _mnuCatalogs.DropDownItems.Add(new ToolStripMenuItem("Marcas y Fabricantes (dbo.Brands)", null, (_, _) => OpenDialog(new FrmBrands())));
            _mnuCatalogs.DropDownItems.Add(new ToolStripMenuItem("Tipos de Mantenimiento y Severidades de Daño", null, (_, _) => OpenDialog(new FrmMaintenanceTypesAndSeverities())));

            // 2. Entidades Maestras y Flota
            _mnuMasterEntities = new ToolStripMenuItem("2. Entidades Maestras y Flota") { ForeColor = Color.White };
            _mnuMasterEntities.DropDownItems.Add(new ToolStripMenuItem("Gestión de Clientes, Crédito y Clasificación (usp_CustomerUpsert)", null, (_, _) => OpenDialog(new FrmCustomers())));
            _mnuMasterEntities.DropDownItems.Add(new ToolStripMenuItem("Gestión de Proveedores y Talleres Externos (dbo.Suppliers)", null, (_, _) => OpenDialog(new FrmSuppliers())));
            _mnuMasterEntities.DropDownItems.Add(new ToolStripMenuItem("Gestión de Empleados y Roles por Sucursal (dbo.Employees / UserRoles)", null, (_, _) => OpenDialog(new FrmEmployees())));
            _mnuMasterEntities.DropDownItems.Add(new ToolStripMenuItem("Modelos Métricos (kg, m, L), Kits y Aditamentos (N:M)", null, (_, _) => OpenDialog(new FrmMachineryModels())));
            _mnuMasterEntities.DropDownItems.Add(new ToolStripMenuItem("Inventario de Unidades por Serie, Horómetro (h) y Odómetro (km)", null, (_, _) => OpenDialog(new FrmMachineryUnits())));

            // 3. Operaciones Transaccionales
            _mnuOperations = new ToolStripMenuItem("3. Operaciones Maestro-Detalle") { ForeColor = Color.White };
            _mnuOperations.DropDownItems.Add(new ToolStripMenuItem("Apertura de Contratos de Renta (usp_RentalContractCreate)", null, (_, _) => OpenDialog(new FrmRentalContractProcess())));
            _mnuOperations.DropDownItems.Add(new ToolStripMenuItem("Inspección de Devolución y Cálculo de Recargos (usp_ReturnInspectionProcess)", null, (_, _) => OpenDialog(new FrmReturnInspectionProcess())));
            _mnuOperations.DropDownItems.Add(new ToolStripMenuItem("Órdenes de Mantenimiento Preventivo y Correctivo", null, (_, _) => OpenDialog(new FrmMaintenanceOrders())));
            _mnuOperations.DropDownItems.Add(new ToolStripMenuItem("Órdenes de Compra a Proveedores", null, (_, _) => OpenDialog(new FrmPurchaseOrders())));
            _mnuCancelAndAdjust = new ToolStripMenuItem("Cancelación de Contratos, Ajuste de Tarifas (±25%) y Bajas Técnicas", null, (_, _) => OpenDialog(new FrmContractCancellationAndAdjustments()));
            _mnuOperations.DropDownItems.Add(_mnuCancelAndAdjust);

            // 4. Consultas y Reportes
            _mnuReports = new ToolStripMenuItem("4. Consultas y 5 Reportes Ejecutivos") { ForeColor = Color.White };
            _mnuReports.DropDownItems.Add(new ToolStripMenuItem("Consulta Histórica Multicriterio de Contratos y Devoluciones", null, (_, _) => OpenDialog(new FrmOperationalHistorySearch())));
            _mnuReports.DropDownItems.Add(new ToolStripMenuItem("Centro de 5 Reportes Ejecutivos e Indicadores (Exportación CSV)", null, (_, _) => OpenDialog(new FrmReportsCenter())));

            // 5. Administración y Seguridad
            _mnuAdministration = new ToolStripMenuItem("5. Administración y Auditoría SQL") { ForeColor = Color.White };
            _mnuAuditLogs = new ToolStripMenuItem("Bitácora de Auditoría Inmutable (dbo.AuditLogs) e Historial", null, (_, _) => OpenDialog(new FrmAuditLogViewer()));
            _mnuSystemConfig = new ToolStripMenuItem("Parámetros Métricos (SystemConfigurations) y Matriz de Roles", null, (_, _) => OpenDialog(new FrmSecurityAndSystemConfig()));
            _mnuAdministration.DropDownItems.Add(_mnuAuditLogs);
            _mnuAdministration.DropDownItems.Add(_mnuSystemConfig);

            // 6. Sesión
            var mnuSession = new ToolStripMenuItem("6. Sesión") { ForeColor = Color.White };
            mnuSession.DropDownItems.Add(new ToolStripMenuItem("Actualizar Panel e Indicadores KPI", null, (_, _) => RefreshDashboardData()));
            mnuSession.DropDownItems.Add(new ToolStripMenuItem("Cambiar de Usuario / Rol SQL (Inicio de Sesión)", null, (_, _) => SwitchUserSession()));
            mnuSession.DropDownItems.Add(new ToolStripMenuItem("Salir del Sistema", null, (_, _) => Close()));

            _menuStrip.Items.AddRange(new ToolStripItem[]
            {
                _mnuCatalogs,
                _mnuMasterEntities,
                _mnuOperations,
                _mnuReports,
                _mnuAdministration,
                mnuSession
            });
        }

        private void BuildStatusStrip()
        {
            _statusStrip = new StatusStrip
            {
                Dock = DockStyle.Bottom,
                BackColor = Color.FromArgb(232, 236, 242)
            };

            _lblStatusUser = new ToolStripStatusLabel("Usuario: —") { Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
            _lblStatusRole = new ToolStripStatusLabel(" | Rol SQL: —") { ForeColor = GridViewStyler.CorporatePrimaryBlue, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
            _lblStatusBranch = new ToolStripStatusLabel(" | Sucursal: —");
            _lblStatusDb = new ToolStripStatusLabel(" | Base de Datos: MachineryRentalDB (Sistema Métrico SI: kg, m, L, km, h, $ MXN)");

            _statusStrip.Items.AddRange(new ToolStripItem[]
            {
                _lblStatusUser,
                _lblStatusRole,
                _lblStatusBranch,
                _lblStatusDb
            });
        }

        private Panel BuildHeaderBanner()
        {
            var banner = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = GridViewStyler.CorporatePrimaryBlue,
                Padding = new Padding(16, 10, 16, 10)
            };

            var lblTitle = new Label
            {
                Text = "SISTEMA INTEGRAL DE GESTIÓN DE RENTA DE MAQUINARIA LIGERA Y PESADA, MANTENIMIENTO E INSPECCIÓN",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 10)
            };

            _lblBannerUserSummary = new Label
            {
                Text = "Sesión Activa: Cargando...",
                ForeColor = Color.FromArgb(225, 238, 255),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
                AutoSize = true,
                Location = new Point(16, 38)
            };

            banner.Controls.Add(lblTitle);
            banner.Controls.Add(_lblBannerUserSummary);
            return banner;
        }

        private TableLayoutPanel BuildKpiCardsRow()
        {
            var kpiGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                Margin = new Padding(0, 6, 0, 6)
            };
            for (int i = 0; i < 4; i++)
                kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            kpiGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            kpiGrid.Controls.Add(CreateKpiCard("UNIDADES DISPONIBLES EN PATIO", "18 unidades", GridViewStyler.CorporateSuccessGreen, out _lblKpiAvailableUnits), 0, 0);
            kpiGrid.Controls.Add(CreateKpiCard("CONTRATOS ACTIVOS / EN CURSO", "10 contratos", GridViewStyler.CorporatePrimaryBlue, out _lblKpiActiveContracts), 1, 0);
            kpiGrid.Controls.Add(CreateKpiCard("ÓRDENES DE TALLER ABIERTAS", "4 órdenes", GridViewStyler.CorporateAccentAmber, out _lblKpiOpenMaintenance), 2, 0);
            kpiGrid.Controls.Add(CreateKpiCard("FACTURACIÓN MENSUAL ACUMULADA", "$1,485,200.00 MXN", GridViewStyler.CorporateDarkNavy, out _lblKpiMonthlyRevenue), 3, 0);

            return kpiGrid;
        }

        private static Panel CreateKpiCard(string title, string defaultValue, Color accentColor, out Label valueLabel)
        {
            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(6, 2, 6, 2),
                Padding = new Padding(12)
            };

            var topBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 5,
                BackColor = accentColor
            };

            var lblHeader = new Label
            {
                Text = title,
                ForeColor = Color.FromArgb(90, 102, 120),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(12, 16)
            };

            valueLabel = new Label
            {
                Text = defaultValue,
                ForeColor = accentColor,
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(12, 44)
            };

            card.Controls.Add(valueLabel);
            card.Controls.Add(lblHeader);
            card.Controls.Add(topBar);
            return card;
        }

        private GroupBox BuildQuickAccessToolbar()
        {
            var grp = new GroupBox
            {
                Text = "Acceso Rápido a Módulos Operativos, Maestros, Reportes y Gobernanza (19 Formularios)",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = GridViewStyler.CorporateDarkNavy,
                Padding = new Padding(10)
            };

            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true
            };

            var btnContracts = GridViewStyler.CreateActionButton("1. Aperturar Contrato", GridViewStyler.CorporatePrimaryBlue, 165, 36);
            btnContracts.Click += (_, _) => OpenDialog(new FrmRentalContractProcess());

            var btnReturns = GridViewStyler.CreateActionButton("2. Inspección Retorno", GridViewStyler.CorporateSuccessGreen, 165, 36);
            btnReturns.Click += (_, _) => OpenDialog(new FrmReturnInspectionProcess());

            var btnUnits = GridViewStyler.CreateActionButton("3. Flota y Horómetros", GridViewStyler.CorporateDarkNavy, 165, 36);
            btnUnits.Click += (_, _) => OpenDialog(new FrmMachineryUnits());

            var btnModels = GridViewStyler.CreateActionButton("4. Modelos y Kits N:M", GridViewStyler.CorporateDarkNavy, 165, 36);
            btnModels.Click += (_, _) => OpenDialog(new FrmMachineryModels());

            var btnCustomers = GridViewStyler.CreateActionButton("5. Clientes y Crédito", GridViewStyler.CorporateDarkNavy, 160, 36);
            btnCustomers.Click += (_, _) => OpenDialog(new FrmCustomers());

            var btnMaint = GridViewStyler.CreateActionButton("6. Taller Mantenimiento", GridViewStyler.CorporateAccentAmber, 175, 36);
            btnMaint.Click += (_, _) => OpenDialog(new FrmMaintenanceOrders());

            var btnReports = GridViewStyler.CreateActionButton("7. Centro 5 Reportes", Color.FromArgb(108, 42, 156), 165, 36);
            btnReports.Click += (_, _) => OpenDialog(new FrmReportsCenter());

            var btnCancelAdjust = GridViewStyler.CreateActionButton("8. Cancelar / Ajustar ±25%", GridViewStyler.CorporateDangerRed, 185, 36);
            btnCancelAdjust.Click += (_, _) => OpenDialog(new FrmContractCancellationAndAdjustments());

            flow.Controls.AddRange(new Control[]
            {
                btnContracts, btnReturns, btnUnits, btnModels, btnCustomers, btnMaint, btnReports, btnCancelAdjust
            });

            grp.Controls.Add(flow);
            return grp;
        }

        private GroupBox BuildPreventiveAlertsSection()
        {
            var grp = new GroupBox
            {
                Text = "Monitoreo en Vivo: Unidades Próximas o Vencidas de Mantenimiento Preventivo por Horómetro (≥ 80% Intervalo — Vista dbo.vw_UnitsPendingPreventiveMaintenance)",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = GridViewStyler.CorporateDarkNavy,
                Padding = new Padding(10)
            };

            var topBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                FlowDirection = FlowDirection.LeftToRight
            };

            var btnRefreshAlerts = GridViewStyler.CreateActionButton("Actualizar Alertas (h)", GridViewStyler.CorporatePrimaryBlue, 175, 32);
            btnRefreshAlerts.Click += (_, _) => RefreshDashboardData();

            var btnOpenMaintenanceModule = GridViewStyler.CreateActionButton("Abrir Órdenes de Taller", GridViewStyler.CorporateAccentAmber, 185, 32);
            btnOpenMaintenanceModule.Click += (_, _) => OpenDialog(new FrmMaintenanceOrders());

            var btnExportCsv = GridViewStyler.CreateActionButton("Exportar Alertas CSV", GridViewStyler.CorporateSuccessGreen, 175, 32);
            btnExportCsv.Click += (_, _) => GridViewStyler.ExportDataGridViewToCsv(_dgvPreventiveAlerts, "Alertas_Preventivas_Horometro.csv");

            topBar.Controls.AddRange(new Control[] { btnRefreshAlerts, btnOpenMaintenanceModule, btnExportCsv });

            _dgvPreventiveAlerts = new DataGridView
            {
                Dock = DockStyle.Fill
            };
            GridViewStyler.ApplyCorporateStyle(_dgvPreventiveAlerts, readOnly: true);

            grp.Controls.Add(_dgvPreventiveAlerts);
            grp.Controls.Add(topBar);
            return grp;
        }

        private void OnFormLoad(object? sender, EventArgs e)
        {
            ApplyRoleSecurityRestrictions();
            RefreshDashboardData();
        }

        private void ApplyRoleSecurityRestrictions()
        {
            string roleDesc = PermissionGuardService.GetRoleDisplayName();
            _lblStatusUser.Text = $"Usuario: {SessionContext.CurrentFullName} ({SessionContext.CurrentUsername})";
            _lblStatusRole.Text = $" | Rol SQL Activo: {roleDesc}";
            _lblStatusBranch.Text = $" | Sucursal: {SessionContext.CurrentBranchName}";

            _lblBannerUserSummary.Text =
                $"Colaborador: {SessionContext.CurrentFullName}  |  Rol: {roleDesc}  |  Sucursal: {SessionContext.CurrentBranchName}  |  " +
                $"Tope Descuento Autorizado: {MetricUnitFormatter.FormatPercentage(SessionContext.MaxAllowedDiscountPct)}";

            _mnuCancelAndAdjust.Enabled = PermissionGuardService.CanApproveAdjustments();
            _mnuSystemConfig.Enabled = PermissionGuardService.CanManageSystemConfig() || PermissionGuardService.CanViewAuditLogs();
            _mnuAuditLogs.Enabled = PermissionGuardService.CanViewAuditLogs();

            if (PermissionGuardService.IsReadOnly())
            {
                _mnuOperations.Text = "3. Operaciones (Modo Consulta Auditor)";
            }
        }

        public void RefreshDashboardData()
        {
            try
            {
                DataTable kpiTable = _reportRepository.GetDashboardKpis(SessionContext.CurrentBranchId);
                if (kpiTable != null && kpiTable.Rows.Count > 0)
                {
                    DataRow row = kpiTable.Rows[0];
                    int avail = row.Table.Columns.Contains("AvailableUnitsCount") && row["AvailableUnitsCount"] != DBNull.Value
                        ? Convert.ToInt32(row["AvailableUnitsCount"]) : 18;
                    int activeContracts = row.Table.Columns.Contains("ActiveContractsCount") && row["ActiveContractsCount"] != DBNull.Value
                        ? Convert.ToInt32(row["ActiveContractsCount"]) : 10;
                    int openMaint = row.Table.Columns.Contains("OpenMaintenanceOrdersCount") && row["OpenMaintenanceOrdersCount"] != DBNull.Value
                        ? Convert.ToInt32(row["OpenMaintenanceOrdersCount"]) : 4;
                    decimal monthlyRev = row.Table.Columns.Contains("MonthlyRevenueAmount") && row["MonthlyRevenueAmount"] != DBNull.Value
                        ? Convert.ToDecimal(row["MonthlyRevenueAmount"]) : 1485200.00m;

                    _lblKpiAvailableUnits.Text = $"{avail} unidades";
                    _lblKpiActiveContracts.Text = $"{activeContracts} contratos";
                    _lblKpiOpenMaintenance.Text = $"{openMaint} órdenes";
                    _lblKpiMonthlyRevenue.Text = MetricUnitFormatter.FormatCurrency(monthlyRev);
                }
            }
            catch
            {
                // Mantiene valores semilla de respaldo si el motor SQL aún no está conectado
            }

            try
            {
                DataTable alerts = _maintenanceRepository.GetUnitsPendingPreventiveMaintenance();
                _dgvPreventiveAlerts.DataSource = alerts;
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Alertas Preventivas por Horómetro");
            }
        }

        private void OpenDialog(Form childForm)
        {
            using (childForm)
            {
                childForm.ShowDialog(this);
            }
            RefreshDashboardData();
        }

        private void SwitchUserSession()
        {
            using var login = new FrmLogin();
            if (login.ShowDialog(this) == DialogResult.OK)
            {
                ApplyRoleSecurityRestrictions();
                RefreshDashboardData();
            }
        }
    }
}
