using System.Collections.ObjectModel;

namespace System.Windows.Forms;

// TaskDialog is rendered with the compatibility layer's own Form/Label/Button, i.e. on top of the shim itself.
public class TaskDialogControl
{
    public object? Tag { get; set; }
    public TaskDialogPage? BoundPage { get; internal set; }
}

public class TaskDialogButton : TaskDialogControl
{
    private readonly DialogResult? _result;
    public TaskDialogButton() { }
    public TaskDialogButton(string? text, bool enabled = true, bool allowCloseDialog = true) { Text = text; Enabled = enabled; AllowCloseDialog = allowCloseDialog; }
    private TaskDialogButton(DialogResult result, string text) { _result = result; Text = text; }
    public string? Text { get; set; }
    public bool Enabled { get; set; } = true;
    public bool Visible { get; set; } = true;
    public bool AllowCloseDialog { get; set; } = true;
    public bool ShowShieldIcon { get; set; }
    public event EventHandler? Click;
    internal DialogResult Result => _result ?? DialogResult.None;
    internal void PerformClick() => Click?.Invoke(this, EventArgs.Empty);
    public static TaskDialogButton OK => new(DialogResult.OK, "OK");
    public static TaskDialogButton Cancel => new(DialogResult.Cancel, "Cancel");
    public static TaskDialogButton Abort => new(DialogResult.Abort, "Abort");
    public static TaskDialogButton Retry => new(DialogResult.Retry, "Retry");
    public static TaskDialogButton Ignore => new(DialogResult.Ignore, "Ignore");
    public static TaskDialogButton Yes => new(DialogResult.Yes, "Yes");
    public static TaskDialogButton No => new(DialogResult.No, "No");
    public static TaskDialogButton Close => new(DialogResult.Cancel, "Close");
    public static TaskDialogButton Help => new(DialogResult.None, "Help");
    public static TaskDialogButton TryAgain => new(DialogResult.TryAgain, "Try Again");
    public static TaskDialogButton Continue => new(DialogResult.Continue, "Continue");
    public override bool Equals(object? obj) => obj is TaskDialogButton b && (ReferenceEquals(this, b) || (_result is not null && _result == b._result));
    public override int GetHashCode() => _result?.GetHashCode() ?? base.GetHashCode();
    public static bool operator ==(TaskDialogButton? a, TaskDialogButton? b) => a is null ? b is null : a.Equals(b);
    public static bool operator !=(TaskDialogButton? a, TaskDialogButton? b) => !(a == b);
    public override string ToString() => Text ?? "";
}

public sealed class TaskDialogCommandLinkButton : TaskDialogButton
{
    public TaskDialogCommandLinkButton() { }
    public TaskDialogCommandLinkButton(string? text, string? descriptionText = null, bool enabled = true, bool allowCloseDialog = true) : base(text, enabled, allowCloseDialog) { DescriptionText = descriptionText; }
    public string? DescriptionText { get; set; }
}

public class TaskDialogButtonCollection : Collection<TaskDialogButton>
{
    public TaskDialogButtonCollection() { }
    public TaskDialogButton Add(string? text, bool enabled = true, bool allowCloseDialog = true) { TaskDialogButton b = new(text, enabled, allowCloseDialog); Add(b); return b; }
}

public class TaskDialogRadioButtonCollection : Collection<TaskDialogRadioButton> { }
public sealed class TaskDialogRadioButton : TaskDialogControl
{
    public TaskDialogRadioButton() { }
    public TaskDialogRadioButton(string? text) { Text = text; }
    public string? Text { get; set; }
    public bool Checked { get; set; }
    public bool Enabled { get; set; } = true;
    public event EventHandler? CheckedChanged;
}

public sealed class TaskDialogVerificationCheckBox : TaskDialogControl
{
    public TaskDialogVerificationCheckBox() { }
    public TaskDialogVerificationCheckBox(string? text, bool isChecked = false) { Text = text; Checked = isChecked; }
    public string? Text { get; set; }
    public bool Checked { get; set; }
    public CheckState CheckState { get => Checked ? CheckState.Checked : CheckState.Unchecked; set => Checked = value != CheckState.Unchecked; }
    public event EventHandler? CheckedChanged;
    internal void RaiseCheckedChanged() => CheckedChanged?.Invoke(this, EventArgs.Empty);
    public static implicit operator TaskDialogVerificationCheckBox(string verificationText) => new(verificationText);
}

