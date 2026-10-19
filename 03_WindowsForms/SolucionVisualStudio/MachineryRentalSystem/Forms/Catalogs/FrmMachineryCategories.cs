using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MachineryRentalSystem.Data.Repositories;
using MachineryRentalSystem.Models;
using MachineryRentalSystem.Services;
using MachineryRentalSystem.Utils.Helpers;

namespace MachineryRentalSystem.Forms.Catalogs
{
    /// <summary>
    /// Formulario de administración y consulta de Categorías de Maquinaria (dbo.MachineryCategories).
    /// </summary>
    public sealed class FrmMachineryCategories : Form
    {
        private readonly CatalogRepository _catalogRepo;

        // Controles de Búsqueda y Grilla
        private TextBox _txtSearch = null!;
        private CheckBox _chkOnlyActive = null!;
        private Button _btnSearch = null!;
        private DataGridView _dgvCategories = null!;

        // Controles de Edición
        private TextBox _txtCategoryId = null!;
        private TextBox _txtCategoryCode = null!;
        private TextBox _txtCategoryName = null!;
        private TextBox _txtDescription = null!;
        private CheckBox _chkRequiresCertifiedOperator = null!;
        private CheckBox _chkIsActive = null!;

        // Botones de Acción
        private Button _btnNew = null!;
        private Button _btnSave = null!;
        private Button _btnDelete = null!;
        private Button _btnExportCsv = null!;

        public FrmMachineryCategories(CatalogRepository? catalogRepo = null)
        {
            _catalogRepo = catalogRepo ?? new CatalogRepository();
            InitializeComponent();
            ApplyPermissions();
            LoadData();
        }

        private void InitializeComponent()
        {
            Text = "Catálogo de Categorías de Maquinaria — MachineryRentalDB";
            Size = new Size(1000, 650);
            MinimumSize = new Size(850, 550);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9.25f, FontStyle.Regular);
            BackColor = GridViewStyler.CorporateSurfaceLight;

            // Panel Superior de Encabezado
            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 60,
                BackColor = GridViewStyler.CorporateDarkNavy,
                Padding = new Padding(20, 10, 20, 10)
            };

