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
    /// Formulario de administración y consulta de Categorías de Maquinaria.
    /// </summary>
    public sealed class FrmMachineryCategories : Form
    {
        private readonly CatalogRepository _catalogRepo;
        private readonly ToolTip _toolTip = new();

        private TextBox _txtSearch = null!;
        private CheckBox _chkOnlyActive = null!;
        private Button _btnSearch = null!;
        private Button _btnExportCsv = null!;
        private DataGridView _dgvCategories = null!;
        private Label _lblCount = null!;

        private Panel _modeBanner = null!;
        private Label _lblModeBanner = null!;
        private TextBox _txtCategoryId = null!;
        private TextBox _txtCategoryCode = null!;
        private TextBox _txtCategoryName = null!;
        private TextBox _txtDescription = null!;
        private CheckBox _chkRequiresCertifiedOperator = null!;
        private CheckBox _chkIsActive = null!;

        private Button _btnNew = null!;
        private Button _btnSave = null!;
        private Button _btnDelete = null!;

        public FrmMachineryCategories(CatalogRepository? catalogRepo = null)
        {
            _catalogRepo = catalogRepo ?? new CatalogRepository();
            InitializeComponent();
            ApplyPermissions();
            LoadData();
        }

        private void InitializeComponent()
        {
            UITheme.ConfigureModuleForm(
                this,
                "Catálogo de Categorías de Maquinaria",
                new Size(1060, 680),
                new Size(880, 560));

            var headerPanel = UITheme.CreateModuleHeader(
                "Categorías de Maquinaria",
                "Clasificación operativa de equipos ligeros y pesados, requisitos de certificación de operador y disponibilidad.",
                badgeText: "Catálogo Base");

            var readOnlyBanner = UITheme.CreateReadOnlyNoticeBanner();

            var bodyWrap = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16, 12, 16, 14),
                BackColor = UITheme.CanvasBg
            };

            var splitContainer = UITheme.CreateSplitContainer(
                Orientation.Vertical,
                initialDistance: 740,
                fixedPanel: FixedPanel.Panel2,
                fixedPanel2Size: 400);

            // IZQUIERDA: Búsqueda y listado
            var listCard = UITheme.CreateCard("Listado de Categorías", out var leftBody, bodyPadding: new Padding(12, 8, 12, 0));

            var searchPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 4, 0, 4)
            };

            _txtSearch = UITheme.CreateSearchBox("Buscar por código o nombre...", 230);
            _txtSearch.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) LoadData(); };

            _chkOnlyActive = new CheckBox
            {
                Text = "Sólo activas",
                AutoSize = true,
                Checked = false,
                Font = UITheme.FontBody,
                ForeColor = UITheme.TextPrimary,
                Margin = new Padding(4, 7, 10, 0)
            };
            _chkOnlyActive.CheckedChanged += (_, _) => LoadData();

            _btnSearch = UITheme.CreatePrimaryButton("Buscar", 86, 30);
            _btnSearch.Margin = new Padding(2, 2, 6, 0);
            _btnSearch.Click += (_, _) => LoadData();

            _btnExportCsv = UITheme.CreateSecondaryButton("Exportar CSV", 112, 30, _toolTip, "Exportar categorías a archivo CSV");
            _btnExportCsv.Margin = new Padding(2, 2, 0, 0);
            _btnExportCsv.Click += (_, _) => GridViewStyler.ExportDataGridViewToCsv(_dgvCategories, "Categorias_Maquinaria.csv");

            searchPanel.Controls.AddRange(new Control[] { _txtSearch, _chkOnlyActive, _btnSearch, _btnExportCsv });

            _dgvCategories = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvCategories, readOnly: true);
            _dgvCategories.SelectionChanged += DgvCategories_SelectionChanged;

            var footer = UITheme.CreateGridFooter(out _lblCount);

            leftBody.Controls.Add(_dgvCategories);
            leftBody.Controls.Add(footer);
            leftBody.Controls.Add(searchPanel);
            splitContainer.Panel1.Controls.Add(listCard);

            // DERECHA: Ficha de edición
            var editorCard = UITheme.CreateCard(
                "Detalle de la Categoría",
                out var rightBody,
                subtitle: "Define código interno, nombre comercial y si la categoría exige operador certificado.",
                accentColor: UITheme.Primary,
                bodyPadding: new Padding(14, 12, 14, 14));

            var rightScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = UITheme.CardBg };

            _modeBanner = UITheme.CreateEditorModeBanner(out _lblModeBanner);

            var layoutEditor = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 285,
                ColumnCount = 2,
                RowCount = 6,
                Padding = new Padding(0, 10, 0, 6)
            };
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118f));
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            layoutEditor.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
            layoutEditor.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
            layoutEditor.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
            layoutEditor.RowStyles.Add(new RowStyle(SizeType.Absolute, 84f));
            layoutEditor.RowStyles.Add(new RowStyle(SizeType.Absolute, 32f));
            layoutEditor.RowStyles.Add(new RowStyle(SizeType.Absolute, 32f));

            _txtCategoryId = new TextBox { ReadOnly = true, BackColor = UITheme.ReadOnlyBg, Dock = DockStyle.Fill, PlaceholderText = "Automático" };
            _txtCategoryCode = new TextBox { MaxLength = 15, Dock = DockStyle.Fill, CharacterCasing = CharacterCasing.Upper, PlaceholderText = "Ej. EXC-PES" };
            _txtCategoryName = new TextBox { MaxLength = 80, Dock = DockStyle.Fill, PlaceholderText = "Ej. Excavación Pesada" };
            _txtDescription = new TextBox
            {
                Multiline = true,
                MaxLength = 250,
                Dock = DockStyle.Fill,
                ScrollBars = ScrollBars.Vertical,
                PlaceholderText = "Describe brevemente el tipo de obra y alcance operativo..."
            };

            _chkRequiresCertifiedOperator = new CheckBox
            {
                Text = "Requiere operador certificado",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Font = UITheme.FontBody,
                ForeColor = UITheme.TextPrimary
            };

            _chkIsActive = new CheckBox
            {
                Text = "Categoría activa en inventario",
                AutoSize = true,
                Checked = true,
                Anchor = AnchorStyles.Left,
                Font = UITheme.FontBody,
                ForeColor = UITheme.TextPrimary
            };

            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("ID:"), 0, 0);
            layoutEditor.Controls.Add(_txtCategoryId, 1, 0);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Código", required: true), 0, 1);
            layoutEditor.Controls.Add(_txtCategoryCode, 1, 1);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Nombre", required: true), 0, 2);
            layoutEditor.Controls.Add(_txtCategoryName, 1, 2);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Descripción:"), 0, 3);
            layoutEditor.Controls.Add(_txtDescription, 1, 3);
            layoutEditor.Controls.Add(_chkRequiresCertifiedOperator, 1, 4);
            layoutEditor.Controls.Add(_chkIsActive, 1, 5);

            _btnNew = UITheme.CreateSecondaryButton("+ Nueva Categoría", 140, 36, _toolTip, "Limpiar los campos para crear una categoría nueva");
            _btnNew.Click += (_, _) => ClearEditor();

            _btnSave = UITheme.CreateSuccessButton("Guardar Cambios", 140, 36);
            _btnSave.Click += BtnSave_Click;

            _btnDelete = UITheme.CreateDangerButton("Eliminar Categoría", 140, 36, _toolTip, "Eliminar definitivamente (sólo Administrador)");
            _btnDelete.Click += BtnDelete_Click;

            var actions = UITheme.CreateActionGrid(2, _btnNew, _btnSave, _btnDelete);

            rightScroll.Controls.Add(actions);
            rightScroll.Controls.Add(layoutEditor);
            rightScroll.Controls.Add(_modeBanner);
            rightBody.Controls.Add(rightScroll);

            splitContainer.Panel2.Controls.Add(editorCard);
            bodyWrap.Controls.Add(splitContainer);

            Controls.Add(bodyWrap);
            if (readOnlyBanner != null) Controls.Add(readOnlyBanner);
            Controls.Add(headerPanel);
        }

        private void ApplyPermissions()
        {
            PermissionGuardService.ApplyCrudPermissions(_btnSave, _btnDelete);
            _btnNew.Enabled = _btnSave.Enabled;
        }

        private void LoadData()
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                var table = _catalogRepo.GetCategories(_chkOnlyActive.Checked, _txtSearch.Text);
                _dgvCategories.DataSource = table;

                GridViewStyler.FormatColumn(_dgvCategories, "CategoryId", "ID", fillWeight: 38f);
                GridViewStyler.FormatColumn(_dgvCategories, "CategoryCode", "Código", fillWeight: 80f);
                GridViewStyler.FormatColumn(_dgvCategories, "CategoryName", "Categoría", fillWeight: 130f);
                GridViewStyler.FormatColumn(_dgvCategories, "Description", "Descripción", fillWeight: 165f);
                GridViewStyler.FormatColumn(_dgvCategories, "RequiresCertifiedOperator", "Certificado", fillWeight: 70f);
                GridViewStyler.FormatColumn(_dgvCategories, "IsActive", "Activa", fillWeight: 55f);
                GridViewStyler.FormatColumn(_dgvCategories, "CreatedAt", "Registro", fillWeight: 80f);

                UITheme.UpdateGridCount(_lblCount, table.Rows.Count, "categoría", "categorías");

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
                ErrorHandler.HandleException(ex, "Carga de Categorías");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void DgvCategories_SelectionChanged(object? sender, EventArgs e)
        {
            if (_dgvCategories.CurrentRow?.DataBoundItem is DataRowView rowView)
            {
                var row = rowView.Row;
                string id = row["CategoryId"].ToString() ?? string.Empty;
                string code = row["CategoryCode"].ToString() ?? string.Empty;
                string name = row["CategoryName"].ToString() ?? string.Empty;

                _txtCategoryId.Text = id;
                _txtCategoryCode.Text = code;
                _txtCategoryName.Text = name;
                _txtDescription.Text = row["Description"] != DBNull.Value ? row["Description"].ToString() : string.Empty;
                _chkRequiresCertifiedOperator.Checked = row["RequiresCertifiedOperator"] != DBNull.Value && Convert.ToBoolean(row["RequiresCertifiedOperator"]);
                _chkIsActive.Checked = row["IsActive"] != DBNull.Value && Convert.ToBoolean(row["IsActive"]);

                UITheme.SetEditorMode(_modeBanner, _lblModeBanner, isNew: false, $"{code} · {name}");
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
            UITheme.SetEditorMode(_modeBanner, _lblModeBanner, isNew: true);
            _txtCategoryCode.Focus();
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!ValidationHelper.IsNotEmpty(_txtCategoryCode.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa el código de la categoría.", "Campo Obligatorio");
                    _txtCategoryCode.Focus();
                    return;
                }

                if (!ValidationHelper.IsNotEmpty(_txtCategoryName.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa el nombre de la categoría.", "Campo Obligatorio");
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
                ErrorHandler.ShowInfo($"La categoría '{model.CategoryName}' ({model.CategoryCode}) se guardó correctamente (ID #{savedId}).", "Categoría Guardada");

                LoadData();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Guardar Categoría");
            }
        }

        private void BtnDelete_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!int.TryParse(_txtCategoryId.Text, out int categoryId) || categoryId <= 0)
                {
                    ErrorHandler.ShowWarning("Selecciona una categoría existente de la lista para eliminarla.", "Eliminar Categoría");
                    return;
                }

                if (!PermissionGuardService.CanDeleteCatalogRecords())
                {
                    ErrorHandler.ShowWarning("Sólo los Administradores pueden eliminar registros del catálogo.", "Permiso Restringido");
                    return;
                }

                bool confirm = ErrorHandler.ConfirmAction(
                    $"¿Deseas eliminar definitivamente la categoría '{_txtCategoryName.Text}'?\n\nSi tiene modelos asociados, el sistema impedirá el borrado para mantener la consistencia del catálogo.",
                    "Confirmar Eliminación");

                if (!confirm) return;

                int affected = _catalogRepo.DeleteCategory(categoryId);
                if (affected > 0)
                {
                    ErrorHandler.ShowInfo("La categoría fue eliminada correctamente.", "Eliminación Exitosa");
                    LoadData();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Eliminar Categoría");
            }
        }
    }
}