public sealed class TaskDialogExpander : TaskDialogControl
{
    public TaskDialogExpander() { }
    public TaskDialogExpander(string? text) { Text = text; }
    public string? Text { get; set; }
    public string? ExpandedButtonText { get; set; }
    public string? CollapsedButtonText { get; set; }
    public bool Expanded { get; set; }
    public TaskDialogExpanderPosition Position { get; set; }
    public event EventHandler? ExpandedChanged;
}

public sealed class TaskDialogFootnote : TaskDialogControl
{
    public TaskDialogFootnote() { }
    public TaskDialogFootnote(string? text) { Text = text; }
    public string? Text { get; set; }
    public TaskDialogIcon? Icon { get; set; }
    public static implicit operator TaskDialogFootnote(string footnoteText) => new(footnoteText);
}

public sealed class TaskDialogProgressBar : TaskDialogControl
{
    public TaskDialogProgressBar() { }
    public TaskDialogProgressBar(TaskDialogProgressBarState state) { State = state; }
    public TaskDialogProgressBarState State { get; set; }
    public int Minimum { get; set; }
    public int Maximum { get; set; } = 100;
    public int Value { get; set; }
}

public class TaskDialogIcon
{
    private readonly string _kind;
    private TaskDialogIcon(string kind) { _kind = kind; }
    public TaskDialogIcon(Bitmap image) { _kind = "custom"; }
    public TaskDialogIcon(Icon icon) { _kind = "custom"; }
    public static TaskDialogIcon None { get; } = new("none");
    public static TaskDialogIcon Information { get; } = new("i");
    public static TaskDialogIcon Warning { get; } = new("!");
    public static TaskDialogIcon Error { get; } = new("x");
    public static TaskDialogIcon Shield { get; } = new("shield");
    public static TaskDialogIcon ShieldBlueBar { get; } = new("shield");
    public static TaskDialogIcon ShieldGrayBar { get; } = new("shield");
    public static TaskDialogIcon ShieldWarningYellowBar { get; } = new("shield");
    public static TaskDialogIcon ShieldErrorRedBar { get; } = new("shield");
    public static TaskDialogIcon ShieldSuccessGreenBar { get; } = new("shield");
    internal string Kind => _kind;
}

public class TaskDialogPage
{
    public TaskDialogPage() { }
    public string? Caption { get; set; }
    public string? Heading { get; set; }
    public string? Text { get; set; }
    public TaskDialogIcon? Icon { get; set; }
    public TaskDialogButtonCollection Buttons { get; set; } = new();
    public TaskDialogRadioButtonCollection RadioButtons { get; set; } = new();
    public TaskDialogButton? DefaultButton { get; set; }
    public TaskDialogVerificationCheckBox? Verification { get; set; }
    public TaskDialogExpander? Expander { get; set; }
    public TaskDialogFootnote? Footnote { get; set; }
    public TaskDialogProgressBar? ProgressBar { get; set; }
    public bool AllowCancel { get; set; }
    public bool AllowMinimize { get; set; }
    public bool EnableLinks { get; set; }
    public bool SizeToContent { get; set; }
    public bool RightToLeftLayout { get; set; }
    public TaskDialog? BoundDialog { get; internal set; }
    public event EventHandler? Created;
    public event EventHandler? Destroyed;
    public event EventHandler? HelpRequest;
    public event EventHandler<LinkClickedEventArgs>? LinkClicked;
    public void Navigate(TaskDialogPage page) { }
}

public sealed class TaskDialog : IWin32Window
{
    private TaskDialog() { }
    public IntPtr Handle => IntPtr.Zero;
    public void Close() { }

