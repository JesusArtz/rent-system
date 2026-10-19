using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MachineryRentalSystem.Data.Repositories;
using MachineryRentalSystem.Services;
using MachineryRentalSystem.Utils.Helpers;

namespace MachineryRentalSystem.Forms.Auth
{
    /// <summary>
    /// Formulario de autenticación institucional y selección de sucursal operativa.
    /// Incluye acceso por credenciales y selectores rápidos para los 4 roles de demostración SQL Server.
    /// </summary>
    public sealed class FrmLogin : Form
    {
        private readonly AuthRepository _authRepo;

        // Controles de Entrada
        private TextBox _txtUsername = null!;
        private TextBox _txtPassword = null!;
        private ComboBox _cboBranch = null!;
        private Button _btnLogin = null!;
        private Button _btnExit = null!;

        // Botones de Acceso Rápido por Rol Demo
        private Button _btnDemoAdmin = null!;
        private Button _btnDemoSupervisor = null!;
        private Button _btnDemoOperator = null!;
        private Button _btnDemoAuditor = null!;

        public FrmLogin(AuthRepository? authRepo = null)
        {
            _authRepo = authRepo ?? new AuthRepository();
            InitializeComponent();
            LoadBranches();
        }

        private void InitializeComponent()
        {
            Text = "Inicio de Sesión — Sistema de Renta de Maquinaria (MachineryRentalDB)";
            Size = new Size(580, 620);
            MinimumSize = new Size(560, 600);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Font = new Font("Segoe UI", 9.25f, FontStyle.Regular);
            BackColor = GridViewStyler.CorporateSurfaceLight;

            // 1. Banner de Encabezado Corporativo
            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 85,
                BackColor = GridViewStyler.CorporateDarkNavy,
                Padding = new Padding(24, 14, 24, 14)
            };

            var lblHeaderTitle = new Label
            {
                Text = "MACHINERY RENTAL SYSTEM",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(20, 14)
            };

            var lblHeaderSubtitle = new Label
            {
                Text = "Autenticación Segura y Control de Acceso por Sucursal (MachineryRentalDB)",
                ForeColor = Color.FromArgb(200, 218, 245),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                AutoSize = true,
                Location = new Point(22, 44)
            };

            headerPanel.Controls.Add(lblHeaderTitle);
            headerPanel.Controls.Add(lblHeaderSubtitle);

            // 2. Contenedor Principal Central
            var mainContainer = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(26, 18, 26, 18)
            };

            // Grupo de Credenciales
            var grpCredentials = new GroupBox
            {
                Text = "Credenciales del Operador",
                Dock = DockStyle.Top,
                Height = 215,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = GridViewStyler.CorporateDarkNavy,
                Padding = new Padding(16, 12, 16, 12)
            };

