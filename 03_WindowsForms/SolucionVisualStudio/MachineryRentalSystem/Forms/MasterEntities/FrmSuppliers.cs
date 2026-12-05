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
    /// Administración de Proveedores de Refacciones y Talleres Mecánicos Externos.
    /// </summary>
    public sealed class FrmSuppliers : Form
    {
        private readonly SupplierRepository _supplierRepo;
        private readonly CatalogRepository _catalogRepo;
        private readonly ToolTip _toolTip = new();

        private TextBox _txtSearch = null!;
        private CheckBox _chkOnlyActive = null!;
        private Button _btnSearch = null!;
        private Button _btnExportCsv = null!;
        private DataGridView _dgvSuppliers = null!;
        private Label _lblCount = null!;

        private Panel _modeBanner = null!;
        private Label _lblModeBanner = null!;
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
        private Label _lblRatingHint = null!;
        private CheckBox _chkIsActive = null!;

        private Button _btnNew = null!;
        private Button _btnSave = null!;
        private Button _btnDeactivate = null!;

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
            UITheme.ConfigureModuleForm(
                this,
                "Proveedores y Talleres Externos",
                new Size(1220, 740),
                new Size(1000, 620));

            var headerPanel = UITheme.CreateModuleHeader(
                "Proveedores y Talleres Externos",
                "Directorio de proveedores de maquinaria, refacciones y talleres aliados con tiempos de entrega y calificación.",
                badgeText: "Abastecimiento");

            var readOnlyBanner = UITheme.CreateReadOnlyNoticeBanner();

            var bodyWrap = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16, 12, 16, 14),
                BackColor = UITheme.CanvasBg
            };

            var mainSplit = UITheme.CreateSplitContainer(
                Orientation.Vertical,
                initialDistance: 740,
                fixedPanel: FixedPanel.Panel2,
                fixedPanel2Size: 420);

            // IZQUIERDA: Listado
            var listCard = UITheme.CreateCard("Directorio de Proveedores", out var leftBody, bodyPadding: new Padding(12, 8, 12, 0));

            var searchPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 4, 0, 4)
            };

            _txtSearch = UITheme.CreateSearchBox("Buscar por código, razón social o RFC...", 250);
            _txtSearch.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) LoadData(); };

            _chkOnlyActive = new CheckBox
            {
                Text = "Sólo activos",
                AutoSize = true,
                Font = UITheme.FontBody,
                Margin = new Padding(4, 7, 10, 0)
            };
            _chkOnlyActive.CheckedChanged += (_, _) => LoadData();

            _btnSearch = UITheme.CreatePrimaryButton("Buscar", 86, 30);
            _btnSearch.Margin = new Padding(2, 2, 6, 0);
            _btnSearch.Click += (_, _) => LoadData();

            _btnExportCsv = UITheme.CreateSecondaryButton("Exportar CSV", 112, 30);
            _btnExportCsv.Margin = new Padding(2, 2, 0, 0);
            _btnExportCsv.Click += (_, _) => GridViewStyler.ExportDataGridViewToCsv(_dgvSuppliers, "Proveedores_MachineryRental.csv");

            searchPanel.Controls.AddRange(new Control[] { _txtSearch, _chkOnlyActive, _btnSearch, _btnExportCsv });

            _dgvSuppliers = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvSuppliers, readOnly: true);
            _dgvSuppliers.SelectionChanged += DgvSuppliers_SelectionChanged;

            var footer = UITheme.CreateGridFooter(out _lblCount);

            leftBody.Controls.Add(_dgvSuppliers);
            leftBody.Controls.Add(footer);
            leftBody.Controls.Add(searchPanel);
            mainSplit.Panel1.Controls.Add(listCard);

            // DERECHA: Ficha del proveedor
            var editorCard = UITheme.CreateCard(
                "Ficha del Proveedor",
                out var rightBody,
                subtitle: "Registra datos de contacto, tiempo de entrega y evaluación de servicio.",
                accentColor: UITheme.Primary,
                bodyPadding: new Padding(14, 10, 14, 12));

            var rightScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = UITheme.CardBg };
            _modeBanner = UITheme.CreateEditorModeBanner(out _lblModeBanner);

            var layoutEditor = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 520,
                ColumnCount = 2,
                RowCount = 15,
                Padding = new Padding(0, 6, 4, 4)
            };
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 134f));
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            int[] heights = { 28, 34, 34, 34, 34, 34, 34, 34, 34, 28, 34, 34, 36, 24, 30 };
            foreach (int h in heights)
                layoutEditor.RowStyles.Add(new RowStyle(SizeType.Absolute, h));

            var sec1 = UITheme.CreateSectionDivider("Datos Generales y Contacto");
            layoutEditor.Controls.Add(sec1, 0, 0);
            layoutEditor.SetColumnSpan(sec1, 2);

            _txtSupplierId = new TextBox { ReadOnly = true, BackColor = UITheme.ReadOnlyBg, Dock = DockStyle.Fill, PlaceholderText = "Automático" };
            _txtSupplierCode = new TextBox { MaxLength = 20, Dock = DockStyle.Fill, CharacterCasing = CharacterCasing.Upper, PlaceholderText = "Ej. PROV-001" };
            _txtCompanyName = new TextBox { MaxLength = 120, Dock = DockStyle.Fill, PlaceholderText = "Nombre de la empresa o taller" };
            _txtTaxId = new TextBox { MaxLength = 20, Dock = DockStyle.Fill, CharacterCasing = CharacterCasing.Upper, PlaceholderText = "RFC (10 a 20 caracteres)" };
            _txtContactName = new TextBox { MaxLength = 100, Dock = DockStyle.Fill, PlaceholderText = "Ejecutivo o encargado" };
            _txtEmail = new TextBox { MaxLength = 100, Dock = DockStyle.Fill, PlaceholderText = "ventas@proveedor.com" };
            _txtPhone = new TextBox { MaxLength = 25, Dock = DockStyle.Fill, PlaceholderText = "Teléfono comercial" };
            _txtAddressLine = new TextBox { MaxLength = 200, Dock = DockStyle.Fill, PlaceholderText = "Dirección de almacén o sucursal" };

            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("ID Proveedor:"), 0, 1);
            layoutEditor.Controls.Add(_txtSupplierId, 1, 1);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Código", required: true), 0, 2);
            layoutEditor.Controls.Add(_txtSupplierCode, 1, 2);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Razón social", required: true), 0, 3);
            layoutEditor.Controls.Add(_txtCompanyName, 1, 3);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("RFC / Tax ID", required: true), 0, 4);
            layoutEditor.Controls.Add(_txtTaxId, 1, 4);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Contacto", required: true), 0, 5);
            layoutEditor.Controls.Add(_txtContactName, 1, 5);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Correo", required: true), 0, 6);
            layoutEditor.Controls.Add(_txtEmail, 1, 6);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Teléfono", required: true), 0, 7);
            layoutEditor.Controls.Add(_txtPhone, 1, 7);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Dirección:"), 0, 8);
            layoutEditor.Controls.Add(_txtAddressLine, 1, 8);

            var sec2 = UITheme.CreateSectionDivider("Condiciones y Evaluación");
            layoutEditor.Controls.Add(sec2, 0, 9);
            layoutEditor.SetColumnSpan(sec2, 2);

            _cboPaymentMethod = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            _numLeadTimeDays = new NumericUpDown { Minimum = 0, Maximum = 365, DecimalPlaces = 0, Increment = 1, Dock = DockStyle.Fill, Value = 3 };
            _numRatingScore = new NumericUpDown { Minimum = 1.00m, Maximum = 5.00m, DecimalPlaces = 2, Increment = 0.25m, Dock = DockStyle.Fill, Value = 5.00m };
            _numRatingScore.ValueChanged += (_, _) => UpdateRatingHint();

            _lblRatingHint = new Label
            {
                Text = "★★★★★ Excelente (5.00 / 5.00)",
                ForeColor = UITheme.Success,
                Font = UITheme.FontBadge,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };

            _chkIsActive = new CheckBox
            {
                Text = "Proveedor activo para compras y mantenimiento",
                AutoSize = true,
                Checked = true,
                Anchor = AnchorStyles.Left,
                Font = UITheme.FontBody
            };

            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Forma de pago:"), 0, 10);
            layoutEditor.Controls.Add(_cboPaymentMethod, 1, 10);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Entrega (días):"), 0, 11);
            layoutEditor.Controls.Add(_numLeadTimeDays, 1, 11);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Calificación (1-5):"), 0, 12);
            layoutEditor.Controls.Add(_numRatingScore, 1, 12);
            layoutEditor.Controls.Add(_lblRatingHint, 1, 13);
            layoutEditor.Controls.Add(_chkIsActive, 1, 14);

            _btnNew = UITheme.CreateSecondaryButton("+ Nuevo Proveedor", 140, 36);
            _btnNew.Click += (_, _) => ClearEditor();

            _btnSave = UITheme.CreateSuccessButton("Guardar Proveedor", 140, 36);
            _btnSave.Click += BtnSave_Click;

            _btnDeactivate = UITheme.CreateDangerButton("Desactivar Proveedor", 140, 36, _toolTip, "Impide asignar nuevas órdenes a este proveedor");
            _btnDeactivate.Click += BtnDeactivate_Click;

            var actions = UITheme.CreateActionGrid(2, _btnNew, _btnSave, _btnDeactivate);

            rightScroll.Controls.Add(actions);
            rightScroll.Controls.Add(layoutEditor);
            rightScroll.Controls.Add(_modeBanner);
            rightBody.Controls.Add(rightScroll);

            mainSplit.Panel2.Controls.Add(editorCard);
            bodyWrap.Controls.Add(mainSplit);

            Controls.Add(bodyWrap);
            if (readOnlyBanner != null) Controls.Add(readOnlyBanner);
            Controls.Add(headerPanel);
        }

        private void UpdateRatingHint()
        {
            if (_lblRatingHint == null) return;
            decimal r = _numRatingScore.Value;
            int stars = Math.Clamp((int)Math.Round(r, MidpointRounding.AwayFromZero), 1, 5);
            string starText = new string('★', stars) + new string('☆', 5 - stars);

            if (r >= 4.5m)
            {
                _lblRatingHint.Text = $"{starText} Excelente ({r:N2} / 5.00)";
                _lblRatingHint.ForeColor = UITheme.Success;
            }
            else if (r >= 3.5m)
            {
                _lblRatingHint.Text = $"{starText} Confiable ({r:N2} / 5.00)";
                _lblRatingHint.ForeColor = UITheme.Primary;
            }
            else if (r >= 2.5m)
            {
                _lblRatingHint.Text = $"{starText} Regular ({r:N2} / 5.00)";
                _lblRatingHint.ForeColor = UITheme.Warning;
            }
            else
            {
                _lblRatingHint.Text = $"{starText} Requiere revisión ({r:N2} / 5.00)";
                _lblRatingHint.ForeColor = UITheme.Danger;
            }
        }

        private void ApplyPermissions()
        {
            PermissionGuardService.ApplyCrudPermissions(_btnSave, _btnDeactivate, allowOperatorWrite: true);
            _btnNew.Enabled = _btnSave.Enabled;
        }

        private void LoadPaymentMethods()
        {
            try
            {
                var dtPayments = _catalogRepo.GetPaymentMethods(onlyActive: true);
                UITheme.BindCombo(_cboPaymentMethod, dtPayments, "MethodName", "PaymentMethodId");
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

                GridViewStyler.HideColumns(_dgvSuppliers, "Email", "AddressLine", "PaymentMethodId", "CreatedAt");

                GridViewStyler.FormatColumn(_dgvSuppliers, "SupplierId", "ID", fillWeight: 38f);
                GridViewStyler.FormatColumn(_dgvSuppliers, "SupplierCode", "Código", fillWeight: 75f);
                GridViewStyler.FormatColumn(_dgvSuppliers, "CompanyName", "Razón Social", fillWeight: 155f);
                GridViewStyler.FormatColumn(_dgvSuppliers, "TaxId", "RFC", fillWeight: 95f);
                GridViewStyler.FormatColumn(_dgvSuppliers, "ContactName", "Contacto", fillWeight: 110f);
                GridViewStyler.FormatColumn(_dgvSuppliers, "Phone", "Teléfono", fillWeight: 90f);
                GridViewStyler.FormatColumn(_dgvSuppliers, "PaymentMethodName", "Pago", fillWeight: 85f);
                GridViewStyler.FormatColumn(_dgvSuppliers, "LeadTimeDays", "Entrega (días)", "N0", alignRight: true, fillWeight: 78f);
                GridViewStyler.FormatColumn(_dgvSuppliers, "RatingScore", "Calif. (★)", "N2", alignRight: true, fillWeight: 68f);
                GridViewStyler.FormatColumn(_dgvSuppliers, "IsActive", "Activo", fillWeight: 52f);

                UITheme.UpdateGridCount(_lblCount, table.Rows.Count, "proveedor", "proveedores");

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
            if (_dgvSuppliers.CurrentRow?.DataBoundItem is DataRowView rowView)
            {
                var row = rowView.Row;
                string code = row["SupplierCode"].ToString() ?? string.Empty;
                string name = row["CompanyName"].ToString() ?? string.Empty;

                _txtSupplierId.Text = row["SupplierId"].ToString();
                _txtSupplierCode.Text = code;
                _txtCompanyName.Text = name;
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

                UITheme.SetEditorMode(_modeBanner, _lblModeBanner, isNew: false, $"{code} · {name}");
                UpdateRatingHint();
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
            UITheme.SetEditorMode(_modeBanner, _lblModeBanner, isNew: true);
            UpdateRatingHint();
            _txtSupplierCode.Focus();
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!ValidationHelper.IsNotEmpty(_txtSupplierCode.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa el código del proveedor.", "Campo Obligatorio");
                    _txtSupplierCode.Focus();
                    return;
                }

                if (!ValidationHelper.IsNotEmpty(_txtCompanyName.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa la razón social o nombre de la empresa.", "Campo Obligatorio");
                    _txtCompanyName.Focus();
                    return;
                }

                if (!ValidationHelper.IsValidTaxId(_txtTaxId.Text))
                {
                    ErrorHandler.ShowWarning("El RFC / Tax ID debe ser alfanumérico y tener entre 10 y 20 caracteres.", "Validación Fiscal");
                    _txtTaxId.Focus();
                    return;
                }

                if (!ValidationHelper.IsValidEmail(_txtEmail.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa un correo electrónico válido (ej. ventas@proveedor.com).", "Validación de Correo");
                    _txtEmail.Focus();
                    return;
                }

                if (!ValidationHelper.IsNotEmpty(_txtPhone.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa un teléfono de contacto.", "Campo Obligatorio");
                    _txtPhone.Focus();
                    return;
                }

                if (!ValidationHelper.IsValidSupplierRating(_numRatingScore.Value))
                {
                    ErrorHandler.ShowWarning("La calificación debe ubicarse entre 1.00 y 5.00 estrellas.", "Validación");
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
                ErrorHandler.ShowInfo($"El proveedor '{model.CompanyName}' ({model.SupplierCode}) se guardó correctamente (ID #{savedId}).", "Proveedor Guardado");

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
                    ErrorHandler.ShowWarning("Selecciona un proveedor de la lista para desactivarlo.", "Desactivar Proveedor");
                    return;
                }

                bool confirm = ErrorHandler.ConfirmAction(
                    $"¿Deseas desactivar al proveedor '{_txtCompanyName.Text}'?\n\nNo podrá asociarse a nuevas órdenes de compra mientras esté inactivo.",
                    "Confirmar Desactivación");

                if (!confirm) return;

                int affected = _supplierRepo.DeactivateSupplier(supplierId);
                if (affected > 0)
                {
                    ErrorHandler.ShowInfo("El proveedor fue desactivado correctamente.", "Proveedor Desactivado");
                    LoadData();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Desactivar Proveedor");
            }
        }
    }
}
