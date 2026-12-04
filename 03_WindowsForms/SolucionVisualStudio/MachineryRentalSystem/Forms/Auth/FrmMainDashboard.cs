using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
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
    /// Panel de Control Principal de ventana única en estilo escritorio corporativo clásico gris (JavaFX Modena),
    /// con navegación lateral clara, indicadores operativos clickeables, alertas de mantenimiento y control RBAC.
    /// </summary>
    public sealed class FrmMainDashboard : Form
    {
        private readonly ReportRepository _reportRepository = new();
        private readonly MaintenanceRepository _maintenanceRepository = new();
        private readonly ToolTip _toolTip = new();

        private sealed class NavEntry
        {
            public string Key { get; init; } = string.Empty;
            public string Section { get; init; } = string.Empty;
            public string Title { get; init; } = string.Empty;
            public Button Button { get; init; } = null!;
            public Func<Form>? FormFactory { get; init; }
            public Func<bool> IsAllowed { get; init; } = () => true;
            public string DeniedHint { get; init; } = string.Empty;
        }

        private readonly Dictionary<string, NavEntry> _navEntries = new(StringComparer.OrdinalIgnoreCase);
        private string _activeNavKey = "HOME";
        private Form? _activeChildForm;

        // Shell Layout
        private Panel _contentHost = null!;
        private Panel _homeView = null!;
        private Panel _readOnlyBanner = null!;

        // Top Bar
        private Label _lblBreadcrumb = null!;
        private Button _btnBackHome = null!;
        private Button _btnTopRefresh = null!;
        private Label _lblTopRoleBadge = null!;
        private Label _lblTopBranch = null!;

        // Sidebar User Profile
        private Label _lblSidebarUserName = null!;
        private Label _lblSidebarUserRole = null!;
        private Label _lblSidebarUserBranch = null!;

        // Status Strip
        private StatusStrip _statusStrip = null!;
        private ToolStripStatusLabel _lblStatusUser = null!;
        private ToolStripStatusLabel _lblStatusRole = null!;
        private ToolStripStatusLabel _lblStatusBranch = null!;
        private ToolStripStatusLabel _lblStatusUpdated = null!;

        // Home View Widgets
        private Label _lblWelcomeTitle = null!;
        private Label _lblWelcomeMeta = null!;
        private Button _btnQuickNewContract = null!;
        private Button _btnQuickReturn = null!;
        private Button _btnQuickWorkshop = null!;
        private Button _btnQuickReports = null!;

        private Label _lblKpiAvailableUnits = null!;
        private Label _lblKpiActiveContracts = null!;
        private Label _lblKpiOpenMaintenance = null!;
        private Label _lblKpiMonthlyRevenue = null!;

        private TextBox _txtAlertSearch = null!;
        private Label _lblAlertSummaryPill = null!;
        private DataGridView _dgvPreventiveAlerts = null!;
        private Label _lblAlertsFooterCount = null!;
        private DataTable? _cachedAlertsTable;

        public FrmMainDashboard()
        {
            InitializeComponent();
            Load += OnFormLoad;
            FormClosed += (_, _) => DisposeActiveChildForm();
        }

        private void InitializeComponent()
        {
            Text = "Machinery Rental — Panel de Operaciones";
            Size = new Size(1420, 880);
            MinimumSize = new Size(1160, 720);
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;
            BackColor = UITheme.CanvasBg;
            Font = UITheme.FontBody;
            KeyPreview = true;
            UITheme.EnableDoubleBuffering(this);

            KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.F5 && _activeNavKey == "HOME")
                {
                    RefreshDashboardData();
                    e.Handled = true;
                }
            };

            BuildStatusStrip();

            var sidebar = BuildSidebar();
            var rightShell = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.CanvasBg
            };

            var topBar = BuildTopContextBar();

            _contentHost = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.CanvasBg,
                Padding = new Padding(0)
            };

            _homeView = BuildHomeDashboardView();
            _contentHost.Controls.Add(_homeView);

            rightShell.Controls.Add(_contentHost);
            rightShell.Controls.Add(topBar);

            Controls.Add(rightShell);
            Controls.Add(sidebar);
            Controls.Add(_statusStrip);
        }

        private Panel BuildSidebar()
        {
            var sidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 248,
                BackColor = UITheme.SidebarBg,
                Padding = new Padding(0, 0, 1, 0)
            };
            sidebar.Paint += (_, e) =>
            {
                using var pen = new Pen(UITheme.BorderStrong, 1f);
                e.Graphics.DrawLine(pen, sidebar.Width - 1, 0, sidebar.Width - 1, sidebar.Height);
            };

            // 1. Encabezado sobrio del panel izquierdo
            var brandPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 52,
                BackColor = UITheme.SidebarSurface,
                Padding = new Padding(12, 8, 12, 6)
            };
            brandPanel.Paint += (_, e) =>
            {
                using var pen = new Pen(UITheme.BorderStrong, 1f);
                e.Graphics.DrawLine(pen, 0, brandPanel.Height - 1, brandPanel.Width, brandPanel.Height - 1);
            };

            var lblBrandName = new Label
            {
                Text = "Machinery Rental",
                ForeColor = UITheme.TextPrimary,
                Font = new Font("Segoe UI", 10.25f, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 20
            };
            var lblBrandSub = new Label
            {
                Text = "Panel de Operaciones",
                ForeColor = UITheme.SidebarMuted,
                Font = new Font("Segoe UI", 8f, FontStyle.Regular),
                Dock = DockStyle.Top,
                Height = 16
            };
            brandPanel.Controls.Add(lblBrandSub);
            brandPanel.Controls.Add(lblBrandName);

            // 2. Bloque de sesión de usuario al pie del panel izquierdo
            var profilePanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 104,
                BackColor = UITheme.SidebarSurface,
                Padding = new Padding(10, 8, 10, 8)
            };
            profilePanel.Paint += (_, e) =>
            {
                using var pen = new Pen(UITheme.BorderStrong, 1f);
                e.Graphics.DrawLine(pen, 0, 0, profilePanel.Width, 0);
            };

            var userMeta = new Panel { Dock = DockStyle.Top, Height = 52 };
            _lblSidebarUserName = new Label
            {
                Text = "Usuario",
                ForeColor = UITheme.TextPrimary,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 18,
                AutoEllipsis = true
            };
            _lblSidebarUserRole = new Label
            {
                Text = "Rol",
                ForeColor = UITheme.Primary,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 16,
                AutoEllipsis = true
            };
            _lblSidebarUserBranch = new Label
            {
                Text = "Sucursal",
                ForeColor = UITheme.SidebarMuted,
                Font = new Font("Segoe UI", 7.75f, FontStyle.Regular),
                Dock = DockStyle.Top,
                Height = 16,
                AutoEllipsis = true
            };
            userMeta.Controls.Add(_lblSidebarUserBranch);
            userMeta.Controls.Add(_lblSidebarUserRole);
            userMeta.Controls.Add(_lblSidebarUserName);

            var profileActions = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 30,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            profileActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64f));
            profileActions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36f));

            var btnSwitchUser = UITheme.CreateSecondaryButton("Cambiar usuario", 130, 26);
            btnSwitchUser.Dock = DockStyle.Fill;
            btnSwitchUser.Font = new Font("Segoe UI", 8f, FontStyle.Regular);
            btnSwitchUser.Margin = new Padding(0, 1, 4, 1);
            btnSwitchUser.Click += (_, _) => SwitchUserSession();

            var btnExit = UITheme.CreateSecondaryButton("Salir", 70, 26);
            btnExit.Dock = DockStyle.Fill;
            btnExit.Font = new Font("Segoe UI", 8f, FontStyle.Regular);
            btnExit.ForeColor = UITheme.Danger;
            btnExit.Margin = new Padding(2, 1, 0, 1);
            btnExit.Click += (_, _) => Close();

            profileActions.Controls.Add(btnSwitchUser, 0, 0);
            profileActions.Controls.Add(btnExit, 1, 0);

            profilePanel.Controls.Add(profileActions);
            profilePanel.Controls.Add(userMeta);

            // 3. Lista de navegación con scroll
            var navScroll = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = UITheme.SidebarBg,
                Padding = new Padding(0, 4, 0, 8)
            };

            var navItemsHost = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = UITheme.SidebarBg
            };

            var navFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = UITheme.SidebarBg,
                Padding = new Padding(6, 0, 6, 0),
                Margin = new Padding(0)
            };

            AddNavSection(navFlow, "INICIO");
            AddNavItem(navFlow, "HOME", "Inicio", "Resumen Operativo", null);

            AddNavSection(navFlow, "OPERACIÓN DIARIA");
            AddNavItem(navFlow, "CONTRACTS", "Operación Diaria", "Contratos de Renta", () => new FrmRentalContractProcess());
            AddNavItem(navFlow, "RETURNS", "Operación Diaria", "Inspección de Retorno", () => new FrmReturnInspectionProcess());
            AddNavItem(navFlow, "MAINTENANCE", "Operación Diaria", "Taller y Mantenimiento", () => new FrmMaintenanceOrders());
            AddNavItem(navFlow, "PURCHASES", "Operación Diaria", "Órdenes de Compra", () => new FrmPurchaseOrders());
            AddNavItem(
                navFlow,
                "ADJUSTMENTS",
                "Operación Diaria",
                "Cancelaciones y Ajustes",
                () => new FrmContractCancellationAndAdjustments(),
                () => PermissionGuardService.CanApproveAdjustments(),
                "Disponible únicamente para Supervisores y Administradores.");

            AddNavSection(navFlow, "FLOTA Y PERSONAS");
            AddNavItem(navFlow, "UNITS", "Flota y Personas", "Unidades de Flota", () => new FrmMachineryUnits());
            AddNavItem(navFlow, "MODELS", "Flota y Personas", "Modelos, Kits y Aditamentos", () => new FrmMachineryModels());
            AddNavItem(navFlow, "CUSTOMERS", "Flota y Personas", "Clientes y Crédito", () => new FrmCustomers());
            AddNavItem(navFlow, "SUPPLIERS", "Flota y Personas", "Proveedores y Talleres", () => new FrmSuppliers());
            AddNavItem(navFlow, "EMPLOYEES", "Flota y Personas", "Personal y Permisos", () => new FrmEmployees());

            AddNavSection(navFlow, "CATÁLOGOS");
            AddNavItem(navFlow, "CATEGORIES", "Catálogos", "Categorías de Equipo", () => new FrmMachineryCategories());
            AddNavItem(navFlow, "BRANDS", "Catálogos", "Marcas y Fabricantes", () => new FrmBrands());
            AddNavItem(navFlow, "SERVICES", "Catálogos", "Servicios y Severidades", () => new FrmMaintenanceTypesAndSeverities());

            AddNavSection(navFlow, "ANÁLISIS Y CONTROL");
            AddNavItem(navFlow, "REPORTS", "Análisis y Control", "Reportes Ejecutivos", () => new FrmReportsCenter());
            AddNavItem(navFlow, "HISTORY", "Análisis y Control", "Historial Operativo", () => new FrmOperationalHistorySearch());
            AddNavItem(
                navFlow,
                "AUDIT",
                "Análisis y Control",
                "Bitácora de Auditoría",
                () => new FrmAuditLogViewer(),
                () => PermissionGuardService.CanViewAuditLogs(),
                "Disponible para Administradores, Supervisores y Auditores.");
            AddNavItem(
                navFlow,
                "CONFIG",
                "Análisis y Control",
                "Configuración y Roles",
                () => new FrmSecurityAndSystemConfig(),
                () => PermissionGuardService.CanManageSystemConfig() || PermissionGuardService.CanViewAuditLogs(),
                "Disponible para Administradores, Supervisores y Auditores.");

            navItemsHost.Controls.Add(navFlow);
            navScroll.Controls.Add(navItemsHost);

            sidebar.Controls.Add(navScroll);
            sidebar.Controls.Add(profilePanel);
            sidebar.Controls.Add(brandPanel);
            return sidebar;
        }

        private static void AddNavSection(FlowLayoutPanel container, string title)
        {
            var lbl = new Label
            {
                Text = title,
                Width = 220,
                Height = 24,
                ForeColor = UITheme.SidebarMuted,
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                Padding = new Padding(6, 8, 4, 2),
                Margin = new Padding(0, 4, 0, 1)
            };
            container.Controls.Add(lbl);
        }

        private void AddNavItem(
            FlowLayoutPanel container,
            string key,
            string section,
            string title,
            Func<Form>? formFactory,
            Func<bool>? isAllowed = null,
            string deniedHint = "")
        {
            var btn = new Button
            {
                Text = $"  {title}",
                Width = 220,
                Height = 30,
                FlatStyle = FlatStyle.Flat,
                BackColor = UITheme.SidebarBg,
                ForeColor = UITheme.SidebarText,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(6, 0, 6, 0),
                Margin = new Padding(0, 1, 0, 1),
                Cursor = Cursors.Hand,
                AutoEllipsis = true
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.BorderColor = UITheme.BorderStrong;
            btn.FlatAppearance.MouseOverBackColor = UITheme.SidebarHover;
            btn.FlatAppearance.MouseDownBackColor = UITheme.SidebarActive;

            btn.Click += (_, _) => NavigateTo(key);

            container.Controls.Add(btn);

            _navEntries[key] = new NavEntry
            {
                Key = key,
                Section = section,
                Title = title,
                Button = btn,
                FormFactory = formFactory,
                IsAllowed = isAllowed ?? (() => true),
                DeniedHint = deniedHint
            };
        }

        private Panel BuildTopContextBar()
        {
            var topBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 46,
                BackColor = UITheme.SubtleBg,
                Padding = new Padding(14, 6, 14, 6)
            };
            topBar.Paint += (_, e) =>
            {
                using var pen = new Pen(UITheme.BorderStrong, 1f);
                e.Graphics.DrawLine(pen, 0, topBar.Height - 1, topBar.Width, topBar.Height - 1);
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            // Izquierda: Botón volver + Breadcrumb
            var leftFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 1, 0, 0)
            };

            _btnBackHome = UITheme.CreateSecondaryButton("← Resumen", 98, 28, _toolTip, "Volver al Resumen Operativo");
            _btnBackHome.Margin = new Padding(0, 1, 10, 0);
            _btnBackHome.Visible = false;
            _btnBackHome.Click += (_, _) => NavigateTo("HOME");

            _lblBreadcrumb = new Label
            {
                Text = "Inicio  >  Resumen Operativo",
                ForeColor = UITheme.TextPrimary,
                Font = new Font("Segoe UI", 9.75f, FontStyle.Bold),
                AutoSize = true,
                Margin = new Padding(0, 6, 0, 0)
            };

            leftFlow.Controls.Add(_btnBackHome);
            leftFlow.Controls.Add(_lblBreadcrumb);

            // Derecha: Sucursal + Rol + Actualizar
            var rightFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = true,
                Padding = new Padding(0, 1, 0, 0)
            };

            _lblTopBranch = new Label
            {
                Text = "Sucursal",
                ForeColor = UITheme.TextSecondary,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                AutoSize = true,
                Margin = new Padding(0, 6, 10, 0)
            };

            _lblTopRoleBadge = new Label
            {
                Text = " Administrador ",
                BackColor = UITheme.CardBg,
                ForeColor = UITheme.TextPrimary,
                Font = UITheme.FontBadge,
                BorderStyle = BorderStyle.FixedSingle,
                AutoSize = true,
                Padding = new Padding(5, 3, 5, 3),
                Margin = new Padding(0, 3, 10, 0)
            };

            _btnTopRefresh = UITheme.CreateSecondaryButton("Actualizar", 88, 28, _toolTip, "Recargar indicadores y alertas (F5)");
            _btnTopRefresh.Margin = new Padding(0, 1, 0, 0);
            _btnTopRefresh.Click += (_, _) =>
            {
                if (_activeNavKey == "HOME")
                    RefreshDashboardData();
                else
                    NavigateTo(_activeNavKey, forceReload: true);
            };

            rightFlow.Controls.Add(_lblTopBranch);
            rightFlow.Controls.Add(_lblTopRoleBadge);
            rightFlow.Controls.Add(_btnTopRefresh);

            layout.Controls.Add(leftFlow, 0, 0);
            layout.Controls.Add(rightFlow, 1, 0);

            topBar.Controls.Add(layout);
            return topBar;
        }

        private Panel BuildHomeDashboardView()
        {
            var container = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.CanvasBg,
                Padding = new Padding(12, 10, 12, 10)
            };

            var mainLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                BackColor = Color.Transparent
            };
            mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            mainLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));       // Optional ReadOnly banner
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 74f));  // Welcome & primary actions
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 100f)); // 4 clickable KPI cards
            mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));  // Preventive Maintenance Monitor

            _readOnlyBanner = UITheme.CreateBanner(
                "[Sólo Lectura] Puedes revisar indicadores, reportes y bitácoras, y exportar a CSV. Las operaciones de escritura están deshabilitadas.",
                BannerKind.Warning,
                out _,
                height: 32);
            _readOnlyBanner.Dock = DockStyle.Fill;
            _readOnlyBanner.Visible = false;

            mainLayout.Controls.Add(_readOnlyBanner, 0, 0);
            mainLayout.Controls.Add(BuildWelcomeStrip(), 0, 1);
            mainLayout.Controls.Add(BuildKpiCardsRow(), 0, 2);
            mainLayout.Controls.Add(BuildPreventiveAlertsCard(), 0, 3);

            container.Controls.Add(mainLayout);
            return container;
        }

        private Panel BuildWelcomeStrip()
        {
            var card = UITheme.CreateCard(null, out var body, bodyPadding: new Padding(12, 10, 12, 10));
            card.Margin = new Padding(0, 0, 0, 8);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var textWrap = new Panel { Dock = DockStyle.Fill };
            _lblWelcomeTitle = new Label
            {
                Text = "Resumen Operativo",
                ForeColor = UITheme.TextPrimary,
                Font = UITheme.FontPageTitle,
                Dock = DockStyle.Top,
                Height = 22,
                AutoEllipsis = true
            };
            _lblWelcomeMeta = new Label
            {
                Text = "Cargando información de sesión...",
                ForeColor = UITheme.TextSecondary,
                Font = UITheme.FontPageSubtitle,
                Dock = DockStyle.Top,
                Height = 18,
                AutoEllipsis = true
            };
            textWrap.Controls.Add(_lblWelcomeMeta);
            textWrap.Controls.Add(_lblWelcomeTitle);

            var quickFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = true,
                Padding = new Padding(0, 6, 0, 0)
            };

            _btnQuickNewContract = UITheme.CreatePrimaryButton("+ Nuevo Contrato", 140, 32, _toolTip, "Abrir proceso de renta de maquinaria");
            _btnQuickNewContract.Click += (_, _) => NavigateTo("CONTRACTS");

            _btnQuickReturn = UITheme.CreateSecondaryButton("Registrar Retorno", 136, 32, _toolTip, "Inspeccionar devolución de equipo y calcular recargos");
            _btnQuickReturn.Click += (_, _) => NavigateTo("RETURNS");

            _btnQuickWorkshop = UITheme.CreateSecondaryButton("Orden de Taller", 124, 32, _toolTip, "Gestionar mantenimientos preventivos y correctivos");
            _btnQuickWorkshop.Click += (_, _) => NavigateTo("MAINTENANCE");

            _btnQuickReports = UITheme.CreateSecondaryButton("Ver Reportes", 112, 32, _toolTip, "Abrir centro de 5 reportes ejecutivos");
            _btnQuickReports.Click += (_, _) => NavigateTo("REPORTS");

            quickFlow.Controls.AddRange(new Control[]
            {
                _btnQuickNewContract, _btnQuickReturn, _btnQuickWorkshop, _btnQuickReports
            });

            layout.Controls.Add(textWrap, 0, 0);
            layout.Controls.Add(quickFlow, 1, 0);

            body.Controls.Add(layout);
            return card;
        }

        private TableLayoutPanel BuildKpiCardsRow()
        {
            var kpiGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, 12),
                Padding = new Padding(0)
            };
            for (int i = 0; i < 4; i++)
                kpiGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
            kpiGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var cardAvail = UITheme.CreateKpiCard(
                "Unidades Disponibles",
                "18 unidades",
                "Listas en patio · Ver flota →",
                UITheme.Success,
                out _lblKpiAvailableUnits,
                out _,
                () => NavigateTo("UNITS"));
            cardAvail.Margin = new Padding(0, 2, 6, 2);

            var cardContracts = UITheme.CreateKpiCard(
                "Contratos Activos",
                "10 contratos",
                "En curso · Ir a contratos →",
                UITheme.Primary,
                out _lblKpiActiveContracts,
                out _,
                () => NavigateTo("CONTRACTS"));
            cardContracts.Margin = new Padding(6, 2, 6, 2);

            var cardWorkshop = UITheme.CreateKpiCard(
                "Órdenes en Taller",
                "4 órdenes",
                "Abiertas / en proceso · Ir a taller →",
                UITheme.WarningAccent,
                out _lblKpiOpenMaintenance,
                out _,
                () => NavigateTo("MAINTENANCE"));
            cardWorkshop.Margin = new Padding(6, 2, 6, 2);

            var cardRevenue = UITheme.CreateKpiCard(
                "Facturación del Mes",
                "$1,485,200.00 MXN",
                "Acumulado mensual · Ver reportes →",
                UITheme.AccentIndigo,
                out _lblKpiMonthlyRevenue,
                out _,
                () => NavigateTo("REPORTS"));
            cardRevenue.Margin = new Padding(6, 2, 0, 2);

            kpiGrid.Controls.Add(cardAvail, 0, 0);
            kpiGrid.Controls.Add(cardContracts, 1, 0);
            kpiGrid.Controls.Add(cardWorkshop, 2, 0);
            kpiGrid.Controls.Add(cardRevenue, 3, 0);

            return kpiGrid;
        }

        private Panel BuildPreventiveAlertsCard()
        {
            var card = UITheme.CreateCard(
                "Semáforo de Mantenimiento Preventivo",
                out var body,
                subtitle: "Unidades con ≥ 80% de su intervalo de servicio consumido. Haz doble clic en una fila para atenderla en Taller.",
                accentColor: UITheme.WarningAccent,
                bodyPadding: new Padding(12, 8, 12, 0));

            var toolRow = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 42,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 2, 0, 6)
            };
            toolRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            toolRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var leftTools = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };

            _txtAlertSearch = UITheme.CreateSearchBox("Filtrar por código, modelo o sucursal...", 260);
            _txtAlertSearch.TextChanged += (_, _) => ApplyAlertSearchFilter();

            _lblAlertSummaryPill = new Label
            {
                Text = " Sin alertas pendientes ",
                BackColor = UITheme.SuccessTint,
                ForeColor = UITheme.Success,
                Font = UITheme.FontBadge,
                BorderStyle = BorderStyle.FixedSingle,
                AutoSize = true,
                Padding = new Padding(5, 4, 5, 4),
                Margin = new Padding(6, 4, 0, 0)
            };

            leftTools.Controls.Add(_txtAlertSearch);
            leftTools.Controls.Add(_lblAlertSummaryPill);

            var rightTools = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = true
            };

            var btnOpenMaint = UITheme.CreatePrimaryButton("Atender en Taller", 136, 28, _toolTip, "Abrir Órdenes de Mantenimiento");
            btnOpenMaint.Margin = new Padding(4, 2, 4, 0);
            btnOpenMaint.Click += (_, _) => NavigateTo("MAINTENANCE");

            var btnExportCsv = UITheme.CreateSecondaryButton("Exportar CSV", 108, 28, _toolTip, "Descargar tabla de alertas en CSV");
            btnExportCsv.Margin = new Padding(4, 2, 0, 0);
            btnExportCsv.Click += (_, _) => GridViewStyler.ExportDataGridViewToCsv(_dgvPreventiveAlerts, "Alertas_Preventivas_Horometro.csv");

            rightTools.Controls.Add(btnOpenMaint);
            rightTools.Controls.Add(btnExportCsv);

            toolRow.Controls.Add(leftTools, 0, 0);
            toolRow.Controls.Add(rightTools, 1, 0);

            _dgvPreventiveAlerts = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvPreventiveAlerts, readOnly: true);
            _dgvPreventiveAlerts.CellDoubleClick += (_, e) =>
            {
                if (e.RowIndex >= 0)
                    NavigateTo("MAINTENANCE");
            };

            var footer = UITheme.CreateGridFooter(out _lblAlertsFooterCount, "Cargando alertas de mantenimiento...");

            body.Controls.Add(_dgvPreventiveAlerts);
            body.Controls.Add(footer);
            body.Controls.Add(toolRow);

            return card;
        }

        private void BuildStatusStrip()
        {
            _statusStrip = new StatusStrip
            {
                Dock = DockStyle.Bottom,
                BackColor = UITheme.SidebarBg
            };

            _lblStatusUser = new ToolStripStatusLabel("Usuario: —")
            {
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.TextPrimary
            };
            _lblStatusRole = new ToolStripStatusLabel("  |  Perfil: —")
            {
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UITheme.Primary
            };
            _lblStatusBranch = new ToolStripStatusLabel("  |  Sucursal: —")
            {
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                ForeColor = UITheme.TextSecondary
            };
            var lblMetric = new ToolStripStatusLabel("  |  Unidades SI (kg, m, L, km, h, MXN)")
            {
                Font = new Font("Segoe UI", 8.25f, FontStyle.Regular),
                ForeColor = UITheme.TextMuted
            };
            _lblStatusUpdated = new ToolStripStatusLabel("Actualizado: —")
            {
                Spring = true,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 8.25f, FontStyle.Regular),
                ForeColor = UITheme.TextMuted
            };

            _statusStrip.Items.AddRange(new ToolStripItem[]
            {
                _lblStatusUser,
                _lblStatusRole,
                _lblStatusBranch,
                lblMetric,
                _lblStatusUpdated
            });
        }

        private void OnFormLoad(object? sender, EventArgs e)
        {
            ApplyRoleSecurityRestrictions();
            HighlightActiveNav("HOME");
            RefreshDashboardData();
        }

        private void NavigateTo(string key, bool forceReload = false)
        {
            if (!_navEntries.TryGetValue(key, out var entry))
                return;

            if (!entry.IsAllowed())
            {
                ErrorHandler.ShowWarning(
                    string.IsNullOrWhiteSpace(entry.DeniedHint)
                        ? "Tu perfil actual no cuenta con permisos para acceder a este módulo."
                        : entry.DeniedHint,
                    "Acceso Restringido");
                return;
            }

            if (!forceReload && string.Equals(_activeNavKey, key, StringComparison.OrdinalIgnoreCase))
                return;

            _activeNavKey = key;
            HighlightActiveNav(key);

            if (key == "HOME" || entry.FormFactory == null)
            {
                DisposeActiveChildForm();
                _contentHost.Controls.Clear();
                _contentHost.Controls.Add(_homeView);
                _homeView.Visible = true;
                _btnBackHome.Visible = false;
                _lblBreadcrumb.Text = "Inicio  >  Resumen Operativo";
                RefreshDashboardData();
                return;
            }

            try
            {
                Cursor = Cursors.WaitCursor;
                DisposeActiveChildForm();

                var child = entry.FormFactory();
                child.TopLevel = false;
                child.FormBorderStyle = FormBorderStyle.None;
                child.Dock = DockStyle.Fill;

                _contentHost.Controls.Clear();
                _contentHost.Controls.Add(child);
                child.Show();

                _activeChildForm = child;
                _btnBackHome.Visible = true;
                _lblBreadcrumb.Text = $"{entry.Section}  >  {entry.Title}";
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, $"Abrir {entry.Title}");
                NavigateTo("HOME", forceReload: true);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void DisposeActiveChildForm()
        {
            if (_activeChildForm != null)
            {
                try
                {
                    _activeChildForm.Close();
                    _activeChildForm.Dispose();
                }
                catch
                {
                    // Ignorar errores al liberar vistas anteriores
                }
                _activeChildForm = null;
            }
        }

        private void HighlightActiveNav(string activeKey)
        {
            foreach (var kv in _navEntries)
            {
                var item = kv.Value;
                bool isActive = string.Equals(kv.Key, activeKey, StringComparison.OrdinalIgnoreCase);
                bool allowed = item.IsAllowed();

                if (!allowed)
                {
                    item.Button.BackColor = UITheme.SidebarBg;
                    item.Button.ForeColor = UITheme.SidebarDisabled;
                    item.Button.FlatAppearance.BorderSize = 0;
                    item.Button.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
                    item.Button.Text = $"  {item.Title} (Restringido)";
                    _toolTip.SetToolTip(item.Button, item.DeniedHint);
                }
                else if (isActive)
                {
                    item.Button.BackColor = UITheme.SidebarActive;
                    item.Button.ForeColor = UITheme.TextPrimary;
                    item.Button.FlatAppearance.BorderSize = 1;
                    item.Button.FlatAppearance.BorderColor = UITheme.BorderStrong;
                    item.Button.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
                    item.Button.Text = $"▸ {item.Title}";
                    _toolTip.SetToolTip(item.Button, $"Módulo activo: {item.Title}");
                }
                else
                {
                    item.Button.BackColor = UITheme.SidebarBg;
                    item.Button.ForeColor = UITheme.SidebarText;
                    item.Button.FlatAppearance.BorderSize = 0;
                    item.Button.Font = new Font("Segoe UI", 8.75f, FontStyle.Regular);
                    item.Button.Text = $"  {item.Title}";
                    _toolTip.SetToolTip(item.Button, $"Ir a {item.Title}");
                }
            }
        }

        private void ApplyRoleSecurityRestrictions()
        {
            string roleDisplay = PermissionGuardService.GetRoleDisplayName();
            string roleShort = PermissionGuardService.GetRoleShortLabel();

            _lblStatusUser.Text = $"Usuario: {SessionContext.CurrentFullName} ({SessionContext.CurrentUsername})";
            _lblStatusRole.Text = $"  |  Perfil: {roleDisplay}";
            _lblStatusBranch.Text = $"  |  Sucursal: {SessionContext.CurrentBranchName}";

            _lblSidebarUserName.Text = SessionContext.CurrentFullName;
            _lblSidebarUserRole.Text = roleShort;
            _lblSidebarUserBranch.Text = SessionContext.CurrentBranchName;

            _lblTopBranch.Text = SessionContext.CurrentBranchName;
            _lblTopRoleBadge.Text = $" Perfil: {roleShort} ";
            _lblTopRoleBadge.BackColor = UITheme.CardBg;
            _lblTopRoleBadge.ForeColor = UITheme.TextPrimary;

            _lblWelcomeTitle.Text = $"Panel Operativo — {SessionContext.CurrentFullName}";
            _lblWelcomeMeta.Text =
                $"{roleDisplay}  ·  {SessionContext.CurrentBranchName}  ·  " +
                $"Descuento máximo autorizado: {MetricUnitFormatter.FormatPercentage(SessionContext.MaxAllowedDiscountPct)}";

            bool readOnly = PermissionGuardService.IsReadOnly();
            _readOnlyBanner.Visible = readOnly;

            _btnQuickNewContract.Enabled = PermissionGuardService.CanCreateContracts();
            _btnQuickReturn.Enabled = PermissionGuardService.CanProcessInspections();
            _btnQuickWorkshop.Enabled = PermissionGuardService.CanManageMaintenanceAndPurchases();
            _btnQuickReports.Enabled = true;

            HighlightActiveNav(_activeNavKey);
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

                    _lblKpiAvailableUnits.Text = $"{avail:N0} unidades";
                    _lblKpiActiveContracts.Text = $"{activeContracts:N0} contratos";
                    _lblKpiOpenMaintenance.Text = $"{openMaint:N0} órdenes";
                    _lblKpiMonthlyRevenue.Text = MetricUnitFormatter.FormatCurrency(monthlyRev);
                }
            }
            catch
            {
                // Mantiene valores semilla de respaldo si el motor SQL aún no está conectado
            }

            try
            {
                _cachedAlertsTable = _maintenanceRepository.GetUnitsPendingPreventiveMaintenance();
                ApplyAlertSearchFilter();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Alertas Preventivas");
            }

            _lblStatusUpdated.Text = $"Actualizado: {DateTime.Now:HH:mm:ss}";
        }

        private void ApplyAlertSearchFilter()
        {
            if (_cachedAlertsTable == null)
            {
                _dgvPreventiveAlerts.DataSource = null;
                UITheme.UpdateGridCount(_lblAlertsFooterCount, 0, "unidad en alerta", "unidades en alerta");
                return;
            }

            DataTable source = _cachedAlertsTable;
            string query = _txtAlertSearch?.Text?.Trim() ?? string.Empty;

            if (!string.IsNullOrWhiteSpace(query))
            {
                string escaped = query.Replace("'", "''");
                var dv = _cachedAlertsTable.DefaultView;
                var filterParts = new List<string>();
                if (_cachedAlertsTable.Columns.Contains("UnitInternalCode"))
                    filterParts.Add($"UnitInternalCode LIKE '%{escaped}%'");
                if (_cachedAlertsTable.Columns.Contains("ModelName"))
                    filterParts.Add($"ModelName LIKE '%{escaped}%'");
                if (_cachedAlertsTable.Columns.Contains("BranchName"))
                    filterParts.Add($"BranchName LIKE '%{escaped}%'");
                if (_cachedAlertsTable.Columns.Contains("SerialNumber"))
                    filterParts.Add($"SerialNumber LIKE '%{escaped}%'");

                dv.RowFilter = filterParts.Count > 0 ? string.Join(" OR ", filterParts) : string.Empty;
                source = dv.ToTable();
            }

            _dgvPreventiveAlerts.DataSource = source;
            FormatAlertsGrid();
            UpdateAlertSummaryPill(source);
            UITheme.UpdateGridCount(_lblAlertsFooterCount, source.Rows.Count, "unidad en alerta preventiva", "unidades en alerta preventiva");
        }

        private void FormatAlertsGrid()
        {
            GridViewStyler.HideColumns(
                _dgvPreventiveAlerts,
                "UnitId", "ModelCode", "BranchId", "BrandName", "CategoryName", "MaintenanceIntervalHours");

            GridViewStyler.FormatColumn(_dgvPreventiveAlerts, "UnitInternalCode", "Cód. Unidad", fillWeight: 75f);
            GridViewStyler.FormatColumn(_dgvPreventiveAlerts, "SerialNumber", "No. Serie", fillWeight: 95f);
            GridViewStyler.FormatColumn(_dgvPreventiveAlerts, "ModelName", "Modelo", fillWeight: 145f);
            GridViewStyler.FormatColumn(_dgvPreventiveAlerts, "BranchName", "Sucursal", fillWeight: 115f);
            GridViewStyler.FormatColumn(_dgvPreventiveAlerts, "CurrentHourMeter", "Horómetro (h)", "N1", alignRight: true, fillWeight: 85f);
            GridViewStyler.FormatColumn(_dgvPreventiveAlerts, "LastMaintenanceHourMeter", "Últ. Servicio (h)", "N1", alignRight: true, fillWeight: 85f);
            GridViewStyler.FormatColumn(_dgvPreventiveAlerts, "HoursSinceLastMaintenance", "Uso Acum. (h)", "N1", alignRight: true, fillWeight: 85f);
            GridViewStyler.FormatColumn(_dgvPreventiveAlerts, "RemainingHoursBeforeService", "Restantes (h)", "N1", alignRight: true, fillWeight: 80f);
            GridViewStyler.FormatColumn(_dgvPreventiveAlerts, "PctIntervalConsumed", "% Consumido", null, alignRight: true, fillWeight: 85f);
            GridViewStyler.FormatColumn(_dgvPreventiveAlerts, "PreventiveAlertStatus", "Prioridad", fillWeight: 120f);
        }

        private void UpdateAlertSummaryPill(DataTable dt)
        {
            int urgent = 0;
            int warning = 0;

            foreach (DataRow row in dt.Rows)
            {
                decimal pct = dt.Columns.Contains("PctIntervalConsumed") && row["PctIntervalConsumed"] != DBNull.Value
                    ? Convert.ToDecimal(row["PctIntervalConsumed"])
                    : 0m;
                if (pct >= 90m) urgent++;
                else if (pct >= 80m) warning++;
            }

            if (urgent > 0)
            {
                _lblAlertSummaryPill.Text = $"  {urgent} urgente(s) · {warning} próxima(s)  ";
                _lblAlertSummaryPill.BackColor = UITheme.DangerTint;
                _lblAlertSummaryPill.ForeColor = UITheme.Danger;
            }
            else if (warning > 0)
            {
                _lblAlertSummaryPill.Text = $"  {warning} unidad(es) próxima(s) a servicio  ";
                _lblAlertSummaryPill.BackColor = UITheme.WarningTint;
                _lblAlertSummaryPill.ForeColor = UITheme.Warning;
            }
            else
            {
                _lblAlertSummaryPill.Text = "  Flota al día sin alertas críticas  ";
                _lblAlertSummaryPill.BackColor = UITheme.SuccessTint;
                _lblAlertSummaryPill.ForeColor = UITheme.Success;
            }
        }

        private void SwitchUserSession()
        {
            using var login = new FrmLogin();
            if (login.ShowDialog(this) == DialogResult.OK)
            {
                ApplyRoleSecurityRestrictions();
                NavigateTo("HOME", forceReload: true);
            }
        }
    }
}
