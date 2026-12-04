#if UNIX_BUILD_SHIM
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.Common;
using System.Drawing;

namespace System.Configuration
{
    public sealed class ConnectionStringSettings
    {
        public string Name { get; set; } = string.Empty;
        public string ConnectionString { get; set; } = string.Empty;
        public string ProviderName { get; set; } = string.Empty;
    }

    public sealed class ConnectionStringSettingsCollection
    {
        public ConnectionStringSettings? this[string name] => new ConnectionStringSettings
        {
            Name = name,
            ConnectionString = "Server=localhost;Database=MachineryRentalDB;Integrated Security=True;TrustServerCertificate=True;",
            ProviderName = "Microsoft.Data.SqlClient"
        };
    }

    public static class ConfigurationManager
    {
        public static ConnectionStringSettingsCollection ConnectionStrings { get; } = new();
        public static System.Collections.Specialized.NameValueCollection AppSettings { get; } = new();
    }
}

namespace Microsoft.Data.SqlClient
{
    public sealed class SqlConnection : DbConnection
    {
        private string _connectionString = string.Empty;
        private ConnectionState _state = ConnectionState.Closed;

        public SqlConnection() { }
        public SqlConnection(string connectionString) => _connectionString = connectionString ?? string.Empty;

        public override string ConnectionString
        {
            get => _connectionString;
            set => _connectionString = value ?? string.Empty;
        }
        public override string Database => "MachineryRentalDB";
        public override string DataSource => "localhost";
        public override string ServerVersion => "16.0";
        public override ConnectionState State => _state;

        public override void ChangeDatabase(string databaseName) { }
        public override void Close() => _state = ConnectionState.Closed;
        public override void Open() => _state = ConnectionState.Open;
        public new SqlTransaction BeginTransaction() => new SqlTransaction(this, IsolationLevel.ReadCommitted);
        public new SqlTransaction BeginTransaction(IsolationLevel iso) => new SqlTransaction(this, iso);
        protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) => new SqlTransaction(this, isolationLevel);
        protected override DbCommand CreateDbCommand() => new SqlCommand(string.Empty, this);
        public new SqlCommand CreateCommand() => new SqlCommand(string.Empty, this);
    }

    public sealed class SqlTransaction : DbTransaction
    {
        private readonly SqlConnection _connection;
        private readonly IsolationLevel _isolationLevel;
        internal SqlTransaction(SqlConnection connection, IsolationLevel isolationLevel)
        {
            _connection = connection;
            _isolationLevel = isolationLevel;
        }
        public new SqlConnection Connection => _connection;
        protected override DbConnection DbConnection => _connection;
        public override IsolationLevel IsolationLevel => _isolationLevel;
        public override void Commit() { }
        public override void Rollback() { }
    }

    public sealed class SqlCommand : DbCommand
    {
        public SqlCommand() { Parameters = new SqlParameterCollection(); }
        public SqlCommand(string cmdText) : this() { CommandText = cmdText; }
        public SqlCommand(string cmdText, SqlConnection? connection) : this(cmdText) { Connection = connection; }
        public SqlCommand(string cmdText, SqlConnection? connection, SqlTransaction? transaction) : this(cmdText, connection) { Transaction = transaction; }

        public override string CommandText { get; set; } = string.Empty;
        public override int CommandTimeout { get; set; } = 30;
        public override CommandType CommandType { get; set; } = CommandType.Text;
        public override bool DesignTimeVisible { get; set; }
        public override UpdateRowSource UpdatedRowSource { get; set; }
        public new SqlConnection? Connection { get; set; }
        public new SqlTransaction? Transaction { get; set; }
        public new SqlParameterCollection Parameters { get; }
        protected override DbConnection? DbConnection { get => Connection; set => Connection = value as SqlConnection; }
        protected override DbParameterCollection DbParameterCollection => Parameters;
        protected override DbTransaction? DbTransaction { get => Transaction; set => Transaction = value as SqlTransaction; }

        public override void Cancel() { }
        public override int ExecuteNonQuery() => 1;
        public override object? ExecuteScalar() => 1;
        public override void Prepare() { }
        protected override DbParameter CreateDbParameter() => new SqlParameter();
        public new SqlParameter CreateParameter() => new SqlParameter();
        protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) => new SqlDataReader(new DataTable());
        public new SqlDataReader ExecuteReader() => new SqlDataReader(new DataTable());
        public new SqlDataReader ExecuteReader(CommandBehavior behavior) => new SqlDataReader(new DataTable());
    }

    public sealed class SqlParameter : DbParameter
    {
        public SqlParameter() { }
        public SqlParameter(string parameterName, object? value) { ParameterName = parameterName; Value = value; }
        public SqlParameter(string parameterName, SqlDbType dbType) { ParameterName = parameterName; SqlDbType = dbType; }
        public SqlParameter(string parameterName, SqlDbType dbType, int size) { ParameterName = parameterName; SqlDbType = dbType; Size = size; }

        public SqlDbType SqlDbType { get; set; } = SqlDbType.VarChar;
        public byte Precision { get; set; }
        public byte Scale { get; set; }
        public override DbType DbType { get; set; } = DbType.String;
        public override ParameterDirection Direction { get; set; } = ParameterDirection.Input;
        public override bool IsNullable { get; set; } = true;
        public override string ParameterName { get; set; } = string.Empty;
        public override int Size { get; set; }
        public override string SourceColumn { get; set; } = string.Empty;
        public override bool SourceColumnNullMapping { get; set; }
        public override object? Value { get; set; }
        public override void ResetDbType() { }
    }

    public sealed class SqlParameterCollection : DbParameterCollection
    {
        private readonly List<SqlParameter> _items = new();
        public override int Count => _items.Count;
        public override object SyncRoot => ((ICollection)_items).SyncRoot;
        public new SqlParameter this[int index] { get => _items[index]; set => _items[index] = value; }
        public new SqlParameter this[string parameterName]
        {
            get => _items[IndexOf(parameterName)];
            set => _items[IndexOf(parameterName)] = value;
        }
        public SqlParameter Add(SqlParameter value) { _items.Add(value); return value; }
        public SqlParameter Add(string parameterName, SqlDbType sqlDbType) { var p = new SqlParameter(parameterName, sqlDbType); _items.Add(p); return p; }
        public SqlParameter Add(string parameterName, SqlDbType sqlDbType, int size) { var p = new SqlParameter(parameterName, sqlDbType, size); _items.Add(p); return p; }
        public SqlParameter AddWithValue(string parameterName, object? value) { var p = new SqlParameter(parameterName, value ?? DBNull.Value); _items.Add(p); return p; }
        public override int Add(object value) { _items.Add((SqlParameter)value); return _items.Count - 1; }
        public override void AddRange(Array values) { foreach (var v in values) if (v is SqlParameter sp) _items.Add(sp); }
        public void AddRange(SqlParameter[] values) { if (values != null) _items.AddRange(values); }
        public override void Clear() => _items.Clear();
        public override bool Contains(object value) => value is SqlParameter sp && _items.Contains(sp);
        public override bool Contains(string value) => IndexOf(value) >= 0;
        public override void CopyTo(Array array, int index) => ((ICollection)_items).CopyTo(array, index);
        public override IEnumerator GetEnumerator() => _items.GetEnumerator();
        protected override DbParameter GetParameter(int index) => _items[index];
        protected override DbParameter GetParameter(string parameterName) => _items[IndexOf(parameterName)];
        public override int IndexOf(object value) => value is SqlParameter sp ? _items.IndexOf(sp) : -1;
        public override int IndexOf(string parameterName) => _items.FindIndex(p => string.Equals(p.ParameterName, parameterName, StringComparison.OrdinalIgnoreCase));
        public override void Insert(int index, object value) => _items.Insert(index, (SqlParameter)value);
        public override void Remove(object value) { if (value is SqlParameter sp) _items.Remove(sp); }
        public override void RemoveAt(int index) => _items.RemoveAt(index);
        public override void RemoveAt(string parameterName) { int i = IndexOf(parameterName); if (i >= 0) _items.RemoveAt(i); }
        protected override void SetParameter(int index, DbParameter value) => _items[index] = (SqlParameter)value;
        protected override void SetParameter(string parameterName, DbParameter value) => _items[IndexOf(parameterName)] = (SqlParameter)value;
    }

    public sealed class SqlDataReader : DbDataReader
    {
        private readonly DataTableReader _inner;
        internal SqlDataReader(DataTable table) => _inner = table.CreateDataReader();
        public override object this[int ordinal] => _inner[ordinal];
        public override object this[string name] => _inner[name];
        public override int Depth => _inner.Depth;
        public override int FieldCount => _inner.FieldCount;
        public override bool HasRows => _inner.HasRows;
        public override bool IsClosed => _inner.IsClosed;
        public override int RecordsAffected => _inner.RecordsAffected;
        public override bool GetBoolean(int ordinal) => _inner.GetBoolean(ordinal);
        public override byte GetByte(int ordinal) => _inner.GetByte(ordinal);
        public override long GetBytes(int ordinal, long dataOffset, byte[]? buffer, int bufferOffset, int length) => _inner.GetBytes(ordinal, dataOffset, buffer, bufferOffset, length);
        public override char GetChar(int ordinal) => _inner.GetChar(ordinal);
        public override long GetChars(int ordinal, long dataOffset, char[]? buffer, int bufferOffset, int length) => _inner.GetChars(ordinal, dataOffset, buffer, bufferOffset, length);
        public override string GetDataTypeName(int ordinal) => _inner.GetDataTypeName(ordinal);
        public override DateTime GetDateTime(int ordinal) => _inner.GetDateTime(ordinal);
        public override decimal GetDecimal(int ordinal) => _inner.GetDecimal(ordinal);
        public override double GetDouble(int ordinal) => _inner.GetDouble(ordinal);
        public override IEnumerator GetEnumerator() => _inner.GetEnumerator();
        public override Type GetFieldType(int ordinal) => _inner.GetFieldType(ordinal);
        public override float GetFloat(int ordinal) => _inner.GetFloat(ordinal);
        public override Guid GetGuid(int ordinal) => _inner.GetGuid(ordinal);
        public override short GetInt16(int ordinal) => _inner.GetInt16(ordinal);
        public override int GetInt32(int ordinal) => _inner.GetInt32(ordinal);
        public override long GetInt64(int ordinal) => _inner.GetInt64(ordinal);
        public override string GetName(int ordinal) => _inner.GetName(ordinal);
        public override int GetOrdinal(string name) => _inner.GetOrdinal(name);
        public override string GetString(int ordinal) => _inner.GetString(ordinal);
        public override object GetValue(int ordinal) => _inner.GetValue(ordinal);
        public override int GetValues(object[] values) => _inner.GetValues(values);
        public override bool IsDBNull(int ordinal) => _inner.IsDBNull(ordinal);
        public override bool NextResult() => _inner.NextResult();
        public override bool Read() => _inner.Read();
        public override void Close() => _inner.Close();
        public override DataTable? GetSchemaTable() => _inner.GetSchemaTable();
    }

    public class SqlException : DbException
    {
        public int Number { get; }
        public byte State { get; }
        public byte Class { get; }
        public string Procedure { get; } = string.Empty;
        public int LineNumber { get; }
        public SqlException(string message, int number = 50000) : base(message) { Number = number; }
    }
}

