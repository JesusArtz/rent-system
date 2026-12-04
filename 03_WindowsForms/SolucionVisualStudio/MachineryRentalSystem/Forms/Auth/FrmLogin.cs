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
    /// Cuadro de diálogo de autenticación corporativo en estilo escritorio clásico gris (JavaFX Modena).
    /// </summary>
    public sealed class FrmLogin : Form
    {
        private readonly AuthRepository _authRepo;
        private readonly ToolTip _toolTip = new();

        private TextBox _txtUsername = null!;
        private TextBox _txtPassword = null!;
        private Button _btnTogglePassword = null!;
        private ComboBox _cboBranch = null!;
        private Button _btnLogin = null!;
        private Button _btnExit = null!;
        private Panel _errorBanner = null!;
        private Label _lblErrorMessage = null!;

        public FrmLogin(AuthRepository? authRepo = null)
        {
            _authRepo = authRepo ?? new AuthRepository();
            InitializeComponent();
            LoadBranches();
        }

        private void InitializeComponent()
        {
            Text = "Machinery Rental — Iniciar Sesión";
            Size = new Size(510, 560);
            MinimumSize = new Size(490, 540);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Font = UITheme.FontBody;
            BackColor = UITheme.CanvasBg;
            UITheme.EnableDoubleBuffering(this);

            // Cabecera corporativa sobria (gris grafito clásico)
            var titleBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 58,
                BackColor = UITheme.HeaderDarkBg,
                Padding = new Padding(18, 10, 18, 8)
            };
            titleBar.Paint += (_, e) =>
            {
                using var pen = new Pen(UITheme.HeaderDarkHover, 1f);
                e.Graphics.DrawLine(pen, 0, titleBar.Height - 1, titleBar.Width, titleBar.Height - 1);
            };

            var lblAppTitle = new Label
            {
                Text = "Machinery Rental — Control Operativo",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                Dock = DockStyle.Top,
                Height = 22
            };
            var lblAppSub = new Label
            {
                Text = "Acceso de personal interno  ·  Sistema Métrico SI / MXN",
                ForeColor = Color.FromArgb(208, 213, 220),
                Font = new Font("Segoe UI", 8.25f, FontStyle.Regular),
                Dock = DockStyle.Top,
                Height = 16
            };
            titleBar.Controls.Add(lblAppSub);
            titleBar.Controls.Add(lblAppTitle);

            var mainBody = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.CanvasBg,
                Padding = new Padding(16, 14, 16, 14)
            };

            var rootStack = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Color.Transparent
            };
            rootStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            rootStack.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            rootStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 146f));

            rootStack.Controls.Add(BuildCredentialsCard(), 0, 0);
            rootStack.Controls.Add(BuildQuickProfilesCard(), 0, 1);

            mainBody.Controls.Add(rootStack);

            Controls.Add(mainBody);
            Controls.Add(titleBar);

            AcceptButton = _btnLogin;
            CancelButton = _btnExit;
        }

        private Panel BuildCredentialsCard()
        {
            var card = UITheme.CreateCard(
                "Credenciales de Acceso",
                out var body,
                subtitle: "Ingresa tu usuario, contraseña y sucursal operativa.",
                bodyPadding: new Padding(14, 10, 14, 12));
            card.Margin = new Padding(0, 0, 0, 10);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                BackColor = Color.Transparent
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));       // Error inline
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));  // Usuario
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));  // Contraseña
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));  // Sucursal
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));  // Botones

            _errorBanner = UITheme.CreateBanner(string.Empty, BannerKind.Danger, out _lblErrorMessage, height: 34);
            _errorBanner.Dock = DockStyle.Top;
            _errorBanner.Margin = new Padding(0, 0, 0, 6);
            _errorBanner.Visible = false;

            _txtUsername = new TextBox
            {
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
                PlaceholderText = "Ej. admin_roberto",
                Text = "admin_roberto"
            };
            _txtUsername.TextChanged += (_, _) => HideInlineError();
            var userField = UITheme.CreateStackedField("Usuario", _txtUsername, required: true, height: 50);

            var passWrapper = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 27,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            passWrapper.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            passWrapper.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 76f));

            _txtPassword = new TextBox
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
                UseSystemPasswordChar = true,
                PlaceholderText = "Ingresa tu contraseña",
                Text = "Admin2026*"
            };
            _txtPassword.TextChanged += (_, _) => HideInlineError();
            _txtPassword.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) PerformLogin(); };

            _btnTogglePassword = UITheme.CreateSecondaryButton("Mostrar", 72, 24, _toolTip, "Mostrar u ocultar la contraseña");
            _btnTogglePassword.Dock = DockStyle.Fill;
            _btnTogglePassword.Margin = new Padding(5, 0, 0, 0);
            _btnTogglePassword.Font = new Font("Segoe UI", 8.25f, FontStyle.Regular);
            _btnTogglePassword.Click += (_, _) =>
            {
                _txtPassword.UseSystemPasswordChar = !_txtPassword.UseSystemPasswordChar;
                _btnTogglePassword.Text = _txtPassword.UseSystemPasswordChar ? "Mostrar" : "Ocultar";
            };

            passWrapper.Controls.Add(_txtPassword, 0, 0);
            passWrapper.Controls.Add(_btnTogglePassword, 1, 0);

            var passField = UITheme.CreateStackedField("Contraseña", passWrapper, required: true, height: 50);

            _cboBranch = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Regular)
            };
            var branchField = UITheme.CreateStackedField("Sucursal operativa", _cboBranch, required: true, height: 50);

            var btnRow = new TableLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 36,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(0, 4, 0, 0)
            };
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68f));
            btnRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32f));

            _btnLogin = UITheme.CreatePrimaryButton("Entrar al Sistema", 200, 32, _toolTip, "Autenticarse y abrir el panel operativo");
            _btnLogin.Dock = DockStyle.Fill;
            _btnLogin.Margin = new Padding(0, 0, 6, 0);
            _btnLogin.Click += (_, _) => PerformLogin();

            _btnExit = UITheme.CreateSecondaryButton("Salir", 100, 32);
            _btnExit.Dock = DockStyle.Fill;
            _btnExit.Margin = new Padding(0);
            _btnExit.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

            btnRow.Controls.Add(_btnLogin, 0, 0);
            btnRow.Controls.Add(_btnExit, 1, 0);

            var actionsHost = new Panel { Dock = DockStyle.Fill };
            actionsHost.Controls.Add(btnRow);

            layout.Controls.Add(_errorBanner, 0, 0);
            layout.Controls.Add(userField, 0, 1);
            layout.Controls.Add(passField, 0, 2);
            layout.Controls.Add(branchField, 0, 3);
            layout.Controls.Add(actionsHost, 0, 4);

            body.Controls.Add(layout);
            return card;
        }

        private Panel BuildQuickProfilesCard()
        {
            var card = UITheme.CreateCard(
                "Acceso Rápido por Perfil (Pruebas de Roles)",
                out var body,
                bodyPadding: new Padding(10, 8, 10, 8));

            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                BackColor = Color.Transparent
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));

            grid.Controls.Add(
                CreateQuickRoleButton(
                    "Administrador (admin_roberto)",
                    "Control total, bajas técnicas, personal y parámetros del sistema.",
                    () => ExecuteDemoLogin("admin_roberto", "Admin2026*", 1)), 0, 0);

            grid.Controls.Add(
                CreateQuickRoleButton(
                    "Supervisor (sup_patricia)",
                    "Contratos, cancelaciones, ajustes de tarifa ±25% y reportes.",
                    () => ExecuteDemoLogin("sup_patricia", "Super2026*", 2)), 1, 0);

            grid.Controls.Add(
                CreateQuickRoleButton(
                    "Operador (op_hector)",
                    "Contratos de renta, devoluciones, clientes y taller.",
                    () => ExecuteDemoLogin("op_hector", "Opera2026*", 1)), 0, 1);

            grid.Controls.Add(
                CreateQuickRoleButton(
                    "Auditor Lectura (aud_ernesto)",
                    "Sólo consulta de reportes, bitácora y exportación CSV.",
                    () => ExecuteDemoLogin("aud_ernesto", "Audit2026*", 1)), 1, 1);

            body.Controls.Add(grid);
            return card;
        }

        private Button CreateQuickRoleButton(string text, string tooltip, Action onClick)
        {
            var btn = UITheme.CreateSecondaryButton(text, 200, 34, _toolTip, tooltip);
            btn.Dock = DockStyle.Fill;
            btn.Margin = new Padding(3);
            btn.Font = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            btn.TextAlign = ContentAlignment.MiddleCenter;
            btn.Click += (_, _) => onClick();
            return btn;
        }

        private void ShowInlineError(string message)
        {
            UITheme.UpdateBanner(_errorBanner, _lblErrorMessage, message, BannerKind.Danger);
            _errorBanner.Visible = true;
        }

        private void HideInlineError()
        {
            if (_errorBanner != null && _errorBanner.Visible)
                _errorBanner.Visible = false;
        }

        private void LoadBranches()
        {
            try
            {
                var dt = _authRepo.GetActiveBranchesForLogin();
                UITheme.BindCombo(_cboBranch, dt, "BranchName", "BranchId");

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
            HideInlineError();
            string username = _txtUsername.Text.Trim();
            string password = _txtPassword.Text;

            if (!ValidationHelper.IsNotEmpty(username))
            {
                ShowInlineError("Ingresa tu nombre de usuario para continuar.");
                _txtUsername.Focus();
                return;
            }

            int? branchId = _cboBranch.SelectedValue != null && int.TryParse(_cboBranch.SelectedValue.ToString(), out int bId)
                ? bId
                : null;

            try
            {
                Cursor = Cursors.WaitCursor;
                _btnLogin.Enabled = false;
                _btnLogin.Text = "Verificando acceso...";

                bool success = _authRepo.AuthenticateUser(username, password, branchId, out string errorMessage);

                if (success)
                {
                    DialogResult = DialogResult.OK;
                    Close();
                }
                else
                {
                    ShowInlineError(string.IsNullOrWhiteSpace(errorMessage)
                        ? "Usuario o contraseña incorrectos para la sucursal seleccionada."
                        : errorMessage);
                    _txtPassword.SelectAll();
                    _txtPassword.Focus();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Inicio de Sesión");
            }
            finally
            {
                Cursor = Cursors.Default;
                _btnLogin.Enabled = true;
                _btnLogin.Text = "Entrar al Sistema";
            }
        }

        private void ExecuteDemoLogin(string username, string password, int branchId)
        {
            _txtUsername.Text = username;
            _txtPassword.Text = password;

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
