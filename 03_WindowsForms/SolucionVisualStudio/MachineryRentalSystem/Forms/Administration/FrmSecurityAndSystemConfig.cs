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
    /// Formulario de configuración de parámetros métricos del sistema (dbo.SystemConfigurations)
    /// y visualización de la matriz de roles y permisos SQL Server (dbo.UserRoles).
    /// </summary>
    public sealed class FrmSecurityAndSystemConfig : Form
    {
        private readonly AdminAuditRepository _adminRepo;

        // Pestaña 1: Parámetros del Sistema
        private DataGridView _dgvConfigs = null!;
        private TextBox _txtConfigKey = null!;
        private TextBox _txtConfigValue = null!;
        private TextBox _txtMetricUnit = null!;
        private TextBox _txtDescription = null!;
        private Button _btnSaveConfig = null!;
        private Button _btnRefreshConfigs = null!;

        // Pestaña 2: Matriz de Roles
        private DataGridView _dgvUserRoles = null!;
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
            Text = "Administración de Parámetros Métricos y Matriz de Roles SQL — MachineryRentalDB";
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
                Text = "Configuración Global del Sistema y Matriz de Roles SQL Server",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 8)
            };

            var lblSubtitle = new Label
            {
                Text = "Administración de constantes de negocio, porcentajes de IVA, recargos y asignación de privilegios de usuario",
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

            // Pestaña 1: Parámetros
            var tabConfigs = new TabPage("Parámetros de Configuración del Sistema (dbo.SystemConfigurations)")
            {
                BackColor = GridViewStyler.CorporateSurfaceLight,
                Padding = new Padding(10)
            };
            BuildConfigTab(tabConfigs);

            // Pestaña 2: Matriz de Roles
            var tabRoles = new TabPage("Matriz de Roles SQL Server y Asignaciones (dbo.UserRoles)")
            {
                BackColor = GridViewStyler.CorporateSurfaceLight,
                Padding = new Padding(10)
            };
            BuildRolesTab(tabRoles);

            tabControl.TabPages.Add(tabConfigs);
            tabControl.TabPages.Add(tabRoles);

            var mainContainer = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12) };
            mainContainer.Controls.Add(tabControl);

            Controls.Add(mainContainer);
            Controls.Add(headerPanel);
        }

        private void BuildConfigTab(TabPage page)
        {
            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 650,
                FixedPanel = FixedPanel.Panel2
            };

            // Panel Izquierdo: Grilla de Parámetros
            var leftPanel = new Panel { Dock = DockStyle.Fill };
            _dgvConfigs = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvConfigs, readOnly: true);
            _dgvConfigs.SelectionChanged += DgvConfigs_SelectionChanged;

            var topBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 40,
                FlowDirection = FlowDirection.LeftToRight
            };

            _btnRefreshConfigs = GridViewStyler.CreateActionButton("Refrescar Parámetros", GridViewStyler.CorporatePrimaryBlue, 180, 28);
            _btnRefreshConfigs.Click += (s, e) => LoadConfigurations();
            topBar.Controls.Add(_btnRefreshConfigs);

            leftPanel.Controls.Add(_dgvConfigs);
            leftPanel.Controls.Add(topBar);
            split.Panel1.Controls.Add(leftPanel);

            // Panel Derecho: Editor del Parámetro Seleccionado
            var rightPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 0, 0, 0) };

            var grp = new GroupBox
            {
                Text = "Edición de Parámetro del Sistema",
                Dock = DockStyle.Top,
                Height = 330,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                Padding = new Padding(10)
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 5,
                Padding = new Padding(4)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65f));

            var lblKey = new Label { Text = "Clave (Key):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 9f) };
            _txtConfigKey = new TextBox { ReadOnly = true, BackColor = Color.FromArgb(235, 238, 242), Dock = DockStyle.Fill };

            var lblVal = new Label { Text = "Valor Actual *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 9f) };
            _txtConfigValue = new TextBox { MaxLength = 150, Dock = DockStyle.Fill };

            var lblUnit = new Label { Text = "Unidad Métrica:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 9f) };
            _txtMetricUnit = new TextBox { ReadOnly = true, BackColor = Color.FromArgb(235, 238, 242), Dock = DockStyle.Fill };

            var lblDesc = new Label { Text = "Descripción:", AutoSize = true, Anchor = AnchorStyles.Top, Font = new Font("Segoe UI", 9f) };
            _txtDescription = new TextBox { ReadOnly = true, Multiline = true, Height = 65, BackColor = Color.FromArgb(235, 238, 242), Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical };

            _btnSaveConfig = GridViewStyler.CreateActionButton("Guardar Parámetro", GridViewStyler.CorporateSuccessGreen, 200, 32);
            _btnSaveConfig.Click += BtnSaveConfig_Click;

            layout.Controls.Add(lblKey, 0, 0);
            layout.Controls.Add(_txtConfigKey, 1, 0);
            layout.Controls.Add(lblVal, 0, 1);
            layout.Controls.Add(_txtConfigValue, 1, 1);
            layout.Controls.Add(lblUnit, 0, 2);
            layout.Controls.Add(_txtMetricUnit, 1, 2);
            layout.Controls.Add(lblDesc, 0, 3);
            layout.Controls.Add(_txtDescription, 1, 3);
            layout.Controls.Add(_btnSaveConfig, 1, 4);

            grp.Controls.Add(layout);
            rightPanel.Controls.Add(grp);
            split.Panel2.Controls.Add(rightPanel);

            page.Controls.Add(split);
        }

        private void BuildRolesTab(TabPage page)
        {
            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterDistance = 350,
                FixedPanel = FixedPanel.Panel2
            };

            // Grilla de asignación de roles por usuario
            var topPanel = new Panel { Dock = DockStyle.Fill };

            var topBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 40,
                FlowDirection = FlowDirection.LeftToRight
            };

            _btnRefreshRoles = GridViewStyler.CreateActionButton("Refrescar Asignaciones", GridViewStyler.CorporatePrimaryBlue, 190, 28);
            _btnRefreshRoles.Click += (s, e) => LoadRoleMatrix();
            topBar.Controls.Add(_btnRefreshRoles);

            _dgvUserRoles = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvUserRoles, readOnly: true);

            topPanel.Controls.Add(_dgvUserRoles);
            topPanel.Controls.Add(topBar);
            split.Panel1.Controls.Add(topPanel);

            // Panel Informativo de la Matriz de Seguridad SQL Server (Sección 0.4 y 3.3B)
            var infoBox = new GroupBox
            {
                Text = "Resumen de Matriz de Permisos por Rol SQL Server (Sección 3.3B)",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                Padding = new Padding(12)
            };

            var txtRoleInfo = new TextBox
            {
                Multiline = true,
                ReadOnly = true,
                Dock = DockStyle.Fill,
                ScrollBars = ScrollBars.Vertical,
                BackColor = Color.White,
                Font = new Font("Consolas", 9f),
                Text =
@"MATRIZ DE PERMISOS DETERMINISTA (MachineryRentalDB):
---------------------------------------------------------------------------------------------------------
1. Role_Admin (Administrador General):
   - SELECT, INSERT, UPDATE, DELETE sobre Catálogos y Entidades Maestras.
   - EXECUTE en todos los Stored Procedures y Functions.
   - DENY UPDATE, DELETE sobre dbo.AuditLogs (Bitácora inmutable inviolable).

2. Role_Supervisor (Supervisor de Sucursal):
   - SELECT, INSERT, UPDATE sobre Catálogos y Entidades Maestras.
   - DENY DELETE sobre Catálogos y Tablas de Procesos.
   - EXECUTE sobre todos los SPs excepto mantenimiento de configuraciones.
   - Puede autorizar ajustes de tarifa (±25%) y bajas técnicas de maquinaria.

3. Role_Operator (Operador de Mostrador y Patio):
   - SELECT sobre Catálogos e Inventario de Maquinaria.
   - SELECT, INSERT, UPDATE sobre Clientes.
   - EXECUTE sobre SPs operativos: usp_RentalContractCreate, usp_RentalContractAddUnitDetail,
     usp_ReturnInspectionProcess, usp_CustomerUpsert, usp_MachineryUnitsSearch, usp_RentalContractCancel.
   - DENY EXECUTE sobre usp_MachineryRateOrDecommissionAdjust.
   - DENY SELECT sobre dbo.AuditLogs y salarios/hashes de empleados.

4. Role_ReadOnly (Auditor de Sólo Lectura):
   - SELECT sobre Vistas analíticas y de reporte.
   - EXECUTE sobre SPs de reportes (usp_ReportRevenueByPeriodAndBranch, usp_ReportMaintenanceAlertsAndBacklog).
   - DENY INSERT, UPDATE, DELETE en todo el esquema.
   - DENY SELECT sobre dbo.Employees (PasswordHash, MonthlySalary)."
            };

            infoBox.Controls.Add(txtRoleInfo);
            split.Panel2.Controls.Add(infoBox);

            page.Controls.Add(split);
        }

        private void ApplyPermissions()
        {
            _btnSaveConfig.Enabled = PermissionGuardService.CanManageSystemConfig();
        }

        private void LoadConfigurations()
        {
            try
            {
                var dt = _adminRepo.GetSystemConfigurations();
                _dgvConfigs.DataSource = dt;

                if (_dgvConfigs.Columns.Contains("ConfigId")) _dgvConfigs.Columns["ConfigId"].HeaderText = "ID";
                if (_dgvConfigs.Columns.Contains("ConfigKey")) _dgvConfigs.Columns["ConfigKey"].HeaderText = "Clave Parámetro";
                if (_dgvConfigs.Columns.Contains("ConfigValue")) _dgvConfigs.Columns["ConfigValue"].HeaderText = "Valor Actual";
                if (_dgvConfigs.Columns.Contains("DataType")) _dgvConfigs.Columns["DataType"].HeaderText = "Tipo de Dato";
                if (_dgvConfigs.Columns.Contains("MetricUnit")) _dgvConfigs.Columns["MetricUnit"].HeaderText = "Unidad Métrica";
                if (_dgvConfigs.Columns.Contains("Description")) _dgvConfigs.Columns["Description"].HeaderText = "Descripción";
                if (_dgvConfigs.Columns.Contains("UpdatedByEmployeeFullName")) _dgvConfigs.Columns["UpdatedByEmployeeFullName"].HeaderText = "Última Modificación Por";
                if (_dgvConfigs.Columns.Contains("UpdatedAt")) _dgvConfigs.Columns["UpdatedAt"].HeaderText = "Fecha Modificación";

                if (dt.Rows.Count > 0)
                {
                    _dgvConfigs.Rows[0].Selected = true;
                    DgvConfigs_SelectionChanged(null, EventArgs.Empty);
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Parámetros de Configuración");
            }
        }

        private void DgvConfigs_SelectionChanged(object? sender, EventArgs e)
        {
            if (_dgvConfigs.CurrentRow == null || _dgvConfigs.CurrentRow.DataBoundItem == null)
                return;

            if (_dgvConfigs.CurrentRow.DataBoundItem is DataRowView rowView)
            {
                var row = rowView.Row;
                _txtConfigKey.Text = row["ConfigKey"].ToString();
                _txtConfigValue.Text = row["ConfigValue"].ToString();
                _txtMetricUnit.Text = row["MetricUnit"] != DBNull.Value ? row["MetricUnit"].ToString() : "(N/A)";
                _txtDescription.Text = row["Description"].ToString();
            }
        }

        private void BtnSaveConfig_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!PermissionGuardService.CanManageSystemConfig())
                {
                    ErrorHandler.ShowWarning("Sólo los administradores generales tienen privilegios para modificar los parámetros globales del sistema.", "Acceso Restringido");
                    return;
                }

                if (string.IsNullOrWhiteSpace(_txtConfigKey.Text))
                {
                    ErrorHandler.ShowWarning("Seleccione un parámetro existente para modificar.", "Validación de Parámetro");
                    return;
                }

                if (string.IsNullOrWhiteSpace(_txtConfigValue.Text))
                {
                    ErrorHandler.ShowWarning("El valor del parámetro no puede estar vacío.", "Validación de Parámetro");
                    return;
                }

                int employeeId = SessionContext.CurrentEmployeeId > 0 ? SessionContext.CurrentEmployeeId : 1;
                int affected = _adminRepo.UpdateSystemConfiguration(_txtConfigKey.Text.Trim(), _txtConfigValue.Text.Trim(), employeeId);

                if (affected > 0)
                {
                    ErrorHandler.ShowInfo($"El parámetro '{_txtConfigKey.Text}' fue actualizado correctamente a '{_txtConfigValue.Text}'.", "Parámetro Guardado");
                    LoadConfigurations();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Actualización de Parámetro del Sistema");
            }
        }

        private void LoadRoleMatrix()
        {
            try
            {
                var dt = _adminRepo.GetDatabaseRoleMatrix();
                _dgvUserRoles.DataSource = dt;

                if (_dgvUserRoles.Columns.Contains("UserRoleId")) _dgvUserRoles.Columns["UserRoleId"].HeaderText = "ID Asignación";
                if (_dgvUserRoles.Columns.Contains("EmployeeNumber")) _dgvUserRoles.Columns["EmployeeNumber"].HeaderText = "No. Empleado";
                if (_dgvUserRoles.Columns.Contains("EmployeeFullName")) _dgvUserRoles.Columns["EmployeeFullName"].HeaderText = "Nombre de Colaborador";
                if (_dgvUserRoles.Columns.Contains("LoginUsername")) _dgvUserRoles.Columns["LoginUsername"].HeaderText = "Usuario Login";
                if (_dgvUserRoles.Columns.Contains("BranchName")) _dgvUserRoles.Columns["BranchName"].HeaderText = "Sucursal Asignada";
                if (_dgvUserRoles.Columns.Contains("RoleName")) _dgvUserRoles.Columns["RoleName"].HeaderText = "Rol SQL Asignado";
                if (_dgvUserRoles.Columns.Contains("CanApproveDiscounts")) _dgvUserRoles.Columns["CanApproveDiscounts"].HeaderText = "Aprueba Descuentos";
                if (_dgvUserRoles.Columns.Contains("MaxAllowedDiscountPct")) _dgvUserRoles.Columns["MaxAllowedDiscountPct"].HeaderText = "Tope Descuento (%)";
                if (_dgvUserRoles.Columns.Contains("GrantedByFullName")) _dgvUserRoles.Columns["GrantedByFullName"].HeaderText = "Asignado Por";
                if (_dgvUserRoles.Columns.Contains("AssignedAt")) _dgvUserRoles.Columns["AssignedAt"].HeaderText = "Fecha Asignación";
                if (_dgvUserRoles.Columns.Contains("IsActive")) _dgvUserRoles.Columns["IsActive"].HeaderText = "Activo";
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Matriz de Asignación de Roles");
            }
        }
    }
}