namespace System.Drawing
{
    [Flags]
    public enum FontStyle { Regular = 0, Bold = 1, Italic = 2, Underline = 4, Strikeout = 8 }
    public enum GraphicsUnit { World = 0, Display = 1, Pixel = 2, Point = 3, Inch = 4, Document = 5, Millimeter = 6 }
    public enum ContentAlignment
    {
        TopLeft = 1, TopCenter = 2, TopRight = 4,
        MiddleLeft = 16, MiddleCenter = 32, MiddleRight = 64,
        BottomLeft = 256, BottomCenter = 512, BottomRight = 1024
    }

    public sealed class Font : IDisposable
    {
        public string Name { get; }
        public float Size { get; }
        public FontStyle Style { get; }
        public GraphicsUnit Unit { get; }
        public Font(string familyName, float emSize, FontStyle style = FontStyle.Regular, GraphicsUnit unit = GraphicsUnit.Point)
        {
            Name = familyName; Size = emSize; Style = style; Unit = unit;
        }
        public Font(Font prototype, FontStyle newStyle) : this(prototype.Name, prototype.Size, newStyle, prototype.Unit) { }
        public void Dispose() { }
    }

    public sealed class Pen : IDisposable
    {
        public Color Color { get; set; }
        public float Width { get; set; }
        public Pen(Color color, float width = 1f) { Color = color; Width = width; }
        public void Dispose() { }
    }

    public class Brush : IDisposable { public virtual void Dispose() { } }
    public sealed class SolidBrush : Brush
    {
        public Color Color { get; set; }
        public SolidBrush(Color color) => Color = color;
    }

