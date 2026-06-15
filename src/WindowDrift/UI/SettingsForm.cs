using System.Diagnostics;
using WindowDrift.Models;

namespace WindowDrift.UI;

public sealed class SettingsForm : Form
{
    private readonly CheckBox _enabledCheckBox = new();
    private readonly NumericUpDown _idleDelayInput = new();
    private readonly NumericUpDown _speedInput = new();
    private readonly NumericUpDown _paddingInput = new();
    private readonly CheckBox _restoreCheckBox = new();
    private readonly CheckBox _startupCheckBox = new();
    private readonly ComboBox _modeComboBox = new();
    private readonly TextBox _exclusionsTextBox = new();

    public SettingsForm(AppSettings settings, Icon applicationIcon)
    {
        Text = "Window Drift Settings";
        Icon = (Icon)applicationIcon.Clone();
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(540, 640);
        Font = new Font("Segoe UI", 9F);
        BackColor = Color.FromArgb(24, 24, 27);
        ForeColor = Color.FromArgb(235, 235, 238);

        BuildLayout();
        LoadSettings(settings);
    }

    public event EventHandler<AppSettings>? SettingsSaved;

    private void BuildLayout()
    {
        Label title = new()
        {
            Text = "Window Drift",
            Font = new Font("Segoe UI Semibold", 20F),
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 3)
        };

