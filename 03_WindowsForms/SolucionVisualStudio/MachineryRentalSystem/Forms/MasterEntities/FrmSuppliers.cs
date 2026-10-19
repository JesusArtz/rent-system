using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MachineryRentalSystem.Data.Repositories;
using MachineryRentalSystem.Models;
using MachineryRentalSystem.Services;
using MachineryRentalSystem.Utils.Helpers;

namespace MachineryRentalSystem.Forms.MasterEntities
{
    /// <summary>
    /// Formulario de administración y consulta de Proveedores y Talleres Mecánicos Externos.
    /// Incluye evaluación de tiempos de entrega (LeadTimeDays) y calificación de servicio (RatingScore 1.00 a 5.00).
    /// </summary>
    public sealed class FrmSuppliers : Form
    {
        private readonly SupplierRepository _supplierRepo;
        private readonly CatalogRepository _catalogRepo;

        // Grilla Principal y Filtros
        private TextBox _txtSearch = null!;
        private CheckBox _chkOnlyActive = null!;
        private Button _btnSearch = null!;
        private DataGridView _dgvSuppliers = null!;

        // Controles de Edición
        private TextBox _txtSupplierId = null!;
        private TextBox _txtSupplierCode = null!;
        private TextBox _txtCompanyName = null!;
        private TextBox _txtTaxId = null!;
        private TextBox _txtContactName = null!;
        private TextBox _txtEmail = null!;
        private TextBox _txtPhone = null!;
        private TextBox _txtAddressLine = null!;
        private ComboBox _cboPaymentMethod = null!;
        private NumericUpDown _numLeadTimeDays = null!;
        private NumericUpDown _numRatingScore = null!;
        private CheckBox _chkIsActive = null!;

        // Botonera de Acciones
        private Button _btnNew = null!;
        private Button _btnSave = null!;
        private Button _btnDeactivate = null!;
        private Button _btnExportCsv = null!;

        public FrmSuppliers(SupplierRepository? supplierRepo = null, CatalogRepository? catalogRepo = null)
        {
            _supplierRepo = supplierRepo ?? new SupplierRepository();
            _catalogRepo = catalogRepo ?? new CatalogRepository();

            InitializeComponent();
            ApplyPermissions();
            LoadPaymentMethods();
            LoadData();
        }

        private void InitializeComponent()
        {
            Text = "Gestión de Proveedores y Talleres Externos — MachineryRentalDB";
            Size = new Size(1180, 720);
            MinimumSize = new Size(1000, 620);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9.25f, FontStyle.Regular);
            BackColor = GridViewStyler.CorporateSurfaceLight;

            // 1. Encabezado Corporativo
            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 65,
                BackColor = GridViewStyler.CorporateDarkNavy,
                Padding = new Padding(20, 10, 20, 10)
            };