    public class Image : IDisposable
    {
        public int Width { get; set; }
        public int Height { get; set; }
        public virtual void Dispose() { }
    }
    public sealed class Bitmap : Image
    {
        public Bitmap(int width, int height) { Width = width; Height = height; }
    }
    public sealed class Icon : IDisposable { public void Dispose() { } }
    public sealed class Graphics : IDisposable
    {
        public void DrawLine(Pen pen, int x1, int y1, int x2, int y2) { }
        public void DrawRectangle(Pen pen, int x, int y, int width, int height) { }
        public void DrawRectangle(Pen pen, Rectangle rect) { }
        public void FillRectangle(Brush brush, int x, int y, int width, int height) { }
        public void FillRectangle(Brush brush, Rectangle rect) { }
        public void Dispose() { }
    }
}

namespace System.Windows.Forms
{
    public enum DockStyle { None, Top, Bottom, Left, Right, Fill }
    [Flags]
    public enum AnchorStyles { None = 0, Top = 1, Bottom = 2, Left = 4, Right = 8 }
    public enum FormStartPosition { Manual, CenterScreen, WindowsDefaultLocation, WindowsDefaultBounds, CenterParent }
    public enum FormBorderStyle { None, FixedSingle, Fixed3D, FixedDialog, Sizable, FixedToolWindow, SizableToolWindow }
    public enum FormWindowState { Normal, Minimized, Maximized }
    public enum DialogResult { None, OK, Cancel, Abort, Retry, Ignore, Yes, No }
    public enum MessageBoxButtons { OK, OKCancel, AbortRetryIgnore, YesNoCancel, YesNo, RetryCancel }
    public enum MessageBoxIcon { None = 0, Error = 16, Hand = 16, Stop = 16, Question = 32, Exclamation = 48, Warning = 48, Asterisk = 64, Information = 64 }
    public enum MessageBoxDefaultButton { Button1 = 0, Button2 = 256, Button3 = 512 }
    public enum FlatStyle { Flat, Popup, Standard, System }
    public enum BorderStyle { None, FixedSingle, Fixed3D }
    public enum ComboBoxStyle { Simple, DropDown, DropDownList }
    public enum DateTimePickerFormat { Long = 1, Short = 2, Time = 4, Custom = 8 }
    public enum Orientation { Horizontal, Vertical }
    public enum FixedPanel { None, Panel1, Panel2 }
    public enum ScrollBars { None, Horizontal, Vertical, Both }
    public enum CharacterCasing { Normal, Upper, Lower }
    public enum HorizontalAlignment { Left, Right, Center }
    public enum AutoScaleMode { None, Font, Dpi, Inherit }
    public enum AutoSizeMode { GrowOnly, GrowAndShrink }
    public enum ToolStripItemAlignment { Left, Right }
    public enum DataGridViewColumnSortMode { NotSortable, Automatic, Programmatic }
    public enum SizeType { AutoSize, Absolute, Percent }
    public enum TableLayoutPanelGrowStyle { FixedSize, AddRows, AddColumns }
    public enum TableLayoutPanelCellBorderStyle { None, Single, Inset, InsetDouble, Outset, OutsetDouble, OutsetPartial }
    public enum FlowDirection { LeftToRight, TopDown, RightToLeft, BottomUp }
    public enum SelectionMode { None, One, MultiSimple, MultiExtended }
    public enum DataGridViewSelectionMode { CellSelect, FullRowSelect, FullColumnSelect, RowHeaderSelect, ColumnHeaderSelect }
    public enum DataGridViewAutoSizeColumnsMode { None = 1, ColumnHeader = 2, AllCellsExceptHeader = 4, AllCells = 6, DisplayedCellsExceptHeader = 8, DisplayedCells = 10, Fill = 16 }
    public enum DataGridViewAutoSizeRowsMode { None, AllHeaders, AllCellsExceptHeaders, AllCells, DisplayedHeaders, DisplayedCellsExceptHeaders, DisplayedCells }
    public enum DataGridViewColumnHeadersHeightSizeMode { EnableResizing, DisableResizing, AutoSize }
    public enum DataGridViewRowHeadersWidthSizeMode { EnableResizing, DisableResizing, AutoSizeToAllHeaders, AutoSizeToDisplayedHeaders, AutoSizeToFirstHeader }
    public enum DataGridViewCellBorderStyle { Custom, Single, Raised, Sunken, None, SingleVertical, RaisedVertical, SunkenVertical, SingleHorizontal, RaisedHorizontal, SunkenHorizontal }
    public enum DataGridViewHeaderBorderStyle { Custom, Single, Raised, Sunken, None }
    public enum DataGridViewEditMode { EditOnKeystroke, EditOnKeystrokeOrF2, EditOnF2, EditOnEnter, EditProgrammatically }
    public enum DataGridViewContentAlignment
    {
        NotSet = 0, TopLeft = 1, TopCenter = 2, TopRight = 4,
        MiddleLeft = 16, MiddleCenter = 32, MiddleRight = 64,
        BottomLeft = 256, BottomCenter = 512, BottomRight = 1024
    }
    public enum DataGridViewTriState { NotSet, True, False }
    public enum Keys
    {
        None = 0, Back = 8, Tab = 9, Enter = 13, Return = 13, Escape = 27, Space = 32,
        Delete = 46, F1 = 112, F2 = 113, F3 = 114, F4 = 115, F5 = 116, F6 = 117, F12 = 123,
        Control = 0x20000, Shift = 0x10000, Alt = 0x40000
    }
    public enum TabAlignment { Top, Bottom, Left, Right }
    public enum TabAppearance { Normal, Buttons, FlatButtons }
    public enum TabSizeMode { Normal, FillToRight, Fixed }
    public enum ToolStripItemDisplayStyle { None, Text, Image, ImageAndText }
    public enum CloseReason { None, WindowsShutDown, MdiFormClosing, UserClosing, TaskManagerClosing, FormOwnerClosing, ApplicationExitCall }

    public struct Padding
    {
        public int Left { get; set; }
        public int Top { get; set; }
        public int Right { get; set; }
        public int Bottom { get; set; }
        public int All { get => Left; set => Left = Top = Right = Bottom = value; }
        public Padding(int all) { Left = Top = Right = Bottom = all; }
        public Padding(int left, int top, int right, int bottom) { Left = left; Top = top; Right = right; Bottom = bottom; }
        public static readonly Padding Empty = new(0);
    }

    public sealed class Cursor
    {
        public static readonly Cursor Default = new();
    }
    public static class Cursors
    {
        public static Cursor Default => Cursor.Default;
        public static Cursor Hand => Cursor.Default;
        public static Cursor WaitCursor => Cursor.Default;
        public static Cursor IBeam => Cursor.Default;
    }

