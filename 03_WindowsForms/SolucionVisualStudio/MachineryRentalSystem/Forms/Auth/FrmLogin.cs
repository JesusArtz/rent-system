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
    /// Diseño en dos columnas: perfiles de acceso rápido a la izquierda y credenciales a la derecha.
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
            Text = "Iniciar Sesión — Machinery Rental";
            Size = new Size(880, 560);
            MinimumSize = new Size(840, 540);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Font = UITheme.FontBody;
            BackColor = UITheme.CardBg;
            UITheme.EnableDoubleBuffering(this);

            var rootLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 390f));
            rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            rootLayout.Controls.Add(BuildLeftBrandAndProfilesPanel(), 0, 0);
            rootLayout.Controls.Add(BuildRightCredentialsPanel(), 1, 0);

            Controls.Add(rootLayout);

            AcceptButton = _btnLogin;
            CancelButton = _btnExit;
        }

        private Panel BuildLeftBrandAndProfilesPanel()
        {
            var left = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.SidebarBg,
                Padding = new Padding(26, 26, 26, 22)
            };

            var stack = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 6,
                BackColor = Color.Transparent
            };
            stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 24f));  // Tag
            stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));  // Brand title
            stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 42f));  // Description
            stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 28f));  // Section label
            stack.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));  // 4 quick role cards
            stack.RowStyles.Add(new RowStyle(SizeType.Absolute, 26f));  // Footer note

            var lblTag = new Label
            {
                Text = "PANEL OPERATIVO INTERNO",
                ForeColor = UITheme.AccentAmber,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.BottomLeft
            };

            var lblBrand = new Label
            {
                Text = "Machinery Rental",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 18f, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };

            var lblDesc = new Label
            {
                Text = "Gestión integral de flota pesada y ligera, contratos de renta, inspecciones y taller.",
                ForeColor = UITheme.SidebarMuted,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.TopLeft
            };

            var lblQuickTitle = new Label
            {
                Text = "ACCESO RÁPIDO POR PERFIL (1 CLIC)",
                ForeColor = UITheme.SidebarMuted,
                Font = new Font("Segoe UI", 7.75f, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.BottomLeft,
                Padding = new Padding(0, 0, 0, 4)
            };

            var cardsTable = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 4, 0, 4)
            };
            cardsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            for (int i = 0; i < 4; i++)
                cardsTable.RowStyles.Add(new RowStyle(SizeType.Percent, 25f));

            cardsTable.Controls.Add(
                CreateProfileCard(
                    "Administrador General",
                    "admin_roberto · Control total, bajas y configuración",
                    UITheme.AccentIndigo,
                    () => ExecuteDemoLogin("admin_roberto", "Admin2026*", 1)), 0, 0);

            cardsTable.Controls.Add(
                CreateProfileCard(
                    "Supervisor de Sucursal",
                    "sup_patricia · Contratos, cancelaciones y ajustes ±25%",
                    UITheme.Primary,
                    () => ExecuteDemoLogin("sup_patricia", "Super2026*", 2)), 0, 1);

            cardsTable.Controls.Add(
                CreateProfileCard(
                    "Operador de Mostrador y Patio",
                    "op_hector · Rentas, devoluciones, clientes y taller",
                    UITheme.Success,
                    () => ExecuteDemoLogin("op_hector", "Opera2026*", 1)), 0, 2);

            cardsTable.Controls.Add(
                CreateProfileCard(
                    "Auditor (Sólo Lectura)",
                    "aud_ernesto · Reportes, bitácoras y exportación CSV",
                    UITheme.SidebarMuted,
                    () => ExecuteDemoLogin("aud_ernesto", "Audit2026*", 1)), 0, 3);

            var lblFooter = new Label
            {
                Text = "Sistema Métrico SI (kg, m, L, km, h) · Moneda MXN",
                ForeColor = UITheme.SidebarDisabled,
                Font = new Font("Segoe UI", 7.75f, FontStyle.Regular),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.BottomLeft
            };

            stack.Controls.Add(lblTag, 0, 0);
            stack.Controls.Add(lblBrand, 0, 1);
            stack.Controls.Add(lblDesc, 0, 2);
            stack.Controls.Add(lblQuickTitle, 0, 3);
            stack.Controls.Add(cardsTable, 0, 4);
            stack.Controls.Add(lblFooter, 0, 5);

            left.Controls.Add(stack);
            return left;
        }

        private Panel CreateProfileCard(string roleTitle, string description, Color accentColor, Action onClick)
        {
            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.SidebarSurface,
                Margin = new Padding(0, 4, 0, 4),
                Cursor = Cursors.Hand
            };

            var stripe = new Panel
            {
                Dock = DockStyle.Left,
                Width = 4,
                BackColor = accentColor,
                Cursor = Cursors.Hand
            };

            var inner = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                BackColor = UITheme.SidebarSurface,
                Padding = new Padding(12, 8, 10, 8),
                Cursor = Cursors.Hand
            };
            inner.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            inner.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 22f));
            inner.RowStyles.Add(new RowStyle(SizeType.Percent, 52f));
            inner.RowStyles.Add(new RowStyle(SizeType.Percent, 48f));

            var lblTitle = new Label
            {
                Text = roleTitle,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.BottomLeft,
                AutoEllipsis = true,
                Cursor = Cursors.Hand
            };

            var lblSub = new Label
            {
                Text = description,
                ForeColor = UITheme.SidebarMuted,
                Font = new Font("Segoe UI", 7.75f, FontStyle.Regular),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.TopLeft,
                AutoEllipsis = true,
                Cursor = Cursors.Hand
            };

            var lblArrow = new Label
            {
                Text = "→",
                ForeColor = UITheme.SidebarMuted,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                Cursor = Cursors.Hand
            };

            inner.Controls.Add(lblTitle, 0, 0);
            inner.Controls.Add(lblSub, 0, 1);
            inner.Controls.Add(lblArrow, 1, 0);
            inner.SetRowSpan(lblArrow, 2);

            card.Controls.Add(inner);
            card.Controls.Add(stripe);

            void SetHover(bool hover)
            {
                Color bg = hover ? UITheme.SidebarHover : UITheme.SidebarSurface;
                card.BackColor = bg;
                inner.BackColor = bg;
                lblArrow.ForeColor = hover ? UITheme.AccentAmber : UITheme.SidebarMuted;
            }

            Control[] targets = { card, stripe, inner, lblTitle, lblSub, lblArrow };
            foreach (var c in targets)
            {
                c.Click += (_, _) => onClick();
                c.MouseEnter += (_, _) => SetHover(true);
                c.MouseLeave += (_, _) => SetHover(false);
            }

            _toolTip.SetToolTip(card, $"Iniciar sesión automáticamente como {roleTitle}");
            return card;
        }

        private Panel BuildRightCredentialsPanel()
        {
            var right = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = UITheme.CardBg,
                Padding = new Padding(38, 34, 38, 28)
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 9,
                BackColor = Color.Transparent
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));  // Title
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));  // Subtitle
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48f));  // Inline Error Banner
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 64f));  // Username
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 64f));  // Password
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 64f));  // Branch
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18f));  // Spacer
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));  // Login button
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));  // Bottom actions

            var lblTitle = new Label
            {
                Text = "Iniciar Sesión",
                ForeColor = UITheme.TextPrimary,
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };

            var lblSubtitle = new Label
            {
                Text = "Ingresa tus credenciales corporativas y elige tu sucursal operativa.",
                ForeColor = UITheme.TextSecondary,
                Font = UITheme.FontPageSubtitle,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.TopLeft
            };

            _errorBanner = UITheme.CreateBanner(string.Empty, BannerKind.Danger, out _lblErrorMessage, height: 40);
            _errorBanner.Dock = DockStyle.Fill;
            _errorBanner.Visible = false;

            // Usuario
            _txtUsername = new TextBox
            {
                Font = new Font("Segoe UI", 10.5f, FontStyle.Regular),
                PlaceholderText = "Ej. admin_roberto",
                Text = "admin_roberto"
            };
            _txtUsername.TextChanged += (_, _) => HideInlineError();
            var userField = UITheme.CreateStackedField("Usuario", _txtUsername, required: true, height: 58);

            // Contraseña con botón mostrar/ocultar
            var passWrapper = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 32,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            passWrapper.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            passWrapper.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82f));

            _txtPassword = new TextBox
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Regular),
                UseSystemPasswordChar = true,
                PlaceholderText = "Ingresa tu contraseña",
                Text = "Admin2026*"
            };
            _txtPassword.TextChanged += (_, _) => HideInlineError();
            _txtPassword.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) PerformLogin(); };

            _btnTogglePassword = UITheme.CreateSecondaryButton("Mostrar", 76, 26, _toolTip, "Mostrar u ocultar la contraseña");
            _btnTogglePassword.Dock = DockStyle.Fill;
            _btnTogglePassword.Margin = new Padding(6, 0, 0, 0);
            _btnTogglePassword.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
            _btnTogglePassword.Click += (_, _) =>
            {
                _txtPassword.UseSystemPasswordChar = !_txtPassword.UseSystemPasswordChar;
                _btnTogglePassword.Text = _txtPassword.UseSystemPasswordChar ? "Mostrar" : "Ocultar";
            };

            passWrapper.Controls.Add(_txtPassword, 0, 0);
            passWrapper.Controls.Add(_btnTogglePassword, 1, 0);

            var passField = UITheme.CreateStackedField("Contraseña", passWrapper, required: true, height: 58);

            // Sucursal
            _cboBranch = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10f, FontStyle.Regular)
            };
            var branchField = UITheme.CreateStackedField("Sucursal operativa", _cboBranch, required: true, height: 58);

            // Botón principal
            _btnLogin = UITheme.CreatePrimaryButton("Entrar al Panel", 200, 40, _toolTip, "Autenticarse y abrir el panel operativo");
            _btnLogin.Dock = DockStyle.Fill;
            _btnLogin.Font = new Font("Segoe UI", 10.25f, FontStyle.Bold);
            _btnLogin.Margin = new Padding(0);
            _btnLogin.Click += (_, _) => PerformLogin();

            // Fila inferior
            var bottomRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(0, 12, 0, 0)
            };
            bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110f));

            var lblHint = new Label
            {
                Text = "Tip: También puedes hacer clic en cualquier perfil de la izquierda para probar los permisos de cada rol.",
                ForeColor = UITheme.TextMuted,
                Font = UITheme.FontSmall,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.BottomLeft
            };

            _btnExit = UITheme.CreateSecondaryButton("Salir", 100, 34);
            _btnExit.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            _btnExit.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

            bottomRow.Controls.Add(lblHint, 0, 0);
            bottomRow.Controls.Add(_btnExit, 1, 0);

            layout.Controls.Add(lblTitle, 0, 0);
            layout.Controls.Add(lblSubtitle, 0, 1);
            layout.Controls.Add(_errorBanner, 0, 2);
            layout.Controls.Add(userField, 0, 3);
            layout.Controls.Add(passField, 0, 4);
            layout.Controls.Add(branchField, 0, 5);
            layout.Controls.Add(new Panel { Dock = DockStyle.Fill }, 0, 6);
            layout.Controls.Add(_btnLogin, 0, 7);
            layout.Controls.Add(bottomRow, 0, 8);

            right.Controls.Add(layout);
            return right;
        }

        private void ShowInlineError(string message)
        {
            _lblErrorMessage.Text = message;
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
                _btnLogin.Text = "Entrar al Panel";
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