            var lblTitle = new Label
            {
                Text = "Gestión de Proveedores y Talleres de Servicio",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 8)
            };

            var lblSubtitle = new Label
            {
                Text = "Catálogo de proveedores de refacciones, tiempos de respuesta (Lead Time) y evaluación de calidad (1 a 5 estrellas)",
                ForeColor = Color.FromArgb(200, 220, 245),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                AutoSize = true,
                Location = new Point(18, 33)
            };

            headerPanel.Controls.Add(lblTitle);
            headerPanel.Controls.Add(lblSubtitle);

            // 2. Contenedor Dividido Principal
            var mainSplit = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 700,
                FixedPanel = FixedPanel.Panel2,
                Padding = new Padding(10)
            };

            // PANEL IZQUIERDO: Filtros y Grilla de Proveedores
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
                Width = 260,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(4, 3, 8, 3)
            };
            _txtSearch.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) LoadData(); };

            _chkOnlyActive = new CheckBox
            {
                Text = "Sólo Activos",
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

            _dgvSuppliers = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvSuppliers, readOnly: true);
            _dgvSuppliers.SelectionChanged += DgvSuppliers_SelectionChanged;

            leftPanel.Controls.Add(_dgvSuppliers);
            leftPanel.Controls.Add(searchPanel);
            mainSplit.Panel1.Controls.Add(leftPanel);

            // PANEL DERECHO: Ficha de Edición y Botones de Acción
            var rightPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(8, 0, 0, 0)
            };

            var grpEditor = new GroupBox
            {
                Text = "Ficha del Proveedor",
                Dock = DockStyle.Top,
                Height = 440,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                ForeColor = GridViewStyler.CorporateDarkNavy,
                Padding = new Padding(12)
            };

            var layoutEditor = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 11,
                Padding = new Padding(4)
            };
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38f));
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62f));

            var lblId = new Label { Text = "ID Proveedor:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _txtSupplierId = new TextBox { ReadOnly = true, BackColor = Color.FromArgb(235, 238, 242), Dock = DockStyle.Fill };

            var lblCode = new Label { Text = "Código *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _txtSupplierCode = new TextBox { MaxLength = 20, Dock = DockStyle.Fill };

            var lblCompany = new Label { Text = "Razón Social *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _txtCompanyName = new TextBox { MaxLength = 120, Dock = DockStyle.Fill };

            var lblTaxId = new Label { Text = "RFC / Tax ID *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _txtTaxId = new TextBox { MaxLength = 20, Dock = DockStyle.Fill };

            var lblContact = new Label { Text = "Contacto *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _txtContactName = new TextBox { MaxLength = 100, Dock = DockStyle.Fill };

            var lblEmail = new Label { Text = "Correo *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _txtEmail = new TextBox { MaxLength = 100, Dock = DockStyle.Fill };

            var lblPhone = new Label { Text = "Teléfono *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _txtPhone = new TextBox { MaxLength = 25, Dock = DockStyle.Fill };

            var lblAddress = new Label { Text = "Dirección:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _txtAddressLine = new TextBox { MaxLength = 200, Dock = DockStyle.Fill };

            var lblPayment = new Label { Text = "Forma de Pago:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _cboPaymentMethod = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };

            var lblLeadTime = new Label { Text = "Entrega (días):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _numLeadTimeDays = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 365,
                DecimalPlaces = 0,
                Increment = 1,
                Dock = DockStyle.Fill,
                Value = 3
            };

            var lblRating = new Label { Text = "Calificación (1-5):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _numRatingScore = new NumericUpDown
            {
                Minimum = 1.00m,
                Maximum = 5.00m,
                DecimalPlaces = 2,
                Increment = 0.25m,
                Dock = DockStyle.Fill,
                Value = 5.00m
            };

            layoutEditor.Controls.Add(lblId, 0, 0);
            layoutEditor.Controls.Add(_txtSupplierId, 1, 0);
            layoutEditor.Controls.Add(lblCode, 0, 1);
            layoutEditor.Controls.Add(_txtSupplierCode, 1, 1);
            layoutEditor.Controls.Add(lblCompany, 0, 2);
            layoutEditor.Controls.Add(_txtCompanyName, 1, 2);
            layoutEditor.Controls.Add(lblTaxId, 0, 3);
            layoutEditor.Controls.Add(_txtTaxId, 1, 3);
            layoutEditor.Controls.Add(lblContact, 0, 4);
            layoutEditor.Controls.Add(_txtContactName, 1, 4);
            layoutEditor.Controls.Add(lblEmail, 0, 5);
            layoutEditor.Controls.Add(_txtEmail, 1, 5);
            layoutEditor.Controls.Add(lblPhone, 0, 6);
            layoutEditor.Controls.Add(_txtPhone, 1, 6);
            layoutEditor.Controls.Add(lblAddress, 0, 7);
            layoutEditor.Controls.Add(_txtAddressLine, 1, 7);
            layoutEditor.Controls.Add(lblPayment, 0, 8);
            layoutEditor.Controls.Add(_cboPaymentMethod, 1, 8);
            layoutEditor.Controls.Add(lblLeadTime, 0, 9);
            layoutEditor.Controls.Add(_numLeadTimeDays, 1, 9);
            layoutEditor.Controls.Add(lblRating, 0, 10);
            layoutEditor.Controls.Add(_numRatingScore, 1, 10);

            grpEditor.Controls.Add(layoutEditor);

            // Panel de Acciones y Botones
            var bottomActions = new Panel
            {
                Dock = DockStyle.Top,
                Height = 180,
                Padding = new Padding(0, 8, 0, 0)
            };

            _chkIsActive = new CheckBox
            {
                Text = "Proveedor Activo para Compras y Mantenimientos",
                AutoSize = true,
                Checked = true,
                Dock = DockStyle.Top,
                Font = new Font("Segoe UI", 8.75f)
            };

            var actionFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 140,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(0, 8, 0, 0)
            };

            _btnNew = GridViewStyler.CreateActionButton("Nuevo / Limpiar", GridViewStyler.CorporatePrimaryBlue, 400, 30);
            _btnNew.Click += (s, e) => ClearEditor();

            _btnSave = GridViewStyler.CreateActionButton("Guardar Proveedor", GridViewStyler.CorporateSuccessGreen, 400, 32);
            _btnSave.Click += BtnSave_Click;

            _btnDeactivate = GridViewStyler.CreateActionButton("Desactivar Proveedor", GridViewStyler.CorporateDangerRed, 400, 30);
            _btnDeactivate.Click += BtnDeactivate_Click;

            _btnExportCsv = GridViewStyler.CreateActionButton("Exportar CSV", GridViewStyler.CorporateDarkNavy, 400, 30);
            _btnExportCsv.Click += (s, e) => GridViewStyler.ExportDataGridViewToCsv(_dgvSuppliers, "Proveedores_MachineryRental.csv");

            actionFlow.Controls.Add(_btnNew);
            actionFlow.Controls.Add(_btnSave);
            actionFlow.Controls.Add(_btnDeactivate);
            actionFlow.Controls.Add(_btnExportCsv);

            bottomActions.Controls.Add(actionFlow);
            bottomActions.Controls.Add(_chkIsActive);

            rightPanel.Controls.Add(bottomActions);
            rightPanel.Controls.Add(grpEditor);
            mainSplit.Panel2.Controls.Add(rightPanel);

            Controls.Add(mainSplit);
            Controls.Add(headerPanel);
        }

        private void ApplyPermissions()
        {
            PermissionGuardService.ApplyCrudPermissions(_btnSave, _btnDeactivate, allowOperatorWrite: true);
        }

        private void LoadPaymentMethods()
        {
            try
            {
                var dtPayments = _catalogRepo.GetPaymentMethods(onlyActive: true);
                _cboPaymentMethod.DataSource = dtPayments;
                _cboPaymentMethod.DisplayMember = "MethodName";
                _cboPaymentMethod.ValueMember = "PaymentMethodId";
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Métodos de Pago");
            }
        }

        private void LoadData()
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                bool? onlyActive = _chkOnlyActive.Checked ? true : null;
                var table = _supplierRepo.GetSuppliers(_txtSearch.Text, onlyActive);
                _dgvSuppliers.DataSource = table;

                if (_dgvSuppliers.Columns.Contains("SupplierId")) _dgvSuppliers.Columns["SupplierId"].HeaderText = "ID";
                if (_dgvSuppliers.Columns.Contains("SupplierCode")) _dgvSuppliers.Columns["SupplierCode"].HeaderText = "Código";
                if (_dgvSuppliers.Columns.Contains("CompanyName")) _dgvSuppliers.Columns["CompanyName"].HeaderText = "Razón Social";
                if (_dgvSuppliers.Columns.Contains("TaxId")) _dgvSuppliers.Columns["TaxId"].HeaderText = "RFC";
                if (_dgvSuppliers.Columns.Contains("ContactName")) _dgvSuppliers.Columns["ContactName"].HeaderText = "Contacto";
                if (_dgvSuppliers.Columns.Contains("Phone")) _dgvSuppliers.Columns["Phone"].HeaderText = "Teléfono";
                if (_dgvSuppliers.Columns.Contains("PaymentMethodName")) _dgvSuppliers.Columns["PaymentMethodName"].HeaderText = "Forma Pago";
                if (_dgvSuppliers.Columns.Contains("LeadTimeDays")) _dgvSuppliers.Columns["LeadTimeDays"].HeaderText = "Entrega (días)";
                if (_dgvSuppliers.Columns.Contains("RatingScore")) _dgvSuppliers.Columns["RatingScore"].HeaderText = "Calificación (★)";
                if (_dgvSuppliers.Columns.Contains("IsActive")) _dgvSuppliers.Columns["IsActive"].HeaderText = "Activo";

                // Ocultar columnas técnicas
                if (_dgvSuppliers.Columns.Contains("Email")) _dgvSuppliers.Columns["Email"].Visible = false;
                if (_dgvSuppliers.Columns.Contains("AddressLine")) _dgvSuppliers.Columns["AddressLine"].Visible = false;
                if (_dgvSuppliers.Columns.Contains("PaymentMethodId")) _dgvSuppliers.Columns["PaymentMethodId"].Visible = false;
                if (_dgvSuppliers.Columns.Contains("CreatedAt")) _dgvSuppliers.Columns["CreatedAt"].Visible = false;

                if (table.Rows.Count > 0)
                {
                    _dgvSuppliers.Rows[0].Selected = true;
                    DgvSuppliers_SelectionChanged(null, EventArgs.Empty);
                }
                else
                {
                    ClearEditor();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Proveedores");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void DgvSuppliers_SelectionChanged(object? sender, EventArgs e)
        {
            if (_dgvSuppliers.CurrentRow == null || _dgvSuppliers.CurrentRow.DataBoundItem == null)
                return;

            if (_dgvSuppliers.CurrentRow.DataBoundItem is DataRowView rowView)
            {
                var row = rowView.Row;
                _txtSupplierId.Text = row["SupplierId"].ToString();
                _txtSupplierCode.Text = row["SupplierCode"].ToString();
                _txtCompanyName.Text = row["CompanyName"].ToString();
                _txtTaxId.Text = row["TaxId"].ToString();
                _txtContactName.Text = row["ContactName"].ToString();
                _txtEmail.Text = row["Email"].ToString();
                _txtPhone.Text = row["Phone"].ToString();
                _txtAddressLine.Text = row["AddressLine"] != DBNull.Value ? row["AddressLine"].ToString() : string.Empty;

                if (row["PaymentMethodId"] != DBNull.Value)
                    _cboPaymentMethod.SelectedValue = Convert.ToInt32(row["PaymentMethodId"]);

                _numLeadTimeDays.Value = row["LeadTimeDays"] != DBNull.Value ? Convert.ToDecimal(row["LeadTimeDays"]) : 3m;

                decimal rating = row["RatingScore"] != DBNull.Value ? Convert.ToDecimal(row["RatingScore"]) : 5.00m;
                _numRatingScore.Value = Math.Clamp(rating, 1.00m, 5.00m);

                _chkIsActive.Checked = row["IsActive"] != DBNull.Value && Convert.ToBoolean(row["IsActive"]);
            }
        }

        private void ClearEditor()
        {
            _txtSupplierId.Text = string.Empty;
            _txtSupplierCode.Text = string.Empty;
            _txtCompanyName.Text = string.Empty;
            _txtTaxId.Text = string.Empty;
            _txtContactName.Text = string.Empty;
            _txtEmail.Text = string.Empty;
            _txtPhone.Text = string.Empty;
            _txtAddressLine.Text = string.Empty;
            if (_cboPaymentMethod.Items.Count > 0) _cboPaymentMethod.SelectedIndex = 0;
            _numLeadTimeDays.Value = 3m;
            _numRatingScore.Value = 5.00m;
            _chkIsActive.Checked = true;
            _txtSupplierCode.Focus();
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!ValidationHelper.IsNotEmpty(_txtSupplierCode.Text))
                {
                    ErrorHandler.ShowWarning("El código de proveedor es obligatorio.", "Validación de Proveedor");
                    _txtSupplierCode.Focus();
                    return;
                }

                if (!ValidationHelper.IsNotEmpty(_txtCompanyName.Text))
                {
                    ErrorHandler.ShowWarning("La razón social o nombre de la empresa es obligatorio.", "Validación de Proveedor");
                    _txtCompanyName.Focus();
                    return;
                }

                if (!ValidationHelper.IsValidTaxId(_txtTaxId.Text))
                {
                    ErrorHandler.ShowWarning("El RFC / Tax ID debe ser alfanumérico y tener entre 10 y 20 caracteres.", "Validación de RFC");
                    _txtTaxId.Focus();
                    return;
                }

                if (!ValidationHelper.IsValidEmail(_txtEmail.Text))
                {
                    ErrorHandler.ShowWarning("Ingrese un correo electrónico válido (ej. ventas@proveedor.com).", "Validación de Correo");
                    _txtEmail.Focus();
                    return;
                }

                if (!ValidationHelper.IsNotEmpty(_txtPhone.Text))
                {
                    ErrorHandler.ShowWarning("El teléfono de contacto es obligatorio.", "Validación de Teléfono");
                    _txtPhone.Focus();
                    return;
                }

                if (!ValidationHelper.IsValidSupplierRating(_numRatingScore.Value))
                {
                    ErrorHandler.ShowWarning("La calificación del proveedor debe estar entre 1.00 y 5.00 estrellas.", "Validación de Calificación");
                    _numRatingScore.Focus();
                    return;
                }

                int? supplierId = int.TryParse(_txtSupplierId.Text, out int id) && id > 0 ? id : null;
                int paymentMethodId = _cboPaymentMethod.SelectedValue != null && int.TryParse(_cboPaymentMethod.SelectedValue.ToString(), out int pmId) ? pmId : 1;

                var model = new SupplierModel
                {
                    SupplierId = supplierId,
                    SupplierCode = _txtSupplierCode.Text.Trim().ToUpperInvariant(),
                    CompanyName = _txtCompanyName.Text.Trim(),
                    TaxId = _txtTaxId.Text.Trim().ToUpperInvariant(),
                    ContactName = _txtContactName.Text.Trim(),
                    Email = _txtEmail.Text.Trim(),
                    Phone = _txtPhone.Text.Trim(),
                    AddressLine = _txtAddressLine.Text.Trim(),
                    PaymentMethodId = paymentMethodId,
                    LeadTimeDays = Convert.ToInt32(_numLeadTimeDays.Value),
                    RatingScore = _numRatingScore.Value,
                    IsActive = _chkIsActive.Checked
                };

                int savedId = _supplierRepo.SaveSupplier(model);
                ErrorHandler.ShowInfo($"El proveedor '{model.CompanyName}' ({model.SupplierCode}) fue guardado exitosamente con ID {savedId}.", "Proveedor Guardado");

                LoadData();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Guardar Proveedor");
            }
        }

        private void BtnDeactivate_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!int.TryParse(_txtSupplierId.Text, out int supplierId) || supplierId <= 0)
                {
                    ErrorHandler.ShowWarning("Seleccione un proveedor de la lista para desactivar.", "Desactivar Proveedor");
                    return;
                }

                bool confirm = ErrorHandler.ConfirmAction(
                    $"¿Está seguro de desactivar al proveedor '{_txtCompanyName.Text}'?\n\nNo podrá asociarse a nuevas órdenes de compra de refacciones mientras esté inactivo.",
                    "Confirmar Desactivación");

                if (!confirm) return;

                int affected = _supplierRepo.DeactivateSupplier(supplierId);
                if (affected > 0)
                {
                    ErrorHandler.ShowInfo("El proveedor fue desactivado exitosamente.", "Proveedor Desactivado");
                    LoadData();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Desactivación de Proveedor");
            }
        }
    }
}
