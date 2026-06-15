using WindowDrift.Models;
using WindowDrift.UI;

namespace WindowDrift.Services;

public sealed class TrayApplicationContext : ApplicationContext
{
    private readonly SettingsStore _settingsStore = new();
    private readonly NotifyIcon _notifyIcon;
    private readonly WindowMovementEngine _movementEngine;
    private readonly Icon _applicationIcon;
    private AppSettings _settings;
    private SettingsForm? _settingsForm;

    public TrayApplicationContext()
    {
        _settings = _settingsStore.Load();
        _movementEngine = new WindowMovementEngine(_settings);
        _movementEngine.DriftingChanged += OnDriftingChanged;
        _applicationIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath)
            ?? SystemIcons.Application;

        ContextMenuStrip menu = new();
        menu.Items.Add("Settings", null, (_, _) => ShowSettings());
        menu.Items.Add("Stop movement now", null, (_, _) => _movementEngine.StopNow());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());

        _notifyIcon = new NotifyIcon
        {
            Icon = _applicationIcon,
            Text = "Window Drift - waiting for idle",
            ContextMenuStrip = menu,
            Visible = true
        };
        _notifyIcon.DoubleClick += (_, _) => ShowSettings();
    }

    protected override void ExitThreadCore()
    {
        _movementEngine.Dispose();
        _settingsForm?.Close();
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        if (!ReferenceEquals(_applicationIcon, SystemIcons.Application))
        {
            _applicationIcon.Dispose();
        }
        base.ExitThreadCore();
    }

    private void ShowSettings()
    {
        if (_settingsForm is { IsDisposed: false })
        {
            _settingsForm.Show();
            _settingsForm.Activate();
            return;
        }

        _settingsForm = new SettingsForm(_settings, _applicationIcon);
        _settingsForm.SettingsSaved += OnSettingsSaved;
        _settingsForm.Show();
    }

    private void OnSettingsSaved(object? sender, AppSettings settings)
    {
        AppSettings previous = _settings;
        settings.Normalize();

        if (settings.StartWithWindows != previous.StartWithWindows &&
            !StartupManager.TrySetEnabled(settings.StartWithWindows, out string? startupError))
        {
            settings.StartWithWindows = previous.StartWithWindows;
            MessageBox.Show(
                $"The startup setting could not be changed.\n\n{startupError}",
                "Window Drift",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        if (!_settingsStore.TrySave(settings, out string? saveError))
        {
            MessageBox.Show(
                $"Settings could not be saved.\n\n{saveError}",
                "Window Drift",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        _settings = settings.Clone();
        _movementEngine.ApplySettings(_settings);
        _notifyIcon.Text = _settings.Enabled
            ? "Window Drift - waiting for idle"
            : "Window Drift - disabled";
    }

    private void OnDriftingChanged(object? sender, bool isDrifting)
    {
        _notifyIcon.Text = isDrifting
            ? "Window Drift - drifting"
            : (_settings.Enabled ? "Window Drift - waiting for idle" : "Window Drift - disabled");
    }
}
