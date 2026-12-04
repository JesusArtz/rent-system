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
    /// Formulario de administración y consulta de Marcas y Fabricantes de Maquinaria.
    /// </summary>
    public sealed class FrmBrands : Form
    {
        private readonly CatalogRepository _catalogRepo;
        private readonly ToolTip _toolTip = new();

        private TextBox _txtSearch = null!;
        private CheckBox _chkOnlyActive = null!;
        private Button _btnSearch = null!;
        private Button _btnExportCsv = null!;
        private DataGridView _dgvBrands = null!;
        private Label _lblCount = null!;

        private Panel _modeBanner = null!;
        private Label _lblModeBanner = null!;
        private TextBox _txtBrandId = null!;
        private TextBox _txtBrandName = null!;
        private TextBox _txtCountryOfOrigin = null!;
        private TextBox _txtSupportWebsite = null!;
        private CheckBox _chkIsActive = null!;

        private Button _btnNew = null!;
        private Button _btnSave = null!;
        private Button _btnDelete = null!;

        public FrmBrands(CatalogRepository? catalogRepo = null)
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
                "Catálogo de Marcas y Fabricantes",
                new Size(1060, 680),
                new Size(880, 560));

            var headerPanel = UITheme.CreateModuleHeader(
                "Marcas y Fabricantes de Maquinaria",
                "Administra los fabricantes de equipo pesado y ligero, su país de origen y sitio de soporte técnico.",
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

            // IZQUIERDA: Listado
            var listCard = UITheme.CreateCard("Listado de Marcas", out var leftBody, bodyPadding: new Padding(12, 8, 12, 0));

            var searchPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 4, 0, 4)
            };

            _txtSearch = UITheme.CreateSearchBox("Buscar por marca o país...", 230);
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

            _btnExportCsv = UITheme.CreateSecondaryButton("Exportar CSV", 112, 30, _toolTip, "Exportar tabla actual a archivo CSV");
            _btnExportCsv.Margin = new Padding(2, 2, 0, 0);
            _btnExportCsv.Click += (_, _) => GridViewStyler.ExportDataGridViewToCsv(_dgvBrands, "Marcas_Fabricantes.csv");

            searchPanel.Controls.AddRange(new Control[] { _txtSearch, _chkOnlyActive, _btnSearch, _btnExportCsv });

            _dgvBrands = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvBrands, readOnly: true);
            _dgvBrands.SelectionChanged += DgvBrands_SelectionChanged;

            var footer = UITheme.CreateGridFooter(out _lblCount);

            leftBody.Controls.Add(_dgvBrands);
            leftBody.Controls.Add(footer);
            leftBody.Controls.Add(searchPanel);
            splitContainer.Panel1.Controls.Add(listCard);

            // DERECHA: Ficha de edición
            var editorCard = UITheme.CreateCard(
                "Ficha del Fabricante",
                out var rightBody,
                subtitle: "Selecciona una marca de la lista para editarla o haz clic en 'Nueva' para registrar otra.",
                accentColor: UITheme.Primary,
                bodyPadding: new Padding(14, 12, 14, 14));

            var rightScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = UITheme.CardBg };

            _modeBanner = UITheme.CreateEditorModeBanner(out _lblModeBanner);

            var layoutEditor = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 205,
                ColumnCount = 2,
                RowCount = 5,
                Padding = new Padding(0, 10, 0, 6)
            };
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 118f));
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            for (int r = 0; r < 5; r++)
                layoutEditor.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));

            _txtBrandId = new TextBox { ReadOnly = true, BackColor = UITheme.ReadOnlyBg, Dock = DockStyle.Fill, PlaceholderText = "Automático" };
            _txtBrandName = new TextBox { MaxLength = 80, Dock = DockStyle.Fill, PlaceholderText = "Ej. Caterpillar, Komatsu, Bobcat" };
            _txtCountryOfOrigin = new TextBox { MaxLength = 60, Dock = DockStyle.Fill, PlaceholderText = "Ej. Estados Unidos, Japón" };
            _txtSupportWebsite = new TextBox { MaxLength = 150, Dock = DockStyle.Fill, PlaceholderText = "https://www.fabricante.com (opcional)" };
            _chkIsActive = new CheckBox
            {
                Text = "Marca activa en el catálogo",
                AutoSize = true,
                Checked = true,
                Anchor = AnchorStyles.Left,
                Font = UITheme.FontBody,
                ForeColor = UITheme.TextPrimary
            };

            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("ID:"), 0, 0);
            layoutEditor.Controls.Add(_txtBrandId, 1, 0);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Nombre", required: true), 0, 1);
            layoutEditor.Controls.Add(_txtBrandName, 1, 1);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("País de origen", required: true), 0, 2);
            layoutEditor.Controls.Add(_txtCountryOfOrigin, 1, 2);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Portal web:"), 0, 3);
            layoutEditor.Controls.Add(_txtSupportWebsite, 1, 3);
            layoutEditor.Controls.Add(_chkIsActive, 1, 4);

            _btnNew = UITheme.CreateSecondaryButton("+ Nueva Marca", 140, 36, _toolTip, "Limpiar el formulario para capturar una marca nueva");
            _btnNew.Click += (_, _) => ClearEditor();

            _btnSave = UITheme.CreateSuccessButton("Guardar Cambios", 140, 36, _toolTip, "Guardar marca nueva o cambios en la marca seleccionada");
            _btnSave.Click += BtnSave_Click;

            _btnDelete = UITheme.CreateDangerButton("Eliminar Marca", 140, 36, _toolTip, "Eliminar definitivamente (sólo Administrador)");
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
                var table = _catalogRepo.GetBrands(_chkOnlyActive.Checked, _txtSearch.Text);
                _dgvBrands.DataSource = table;

                GridViewStyler.FormatColumn(_dgvBrands, "BrandId", "ID", fillWeight: 40f);
                GridViewStyler.FormatColumn(_dgvBrands, "BrandName", "Marca / Fabricante", fillWeight: 130f);
                GridViewStyler.FormatColumn(_dgvBrands, "CountryOfOrigin", "País de Origen", fillWeight: 105f);
                GridViewStyler.FormatColumn(_dgvBrands, "SupportWebsite", "Portal Web", fillWeight: 140f);
                GridViewStyler.FormatColumn(_dgvBrands, "IsActive", "Activa", fillWeight: 55f);
                GridViewStyler.FormatColumn(_dgvBrands, "CreatedAt", "Registro", fillWeight: 80f);

                UITheme.UpdateGridCount(_lblCount, table.Rows.Count, "marca", "marcas");

                if (table.Rows.Count > 0)
                {
                    _dgvBrands.Rows[0].Selected = true;
                    DgvBrands_SelectionChanged(null, EventArgs.Empty);
                }
                else
                {
                    ClearEditor();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Catálogo de Marcas");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void DgvBrands_SelectionChanged(object? sender, EventArgs e)
        {
            if (_dgvBrands.CurrentRow?.DataBoundItem is DataRowView rowView)
            {
                var row = rowView.Row;
                string id = row["BrandId"].ToString() ?? string.Empty;
                string name = row["BrandName"].ToString() ?? string.Empty;

                _txtBrandId.Text = id;
                _txtBrandName.Text = name;
                _txtCountryOfOrigin.Text = row["CountryOfOrigin"].ToString();
                _txtSupportWebsite.Text = row["SupportWebsite"] != DBNull.Value ? row["SupportWebsite"].ToString() : string.Empty;
                _chkIsActive.Checked = row["IsActive"] != DBNull.Value && Convert.ToBoolean(row["IsActive"]);

                UITheme.SetEditorMode(_modeBanner, _lblModeBanner, isNew: false, $"{name} (#{id})");
            }
        }

        private void ClearEditor()
        {
            _txtBrandId.Text = string.Empty;
            _txtBrandName.Text = string.Empty;
            _txtCountryOfOrigin.Text = string.Empty;
            _txtSupportWebsite.Text = string.Empty;
            _chkIsActive.Checked = true;
            UITheme.SetEditorMode(_modeBanner, _lblModeBanner, isNew: true);
            _txtBrandName.Focus();
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!ValidationHelper.IsNotEmpty(_txtBrandName.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa el nombre de la marca.", "Campo Obligatorio");
                    _txtBrandName.Focus();
                    return;
                }

                if (!ValidationHelper.IsNotEmpty(_txtCountryOfOrigin.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa el país de origen del fabricante.", "Campo Obligatorio");
                    _txtCountryOfOrigin.Focus();
                    return;
                }

                int brandId = int.TryParse(_txtBrandId.Text, out int id) ? id : 0;

                var model = new BrandModel
                {
                    BrandId = brandId,
                    BrandName = _txtBrandName.Text.Trim(),
                    CountryOfOrigin = _txtCountryOfOrigin.Text.Trim(),
                    SupportWebsite = string.IsNullOrWhiteSpace(_txtSupportWebsite.Text) ? null : _txtSupportWebsite.Text.Trim(),
                    IsActive = _chkIsActive.Checked
                };

                int savedId = _catalogRepo.SaveBrand(model);
                ErrorHandler.ShowInfo($"La marca '{model.BrandName}' ({model.CountryOfOrigin}) se guardó correctamente (ID #{savedId}).", "Marca Guardada");

                LoadData();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Guardar Marca");
            }
        }

        private void BtnDelete_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!int.TryParse(_txtBrandId.Text, out int brandId) || brandId <= 0)
                {
                    ErrorHandler.ShowWarning("Selecciona una marca existente de la lista para eliminarla.", "Eliminar Marca");
                    return;
                }

                if (!PermissionGuardService.CanDeleteCatalogRecords())
                {
                    ErrorHandler.ShowWarning("Sólo los Administradores pueden eliminar registros del catálogo.", "Permiso Restringido");
                    return;
                }

                bool confirm = ErrorHandler.ConfirmAction(
                    $"¿Deseas eliminar definitivamente la marca '{_txtBrandName.Text}'?\n\nNota: Si existen modelos asociados a esta marca, el sistema impedirá el borrado para proteger la integridad del inventario.",
                    "Confirmar Eliminación");

                if (!confirm) return;

                int affected = _catalogRepo.DeleteBrand(brandId);
                if (affected > 0)
                {
                    ErrorHandler.ShowInfo("La marca fue eliminada correctamente.", "Eliminación Exitosa");
                    LoadData();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Eliminar Marca");
            }
        }
    }
}
