using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MachineryRentalSystem.Data.Repositories;
using MachineryRentalSystem.Models;
using MachineryRentalSystem.Services;
using MachineryRentalSystem.Utils.Helpers;

namespace MachineryRentalSystem.Forms.MasterEntities
{
    /// <summary>
    /// Directorio de personal, jerarquías de supervisión y asignación de permisos por sucursal.
    /// </summary>
    public sealed class FrmEmployees : Form
    {
        private readonly EmployeeRepository _employeeRepo;
        private readonly CatalogRepository _catalogRepo;
        private readonly ToolTip _toolTip = new();

        // Pestaña 1: Directorio y Empleados
        private ComboBox _cboFilterBranch = null!;
        private ComboBox _cboFilterRole = null!;
        private TextBox _txtSearch = null!;
        private Button _btnSearch = null!;
        private Button _btnExportEmployeesCsv = null!;
        private DataGridView _dgvEmployees = null!;
        private Label _lblEmpCount = null!;

        private Panel _empModeBanner = null!;
        private Label _lblEmpMode = null!;
        private TextBox _txtEmployeeId = null!;
        private TextBox _txtEmployeeNumber = null!;
        private TextBox _txtFirstName = null!;
        private TextBox _txtLastName = null!;
        private TextBox _txtEmail = null!;
        private TextBox _txtPhone = null!;
        private TextBox _txtJobTitle = null!;
        private ComboBox _cboBranch = null!;
        private ComboBox _cboSupervisor = null!;
        private DateTimePicker _dtpHireDate = null!;
        private NumericUpDown _numMonthlySalary = null!;
        private Label _lblSalaryPrivacyHint = null!;
        private TextBox _txtLoginUsername = null!;
        private ComboBox _cboSqlRoleName = null!;
        private CheckBox _chkIsActive = null!;
        private Button _btnNewEmployee = null!;
        private Button _btnSaveEmployee = null!;

        // Pestaña 2: Permisos por Sucursal
        private ComboBox _cboRoleEmployeeSelector = null!;
        private Button _btnReloadRoles = null!;
        private Button _btnExportRolesCsv = null!;
        private DataGridView _dgvUserRoles = null!;
        private Label _lblRolesCount = null!;

        private ComboBox _cboAssignBranch = null!;
        private ComboBox _cboAssignRole = null!;
        private CheckBox _chkCanApproveDiscounts = null!;
        private NumericUpDown _numMaxAllowedDiscountPct = null!;
        private CheckBox _chkRoleIsActive = null!;
        private Button _btnAssignRole = null!;

        public FrmEmployees(EmployeeRepository? employeeRepo = null, CatalogRepository? catalogRepo = null)
        {
            _employeeRepo = employeeRepo ?? new EmployeeRepository();
            _catalogRepo = catalogRepo ?? new CatalogRepository();

            InitializeComponent();
            ApplyPermissions();
            LoadCatalogs();
            LoadEmployeesData();
        }

        private void InitializeComponent()
        {
            UITheme.ConfigureModuleForm(
                this,
                "Personal y Permisos por Sucursal",
                new Size(1320, 820),
                new Size(1100, 700));

            var headerPanel = UITheme.CreateModuleHeader(
                "Personal y Permisos por Sucursal",
                "Administra el directorio de colaboradores, puestos, accesos al sistema y topes de descuento autorizados.",
                badgeText: "Recursos Humanos y Accesos");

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
                Font = UITheme.FontCardTitle,
                Padding = new Point(14, 6)
            };

            var tabEmployees = new TabPage { Text = "Directorio de Personal", BackColor = UITheme.CanvasBg, Padding = new Padding(8) };
            var tabRoles = new TabPage { Text = "Permisos y Descuentos por Sucursal", BackColor = UITheme.CanvasBg, Padding = new Padding(8) };

            BuildEmployeesTab(tabEmployees);
            BuildRolesTab(tabRoles);

            tabControl.TabPages.Add(tabEmployees);
            tabControl.TabPages.Add(tabRoles);
            tabControl.SelectedIndexChanged += (_, _) =>
            {
                if (tabControl.SelectedTab == tabRoles)
                    LoadUserRolesForSelectedEmployee();
            };

            bodyWrap.Controls.Add(tabControl);

            Controls.Add(bodyWrap);
            if (readOnlyBanner != null) Controls.Add(readOnlyBanner);
            Controls.Add(headerPanel);
        }