            var lblTitle = new Label
            {
                Text = "Catálogo de Categorías de Maquinaria",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 8)
            };

            var lblSubtitle = new Label
            {
                Text = "Clasificación operativa de equipos ligeros y pesados, requerimientos de certificación y estado",
                ForeColor = Color.FromArgb(200, 215, 235),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                AutoSize = true,
                Location = new Point(18, 33)
            };

            headerPanel.Controls.Add(lblTitle);
            headerPanel.Controls.Add(lblSubtitle);

            // Contenedor Dividido Principal (Izquierda: Grilla y Búsqueda, Derecha: Editor)
            var splitContainer = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 600,
                FixedPanel = FixedPanel.Panel2,
                Padding = new Padding(12)
            };

            // PANEL IZQUIERDO: Búsqueda y Grilla
            var leftPanel = new Panel { Dock = DockStyle.Fill };

            var searchPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 4, 0, 4)
            };

            var lblSearch = new Label
            {
                Text = "Buscar:",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(2, 6, 4, 0),
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold)
            };

            _txtSearch = new TextBox
            {
                Width = 240,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(4, 3, 8, 3)
            };
            _txtSearch.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) LoadData(); };

            _chkOnlyActive = new CheckBox
            {
                Text = "Sólo Activas",
                AutoSize = true,
                Checked = false,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(4, 5, 8, 3)
            };
            _chkOnlyActive.CheckedChanged += (s, e) => LoadData();

            _btnSearch = GridViewStyler.CreateActionButton("Filtrar", GridViewStyler.CorporatePrimaryBlue, 90, 30);
            _btnSearch.Click += (s, e) => LoadData();

            searchPanel.Controls.Add(lblSearch);
            searchPanel.Controls.Add(_txtSearch);
            searchPanel.Controls.Add(_chkOnlyActive);
            searchPanel.Controls.Add(_btnSearch);

            _dgvCategories = new DataGridView
            {
                Dock = DockStyle.Fill
            };
            GridViewStyler.ApplyCorporateStyle(_dgvCategories, readOnly: true);
            _dgvCategories.SelectionChanged += DgvCategories_SelectionChanged;

            leftPanel.Controls.Add(_dgvCategories);
            leftPanel.Controls.Add(searchPanel);
            splitContainer.Panel1.Controls.Add(leftPanel);

            // PANEL DERECHO: Formulario de Detalle y Acciones
            var rightPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(8, 0, 0, 0)
            };

            var grpDetail = new GroupBox
            {
                Text = "Detalle de la Categoría",
                Dock = DockStyle.Top,
                Height = 370,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Padding = new Padding(12)
            };

            var layoutEditor = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 6,
                Padding = new Padding(6)
            };
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65f));

            var lblId = new Label { Text = "ID Categoría:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 9f) };
            _txtCategoryId = new TextBox { ReadOnly = true, BackColor = Color.FromArgb(235, 238, 242), Dock = DockStyle.Fill };

            var lblCode = new Label { Text = "Código *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 9f) };
            _txtCategoryCode = new TextBox { MaxLength = 15, Dock = DockStyle.Fill };

            var lblName = new Label { Text = "Nombre *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 9f) };
            _txtCategoryName = new TextBox { MaxLength = 80, Dock = DockStyle.Fill };

            var lblDesc = new Label { Text = "Descripción:", AutoSize = true, Anchor = AnchorStyles.Top, Font = new Font("Segoe UI", 9f) };
            _txtDescription = new TextBox { Multiline = true, Height = 65, MaxLength = 250, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical };

            _chkRequiresCertifiedOperator = new CheckBox
            {
                Text = "Requiere Operador Certificado",
                AutoSize = true,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 8.75f)
            };

            _chkIsActive = new CheckBox
            {
                Text = "Categoría Activa en Inventario",
                AutoSize = true,
                Checked = true,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 8.75f)
            };

            layoutEditor.Controls.Add(lblId, 0, 0);
            layoutEditor.Controls.Add(_txtCategoryId, 1, 0);
            layoutEditor.Controls.Add(lblCode, 0, 1);
            layoutEditor.Controls.Add(_txtCategoryCode, 1, 1);
            layoutEditor.Controls.Add(lblName, 0, 2);
            layoutEditor.Controls.Add(_txtCategoryName, 1, 2);
            layoutEditor.Controls.Add(lblDesc, 0, 3);
            layoutEditor.Controls.Add(_txtDescription, 1, 3);
            layoutEditor.Controls.Add(_chkRequiresCertifiedOperator, 1, 4);
            layoutEditor.Controls.Add(_chkIsActive, 1, 5);

            grpDetail.Controls.Add(layoutEditor);

            // Botonera de Acciones
            var actionPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 130,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(0, 10, 0, 0)
            };

            _btnNew = GridViewStyler.CreateActionButton("Nuevo / Limpiar", GridViewStyler.CorporatePrimaryBlue, 330, 32);
            _btnNew.Click += (s, e) => ClearEditor();

            _btnSave = GridViewStyler.CreateActionButton("Guardar Categoría", GridViewStyler.CorporateSuccessGreen, 330, 34);
            _btnSave.Click += BtnSave_Click;

            _btnDelete = GridViewStyler.CreateActionButton("Eliminar Categoría", GridViewStyler.CorporateDangerRed, 330, 32);
            _btnDelete.Click += BtnDelete_Click;

            _btnExportCsv = GridViewStyler.CreateActionButton("Exportar CSV", GridViewStyler.CorporateDarkNavy, 330, 32);
            _btnExportCsv.Click += (s, e) => GridViewStyler.ExportDataGridViewToCsv(_dgvCategories, "Categorias_Maquinaria.csv");

            actionPanel.Controls.Add(_btnNew);
            actionPanel.Controls.Add(_btnSave);
            actionPanel.Controls.Add(_btnDelete);
            actionPanel.Controls.Add(_btnExportCsv);

            rightPanel.Controls.Add(actionPanel);
            rightPanel.Controls.Add(grpDetail);
            splitContainer.Panel2.Controls.Add(rightPanel);

            Controls.Add(splitContainer);
            Controls.Add(headerPanel);
        }

        private void ApplyPermissions()
        {
            PermissionGuardService.ApplyCrudPermissions(_btnSave, _btnDelete);
        }

        private void LoadData()
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                var table = _catalogRepo.GetCategories(_chkOnlyActive.Checked, _txtSearch.Text);
                _dgvCategories.DataSource = table;

                if (_dgvCategories.Columns.Contains("CategoryId")) _dgvCategories.Columns["CategoryId"].HeaderText = "ID";
                if (_dgvCategories.Columns.Contains("CategoryCode")) _dgvCategories.Columns["CategoryCode"].HeaderText = "Código";
                if (_dgvCategories.Columns.Contains("CategoryName")) _dgvCategories.Columns["CategoryName"].HeaderText = "Nombre de Categoría";
                if (_dgvCategories.Columns.Contains("Description")) _dgvCategories.Columns["Description"].HeaderText = "Descripción";
                if (_dgvCategories.Columns.Contains("RequiresCertifiedOperator")) _dgvCategories.Columns["RequiresCertifiedOperator"].HeaderText = "Req. Operador";
                if (_dgvCategories.Columns.Contains("IsActive")) _dgvCategories.Columns["IsActive"].HeaderText = "Activa";
                if (_dgvCategories.Columns.Contains("CreatedAt")) _dgvCategories.Columns["CreatedAt"].HeaderText = "Fecha Registro";

                if (table.Rows.Count > 0)
                {
                    _dgvCategories.Rows[0].Selected = true;
                    DgvCategories_SelectionChanged(null, EventArgs.Empty);
                }
                else
                {
                    ClearEditor();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Categorías de Maquinaria");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void DgvCategories_SelectionChanged(object? sender, EventArgs e)
        {
            if (_dgvCategories.CurrentRow == null || _dgvCategories.CurrentRow.DataBoundItem == null)
                return;

            if (_dgvCategories.CurrentRow.DataBoundItem is DataRowView rowView)
            {
                var row = rowView.Row;
                _txtCategoryId.Text = row["CategoryId"].ToString();
                _txtCategoryCode.Text = row["CategoryCode"].ToString();
                _txtCategoryName.Text = row["CategoryName"].ToString();
                _txtDescription.Text = row["Description"] != DBNull.Value ? row["Description"].ToString() : string.Empty;
                _chkRequiresCertifiedOperator.Checked = row["RequiresCertifiedOperator"] != DBNull.Value && Convert.ToBoolean(row["RequiresCertifiedOperator"]);
                _chkIsActive.Checked = row["IsActive"] != DBNull.Value && Convert.ToBoolean(row["IsActive"]);
            }
        }

        private void ClearEditor()
        {
            _txtCategoryId.Text = string.Empty;
            _txtCategoryCode.Text = string.Empty;
            _txtCategoryName.Text = string.Empty;
            _txtDescription.Text = string.Empty;
            _chkRequiresCertifiedOperator.Checked = false;
            _chkIsActive.Checked = true;
            _txtCategoryCode.Focus();
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!ValidationHelper.IsNotEmpty(_txtCategoryCode.Text))
                {
                    ErrorHandler.ShowWarning("El código de la categoría es obligatorio.", "Validación de Categoría");
                    _txtCategoryCode.Focus();
                    return;
                }

                if (!ValidationHelper.IsNotEmpty(_txtCategoryName.Text))
                {
                    ErrorHandler.ShowWarning("El nombre de la categoría es obligatorio.", "Validación de Categoría");
                    _txtCategoryName.Focus();
                    return;
                }

                int categoryId = int.TryParse(_txtCategoryId.Text, out int id) ? id : 0;

                var model = new MachineryCategoryModel
                {
                    CategoryId = categoryId,
                    CategoryCode = _txtCategoryCode.Text.Trim().ToUpperInvariant(),
                    CategoryName = _txtCategoryName.Text.Trim(),
                    Description = string.IsNullOrWhiteSpace(_txtDescription.Text) ? null : _txtDescription.Text.Trim(),
                    RequiresCertifiedOperator = _chkRequiresCertifiedOperator.Checked,
                    IsActive = _chkIsActive.Checked
                };

                int savedId = _catalogRepo.SaveCategory(model);
                ErrorHandler.ShowInfo($"La categoría '{model.CategoryName}' ({model.CategoryCode}) ha sido guardada exitosamente con ID {savedId}.", "Categoría Guardada");

                LoadData();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Guardar Categoría de Maquinaria");
            }
        }

        private void BtnDelete_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!int.TryParse(_txtCategoryId.Text, out int categoryId) || categoryId <= 0)
                {
                    ErrorHandler.ShowWarning("Seleccione una categoría existente de la lista para eliminar.", "Eliminar Categoría");
                    return;
                }

                if (!PermissionGuardService.CanDeleteCatalogRecords())
                {
                    ErrorHandler.ShowWarning("Sólo los administradores generales pueden eliminar físicamente categorías.", "Permiso Denegado");
                    return;
                }

                bool confirm = ErrorHandler.ConfirmAction(
                    $"¿Está seguro de eliminar definitivamente la categoría '{_txtCategoryName.Text}'?\n\nSi tiene modelos asociados, la operación será bloqueada por integridad referencial.",
                    "Confirmación de Eliminación");

                if (!confirm) return;

                int affected = _catalogRepo.DeleteCategory(categoryId);
                if (affected > 0)
                {
                    ErrorHandler.ShowInfo("La categoría fue eliminada correctamente del catálogo.", "Eliminación Exitosa");
                    LoadData();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Eliminación de Categoría de Maquinaria");
            }
        }
    }
}