    public class KeyEventArgs : EventArgs
    {
        public Keys KeyCode { get; set; }
        public Keys KeyData { get; set; }
        public bool Control { get; set; }
        public bool Shift { get; set; }
        public bool Alt { get; set; }
        public bool Handled { get; set; }
        public bool SuppressKeyPress { get; set; }
    }
    public delegate void KeyEventHandler(object? sender, KeyEventArgs e);

    public class KeyPressEventArgs : EventArgs
    {
        public char KeyChar { get; set; }
        public bool Handled { get; set; }
    }
    public delegate void KeyPressEventHandler(object? sender, KeyPressEventArgs e);

    public class FormClosingEventArgs : CancelEventArgs
    {
        public CloseReason CloseReason { get; set; }
    }
    public delegate void FormClosingEventHandler(object? sender, FormClosingEventArgs e);

    public class FormClosedEventArgs : EventArgs
    {
        public CloseReason CloseReason { get; set; }
    }
    public delegate void FormClosedEventHandler(object? sender, FormClosedEventArgs e);

    public class PaintEventArgs : EventArgs
    {
        public Graphics Graphics { get; } = new();
        public Rectangle ClipRectangle { get; set; }
    }
    public delegate void PaintEventHandler(object? sender, PaintEventArgs e);

    public class Control : Component
    {
        public Control() { Controls = new ControlCollection(this); }
        public string Name { get; set; } = string.Empty;
        public virtual string Text { get; set; } = string.Empty;
        public Size Size { get; set; }
        public Size MinimumSize { get; set; }
        public Size MaximumSize { get; set; }
        public Size ClientSize { get => Size; set => Size = value; }
        public Rectangle ClientRectangle => new Rectangle(0, 0, Size.Width, Size.Height);
        public Point Location { get; set; }
        public int Width { get => Size.Width; set => Size = new Size(value, Size.Height); }
        public int Height { get => Size.Height; set => Size = new Size(Size.Width, value); }
        public int Left { get => Location.X; set => Location = new Point(value, Location.Y); }
        public int Top { get => Location.Y; set => Location = new Point(Location.X, value); }
        public int Right => Left + Width;
        public int Bottom => Top + Height;
        public DockStyle Dock { get; set; }
        public AnchorStyles Anchor { get; set; } = AnchorStyles.Top | AnchorStyles.Left;
        public Padding Padding { get; set; }
        public Padding Margin { get; set; }
        public Color BackColor { get; set; }
        public Color ForeColor { get; set; }
        public Font Font { get; set; } = new Font("Segoe UI", 9.5f);
        public bool Enabled { get; set; } = true;
        public bool Visible { get; set; } = true;
        public virtual bool AutoSize { get; set; }
        public int TabIndex { get; set; }
        public bool TabStop { get; set; } = true;
        public object? Tag { get; set; }
        public Cursor Cursor { get; set; } = Cursors.Default;
        public Control? Parent { get; set; }
        public ControlCollection Controls { get; }
        protected virtual bool DoubleBuffered { get; set; }

        public event EventHandler? Click;
        public event EventHandler? DoubleClick;
        public event EventHandler? TextChanged;
        public event EventHandler? Resize;
        public event EventHandler? Enter;
        public event EventHandler? Leave;
        public event EventHandler? MouseEnter;
        public event EventHandler? MouseLeave;
        public event KeyEventHandler? KeyDown;
        public event KeyPressEventHandler? KeyPress;
        public event PaintEventHandler? Paint;

        public virtual void Focus() { }
        public virtual void Select() { }
        public virtual void Refresh() { }
        public virtual void Invalidate() { }
        public virtual void Show() => Visible = true;
        public virtual void Hide() => Visible = false;
        public void BringToFront() { }
        public void SendToBack() { }
        public void SuspendLayout() { }
        public void ResumeLayout(bool performLayout = true) { }
        public void PerformLayout() { }

        public class ControlCollection : List<Control>
        {
            private readonly Control _owner;
            public ControlCollection(Control owner) => _owner = owner;
            public new void Add(Control value) { if (value != null) { value.Parent = _owner; base.Add(value); } }
            public void AddRange(Control[] controls) { if (controls != null) foreach (var c in controls) Add(c); }
            public Control? this[string key] => Find(c => string.Equals(c.Name, key, StringComparison.OrdinalIgnoreCase));
        }
    }

    public class ScrollableControl : Control
    {
        public bool AutoScroll { get; set; }
        public Size AutoScrollMinSize { get; set; }
    }

    public class ContainerControl : ScrollableControl
    {
        public AutoScaleMode AutoScaleMode { get; set; }
        public SizeF AutoScaleDimensions { get; set; }
        public Control? ActiveControl { get; set; }
    }

    public class UserControl : ContainerControl
    {
        public BorderStyle BorderStyle { get; set; }
        public event EventHandler? Load;
    }

    public interface IButtonControl
    {
        DialogResult DialogResult { get; set; }
        void PerformClick();
    }

    public class Form : ContainerControl
    {
        public FormStartPosition StartPosition { get; set; }
        public FormBorderStyle FormBorderStyle { get; set; } = FormBorderStyle.Sizable;
        public FormWindowState WindowState { get; set; } = FormWindowState.Normal;
        public DialogResult DialogResult { get; set; } = DialogResult.None;
        public bool MaximizeBox { get; set; } = true;
        public bool MinimizeBox { get; set; } = true;
        public bool ControlBox { get; set; } = true;
        public bool ShowInTaskbar { get; set; } = true;
        public bool ShowIcon { get; set; } = true;
        public bool TopLevel { get; set; } = true;
        public Icon? Icon { get; set; }
        public bool KeyPreview { get; set; }
        public bool IsMdiContainer { get; set; }
        public Form? MdiParent { get; set; }
        public MenuStrip? MainMenuStrip { get; set; }
        public IButtonControl? AcceptButton { get; set; }
        public IButtonControl? CancelButton { get; set; }

        public event EventHandler? Load;
        public event EventHandler? Shown;
        public event FormClosingEventHandler? FormClosing;
        public event FormClosedEventHandler? FormClosed;

        public virtual void OnLoad(EventArgs e) => Load?.Invoke(this, e);
        public DialogResult ShowDialog() => DialogResult;
        public DialogResult ShowDialog(Control? owner) => DialogResult;
        public void Close() { }
        public void Activate() { }
    }

    public class Panel : ScrollableControl
    {
        public BorderStyle BorderStyle { get; set; }
        public AutoSizeMode AutoSizeMode { get; set; } = AutoSizeMode.GrowOnly;
    }

