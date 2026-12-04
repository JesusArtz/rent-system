using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using MachineryRentalSystem.Services;

namespace MachineryRentalSystem.Utils.Helpers
{
    public enum BannerKind
    {
        Info,
        Success,
        Warning,
        Danger,
        Neutral
    }

    /// <summary>
    /// Elemento para ComboBox que muestra una etiqueta clara en español al usuario
    /// mientras conserva el valor técnico exacto esperado por SQL Server.
    /// </summary>
    public sealed class ComboOption
    {
        public string Value { get; }
        public string Label { get; }

        public ComboOption(string value, string label)
        {
            Value = value;
            Label = label;
        }

        public override string ToString() => Label;
    }

    /// <summary>
    /// Sistema visual ejecutivo clásico en escala de grises (estilo JavaFX Modena / ERP de escritorio),
    /// sin adornos modernos ni franjas laterales, priorizando claridad operativa y baja fatiga visual.
    /// </summary>
    public static class UITheme
    {
        // Paleta Gris Ejecutivo Clásico (JavaFX Modena / Escritorio Corporativo)
        public static readonly Color SidebarBg = Color.FromArgb(225, 227, 230);       // #E1E3E6
        public static readonly Color SidebarSurface = Color.FromArgb(214, 217, 221);  // #D6D9DD
        public static readonly Color SidebarHover = Color.FromArgb(206, 210, 216);    // #CED2D8
        public static readonly Color SidebarActive = Color.FromArgb(195, 203, 213);   // #C3CBD5
        public static readonly Color SidebarText = Color.FromArgb(30, 34, 38);        // #1E2226
        public static readonly Color SidebarMuted = Color.FromArgb(84, 90, 98);       // #545A62
        public static readonly Color SidebarDisabled = Color.FromArgb(138, 144, 152); // #8A9098

        public static readonly Color HeaderDarkBg = Color.FromArgb(62, 70, 80);       // #3E4650
        public static readonly Color HeaderDarkHover = Color.FromArgb(50, 56, 64);    // #323840

        public static readonly Color CanvasBg = Color.FromArgb(236, 236, 236);        // #ECECEC
        public static readonly Color CardBg = Color.FromArgb(250, 250, 250);          // #FAFAFA
        public static readonly Color SubtleBg = Color.FromArgb(226, 228, 231);        // #E2E4E7
        public static readonly Color ReadOnlyBg = Color.FromArgb(232, 232, 232);      // #E8E8E8

        public static readonly Color BorderSubtle = Color.FromArgb(192, 196, 202);    // #C0C4CA
        public static readonly Color BorderStrong = Color.FromArgb(154, 160, 168);    // #9AA0A8

        public static readonly Color TextPrimary = Color.FromArgb(28, 30, 33);        // #1C1E21
        public static readonly Color TextSecondary = Color.FromArgb(74, 78, 84);      // #4A4E54
        public static readonly Color TextMuted = Color.FromArgb(110, 114, 120);       // #6E7278

        // Acentos ejecutivos sobrios y desaturados (sin colores SaaS saturados)
        public static readonly Color Primary = Color.FromArgb(68, 85, 102);           // #445566
        public static readonly Color PrimaryHover = Color.FromArgb(54, 68, 82);       // #364452
        public static readonly Color PrimaryTint = Color.FromArgb(228, 233, 238);     // #E4E9EE

        public static readonly Color Success = Color.FromArgb(55, 92, 74);            // #375C4A
        public static readonly Color SuccessHover = Color.FromArgb(44, 74, 59);       // #2C4A3B
        public static readonly Color SuccessTint = Color.FromArgb(229, 236, 232);     // #E5ECE8

        public static readonly Color Warning = Color.FromArgb(115, 88, 42);           // #73582A
        public static readonly Color WarningAccent = Color.FromArgb(128, 99, 50);     // #806332
        public static readonly Color WarningHover = Color.FromArgb(99, 75, 35);       // #634B23
        public static readonly Color WarningTint = Color.FromArgb(242, 238, 228);     // #F2EEE4

        public static readonly Color Danger = Color.FromArgb(138, 56, 56);            // #8A3838
        public static readonly Color DangerHover = Color.FromArgb(114, 44, 44);       // #722C2C
        public static readonly Color DangerTint = Color.FromArgb(242, 230, 230);      // #F2E6E6

