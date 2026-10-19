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
    /// Formulario de administración y consulta de Clientes, evaluación de Crédito Disponible,
    /// Clasificación Comercial (Tier) e Historial de Contratos de Renta.
    /// </summary>
    public sealed class FrmCustomers : Form
    {
        private readonly CustomerRepository _customerRepo;
        private readonly CatalogRepository _catalogRepo;

        // Grilla Principal y Filtros
        private TextBox _txtSearch = null!;
        private CheckBox _chkOnlyActive = null!;
        private Button _btnSearch = null!;
        private DataGridView _dgvCustomers = null!;

        // KPI Badges
        private Label _lblKpiAvailableCredit = null!;
        private Label _lblKpiCustomerTier = null!;
        private Label _lblKpiCommittedBalance = null!;

        // Grilla Secundaria de Contratos
        private DataGridView _dgvCustomerContracts = null!;

        // Controles de Edición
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

        // Botonera de Acciones
        private Button _btnNew = null!;
        private Button _btnSave = null!;
        private Button _btnDeactivate = null!;
        private Button _btnExportCsv = null!;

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
            Text = "Gestión de Clientes, Crédito y Clasificación Comercial — MachineryRentalDB";
            Size = new Size(1280, 800);
            MinimumSize = new Size(1100, 700);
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
                Text = "Gestión Integral de Clientes y Políticas de Crédito",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 8)
            };

            var lblSubtitle = new Label
            {
                Text = "Catálogo comercial, cálculo de línea de crédito disponible, clasificación por niveles y contratos vigentes",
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
                SplitterDistance = 770,
                FixedPanel = FixedPanel.Panel2,
                Padding = new Padding(10)
            };

            // PANEL IZQUIERDO: Filtros, Grilla de Clientes, KPI Badges y Grilla de Contratos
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

            // Grilla de Clientes
            _dgvCustomers = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvCustomers, readOnly: true);
            _dgvCustomers.SelectionChanged += DgvCustomers_SelectionChanged;

            // Panel Inferior Izquierdo: KPI Badges + Grilla de Contratos
            var bottomDetailPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 270,
                Padding = new Padding(0, 8, 0, 0)
            };

            // Badges KPI
            var kpiPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 55,
                ColumnCount = 3,
                RowCount = 1,
                Padding = new Padding(0, 0, 0, 6)
            };
            kpiPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));
            kpiPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));
            kpiPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30f));

            var pnlKpiCredit = CreateKpiCard("Crédito Disponible:", out _lblKpiAvailableCredit, Color.FromArgb(235, 247, 238), GridViewStyler.CorporateSuccessGreen);
            var pnlKpiTier = CreateKpiCard("Clasificación Comercial:", out _lblKpiCustomerTier, Color.FromArgb(238, 243, 252), GridViewStyler.CorporatePrimaryBlue);
            var pnlKpiBalance = CreateKpiCard("Saldo Comprometido:", out _lblKpiCommittedBalance, Color.FromArgb(254, 243, 235), GridViewStyler.CorporateAccentAmber);

            kpiPanel.Controls.Add(pnlKpiCredit, 0, 0);
            kpiPanel.Controls.Add(pnlKpiTier, 1, 0);
            kpiPanel.Controls.Add(pnlKpiBalance, 2, 0);

            var lblContractsHeader = new Label
            {
                Text = "Historial de Contratos de Renta del Cliente Seleccionado (vw_RentalContractsFullSummary)",
                Dock = DockStyle.Top,
                Height = 22,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = GridViewStyler.CorporateDarkNavy
            };

            _dgvCustomerContracts = new DataGridView { Dock = DockStyle.Fill };
            GridViewStyler.ApplyCorporateStyle(_dgvCustomerContracts, readOnly: true);

            bottomDetailPanel.Controls.Add(_dgvCustomerContracts);
            bottomDetailPanel.Controls.Add(lblContractsHeader);
            bottomDetailPanel.Controls.Add(kpiPanel);

            leftPanel.Controls.Add(_dgvCustomers);
            leftPanel.Controls.Add(bottomDetailPanel);
            leftPanel.Controls.Add(searchPanel);
            mainSplit.Panel1.Controls.Add(leftPanel);

            // PANEL DERECHO: Editor de Cliente y Acciones
            var rightPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(8, 0, 0, 0)
            };

            var grpEditor = new GroupBox
            {
                Text = "Ficha Técnica y Comercial del Cliente",
                Dock = DockStyle.Top,
                Height = 520,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Bold),
                ForeColor = GridViewStyler.CorporateDarkNavy,
                Padding = new Padding(12)
            };

            var layoutEditor = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 13,
                Padding = new Padding(4)
            };
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38f));
            layoutEditor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62f));

            var lblId = new Label { Text = "ID Cliente:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _txtCustomerId = new TextBox { ReadOnly = true, BackColor = Color.FromArgb(235, 238, 242), Dock = DockStyle.Fill };

            var lblCode = new Label { Text = "Código *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _txtCustomerCode = new TextBox { MaxLength = 20, Dock = DockStyle.Fill };

            var lblType = new Label { Text = "Tipo de Persona *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _cboCustomerType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
            _cboCustomerType.Items.AddRange(new object[] { "Company", "Individual" });
            _cboCustomerType.SelectedIndex = 0;

            var lblLegal = new Label { Text = "Razón Social *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _txtLegalName = new TextBox { MaxLength = 120, Dock = DockStyle.Fill };

            var lblTaxId = new Label { Text = "RFC / Tax ID *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _txtTaxId = new TextBox { MaxLength = 20, Dock = DockStyle.Fill };

            var lblContact = new Label { Text = "Contacto Principal *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _txtContactName = new TextBox { MaxLength = 100, Dock = DockStyle.Fill };

            var lblEmail = new Label { Text = "Correo Electrónico *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _txtEmail = new TextBox { MaxLength = 100, Dock = DockStyle.Fill };

            var lblPhone = new Label { Text = "Teléfono *:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _txtPhone = new TextBox { MaxLength = 25, Dock = DockStyle.Fill };

            var lblAddress = new Label { Text = "Dirección Fiscal:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _txtAddressLine = new TextBox { MaxLength = 200, Dock = DockStyle.Fill };

            var lblCredit = new Label { Text = "Límite Crédito ($):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _numCreditLimit = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 50000000,
                DecimalPlaces = 2,
                Increment = 5000,
                Dock = DockStyle.Fill,
                Value = 50000m
            };

            var lblDiscount = new Label { Text = "Descuento (0-30%):", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _numDiscountPercentage = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 30,
                DecimalPlaces = 2,
                Increment = 0.5m,
                Dock = DockStyle.Fill,
                Value = 0m
            };

            var lblPayment = new Label { Text = "Pago Preferido:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _cboPreferredPaymentMethod = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };

            var lblBranchReg = new Label { Text = "Sucursal Base:", AutoSize = true, Anchor = AnchorStyles.Left, Font = new Font("Segoe UI", 8.75f) };
            _cboRegisteredBranch = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };

            _chkHasInsurancePolicyVerified = new CheckBox
            {
                Text = "Póliza de Seguro Validada",
                AutoSize = true,
                Checked = true,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 8.75f)
            };

            _chkIsActive = new CheckBox
            {
                Text = "Cliente Activo en Sistema",
                AutoSize = true,
                Checked = true,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 8.75f)
            };

            layoutEditor.Controls.Add(lblId, 0, 0);
            layoutEditor.Controls.Add(_txtCustomerId, 1, 0);
            layoutEditor.Controls.Add(lblCode, 0, 1);
            layoutEditor.Controls.Add(_txtCustomerCode, 1, 1);
            layoutEditor.Controls.Add(lblType, 0, 2);
            layoutEditor.Controls.Add(_cboCustomerType, 1, 2);
            layoutEditor.Controls.Add(lblLegal, 0, 3);
            layoutEditor.Controls.Add(_txtLegalName, 1, 3);
            layoutEditor.Controls.Add(lblTaxId, 0, 4);
            layoutEditor.Controls.Add(_txtTaxId, 1, 4);
            layoutEditor.Controls.Add(lblContact, 0, 5);
            layoutEditor.Controls.Add(_txtContactName, 1, 5);
            layoutEditor.Controls.Add(lblEmail, 0, 6);
            layoutEditor.Controls.Add(_txtEmail, 1, 6);
            layoutEditor.Controls.Add(lblPhone, 0, 7);
            layoutEditor.Controls.Add(_txtPhone, 1, 7);
            layoutEditor.Controls.Add(lblAddress, 0, 8);
            layoutEditor.Controls.Add(_txtAddressLine, 1, 8);
            layoutEditor.Controls.Add(lblCredit, 0, 9);
            layoutEditor.Controls.Add(_numCreditLimit, 1, 9);
            layoutEditor.Controls.Add(lblDiscount, 0, 10);
            layoutEditor.Controls.Add(_numDiscountPercentage, 1, 10);
            layoutEditor.Controls.Add(lblPayment, 0, 11);
            layoutEditor.Controls.Add(_cboPreferredPaymentMethod, 1, 11);
            layoutEditor.Controls.Add(lblBranchReg, 0, 12);
            layoutEditor.Controls.Add(_cboRegisteredBranch, 1, 12);

            grpEditor.Controls.Add(layoutEditor);

            // Panel de CheckBoxes y Botonera
            var bottomActions = new Panel
            {
                Dock = DockStyle.Top,
                Height = 175,
                Padding = new Padding(0, 8, 0, 0)
            };

            var chkPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 32,
                FlowDirection = FlowDirection.LeftToRight
            };
            chkPanel.Controls.Add(_chkHasInsurancePolicyVerified);
            chkPanel.Controls.Add(_chkIsActive);

            var actionFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 135,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(0, 6, 0, 0)
            };

            _btnNew = GridViewStyler.CreateActionButton("Nuevo / Limpiar", GridViewStyler.CorporatePrimaryBlue, 420, 30);
            _btnNew.Click += (s, e) => ClearEditor();

            _btnSave = GridViewStyler.CreateActionButton("Guardar Cliente (usp_CustomerUpsert)", GridViewStyler.CorporateSuccessGreen, 420, 32);
            _btnSave.Click += BtnSave_Click;

            _btnDeactivate = GridViewStyler.CreateActionButton("Desactivar Cliente", GridViewStyler.CorporateDangerRed, 420, 30);
            _btnDeactivate.Click += BtnDeactivate_Click;

            _btnExportCsv = GridViewStyler.CreateActionButton("Exportar CSV", GridViewStyler.CorporateDarkNavy, 420, 30);
            _btnExportCsv.Click += (s, e) => GridViewStyler.ExportDataGridViewToCsv(_dgvCustomers, "Clientes_MachineryRental.csv");

            actionFlow.Controls.Add(_btnNew);
            actionFlow.Controls.Add(_btnSave);
            actionFlow.Controls.Add(_btnDeactivate);
            actionFlow.Controls.Add(_btnExportCsv);

            bottomActions.Controls.Add(actionFlow);
            bottomActions.Controls.Add(chkPanel);

            rightPanel.Controls.Add(bottomActions);
            rightPanel.Controls.Add(grpEditor);
            mainSplit.Panel2.Controls.Add(rightPanel);

            Controls.Add(mainSplit);
            Controls.Add(headerPanel);
        }

        private static Panel CreateKpiCard(string title, out Label lblValue, Color backColor, Color valueColor)
        {
            var pnl = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = backColor,
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(6, 4, 6, 4),
                Margin = new Padding(2)
            };

            var lblTitle = new Label
            {
                Text = title,
                Dock = DockStyle.Top,
                Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(60, 64, 67),
                Height = 16
            };

            lblValue = new Label
            {
                Text = "—",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.75f, FontStyle.Bold),
                ForeColor = valueColor,
                TextAlign = ContentAlignment.MiddleLeft
            };

            pnl.Controls.Add(lblValue);
            pnl.Controls.Add(lblTitle);
            return pnl;
        }

        private void ApplyPermissions()
        {
            PermissionGuardService.ApplyCrudPermissions(_btnSave, _btnDeactivate, allowOperatorWrite: true);
        }

        private void LoadCombos()
        {
            try
            {
                var dtPayments = _catalogRepo.GetPaymentMethods(onlyActive: true);
                _cboPreferredPaymentMethod.DataSource = dtPayments;
                _cboPreferredPaymentMethod.DisplayMember = "MethodName";
                _cboPreferredPaymentMethod.ValueMember = "PaymentMethodId";

                var dtBranches = _catalogRepo.GetBranches(onlyActive: true);
                _cboRegisteredBranch.DataSource = dtBranches;
                _cboRegisteredBranch.DisplayMember = "BranchName";
                _cboRegisteredBranch.ValueMember = "BranchId";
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

                if (_dgvCustomers.Columns.Contains("CustomerId")) _dgvCustomers.Columns["CustomerId"].HeaderText = "ID";
                if (_dgvCustomers.Columns.Contains("CustomerCode")) _dgvCustomers.Columns["CustomerCode"].HeaderText = "Código";
                if (_dgvCustomers.Columns.Contains("LegalName")) _dgvCustomers.Columns["LegalName"].HeaderText = "Razón Social";
                if (_dgvCustomers.Columns.Contains("TaxId")) _dgvCustomers.Columns["TaxId"].HeaderText = "RFC";
                if (_dgvCustomers.Columns.Contains("ContactName")) _dgvCustomers.Columns["ContactName"].HeaderText = "Contacto";
                if (_dgvCustomers.Columns.Contains("Phone")) _dgvCustomers.Columns["Phone"].HeaderText = "Teléfono";
                if (_dgvCustomers.Columns.Contains("CreditLimit")) _dgvCustomers.Columns["CreditLimit"].HeaderText = "Límite Crédito";
                if (_dgvCustomers.Columns.Contains("AvailableCredit")) _dgvCustomers.Columns["AvailableCredit"].HeaderText = "Crédito Disp.";
                if (_dgvCustomers.Columns.Contains("CustomerTier")) _dgvCustomers.Columns["CustomerTier"].HeaderText = "Nivel (Tier)";
                if (_dgvCustomers.Columns.Contains("IsActive")) _dgvCustomers.Columns["IsActive"].HeaderText = "Activo";

                // Ocultar columnas técnicas si existen
                if (_dgvCustomers.Columns.Contains("CustomerType")) _dgvCustomers.Columns["CustomerType"].Visible = false;
                if (_dgvCustomers.Columns.Contains("Email")) _dgvCustomers.Columns["Email"].Visible = false;
                if (_dgvCustomers.Columns.Contains("AddressLine")) _dgvCustomers.Columns["AddressLine"].Visible = false;
                if (_dgvCustomers.Columns.Contains("DiscountPercentage")) _dgvCustomers.Columns["DiscountPercentage"].Visible = false;
                if (_dgvCustomers.Columns.Contains("PreferredPaymentMethodId")) _dgvCustomers.Columns["PreferredPaymentMethodId"].Visible = false;
                if (_dgvCustomers.Columns.Contains("PreferredPaymentMethodName")) _dgvCustomers.Columns["PreferredPaymentMethodName"].Visible = false;
                if (_dgvCustomers.Columns.Contains("RegisteredBranchId")) _dgvCustomers.Columns["RegisteredBranchId"].Visible = false;
                if (_dgvCustomers.Columns.Contains("RegisteredBranchName")) _dgvCustomers.Columns["RegisteredBranchName"].Visible = false;
                if (_dgvCustomers.Columns.Contains("HasInsurancePolicyVerified")) _dgvCustomers.Columns["HasInsurancePolicyVerified"].Visible = false;
                if (_dgvCustomers.Columns.Contains("CreatedAt")) _dgvCustomers.Columns["CreatedAt"].Visible = false;
                if (_dgvCustomers.Columns.Contains("ActiveContractsCount")) _dgvCustomers.Columns["ActiveContractsCount"].Visible = false;
                if (_dgvCustomers.Columns.Contains("CommittedBalance")) _dgvCustomers.Columns["CommittedBalance"].Visible = false;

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
                ErrorHandler.HandleException(ex, "Carga de Resumen de Clientes");
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void DgvCustomers_SelectionChanged(object? sender, EventArgs e)
        {
            if (_dgvCustomers.CurrentRow == null || _dgvCustomers.CurrentRow.DataBoundItem == null)
                return;

            if (_dgvCustomers.CurrentRow.DataBoundItem is DataRowView rowView)
            {
                var row = rowView.Row;
                int customerId = Convert.ToInt32(row["CustomerId"]);

                _txtCustomerId.Text = customerId.ToString();
                _txtCustomerCode.Text = row["CustomerCode"].ToString();

                string custType = row["CustomerType"].ToString() ?? "Company";
                int idxType = _cboCustomerType.Items.IndexOf(custType);
                _cboCustomerType.SelectedIndex = idxType >= 0 ? idxType : 0;

                _txtLegalName.Text = row["LegalName"].ToString();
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

                // Cargar KPIs en vivo mediante repositorio / funciones de BD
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
                _lblKpiCustomerTier.Text = tier;
                _lblKpiCommittedBalance.Text = MetricUnitFormatter.FormatCurrency(committed);

                // Cargar historial de contratos
                var contractsTable = _customerRepo.GetCustomerContractsHistory(customerId);
                _dgvCustomerContracts.DataSource = contractsTable;

                if (_dgvCustomerContracts.Columns.Contains("ContractFolio")) _dgvCustomerContracts.Columns["ContractFolio"].HeaderText = "Folio";
                if (_dgvCustomerContracts.Columns.Contains("ContractDate")) _dgvCustomerContracts.Columns["ContractDate"].HeaderText = "Fecha";
                if (_dgvCustomerContracts.Columns.Contains("ContractStatus")) _dgvCustomerContracts.Columns["ContractStatus"].HeaderText = "Estado";
                if (_dgvCustomerContracts.Columns.Contains("TotalAmount")) _dgvCustomerContracts.Columns["TotalAmount"].HeaderText = "Total ($)";
                if (_dgvCustomerContracts.Columns.Contains("BranchName")) _dgvCustomerContracts.Columns["BranchName"].HeaderText = "Sucursal";
                if (_dgvCustomerContracts.Columns.Contains("TotalUnitsCount")) _dgvCustomerContracts.Columns["TotalUnitsCount"].HeaderText = "Equipos";

                // Ocultar columnas técnicas del historial
                if (_dgvCustomerContracts.Columns.Contains("ContractId")) _dgvCustomerContracts.Columns["ContractId"].Visible = false;
                if (_dgvCustomerContracts.Columns.Contains("CustomerId")) _dgvCustomerContracts.Columns["CustomerId"].Visible = false;
                if (_dgvCustomerContracts.Columns.Contains("CustomerName")) _dgvCustomerContracts.Columns["CustomerName"].Visible = false;
                if (_dgvCustomerContracts.Columns.Contains("TaxId")) _dgvCustomerContracts.Columns["TaxId"].Visible = false;
                if (_dgvCustomerContracts.Columns.Contains("BranchId")) _dgvCustomerContracts.Columns["BranchId"].Visible = false;
                if (_dgvCustomerContracts.Columns.Contains("EmployeeId")) _dgvCustomerContracts.Columns["EmployeeId"].Visible = false;
                if (_dgvCustomerContracts.Columns.Contains("PaymentMethodId")) _dgvCustomerContracts.Columns["PaymentMethodId"].Visible = false;
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Carga de KPIs y Contratos del Cliente");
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
            _txtCustomerCode.Focus();
        }

        private void BtnSave_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!ValidationHelper.IsNotEmpty(_txtCustomerCode.Text))
                {
                    ErrorHandler.ShowWarning("El código de cliente es obligatorio.", "Validación de Cliente");
                    _txtCustomerCode.Focus();
                    return;
                }

                if (!ValidationHelper.IsNotEmpty(_txtLegalName.Text))
                {
                    ErrorHandler.ShowWarning("La razón social o nombre legal es obligatorio.", "Validación de Cliente");
                    _txtLegalName.Focus();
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
                    ErrorHandler.ShowWarning("Ingrese un correo electrónico válido (ej. contacto@empresa.com).", "Validación de Correo");
                    _txtEmail.Focus();
                    return;
                }

                if (!ValidationHelper.IsNotEmpty(_txtPhone.Text))
                {
                    ErrorHandler.ShowWarning("El teléfono de contacto es obligatorio.", "Validación de Teléfono");
                    _txtPhone.Focus();
                    return;
                }

                if (!ValidationHelper.IsValidDiscountPercentage(_numDiscountPercentage.Value))
                {
                    ErrorHandler.ShowWarning("El porcentaje de descuento comercial debe ubicarse entre 0% y 30%.", "Validación de Descuento");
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
                    CustomerType = _cboCustomerType.SelectedItem?.ToString() ?? "Company",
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
                ErrorHandler.ShowInfo($"El cliente '{model.LegalName}' ({model.CustomerCode}) fue guardado exitosamente con ID {savedId}.", "Cliente Guardado");

                LoadData();
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Guardar Cliente (dbo.usp_CustomerUpsert)");
            }
        }

        private void BtnDeactivate_Click(object? sender, EventArgs e)
        {
            try
            {
                if (!int.TryParse(_txtCustomerId.Text, out int customerId) || customerId <= 0)
                {
                    ErrorHandler.ShowWarning("Seleccione un cliente registrado de la lista para desactivar.", "Desactivar Cliente");
                    return;
                }

                bool confirm = ErrorHandler.ConfirmAction(
                    $"¿Está seguro de desactivar al cliente '{_txtLegalName.Text}'?\n\nEl cliente no podrá abrir nuevos contratos de renta hasta ser reactivado.",
                    "Confirmar Desactivación de Cliente");

                if (!confirm) return;

                int affected = _customerRepo.DeactivateCustomer(customerId);
                if (affected > 0)
                {
                    ErrorHandler.ShowInfo("El cliente ha sido desactivado correctamente.", "Cliente Desactivado");
                    LoadData();
                }
            }
            catch (Exception ex)
            {
                ErrorHandler.HandleException(ex, "Desactivación de Cliente");
            }
        }
    }
}
