using RestoPanel.Core;

namespace RestoPanel.UI;

internal sealed class EditorDialog : Form
{
    private readonly TableLayoutPanel fields = new() { Dock = DockStyle.Fill, AutoScroll = true, ColumnCount = 2, Padding = new Padding(24, 10, 24, 10) };
    private readonly Label error = new() { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(24, 2, 24, 0), ForeColor = Theme.Warning };
    private readonly ModernButton save = new() { Text = "Kaydet", Size = new Size(140, 40), BackColor = Theme.Primary, ForeColor = Theme.Text };
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Action? SaveRequested { get; set; }

    public EditorDialog(string title, string description)
    {
        Text = title; StartPosition = FormStartPosition.CenterParent; FormBorderStyle = FormBorderStyle.FixedDialog;
        Icon = BrandAssets.WindowIcon;
        MaximizeBox = MinimizeBox = false; ShowInTaskbar = false; BackColor = Theme.Background; ForeColor = Theme.Text;
        Font = new Font("Segoe UI", 10); ClientSize = new Size(570, 450); AutoScaleMode = AutoScaleMode.None;
        Label heading = new() { Text = title, Font = new Font("Segoe UI", 18, FontStyle.Bold), Dock = DockStyle.Top, Height = 64, Padding = new Padding(24, 16, 0, 0) };
        Label subtitle = new() { Text = description, ForeColor = Theme.Muted, Dock = DockStyle.Top, Height = 66, Padding = new Padding(24, 4, 24, 0) };
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 148)); fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        FlowLayoutPanel buttons = new() { Dock = DockStyle.Bottom, Height = 72, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(20, 12, 24, 12) };
        ModernButton cancel = new() { Text = "Vazgeç", DialogResult = DialogResult.Cancel, Size = new Size(120, 40), BackColor = Theme.Surface, ForeColor = Theme.Text };
        buttons.Controls.AddRange([save, cancel]);
        Controls.Add(fields); Controls.Add(error); Controls.Add(buttons); Controls.Add(subtitle); Controls.Add(heading);
        AcceptButton = save; CancelButton = cancel;
        save.Click += (_, _) =>
        {
            save.Enabled = false; error.Text = "";
            try { SaveRequested?.Invoke(); DialogResult = DialogResult.OK; Close(); }
            catch (BusinessException ex) { error.Text = ex.Message; }
            catch (ConcurrencyException ex) { error.Text = ex.Message; }
            catch (Exception ex) { AppDiagnostics.Record(ex); error.Text = "İşlem kaydedilemedi. Verileri yenileyip tekrar deneyin."; }
            finally { if (!IsDisposed) save.Enabled = true; }
        };
    }

    private T AddField<T>(string label, T input) where T : Control
    {
        int row = fields.RowCount++;
        fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        Label caption = new() { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Theme.Muted };
        input.Dock = DockStyle.Top; input.Margin = new Padding(0, 10, 0, 4);
        input.BackColor = Theme.Surface; input.ForeColor = Theme.Text; input.Font = Font;
        fields.Controls.Add(caption, 0, row); fields.Controls.Add(input, 1, row);
        ClientSize = new Size(570, Math.Min(800, 280 + fields.RowCount * 54));
        return input;
    }
    public TextBox TextField(string label, string value = "", bool password = false) => AddField(label, new TextBox { Text = value, MaxLength = password ? 128 : 250, UseSystemPasswordChar = password, BorderStyle = BorderStyle.FixedSingle });
    public NumericUpDown NumberField(string label, decimal value = 0, decimal max = 100_000, int decimals = 0) =>
        AddField(label, new NumericUpDown { Minimum = 0, Maximum = max, DecimalPlaces = decimals, Value = Math.Clamp(value, 0, max), ThousandsSeparator = true });
    public CheckBox CheckField(string label, bool value) => AddField(label, new CheckBox { Checked = value, Text = "Evet", AutoSize = true });
    public DateTimePicker DateField(string label, DateTime value) => AddField(label, new DateTimePicker { Value = value, Format = DateTimePickerFormat.Custom, CustomFormat = "dd.MM.yyyy HH:mm", ShowUpDown = true });
    public ComboBox ChoiceField<T>(string label, IEnumerable<Choice<T>> options, int selected = 0)
    {
        ComboBox input = new() { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat };
        foreach (Choice<T> choice in options) input.Items.Add(choice);
        if (input.Items.Count > 0) input.SelectedIndex = Math.Clamp(selected, 0, input.Items.Count - 1);
        return AddField(label, input);
    }
    public static T Value<T>(ComboBox input) => input.SelectedItem is Choice<T> choice ? choice.Value : throw new BusinessException("Bir seçim yapın.");

    protected override void OnLoad(EventArgs e)
    {
        Scale(new SizeF(DeviceDpi / 96f, DeviceDpi / 96f));
        base.OnLoad(e);
        Rectangle area = Screen.FromControl(this).WorkingArea;
        Size = new Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
    }
}

internal sealed record Choice<T>(T Value, string Label)
{
    public override string ToString() => Label;
}