        public static readonly Color AccentAmber = Color.FromArgb(95, 100, 107);      // #5F646B
        public static readonly Color AccentIndigo = Color.FromArgb(72, 82, 94);       // #48525E

        public static readonly Color SecondaryBg = Color.FromArgb(230, 230, 230);     // #E6E6E6
        public static readonly Color SecondaryHover = Color.FromArgb(216, 218, 222);  // #D8DADE

        // Tipografía de escritorio utilitaria y compacta
        public static Font FontPageTitle => new("Segoe UI", 11.5f, FontStyle.Bold);
        public static Font FontPageSubtitle => new("Segoe UI", 8.5f, FontStyle.Regular);
        public static Font FontCardTitle => new("Segoe UI", 9.25f, FontStyle.Bold);
        public static Font FontSectionHeader => new("Segoe UI", 8.25f, FontStyle.Bold);
        public static Font FontLabel => new("Segoe UI", 8.5f, FontStyle.Bold);
        public static Font FontBody => new("Segoe UI", 9f, FontStyle.Regular);
        public static Font FontBodyBold => new("Segoe UI", 9f, FontStyle.Bold);
        public static Font FontSmall => new("Segoe UI", 8.25f, FontStyle.Regular);
        public static Font FontKpiValue => new("Segoe UI", 15f, FontStyle.Bold);
        public static Font FontBadge => new("Segoe UI", 8f, FontStyle.Bold);

        /// <summary>
        /// Activa DoubleBuffered de forma segura para evitar parpadeo al redimensionar o desplazarse.
        /// </summary>
        public static void EnableDoubleBuffering(Control control)
        {
            if (control == null) return;
            try
            {
                var prop = typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);
                prop?.SetValue(control, true, null);
            }
            catch
            {
                // Ignorar en entornos donde la propiedad no esté disponible
            }
        }