        Label subtitle = new()
        {
            Text = "A calm kinetic composition for your idle desktop.",
            ForeColor = Color.FromArgb(160, 160, 168),
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 18)
        };

        StyleCheckBox(_enabledCheckBox, "Enable Window Drift");
        ConfigureNumber(_idleDelayInput, 5, 86_400, 1);
        ConfigureNumber(_speedInput, 1, 40, 1);
        ConfigureNumber(_paddingInput, 0, 200, 1);
        StyleCheckBox(_restoreCheckBox, "Restore original positions when input resumes");
        StyleCheckBox(_startupCheckBox, "Start with Windows");

        _modeComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _modeComboBox.Items.AddRange(["Slow drift", "Bounce", "Random drift"]);
        _modeComboBox.Width = 220;

        _exclusionsTextBox.Multiline = true;
        _exclusionsTextBox.ScrollBars = ScrollBars.Vertical;
        _exclusionsTextBox.Height = 82;
        _exclusionsTextBox.Dock = DockStyle.Fill;
        _exclusionsTextBox.BackColor = Color.FromArgb(34, 34, 39);
        _exclusionsTextBox.ForeColor = ForeColor;
        _exclusionsTextBox.BorderStyle = BorderStyle.FixedSingle;

        TableLayoutPanel fields = new()
        {
            AutoSize = true,
            Dock = DockStyle.Top,
            ColumnCount = 2,
            RowCount = 8,
            Padding = new Padding(0),
            Margin = new Padding(0)
        };
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        AddField(fields, 0, "Idle delay (seconds)", _idleDelayInput);
        AddField(fields, 1, "Movement speed (pixels/second)", _speedInput);
        AddField(fields, 2, "Bounce padding (pixels)", _paddingInput);
        AddField(fields, 3, "Artistic mode", _modeComboBox);

        FlowLayoutPanel checks = new()
        {
            FlowDirection = FlowDirection.TopDown,
            AutoSize = true,
            WrapContents = false,
            Dock = DockStyle.Top,
            Margin = new Padding(0, 12, 0, 12)
        };
        checks.Controls.Add(_restoreCheckBox);
        checks.Controls.Add(_startupCheckBox);

        Label exclusionsLabel = new()
        {
            Text = "Excluded process names (one per line)",
            AutoSize = true,
            Margin = new Padding(0, 8, 0, 5)
        };

        Label exclusionsHint = new()
        {
            Text = "Examples: explorer.exe, steam.exe, photoshop.exe, cod.exe",
            AutoSize = true,
            ForeColor = Color.FromArgb(130, 130, 140),
            Margin = new Padding(0, 5, 0, 0)
        };

        Button saveButton = CreateButton("Save", Color.FromArgb(236, 236, 238), Color.FromArgb(20, 20, 23));
        saveButton.Click += SaveButton_Click;
        Button cancelButton = CreateButton("Close", Color.FromArgb(52, 52, 58), ForeColor);
        cancelButton.Click += (_, _) => Close();

        FlowLayoutPanel buttons = new()
        {
            FlowDirection = FlowDirection.RightToLeft,
            Dock = DockStyle.Bottom,
            Height = 44,
            Padding = new Padding(0, 6, 0, 0)
        };
        buttons.Controls.Add(saveButton);
        buttons.Controls.Add(cancelButton);

        Panel developerFooter = CreateDeveloperFooter();

        Panel bottomArea = new()
        {
            Dock = DockStyle.Bottom,
            Height = 112
        };
        bottomArea.Controls.Add(buttons);
        bottomArea.Controls.Add(developerFooter);

        Panel body = new()
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(28, 24, 28, 18)
        };
        body.Controls.Add(bottomArea);

        TableLayoutPanel content = new()
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            RowCount = 7,
            ColumnCount = 1
        };
        content.Controls.Add(title);
        content.Controls.Add(subtitle);
        content.Controls.Add(_enabledCheckBox);
        content.Controls.Add(fields);
        content.Controls.Add(checks);
        content.Controls.Add(exclusionsLabel);
        content.Controls.Add(_exclusionsTextBox);
        content.Controls.Add(exclusionsHint);
        body.Controls.Add(content);
        Controls.Add(body);

        AcceptButton = saveButton;
        CancelButton = cancelButton;
    }

    private Panel CreateDeveloperFooter()
    {
        Panel footer = new()
        {
            Dock = DockStyle.Top,
            Height = 62,
            Padding = new Padding(0, 12, 0, 0)
        };

        Label divider = new()
        {
            Dock = DockStyle.Top,
            Height = 1,
            BackColor = Color.FromArgb(52, 52, 58)
        };

        FlowLayoutPanel links = new()
        {
            Dock = DockStyle.Bottom,
            Height = 42,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };
        links.Controls.Add(new Label
        {
            Text = "Developed by Mehran Ahmadi  |  v1.02",
            AutoSize = true,
            ForeColor = Color.FromArgb(150, 150, 158),
            Margin = new Padding(0, 10, 14, 0)
        });
        links.Controls.Add(CreateLink("Website", "https://www.mehran-ahmadi.com"));
        links.Controls.Add(CreateLink("GitHub", "https://github.com/mehranmarxian"));

        footer.Controls.Add(divider);
        footer.Controls.Add(links);
        return footer;
    }

    private LinkLabel CreateLink(string text, string url)
    {
        LinkLabel link = new()
        {
            Text = text,
            AutoSize = true,
            LinkColor = Color.FromArgb(201, 255, 92),
            ActiveLinkColor = Color.White,
            VisitedLinkColor = Color.FromArgb(201, 255, 92),
            Margin = new Padding(0, 10, 14, 0)
        };
        link.LinkClicked += (_, _) =>
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch
            {
                MessageBox.Show(
                    $"Unable to open {url}",
                    "Window Drift",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        };
        return link;
    }

    private void LoadSettings(AppSettings settings)
    {
        _enabledCheckBox.Checked = settings.Enabled;
        _idleDelayInput.Value = Math.Clamp(settings.IdleDelaySeconds, 5, 86_400);
        _speedInput.Value = Math.Clamp(settings.MovementSpeed, 1, 40);
        _paddingInput.Value = Math.Clamp(settings.BouncePadding, 0, 200);
        _restoreCheckBox.Checked = settings.RestoreOriginalPositions;
        _startupCheckBox.Checked = settings.StartWithWindows;
        _modeComboBox.SelectedIndex = settings.ArtisticMode switch
        {
            ArtisticMode.Bounce => 1,
            ArtisticMode.RandomDrift => 2,
            _ => 0
        };
        _exclusionsTextBox.Text = string.Join(Environment.NewLine, settings.ExcludedProcesses);
    }

    private void SaveButton_Click(object? sender, EventArgs e)
    {
        AppSettings settings = new()
        {
            Enabled = _enabledCheckBox.Checked,
            IdleDelaySeconds = decimal.ToInt32(_idleDelayInput.Value),
            MovementSpeed = _speedInput.Value,
            BouncePadding = decimal.ToInt32(_paddingInput.Value),
            RestoreOriginalPositions = _restoreCheckBox.Checked,
            StartWithWindows = _startupCheckBox.Checked,
            ArtisticMode = _modeComboBox.SelectedIndex switch
            {
                1 => ArtisticMode.Bounce,
                2 => ArtisticMode.RandomDrift,
                _ => ArtisticMode.SlowDrift
            },
            ExcludedProcesses = _exclusionsTextBox.Lines
                .SelectMany(line => line.Split(',', StringSplitOptions.RemoveEmptyEntries))
                .Select(AppSettings.NormalizeProcessName)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .ToList()
        };
        settings.Normalize();
        SettingsSaved?.Invoke(this, settings);
    }

    private static void AddField(TableLayoutPanel panel, int row, string labelText, Control control)
    {
        Label label = new()
        {
            Text = labelText,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 9, 12, 9)
        };
        control.Anchor = AnchorStyles.Left;
        control.Margin = new Padding(0, 5, 0, 5);
        panel.Controls.Add(label, 0, row);
        panel.Controls.Add(control, 1, row);
    }

    private static void ConfigureNumber(
        NumericUpDown input,
        decimal minimum,
        decimal maximum,
        decimal increment)
    {
        input.Minimum = minimum;
        input.Maximum = maximum;
        input.Increment = increment;
        input.Width = 120;
        input.BackColor = Color.FromArgb(34, 34, 39);
        input.ForeColor = Color.FromArgb(235, 235, 238);
        input.BorderStyle = BorderStyle.FixedSingle;
    }

    private static void StyleCheckBox(CheckBox checkBox, string text)
    {
        checkBox.Text = text;
        checkBox.AutoSize = true;
        checkBox.FlatStyle = FlatStyle.Flat;
        checkBox.Margin = new Padding(0, 5, 0, 5);
    }

    private static Button CreateButton(string text, Color backColor, Color foreColor)
    {
        return new Button
        {
            Text = text,
            Width = 92,
            Height = 32,
            FlatStyle = FlatStyle.Flat,
            BackColor = backColor,
            ForeColor = foreColor,
            Margin = new Padding(8, 0, 0, 0),
            UseVisualStyleBackColor = false
        };
    }
}
