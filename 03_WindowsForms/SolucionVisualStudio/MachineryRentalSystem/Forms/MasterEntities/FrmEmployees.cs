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
    /// Formulario maestro de gestión de empleados, credenciales de acceso, jerarquías de supervisión
    /// y asignación de roles de seguridad SQL Server por sucursal con límites de descuento comercial.
    /// </summary>
    public sealed class FrmEmployees : Form
    {
        private readonly EmployeeRepository _employeeRepo;
        private readonly CatalogRepository _catalogRepo;

        // Pestaña 1: Directorio y Empleados
        private ComboBox _cboFilterBranch = null!;
        private ComboBox _cboFilterRole = null!;
        private TextBox _txtSearch = null!;
        private Button _btnSearch = null!;
        private DataGridView _dgvEmployees = null!;

        // Editor de Empleado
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
        private TextBox _txtLoginUsername = null!;
        private ComboBox _cboSqlRoleName = null!;
        private CheckBox _chkIsActive = null!;

        // Botones de Empleado
        private Button _btnNewEmployee = null!;
        private Button _btnSaveEmployee = null!;
        private Button _btnExportEmployeesCsv = null!;

        // Pestaña 2: Roles de Seguridad (dbo.UserRoles)
        private ComboBox _cboRoleEmployeeSelector = null!;
        private Button _btnReloadRoles = null!;
        private DataGridView _dgvUserRoles = null!;

        // Editor de Roles
        private ComboBox _cboAssignBranch = null!;
        private ComboBox _cboAssignRole = null!;
        private CheckBox _chkCanApproveDiscounts = null!;
        private NumericUpDown _numMaxAllowedDiscountPct = null!;
        private CheckBox _chkRoleIsActive = null!;
        private Button _btnAssignRole = null!;
        private Button _btnExportRolesCsv = null!;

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
            Text = "Gestión de Empleados y Asignación de Roles por Sucursal — MachineryRentalDB";
            Size = new Size(1300, 820);
            MinimumSize = new Size(1100, 720);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9.25f, FontStyle.Regular);
            BackColor = GridViewStyler.CorporateSurfaceLight;

            // 1. Encabezado Corporativo
            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 65,
                BackColor = GridViewStyler.CorporateDarkNavy,
                Padding = new Padding(20, 10, 20, 10)
            };

            var lblTitle = new Label
            {
                Text = "Directorio de Personal y Matriz de Roles de Seguridad",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 8)
            };

            var lblSubtitle = new Label
            {
                Text = "Administración de plantilla, sueldos confidenciales, jerarquías y políticas de autorización por sucursal",
                ForeColor = Color.FromArgb(200, 220, 245),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                AutoSize = true,
                Location = new Point(18, 33)
            };

            headerPanel.Controls.Add(lblTitle);
            headerPanel.Controls.Add(lblSubtitle);

            // 2. TabControl Principal
            var tabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Padding = new Point(12, 6)
            };

            var tabEmployees = new TabPage { Text = "Directorio de Empleados y Salarios", BackColor = GridViewStyler.CorporateSurfaceLight };
            var tabRoles = new TabPage { Text = "Roles y Facultades por Sucursal (dbo.UserRoles)", BackColor = GridViewStyler.CorporateSurfaceLight };

            BuildEmployeesTab(tabEmployees);
            BuildRolesTab(tabRoles);

            tabControl.TabPages.Add(tabEmployees);
            tabControl.TabPages.Add(tabRoles);
            tabControl.SelectedIndexChanged += (s, e) =>
            {
                if (tabControl.SelectedTab == tabRoles)
                {
                    LoadUserRolesForSelectedEmployee();
                }
            };

            Controls.Add(tabControl);
            Controls.Add(headerPanel);
        }

        private void BuildEmployeesTab(TabPage page)
        {
            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 780,
                FixedPanel = FixedPanel.Panel2,
                Padding = new Padding(8)
            };

            // PANEL IZQUIERDO: Filtros y Grilla de Empleados
            var leftPanel = new Panel { Dock = DockStyle.Fill };

            var searchPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 4, 0, 4)
            };

            var lblFilterBranch = new Label { Text = "Sucursal:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(2, 6, 4, 0), Font = new Font("Segoe UI", 8.75f, FontStyle.Bold) };
            _cboFilterBranch = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150, Anchor = AnchorStyles.Left };
            _cboFilterBranch.SelectedIndexChanged += (s, e) => LoadEmployeesData();

            var lblFilterRole = new Label { Text = "Rol:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(8, 6, 4, 0), Font = new Font("Segoe UI", 8.75f, FontStyle.Bold) };
            _cboFilterRole = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140, Anchor = AnchorStyles.Left };
            _cboFilterRole.Items.AddRange(new object[] { "(Todos los Roles)", "Role_Admin", "Role_Supervisor", "Role_Operator", "Role_ReadOnly" });
            _cboFilterRole.SelectedIndex = 0;
            _cboFilterRole.SelectedIndexChanged += (s, e) => LoadEmployeesData();

            var lblSearch = new Label { Text = "Buscar:", AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(8, 6, 4, 0), Font = new Font("Segoe UI", 8.75f, FontStyle.Bold) };
            _txtSearch = new TextBox { Width = 170, Anchor = AnchorStyles.Left };
            _txtSearch.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) LoadEmployeesData(); };

            _btnSearch = GridViewStyler.CreateActionButton("Filtrar", GridViewStyler.CorporatePrimaryBlue, 80, 28);
            _btnSearch.Click += (s, e) => LoadEmployeesData();

            searchPanel.Controls.Add(lblFilterBranch);
            searchPanel.Controls.Add(_cboFilterBranch);
            searchPanel.Controls.Add(lblFilterRole);
            searchPanel.Controls.Add(_cboFilterRole);
            searchPanel.Controls.Add(lblSearch);
            searchPanel.Controls.Add(_txtSearch);
            searchPanel.Controls.Add(_btnSearch);

            _dgvEmployees = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvEmployees, readOnly: true);
            _dgvEmployees.SelectionChanged += DgvEmployees_SelectionChanged;

            leftPanel.Controls.Add(_dgvEmployees);
            leftPanel.Controls.Add(searchPanel);
            split.Panel1.Controls.Add(leftPanel);

            // PANEL DERECHO: Editor de Ficha del Empleado
            var rightPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(6, 0, 0, 0)
            };

            var grpEditor = new GroupBox
            {
                Text = "Ficha del Empleado",
                Dock = DockStyle.Top,
                Height = 520,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                ForeColor = GridViewStyler.CorporateDarkNavy,
                Padding = new Padding(10)
            };

            var layoutEditor = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 13,
                Padding = new Padding(4)
            };
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38f));
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62f));

            var lblId = new Label { Text = "ID Empleado:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _txtEmployeeId = new TextBox { ReadOnly = true, BackColor = Color.FromArgb(235, 238, 242), Dock = DockStyle.Fill };

            var lblNum = new Label { Text = "No. Empleado *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _txtEmployeeNumber = new TextBox { MaxLength = 20, Dock = DockStyle.Fill };

            var lblFirst = new Label { Text = "Nombre(s) *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _txtFirstName = new TextBox { MaxLength = 50, Dock = DockStyle.Fill };

            var lblLast = new Label { Text = "Apellidos *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _txtLastName = new TextBox { MaxLength = 50, Dock = DockStyle.Fill };

            var lblEmail = new Label { Text = "Correo *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _txtEmail = new TextBox { MaxLength = 100, Dock = DockStyle.Fill };

            var lblPhone = new Label { Text = "Teléfono *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _txtPhone = new TextBox { MaxLength = 25, Dock = DockStyle.Fill };

            var lblJob = new Label { Text = "Puesto *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _txtJobTitle = new TextBox { MaxLength = 80, Dock = DockStyle.Fill };

            var lblBranch = new Label { Text = "Sucursal Base *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _cboBranch = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };

            var lblSup = new Label { Text = "Supervisor:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _cboSupervisor = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };

            var lblHire = new Label { Text = "Fecha Contrato:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _dtpHireDate = new DateTimePicker { Format = DateTimePickerFormat.Short, Dock = DockStyle.Fill };

            var lblSalary = new Label { Text = "Sueldo Mensual ($):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _numMonthlySalary = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 500000,
                DecimalPlaces = 2,
                Increment = 1000,
                Dock = DockStyle.Fill,
                Value = 18000m
            };

            var lblUser = new Label { Text = "Usuario Login *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _txtLoginUsername = new TextBox { MaxLength = 50, Dock = DockStyle.Fill };

            var lblRole = new Label { Text = "Rol SQL Base *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _cboSqlRoleName = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            _cboSqlRoleName.Items.AddRange(new object[] { "Role_Admin", "Role_Supervisor", "Role_Operator", "Role_ReadOnly" });
            _cboSqlRoleName.SelectedIndex = 2;

            layoutEditor.Controls.Add(lblId, 0, 0);
            layoutEditor.Controls.Add(_txtEmployeeId, 1, 0);
            layoutEditor.Controls.Add(lblNum, 0, 1);
            layoutEditor.Controls.Add(_txtEmployeeNumber, 1, 1);
            layoutEditor.Controls.Add(lblFirst, 0, 2);
            layoutEditor.Controls.Add(_txtFirstName, 1, 2);
            layoutEditor.Controls.Add(lblLast, 0, 3);
            layoutEditor.Controls.Add(_txtLastName, 1, 3);
            layoutEditor.Controls.Add(lblEmail, 0, 4);
            layoutEditor.Controls.Add(_txtEmail, 1, 4);
            layoutEditor.Controls.Add(lblPhone, 0, 5);
            layoutEditor.Controls.Add(_txtPhone, 1, 5);
            layoutEditor.Controls.Add(lblJob, 0, 6);
            layoutEditor.Controls.Add(_txtJobTitle, 1, 6);
            layoutEditor.Controls.Add(lblBranch, 0, 7);
            layoutEditor.Controls.Add(_cboBranch, 1, 7);
            layoutEditor.Controls.Add(lblSup, 0, 8);
            layoutEditor.Controls.Add(_cboSupervisor, 1, 8);
            layoutEditor.Controls.Add(lblHire, 0, 9);
            layoutEditor.Controls.Add(_dtpHireDate, 1, 9);
            layoutEditor.Controls.Add(lblSalary, 0, 10);
            layoutEditor.Controls.Add(_numMonthlySalary, 1, 10);
            layoutEditor.Controls.Add(lblUser, 0, 11);
            layoutEditor.Controls.Add(_txtLoginUsername, 1, 11);
            layoutEditor.Controls.Add(lblRole, 0, 12);
            layoutEditor.Controls.Add(_cboSqlRoleName, 1, 12);

            grpEditor.Controls.Add(layoutEditor);

            // Botonera de Acciones
            var bottomActions = new Panel
            {
                Dock = DockStyle.Top,
                Height = 170,
                Padding = new Padding(0, 8, 0, 0)
            };

            _chkIsActive = new CheckBox
            {
                Text = "Empleado Activo en Nómina y Accesos",
                AutoSize = true,
                Checked = true,
                Dock = DockStyle.Top,
                Font = new Font("Segoe UI", 8.75f)
            };

            var actionFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 130,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(0, 6, 0, 0)
            };

            _btnNewEmployee = GridViewStyler.CreateActionButton("Nuevo / Limpiar", GridViewStyler.CorporatePrimaryBlue, 420, 30);
            _btnNewEmployee.Click += (s, e) => ClearEmployeeEditor();

            _btnSaveEmployee = GridViewStyler.CreateActionButton("Guardar Empleado", GridViewStyler.CorporateSuccessGreen, 420, 32);
            _btnSaveEmployee.Click += BtnSaveEmployee_Click;

            _btnExportEmployeesCsv = GridViewStyler.CreateActionButton("Exportar CSV", GridViewStyler.CorporateDarkNavy, 420, 30);
            _btnExportEmployeesCsv.Click += (s, e) => GridViewStyler.ExportDataGridViewToCsv(_dgvEmployees, "Empleados_MachineryRental.csv");

            actionFlow.Controls.Add(_btnNewEmployee);
            actionFlow.Controls.Add(_btnSaveEmployee);
            actionFlow.Controls.Add(_btnExportEmployeesCsv);

            bottomActions.Controls.Add(actionFlow);
            bottomActions.Controls.Add(_chkIsActive);

            rightPanel.Controls.Add(bottomActions);
            rightPanel.Controls.Add(grpEditor);
            split.Panel2.Controls.Add(rightPanel);

            page.Controls.Add(split);
        }

        private void BuildRolesTab(TabPage page)
        {
            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 780,
                FixedPanel = FixedPanel.Panel2,
                Padding = new Padding(8)
            };

            // PANEL IZQUIERDO: Selector de Empleado y Grilla de Roles Asignados
            var leftPanel = new Panel { Dock = DockStyle.Fill };

            var topSelector = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 4, 0, 4)
            };

            var lblSelect = new Label
            {
                Text = "Empleado:",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(2, 6, 4, 0),
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold)
            };

            _cboRoleEmployeeSelector = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 320,
                Anchor = AnchorStyles.Left
            };
            _cboRoleEmployeeSelector.SelectedIndexChanged += (s, e) => LoadUserRolesForSelectedEmployee();

            _btnReloadRoles = GridViewStyler.CreateActionButton("Actualizar", GridViewStyler.CorporatePrimaryBlue, 110, 28);
            _btnReloadRoles.Click += (s, e) => LoadUserRolesForSelectedEmployee();

            topSelector.Controls.Add(lblSelect);
            topSelector.Controls.Add(_cboRoleEmployeeSelector);
            topSelector.Controls.Add(_btnReloadRoles);

            _dgvUserRoles = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvUserRoles, readOnly: true);

            leftPanel.Controls.Add(_dgvUserRoles);
            leftPanel.Controls.Add(topSelector);
            split.Panel1.Controls.Add(leftPanel);

            // PANEL DERECHO: Editor de Asignación de Rol
            var rightPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(6, 0, 0, 0)
            };

            var grpAssign = new GroupBox
            {
                Text = "Asignación de Rol por Sucursal",
                Dock = DockStyle.Top,
                Height = 310,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                ForeColor = GridViewStyler.CorporateDarkNavy,
                Padding = new Padding(12)
            };

            var layoutAssign = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 5,
                Padding = new Padding(4)
            };
            layoutAssign.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));
            layoutAssign.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));

            var lblSucursal = new Label { Text = "Sucursal Asignada *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _cboAssignBranch = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };

            var lblRol = new Label { Text = "Rol SQL Autorizado *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _cboAssignRole = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            _cboAssignRole.Items.AddRange(new object[] { "Role_Admin", "Role_Supervisor", "Role_Operator", "Role_ReadOnly" });
            _cboAssignRole.SelectedIndex = 2;

            var lblDiscount = new Label { Text = "Desc. Máximo (0-30%):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _numMaxAllowedDiscountPct = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 30,
                DecimalPlaces = 2,
                Increment = 0.5m,
                Dock = DockStyle.Fill,
                Value = 0m
            };

            _chkCanApproveDiscounts = new CheckBox
            {
                Text = "Facultad para Aprobar Descuentos",
                AutoSize = true,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 8.75f)
            };

            _chkRoleIsActive = new CheckBox
            {
                Text = "Rol Activo en Sucursal",
                AutoSize = true,
                Checked = true,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 8.75f)
            };

            layoutAssign.Controls.Add(lblSucursal, 0, 0);
            layoutAssign.Controls.Add(_cboAssignBranch, 1, 0);
            layoutAssign.Controls.Add(lblRol, 0, 1);
            layoutAssign.Controls.Add(_cboAssignRole, 1, 1);
            layoutAssign.Controls.Add(_chkCanApproveDiscounts, 1, 2);
            layoutAssign.Controls.Add(lblDiscount, 0, 3);
            layoutAssign.Controls.Add(_numMaxAllowedDiscountPct, 1, 3);
            layoutAssign.Controls.Add(_chkRoleIsActive, 1, 4);

            grpAssign.Controls.Add(layoutAssign);

            var actionFlowRoles = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 110,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(0, 8, 0, 0)
            };

            _btnAssignRole = GridViewStyler.CreateActionButton("Asignar / Actualizar Rol", GridViewStyler.CorporateSuccessGreen, 420, 34);
            _btnAssignRole.Click += BtnAssignRole_Click;

            _btnExportRolesCsv = GridViewStyler.CreateActionButton("Exportar Historial CSV", GridViewStyler.CorporateDarkNavy, 420, 30);
            _btnExportRolesCsv.Click += (s, e) => GridViewStyler.ExportDataGridViewToCsv(_dgvUserRoles, "Roles_Usuarios_MachineryRental.csv");

            actionFlowRoles.Controls.Add(_btnAssignRole);
            actionFlowRoles.Controls.Add(_btnExportRolesCsv);

            rightPanel.Controls.Add(actionFlowRoles);
            rightPanel.Controls.Add(grpAssign);
            split.Panel2.Controls.Add(rightPanel);

            page.Controls.Add(split);
        }

        private void ApplyPermissions()
        {
            bool canManage = PermissionGuardService.IsAdmin() || PermissionGuardService.IsSupervisor();
            _btnSaveEmployee.Enabled = canManage;
            _btnAssignRole.Enabled = PermissionGuardService.IsAdmin();
        }

        private void LoadCatalogs()
        {
            try
            {
                var dtBranches = _catalogRepo.GetBranches(onlyActive: true);

                // Combo sucursal en editor
                _cboBranch.DataSource = dtBranches.Copy();
                _cboBranch.DisplayMember = "BranchName";
                _cboBranch.ValueMember = "BranchId";

                // Combo sucursal en asignación de roles
                _cboAssignBranch.DataSource = dtBranches.Copy();
                _cboAssignBranch.DisplayMember = "BranchName";
                _cboAssignBranch.ValueMember = "BranchId";

                // Combo sucursal filtro
                var dtBranchesFilter = dtBranches.Copy();
                var allRow = dtBranchesFilter.NewRow();
                allRow["BranchId"] = 0;
                allRow["BranchName"] = "(Todas las Sucursales)";
                dtBranchesFilter.Rows.InsertAt(allRow, 0);
                _cboFilterBranch.DataSource = dtBranchesFilter;
                _cboFilterBranch.DisplayMember = "BranchName";
                _cboFilterBranch.ValueMember = "BranchId";
                _cboFilterBranch.SelectedIndex = 0;

                // Cargar combo de supervisores
                ReloadSupervisorsList();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Catálogos de Empleados");
            }
        }

        private void ReloadSupervisorsList()
        {
            try
            {
                var dtSupervisors = _employeeRepo.GetEmployees();
                var dtSuperCopy = dtSupervisors.Copy();

                var noneRow = dtSuperCopy.NewRow();
                noneRow["EmployeeId"] = 0;
                noneRow["FullName"] = "(Sin Supervisor / Nivel Directivo)";
                dtSuperCopy.Rows.InsertAt(noneRow, 0);

                _cboSupervisor.DataSource = dtSuperCopy;
                _cboSupervisor.DisplayMember = "FullName";
                _cboSupervisor.ValueMember = "EmployeeId";
                _cboSupervisor.SelectedIndex = 0;

                // Llenar selector de empleado para la pestaña de roles
                _cboRoleEmployeeSelector.DataSource = dtSupervisors.Copy();
                _cboRoleEmployeeSelector.DisplayMember = "FullName";
                _cboRoleEmployeeSelector.ValueMember = "EmployeeId";
            }
            catch
            {
                // Silencioso si ocurre antes de conectar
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

                string? roleFilter = _cboFilterRole.SelectedIndex > 0 ? _cboFilterRole.SelectedItem?.ToString() : null;

                var table = _employeeRepo.GetEmployees(branchId, roleFilter, _txtSearch.Text);
                _dgvEmployees.DataSource = table;

                if (_dgvEmployees.Columns.Contains("EmployeeId")) _dgvEmployees.Columns["EmployeeId"].HeaderText = "ID";
                if (_dgvEmployees.Columns.Contains("EmployeeNumber")) _dgvEmployees.Columns["EmployeeNumber"].HeaderText = "No. Emp";
                if (_dgvEmployees.Columns.Contains("FullName")) _dgvEmployees.Columns["FullName"].HeaderText = "Nombre Completo";
                if (_dgvEmployees.Columns.Contains("JobTitle")) _dgvEmployees.Columns["JobTitle"].HeaderText = "Puesto";
                if (_dgvEmployees.Columns.Contains("BranchName")) _dgvEmployees.Columns["BranchName"].HeaderText = "Sucursal";
                if (_dgvEmployees.Columns.Contains("SupervisorName")) _dgvEmployees.Columns["SupervisorName"].HeaderText = "Supervisor";
                if (_dgvEmployees.Columns.Contains("SqlRoleName")) _dgvEmployees.Columns["SqlRoleName"].HeaderText = "Rol SQL";
                if (_dgvEmployees.Columns.Contains("MonthlySalary")) _dgvEmployees.Columns["MonthlySalary"].HeaderText = "Sueldo ($)";
                if (_dgvEmployees.Columns.Contains("IsActive")) _dgvEmployees.Columns["IsActive"].HeaderText = "Activo";

                // Ocultar columnas técnicas
                if (_dgvEmployees.Columns.Contains("FirstName")) _dgvEmployees.Columns["FirstName"].Visible = false;
                if (_dgvEmployees.Columns.Contains("LastName")) _dgvEmployees.Columns["LastName"].Visible = false;
                if (_dgvEmployees.Columns.Contains("Email")) _dgvEmployees.Columns["Email"].Visible = false;
                if (_dgvEmployees.Columns.Contains("Phone")) _dgvEmployees.Columns["Phone"].Visible = false;
                if (_dgvEmployees.Columns.Contains("BranchId")) _dgvEmployees.Columns["BranchId"].Visible = false;
                if (_dgvEmployees.Columns.Contains("SupervisorId")) _dgvEmployees.Columns["SupervisorId"].Visible = false;
                if (_dgvEmployees.Columns.Contains("HireDate")) _dgvEmployees.Columns["HireDate"].Visible = false;
                if (_dgvEmployees.Columns.Contains("LoginUsername")) _dgvEmployees.Columns["LoginUsername"].Visible = false;
                if (_dgvEmployees.Columns.Contains("CreatedAt")) _dgvEmployees.Columns["CreatedAt"].Visible = false;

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
                ErrorHandler.HandleException(ex, "Carga de Directorio de Empleados");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void DgvEmployees_SelectionChanged(object? sender, EventArgs e)
        {
            if (_dgvEmployees.CurrentRow == null || _dgvEmployees.CurrentRow.DataBoundItem == null)
                return;

            if (_dgvEmployees.CurrentRow.DataBoundItem is DataRowView rowView)
            {
                var row = rowView.Row;
                int empId = Convert.ToInt32(row["EmployeeId"]);
                _txtEmployeeId.Text = empId.ToString();
                _txtEmployeeNumber.Text = row["EmployeeNumber"].ToString();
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

                // Manejo de seguridad en columna MonthlySalary (DENY SELECT)
                if (row["MonthlySalary"] != DBNull.Value)
                {
                    _numMonthlySalary.Value = Convert.ToDecimal(row["MonthlySalary"]);
                    _numMonthlySalary.Enabled = PermissionGuardService.IsAdmin();
                }
                else
                {
                    _numMonthlySalary.Value = 0m;
                    _numMonthlySalary.Enabled = false; // Confidencial por DENY SELECT
                }

                _txtLoginUsername.Text = row["LoginUsername"].ToString();

                string role = row["SqlRoleName"].ToString() ?? "Role_Operator";
                int idxRole = _cboSqlRoleName.Items.IndexOf(role);
                _cboSqlRoleName.SelectedIndex = idxRole >= 0 ? idxRole : 2;

                _chkIsActive.Checked = row["IsActive"] != DBNull.Value && Convert.ToBoolean(row["IsActive"]);

                // Sincronizar combo de la segunda pestaña
                if (_cboRoleEmployeeSelector.Items.Count > 0)
                {
                    _cboRoleEmployeeSelector.SelectedValue = empId;
                }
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
            _txtLoginUsername.Text = string.Empty;
            _cboSqlRoleName.SelectedIndex = 2;
            _chkIsActive.Checked = true;
            _txtEmployeeNumber.Focus();
        }

        private void BtnSaveEmployee_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!ValidationHelper.IsNotEmpty(_txtEmployeeNumber.Text))
                {
                    ErrorHandler.ShowWarning("El número de empleado es obligatorio.", "Validación de Empleado");
                    _txtEmployeeNumber.Focus();
                    return;
                }

                if (!ValidationHelper.IsNotEmpty(_txtFirstName.Text) || !ValidationHelper.IsNotEmpty(_txtLastName.Text))
                {
                    ErrorHandler.ShowWarning("El nombre y apellidos del empleado son obligatorios.", "Validación de Empleado");
                    _txtFirstName.Focus();
                    return;
                }

                if (!ValidationHelper.IsValidEmail(_txtEmail.Text))
                {
                    ErrorHandler.ShowWarning("Ingrese un correo corporativo válido.", "Validación de Correo");
                    _txtEmail.Focus();
                    return;
                }

                if (!ValidationHelper.IsNotEmpty(_txtPhone.Text))
                {
                    ErrorHandler.ShowWarning("El teléfono de contacto es obligatorio.", "Validación de Teléfono");
                    _txtPhone.Focus();
                    return;
                }

                if (!ValidationHelper.IsNotEmpty(_txtJobTitle.Text))
                {
                    ErrorHandler.ShowWarning("El puesto es obligatorio.", "Validación de Puesto");
                    _txtJobTitle.Focus();
                    return;
                }

                if (!ValidationHelper.IsNotEmpty(_txtLoginUsername.Text))
                {
                    ErrorHandler.ShowWarning("El nombre de usuario para inicio de sesión es obligatorio.", "Validación de Usuario");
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
                    SqlRoleName = _cboSqlRoleName.SelectedItem?.ToString() ?? "Role_Operator",
                    IsActive = _chkIsActive.Checked
                };

                int savedId = _employeeRepo.SaveEmployee(model);
                ErrorHandler.ShowInfo($"El empleado '{model.FirstName} {model.LastName}' ({model.EmployeeNumber}) fue guardado con ID {savedId}.", "Empleado Guardado");

                ReloadSupervisorsList();
                LoadEmployeesData();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Guardar Empleado");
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

                if (_dgvUserRoles.Columns.Contains("UserRoleId")) _dgvUserRoles.Columns["UserRoleId"].HeaderText = "ID";
                if (_dgvUserRoles.Columns.Contains("EmployeeName")) _dgvUserRoles.Columns["EmployeeName"].HeaderText = "Empleado";
                if (_dgvUserRoles.Columns.Contains("BranchName")) _dgvUserRoles.Columns["BranchName"].HeaderText = "Sucursal";
                if (_dgvUserRoles.Columns.Contains("RoleName")) _dgvUserRoles.Columns["RoleName"].HeaderText = "Rol SQL Asignado";
                if (_dgvUserRoles.Columns.Contains("CanApproveDiscounts")) _dgvUserRoles.Columns["CanApproveDiscounts"].HeaderText = "Aprueba Desc.";
                if (_dgvUserRoles.Columns.Contains("MaxAllowedDiscountPct")) _dgvUserRoles.Columns["MaxAllowedDiscountPct"].HeaderText = "Máx Desc. (%)";
                if (_dgvUserRoles.Columns.Contains("GrantedByEmployeeName")) _dgvUserRoles.Columns["GrantedByEmployeeName"].HeaderText = "Otorgado Por";
                if (_dgvUserRoles.Columns.Contains("AssignedAt")) _dgvUserRoles.Columns["AssignedAt"].HeaderText = "Fecha Asignación";
                if (_dgvUserRoles.Columns.Contains("IsActive")) _dgvUserRoles.Columns["IsActive"].HeaderText = "Activo";

                // Ocultar IDs técnicos
                if (_dgvUserRoles.Columns.Contains("EmployeeId")) _dgvUserRoles.Columns["EmployeeId"].Visible = false;
                if (_dgvUserRoles.Columns.Contains("BranchId")) _dgvUserRoles.Columns["BranchId"].Visible = false;
                if (_dgvUserRoles.Columns.Contains("GrantedByEmployeeId")) _dgvUserRoles.Columns["GrantedByEmployeeId"].Visible = false;
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Roles de Usuario");
            }
        }

        private void BtnAssignRole_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!PermissionGuardService.IsAdmin())
                {
                    ErrorHandler.ShowWarning("Sólo los administradores generales pueden modificar roles de seguridad en sucursales.", "Permiso Denegado");
                    return;
                }

                if (_cboRoleEmployeeSelector.SelectedValue == null || !int.TryParse(_cboRoleEmployeeSelector.SelectedValue.ToString(), out int employeeId) || employeeId <= 0)
                {
                    ErrorHandler.ShowWarning("Seleccione un empleado para asignarle el rol.", "Validación de Rol");
                    return;
                }

                int branchId = _cboAssignBranch.SelectedValue != null && int.TryParse(_cboAssignBranch.SelectedValue.ToString(), out int bId) ? bId : 1;
                string roleName = _cboAssignRole.SelectedItem?.ToString() ?? "Role_Operator";
                bool canApprove = _chkCanApproveDiscounts.Checked;
                decimal maxDiscount = _numMaxAllowedDiscountPct.Value;
                bool isActive = _chkRoleIsActive.Checked;

                int grantedBy = SessionContext.CurrentEmployeeId > 0 ? SessionContext.CurrentEmployeeId : 1;

                int roleId = _employeeRepo.AssignUserRole(employeeId, branchId, roleName, canApprove, maxDiscount, grantedBy, isActive);
                ErrorHandler.ShowInfo($"El rol '{roleName}' fue asignado satisfactoriamente (ID Registro: {roleId}).", "Rol Asignado");

                LoadUserRolesForSelectedEmployee();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Asignación de Rol de Seguridad");
            }
        }
    }
}