    public class GroupBox : Control
    {
        public FlatStyle FlatStyle { get; set; }
    }

    public class FlowLayoutPanel : Panel
    {
        public FlowDirection FlowDirection { get; set; } = FlowDirection.LeftToRight;
        public bool WrapContents { get; set; } = true;
    }

    public class TableLayoutStyle
    {
        public SizeType SizeType { get; set; }
    }
    public class ColumnStyle : TableLayoutStyle
    {
        public float Width { get; set; }
        public ColumnStyle() { }
        public ColumnStyle(SizeType sizeType, float width = 0f) { SizeType = sizeType; Width = width; }
    }
    public class RowStyle : TableLayoutStyle
    {
        public float Height { get; set; }
        public RowStyle() { }
        public RowStyle(SizeType sizeType, float height = 0f) { SizeType = sizeType; Height = height; }
    }
    public class TableLayoutColumnStyleCollection : List<ColumnStyle>
    {
        public new int Add(ColumnStyle style) { base.Add(style); return Count - 1; }
    }
    public class TableLayoutRowStyleCollection : List<RowStyle>
    {
        public new int Add(RowStyle style) { base.Add(style); return Count - 1; }
    }
    public class TableLayoutControlCollection : Control.ControlCollection
    {
        public TableLayoutControlCollection(Control owner) : base(owner) { }
        public void Add(Control control, int column, int row) => base.Add(control);
    }

    public class TableLayoutPanel : Panel
    {
        public TableLayoutPanel() { Controls = new TableLayoutControlCollection(this); }
        public new TableLayoutControlCollection Controls { get; }
        public int ColumnCount { get; set; }
        public int RowCount { get; set; }
        public TableLayoutColumnStyleCollection ColumnStyles { get; } = new();
        public TableLayoutRowStyleCollection RowStyles { get; } = new();
        public TableLayoutPanelGrowStyle GrowStyle { get; set; }
        public TableLayoutPanelCellBorderStyle CellBorderStyle { get; set; }
        public void SetColumnSpan(Control control, int value) { }
        public void SetRowSpan(Control control, int value) { }
        public void SetColumn(Control control, int column) { }
        public void SetRow(Control control, int row) { }
    }

    public class SplitterPanel : Panel
    {
        public SplitterPanel(SplitContainer owner) { }
    }
    public class SplitContainer : ContainerControl
    {
        public SplitContainer()
        {
            Panel1 = new SplitterPanel(this);
            Panel2 = new SplitterPanel(this);
        }
        public SplitterPanel Panel1 { get; }
        public SplitterPanel Panel2 { get; }
        public Orientation Orientation { get; set; } = Orientation.Vertical;
        public int SplitterDistance { get; set; } = 300;
        public int SplitterWidth { get; set; } = 6;
        public int Panel1MinSize { get; set; } = 25;
        public int Panel2MinSize { get; set; } = 25;
        public FixedPanel FixedPanel { get; set; } = FixedPanel.None;
        public bool IsSplitterFixed { get; set; }
        public bool Panel1Collapsed { get; set; }
        public bool Panel2Collapsed { get; set; }
        public BorderStyle BorderStyle { get; set; }
    }

    public class Label : Control
    {
        public ContentAlignment TextAlign { get; set; } = ContentAlignment.TopLeft;
        public BorderStyle BorderStyle { get; set; }
        public FlatStyle FlatStyle { get; set; }
        public bool AutoEllipsis { get; set; }
    }

    public class LinkLabel : Label
    {
        public Color LinkColor { get; set; }
        public event EventHandler? LinkClicked;
    }

    public class ButtonBase : Control
    {
        public FlatStyle FlatStyle { get; set; } = FlatStyle.Standard;
        public FlatButtonAppearance FlatAppearance { get; } = new();
        public ContentAlignment TextAlign { get; set; } = ContentAlignment.MiddleCenter;
        public bool UseVisualStyleBackColor { get; set; } = true;
        public bool AutoEllipsis { get; set; }
    }
    public class FlatButtonAppearance
    {
        public int BorderSize { get; set; } = 1;
        public Color BorderColor { get; set; }
        public Color MouseOverBackColor { get; set; }
        public Color MouseDownBackColor { get; set; }
    }
    public class Button : ButtonBase, IButtonControl
    {
        public DialogResult DialogResult { get; set; }
        public void PerformClick() { }
    }

    public class CheckBox : ButtonBase
    {
        private bool _checked;
        public bool Checked
        {
            get => _checked;
            set { if (_checked != value) { _checked = value; CheckedChanged?.Invoke(this, EventArgs.Empty); } }
        }
        public ContentAlignment CheckAlign { get; set; } = ContentAlignment.MiddleLeft;
        public event EventHandler? CheckedChanged;
    }

    public class RadioButton : ButtonBase
    {
        private bool _checked;
        public bool Checked
        {
            get => _checked;
            set { if (_checked != value) { _checked = value; CheckedChanged?.Invoke(this, EventArgs.Empty); } }
        }
        public event EventHandler? CheckedChanged;
    }

    public class TextBoxBase : Control
    {
        public bool ReadOnly { get; set; }
        public bool Multiline { get; set; }
        public int MaxLength { get; set; } = 32767;
        public BorderStyle BorderStyle { get; set; } = BorderStyle.FixedSingle;
        public void Clear() => Text = string.Empty;
        public void SelectAll() { }
        public void AppendText(string text) => Text += text;
    }
    public class TextBox : TextBoxBase
    {
        public char PasswordChar { get; set; }
        public bool UseSystemPasswordChar { get; set; }
        public ScrollBars ScrollBars { get; set; }
        public CharacterCasing CharacterCasing { get; set; }
        public HorizontalAlignment TextAlign { get; set; }
        public string PlaceholderText { get; set; } = string.Empty;
    }

    public class RichTextBox : TextBoxBase
    {
        public ScrollBars ScrollBars { get; set; }
        public bool WordWrap { get; set; } = true;
    }

    public class ListControl : Control
    {
        public object? DataSource { get; set; }
        public string DisplayMember { get; set; } = string.Empty;
        public string ValueMember { get; set; } = string.Empty;
        public virtual object? SelectedValue { get; set; }
        public virtual int SelectedIndex { get; set; } = -1;
        public event EventHandler? SelectedValueChanged;
    }

    public class ComboBox : ListControl
    {
        public ComboBox() { Items = new ObjectCollection(); }
        public ObjectCollection Items { get; }
        public ComboBoxStyle DropDownStyle { get; set; } = ComboBoxStyle.DropDown;
        public int DropDownWidth { get; set; }
        public int DropDownHeight { get; set; } = 200;
        public int MaxDropDownItems { get; set; } = 8;
        public object? SelectedItem { get; set; }
        public bool FormattingEnabled { get; set; } = true;
        public event EventHandler? SelectedIndexChanged;
        public event EventHandler? SelectionChangeCommitted;

