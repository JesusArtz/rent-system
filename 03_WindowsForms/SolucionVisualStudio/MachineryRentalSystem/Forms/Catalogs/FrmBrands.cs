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
    /// Formulario de administración y consulta de Marcas y Fabricantes de Maquinaria (dbo.Brands).
    /// </summary>
    public sealed class FrmBrands : Form
    {
        private readonly CatalogRepository _catalogRepo;

        // Búsqueda y Grilla
        private TextBox _txtSearch = null!;
        private CheckBox _chkOnlyActive = null!;
        private Button _btnSearch = null!;
        private DataGridView _dgvBrands = null!;

        // Campos de Edición
        private TextBox _txtBrandId = null!;
        private TextBox _txtBrandName = null!;
        private TextBox _txtCountryOfOrigin = null!;
        private TextBox _txtSupportWebsite = null!;
        private CheckBox _chkIsActive = null!;

        // Botonera de Acciones
        private Button _btnNew = null!;
        private Button _btnSave = null!;
        private Button _btnDelete = null!;
        private Button _btnExportCsv = null!;

        public FrmBrands(CatalogRepository? catalogRepo = null)
        {
            _catalogRepo = catalogRepo ?? new CatalogRepository();
            InitializeComponent();
            ApplyPermissions();
            LoadData();
        }

        private void InitializeComponent()
        {
            Text = "Catálogo de Marcas y Fabricantes — MachineryRentalDB";
            Size = new Size(1000, 650);
            MinimumSize = new Size(850, 550);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9.25f, FontStyle.Regular);
            BackColor = GridViewStyler.CorporateSurfaceLight;

            // Encabezado
            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 60,
                BackColor = GridViewStyler.CorporateDarkNavy,
                Padding = new Padding(20, 10, 20, 10)
            };

            var lblTitle = new Label
            {
                Text = "Catálogo de Marcas y Fabricantes de Maquinaria",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 8)
            };

            var lblSubtitle = new Label
            {
                Text = "Fabricantes internacionales de equipo pesado y ligero, país de origen y portales de soporte técnico",
                ForeColor = Color.FromArgb(200, 215, 235),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                AutoSize = true,
                Location = new Point(18, 33)
            };

            headerPanel.Controls.Add(lblTitle);
            headerPanel.Controls.Add(lblSubtitle);

            // Split Container
            var splitContainer = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 600,
                FixedPanel = FixedPanel.Panel2,
                Padding = new Padding(12)
            };

            // PANEL IZQUIERDO: Grilla y Búsqueda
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
                Text = "Buscar Marca/País:",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(2, 6, 4, 0),
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold)
            };

            _txtSearch = new TextBox
            {
                Width = 220,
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

            _dgvBrands = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvBrands, readOnly: true);
            _dgvBrands.SelectionChanged += DgvBrands_SelectionChanged;

            leftPanel.Controls.Add(_dgvBrands);
            leftPanel.Controls.Add(searchPanel);
            splitContainer.Panel1.Controls.Add(leftPanel);

            // PANEL DERECHO: Detalle
            var rightPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(8, 0, 0, 0)
            };

            var grpDetail = new GroupBox
            {
                Text = "Detalle del Fabricante",
                Dock = DockStyle.Top,
                Height = 320,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Padding = new Padding(12)
            };

            var layoutEditor = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 5,
                Padding = new Padding(6)
            };
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65f));

            var lblId = new Label { Text = "ID Marca:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 9f) };
            _txtBrandId = new TextBox { ReadOnly = true, BackColor = Color.FromArgb(235, 238, 242), Dock = DockStyle.Fill };

            var lblName = new Label { Text = "Marca *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 9f) };
            _txtBrandName = new TextBox { MaxLength = 80, Dock = DockStyle.Fill };

            var lblCountry = new Label { Text = "País Origen *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 9f) };
            _txtCountryOfOrigin = new TextBox { MaxLength = 60, Dock = DockStyle.Fill };

            var lblWeb = new Label { Text = "Portal Web:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 9f) };
            _txtSupportWebsite = new TextBox { MaxLength = 150, Dock = DockStyle.Fill };

            _chkIsActive = new CheckBox
            {
                Text = "Marca Activa en Catálogo",
                AutoSize = true,
                Checked = true,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 8.75f)
            };

            layoutEditor.Controls.Add(lblId, 0, 0);
            layoutEditor.Controls.Add(_txtBrandId, 1, 0);
            layoutEditor.Controls.Add(lblName, 0, 1);
            layoutEditor.Controls.Add(_txtBrandName, 1, 1);
            layoutEditor.Controls.Add(lblCountry, 0, 2);
            layoutEditor.Controls.Add(_txtCountryOfOrigin, 1, 2);
            layoutEditor.Controls.Add(lblWeb, 0, 3);
            layoutEditor.Controls.Add(_txtSupportWebsite, 1, 3);
            layoutEditor.Controls.Add(_chkIsActive, 1, 4);

            grpDetail.Controls.Add(layoutEditor);

            // Botonera
            var actionPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 130,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(0, 10, 0, 0)
            };

            _btnNew = GridViewStyler.CreateActionButton("Nuevo", GridViewStyler.CorporatePrimaryBlue, 330, 32);
            _btnNew.Click += (s, e) => ClearEditor();

            _btnSave = GridViewStyler.CreateActionButton("Guardar Marca", GridViewStyler.CorporateSuccessGreen, 330, 34);
            _btnSave.Click += BtnSave_Click;

            _btnDelete = GridViewStyler.CreateActionButton("Eliminar Marca", GridViewStyler.CorporateDangerRed, 330, 32);
            _btnDelete.Click += BtnDelete_Click;

            _btnExportCsv = GridViewStyler.CreateActionButton("Exportar CSV", GridViewStyler.CorporateDarkNavy, 330, 32);
            _btnExportCsv.Click += (s, e) => GridViewStyler.ExportDataGridViewToCsv(_dgvBrands, "Marcas_Fabricantes.csv");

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
                var table = _catalogRepo.GetBrands(_chkOnlyActive.Checked, _txtSearch.Text);
                _dgvBrands.DataSource = table;

                if (_dgvBrands.Columns.Contains("BrandId")) _dgvBrands.Columns["BrandId"].HeaderText = "ID";
                if (_dgvBrands.Columns.Contains("BrandName")) _dgvBrands.Columns["BrandName"].HeaderText = "Nombre de Marca";
                if (_dgvBrands.Columns.Contains("CountryOfOrigin")) _dgvBrands.Columns["CountryOfOrigin"].HeaderText = "País de Origen";
                if (_dgvBrands.Columns.Contains("SupportWebsite")) _dgvBrands.Columns["SupportWebsite"].HeaderText = "Sitio Web";
                if (_dgvBrands.Columns.Contains("IsActive")) _dgvBrands.Columns["IsActive"].HeaderText = "Activa";
                if (_dgvBrands.Columns.Contains("CreatedAt")) _dgvBrands.Columns["CreatedAt"].HeaderText = "Fecha Registro";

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
            if (_dgvBrands.CurrentRow == null || _dgvBrands.CurrentRow.DataBoundItem == null)
                return;

            if (_dgvBrands.CurrentRow.DataBoundItem is DataRowView rowView)
            {
                var row = rowView.Row;
                _txtBrandId.Text = row["BrandId"].ToString();
                _txtBrandName.Text = row["BrandName"].ToString();
                _txtCountryOfOrigin.Text = row["CountryOfOrigin"].ToString();
                _txtSupportWebsite.Text = row["SupportWebsite"] != DBNull.Value ? row["SupportWebsite"].ToString() : string.Empty;
                _chkIsActive.Checked = row["IsActive"] != DBNull.Value && Convert.ToBoolean(row["IsActive"]);
            }
        }

        private void ClearEditor()
        {
            _txtBrandId.Text = string.Empty;
            _txtBrandName.Text = string.Empty;
            _txtCountryOfOrigin.Text = string.Empty;
            _txtSupportWebsite.Text = string.Empty;
            _chkIsActive.Checked = true;
            _txtBrandName.Focus();
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!ValidationHelper.IsNotEmpty(_txtBrandName.Text))
                {
                    ErrorHandler.ShowWarning("El nombre de la marca es obligatorio.", "Validación de Marca");
                    _txtBrandName.Focus();
                    return;
                }

                if (!ValidationHelper.IsNotEmpty(_txtCountryOfOrigin.Text))
                {
                    ErrorHandler.ShowWarning("El país de origen del fabricante es obligatorio.", "Validación de Marca");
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
                ErrorHandler.ShowInfo($"La marca '{model.BrandName}' ({model.CountryOfOrigin}) ha sido guardada con ID {savedId}.", "Marca Guardada");

                LoadData();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Guardar Marca o Fabricante");
            }
        }

        private void BtnDelete_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!int.TryParse(_txtBrandId.Text, out int brandId) || brandId <= 0)
                {
                    ErrorHandler.ShowWarning("Seleccione una marca existente para eliminar.", "Eliminar Marca");
                    return;
                }

                if (!PermissionGuardService.CanDeleteCatalogRecords())
                {
                    ErrorHandler.ShowWarning("Sólo los administradores generales pueden eliminar físicamente marcas.", "Permiso Denegado");
                    return;
                }

                bool confirm = ErrorHandler.ConfirmAction(
                    $"¿Está seguro de eliminar definitivamente la marca '{_txtBrandName.Text}'?\n\nSi existen modelos de maquinaria registrados con esta marca, SQL Server impedirá el borrado por FK.",
                    "Confirmación de Eliminación");

                if (!confirm) return;

                int affected = _catalogRepo.DeleteBrand(brandId);
                if (affected > 0)
                {
                    ErrorHandler.ShowInfo("La marca fue eliminada correctamente del catálogo.", "Eliminación Exitosa");
                    LoadData();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Eliminación de Marca");
            }
        }
    }
}
