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
    /// Sistema de diseño unificado y constructores de componentes modernos para el panel interno.
    /// Diseñado para escalado High-DPI, jerarquía visual clara y lenguaje orientado a tareas.
    /// </summary>
    public static class UITheme
    {
        // Paleta Industrial Moderna (Slate + Cobalto + Ámbar de Obra)
        public static readonly Color SidebarBg = Color.FromArgb(15, 23, 42);          // #0F172A
        public static readonly Color SidebarSurface = Color.FromArgb(22, 33, 54);     // #162136
        public static readonly Color SidebarHover = Color.FromArgb(30, 41, 59);       // #1E293B
        public static readonly Color SidebarActive = Color.FromArgb(30, 52, 92);      // #1E345C
        public static readonly Color SidebarText = Color.FromArgb(241, 245, 249);     // #F1F5F9
        public static readonly Color SidebarMuted = Color.FromArgb(148, 163, 184);    // #94A3B8
        public static readonly Color SidebarDisabled = Color.FromArgb(100, 116, 139); // #64748B

        public static readonly Color CanvasBg = Color.FromArgb(241, 245, 249);        // #F1F5F9
        public static readonly Color CardBg = Color.White;
        public static readonly Color SubtleBg = Color.FromArgb(248, 250, 252);        // #F8FAFC
        public static readonly Color ReadOnlyBg = Color.FromArgb(241, 245, 249);      // #F1F5F9

        public static readonly Color BorderSubtle = Color.FromArgb(226, 232, 240);    // #E2E8F0
        public static readonly Color BorderStrong = Color.FromArgb(203, 213, 225);    // #CBD5E1

        public static readonly Color TextPrimary = Color.FromArgb(15, 23, 42);        // #0F172A
        public static readonly Color TextSecondary = Color.FromArgb(71, 85, 105);     // #475569
        public static readonly Color TextMuted = Color.FromArgb(100, 116, 139);       // #64748B

        public static readonly Color Primary = Color.FromArgb(29, 78, 216);           // #1D4ED8
        public static readonly Color PrimaryHover = Color.FromArgb(30, 64, 175);      // #1E40AF
        public static readonly Color PrimaryTint = Color.FromArgb(219, 234, 254);     // #DBEAFE

        public static readonly Color Success = Color.FromArgb(21, 128, 61);           // #15803D
        public static readonly Color SuccessHover = Color.FromArgb(22, 101, 52);      // #166534
        public static readonly Color SuccessTint = Color.FromArgb(220, 252, 231);     // #DCFCE7

        public static readonly Color Warning = Color.FromArgb(180, 83, 9);            // #B45309
        public static readonly Color WarningAccent = Color.FromArgb(217, 119, 6);     // #D97706
        public static readonly Color WarningHover = Color.FromArgb(146, 64, 14);      // #92400E
        public static readonly Color WarningTint = Color.FromArgb(254, 243, 199);     // #FEF3C7

        public static readonly Color Danger = Color.FromArgb(185, 28, 28);            // #B91C1C
        public static readonly Color DangerHover = Color.FromArgb(153, 27, 27);       // #991B1B
        public static readonly Color DangerTint = Color.FromArgb(254, 226, 226);      // #FEE2E2

        public static readonly Color AccentAmber = Color.FromArgb(245, 158, 11);      // #F59E0B
        public static readonly Color AccentIndigo = Color.FromArgb(79, 70, 229);      // #4F46E5

        public static readonly Color SecondaryBg = Color.FromArgb(241, 245, 249);
        public static readonly Color SecondaryHover = Color.FromArgb(226, 232, 240);

        // Tipografía consistente
        public static Font FontPageTitle => new("Segoe UI", 13.5f, FontStyle.Bold);
        public static Font FontPageSubtitle => new("Segoe UI", 9f, FontStyle.Regular);
        public static Font FontCardTitle => new("Segoe UI", 9.75f, FontStyle.Bold);
        public static Font FontSectionHeader => new("Segoe UI", 8.25f, FontStyle.Bold);
        public static Font FontLabel => new("Segoe UI", 8.75f, FontStyle.Bold);
        public static Font FontBody => new("Segoe UI", 9.25f, FontStyle.Regular);
        public static Font FontBodyBold => new("Segoe UI", 9.25f, FontStyle.Bold);
        public static Font FontSmall => new("Segoe UI", 8.25f, FontStyle.Regular);
        public static Font FontKpiValue => new("Segoe UI", 17.5f, FontStyle.Bold);
        public static Font FontBadge => new("Segoe UI", 8.25f, FontStyle.Bold);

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
        /// Encabezado limpio y legible para cada módulo, compatible con modo embebido y modo ventana.
        /// </summary>
        public static Panel CreateModuleHeader(
            string title,
            string subtitle,
            string? badgeText = null,
            Color? badgeBackColor = null,
            Color? badgeForeColor = null)
        {
            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 68,
                BackColor = CardBg,
                Padding = new Padding(20, 12, 20, 12)
            };

            header.Paint += (s, e) =>
            {
                using var pen = new Pen(BorderSubtle, 1f);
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
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26f));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 20f));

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
                    Text = $"  {badgeText}  ",
                    BackColor = badgeBackColor ?? PrimaryTint,
                    ForeColor = badgeForeColor ?? Primary,
                    Font = FontBadge,
                    AutoSize = true,
                    Padding = new Padding(6, 4, 6, 4),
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
        /// Crea una tarjeta blanca moderna con borde sutil y cabecera opcional (reemplaza GroupBox clásico).
        /// </summary>
        public static Panel CreateCard(
            string? title,
            out Panel bodyPanel,
            string? subtitle = null,
            Color? accentColor = null,
            Padding? bodyPadding = null)
        {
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
                Padding = bodyPadding ?? new Padding(14, 10, 14, 12)
            };

            card.Controls.Add(bodyPanel);

            if (!string.IsNullOrWhiteSpace(title))
            {
                int headerHeight = string.IsNullOrWhiteSpace(subtitle) ? 38 : 54;
                var cardHeader = new Panel
                {
                    Dock = DockStyle.Top,
                    Height = headerHeight,
                    BackColor = SubtleBg,
                    Padding = new Padding(14, 8, 14, 6)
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
                    Height = 20,
                    AutoEllipsis = true
                };

                if (!string.IsNullOrWhiteSpace(subtitle))
                {
                    var lblSub = new Label
                    {
                        Text = subtitle,
                        ForeColor = TextMuted,
                        Font = FontSmall,
                        Dock = DockStyle.Top,
                        Height = 18,
                        AutoEllipsis = true
                    };
                    cardHeader.Controls.Add(lblSub);
                }

                cardHeader.Controls.Add(lblTitle);

                if (accentColor.HasValue)
                {
                    var accentBar = new Panel
                    {
                        Dock = DockStyle.Top,
                        Height = 3,
                        BackColor = accentColor.Value
                    };
                    card.Controls.Add(cardHeader);
                    card.Controls.Add(accentBar);
                }
                else
                {
                    card.Controls.Add(cardHeader);
                }
            }
            else if (accentColor.HasValue)
            {
                var accentBar = new Panel
                {
                    Dock = DockStyle.Top,
                    Height = 3,
                    BackColor = accentColor.Value
                };
                card.Controls.Add(accentBar);
            }

            return card;
        }

        /// <summary>
        /// Crea una tarjeta KPI interactiva, segura en High-DPI y con efecto visual al pasar el cursor si es clickeable.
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
            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = CardBg,
                Margin = new Padding(6, 2, 6, 2),
                Padding = new Padding(1),
                Cursor = onClick != null ? Cursors.Hand : Cursors.Default
            };

            Color borderColor = BorderSubtle;
            card.Paint += (_, e) =>
            {
                using var pen = new Pen(borderColor, 1f);
                e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            };

            var leftStripe = new Panel
            {
                Dock = DockStyle.Left,
                Width = 4,
                BackColor = accentColor
            };

            var content = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = CardBg,
                Padding = new Padding(14, 10, 12, 8),
                Cursor = onClick != null ? Cursors.Hand : Cursors.Default
            };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 20f));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 20f));

            var lblTitle = new Label
            {
                Text = title.ToUpperInvariant(),
                ForeColor = TextMuted,
                Font = FontSectionHeader,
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
                ForeColor = accentColor,
                Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                Cursor = onClick != null ? Cursors.Hand : Cursors.Default
            };

            content.Controls.Add(lblTitle, 0, 0);
            content.Controls.Add(valueLabel, 0, 1);
            content.Controls.Add(helperLabel, 0, 2);

            card.Controls.Add(content);
            card.Controls.Add(leftStripe);

            if (onClick != null)
            {
                void SetHover(bool hovering)
                {
                    Color bg = hovering ? SubtleBg : CardBg;
                    borderColor = hovering ? accentColor : BorderSubtle;
                    card.BackColor = bg;
                    content.BackColor = bg;
                    card.Invalidate();
                }

                Control[] targets = { card, content, lblTitle, valueLabel, helperLabel, leftStripe };
                foreach (var target in targets)
                {
                    target.Click += (_, _) => onClick();
                    target.MouseEnter += (_, _) => SetHover(true);
                    target.MouseLeave += (_, _) => SetHover(false);
                }
            }

            return card;
        }

        /// <summary>
        /// Crea un banner contextual en línea (información, advertencia, sólo lectura, éxito o error).
        /// </summary>
        public static Panel CreateBanner(string message, BannerKind kind, out Label messageLabel, int height = 38)
        {
            (Color bg, Color accent, Color fg) = kind switch
            {
                BannerKind.Success => (SuccessTint, Success, Success),
                BannerKind.Warning => (WarningTint, WarningAccent, Warning),
                BannerKind.Danger => (DangerTint, Danger, Danger),
                BannerKind.Info => (PrimaryTint, Primary, Primary),
                _ => (SubtleBg, BorderStrong, TextSecondary)
            };

            var banner = new Panel
            {
                Dock = DockStyle.Top,
                Height = height,
                BackColor = bg,
                Padding = new Padding(0),
                Margin = new Padding(0, 0, 0, 8)
            };

            var stripe = new Panel
            {
                Dock = DockStyle.Left,
                Width = 4,
                BackColor = accent
            };

            messageLabel = new Label
            {
                Text = message,
                ForeColor = fg,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
                Dock = DockStyle.Fill,
                Padding = new Padding(12, 4, 12, 4),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };

            banner.Controls.Add(messageLabel);
            banner.Controls.Add(stripe);
            return banner;
        }

        /// <summary>
        /// Inserta un aviso discreto y claro en la parte superior del formulario si el usuario tiene perfil de Sólo Lectura.
        /// </summary>
        public static Panel? CreateReadOnlyNoticeBanner()
        {
            if (!PermissionGuardService.IsReadOnly()) return null;

            return CreateBanner(
                "Modo Consulta (Sólo Lectura): puedes explorar, filtrar y exportar a CSV, pero las acciones de modificación están deshabilitadas para tu rol.",
                BannerKind.Warning,
                out _,
                height: 34);
        }

        /// <summary>
        /// Crea una insignia de estado de edición ("Nuevo registro" vs "Editando registro") para formularios de captura.
        /// </summary>
        public static Panel CreateEditorModeBanner(out Label badgeLabel)
        {
            return CreateBanner("● Modo: Nuevo registro", BannerKind.Info, out badgeLabel, height: 32);
        }

        public static void SetEditorMode(Panel bannerPanel, Label badgeLabel, bool isNew, string? recordLabel = null)
        {
            if (isNew)
            {
                bannerPanel.BackColor = PrimaryTint;
                badgeLabel.ForeColor = Primary;
                badgeLabel.Text = "● Nuevo registro — Completa los campos requeridos (*) y guarda";
                if (bannerPanel.Controls.Count > 1) bannerPanel.Controls[1].BackColor = Primary;
            }
            else
            {
                bannerPanel.BackColor = WarningTint;
                badgeLabel.ForeColor = Warning;
                badgeLabel.Text = string.IsNullOrWhiteSpace(recordLabel)
                    ? "✎ Editando registro seleccionado — Usa 'Nuevo' para crear uno distinto"
                    : $"✎ Editando: {recordLabel}";
                if (bannerPanel.Controls.Count > 1) bannerPanel.Controls[1].BackColor = WarningAccent;
            }
        }

        /// <summary>
        /// Separador visual de subsección dentro de formularios extensos.
        /// </summary>
        public static Panel CreateSectionDivider(string title)
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                Height = 26,
                Margin = new Padding(0, 6, 0, 2)
            };

            panel.Paint += (_, e) =>
            {
                using var pen = new Pen(BorderSubtle, 1f);
                e.Graphics.DrawLine(pen, 0, panel.Height - 2, panel.Width, panel.Height - 2);
            };

            var lbl = new Label
            {
                Text = title.ToUpperInvariant(),
                ForeColor = Primary,
                Font = FontSectionHeader,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.BottomLeft,
                Padding = new Padding(0, 0, 0, 4)
            };
            panel.Controls.Add(lbl);
            return panel;
        }

        public static Button CreatePrimaryButton(string text, int width = 140, int height = 34, ToolTip? tip = null, string? tooltip = null)
            => CreateStyledButton(text, Primary, PrimaryHover, Color.White, BorderStyleNone: true, width, height, tip, tooltip);

        public static Button CreateSuccessButton(string text, int width = 140, int height = 34, ToolTip? tip = null, string? tooltip = null)
            => CreateStyledButton(text, Success, SuccessHover, Color.White, BorderStyleNone: true, width, height, tip, tooltip);

        public static Button CreateWarningButton(string text, int width = 140, int height = 34, ToolTip? tip = null, string? tooltip = null)
            => CreateStyledButton(text, WarningAccent, WarningHover, Color.White, BorderStyleNone: true, width, height, tip, tooltip);

        public static Button CreateDangerButton(string text, int width = 140, int height = 34, ToolTip? tip = null, string? tooltip = null)
            => CreateStyledButton(text, Danger, DangerHover, Color.White, BorderStyleNone: true, width, height, tip, tooltip);

        public static Button CreateDarkButton(string text, int width = 140, int height = 34, ToolTip? tip = null, string? tooltip = null)
            => CreateStyledButton(text, SidebarBg, SidebarHover, Color.White, BorderStyleNone: true, width, height, tip, tooltip);

        public static Button CreateSecondaryButton(string text, int width = 130, int height = 34, ToolTip? tip = null, string? tooltip = null)
        {
            var btn = new Button
            {
                Text = text,
                Width = width,
                Height = height,
                BackColor = SecondaryBg,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(4),
                AutoEllipsis = true
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = BorderStrong;
            btn.FlatAppearance.MouseOverBackColor = SecondaryHover;
            btn.FlatAppearance.MouseDownBackColor = BorderStrong;
            if (tip != null && !string.IsNullOrWhiteSpace(tooltip))
                tip.SetToolTip(btn, tooltip);
            return btn;
        }

        private static Button CreateStyledButton(
            string text,
            Color backColor,
            Color hoverColor,
            Color foreColor,
            bool BorderStyleNone,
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
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(4),
                AutoEllipsis = true
            };
            btn.FlatAppearance.BorderSize = BorderStyleNone ? 0 : 1;
            btn.FlatAppearance.MouseOverBackColor = hoverColor;
            btn.FlatAppearance.MouseDownBackColor = hoverColor;
            if (tip != null && !string.IsNullOrWhiteSpace(tooltip))
                tip.SetToolTip(btn, tooltip);
            return btn;
        }

        /// <summary>
        /// Crea una cuadrícula responsiva de botones de acción (2 columnas) que nunca recorta texto ni botones.
        /// </summary>
        public static TableLayoutPanel CreateActionGrid(int columns, params Button[] buttons)
        {
            int rows = (int)Math.Ceiling(buttons.Length / (double)columns);
            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = columns,
                RowCount = rows,
                Height = rows * 42 + 8,
                Padding = new Padding(0, 4, 0, 4),
                BackColor = Color.Transparent
            };

            for (int c = 0; c < columns; c++)
                grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / columns));
            for (int r = 0; r < rows; r++)
                grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 42f));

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
        /// Crea un bloque vertical limpio con etiqueta arriba y control debajo (ideal para barras de filtro y formularios de 2 columnas).
        /// </summary>
        public static Panel CreateStackedField(string labelText, Control inputControl, bool required = false, int height = 52)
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
                Height = 18,
                Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
                ForeColor = required ? TextPrimary : TextSecondary,
                AutoEllipsis = true
            };

            inputControl.Dock = DockStyle.Top;
            if (inputControl is TextBox or ComboBox or NumericUpDown or DateTimePicker)
            {
                inputControl.Font = new Font("Segoe UI", 9.25f, FontStyle.Regular);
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
                Font = new Font("Segoe UI", 9.25f, FontStyle.Regular),
                Margin = new Padding(4, 4, 8, 4)
            };
        }

        /// <summary>
        /// Crea un SplitContainer seguro en .NET 8 WinForms: evita InvalidOperationException por SplitterDistance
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
                SplitterWidth = 10,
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
                Height = 30,
                BackColor = SubtleBg,
                Padding = new Padding(10, 4, 10, 4)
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