        private void BuildEmployeesTab(TabPage page)
        {
            var split = UITheme.CreateSplitContainer(
                Orientation.Vertical,
                initialDistance: 740,
                fixedPanel: FixedPanel.Panel2,
                fixedPanel2Size: 430);

            var listCard = UITheme.CreateCard("Colaboradores Registrados", out var leftBody, bodyPadding: new Padding(12, 8, 12, 0));

            var filterLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 60,
                ColumnCount = 5,
                RowCount = 1,
                Padding = new Padding(0, 2, 0, 4)
            };
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 24f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90f));
            filterLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 114f));

            _cboFilterBranch = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboFilterBranch.SelectedIndexChanged += (_, _) => LoadEmployeesData();

            _cboFilterRole = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            _cboFilterRole.Items.AddRange(new object[]
            {
                new ComboOption(string.Empty, "Todos los perfiles"),
                new ComboOption("Role_Admin", "Administrador"),
                new ComboOption("Role_Supervisor", "Supervisor"),
                new ComboOption("Role_Operator", "Operador"),
                new ComboOption("Role_ReadOnly", "Auditor (Lectura)")
            });
            _cboFilterRole.SelectedIndex = 0;
            _cboFilterRole.SelectedIndexChanged += (_, _) => LoadEmployeesData();

            _txtSearch = new TextBox { PlaceholderText = "Nombre, puesto o número..." };
            _txtSearch.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) LoadEmployeesData(); };

            _btnSearch = UITheme.CreatePrimaryButton("Buscar", 82, 30);
            _btnSearch.Dock = DockStyle.Bottom;
            _btnSearch.Margin = new Padding(4, 0, 4, 4);
            _btnSearch.Click += (_, _) => LoadEmployeesData();

            _btnExportEmployeesCsv = UITheme.CreateSecondaryButton("Exportar CSV", 106, 30);
            _btnExportEmployeesCsv.Dock = DockStyle.Bottom;
            _btnExportEmployeesCsv.Margin = new Padding(4, 0, 0, 4);
            _btnExportEmployeesCsv.Click += (_, _) => GridViewStyler.ExportDataGridViewToCsv(_dgvEmployees, "Empleados_MachineryRental.csv");

            filterLayout.Controls.Add(UITheme.CreateStackedField("Sucursal", _cboFilterBranch), 0, 0);
            filterLayout.Controls.Add(UITheme.CreateStackedField("Perfil de acceso", _cboFilterRole), 1, 0);
            filterLayout.Controls.Add(UITheme.CreateStackedField("Búsqueda", _txtSearch), 2, 0);
            filterLayout.Controls.Add(_btnSearch, 3, 0);
            filterLayout.Controls.Add(_btnExportEmployeesCsv, 4, 0);

            _dgvEmployees = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvEmployees, readOnly: true);
            _dgvEmployees.SelectionChanged += DgvEmployees_SelectionChanged;

            var footer = UITheme.CreateGridFooter(out _lblEmpCount);

            leftBody.Controls.Add(_dgvEmployees);
            leftBody.Controls.Add(footer);
            leftBody.Controls.Add(filterLayout);
            split.Panel1.Controls.Add(listCard);

            // Editor derecho
            var editorCard = UITheme.CreateCard(
                "Ficha del Colaborador",
                out var rightBody,
                subtitle: "Los sueldos son visibles únicamente para Administradores.",
                accentColor: UITheme.Primary,
                bodyPadding: new Padding(14, 10, 14, 12));

            var rightScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = UITheme.CardBg };
            _empModeBanner = UITheme.CreateEditorModeBanner(out _lblEmpMode);

            var layoutEditor = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 612,
                ColumnCount = 2,
                RowCount = 17,
                Padding = new Padding(0, 6, 4, 4)
            };
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 134f));
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            int[] heights = { 28, 34, 34, 34, 34, 34, 34, 28, 34, 34, 34, 34, 34, 22, 34, 34, 30 };
            foreach (int h in heights)
                layoutEditor.RowStyles.Add(new RowStyle(SizeType.Absolute, h));

            var sec1 = UITheme.CreateSectionDivider("Datos Personales");
            layoutEditor.Controls.Add(sec1, 0, 0);
            layoutEditor.SetColumnSpan(sec1, 2);

            _txtEmployeeId = new TextBox { ReadOnly = true, BackColor = UITheme.ReadOnlyBg, Dock = DockStyle.Fill, PlaceholderText = "Automático" };
            _txtEmployeeNumber = new TextBox { MaxLength = 20, Dock = DockStyle.Fill, CharacterCasing = CharacterCasing.Upper, PlaceholderText = "Ej. EMP-015" };
            _txtFirstName = new TextBox { MaxLength = 50, Dock = DockStyle.Fill, PlaceholderText = "Nombre(s)" };
            _txtLastName = new TextBox { MaxLength = 50, Dock = DockStyle.Fill, PlaceholderText = "Apellidos" };
            _txtEmail = new TextBox { MaxLength = 100, Dock = DockStyle.Fill, PlaceholderText = "correo@empresa.com" };
            _txtPhone = new TextBox { MaxLength = 25, Dock = DockStyle.Fill, PlaceholderText = "Teléfono de contacto" };

            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("ID:"), 0, 1);
            layoutEditor.Controls.Add(_txtEmployeeId, 1, 1);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("No. empleado", required: true), 0, 2);
            layoutEditor.Controls.Add(_txtEmployeeNumber, 1, 2);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Nombre(s)", required: true), 0, 3);
            layoutEditor.Controls.Add(_txtFirstName, 1, 3);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Apellidos", required: true), 0, 4);
            layoutEditor.Controls.Add(_txtLastName, 1, 4);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Correo", required: true), 0, 5);
            layoutEditor.Controls.Add(_txtEmail, 1, 5);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Teléfono", required: true), 0, 6);
            layoutEditor.Controls.Add(_txtPhone, 1, 6);

            var sec2 = UITheme.CreateSectionDivider("Puesto, Sucursal y Acceso");
            layoutEditor.Controls.Add(sec2, 0, 7);
            layoutEditor.SetColumnSpan(sec2, 2);

            _txtJobTitle = new TextBox { MaxLength = 80, Dock = DockStyle.Fill, PlaceholderText = "Ej. Inspector de Patio" };
            _cboBranch = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            _cboSupervisor = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            _dtpHireDate = new DateTimePicker { Format = DateTimePickerFormat.Short, Dock = DockStyle.Fill };
            _numMonthlySalary = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 500000,
                DecimalPlaces = 2,
                Increment = 1000,
                ThousandsSeparator = true,
                Dock = DockStyle.Fill,
                Value = 18000m
            };

            _lblSalaryPrivacyHint = new Label
            {
                Text = string.Empty,
                ForeColor = UITheme.Warning,
                Font = new Font("Segoe UI", 7.75f, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };

            _txtLoginUsername = new TextBox { MaxLength = 50, Dock = DockStyle.Fill, PlaceholderText = "Ej. op_carlos" };
            _cboSqlRoleName = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            _cboSqlRoleName.Items.AddRange(new object[]
            {
                new ComboOption("Role_Admin", "Administrador General"),
                new ComboOption("Role_Supervisor", "Supervisor de Sucursal"),
                new ComboOption("Role_Operator", "Operador de Mostrador y Patio"),
                new ComboOption("Role_ReadOnly", "Auditor (Sólo Lectura)")
            });
            _cboSqlRoleName.SelectedIndex = 2;

            _chkIsActive = new CheckBox
            {
                Text = "Colaborador activo con acceso al panel",
                AutoSize = true,
                Checked = true,
                Anchor = AnchorStyles.Left,
                Font = UITheme.FontBody
            };

            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Puesto", required: true), 0, 8);
            layoutEditor.Controls.Add(_txtJobTitle, 1, 8);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Sucursal", required: true), 0, 9);
            layoutEditor.Controls.Add(_cboBranch, 1, 9);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Supervisor:"), 0, 10);
            layoutEditor.Controls.Add(_cboSupervisor, 1, 10);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Fecha ingreso:"), 0, 11);
            layoutEditor.Controls.Add(_dtpHireDate, 1, 11);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Sueldo ($ MXN):"), 0, 12);
            layoutEditor.Controls.Add(_numMonthlySalary, 1, 12);
            layoutEditor.Controls.Add(_lblSalaryPrivacyHint, 1, 13);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Usuario acceso", required: true), 0, 14);
            layoutEditor.Controls.Add(_txtLoginUsername, 1, 14);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Perfil base", required: true), 0, 15);
            layoutEditor.Controls.Add(_cboSqlRoleName, 1, 15);
            layoutEditor.Controls.Add(_chkIsActive, 1, 16);

            _btnNewEmployee = UITheme.CreateSecondaryButton("+ Nuevo Colaborador", 140, 36);
            _btnNewEmployee.Click += (_, _) => ClearEmployeeEditor();

            _btnSaveEmployee = UITheme.CreateSuccessButton("Guardar Colaborador", 140, 36);
            _btnSaveEmployee.Click += BtnSaveEmployee_Click;

            var actions = UITheme.CreateActionGrid(2, _btnNewEmployee, _btnSaveEmployee);

            rightScroll.Controls.Add(actions);
            rightScroll.Controls.Add(layoutEditor);
            rightScroll.Controls.Add(_empModeBanner);
            rightBody.Controls.Add(rightScroll);

            split.Panel2.Controls.Add(editorCard);
            page.Controls.Add(split);
        }

        private void BuildRolesTab(TabPage page)
        {
            var split = UITheme.CreateSplitContainer(
                Orientation.Vertical,
                initialDistance: 740,
                fixedPanel: FixedPanel.Panel2,
                fixedPanel2Size: 430);

            var listCard = UITheme.CreateCard(
                "Asignaciones de Permisos por Sucursal",
                out var leftBody,
                subtitle: "Consulta qué perfil y porcentaje máximo de descuento tiene autorizado cada colaborador.",
                bodyPadding: new Padding(12, 8, 12, 0));

            var topSelector = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 4, 0, 4)
            };

            var lblSelect = UITheme.CreateFieldLabel("Colaborador:");
            lblSelect.Margin = new Padding(2, 7, 6, 0);

            _cboRoleEmployeeSelector = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 300,
                Margin = new Padding(0, 3, 8, 0)
            };
            _cboRoleEmployeeSelector.SelectedIndexChanged += (_, _) => LoadUserRolesForSelectedEmployee();

            _btnReloadRoles = UITheme.CreatePrimaryButton("Actualizar", 96, 30);
            _btnReloadRoles.Margin = new Padding(2, 2, 6, 0);
            _btnReloadRoles.Click += (_, _) => LoadUserRolesForSelectedEmployee();

            _btnExportRolesCsv = UITheme.CreateSecondaryButton("Exportar CSV", 112, 30);
            _btnExportRolesCsv.Margin = new Padding(2, 2, 0, 0);
            _btnExportRolesCsv.Click += (_, _) => GridViewStyler.ExportDataGridViewToCsv(_dgvUserRoles, "Roles_Usuarios_MachineryRental.csv");

            topSelector.Controls.AddRange(new Control[] { lblSelect, _cboRoleEmployeeSelector, _btnReloadRoles, _btnExportRolesCsv });

            _dgvUserRoles = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvUserRoles, readOnly: true);

            var footer = UITheme.CreateGridFooter(out _lblRolesCount);

            leftBody.Controls.Add(_dgvUserRoles);
            leftBody.Controls.Add(footer);
            leftBody.Controls.Add(topSelector);
            split.Panel1.Controls.Add(listCard);

            // Editor derecho de asignación
            var editorCard = UITheme.CreateCard(
                "Asignar o Actualizar Permisos",
                out var rightBody,
                subtitle: "Operación exclusiva para Administradores Generales.",
                accentColor: UITheme.AccentIndigo,
                bodyPadding: new Padding(14, 12, 14, 14));

            var rightScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = UITheme.CardBg };

            var layoutAssign = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 200,
                ColumnCount = 2,
                RowCount = 5,
                Padding = new Padding(0, 6, 0, 6)
            };
            layoutAssign.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 142f));
            layoutAssign.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            for (int r = 0; r < 5; r++)
                layoutAssign.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));

            _cboAssignBranch = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            _cboAssignRole = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            _cboAssignRole.Items.AddRange(new object[]
            {
                new ComboOption("Role_Admin", "Administrador General"),
                new ComboOption("Role_Supervisor", "Supervisor de Sucursal"),
                new ComboOption("Role_Operator", "Operador de Mostrador y Patio"),
                new ComboOption("Role_ReadOnly", "Auditor (Sólo Lectura)")
            });
            _cboAssignRole.SelectedIndex = 2;

            _chkCanApproveDiscounts = new CheckBox
            {
                Text = "Puede autorizar descuentos comerciales",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = UITheme.FontBody
            };
            _chkCanApproveDiscounts.CheckedChanged += (_, _) =>
            {
                _numMaxAllowedDiscountPct.Enabled = _chkCanApproveDiscounts.Checked;
                if (!_chkCanApproveDiscounts.Checked)
                    _numMaxAllowedDiscountPct.Value = 0m;
            };

            _numMaxAllowedDiscountPct = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 30,
                DecimalPlaces = 2,
                Increment = 0.5m,
                Dock = DockStyle.Fill,
                Value = 0m,
                Enabled = false
            };

            _chkRoleIsActive = new CheckBox
            {
                Text = "Asignación activa en la sucursal",
                AutoSize = true,
                Checked = true,
                Anchor = AnchorStyles.Left,
                Font = UITheme.FontBody
            };

            layoutAssign.Controls.Add(UITheme.CreateFieldLabel("Sucursal", required: true), 0, 0);
            layoutAssign.Controls.Add(_cboAssignBranch, 1, 0);
            layoutAssign.Controls.Add(UITheme.CreateFieldLabel("Perfil asignado", required: true), 0, 1);
            layoutAssign.Controls.Add(_cboAssignRole, 1, 1);
            layoutAssign.Controls.Add(_chkCanApproveDiscounts, 1, 2);
            layoutAssign.Controls.Add(UITheme.CreateFieldLabel("Tope descuento (%):"), 0, 3);
            layoutAssign.Controls.Add(_numMaxAllowedDiscountPct, 1, 3);
            layoutAssign.Controls.Add(_chkRoleIsActive, 1, 4);

            _btnAssignRole = UITheme.CreateSuccessButton("Guardar Asignación de Rol", 220, 38, _toolTip, "Sólo disponible para Administradores");
            _btnAssignRole.Click += BtnAssignRole_Click;

            var actions = UITheme.CreateActionGrid(1, _btnAssignRole);

            rightScroll.Controls.Add(actions);
            rightScroll.Controls.Add(layoutAssign);
            rightBody.Controls.Add(rightScroll);

            split.Panel2.Controls.Add(editorCard);
            page.Controls.Add(split);
        }

        private void ApplyPermissions()
        {
            bool canManage = PermissionGuardService.IsAdmin() || PermissionGuardService.IsSupervisor();
            _btnSaveEmployee.Enabled = canManage;
            _btnNewEmployee.Enabled = canManage;
            _btnAssignRole.Enabled = PermissionGuardService.IsAdmin();
        }

        private void LoadCatalogs()
        {
            try
            {
                var dtBranches = _catalogRepo.GetBranches(onlyActive: true);

                UITheme.BindCombo(_cboBranch, dtBranches.Copy(), "BranchName", "BranchId");
                UITheme.BindCombo(_cboAssignBranch, dtBranches.Copy(), "BranchName", "BranchId");

                var dtBranchesFilter = dtBranches.Copy();
                foreach (System.Data.DataColumn col in dtBranchesFilter.Columns) col.AllowDBNull = true;
                var allRow = dtBranchesFilter.NewRow();
                allRow["BranchId"] = 0;
                allRow["BranchName"] = "Todas las sucursales";
                dtBranchesFilter.Rows.InsertAt(allRow, 0);
                UITheme.BindCombo(_cboFilterBranch, dtBranchesFilter, "BranchName", "BranchId");
                _cboFilterBranch.SelectedIndex = 0;

                ReloadSupervisorsList();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Catálogos de Personal");
            }
        }

        private void ReloadSupervisorsList()
        {
            try
            {
                var dtSupervisors = _employeeRepo.GetEmployees();
                var dtSuperCopy = dtSupervisors.Copy();
                foreach (System.Data.DataColumn col in dtSuperCopy.Columns) col.AllowDBNull = true;
                var noneRow = dtSuperCopy.NewRow();
                noneRow["EmployeeId"] = 0;
                noneRow["FullName"] = "Sin supervisor (Nivel directivo)";
                dtSuperCopy.Rows.InsertAt(noneRow, 0);

                _cboSupervisor.DataSource = dtSuperCopy;
                _cboSupervisor.DisplayMember = "FullName";
                _cboSupervisor.ValueMember = "EmployeeId";
                _cboSupervisor.SelectedIndex = 0;

                _cboRoleEmployeeSelector.DataSource = dtSupervisors.Copy();
                _cboRoleEmployeeSelector.DisplayMember = "FullName";
                _cboRoleEmployeeSelector.ValueMember = "EmployeeId";
            }
            catch
            {
                // Silencioso antes de conectar
            }
        }

        private void LoadEmployeesData()
        {
            try
            {
                Cursor = Cursors.WaitCursor;

                int? branchId = _cboFilterBranch.SelectedValue != null && int.TryParse(_cboFilterBranch.SelectedValue.ToString(), out int bId) && bId > 0
                    ? bId
                    : null;

                string roleVal = UITheme.GetSelectedComboValue(_cboFilterRole);
                string? roleFilter = string.IsNullOrWhiteSpace(roleVal) ? null : roleVal;

                var table = _employeeRepo.GetEmployees(branchId, roleFilter, _txtSearch.Text);
                _dgvEmployees.DataSource = table;

                GridViewStyler.HideColumns(
                    _dgvEmployees,
                    "FirstName", "LastName", "Email", "Phone", "BranchId", "SupervisorId",
                    "HireDate", "LoginUsername", "CreatedAt");

                GridViewStyler.FormatColumn(_dgvEmployees, "EmployeeId", "ID", fillWeight: 36f);
                GridViewStyler.FormatColumn(_dgvEmployees, "EmployeeNumber", "No. Emp", fillWeight: 72f);
                GridViewStyler.FormatColumn(_dgvEmployees, "FullName", "Colaborador", fillWeight: 145f);
                GridViewStyler.FormatColumn(_dgvEmployees, "JobTitle", "Puesto", fillWeight: 140f);
                GridViewStyler.FormatColumn(_dgvEmployees, "BranchName", "Sucursal", fillWeight: 115f);
                GridViewStyler.FormatColumn(_dgvEmployees, "SupervisorName", "Supervisor", fillWeight: 110f);
                GridViewStyler.FormatColumn(_dgvEmployees, "SqlRoleName", "Perfil", fillWeight: 95f);
                GridViewStyler.FormatColumn(_dgvEmployees, "MonthlySalary", "Sueldo", "C2", alignRight: true, fillWeight: 88f);
                GridViewStyler.FormatColumn(_dgvEmployees, "IsActive", "Activo", fillWeight: 52f);

                UITheme.UpdateGridCount(_lblEmpCount, table.Rows.Count, "colaborador", "colaboradores");

                if (table.Rows.Count > 0)
                {
                    _dgvEmployees.Rows[0].Selected = true;
                    DgvEmployees_SelectionChanged(null, EventArgs.Empty);
                }
                else
                {
                    ClearEmployeeEditor();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Directorio de Personal");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void DgvEmployees_SelectionChanged(object? sender, EventArgs e)
        {
            if (_dgvEmployees.CurrentRow?.DataBoundItem is DataRowView rowView)
            {
                var row = rowView.Row;
                int empId = Convert.ToInt32(row["EmployeeId"]);
                string empNum = row["EmployeeNumber"].ToString() ?? string.Empty;
                string fullName = row["FullName"].ToString() ?? string.Empty;

                _txtEmployeeId.Text = empId.ToString();
                _txtEmployeeNumber.Text = empNum;
                _txtFirstName.Text = row["FirstName"].ToString();
                _txtLastName.Text = row["LastName"].ToString();
                _txtEmail.Text = row["Email"].ToString();
                _txtPhone.Text = row["Phone"].ToString();
                _txtJobTitle.Text = row["JobTitle"].ToString();

                if (row["BranchId"] != DBNull.Value)
                    _cboBranch.SelectedValue = Convert.ToInt32(row["BranchId"]);

                if (row["SupervisorId"] != DBNull.Value)
                    _cboSupervisor.SelectedValue = Convert.ToInt32(row["SupervisorId"]);
                else
                    _cboSupervisor.SelectedValue = 0;

                if (row["HireDate"] != DBNull.Value)
                    _dtpHireDate.Value = Convert.ToDateTime(row["HireDate"]);

                if (row["MonthlySalary"] != DBNull.Value)
                {
                    _numMonthlySalary.Value = Convert.ToDecimal(row["MonthlySalary"]);
                    bool isAdmin = PermissionGuardService.IsAdmin();
                    _numMonthlySalary.Enabled = isAdmin;
                    _lblSalaryPrivacyHint.Text = isAdmin ? string.Empty : "Sólo lectura — visible para supervisión";
                }
                else
                {
                    _numMonthlySalary.Value = 0m;
                    _numMonthlySalary.Enabled = false;
                    _lblSalaryPrivacyHint.Text = "Dato confidencial restringido para tu perfil";
                }

                _txtLoginUsername.Text = row["LoginUsername"].ToString();
                UITheme.SelectComboOptionByValue(_cboSqlRoleName, row["SqlRoleName"].ToString());
                _chkIsActive.Checked = row["IsActive"] != DBNull.Value && Convert.ToBoolean(row["IsActive"]);

                UITheme.SetEditorMode(_empModeBanner, _lblEmpMode, isNew: false, $"{empNum} · {fullName}");

                if (_cboRoleEmployeeSelector.Items.Count > 0)
                    _cboRoleEmployeeSelector.SelectedValue = empId;
            }
        }

        private void ClearEmployeeEditor()
        {
            _txtEmployeeId.Text = string.Empty;
            _txtEmployeeNumber.Text = string.Empty;
            _txtFirstName.Text = string.Empty;
            _txtLastName.Text = string.Empty;
            _txtEmail.Text = string.Empty;
            _txtPhone.Text = string.Empty;
            _txtJobTitle.Text = string.Empty;
            if (_cboBranch.Items.Count > 0) _cboBranch.SelectedIndex = 0;
            if (_cboSupervisor.Items.Count > 0) _cboSupervisor.SelectedIndex = 0;
            _dtpHireDate.Value = DateTime.Today;
            _numMonthlySalary.Value = 18000m;
            _numMonthlySalary.Enabled = PermissionGuardService.IsAdmin();
            _lblSalaryPrivacyHint.Text = PermissionGuardService.IsAdmin() ? string.Empty : "Campo restringido a Administradores";
            _txtLoginUsername.Text = string.Empty;
            _cboSqlRoleName.SelectedIndex = 2;
            _chkIsActive.Checked = true;
            UITheme.SetEditorMode(_empModeBanner, _lblEmpMode, isNew: true);
            _txtEmployeeNumber.Focus();
        }

        private void BtnSaveEmployee_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!ValidationHelper.IsNotEmpty(_txtEmployeeNumber.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa el número de empleado.", "Campo Obligatorio");
                    _txtEmployeeNumber.Focus();
                    return;
                }

                if (!ValidationHelper.IsNotEmpty(_txtFirstName.Text) || !ValidationHelper.IsNotEmpty(_txtLastName.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa el nombre y los apellidos del colaborador.", "Campo Obligatorio");
                    _txtFirstName.Focus();
                    return;
                }

                if (!ValidationHelper.IsValidEmail(_txtEmail.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa un correo corporativo válido.", "Validación de Correo");
                    _txtEmail.Focus();
                    return;
                }

                if (!ValidationHelper.IsNotEmpty(_txtPhone.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa un teléfono de contacto.", "Campo Obligatorio");
                    _txtPhone.Focus();
                    return;
                }

                if (!ValidationHelper.IsNotEmpty(_txtJobTitle.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa el puesto del colaborador.", "Campo Obligatorio");
                    _txtJobTitle.Focus();
                    return;
                }

                if (!ValidationHelper.IsNotEmpty(_txtLoginUsername.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa el nombre de usuario para iniciar sesión.", "Campo Obligatorio");
                    _txtLoginUsername.Focus();
                    return;
                }

                int? employeeId = int.TryParse(_txtEmployeeId.Text, out int id) && id > 0 ? id : null;
                int branchId = _cboBranch.SelectedValue != null && int.TryParse(_cboBranch.SelectedValue.ToString(), out int bId) ? bId : 1;
                int? supervisorId = _cboSupervisor.SelectedValue != null && int.TryParse(_cboSupervisor.SelectedValue.ToString(), out int sId) && sId > 0
                    ? sId
                    : null;

                var model = new EmployeeModel
                {
                    EmployeeId = employeeId,
                    EmployeeNumber = _txtEmployeeNumber.Text.Trim().ToUpperInvariant(),
                    FirstName = _txtFirstName.Text.Trim(),
                    LastName = _txtLastName.Text.Trim(),
                    Email = _txtEmail.Text.Trim(),
                    Phone = _txtPhone.Text.Trim(),
                    JobTitle = _txtJobTitle.Text.Trim(),
                    BranchId = branchId,
                    SupervisorId = supervisorId,
                    HireDate = _dtpHireDate.Value.Date,
                    MonthlySalary = _numMonthlySalary.Value,
                    LoginUsername = _txtLoginUsername.Text.Trim().ToLowerInvariant(),
                    SqlRoleName = UITheme.GetSelectedComboValue(_cboSqlRoleName, "Role_Operator"),
                    IsActive = _chkIsActive.Checked
                };

                int savedId = _employeeRepo.SaveEmployee(model);
                ErrorHandler.ShowInfo($"El colaborador '{model.FirstName} {model.LastName}' ({model.EmployeeNumber}) se guardó correctamente (ID #{savedId}).", "Colaborador Guardado");

                ReloadSupervisorsList();
                LoadEmployeesData();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Guardar Colaborador");
            }
        }

        private void LoadUserRolesForSelectedEmployee()
        {
            try
            {
                int? employeeId = _cboRoleEmployeeSelector.SelectedValue != null && int.TryParse(_cboRoleEmployeeSelector.SelectedValue.ToString(), out int empId) && empId > 0
                    ? empId
                    : null;

                var table = _employeeRepo.GetEmployeeUserRoles(employeeId);
                _dgvUserRoles.DataSource = table;

                GridViewStyler.HideColumns(_dgvUserRoles, "EmployeeId", "BranchId", "GrantedByEmployeeId");

                GridViewStyler.FormatColumn(_dgvUserRoles, "UserRoleId", "ID", fillWeight: 38f);
                GridViewStyler.FormatColumn(_dgvUserRoles, "EmployeeName", "Colaborador", fillWeight: 135f);
                GridViewStyler.FormatColumn(_dgvUserRoles, "BranchName", "Sucursal", fillWeight: 120f);
                GridViewStyler.FormatColumn(_dgvUserRoles, "RoleName", "Perfil Asignado", fillWeight: 105f);
                GridViewStyler.FormatColumn(_dgvUserRoles, "CanApproveDiscounts", "Aprueba Desc.", fillWeight: 78f);
                GridViewStyler.FormatColumn(_dgvUserRoles, "MaxAllowedDiscountPct", "Máx. Desc. (%)", "N1", alignRight: true, fillWeight: 82f);
                GridViewStyler.FormatColumn(_dgvUserRoles, "GrantedByEmployeeName", "Autorizado Por", fillWeight: 115f);
                GridViewStyler.FormatColumn(_dgvUserRoles, "AssignedAt", "Fecha", fillWeight: 88f);
                GridViewStyler.FormatColumn(_dgvUserRoles, "IsActive", "Activo", fillWeight: 52f);

                UITheme.UpdateGridCount(_lblRolesCount, table.Rows.Count, "asignación de rol", "asignaciones de rol");
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Permisos por Sucursal");
            }
        }

        private void BtnAssignRole_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!PermissionGuardService.IsAdmin())
                {
                    ErrorHandler.ShowWarning("Sólo los Administradores Generales pueden modificar permisos por sucursal.", "Permiso Restringido");
                    return;
                }

                if (_cboRoleEmployeeSelector.SelectedValue == null || !int.TryParse(_cboRoleEmployeeSelector.SelectedValue.ToString(), out int employeeId) || employeeId <= 0)
                {
                    ErrorHandler.ShowWarning("Selecciona un colaborador para asignarle permisos.", "Selección Requerida");
                    return;
                }

                int branchId = _cboAssignBranch.SelectedValue != null && int.TryParse(_cboAssignBranch.SelectedValue.ToString(), out int bId) ? bId : 1;
                string roleName = UITheme.GetSelectedComboValue(_cboAssignRole, "Role_Operator");
                bool canApprove = _chkCanApproveDiscounts.Checked;
                decimal maxDiscount = canApprove ? _numMaxAllowedDiscountPct.Value : 0m;
                bool isActive = _chkRoleIsActive.Checked;

                int grantedBy = SessionContext.CurrentEmployeeId > 0 ? SessionContext.CurrentEmployeeId : 1;

                int roleId = _employeeRepo.AssignUserRole(employeeId, branchId, roleName, canApprove, maxDiscount, grantedBy, isActive);
                ErrorHandler.ShowInfo($"Perfil '{UITheme.TranslateRole(roleName)}' asignado correctamente (Registro #{roleId}).", "Permisos Actualizados");

                LoadUserRolesForSelectedEmployee();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Asignar Perfil de Seguridad");
            }
        }
    }
}
