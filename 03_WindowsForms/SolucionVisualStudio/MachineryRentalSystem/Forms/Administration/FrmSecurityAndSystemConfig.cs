using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MachineryRentalSystem.Data.Repositories;
using MachineryRentalSystem.Services;
using MachineryRentalSystem.Utils.Helpers;

namespace MachineryRentalSystem.Forms.Administration
{
    /// <summary>
    /// Configuración global de parámetros operativos (IVA, tarifa de flete por km, precio diésel, mora)
    /// y matriz clara de perfiles y permisos del sistema.
    /// </summary>
    public sealed class FrmSecurityAndSystemConfig : Form
    {
        private readonly AdminAuditRepository _adminRepo;

        private DataGridView _dgvConfigs = null!;
        private Label _lblConfigsCount = null!;
        private TextBox _txtConfigKey = null!;
        private TextBox _txtConfigValue = null!;
        private TextBox _txtMetricUnit = null!;
        private TextBox _txtDescription = null!;
        private Button _btnSaveConfig = null!;
        private Button _btnRefreshConfigs = null!;

        private DataGridView _dgvUserRoles = null!;
        private Label _lblRolesCount = null!;
        private Button _btnRefreshRoles = null!;

        public FrmSecurityAndSystemConfig(AdminAuditRepository? adminRepo = null)
        {
            _adminRepo = adminRepo ?? new AdminAuditRepository();
            InitializeComponent();
            ApplyPermissions();
            LoadConfigurations();
            LoadRoleMatrix();
        }

        private void InitializeComponent()
        {
            UITheme.ConfigureModuleForm(
                this,
                "Configuración del Sistema y Permisos",
                new Size(1240, 760),
                new Size(980, 620));

            var headerPanel = UITheme.CreateModuleHeader(
                "Configuración Global y Matriz de Permisos",
                "Administra parámetros de cálculo (IVA, flete por km, combustible, mora) y consulta los alcances de cada perfil.",
                badgeText: "Administración");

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

            var tabConfigs = new TabPage("Parámetros Operativos") { BackColor = UITheme.CanvasBg, Padding = new Padding(8) };
            BuildConfigTab(tabConfigs);

            var tabRoles = new TabPage("Perfiles y Matriz de Permisos") { BackColor = UITheme.CanvasBg, Padding = new Padding(8) };
            BuildRolesTab(tabRoles);

            tabControl.TabPages.Add(tabConfigs);
            tabControl.TabPages.Add(tabRoles);

            bodyWrap.Controls.Add(tabControl);

            Controls.Add(bodyWrap);
            if (readOnlyBanner != null) Controls.Add(readOnlyBanner);
            Controls.Add(headerPanel);
        }

        private void BuildConfigTab(TabPage page)
        {
            var split = UITheme.CreateSplitContainer(
                Orientation.Vertical,
                initialDistance: 740,
                fixedPanel: FixedPanel.Panel2,
                fixedPanel2Size: 420);

            var listCard = UITheme.CreateCard("Parámetros Configurados", out var leftBody, bodyPadding: new Padding(12, 8, 12, 0));

            var topBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 40,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(0, 2, 0, 4)
            };

            _btnRefreshConfigs = UITheme.CreatePrimaryButton("Actualizar Lista", 132, 30);
            _btnRefreshConfigs.Margin = new Padding(0);
            _btnRefreshConfigs.Click += (_, _) => LoadConfigurations();
            topBar.Controls.Add(_btnRefreshConfigs);

            _dgvConfigs = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvConfigs, readOnly: true);
            _dgvConfigs.SelectionChanged += DgvConfigs_SelectionChanged;

            var footer = UITheme.CreateGridFooter(out _lblConfigsCount);

            leftBody.Controls.Add(_dgvConfigs);
            leftBody.Controls.Add(footer);
            leftBody.Controls.Add(topBar);
            split.Panel1.Controls.Add(listCard);

            // Editor derecho
            var editorCard = UITheme.CreateCard(
                "Editar Parámetro Seleccionado",
                out var rightBody,
                subtitle: "Sólo los Administradores Generales pueden modificar parámetros globales.",
                accentColor: UITheme.Primary,
                bodyPadding: new Padding(14, 12, 14, 14));

