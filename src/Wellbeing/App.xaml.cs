using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using Wellbeing.Core;
using Forms = System.Windows.Forms;
using Icon = System.Drawing.Icon;

namespace Wellbeing;

public partial class App : Application
{
    private readonly string _mutexName;
    private readonly PreferenceStore _store;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };
    private readonly List<Overlay> _overlays = [];
    private Mutex? _instance;
    private EventWaitHandle? _show;
    private RegisteredWaitHandle? _listener;
    private SettingsWindow? _window;
    internal Forms.NotifyIcon? Tray { get; private set; }
    private Forms.ContextMenuStrip? _menu;
    private Icon? _icon;
    private Scheduler _scheduler = null!;
    private DateTimeOffset? _pauseUntil;
    private bool _locked;
    private bool _sleeping;
    private bool _previewing;
    private string _status = "";
    private string _lastReminder = "No reminders yet";

    internal Preferences Settings { get; private set; } = null!;
    internal bool ExitLocked { get; private set; }
    internal bool ManuallyPaused => _pauseUntil.HasValue;
    internal static string Version => typeof(App).Assembly.GetName().Version!.ToString(3);

    public App() : this(new PreferenceStore(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Wellbeing", "settings.json")),
        @"Local\Wellbeing.Desktop.1") { }

    internal App(PreferenceStore store, string mutexName)
    {
        _store = store;
        _mutexName = mutexName;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var background = e.Args.Contains("--background", StringComparer.OrdinalIgnoreCase);
        _show = new EventWaitHandle(false, EventResetMode.AutoReset, _mutexName + ".Open");
        _instance = new Mutex(false, _mutexName, out var primary);
        if (!primary)
        {
            if (!background) _show.Set();
            Shutdown();
            return;
        }

        try { Settings = _store.Load(); }
        catch (Exception ex) when (IsFileError(ex))
        {
            MessageBox.Show("Could not open your settings. Check access to the Wellbeing folder and try again.\n\n" +
                ex.Message, "Wellbeing", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        ExitLocked = Settings.ExitLocked;
        _scheduler = new(Settings, DateTimeOffset.Now);
        _listener = ThreadPool.RegisterWaitForSingleObject(_show,
            (_, _) => Dispatcher.InvokeAsync(OpenSettings), null, Timeout.Infinite, false);
        CreateTray();
        SystemEvents.SessionSwitch += SessionChanged;
        SystemEvents.PowerModeChanged += PowerChanged;
        _timer.Tick += (_, _) => Poll();
        _timer.Start();
        Poll();
        if (!background) OpenSettings();
    }

    private void CreateTray()
    {
        using var stream = GetResourceStream(new Uri("/Wellbeing;component/Assets/Wellbeing.ico", UriKind.Relative)).Stream;
        _icon = new Icon(stream, Forms.SystemInformation.SmallIconSize);
        _menu = new Forms.ContextMenuStrip { ShowImageMargin = false };
        _menu.Items.Add("Open Wellbeing", null, (_, _) => OpenSettings());
        var preview = new Forms.ToolStripMenuItem("Preview reminder");
        foreach (var group in Cue.All.GroupBy(cue => cue.Group))
        {
            var section = new Forms.ToolStripMenuItem(group.Key.Replace("&", "&&"));
            foreach (var cue in group) section.DropDownItems.Add(cue.Title, null, (_, _) => Preview(cue));
            preview.DropDownItems.Add(section);
        }
        _menu.Items.Add(preview);
        _menu.Items.Add(new Forms.ToolStripSeparator());
        var pause = new Forms.ToolStripMenuItem("Pause reminders");
        pause.DropDownItems.Add("15 minutes", null, (_, _) => Pause(15));
        pause.DropDownItems.Add("30 minutes", null, (_, _) => Pause(30));
        pause.DropDownItems.Add("1 hour", null, (_, _) => Pause(60));
        pause.DropDownItems.Add("Until tomorrow", null, (_, _) => Pause(0));
        _menu.Items.Add(pause);
        var resume = _menu.Items.Add("Resume reminders", null, (_, _) => Resume());
        _menu.Items.Add(new Forms.ToolStripSeparator());
        var exit = _menu.Items.Add("Exit", null, (_, _) => { if (!ExitLocked) Shutdown(); });
        _menu.Opening += (_, _) =>
        {
            pause.Visible = !ManuallyPaused;
            resume.Visible = ManuallyPaused;
            exit.Enabled = !ExitLocked;
            exit.Text = ExitLocked ? "Exit (locked)" : "Exit";
        };
        Tray = new Forms.NotifyIcon { Icon = _icon, Text = "Wellbeing", ContextMenuStrip = _menu, Visible = true };
        Tray.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) OpenSettings(); };
    }

    private void OpenSettings()
    {
        if (Dispatcher.HasShutdownStarted) return;
        if (_window is null)
        {
            _window = new SettingsWindow(this);
            _timer.Interval = TimeSpan.FromSeconds(1);
            _window.Closed += (_, _) =>
            {
                _window = null;
                _timer.Interval = TimeSpan.FromSeconds(2);
            };
            _window.Show();
        }
        _window.WindowState = WindowState.Normal;
        _window.Activate();
        UpdateStatus();
    }

    internal static bool IsFileError(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or System.Security.SecurityException;

    internal bool Save()
    {
        bool saved = true;
        try { _store.Save(Settings); }
        catch (Exception ex) when (IsFileError(ex))
        {
            saved = false;
            MessageBox.Show("Your changes apply for this session only. Wellbeing couldn't save settings.\n\n" +
                ex.Message, "Wellbeing", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        ExitLocked |= Settings.ExitLocked;
        _scheduler.Reconfigure(Settings, DateTimeOffset.Now);
        Poll();
        return saved;
    }

    private void SessionChanged(object sender, SessionSwitchEventArgs e) => Dispatcher.InvokeAsync(() =>
    {
        switch (e.Reason)
        {
            case SessionSwitchReason.SessionLock or SessionSwitchReason.RemoteDisconnect or SessionSwitchReason.ConsoleDisconnect:
                _locked = true;
                break;
            case SessionSwitchReason.SessionUnlock or SessionSwitchReason.RemoteConnect or SessionSwitchReason.ConsoleConnect:
                _locked = false;
                break;
        }
        Poll();
    });

    private void PowerChanged(object sender, PowerModeChangedEventArgs e) => Dispatcher.InvokeAsync(() =>
    {
        if (e.Mode == PowerModes.Suspend) _sleeping = true;
        if (e.Mode == PowerModes.Resume)
        {
            _sleeping = false;
            _scheduler.Reset(DateTimeOffset.Now);
        }
        Poll();
    });

    internal void Pause(int minutes)
    {
        _pauseUntil = minutes == 0 ? DateTimeOffset.Now.Date.AddDays(1) : DateTimeOffset.Now.AddMinutes(minutes);
        Dismiss();
        Poll();
    }

    internal void Resume()
    {
        _pauseUntil = null;
        Poll();
    }

    private void Poll()
    {
        var now = DateTimeOffset.Now;
        if (_pauseUntil <= now) _pauseUntil = null;
        _status = (_locked || _sleeping) ? "Away"
            : _pauseUntil is { } end ? $"Paused until {end:t}"
            : Settings.OnlyWhenActive && Desktop.Idle ? "Paused while idle"
            : Settings.PauseInFullscreen && Desktop.FullScreen ? "Full-screen app"
            : "";
        if (_locked || _sleeping || (_status != "" && !_previewing && _overlays.Count != 0)) Dismiss();
        bool available = _overlays.Count == 0 && _window?.IsPreviewing != true;
        bool suspended = _locked || _sleeping || ManuallyPaused;
        if (_scheduler.Tick(now, suspended, displayAvailable: available,
            pauseCountdown: !suspended && _status != "") is { } kind)
            ShowCue(Cue.Get(kind), false);
        UpdateStatus();
    }

    private void UpdateStatus()
    {
        var next = _scheduler.NextDue;
        var info = _status != "" ? _status
            : next is null ? "All reminders off"
            : $"Next in {Math.Max(1, Math.Ceiling((next.Value - DateTimeOffset.Now).TotalMinutes))} min";
        if (Tray is not null && Tray.Text != "Wellbeing · " + info) Tray.Text = "Wellbeing · " + info;
        if (_window is null) return;
        if (next is { } due && _status == "")
        {
            int seconds = Math.Max(0, (int)Math.Ceiling((due - DateTimeOffset.Now).TotalSeconds));
            info = seconds == 0 ? "Reminder due" : $"Next in {seconds / 60}:{seconds % 60:00}";
        }
        _window.SetStatus(info, next.HasValue);
        _window.LastReminder.Text = _lastReminder;
        _window.LastReminder.ToolTip = _lastReminder;
    }

    internal void Preview(Cue cue) => ShowCue(cue, true);

    private void ShowCue(Cue cue, bool preview)
    {
        Dismiss();
        _previewing = preview;
        var screens = Settings.AllDisplays ? Forms.Screen.AllScreens : [Desktop.CurrentScreen];
        foreach (var screen in screens)
        {
            var overlay = new Overlay(cue, screen, Settings);
            if (!preview && _overlays.Count == 0)
            {
                overlay.ContentRendered += (_, _) =>
                {
                    if (!overlay.IsVisible) return;
                    _lastReminder = $"Last {DateTimeOffset.Now:HH:mm} · {cue.Title}";
                    UpdateStatus();
                };
            }
            _overlays.Add(overlay);
            overlay.Closed += (_, _) =>
            {
                _overlays.Remove(overlay);
                if (_overlays.Count == 0) _previewing = false;
            };
            overlay.Show();
        }
    }

    internal void Dismiss()
    {
        _window?.EndPreview();
        foreach (var overlay in _overlays.ToArray()) overlay.Close();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _timer.Stop();
        if (Tray is not null)
        {
            SystemEvents.SessionSwitch -= SessionChanged;
            SystemEvents.PowerModeChanged -= PowerChanged;
            Tray.Visible = false;
            Tray.Dispose();
        }
        _menu?.Dispose();
        _icon?.Dispose();
        _listener?.Unregister(null);
        _show?.Dispose();
        _instance?.Dispose();
        base.OnExit(e);
    }
}