        public class ObjectCollection : List<object>
        {
            public void AddRange(object[] items) { if (items != null) base.AddRange(items); }
        }
    }

    public class ListBox : ListControl
    {
        public ComboBox.ObjectCollection Items { get; } = new();
        public object? SelectedItem { get; set; }
        public SelectionMode SelectionMode { get; set; } = SelectionMode.One;
        public event EventHandler? SelectedIndexChanged;
    }

    public class NumericUpDown : Control
    {
        private decimal _value;
        public decimal Minimum { get; set; } = 0m;
        public decimal Maximum { get; set; } = 100m;
        public decimal Increment { get; set; } = 1m;
        public int DecimalPlaces { get; set; } = 0;
        public bool ThousandsSeparator { get; set; }
        public bool ReadOnly { get; set; }
        public BorderStyle BorderStyle { get; set; } = BorderStyle.FixedSingle;
        public HorizontalAlignment TextAlign { get; set; }
        public decimal Value
        {
            get => _value;
            set { _value = value; ValueChanged?.Invoke(this, EventArgs.Empty); }
        }
        public event EventHandler? ValueChanged;
    }

    public class DateTimePicker : Control
    {
        private DateTime _value = DateTime.Now;
        public DateTime Value
        {
            get => _value;
            set { _value = value; ValueChanged?.Invoke(this, EventArgs.Empty); }
        }
        public DateTime MinDate { get; set; } = new DateTime(1900, 1, 1);
        public DateTime MaxDate { get; set; } = new DateTime(2100, 12, 31);
        public DateTimePickerFormat Format { get; set; } = DateTimePickerFormat.Short;
        public string CustomFormat { get; set; } = "yyyy-MM-dd";
        public bool ShowCheckBox { get; set; }
        public bool Checked { get; set; } = true;
        public bool ShowUpDown { get; set; }
        public event EventHandler? ValueChanged;
    }

    public class TabPage : Panel
    {
        public TabPage() { }
        public TabPage(string text) { Text = text; }
        public bool UseVisualStyleBackColor { get; set; } = true;
    }

    public class TabControl : Control
    {
        public TabControl() { TabPages = new TabPageCollection(this); }
        public TabPageCollection TabPages { get; }
        public int SelectedIndex { get; set; }
        public TabPage? SelectedTab { get; set; }
        public TabAlignment Alignment { get; set; } = TabAlignment.Top;
        public TabAppearance Appearance { get; set; } = TabAppearance.Normal;
        public TabSizeMode SizeMode { get; set; } = TabSizeMode.Normal;
        public Point Padding { get; set; }
        public Size ItemSize { get; set; }
        public event EventHandler? SelectedIndexChanged;

        public class TabPageCollection : List<TabPage>
        {
            private readonly TabControl _owner;
            public TabPageCollection(TabControl owner) => _owner = owner;
            public new void Add(TabPage value) { _owner.Controls.Add(value); base.Add(value); }
            public void Add(string text) => Add(new TabPage(text));
            public void AddRange(TabPage[] pages) { if (pages != null) foreach (var p in pages) Add(p); }
        }
    }

    public class ProgressBar : Control
    {
        public int Minimum { get; set; } = 0;
        public int Maximum { get; set; } = 100;
        public int Value { get; set; } = 0;
    }

    public class PictureBox : Control
    {
        public Image? Image { get; set; }
        public BorderStyle BorderStyle { get; set; }
    }

    public class ToolTip : Component
    {
        public int AutoPopDelay { get; set; } = 5000;
        public int InitialDelay { get; set; } = 500;
        public int ReshowDelay { get; set; } = 100;
        public bool ShowAlways { get; set; } = true;
        public void SetToolTip(Control control, string caption) { }
    }

    public class ToolStrip : ScrollableControl
    {
        public ToolStrip() { Items = new ToolStripItemCollection(); }
        public ToolStripItemCollection Items { get; }
        public Color BackColor2 { get; set; }
        public bool GripStyle { get; set; }
        public Size ImageScalingSize { get; set; }
    }
    public class MenuStrip : ToolStrip { }
    public class StatusStrip : ToolStrip
    {
        public bool SizingGrip { get; set; } = true;
    }

    public class ToolStripItem : Component
    {
        public string Name { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public Color ForeColor { get; set; }
        public Color BackColor { get; set; }
        public Font Font { get; set; } = new Font("Segoe UI", 9.5f);
        public bool Enabled { get; set; } = true;
        public bool Visible { get; set; } = true;
        public bool AutoSize { get; set; } = true;
        public Size Size { get; set; }
        public int Width { get; set; }
        public Padding Padding { get; set; }
        public Padding Margin { get; set; }
        public object? Tag { get; set; }
        public ToolStripItemDisplayStyle DisplayStyle { get; set; } = ToolStripItemDisplayStyle.ImageAndText;
        public ToolStripItemAlignment Alignment { get; set; } = ToolStripItemAlignment.Left;
        public ContentAlignment TextAlign { get; set; } = ContentAlignment.MiddleCenter;
        public string? ToolTipText { get; set; }
        public event EventHandler? Click;
    }

    public class ToolStripItemCollection : List<ToolStripItem>
    {
        public ToolStripItem Add(string text) { var i = new ToolStripMenuItem(text); base.Add(i); return i; }
        public new int Add(ToolStripItem value) { base.Add(value); return Count - 1; }
        public void AddRange(ToolStripItem[] toolStripItems) { if (toolStripItems != null) base.AddRange(toolStripItems); }
    }

    public class ToolStripDropDownItem : ToolStripItem
    {
        public ToolStripItemCollection DropDownItems { get; } = new();
    }

    public class ToolStripMenuItem : ToolStripDropDownItem
    {
        public ToolStripMenuItem() { }
        public ToolStripMenuItem(string text) { Text = text; }
        public ToolStripMenuItem(string text, Image? image, EventHandler? onClick) { Text = text; if (onClick != null) Click += onClick; }
        public Keys ShortcutKeys { get; set; }
        public bool Checked { get; set; }
        public bool CheckOnClick { get; set; }
    }