            var rightScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = UITheme.CardBg };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 250,
                ColumnCount = 2,
                RowCount = 4,
                Padding = new Padding(0, 4, 0, 8)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 126f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 96f));

            _txtConfigKey = new TextBox { ReadOnly = true, BackColor = UITheme.ReadOnlyBg, Dock = DockStyle.Fill };
            _txtConfigValue = new TextBox { MaxLength = 150, Dock = DockStyle.Fill, Font = UITheme.FontBodyBold };
            _txtMetricUnit = new TextBox { ReadOnly = true, BackColor = UITheme.ReadOnlyBg, Dock = DockStyle.Fill };
            _txtDescription = new TextBox
            {
                ReadOnly = true,
                Multiline = true,
                BackColor = UITheme.SubtleBg,
                Dock = DockStyle.Fill,
                ScrollBars = ScrollBars.Vertical
            };

            layout.Controls.Add(UITheme.CreateFieldLabel("Clave:"), 0, 0);
            layout.Controls.Add(_txtConfigKey, 1, 0);
            layout.Controls.Add(UITheme.CreateFieldLabel("Valor actual", required: true), 0, 1);
            layout.Controls.Add(_txtConfigValue, 1, 1);
            layout.Controls.Add(UITheme.CreateFieldLabel("Unidad métrica:"), 0, 2);
            layout.Controls.Add(_txtMetricUnit, 1, 2);
            layout.Controls.Add(UITheme.CreateFieldLabel("Descripción:"), 0, 3);
            layout.Controls.Add(_txtDescription, 1, 3);

            _btnSaveConfig = UITheme.CreateSuccessButton("Guardar Parámetro", 200, 38);
            _btnSaveConfig.Click += BtnSaveConfig_Click;

            var actions = UITheme.CreateActionGrid(1, _btnSaveConfig);

            rightScroll.Controls.Add(actions);
            rightScroll.Controls.Add(layout);

            if (!PermissionGuardService.CanManageSystemConfig())
            {
                var adminOnlyBanner = UITheme.CreateBanner(
                    "Modo consulta: para modificar parámetros globales inicia sesión como Administrador General.",
                    BannerKind.Warning,
                    out _,
                    height: 44);
                rightScroll.Controls.Add(adminOnlyBanner);
            }

            rightBody.Controls.Add(rightScroll);
            split.Panel2.Controls.Add(editorCard);
            page.Controls.Add(split);
        }

        private void BuildRolesTab(TabPage page)
        {
            var split = UITheme.CreateSplitContainer(
                Orientation.Horizontal,
                initialDistance: 360,
                fixedPanel: FixedPanel.Panel2,
                fixedPanel2Size: 225);

            var topCard = UITheme.CreateCard("Asignaciones Activas de Perfiles por Sucursal", out var topBody, bodyPadding: new Padding(12, 8, 12, 0));

            var topBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 40,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(0, 2, 0, 4)
            };

            _btnRefreshRoles = UITheme.CreatePrimaryButton("Actualizar Asignaciones", 168, 30);
            _btnRefreshRoles.Margin = new Padding(0);
            _btnRefreshRoles.Click += (_, _) => LoadRoleMatrix();
            topBar.Controls.Add(_btnRefreshRoles);

            _dgvUserRoles = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvUserRoles, readOnly: true);

            var footer = UITheme.CreateGridFooter(out _lblRolesCount);

            topBody.Controls.Add(_dgvUserRoles);
            topBody.Controls.Add(footer);
            topBody.Controls.Add(topBar);
            split.Panel1.Controls.Add(topCard);

            // 4 tarjetas legibles de permisos por rol (reemplaza texto crudo monospace)
            var guideCard = UITheme.CreateCard(
                "Guía Rápida de Alcances por Perfil",
                out var guideBody,
                subtitle: "Resumen de lo que cada rol puede hacer dentro del panel operativo.",
                bodyPadding: new Padding(10, 10, 10, 10));

            var roleCardsGrid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            for (int i = 0; i < 4; i++)
                roleCardsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));

            roleCardsGrid.Controls.Add(
                BuildRoleSummaryCard(
                    "Administrador General",
                    "Control Total",
                    UITheme.AccentIndigo,
                    "• Gestiona catálogos, flota y personal.\n• Configura parámetros globales y roles.\n• Autoriza bajas técnicas y ajustes ±25%.\n• Bitácora de auditoría protegida (inmutable)."), 0, 0);

            roleCardsGrid.Controls.Add(
                BuildRoleSummaryCard(
                    "Supervisor de Sucursal",
                    "Supervisión Operativa",
                    UITheme.Primary,
                    "• Emite y cancela contratos de renta.\n• Autoriza ajustes de tarifa (±25%) y bajas.\n• Supervisa taller, compras y reportes.\n• Sin eliminación física de catálogos."), 1, 0);

            roleCardsGrid.Controls.Add(
                BuildRoleSummaryCard(
                    "Operador de Mostrador",
                    "Operación Diaria",
                    UITheme.Success,
                    "• Crea contratos de renta y registra clientes.\n• Realiza inspecciones de devolución.\n• Registra órdenes de taller y compras.\n• Sin acceso a auditoría ni salarios."), 2, 0);

            roleCardsGrid.Controls.Add(
                BuildRoleSummaryCard(
                    "Auditor Interno",
                    "Sólo Lectura",
                    UITheme.TextMuted,
                    "• Consulta los 5 reportes ejecutivos.\n• Revisa bitácora de auditoría e historial.\n• Exporta tablas y reportes a CSV.\n• Sin permisos de creación o edición."), 3, 0);

            guideBody.Controls.Add(roleCardsGrid);
            split.Panel2.Controls.Add(guideCard);
            page.Controls.Add(split);
        }

        private static Panel BuildRoleSummaryCard(string roleTitle, string tag, Color accentColor, string bullets)
        {
            _ = accentColor;

            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Margin = new Padding(4, 2, 4, 2),
                Padding = new Padding(1)
            };
            card.Paint += (_, e) =>
            {
                using var pen = new Pen(UITheme.BorderSubtle, 1f);
                e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            };

            var headerStrip = new Panel
            {
                Dock = DockStyle.Top,
                Height = 40,
                BackColor = UITheme.SubtleBg,
                Padding = new Padding(10, 5, 10, 4)
            };
            headerStrip.Paint += (_, e) =>
            {
                using var pen = new Pen(UITheme.BorderSubtle, 1f);
                e.Graphics.DrawLine(pen, 0, headerStrip.Height - 1, headerStrip.Width, headerStrip.Height - 1);
            };

            var lblTitle = new Label
            {
                Text = roleTitle,
                Dock = DockStyle.Top,
                Height = 17,
                Font = UITheme.FontCardTitle,
                ForeColor = UITheme.TextPrimary
            };

            var lblTag = new Label
            {
                Text = tag,
                Dock = DockStyle.Top,
                Height = 14,
                Font = new Font("Segoe UI", 7.75f, FontStyle.Regular),
                ForeColor = UITheme.TextSecondary
            };

            headerStrip.Controls.Add(lblTag);
            headerStrip.Controls.Add(lblTitle);

            var content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 6, 10, 6), BackColor = Color.White };

            var lblBody = new Label
            {
                Text = bullets,
                Dock = DockStyle.Fill,
                Font = UITheme.FontSmall,
                ForeColor = UITheme.TextSecondary
            };

            content.Controls.Add(lblBody);
            card.Controls.Add(content);
            card.Controls.Add(headerStrip);
            return card;
        }

        private void ApplyPermissions()
        {
            bool canManage = PermissionGuardService.CanManageSystemConfig();
            _btnSaveConfig.Enabled = canManage;
            _txtConfigValue.ReadOnly = !canManage;
            if (!canManage) _txtConfigValue.BackColor = UITheme.ReadOnlyBg;
        }

        private void LoadConfigurations()
        {
            try
            {
                var dt = _adminRepo.GetSystemConfigurations();
                _dgvConfigs.DataSource = dt;

                GridViewStyler.HideColumns(_dgvConfigs, "UpdatedByEmployeeId");
                GridViewStyler.FormatColumn(_dgvConfigs, "ConfigId", "ID", fillWeight: 36f);
                GridViewStyler.FormatColumn(_dgvConfigs, "ConfigKey", "Parámetro", fillWeight: 135f);
                GridViewStyler.FormatColumn(_dgvConfigs, "ConfigValue", "Valor", fillWeight: 85f);
                GridViewStyler.FormatColumn(_dgvConfigs, "DataType", "Tipo", fillWeight: 68f);
                GridViewStyler.FormatColumn(_dgvConfigs, "MetricUnit", "Unidad", fillWeight: 68f);
                GridViewStyler.FormatColumn(_dgvConfigs, "Description", "Descripción", fillWeight: 185f);
                GridViewStyler.FormatColumn(_dgvConfigs, "UpdatedByEmployeeFullName", "Actualizado Por", fillWeight: 115f);
                GridViewStyler.FormatColumn(_dgvConfigs, "UpdatedAt", "Fecha", fillWeight: 88f);

                UITheme.UpdateGridCount(_lblConfigsCount, dt.Rows.Count, "parámetro", "parámetros");

                if (dt.Rows.Count > 0)
                {
                    _dgvConfigs.Rows[0].Selected = true;
                    DgvConfigs_SelectionChanged(null, EventArgs.Empty);
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Parámetros del Sistema");
            }
        }

        private void DgvConfigs_SelectionChanged(object? sender, EventArgs e)
        {
            if (_dgvConfigs.CurrentRow?.DataBoundItem is DataRowView rowView)
            {
                var row = rowView.Row;
                _txtConfigKey.Text = row["ConfigKey"].ToString();
                _txtConfigValue.Text = row["ConfigValue"].ToString();
                _txtMetricUnit.Text = row["MetricUnit"] != DBNull.Value ? row["MetricUnit"].ToString() : "N/A";
                _txtDescription.Text = row["Description"].ToString();
            }
        }

        private void BtnSaveConfig_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!PermissionGuardService.CanManageSystemConfig())
                {
                    ErrorHandler.ShowWarning("Sólo los Administradores Generales pueden modificar parámetros globales.", "Permiso Restringido");
                    return;
                }

                if (string.IsNullOrWhiteSpace(_txtConfigKey.Text))
                {
                    ErrorHandler.ShowWarning("Selecciona un parámetro de la lista.");
                    return;
                }

                if (string.IsNullOrWhiteSpace(_txtConfigValue.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa un valor válido para el parámetro.");
                    _txtConfigValue.Focus();
                    return;
                }

                int employeeId = SessionContext.CurrentEmployeeId > 0 ? SessionContext.CurrentEmployeeId : 1;
                int affected = _adminRepo.UpdateSystemConfiguration(_txtConfigKey.Text.Trim(), _txtConfigValue.Text.Trim(), employeeId);

                if (affected > 0)
                {
                    ErrorHandler.ShowInfo($"Parámetro '{_txtConfigKey.Text}' actualizado a '{_txtConfigValue.Text}'.", "Parámetro Guardado");
                    LoadConfigurations();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Guardar Parámetro");
            }
        }

        private void LoadRoleMatrix()
        {
            try
            {
                var dt = _adminRepo.GetDatabaseRoleMatrix();
                _dgvUserRoles.DataSource = dt;

                GridViewStyler.HideColumns(_dgvUserRoles, "EmployeeId", "BranchId", "BranchCode", "GrantedByEmployeeId");
                GridViewStyler.FormatColumn(_dgvUserRoles, "UserRoleId", "ID", fillWeight: 38f);
                GridViewStyler.FormatColumn(_dgvUserRoles, "EmployeeNumber", "No. Emp", fillWeight: 72f);
                GridViewStyler.FormatColumn(_dgvUserRoles, "EmployeeFullName", "Colaborador", fillWeight: 140f);
                GridViewStyler.FormatColumn(_dgvUserRoles, "LoginUsername", "Usuario", fillWeight: 95f);
                GridViewStyler.FormatColumn(_dgvUserRoles, "BranchName", "Sucursal", fillWeight: 120f);
                GridViewStyler.FormatColumn(_dgvUserRoles, "RoleName", "Perfil", fillWeight: 95f);
                GridViewStyler.FormatColumn(_dgvUserRoles, "CanApproveDiscounts", "Aprueba Desc.", fillWeight: 78f);
                GridViewStyler.FormatColumn(_dgvUserRoles, "MaxAllowedDiscountPct", "Máx. Desc. %", "N1", alignRight: true, fillWeight: 78f);
                GridViewStyler.FormatColumn(_dgvUserRoles, "GrantedByFullName", "Autorizado Por", fillWeight: 115f);
                GridViewStyler.FormatColumn(_dgvUserRoles, "AssignedAt", "Fecha", fillWeight: 85f);
                GridViewStyler.FormatColumn(_dgvUserRoles, "IsActive", "Activo", fillWeight: 52f);

                UITheme.UpdateGridCount(_lblRolesCount, dt.Rows.Count, "asignación", "asignaciones");
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Matriz de Roles");
            }
        }
    }
}
