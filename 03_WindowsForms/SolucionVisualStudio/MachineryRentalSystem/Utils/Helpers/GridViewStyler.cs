using System;
using System.Data;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace MachineryRentalSystem.Utils.Helpers
{
    /// <summary>
    /// Estilizador visual corporativo para DataGridView, botones y exportación universal a CSV.
    /// </summary>
    public static class GridViewStyler
    {
        public static readonly Color CorporateDarkNavy = Color.FromArgb(20, 38, 66);
        public static readonly Color CorporatePrimaryBlue = Color.FromArgb(30, 86, 160);
        public static readonly Color CorporateAccentAmber = Color.FromArgb(230, 140, 20);
        public static readonly Color CorporateSuccessGreen = Color.FromArgb(35, 134, 54);
        public static readonly Color CorporateDangerRed = Color.FromArgb(196, 43, 28);
        public static readonly Color CorporateSurfaceLight = Color.FromArgb(245, 247, 250);

        public static void ApplyCorporateStyle(DataGridView grid, bool readOnly = true)
        {
            if (grid == null) return;

            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.FixedSingle;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.GridColor = Color.FromArgb(224, 228, 234);
            grid.EnableHeadersVisualStyles = false;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.ReadOnly = readOnly;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.ColumnHeadersHeight = 36;

            grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = CorporateDarkNavy,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Alignment = DataGridViewContentAlignment.MiddleLeft,
                Padding = new Padding(4)
            };

            grid.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.White,
                ForeColor = Color.FromArgb(33, 37, 41),
                SelectionBackColor = Color.FromArgb(212, 229, 252),
                SelectionForeColor = Color.FromArgb(15, 28, 50),
                Font = new Font("Segoe UI", 9.25f, FontStyle.Regular),
                Padding = new Padding(3)
            };

            grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(248, 250, 252),
                ForeColor = Color.FromArgb(33, 37, 41),
                SelectionBackColor = Color.FromArgb(212, 229, 252),
                SelectionForeColor = Color.FromArgb(15, 28, 50)
            };

            grid.RowTemplate.Height = 30;
        }

        public static Button CreateActionButton(string text, Color backColor, int width = 145, int height = 34)
        {
            var btn = new Button
            {
                Text = text,
                Width = width,
                Height = height,
                BackColor = backColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(4)
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        public static void ExportDataGridViewToCsv(DataGridView grid, string defaultFileName = "Reporte_MachineryRental.csv")
        {
            if (grid == null || grid.Rows.Count == 0)
            {
                MessageBox.Show("No existen registros en la tabla para exportar a CSV.",
                    "Exportación CSV", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var sfd = new SaveFileDialog
            {
                Filter = "Archivo CSV (*.csv)|*.csv",
                FileName = defaultFileName,
                Title = "Exportar Resultados a CSV (UTF-8)"
            };

            if (sfd.ShowDialog() != DialogResult.OK || string.IsNullOrWhiteSpace(sfd.FileName))
                return;

            var sb = new StringBuilder();
            for (int c = 0; c < grid.Columns.Count; c++)
            {
                if (c > 0) sb.Append(',');
                sb.Append('"').Append((grid.Columns[c].HeaderText ?? grid.Columns[c].Name).Replace("\"", "\"\"")).Append('"');
            }
            sb.AppendLine();

            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.IsNewRow) continue;
                for (int c = 0; c < grid.Columns.Count; c++)
                {
                    if (c > 0) sb.Append(',');
                    string val = Convert.ToString(row.Cells[c].Value) ?? string.Empty;
                    sb.Append('"').Append(val.Replace("\"", "\"\"")).Append('"');
                }
                sb.AppendLine();
            }

            File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
            MessageBox.Show($"Archivo exportado exitosamente en:\n{sfd.FileName}",
                "Exportación Completada", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