    public static TaskDialogButton ShowDialog(TaskDialogPage page, TaskDialogStartupLocation startupLocation = TaskDialogStartupLocation.CenterOwner) => ShowDialog(null, page, startupLocation);
    public static TaskDialogButton ShowDialog(IntPtr hwndOwner, TaskDialogPage page, TaskDialogStartupLocation startupLocation = TaskDialogStartupLocation.CenterOwner) => ShowDialog(null, page, startupLocation);
    public static Task<TaskDialogButton> ShowDialogAsync(TaskDialogPage page, TaskDialogStartupLocation startupLocation = TaskDialogStartupLocation.CenterOwner) => Task.FromResult(ShowDialog(null, page, startupLocation));
    public static Task<TaskDialogButton> ShowDialogAsync(IWin32Window? owner, TaskDialogPage page, TaskDialogStartupLocation startupLocation = TaskDialogStartupLocation.CenterOwner) => Task.FromResult(ShowDialog(owner, page, startupLocation));

    public static TaskDialogButton ShowDialog(IWin32Window? owner, TaskDialogPage page, TaskDialogStartupLocation startupLocation = TaskDialogStartupLocation.CenterOwner)
    {
        TaskDialogButton? clicked = null;
        Form form = new()
        {
            Text = page.Caption ?? "", FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false, MaximizeBox = false, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(0),
        };
        TableLayoutPanel body = new() { ColumnCount = 1, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Top, Padding = new Padding(16, 12, 16, 8), BackColor = SystemColors.Window };
        string? iconGlyph = page.Icon?.Kind switch { "i" => "ℹ", "!" => "⚠", "x" => "⛔", "shield" => "🛡", _ => null };
        if (!string.IsNullOrEmpty(page.Heading) || iconGlyph is not null)
        {
            body.Controls.Add(new Label
            {
                Text = (iconGlyph is null ? "" : iconGlyph + "  ") + (page.Heading ?? ""), AutoSize = true, MaximumSize = new Size(520, 0),
                Font = new Font(Control.DefaultFont.FontFamily, 12f), ForeColor = Color.FromArgb(0, 51, 153), Margin = new Padding(0, 0, 0, 8),
            });
        }

        if (!string.IsNullOrEmpty(page.Text))
        {
            body.Controls.Add(new Label { Text = page.Text, AutoSize = true, MaximumSize = new Size(520, 0), Margin = new Padding(0, 0, 0, 8) });
        }

        void Finish(TaskDialogButton b)
        {
            clicked = b;
            b.PerformClick();
            if (b.AllowCloseDialog) form.Close();
        }

        foreach (TaskDialogCommandLinkButton link in page.Buttons.OfType<TaskDialogCommandLinkButton>())
        {
            Button btn = new()
            {
                Text = "➜  " + link.Text + (string.IsNullOrEmpty(link.DescriptionText) ? "" : "\n     " + link.DescriptionText),
                AutoSize = true, MinimumSize = new Size(480, 0), TextAlign = ContentAlignment.MiddleLeft, FlatStyle = FlatStyle.Flat, Enabled = link.Enabled, Margin = new Padding(0, 2, 0, 2),
            };
            btn.Click += (_, _) => Finish(link);
            body.Controls.Add(btn);
        }

        if (page.Expander is { } expander && !string.IsNullOrEmpty(expander.Text))
        {
            body.Controls.Add(new Label { Text = expander.Text, AutoSize = true, MaximumSize = new Size(520, 0), ForeColor = SystemColors.GrayText });
        }

        form.Controls.Add(body);

        FlowLayoutPanel footer = new() { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(12, 8, 12, 8), WrapContents = false };
        foreach (TaskDialogButton b in page.Buttons.Where(b => b is not TaskDialogCommandLinkButton && b.Visible).Reverse())
        {
            Button btn = new() { Text = b.Text ?? "", AutoSize = true, MinimumSize = new Size(75, 23), Enabled = b.Enabled };
            btn.Click += (_, _) => Finish(b);
            footer.Controls.Add(btn);
            if (b == page.DefaultButton) form.AcceptButton = btn;
        }

        if (page.Verification is { } verification)
        {
            CheckBox cb = new() { Text = verification.Text ?? "", AutoSize = true, Checked = verification.Checked };
            cb.CheckedChanged += (_, _) => { verification.Checked = cb.Checked; verification.RaiseCheckedChanged(); };
            footer.Controls.Add(cb);
        }

        form.Controls.Add(footer);
        footer.BringToFront();
        form.ShowDialog(owner);
        return clicked ?? (page.Buttons.Count == 1 ? page.Buttons[0] : TaskDialogButton.Cancel);
    }
}