    public class ToolStripSeparator : ToolStripItem { }
    public class ToolStripButton : ToolStripItem
    {
        public ToolStripButton() { }
        public ToolStripButton(string text, Image? image = null, EventHandler? onClick = null) { Text = text; if (onClick != null) Click += onClick; }
    }
    public class ToolStripLabel : ToolStripItem
    {
        public ToolStripLabel() { }
        public ToolStripLabel(string text) { Text = text; }
    }
    public class ToolStripStatusLabel : ToolStripLabel
    {
        public ToolStripStatusLabel() { }
        public ToolStripStatusLabel(string text) : base(text) { }
        public bool Spring { get; set; }
        public BorderStyle BorderSides { get; set; }
    }

    public class DataGridViewCellStyle
    {
        public Color BackColor { get; set; }
        public Color ForeColor { get; set; }
        public Color SelectionBackColor { get; set; }
        public Color SelectionForeColor { get; set; }
        public Font? Font { get; set; }
        public string Format { get; set; } = string.Empty;
        public object? NullValue { get; set; }
        public DataGridViewContentAlignment Alignment { get; set; }
        public DataGridViewTriState WrapMode { get; set; }
        public Padding Padding { get; set; }
    }

    public class DataGridViewBand
    {
        public int Index { get; set; }
        public bool Visible { get; set; } = true;
        public bool ReadOnly { get; set; }
        public bool Selected { get; set; }
        public bool Resizable { get; set; } = true;
        public object? Tag { get; set; }
        public DataGridViewCellStyle DefaultCellStyle { get; set; } = new();
    }

    public class DataGridViewColumn : DataGridViewBand
    {
        public string Name { get; set; } = string.Empty;
        public string HeaderText { get; set; } = string.Empty;
        public string DataPropertyName { get; set; } = string.Empty;
        public int Width { get; set; } = 100;
        public int MinimumWidth { get; set; } = 5;
        public float FillWeight { get; set; } = 100f;
        public int DisplayIndex { get; set; }
        public Type? ValueType { get; set; }
        public DataGridViewAutoSizeColumnsMode AutoSizeMode { get; set; }
        public DataGridViewColumnSortMode SortMode { get; set; } = DataGridViewColumnSortMode.Automatic;
    }
    public class DataGridViewTextBoxColumn : DataGridViewColumn { }
    public class DataGridViewCheckBoxColumn : DataGridViewColumn { }
    public class DataGridViewButtonColumn : DataGridViewColumn
    {
        public string Text { get; set; } = string.Empty;
        public bool UseColumnTextForButtonValue { get; set; }
        public FlatStyle FlatStyle { get; set; }
    }
    public class DataGridViewComboBoxColumn : DataGridViewColumn
    {
        public object? DataSource { get; set; }
        public string DisplayMember { get; set; } = string.Empty;
        public string ValueMember { get; set; } = string.Empty;
    }

    public class DataGridViewColumnCollection : List<DataGridViewColumn>
    {
        public DataGridViewColumn? this[string columnName] => Find(c => string.Equals(c.Name, columnName, StringComparison.OrdinalIgnoreCase) || string.Equals(c.DataPropertyName, columnName, StringComparison.OrdinalIgnoreCase));
        public int Add(string columnName, string headerText)
        {
            var col = new DataGridViewTextBoxColumn { Name = columnName, HeaderText = headerText, DataPropertyName = columnName };
            base.Add(col);
            return Count - 1;
        }
        public new int Add(DataGridViewColumn dataGridViewColumn) { base.Add(dataGridViewColumn); return Count - 1; }
        public void AddRange(params DataGridViewColumn[] dataGridViewColumns) { if (dataGridViewColumns != null) base.AddRange(dataGridViewColumns); }
        public bool Contains(string columnName) => this[columnName] != null;
    }

    public class DataGridViewCell
    {
        public object? Value { get; set; }
        public object? FormattedValue => Value;
        public int ColumnIndex { get; set; }
        public int RowIndex { get; set; }
        public bool Selected { get; set; }
        public bool ReadOnly { get; set; }
        public DataGridViewColumn OwningColumn { get; set; } = new();
        public DataGridViewCellStyle Style { get; set; } = new();
    }

    public class DataGridViewCellCollection : List<DataGridViewCell>
    {
        private readonly Dictionary<string, DataGridViewCell> _byName = new(StringComparer.OrdinalIgnoreCase);
        public DataGridViewCell this[string columnName]
        {
            get
            {
                if (!_byName.TryGetValue(columnName, out var cell))
                {
                    cell = new DataGridViewCell();
                    _byName[columnName] = cell;
                }
                return cell;
            }
            set => _byName[columnName] = value;
        }
    }

    public class DataGridViewRow : DataGridViewBand
    {
        public DataGridViewCellCollection Cells { get; } = new();
        public object? DataBoundItem { get; set; }
        public bool IsNewRow { get; set; }
        public int Height { get; set; } = 28;
    }

    public class DataGridViewRowCollection : List<DataGridViewRow>
    {
        public int Add(params object?[] values)
        {
            var r = new DataGridViewRow();
            if (values != null)
            {
                for (int i = 0; i < values.Length; i++)
                    r.Cells.Add(new DataGridViewCell { ColumnIndex = i, Value = values[i] });
            }
            base.Add(r);
            return Count - 1;
        }
    }

    public class DataGridViewSelectedRowCollection : List<DataGridViewRow> { }
    public class DataGridViewSelectedCellCollection : List<DataGridViewCell> { }

    public class DataGridViewCellEventArgs : EventArgs
    {
        public int ColumnIndex { get; }
        public int RowIndex { get; }
        public DataGridViewCellEventArgs(int columnIndex, int rowIndex) { ColumnIndex = columnIndex; RowIndex = rowIndex; }
    }
    public delegate void DataGridViewCellEventHandler(object? sender, DataGridViewCellEventArgs e);

    public class DataGridViewCellFormattingEventArgs : EventArgs
    {
        public int ColumnIndex { get; set; }
        public int RowIndex { get; set; }
        public object? Value { get; set; }
        public bool FormattingApplied { get; set; }
        public DataGridViewCellStyle CellStyle { get; set; } = new();
    }
    public delegate void DataGridViewCellFormattingEventHandler(object? sender, DataGridViewCellFormattingEventArgs e);

    public class DataGridViewDataErrorEventArgs : EventArgs
    {
        public Exception? Exception { get; set; }
        public bool ThrowException { get; set; }
        public bool Cancel { get; set; }
    }
    public delegate void DataGridViewDataErrorEventHandler(object? sender, DataGridViewDataErrorEventArgs e);