            var layoutCredentials = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 3,
                Padding = new Padding(6)
            };
            layoutCredentials.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32f));
            layoutCredentials.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68f));

            var lblUser = new Label
            {
                Text = "Usuario:",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Regular),
                ForeColor = Color.FromArgb(33, 37, 41)
            };
            _txtUsername = new TextBox
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.75f, FontStyle.Regular),
                Text = "admin_roberto"
            };

            var lblPass = new Label
            {
                Text = "Contraseña:",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Regular),
                ForeColor = Color.FromArgb(33, 37, 41)
            };
            _txtPassword = new TextBox
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.75f, FontStyle.Regular),
                UseSystemPasswordChar = true,
                Text = "Admin2026*"
            };
            _txtPassword.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) PerformLogin(); };

            var lblBranch = new Label
            {
                Text = "Sucursal:",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Regular),
                ForeColor = Color.FromArgb(33, 37, 41)
            };
            _cboBranch = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular)
            };

            layoutCredentials.Controls.Add(lblUser, 0, 0);
            layoutCredentials.Controls.Add(_txtUsername, 1, 0);
            layoutCredentials.Controls.Add(lblPass, 0, 1);
            layoutCredentials.Controls.Add(_txtPassword, 1, 1);
            layoutCredentials.Controls.Add(lblBranch, 0, 2);
            layoutCredentials.Controls.Add(_cboBranch, 1, 2);

            grpCredentials.Controls.Add(layoutCredentials);

            // Botonera de Inicio y Salida
            var actionPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 52,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(0, 8, 0, 8)
            };

            _btnLogin = GridViewStyler.CreateActionButton("Iniciar Sesión", GridViewStyler.CorporatePrimaryBlue, 150, 36);
            _btnLogin.Click += (s, e) => PerformLogin();

            _btnExit = GridViewStyler.CreateActionButton("Salir", Color.FromArgb(108, 117, 125), 110, 36);
            _btnExit.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            actionPanel.Controls.Add(_btnLogin);
            actionPanel.Controls.Add(_btnExit);

            // Grupo de Acceso Rápido para Demostración de Roles
            var grpDemo = new GroupBox
            {
                Text = "Perfiles de Acceso Rápido (Evaluación por Roles)",
                Dock = DockStyle.Top,
                Height = 180,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                ForeColor = GridViewStyler.CorporateDarkNavy,
                Padding = new Padding(14, 10, 14, 10)
            };

            var layoutDemo = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                Padding = new Padding(4)
            };
            layoutDemo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            layoutDemo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            layoutDemo.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            layoutDemo.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));

            _btnDemoAdmin = GridViewStyler.CreateActionButton("Demo Admin (Role_Admin)", GridViewStyler.CorporateDarkNavy, 240, 44);
            _btnDemoAdmin.Dock = DockStyle.Fill;
            _btnDemoAdmin.Click += (s, e) => ExecuteDemoLogin("admin_roberto", "Admin2026*", 1);

            _btnDemoSupervisor = GridViewStyler.CreateActionButton("Demo Supervisor (Role_Supervisor)", GridViewStyler.CorporatePrimaryBlue, 240, 44);
            _btnDemoSupervisor.Dock = DockStyle.Fill;
            _btnDemoSupervisor.Click += (s, e) => ExecuteDemoLogin("sup_patricia", "Super2026*", 2);

            _btnDemoOperator = GridViewStyler.CreateActionButton("Demo Operador (Role_Operator)", GridViewStyler.CorporateSuccessGreen, 240, 44);
            _btnDemoOperator.Dock = DockStyle.Fill;
            _btnDemoOperator.Click += (s, e) => ExecuteDemoLogin("op_hector", "Opera2026*", 1);

            _btnDemoAuditor = GridViewStyler.CreateActionButton("Demo Auditor (Role_ReadOnly)", Color.FromArgb(75, 85, 99), 240, 44);
            _btnDemoAuditor.Dock = DockStyle.Fill;
            _btnDemoAuditor.Click += (s, e) => ExecuteDemoLogin("aud_ernesto", "Audit2026*", 1);

            layoutDemo.Controls.Add(_btnDemoAdmin, 0, 0);
            layoutDemo.Controls.Add(_btnDemoSupervisor, 1, 0);
            layoutDemo.Controls.Add(_btnDemoOperator, 0, 1);
            layoutDemo.Controls.Add(_btnDemoAuditor, 1, 1);

            grpDemo.Controls.Add(layoutDemo);

            // Agregar al contenedor principal en orden
            mainContainer.Controls.Add(grpDemo);
            mainContainer.Controls.Add(actionPanel);
            mainContainer.Controls.Add(grpCredentials);

            Controls.Add(mainContainer);
            Controls.Add(headerPanel);

            AcceptButton = _btnLogin;
            CancelButton = _btnExit;
        }

        private void LoadBranches()
        {
            try
            {
                var dt = _authRepo.GetActiveBranchesForLogin();
                _cboBranch.DataSource = dt;
                _cboBranch.DisplayMember = "BranchName";
                _cboBranch.ValueMember = "BranchId";

                if (dt.Rows.Count > 0)
                {
                    _cboBranch.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Sucursales Activas");
            }
        }

        private void PerformLogin()
        {
            string username = _txtUsername.Text.Trim();
            string password = _txtPassword.Text;

            if (!ValidationHelper.IsNotEmpty(username))
            {
                ErrorHandler.ShowWarning("Ingrese el nombre de usuario.", "Validación de Acceso");
                _txtUsername.Focus();
                return;
            }

            int? branchId = _cboBranch.SelectedValue != null && int.TryParse(_cboBranch.SelectedValue.ToString(), out int bId)
                ? bId
                : null;

            try
            {
                Cursor = Cursors.WaitCursor;
                bool success = _authRepo.AuthenticateUser(username, password, branchId, out string errorMessage);

                if (success)
                {
                    DialogResult = DialogResult.OK;
                    Close();
                }
                else
                {
                    ErrorHandler.ShowWarning(
                        string.IsNullOrWhiteSpace(errorMessage)
                            ? "Usuario o contraseña inválidos, o usuario no habilitado para la sucursal seleccionada."
                            : errorMessage,
                        "Acceso Denegado");
                    _txtPassword.SelectAll();
                    _txtPassword.Focus();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Proceso de Autenticación");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void ExecuteDemoLogin(string username, string password, int branchId)
        {
            _txtUsername.Text = username;
            _txtPassword.Text = password;

            // Seleccionar la sucursal sugerida si está disponible
            for (int i = 0; i < _cboBranch.Items.Count; i++)
            {
                if (_cboBranch.Items[i] is DataRowView drv && Convert.ToInt32(drv["BranchId"]) == branchId)
                {
                    _cboBranch.SelectedIndex = i;
                    break;
                }
            }

            PerformLogin();
        }
    }
}
