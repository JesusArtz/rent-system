using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace MachineryRentalSystem.Utils.Helpers
{
    /// <summary>
    /// Estilizador sobrio estilo tabla JavaFX / ERP de escritorio clásico para DataGridView,
    /// con traducción semántica en español, formato numérico y exportación universal a CSV.
    /// </summary>
    public static class GridViewStyler
    {
        private static readonly CultureInfo EsMxCulture = new("es-MX");

        // Constantes de color corporativo (alineadas con UITheme gris ejecutivo)
        public static readonly Color CorporateDarkNavy = UITheme.HeaderDarkBg;
        public static readonly Color CorporatePrimaryBlue = UITheme.Primary;
        public static readonly Color CorporateAccentAmber = UITheme.WarningAccent;
        public static readonly Color CorporateSuccessGreen = UITheme.Success;
        public static readonly Color CorporateDangerRed = UITheme.Danger;
        public static readonly Color CorporateSurfaceLight = UITheme.CanvasBg;

        private static readonly HashSet<DataGridView> StyledGrids = new();

        public static void ApplyCorporateStyle(DataGridView grid, bool readOnly = true)
        {
            if (grid == null) return;

            UITheme.EnableDoubleBuffering(grid);

            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.FixedSingle;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.Single;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            grid.GridColor = Color.FromArgb(216, 219, 224);
            grid.EnableHeadersVisualStyles = false;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.ReadOnly = readOnly;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = 31;

            grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(223, 226, 230), // Gris cabecera clásico JavaFX Modena
                ForeColor = UITheme.TextPrimary,
                SelectionBackColor = Color.FromArgb(223, 226, 230),
                SelectionForeColor = UITheme.TextPrimary,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Alignment = DataGridViewContentAlignment.MiddleLeft,
                Padding = new Padding(6, 3, 6, 3)
            };

            grid.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.White,
                ForeColor = UITheme.TextPrimary,
                SelectionBackColor = Color.FromArgb(210, 222, 234),
                SelectionForeColor = Color.FromArgb(18, 20, 24),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                Padding = new Padding(6, 2, 6, 2)
            };

            grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(245, 246, 248),
                ForeColor = UITheme.TextPrimary,
                SelectionBackColor = Color.FromArgb(210, 222, 234),
                SelectionForeColor = Color.FromArgb(18, 20, 24)
            };

            grid.RowTemplate.Height = 27;

            if (StyledGrids.Add(grid))
            {
                grid.CellFormatting += OnSemanticCellFormatting;
                grid.DataError += (_, e) => { e.ThrowException = false; };
            }
        }

        private static void OnSemanticCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (sender is not DataGridView grid) return;
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.ColumnIndex >= grid.Columns.Count) return;

            var col = grid.Columns[e.ColumnIndex];
            string colName = col.Name ?? string.Empty;

            if (e.Value == null || e.Value == DBNull.Value)
            {
                if (colName.Contains("Date", StringComparison.OrdinalIgnoreCase) ||
                    colName.Contains("Reason", StringComparison.OrdinalIgnoreCase) ||
                    colName.Contains("Website", StringComparison.OrdinalIgnoreCase) ||
                    colName.Contains("Folio", StringComparison.OrdinalIgnoreCase))
                {
                    e.Value = "—";
                    e.FormattingApplied = true;
                }
                return;
            }

            // Formato amigable de fechas
            if (e.Value is DateTime dt)
            {
                bool hasTime = dt.Hour != 0 || dt.Minute != 0 || dt.Second != 0;
                e.Value = hasTime ? dt.ToString("dd/MM/yyyy HH:mm", EsMxCulture) : dt.ToString("dd/MM/yyyy", EsMxCulture);
                e.FormattingApplied = true;
                return;
            }

            string rawText = Convert.ToString(e.Value) ?? string.Empty;
            if (string.IsNullOrWhiteSpace(rawText)) return;

            // Traducción y semaforización según tipo de columna
            if (colName.Equals("SqlRoleName", StringComparison.OrdinalIgnoreCase) ||
                colName.Equals("RoleName", StringComparison.OrdinalIgnoreCase))
            {
                e.Value = UITheme.TranslateRole(rawText);
                ApplyRoleTint(e.CellStyle, rawText);
                e.FormattingApplied = true;
                return;
            }

            if (colName.Equals("ItemType", StringComparison.OrdinalIgnoreCase))
            {
                e.Value = UITheme.TranslateItemType(rawText);
                e.FormattingApplied = true;
                return;
            }

            if (colName.Equals("OperationType", StringComparison.OrdinalIgnoreCase))
            {
                e.Value = UITheme.TranslateOperation(rawText);
                ApplyOperationTint(e.CellStyle, rawText);
                e.FormattingApplied = true;
                return;
            }

            if (colName.Equals("TargetTable", StringComparison.OrdinalIgnoreCase))
            {
                e.Value = UITheme.TranslateTable(rawText);
                e.FormattingApplied = true;
                return;
            }

            if (colName.Equals("ContractStatus", StringComparison.OrdinalIgnoreCase) ||
                colName.Equals("OrderStatus", StringComparison.OrdinalIgnoreCase) ||
                colName.Equals("InspectionResultStatus", StringComparison.OrdinalIgnoreCase) ||
                colName.Equals("StatusName", StringComparison.OrdinalIgnoreCase) ||
                colName.Equals("PreviousStatusName", StringComparison.OrdinalIgnoreCase) ||
                colName.Equals("NewStatusName", StringComparison.OrdinalIgnoreCase) ||
                colName.Equals("PreventiveAlertStatus", StringComparison.OrdinalIgnoreCase))
            {
                e.Value = UITheme.TranslateStatus(rawText);
                ApplyStatusTint(e.CellStyle, rawText);
                e.FormattingApplied = true;
                return;
            }

            if (colName.Equals("PctIntervalConsumed", StringComparison.OrdinalIgnoreCase) &&
                decimal.TryParse(rawText, out decimal pct))
            {
                e.Value = $"{pct:N1} %";
                if (pct >= 90m)
                {
                    e.CellStyle.BackColor = UITheme.DangerTint;
                    e.CellStyle.ForeColor = UITheme.Danger;
                    e.CellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
                }
                else if (pct >= 80m)
                {
                    e.CellStyle.BackColor = UITheme.WarningTint;
                    e.CellStyle.ForeColor = UITheme.Warning;
                    e.CellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
                }
                e.FormattingApplied = true;
                return;
            }

            if (colName.Equals("NetProfit", StringComparison.OrdinalIgnoreCase) &&
                decimal.TryParse(rawText, out decimal profit))
            {
                e.CellStyle.ForeColor = profit >= 0m ? UITheme.Success : UITheme.Danger;
                e.CellStyle.Font = new Font("Segoe UI", 9.25f, FontStyle.Bold);
            }
        }

        private static void ApplyStatusTint(DataGridViewCellStyle style, string raw)
        {
            string upper = raw.Trim().ToUpperInvariant();
            style.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);

            if (upper.Contains("URGENCIA") || upper.Contains("CRIT") || upper.Contains("VENCID") ||
                upper == "OVERDUE" || upper == "CANCELLED" || upper == "REQUIRESMAINTENANCE" ||
                upper.Contains("DECOMM") || upper.Contains("BAJA") || upper.Contains("FUERA"))
            {
                style.BackColor = UITheme.DangerTint;
                style.ForeColor = UITheme.Danger;
            }
            else if (upper.Contains("ALERTA") || upper.Contains("PRÓX") || upper.Contains("PROX") ||
                     upper == "PENDING" || upper == "OPEN" || upper == "APPROVEDWITHCHARGES" ||
                     upper.Contains("MAINT") || upper.Contains("TALLER") || upper.Contains("MANTENIMIENTO"))
            {
                style.BackColor = UITheme.WarningTint;
                style.ForeColor = UITheme.Warning;
            }
            else if (upper == "COMPLETED" || upper == "RECEIVED" || upper == "APPROVEDCLEAN" ||
                     upper == "AVAILABLE" || upper.Contains("DISPONIBLE") || upper.Contains("LIMPIA"))
            {
                style.BackColor = UITheme.SuccessTint;
                style.ForeColor = UITheme.Success;
            }
            else if (upper == "ACTIVE" || upper == "APPROVED" || upper == "INPROGRESS" ||
                     upper == "RENTED" || upper.Contains("RENTA") || upper.Contains("ACTIVO"))
            {
                style.BackColor = UITheme.PrimaryTint;
                style.ForeColor = UITheme.Primary;
            }
            else
            {
                style.BackColor = UITheme.SecondaryBg;
                style.ForeColor = UITheme.TextSecondary;
            }
        }

        private static void ApplyOperationTint(DataGridViewCellStyle style, string raw)
        {
            string upper = raw.Trim().ToUpperInvariant();
            style.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
            if (upper is "DELETE" or "CANCELLATION")
            {
                style.BackColor = UITheme.DangerTint;
                style.ForeColor = UITheme.Danger;
            }
            else if (upper is "ADJUSTMENT" or "UPDATE")
            {
                style.BackColor = UITheme.WarningTint;
                style.ForeColor = UITheme.Warning;
            }
            else if (upper == "INSERT")
            {
                style.BackColor = UITheme.SuccessTint;
                style.ForeColor = UITheme.Success;
            }
        }

        private static void ApplyRoleTint(DataGridViewCellStyle style, string raw)
        {
            style.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            switch (raw.Trim())
            {
                case "Role_Admin":
                    style.BackColor = Color.FromArgb(224, 227, 232);
                    style.ForeColor = UITheme.TextPrimary;
                    break;
                case "Role_Supervisor":
                    style.BackColor = UITheme.PrimaryTint;
                    style.ForeColor = UITheme.Primary;
                    break;
                case "Role_Operator":
                    style.BackColor = UITheme.SuccessTint;
                    style.ForeColor = UITheme.Success;
                    break;
                default:
                    style.BackColor = UITheme.SecondaryBg;
                    style.ForeColor = UITheme.TextSecondary;
                    break;
            }
        }

        /// <summary>
        /// Configura encabezado, formato numérico/moneda, alineación y peso visual de una columna si existe en la grilla.
        /// </summary>
        public static void FormatColumn(
            DataGridView grid,
            string columnName,
            string headerText,
            string? format = null,
            bool alignRight = false,
            float? fillWeight = null)
        {
            if (grid == null || !grid.Columns.Contains(columnName)) return;
            var col = grid.Columns[columnName];
            if (col == null) return;

            col.Visible = true;
            col.HeaderText = headerText;

            if (!string.IsNullOrEmpty(format))
                col.DefaultCellStyle.Format = format;

            if (alignRight)
                col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            if (fillWeight.HasValue && fillWeight.Value > 0f)
                col.FillWeight = fillWeight.Value;
        }

        public static void HideColumns(DataGridView grid, params string[] columnNames)
        {
            if (grid == null || columnNames == null) return;
            foreach (var colName in columnNames)
            {
                if (grid.Columns.Contains(colName) && grid.Columns[colName] != null)
                {
                    grid.Columns[colName]!.Visible = false;
                }
            }
        }

        public static Button CreateActionButton(string text, Color backColor, int width = 145, int height = 32)
        {
            Color hoverColor = ControlPaintDarken(backColor, 0.86f);
            Color borderColor = ControlPaintDarken(backColor, 0.72f);
            var btn = new Button
            {
                Text = text,
                Width = width,
                Height = height,
                BackColor = backColor,
                ForeColor = Color.White,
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
            return btn;
        }

        private static Color ControlPaintDarken(Color c, float factor)
        {
            int r = Math.Clamp((int)(c.R * factor), 0, 255);
            int g = Math.Clamp((int)(c.G * factor), 0, 255);
            int b = Math.Clamp((int)(c.B * factor), 0, 255);
            return Color.FromArgb(c.A, r, g, b);
        }

        public static void ExportDataGridViewToCsv(DataGridView grid, string defaultFileName = "Reporte_MachineryRental.csv")
        {
            if (grid == null || grid.Rows.Count == 0)
            {
                MessageBox.Show("No hay registros visibles en la tabla para exportar.",
                    "Exportación CSV", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var sfd = new SaveFileDialog
            {
                Filter = "Archivo CSV (*.csv)|*.csv",
                FileName = defaultFileName,
                Title = "Guardar tabla en formato CSV (UTF-8)"
            };

            if (sfd.ShowDialog() != DialogResult.OK || string.IsNullOrWhiteSpace(sfd.FileName))
                return;

            var visibleCols = new List<int>();
            for (int c = 0; c < grid.Columns.Count; c++)
            {
                if (grid.Columns[c].Visible)
                    visibleCols.Add(c);
            }

            if (visibleCols.Count == 0)
            {
                for (int c = 0; c < grid.Columns.Count; c++)
                    visibleCols.Add(c);
            }

            var sb = new StringBuilder();
            for (int i = 0; i < visibleCols.Count; i++)
            {
                int c = visibleCols[i];
                if (i > 0) sb.Append(',');
                sb.Append('"').Append((grid.Columns[c].HeaderText ?? grid.Columns[c].Name).Replace("\"", "\"\"")).Append('"');
            }
            sb.AppendLine();

            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.IsNewRow) continue;
                for (int i = 0; i < visibleCols.Count; i++)
                {
                    int c = visibleCols[i];
                    if (i > 0) sb.Append(',');
                    string val = Convert.ToString(row.Cells[c].Value) ?? string.Empty;
                    sb.Append('"').Append(val.Replace("\"", "\"\"")).Append('"');
                }
                sb.AppendLine();
            }

            File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            MessageBox.Show($"Archivo exportado correctamente:\n{sfd.FileName}",
                "Exportación Completada", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
