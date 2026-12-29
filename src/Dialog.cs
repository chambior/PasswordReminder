namespace PasswordReminder;

/// <summary>Shared layout: a small fixed window with stacked rows. Never topmost.</summary>
internal abstract class Dialog : Form
{
    private readonly TableLayoutPanel _rows = new()
    {
        AutoSize = true,
        AutoSizeMode = AutoSizeMode.GrowAndShrink,
        ColumnCount = 1,
        Padding = new Padding(12),
    };

    protected Label Message { get; } = new() { AutoSize = true, ForeColor = Color.Firebrick, Text = " " };

    protected Dialog(string title, Icon icon)
    {
        Text = title;
        Icon = icon;
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        _rows.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 460));
        Controls.Add(_rows);
    }

    protected void AddRows(params Control[] controls) => _rows.Controls.AddRange(controls);

    protected static Label Caption(string text) => new() { Text = text, AutoSize = true, MaximumSize = new Size(460, 0) };

    protected Button SubmitButton(string text, Action submit)
    {
        var button = new Button { Text = text, AutoSize = true, Anchor = AnchorStyles.Right };
        button.Click += (_, _) => submit();
        AcceptButton = button;
        return button;
    }
}