    public class DataGridView : Control
    {
        private object? _dataSource;
        public DataGridViewColumnCollection Columns { get; } = new();
        public DataGridViewRowCollection Rows { get; } = new();
        public DataGridViewSelectedRowCollection SelectedRows { get; } = new();
        public DataGridViewSelectedCellCollection SelectedCells { get; } = new();
        public DataGridViewRow? CurrentRow => SelectedRows.Count > 0 ? SelectedRows[0] : (Rows.Count > 0 ? Rows[0] : null);
        public DataGridViewCell? CurrentCell => CurrentRow != null && CurrentRow.Cells.Count > 0 ? CurrentRow.Cells[0] : null;
        public DataGridViewRow RowTemplate { get; set; } = new();
        public object? DataSource
        {
            get => _dataSource;
            set
            {
                _dataSource = value;
                Rows.Clear();
                if (value is DataTable dt)
                {
                    if (AutoGenerateColumns && Columns.Count == 0)
                    {
                        foreach (DataColumn dc in dt.Columns)
                            Columns.Add(dc.ColumnName, dc.ColumnName);
                    }
                    foreach (DataRow dr in dt.Rows)
                    {
                        var row = new DataGridViewRow { DataBoundItem = dr };
                        for (int i = 0; i < dt.Columns.Count; i++)
                        {
                            var colName = dt.Columns[i].ColumnName;
                            var cell = new DataGridViewCell { ColumnIndex = i, Value = dr[i] };
                            row.Cells.Add(cell);
                            row.Cells[colName] = cell;
                        }
                        Rows.Add(row);
                    }
                }
                DataBindingComplete?.Invoke(this, new DataGridViewBindingCompleteEventArgs());
            }
        }
        public bool AutoGenerateColumns { get; set; } = true;
        public bool AllowUserToAddRows { get; set; }
        public bool AllowUserToDeleteRows { get; set; }
        public bool AllowUserToResizeRows { get; set; }
        public bool AllowUserToResizeColumns { get; set; } = true;
        public bool AllowUserToOrderColumns { get; set; }
        public bool ReadOnly { get; set; }
        public bool MultiSelect { get; set; }
        public bool EnableHeadersVisualStyles { get; set; }
        public bool RowHeadersVisible { get; set; }
        public bool ColumnHeadersVisible { get; set; } = true;
        public int ColumnHeadersHeight { get; set; } = 34;
        public int RowHeadersWidth { get; set; } = 30;
        public Color BackgroundColor { get; set; }
        public Color GridColor { get; set; }
        public BorderStyle BorderStyle { get; set; }
        public DataGridViewCellBorderStyle CellBorderStyle { get; set; }
        public DataGridViewHeaderBorderStyle ColumnHeadersBorderStyle { get; set; }
        public DataGridViewHeaderBorderStyle RowHeadersBorderStyle { get; set; }
        public DataGridViewSelectionMode SelectionMode { get; set; } = DataGridViewSelectionMode.FullRowSelect;
        public DataGridViewAutoSizeColumnsMode AutoSizeColumnsMode { get; set; } = DataGridViewAutoSizeColumnsMode.Fill;
        public DataGridViewAutoSizeRowsMode AutoSizeRowsMode { get; set; } = DataGridViewAutoSizeRowsMode.None;
        public DataGridViewColumnHeadersHeightSizeMode ColumnHeadersHeightSizeMode { get; set; }
        public DataGridViewRowHeadersWidthSizeMode RowHeadersWidthSizeMode { get; set; }
        public DataGridViewEditMode EditMode { get; set; }
        public ScrollBars ScrollBars { get; set; } = ScrollBars.Both;
        public DataGridViewCellStyle ColumnHeadersDefaultCellStyle { get; set; } = new();
        public DataGridViewCellStyle DefaultCellStyle { get; set; } = new();
        public DataGridViewCellStyle AlternatingRowsDefaultCellStyle { get; set; } = new();
        public DataGridViewCellStyle RowsDefaultCellStyle { get; set; } = new();
        public DataGridViewCellStyle RowHeadersDefaultCellStyle { get; set; } = new();

        public event EventHandler? SelectionChanged;
        public event DataGridViewCellEventHandler? CellClick;
        public event DataGridViewCellEventHandler? CellDoubleClick;
        public event DataGridViewCellEventHandler? CellContentClick;
        public event DataGridViewCellEventHandler? CellValueChanged;
        public event DataGridViewCellFormattingEventHandler? CellFormatting;
        public event DataGridViewDataErrorEventHandler? DataError;
        public event DataGridViewBindingCompleteEventHandler? DataBindingComplete;

        public void ClearSelection() => SelectedRows.Clear();
        public void AutoResizeColumns() { }
        public void AutoResizeColumns(DataGridViewAutoSizeColumnsMode mode) { }
        public void EndEdit() { }
    }

    public class DataGridViewBindingCompleteEventArgs : EventArgs { }
    public delegate void DataGridViewBindingCompleteEventHandler(object? sender, DataGridViewBindingCompleteEventArgs e);

    public static class MessageBox
    {
        public static DialogResult Show(string text) => DialogResult.OK;
        public static DialogResult Show(string text, string caption) => DialogResult.OK;
        public static DialogResult Show(string text, string caption, MessageBoxButtons buttons) => DialogResult.OK;
        public static DialogResult Show(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon) => DialogResult.OK;
        public static DialogResult Show(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton defaultButton) => DialogResult.OK;
        public static DialogResult Show(Control? owner, string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon) => DialogResult.OK;
    }

    public class CommonDialog : Component
    {
        public DialogResult ShowDialog() => DialogResult.OK;
        public DialogResult ShowDialog(Control? owner) => DialogResult.OK;
    }
    public class FileDialog : CommonDialog
    {
        public string FileName { get; set; } = string.Empty;
        public string Filter { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string DefaultExt { get; set; } = string.Empty;
        public string InitialDirectory { get; set; } = string.Empty;
        public bool OverwritePrompt { get; set; } = true;
        public bool RestoreDirectory { get; set; } = true;
    }
    public sealed class SaveFileDialog : FileDialog { }
    public sealed class OpenFileDialog : FileDialog { }

    public static class Application
    {
        public static string StartupPath => AppContext.BaseDirectory;
        public static void EnableVisualStyles() { }
        public static void SetCompatibleTextRenderingDefault(bool defaultValue) { }
        public static void SetHighDpiMode(HighDpiMode highDpiMode) { }
        public static void Run(Form mainForm) => mainForm.OnLoad(EventArgs.Empty);
        public static void Exit() { }
        public static void DoEvents() { }
    }
    public enum HighDpiMode { DpiUnaware, SystemAware, PerMonitor, PerMonitorV2, DpiUnawareGdiScaled }

    public static class Clipboard
    {
        public static void SetText(string text) { }
    }
}
#endif