        /// <summary>
        /// Configura estilo base de cualquier formulario del sistema y tecla Escape cuando se abre como ventana independiente.
        /// </summary>
        public static void ConfigureModuleForm(Form form, string windowTitle, Size size, Size minSize)
        {
            form.Text = windowTitle;
            form.Size = size;
            form.MinimumSize = minSize;
            form.StartPosition = FormStartPosition.CenterParent;
            form.Font = FontBody;
            form.BackColor = CanvasBg;
            form.KeyPreview = true;
            EnableDoubleBuffering(form);

            form.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Escape && form.TopLevel)
                {
                    form.Close();
                }
            };
        }

        /// <summary>
        /// Encabezado sobrio de barra gris clásica para cada módulo, compatible con modo embebido y modo ventana.
        /// </summary>
        public static Panel CreateModuleHeader(
            string title,
            string subtitle,
            string? badgeText = null,
            Color? badgeBackColor = null,
            Color? badgeForeColor = null)
        {
            _ = badgeBackColor;
            _ = badgeForeColor;

            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56,
                BackColor = SubtleBg,
                Padding = new Padding(16, 8, 16, 8)
            };

            header.Paint += (_, e) =>
            {
                using var pen = new Pen(BorderStrong, 1f);
                e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
            };

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                BackColor = Color.Transparent
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22f));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18f));

            var lblTitle = new Label
            {
                Text = title,
                ForeColor = TextPrimary,
                Font = FontPageTitle,
                AutoSize = true,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };

            var lblSubtitle = new Label
            {
                Text = subtitle,
                ForeColor = TextSecondary,
                Font = FontPageSubtitle,
                AutoSize = true,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };

            layout.Controls.Add(lblTitle, 0, 0);
            layout.Controls.Add(lblSubtitle, 0, 1);

            if (!string.IsNullOrWhiteSpace(badgeText))
            {
                var badge = new Label
                {
                    Text = $" {badgeText} ",
                    BackColor = CardBg,
                    ForeColor = TextSecondary,
                    Font = FontBadge,
                    BorderStyle = BorderStyle.FixedSingle,
                    AutoSize = true,
                    Padding = new Padding(5, 3, 5, 3),
                    Anchor = AnchorStyles.Right,
                    Margin = new Padding(12, 6, 0, 0)
                };
                layout.Controls.Add(badge, 1, 0);
                layout.SetRowSpan(badge, 2);
            }

            header.Controls.Add(layout);
            return header;
        }

        /// <summary>
        /// Crea un panel contenedor clásico con borde gris de 1px y barra de título gris plana (sin franjas de color).
        /// </summary>
        public static Panel CreateCard(
            string? title,
            out Panel bodyPanel,
            string? subtitle = null,
            Color? accentColor = null,
            Padding? bodyPadding = null)
        {
            _ = accentColor;

            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = CardBg,
                Padding = new Padding(1)
            };

            card.Paint += (_, e) =>
            {
                using var pen = new Pen(BorderSubtle, 1f);
                e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            };

            bodyPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = CardBg,
                Padding = bodyPadding ?? new Padding(12, 8, 12, 10)
            };

            card.Controls.Add(bodyPanel);

            if (!string.IsNullOrWhiteSpace(title))
            {
                int headerHeight = string.IsNullOrWhiteSpace(subtitle) ? 32 : 46;
                var cardHeader = new Panel
                {
                    Dock = DockStyle.Top,
                    Height = headerHeight,
                    BackColor = SubtleBg,
                    Padding = new Padding(10, 6, 10, 5)
                };

                cardHeader.Paint += (_, e) =>
                {
                    using var pen = new Pen(BorderSubtle, 1f);
                    e.Graphics.DrawLine(pen, 0, cardHeader.Height - 1, cardHeader.Width, cardHeader.Height - 1);
                };

                var lblTitle = new Label
                {
                    Text = title,
                    ForeColor = TextPrimary,
                    Font = FontCardTitle,
                    Dock = DockStyle.Top,
                    Height = 19,
                    AutoEllipsis = true
                };

                if (!string.IsNullOrWhiteSpace(subtitle))
                {
                    var lblSub = new Label
                    {
                        Text = subtitle,
                        ForeColor = TextSecondary,
                        Font = FontSmall,
                        Dock = DockStyle.Top,
                        Height = 16,
                        AutoEllipsis = true
                    };
                    cardHeader.Controls.Add(lblSub);
                }

                cardHeader.Controls.Add(lblTitle);
                card.Controls.Add(cardHeader);
            }

            return card;
        }

        /// <summary>
        /// Crea un cuadro de indicador KPI clásico con borde sólido de 1px (sin franja lateral de color).
        /// </summary>
        public static Panel CreateKpiCard(
            string title,
            string defaultValue,
            string helperText,
            Color accentColor,
            out Label valueLabel,
            out Label helperLabel,
            Action? onClick = null)
        {
            _ = accentColor;

            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Margin = new Padding(4, 2, 4, 2),
                Padding = new Padding(1),
                Cursor = onClick != null ? Cursors.Hand : Cursors.Default
            };

            Color borderColor = BorderSubtle;
            card.Paint += (_, e) =>
            {
                using var pen = new Pen(borderColor, 1f);
                e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            };

            var content = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = Color.White,
                Padding = new Padding(12, 8, 10, 8),
                Cursor = onClick != null ? Cursors.Hand : Cursors.Default
            };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 19f));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 18f));

            var lblTitle = new Label
            {
                Text = title,
                ForeColor = TextSecondary,
                Font = FontLabel,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                Cursor = onClick != null ? Cursors.Hand : Cursors.Default
            };

            valueLabel = new Label
            {
                Text = defaultValue,
                ForeColor = TextPrimary,
                Font = FontKpiValue,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                Cursor = onClick != null ? Cursors.Hand : Cursors.Default
            };

            helperLabel = new Label
            {
                Text = helperText,
                ForeColor = onClick != null ? Primary : TextMuted,
                Font = FontSmall,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                Cursor = onClick != null ? Cursors.Hand : Cursors.Default
            };

            content.Controls.Add(lblTitle, 0, 0);
            content.Controls.Add(valueLabel, 0, 1);
            content.Controls.Add(helperLabel, 0, 2);

            card.Controls.Add(content);

            if (onClick != null)
            {
                void SetHover(bool hovering)
                {
                    Color bg = hovering ? PrimaryTint : Color.White;
                    borderColor = hovering ? BorderStrong : BorderSubtle;
                    card.BackColor = bg;
                    content.BackColor = bg;
                    card.Invalidate();
                }

                Control[] targets = { card, content, lblTitle, valueLabel, helperLabel };
                foreach (var target in targets)
                {
                    target.Click += (_, _) => onClick();
                    target.MouseEnter += (_, _) => SetHover(true);
                    target.MouseLeave += (_, _) => SetHover(false);
                }
            }

            return card;
        }

        private static (Color Back, Color Border, Color Fore) ResolveBannerPalette(BannerKind kind)
        {
            return kind switch
            {
                BannerKind.Success => (SuccessTint, Color.FromArgb(164, 186, 174), Success),
                BannerKind.Warning => (WarningTint, Color.FromArgb(196, 181, 150), Warning),
                BannerKind.Danger => (DangerTint, Color.FromArgb(204, 162, 162), Danger),
                BannerKind.Info => (PrimaryTint, Color.FromArgb(168, 179, 191), Primary),
                _ => (SubtleBg, BorderSubtle, TextSecondary)
            };
        }

        /// <summary>
        /// Crea una barra contextual plana con borde sólido de 1px (sin franja lateral).
        /// </summary>
        public static Panel CreateBanner(string message, BannerKind kind, out Label messageLabel, int height = 34)
        {
            var (bg, border, fg) = ResolveBannerPalette(kind);

            var banner = new Panel
            {
                Dock = DockStyle.Top,
                Height = height,
                BackColor = bg,
                Tag = border,
                Padding = new Padding(1),
                Margin = new Padding(0, 0, 0, 6)
            };

            banner.Paint += (_, e) =>
            {
                Color penColor = banner.Tag is Color c ? c : BorderSubtle;
                using var pen = new Pen(penColor, 1f);
                e.Graphics.DrawRectangle(pen, 0, 0, banner.Width - 1, banner.Height - 1);
            };

            messageLabel = new Label
            {
                Text = message,
                ForeColor = fg,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Dock = DockStyle.Fill,
                Padding = new Padding(10, 3, 10, 3),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };

            banner.Controls.Add(messageLabel);
            return banner;
        }

        /// <summary>
        /// Actualiza el mensaje y el estilo sobrio de un banner contextual ya creado.
        /// </summary>
        public static void UpdateBanner(Panel? bannerPanel, Label? messageLabel, string message, BannerKind kind)
        {
            if (bannerPanel == null || messageLabel == null) return;
            var (bg, border, fg) = ResolveBannerPalette(kind);
            bannerPanel.BackColor = bg;
            bannerPanel.Tag = border;
            messageLabel.ForeColor = fg;
            messageLabel.Text = message;
            bannerPanel.Invalidate();
        }

        /// <summary>
        /// Inserta un aviso claro en la parte superior del formulario si el usuario tiene perfil de Sólo Lectura.
        /// </summary>
        public static Panel? CreateReadOnlyNoticeBanner()
        {
            if (!PermissionGuardService.IsReadOnly()) return null;

            return CreateBanner(
                "[Sólo Lectura] Puedes consultar, filtrar y exportar a CSV; las acciones de modificación están deshabilitadas para tu rol.",
                BannerKind.Warning,
                out _,
                height: 32);
        }

        /// <summary>
        /// Crea un indicador claro del estado de edición ("Nuevo registro" vs "Editando registro").
        /// </summary>
        public static Panel CreateEditorModeBanner(out Label badgeLabel)
        {
            return CreateBanner("[Nuevo registro] Completa los campos obligatorios (*) y guarda.", BannerKind.Info, out badgeLabel, height: 30);
        }

        public static void SetEditorMode(Panel bannerPanel, Label badgeLabel, bool isNew, string? recordLabel = null)
        {
            if (isNew)
            {
                UpdateBanner(
                    bannerPanel,
                    badgeLabel,
                    "[Nuevo registro] Completa los campos obligatorios (*) y guarda.",
                    BannerKind.Info);
            }
            else
            {
                string text = string.IsNullOrWhiteSpace(recordLabel)
                    ? "[Editando] Registro seleccionado — Usa 'Nuevo' para crear uno distinto."
                    : $"[Editando] {recordLabel}";
                UpdateBanner(bannerPanel, badgeLabel, text, BannerKind.Warning);
            }
        }

        /// <summary>
        /// Separador visual sobrio de subsección dentro de formularios extensos.
        /// </summary>
        public static Panel CreateSectionDivider(string title)
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                Height = 24,
                Margin = new Padding(0, 6, 0, 2)
            };

            panel.Paint += (_, e) =>
            {
                using var pen = new Pen(BorderSubtle, 1f);
                e.Graphics.DrawLine(pen, 0, panel.Height - 2, panel.Width, panel.Height - 2);
            };

            var lbl = new Label
            {
                Text = title,
                ForeColor = TextPrimary,
                Font = FontSectionHeader,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.BottomLeft,
                Padding = new Padding(0, 0, 0, 3)
            };
            panel.Controls.Add(lbl);
            return panel;
        }

        public static Button CreatePrimaryButton(string text, int width = 140, int height = 32, ToolTip? tip = null, string? tooltip = null)
            => CreateStyledButton(text, Primary, PrimaryHover, Color.FromArgb(46, 58, 70), Color.White, width, height, tip, tooltip);

        public static Button CreateSuccessButton(string text, int width = 140, int height = 32, ToolTip? tip = null, string? tooltip = null)
            => CreateStyledButton(text, Color.FromArgb(63, 82, 75), Color.FromArgb(50, 66, 60), Color.FromArgb(42, 56, 51), Color.White, width, height, tip, tooltip);

        public static Button CreateWarningButton(string text, int width = 140, int height = 32, ToolTip? tip = null, string? tooltip = null)
            => CreateStyledButton(text, Color.FromArgb(229, 227, 221), Color.FromArgb(217, 214, 205), Color.FromArgb(156, 150, 137), Color.FromArgb(66, 56, 36), width, height, tip, tooltip);

        public static Button CreateDangerButton(string text, int width = 140, int height = 32, ToolTip? tip = null, string? tooltip = null)
            => CreateStyledButton(text, Color.FromArgb(239, 229, 229), Color.FromArgb(230, 213, 213), Color.FromArgb(179, 140, 140), Color.FromArgb(125, 43, 43), width, height, tip, tooltip);

        public static Button CreateDarkButton(string text, int width = 140, int height = 32, ToolTip? tip = null, string? tooltip = null)
            => CreateStyledButton(text, HeaderDarkBg, HeaderDarkHover, Color.FromArgb(42, 48, 55), Color.White, width, height, tip, tooltip);

        public static Button CreateSecondaryButton(string text, int width = 130, int height = 32, ToolTip? tip = null, string? tooltip = null)
        {
            var btn = new Button
            {
                Text = text,
                Width = width,
                Height = height,
                BackColor = SecondaryBg,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                Cursor = Cursors.Hand,
                Margin = new Padding(3),
                AutoEllipsis = true
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = BorderStrong;
            btn.FlatAppearance.MouseOverBackColor = SecondaryHover;
            btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(202, 206, 212);
            if (tip != null && !string.IsNullOrWhiteSpace(tooltip))
                tip.SetToolTip(btn, tooltip);
            return btn;
        }

        private static Button CreateStyledButton(
            string text,
            Color backColor,
            Color hoverColor,
            Color borderColor,
            Color foreColor,
            int width,
            int height,
            ToolTip? tip,
            string? tooltip)
        {
            var btn = new Button
            {
                Text = text,
                Width = width,
                Height = height,
                BackColor = backColor,
                ForeColor = foreColor,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(3),
                AutoEllipsis = true
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = borderColor;
            btn.FlatAppearance.MouseOverBackColor = hoverColor;
            btn.FlatAppearance.MouseDownBackColor = borderColor;
            if (tip != null && !string.IsNullOrWhiteSpace(tooltip))
                tip.SetToolTip(btn, tooltip);
            return btn;
        }

        /// <summary>
        /// Crea una cuadrícula responsiva de botones de acción que nunca recorta texto ni botones.
        /// </summary>
        public static TableLayoutPanel CreateActionGrid(int columns, params Button[] buttons)
        {
            int rows = (int)Math.Ceiling(buttons.Length / (double)columns);
            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = columns,
                RowCount = rows,
                Height = rows * 38 + 8,
                Padding = new Padding(0, 4, 0, 4),
                BackColor = Color.Transparent
            };

            for (int c = 0; c < columns; c++)
                grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / columns));
            for (int r = 0; r < rows; r++)
                grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));

            for (int i = 0; i < buttons.Length; i++)
            {
                var btn = buttons[i];
                btn.Dock = DockStyle.Fill;
                btn.Margin = new Padding(3);
                grid.Controls.Add(btn, i % columns, i / columns);
            }

            if (buttons.Length % columns != 0 && buttons.Length > 0)
            {
                int remainingSpan = columns - (buttons.Length % columns) + 1;
                grid.SetColumnSpan(buttons[buttons.Length - 1], remainingSpan);
            }

            return grid;
        }

        public static Label CreateFieldLabel(string text, bool required = false)
        {
            return new Label
            {
                Text = required ? $"{text} *" : text,
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = FontLabel,
                ForeColor = required ? TextPrimary : TextSecondary,
                Margin = new Padding(2, 4, 6, 2)
            };
        }

        /// <summary>
        /// Crea un bloque vertical limpio con etiqueta arriba y control debajo.
        /// </summary>
        public static Panel CreateStackedField(string labelText, Control inputControl, bool required = false, int height = 50)
        {
            var wrapper = new Panel
            {
                Dock = DockStyle.Fill,
                Height = height,
                Margin = new Padding(4, 2, 4, 2),
                BackColor = Color.Transparent
            };

            var lbl = new Label
            {
                Text = required ? $"{labelText} *" : labelText,
                Dock = DockStyle.Top,
                Height = 17,
                Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
                ForeColor = required ? TextPrimary : TextSecondary,
                AutoEllipsis = true
            };

            inputControl.Dock = DockStyle.Top;
            if (inputControl is TextBox or ComboBox or NumericUpDown or DateTimePicker)
            {
                inputControl.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            }

            wrapper.Controls.Add(inputControl);
            wrapper.Controls.Add(lbl);
            return wrapper;
        }

        public static TextBox CreateSearchBox(string placeholder, int width = 230)
        {
            return new TextBox
            {
                Width = width,
                PlaceholderText = placeholder,
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                Margin = new Padding(3, 4, 6, 4)
            };
        }

        /// <summary>
        /// Crea un SplitContainer seguro en .NET WinForms: evita InvalidOperationException por SplitterDistance
        /// antes del layout inicial y mantiene proporciones óptimas tanto en ventana como embebido en el Dashboard.
        /// </summary>
        public static SplitContainer CreateSplitContainer(
            Orientation orientation,
            int initialDistance,
            FixedPanel fixedPanel = FixedPanel.None,
            int fixedPanel2Size = 0,
            double panel1Ratio = 0.0,
            Color? backColor = null)
        {
            var split = new SplitContainer
            {
                Size = new Size(1200, 800),
                Dock = DockStyle.Fill,
                Orientation = orientation,
                SplitterWidth = 7,
                FixedPanel = fixedPanel,
                BackColor = backColor ?? CanvasBg
            };

            int initialTotal = orientation == Orientation.Vertical ? split.Width : split.Height;
            int minDist = split.Panel1MinSize;
            int maxDist = Math.Max(minDist, initialTotal - split.Panel2MinSize - split.SplitterWidth);
            split.SplitterDistance = Math.Clamp(initialDistance, minDist, maxDist);

            bool appliedAfterResize = false;
            split.Resize += (_, _) =>
            {
                if (appliedAfterResize) return;
                int total = orientation == Orientation.Vertical ? split.Width : split.Height;
                if (total < 300) return;

                int target = initialDistance;
                if (fixedPanel == FixedPanel.Panel2 && fixedPanel2Size > 0)
                    target = total - fixedPanel2Size - split.SplitterWidth;
                else if (panel1Ratio > 0.1 && panel1Ratio < 0.9)
                    target = (int)(total * panel1Ratio);

                int min = split.Panel1MinSize;
                int max = Math.Max(min, total - split.Panel2MinSize - split.SplitterWidth);
                split.SplitterDistance = Math.Clamp(target, min, max);
                appliedAfterResize = true;
            };

            return split;
        }

        /// <summary>
        /// Vincula un ComboBox configurando DisplayMember y ValueMember antes de DataSource
        /// para evitar eventos prematuros con DataRowView como SelectedValue en Windows Forms.
        /// </summary>
        public static void BindCombo(ComboBox combo, object dataSource, string displayMember, string valueMember)
        {
            combo.DisplayMember = displayMember;
            combo.ValueMember = valueMember;
            combo.DataSource = dataSource;
        }

        public static Panel CreateGridFooter(out Label countLabel, string initialText = "Cargando registros...")
        {
            var footer = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 26,
                BackColor = SubtleBg,
                Padding = new Padding(8, 3, 8, 3)
            };

            footer.Paint += (_, e) =>
            {
                using var pen = new Pen(BorderSubtle, 1f);
                e.Graphics.DrawLine(pen, 0, 0, footer.Width, 0);
            };

            countLabel = new Label
            {
                Text = initialText,
                Dock = DockStyle.Fill,
                Font = FontSmall,
                ForeColor = TextSecondary,
                TextAlign = ContentAlignment.MiddleLeft
            };

            footer.Controls.Add(countLabel);
            return footer;
        }

        public static void UpdateGridCount(Label countLabel, int rowCount, string singular = "registro", string plural = "registros")
        {
            if (rowCount <= 0)
            {
                countLabel.Text = $"Sin {plural} con los filtros actuales.";
                countLabel.ForeColor = TextMuted;
            }
            else if (rowCount == 1)
            {
                countLabel.Text = $"Mostrando 1 {singular}.";
                countLabel.ForeColor = TextSecondary;
            }
            else
            {
                countLabel.Text = $"Mostrando {rowCount:N0} {plural}.";
                countLabel.ForeColor = TextSecondary;
            }
        }

        public static string GetSelectedComboValue(ComboBox combo, string fallback = "")
        {
            if (combo.SelectedItem is ComboOption opt)
                return opt.Value;
            return combo.SelectedItem?.ToString() ?? fallback;
        }

        public static void SelectComboOptionByValue(ComboBox combo, string? value)
        {
            if (combo.Items.Count == 0) return;
            if (!string.IsNullOrWhiteSpace(value))
            {
                for (int i = 0; i < combo.Items.Count; i++)
                {
                    if (combo.Items[i] is ComboOption opt &&
                        string.Equals(opt.Value, value, StringComparison.OrdinalIgnoreCase))
                    {
                        combo.SelectedIndex = i;
                        return;
                    }
                    if (string.Equals(combo.Items[i]?.ToString(), value, StringComparison.OrdinalIgnoreCase))
                    {
                        combo.SelectedIndex = i;
                        return;
                    }
                }
            }
            combo.SelectedIndex = 0;
        }

        // Traductores amigables de códigos técnicos de BD a español claro para la interfaz
        public static string TranslateStatus(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "—";
            return raw.Trim() switch
            {
                "Active" => "Activo",
                "Draft" => "Borrador",
                "Completed" => "Completado",
                "Cancelled" => "Cancelado",
                "Overdue" => "Vencido",
                "Pending" => "Pendiente",
                "Approved" => "Aprobada",
                "Received" => "Recibida",
                "Open" => "Abierta",
                "InProgress" => "En Proceso",
                "ApprovedClean" => "Aprobada sin cargos",
                "ApprovedWithCharges" => "Aprobada con recargos",
                "RequiresMaintenance" => "Requiere taller",
                "AVAILABLE" => "Disponible en patio",
                "RENTED" => "En renta",
                "MAINT_PREV" => "Mtto. preventivo",
                "MAINT_CORR" => "Mtto. correctivo",
                "DECOMMISSIONED" => "Baja técnica",
                "Company" => "Persona Moral",
                "Individual" => "Persona Física",
                _ => raw
            };
        }

        public static string TranslateRole(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "—";
            return raw.Trim() switch
            {
                "Role_Admin" => "Administrador",
                "Role_Supervisor" => "Supervisor",
                "Role_Operator" => "Operador",
                "Role_ReadOnly" => "Auditor (Lectura)",
                _ => raw
            };
        }

        public static string TranslateItemType(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "—";
            return raw.Trim() switch
            {
                "SparePart" => "Refacción",
                "LubricantLiters" => "Lubricante / Fluido",
                "LaborHours" => "Mano de obra",
                "ExternalService" => "Servicio externo",
                _ => raw
            };
        }

        public static string TranslateOperation(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "—";
            return raw.Trim().ToUpperInvariant() switch
            {
                "INSERT" => "Alta",
                "UPDATE" => "Actualización",
                "DELETE" => "Eliminación",
                "ADJUSTMENT" => "Ajuste / Baja",
                "CANCELLATION" => "Cancelación",
                _ => raw
            };
        }

        public static string TranslateTable(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "—";
            return raw.Trim() switch
            {
                "MachineryModels" => "Modelos de Maquinaria",
                "Customers" => "Clientes",
                "MachineryUnits" => "Unidades de Flota",
                "RentalContractHeaders" => "Contratos de Renta",
                "MaintenanceOrderHeaders" => "Órdenes de Taller",
                "PurchaseOrderHeaders" => "Órdenes de Compra",
                "SystemConfigurations" => "Parámetros del Sistema",
                "Employees" => "Personal",
                _ => raw
            };
        }
    }
}
