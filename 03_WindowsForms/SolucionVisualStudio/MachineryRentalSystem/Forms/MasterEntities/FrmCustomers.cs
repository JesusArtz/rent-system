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
    /// Administración de Clientes, evaluación de crédito disponible,
    /// clasificación comercial e historial de contratos.
    /// </summary>
    public sealed class FrmCustomers : Form
    {
        private readonly CustomerRepository _customerRepo;
        private readonly CatalogRepository _catalogRepo;
        private readonly ToolTip _toolTip = new();

        private TextBox _txtSearch = null!;
        private CheckBox _chkOnlyActive = null!;
        private Button _btnSearch = null!;
        private Button _btnExportCsv = null!;
        private DataGridView _dgvCustomers = null!;
        private Label _lblCustomerCount = null!;

        private Label _lblKpiAvailableCredit = null!;
        private Label _lblKpiCustomerTier = null!;
        private Label _lblKpiCommittedBalance = null!;
        private DataGridView _dgvCustomerContracts = null!;

        private Panel _modeBanner = null!;
        private Label _lblModeBanner = null!;
        private TextBox _txtCustomerId = null!;
        private TextBox _txtCustomerCode = null!;
        private ComboBox _cboCustomerType = null!;
        private TextBox _txtLegalName = null!;
        private TextBox _txtTaxId = null!;
        private TextBox _txtContactName = null!;
        private TextBox _txtEmail = null!;
        private TextBox _txtPhone = null!;
        private TextBox _txtAddressLine = null!;
        private NumericUpDown _numCreditLimit = null!;
        private NumericUpDown _numDiscountPercentage = null!;
        private ComboBox _cboPreferredPaymentMethod = null!;
        private ComboBox _cboRegisteredBranch = null!;
        private CheckBox _chkHasInsurancePolicyVerified = null!;
        private CheckBox _chkIsActive = null!;

        private Button _btnNew = null!;
        private Button _btnSave = null!;
        private Button _btnDeactivate = null!;

        public FrmCustomers(CustomerRepository? customerRepo = null, CatalogRepository? catalogRepo = null)
        {
            _customerRepo = customerRepo ?? new CustomerRepository();
            _catalogRepo = catalogRepo ?? new CatalogRepository();

            InitializeComponent();
            ApplyPermissions();
            LoadCombos();
            LoadData();
        }

        private void InitializeComponent()
        {
            UITheme.ConfigureModuleForm(
                this,
                "Clientes y Políticas de Crédito",
                new Size(1320, 820),
                new Size(1100, 700));

            var headerPanel = UITheme.CreateModuleHeader(
                "Clientes y Políticas de Crédito",
                "Consulta líneas de crédito disponibles, clasificación comercial, condiciones de descuento e historial de contratos.",
                badgeText: "Cartera Comercial");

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
                fixedPanel2Size: 430);

            // IZQUIERDA: Cartera + KPIs + Contratos del cliente
            var leftSplit = UITheme.CreateSplitContainer(
                Orientation.Horizontal,
                initialDistance: 370,
                panel1Ratio: 0.56);

            var listCard = UITheme.CreateCard("Directorio de Clientes", out var listBody, bodyPadding: new Padding(12, 8, 12, 0));

            var searchPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 4, 0, 4)
            };

            _txtSearch = UITheme.CreateSearchBox("Buscar por código, razón social o RFC...", 260);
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

            _btnExportCsv = UITheme.CreateSecondaryButton("Exportar CSV", 112, 30, _toolTip, "Exportar cartera de clientes a CSV");
            _btnExportCsv.Margin = new Padding(2, 2, 0, 0);
            _btnExportCsv.Click += (_, _) => GridViewStyler.ExportDataGridViewToCsv(_dgvCustomers, "Clientes_MachineryRental.csv");

            searchPanel.Controls.AddRange(new Control[] { _txtSearch, _chkOnlyActive, _btnSearch, _btnExportCsv });

            _dgvCustomers = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvCustomers, readOnly: true);
            _dgvCustomers.SelectionChanged += DgvCustomers_SelectionChanged;

            var footer = UITheme.CreateGridFooter(out _lblCustomerCount);

            listBody.Controls.Add(_dgvCustomers);
            listBody.Controls.Add(footer);
            listBody.Controls.Add(searchPanel);
            leftSplit.Panel1.Controls.Add(listCard);

            // Panel inferior izquierdo: KPIs + Historial de contratos
            var detailCard = UITheme.CreateCard(
                "Estado Crediticio e Historial de Contratos",
                out var detailBody,
                subtitle: "Información en vivo del cliente seleccionado en la tabla superior.",
                bodyPadding: new Padding(12, 10, 12, 10));

            var kpiPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 82,
                ColumnCount = 3,
                RowCount = 1,
                Margin = new Padding(0, 0, 0, 8)
            };
            kpiPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36f));
            kpiPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32f));
            kpiPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32f));

            var cardCredit = UITheme.CreateKpiCard("Crédito Disponible", "$0.00 MXN", "Línea libre para nuevos contratos", UITheme.Success, out _lblKpiAvailableCredit, out _);
            cardCredit.Margin = new Padding(0, 0, 6, 6);
            _lblKpiAvailableCredit.Font = new Font("Segoe UI", 12.5f, FontStyle.Bold);

            var cardTier = UITheme.CreateKpiCard("Clasificación", "—", "Nivel comercial asignado", UITheme.Primary, out _lblKpiCustomerTier, out _);
            cardTier.Margin = new Padding(4, 0, 4, 6);
            _lblKpiCustomerTier.Font = new Font("Segoe UI", 12.5f, FontStyle.Bold);

            var cardCommitted = UITheme.CreateKpiCard("Saldo Comprometido", "$0.00 MXN", "Contratos vigentes en curso", UITheme.WarningAccent, out _lblKpiCommittedBalance, out _);
            cardCommitted.Margin = new Padding(6, 0, 0, 6);
            _lblKpiCommittedBalance.Font = new Font("Segoe UI", 12.5f, FontStyle.Bold);

            kpiPanel.Controls.Add(cardCredit, 0, 0);
            kpiPanel.Controls.Add(cardTier, 1, 0);
            kpiPanel.Controls.Add(cardCommitted, 2, 0);

            _dgvCustomerContracts = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvCustomerContracts, readOnly: true);

            detailBody.Controls.Add(_dgvCustomerContracts);
            detailBody.Controls.Add(kpiPanel);
            leftSplit.Panel2.Controls.Add(detailCard);

            mainSplit.Panel1.Controls.Add(leftSplit);

            // DERECHA: Ficha del cliente
            var editorCard = UITheme.CreateCard(
                "Ficha del Cliente",
                out var rightBody,
                subtitle: "Los campos marcados con * son obligatorios.",
                accentColor: UITheme.Primary,
                bodyPadding: new Padding(14, 10, 14, 12));

            var rightScroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = UITheme.CardBg };
            _modeBanner = UITheme.CreateEditorModeBanner(out _lblModeBanner);

            var layoutEditor = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 595,
                ColumnCount = 2,
                RowCount = 17,
                Padding = new Padding(0, 6, 4, 4)
            };
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 132f));
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            int[] rowHeights = { 28, 34, 34, 34, 34, 34, 34, 34, 34, 34, 28, 34, 34, 34, 34, 28, 28 };
            foreach (int h in rowHeights)
                layoutEditor.RowStyles.Add(new RowStyle(SizeType.Absolute, h));

            var sec1 = UITheme.CreateSectionDivider("Datos Fiscales y Contacto");
            layoutEditor.Controls.Add(sec1, 0, 0);
            layoutEditor.SetColumnSpan(sec1, 2);

            _txtCustomerId = new TextBox { ReadOnly = true, BackColor = UITheme.ReadOnlyBg, Dock = DockStyle.Fill, PlaceholderText = "Automático" };
            _txtCustomerCode = new TextBox { MaxLength = 20, Dock = DockStyle.Fill, CharacterCasing = CharacterCasing.Upper, PlaceholderText = "Ej. CLI-001" };

            _cboCustomerType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            _cboCustomerType.Items.AddRange(new object[]
            {
                new ComboOption("Company", "Persona Moral (Empresa)"),
                new ComboOption("Individual", "Persona Física")
            });
            _cboCustomerType.SelectedIndex = 0;

            _txtLegalName = new TextBox { MaxLength = 120, Dock = DockStyle.Fill, PlaceholderText = "Nombre o razón social" };
            _txtTaxId = new TextBox { MaxLength = 20, Dock = DockStyle.Fill, CharacterCasing = CharacterCasing.Upper, PlaceholderText = "RFC (10 a 20 caracteres)" };
            _txtContactName = new TextBox { MaxLength = 100, Dock = DockStyle.Fill, PlaceholderText = "Nombre del contacto principal" };
            _txtEmail = new TextBox { MaxLength = 100, Dock = DockStyle.Fill, PlaceholderText = "contacto@empresa.com" };
            _txtPhone = new TextBox { MaxLength = 25, Dock = DockStyle.Fill, PlaceholderText = "Ej. 55-1234-5678" };
            _txtAddressLine = new TextBox { MaxLength = 200, Dock = DockStyle.Fill, PlaceholderText = "Calle, número, colonia y ciudad" };

            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("ID Cliente:"), 0, 1);
            layoutEditor.Controls.Add(_txtCustomerId, 1, 1);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Código", required: true), 0, 2);
            layoutEditor.Controls.Add(_txtCustomerCode, 1, 2);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Tipo persona", required: true), 0, 3);
            layoutEditor.Controls.Add(_cboCustomerType, 1, 3);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Razón social", required: true), 0, 4);
            layoutEditor.Controls.Add(_txtLegalName, 1, 4);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("RFC / Tax ID", required: true), 0, 5);
            layoutEditor.Controls.Add(_txtTaxId, 1, 5);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Contacto", required: true), 0, 6);
            layoutEditor.Controls.Add(_txtContactName, 1, 6);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Correo", required: true), 0, 7);
            layoutEditor.Controls.Add(_txtEmail, 1, 7);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Teléfono", required: true), 0, 8);
            layoutEditor.Controls.Add(_txtPhone, 1, 8);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Dirección:"), 0, 9);
            layoutEditor.Controls.Add(_txtAddressLine, 1, 9);

            var sec2 = UITheme.CreateSectionDivider("Crédito y Condiciones Comerciales");
            layoutEditor.Controls.Add(sec2, 0, 10);
            layoutEditor.SetColumnSpan(sec2, 2);

            _numCreditLimit = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 50000000,
                DecimalPlaces = 2,
                Increment = 5000,
                ThousandsSeparator = true,
                Dock = DockStyle.Fill,
                Value = 50000m
            };

            _numDiscountPercentage = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 30,
                DecimalPlaces = 2,
                Increment = 0.5m,
                Dock = DockStyle.Fill,
                Value = 0m
            };

            _cboPreferredPaymentMethod = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            _cboRegisteredBranch = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };

            _chkHasInsurancePolicyVerified = new CheckBox
            {
                Text = "Póliza de seguro verificada",
                AutoSize = true,
                Checked = true,
                Anchor = AnchorStyles.Left,
                Font = UITheme.FontBody
            };

            _chkIsActive = new CheckBox
            {
                Text = "Cliente activo para rentas",
                AutoSize = true,
                Checked = true,
                Anchor = AnchorStyles.Left,
                Font = UITheme.FontBody
            };

            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Límite crédito ($):"), 0, 11);
            layoutEditor.Controls.Add(_numCreditLimit, 1, 11);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Descuento (0-30%):"), 0, 12);
            layoutEditor.Controls.Add(_numDiscountPercentage, 1, 12);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Pago preferido:"), 0, 13);
            layoutEditor.Controls.Add(_cboPreferredPaymentMethod, 1, 13);
            layoutEditor.Controls.Add(UITheme.CreateFieldLabel("Sucursal base:"), 0, 14);
            layoutEditor.Controls.Add(_cboRegisteredBranch, 1, 14);
            layoutEditor.Controls.Add(_chkHasInsurancePolicyVerified, 1, 15);
            layoutEditor.Controls.Add(_chkIsActive, 1, 16);

            _btnNew = UITheme.CreateSecondaryButton("+ Nuevo Cliente", 140, 36);
            _btnNew.Click += (_, _) => ClearEditor();

            _btnSave = UITheme.CreateSuccessButton("Guardar Cliente", 140, 36);
            _btnSave.Click += BtnSave_Click;

            _btnDeactivate = UITheme.CreateDangerButton("Desactivar Cliente", 140, 36, _toolTip, "Impide abrir nuevos contratos hasta reactivarlo");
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

        private void ApplyPermissions()
        {
            PermissionGuardService.ApplyCrudPermissions(_btnSave, _btnDeactivate, allowOperatorWrite: true);
            _btnNew.Enabled = _btnSave.Enabled;
        }

        private void LoadCombos()
        {
            try
            {
                var dtPayments = _catalogRepo.GetPaymentMethods(onlyActive: true);
                UITheme.BindCombo(_cboPreferredPaymentMethod, dtPayments, "MethodName", "PaymentMethodId");

                var dtBranches = _catalogRepo.GetBranches(onlyActive: true);
                UITheme.BindCombo(_cboRegisteredBranch, dtBranches, "BranchName", "BranchId");
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Catálogos de Clientes");
            }
        }

        private void LoadData()
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                bool? onlyActive = _chkOnlyActive.Checked ? true : null;
                var table = _customerRepo.GetCustomersCreditSummary(_txtSearch.Text, onlyActive);
                _dgvCustomers.DataSource = table;

                GridViewStyler.HideColumns(
                    _dgvCustomers,
                    "CustomerType", "Email", "AddressLine", "DiscountPercentage",
                    "PreferredPaymentMethodId", "PreferredPaymentMethodName",
                    "RegisteredBranchId", "RegisteredBranchName",
                    "HasInsurancePolicyVerified", "CreatedAt", "ActiveContractsCount", "CommittedBalance");

                GridViewStyler.FormatColumn(_dgvCustomers, "CustomerId", "ID", fillWeight: 38f);
                GridViewStyler.FormatColumn(_dgvCustomers, "CustomerCode", "Código", fillWeight: 72f);
                GridViewStyler.FormatColumn(_dgvCustomers, "LegalName", "Razón Social", fillWeight: 160f);
                GridViewStyler.FormatColumn(_dgvCustomers, "TaxId", "RFC", fillWeight: 95f);
                GridViewStyler.FormatColumn(_dgvCustomers, "ContactName", "Contacto", fillWeight: 115f);
                GridViewStyler.FormatColumn(_dgvCustomers, "Phone", "Teléfono", fillWeight: 90f);
                GridViewStyler.FormatColumn(_dgvCustomers, "CreditLimit", "Límite Crédito", "C2", alignRight: true, fillWeight: 95f);
                GridViewStyler.FormatColumn(_dgvCustomers, "AvailableCredit", "Crédito Disp.", "C2", alignRight: true, fillWeight: 95f);
                GridViewStyler.FormatColumn(_dgvCustomers, "CustomerTier", "Nivel", fillWeight: 75f);
                GridViewStyler.FormatColumn(_dgvCustomers, "IsActive", "Activo", fillWeight: 52f);

                UITheme.UpdateGridCount(_lblCustomerCount, table.Rows.Count, "cliente", "clientes");

                if (table.Rows.Count > 0)
                {
                    _dgvCustomers.Rows[0].Selected = true;
                    DgvCustomers_SelectionChanged(null, EventArgs.Empty);
                }
                else
                {
                    ClearEditor();
                    _dgvCustomerContracts.DataSource = null;
                    _lblKpiAvailableCredit.Text = "$0.00 MXN";
                    _lblKpiCustomerTier.Text = "—";
                    _lblKpiCommittedBalance.Text = "$0.00 MXN";
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Clientes");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void DgvCustomers_SelectionChanged(object? sender, EventArgs e)
        {
            if (_dgvCustomers.CurrentRow?.DataBoundItem is DataRowView rowView)
            {
                var row = rowView.Row;
                int customerId = Convert.ToInt32(row["CustomerId"]);
                string code = row["CustomerCode"].ToString() ?? string.Empty;
                string name = row["LegalName"].ToString() ?? string.Empty;

                _txtCustomerId.Text = customerId.ToString();
                _txtCustomerCode.Text = code;
                UITheme.SelectComboOptionByValue(_cboCustomerType, row["CustomerType"].ToString());

                _txtLegalName.Text = name;
                _txtTaxId.Text = row["TaxId"].ToString();
                _txtContactName.Text = row["ContactName"].ToString();
                _txtEmail.Text = row["Email"].ToString();
                _txtPhone.Text = row["Phone"].ToString();
                _txtAddressLine.Text = row["AddressLine"] != DBNull.Value ? row["AddressLine"].ToString() : string.Empty;

                _numCreditLimit.Value = row["CreditLimit"] != DBNull.Value ? Convert.ToDecimal(row["CreditLimit"]) : 0m;
                _numDiscountPercentage.Value = row["DiscountPercentage"] != DBNull.Value ? Convert.ToDecimal(row["DiscountPercentage"]) : 0m;

                if (row["PreferredPaymentMethodId"] != DBNull.Value)
                    _cboPreferredPaymentMethod.SelectedValue = Convert.ToInt32(row["PreferredPaymentMethodId"]);

                if (row["RegisteredBranchId"] != DBNull.Value)
                    _cboRegisteredBranch.SelectedValue = Convert.ToInt32(row["RegisteredBranchId"]);

                _chkHasInsurancePolicyVerified.Checked = row["HasInsurancePolicyVerified"] != DBNull.Value && Convert.ToBoolean(row["HasInsurancePolicyVerified"]);
                _chkIsActive.Checked = row["IsActive"] != DBNull.Value && Convert.ToBoolean(row["IsActive"]);

                UITheme.SetEditorMode(_modeBanner, _lblModeBanner, isNew: false, $"{code} · {name}");
                LoadCustomerKpisAndContracts(customerId, row);
            }
        }

        private void LoadCustomerKpisAndContracts(int customerId, DataRow row)
        {
            try
            {
                decimal availableCredit = _customerRepo.GetCustomerAvailableCredit(customerId);
                string tier = _customerRepo.GetCustomerTier(customerId);
                decimal committed = row["CommittedBalance"] != DBNull.Value ? Convert.ToDecimal(row["CommittedBalance"]) : 0m;

                _lblKpiAvailableCredit.Text = MetricUnitFormatter.FormatCurrency(availableCredit);
                _lblKpiAvailableCredit.ForeColor = availableCredit > 0m ? UITheme.Success : UITheme.Danger;
                _lblKpiCustomerTier.Text = tier;
                _lblKpiCommittedBalance.Text = MetricUnitFormatter.FormatCurrency(committed);

                var contractsTable = _customerRepo.GetCustomerContractsHistory(customerId);
                _dgvCustomerContracts.DataSource = contractsTable;

                GridViewStyler.HideColumns(
                    _dgvCustomerContracts,
                    "ContractId", "CustomerId", "CustomerName", "TaxId", "BranchId", "EmployeeId", "PaymentMethodId");

                GridViewStyler.FormatColumn(_dgvCustomerContracts, "ContractFolio", "Folio", fillWeight: 100f);
                GridViewStyler.FormatColumn(_dgvCustomerContracts, "ContractDate", "Fecha", fillWeight: 85f);
                GridViewStyler.FormatColumn(_dgvCustomerContracts, "ContractStatus", "Estado", fillWeight: 85f);
                GridViewStyler.FormatColumn(_dgvCustomerContracts, "TotalAmount", "Importe Total", "C2", alignRight: true, fillWeight: 100f);
                GridViewStyler.FormatColumn(_dgvCustomerContracts, "BranchName", "Sucursal", fillWeight: 115f);
                GridViewStyler.FormatColumn(_dgvCustomerContracts, "TotalUnitsCount", "Equipos", "N0", alignRight: true, fillWeight: 65f);
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de Historial del Cliente");
            }
        }

        private void ClearEditor()
        {
            _txtCustomerId.Text = string.Empty;
            _txtCustomerCode.Text = string.Empty;
            _cboCustomerType.SelectedIndex = 0;
            _txtLegalName.Text = string.Empty;
            _txtTaxId.Text = string.Empty;
            _txtContactName.Text = string.Empty;
            _txtEmail.Text = string.Empty;
            _txtPhone.Text = string.Empty;
            _txtAddressLine.Text = string.Empty;
            _numCreditLimit.Value = 50000m;
            _numDiscountPercentage.Value = 0m;
            if (_cboPreferredPaymentMethod.Items.Count > 0) _cboPreferredPaymentMethod.SelectedIndex = 0;
            if (_cboRegisteredBranch.Items.Count > 0) _cboRegisteredBranch.SelectedIndex = 0;
            _chkHasInsurancePolicyVerified.Checked = true;
            _chkIsActive.Checked = true;
            UITheme.SetEditorMode(_modeBanner, _lblModeBanner, isNew: true);
            _txtCustomerCode.Focus();
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!ValidationHelper.IsNotEmpty(_txtCustomerCode.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa el código del cliente.", "Campo Obligatorio");
                    _txtCustomerCode.Focus();
                    return;
                }

                if (!ValidationHelper.IsNotEmpty(_txtLegalName.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa la razón social o nombre legal.", "Campo Obligatorio");
                    _txtLegalName.Focus();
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
                    ErrorHandler.ShowWarning("Ingresa un correo electrónico válido (ej. contacto@empresa.com).", "Validación de Correo");
                    _txtEmail.Focus();
                    return;
                }

                if (!ValidationHelper.IsNotEmpty(_txtPhone.Text))
                {
                    ErrorHandler.ShowWarning("Ingresa un teléfono de contacto.", "Campo Obligatorio");
                    _txtPhone.Focus();
                    return;
                }

                if (!ValidationHelper.IsValidDiscountPercentage(_numDiscountPercentage.Value))
                {
                    ErrorHandler.ShowWarning("El descuento comercial debe estar entre 0% y 30%.", "Validación Comercial");
                    _numDiscountPercentage.Focus();
                    return;
                }

                int? customerId = int.TryParse(_txtCustomerId.Text, out int id) && id > 0 ? id : null;
                int paymentMethodId = _cboPreferredPaymentMethod.SelectedValue != null && int.TryParse(_cboPreferredPaymentMethod.SelectedValue.ToString(), out int pmId) ? pmId : 1;
                int branchId = _cboRegisteredBranch.SelectedValue != null && int.TryParse(_cboRegisteredBranch.SelectedValue.ToString(), out int bId) ? bId : 1;

                var model = new CustomerModel
                {
                    CustomerId = customerId,
                    CustomerCode = _txtCustomerCode.Text.Trim().ToUpperInvariant(),
                    CustomerType = UITheme.GetSelectedComboValue(_cboCustomerType, "Company"),
                    LegalName = _txtLegalName.Text.Trim(),
                    TaxId = _txtTaxId.Text.Trim().ToUpperInvariant(),
                    ContactName = _txtContactName.Text.Trim(),
                    Email = _txtEmail.Text.Trim(),
                    Phone = _txtPhone.Text.Trim(),
                    AddressLine = _txtAddressLine.Text.Trim(),
                    CreditLimit = _numCreditLimit.Value,
                    DiscountPercentage = _numDiscountPercentage.Value,
                    PreferredPaymentMethodId = paymentMethodId,
                    RegisteredBranchId = branchId,
                    HasInsurancePolicyVerified = _chkHasInsurancePolicyVerified.Checked,
                    IsActive = _chkIsActive.Checked
                };

                int savedId = _customerRepo.UpsertCustomer(model);
                ErrorHandler.ShowInfo($"El cliente '{model.LegalName}' ({model.CustomerCode}) se guardó correctamente (ID #{savedId}).", "Cliente Guardado");

                LoadData();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Guardar Cliente");
            }
        }

        private void BtnDeactivate_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!int.TryParse(_txtCustomerId.Text, out int customerId) || customerId <= 0)
                {
                    ErrorHandler.ShowWarning("Selecciona un cliente de la lista para desactivarlo.", "Desactivar Cliente");
                    return;
                }

                bool confirm = ErrorHandler.ConfirmAction(
                    $"¿Deseas desactivar al cliente '{_txtLegalName.Text}'?\n\nNo podrá abrir nuevos contratos de renta hasta ser reactivado.",
                    "Confirmar Desactivación");

                if (!confirm) return;

                int affected = _customerRepo.DeactivateCustomer(customerId);
                if (affected > 0)
                {
                    ErrorHandler.ShowInfo("El cliente fue desactivado correctamente.", "Cliente Desactivado");
                    LoadData();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Desactivar Cliente");
            }
        }
    }
}
