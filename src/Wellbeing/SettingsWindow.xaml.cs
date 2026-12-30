using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Wellbeing.Core;
using Wellbeing.Art;
using Path = System.Windows.Shapes.Path;

namespace Wellbeing;

internal partial class SettingsWindow : Window
{
    private readonly App _app;
    private readonly Preferences _settings;
    private static readonly Brush Accent = Paint("#08745E");
    private static readonly Brush Ink = Paint("#182F2C");
    private static readonly Brush Muted = Paint("#5B716D");
    private TextBlock? _lockExplanation;
    private Button? _previewButton;
    internal bool IsPreviewing => PreviewHost.Content is CuePlayer;

    internal SettingsWindow(App app)
    {
        _app = app;
        _settings = app.Settings;
        InitializeComponent();
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        AppVersion.Text = $"v{App.Version}";
        DrawPines();
        BuildCategories();
        RotationControls.Children.Add(NumberBox("Rotation", "min", 1, 240, () => _settings.RotationMinutes, n => _settings.RotationMinutes = n));
        foreach (var cue in Cue.All) AddReminder(cue);
        UpdateTiming();
        SizeChanged += AdjustLayout;
        BuildOptions();
        SelectPage(RemindersButton);
        PreviewMouseDown += (_, e) =>
        {
            if (Keyboard.FocusedElement is TextBox { Tag: Border editor } &&
                e.OriginalSource is Visual target && target != editor && !editor.IsAncestorOf(target))
                Keyboard.ClearFocus();
        };
        Deactivated += (_, _) =>
        {
            if (Keyboard.FocusedElement is TextBox field && Window.GetWindow(field) == this)
                Keyboard.ClearFocus();
        };
        Closing += (_, _) =>
        {
            EndPreview(restoreFocus: false);
            Keyboard.ClearFocus();
        };
        PreviewKeyDown += (_, e) =>
        {
            if (IsPreviewing && e.Key is Key.Escape or Key.Enter or Key.Space)
            {
                EndPreview();
                e.Handled = true;
            }
        };
    }

    private void DrawPines()
    {
        var pine = Geometry.Parse("M0 0 L-3 11 -1.8 10 -5 18 -3 17 -7 26 -4 24 -9 33 -5 31 -11 42 -1 39 -1 47 1 47 1 39 11 42 5 31 9 33 4 24 7 26 3 17 5 18 1.8 10 3 11 Z");
        var random = new Random(24);
        foreach (var (side, count, color, offset) in new[] { (1, 24, "#245F54", 0), (-1, 25, "#225D52", 5), (1, 17, "#174F46", 30), (-1, 16, "#103E38", 33) })
        {
            for (var i = 0; i < count; i++)
            {
                var d = i * 3.25;
                var height = (1 - i / (double)count) * (25 + random.Next(32) + offset) + 5;
                var tree = new Path { Data = pine, Fill = Paint(color), RenderTransform = new ScaleTransform(height / 46, height / 46) };
                Canvas.SetLeft(tree, side == 1 ? d : 224 - d);
                Canvas.SetTop(tree, (side == 1 ? 126 : 132) + d * 0.49 + offset - height * 0.8);
                Trees.Children.Add(tree);
            }
        }
    }

    private static SolidColorBrush Paint(string hex)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        return brush;
    }

    private static T Place<T>(Grid grid, T element, int column) where T : UIElement
    {
        Grid.SetColumn(element, column);
        grid.Children.Add(element);
        return element;
    }

    private static Grid Row(Panel panel, int height, params int[] widths)
    {
        panel.Children.Add(new Border { Height = 1, Background = Paint("#E5EDEA") });
        var grid = new Grid { MinHeight = height };
        panel.Children.Add(grid);
        foreach (var width in widths)
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = width == 0 ? new GridLength(1, GridUnitType.Star) : new GridLength(width) });
        return grid;
    }

    private readonly Dictionary<Cue, ReminderRow> _rows = [];
    private readonly Dictionary<string, (Button Nav, TextBlock Count, Brush Color)> _groups = [];
    private string? _group;
    private sealed record ReminderRow(StackPanel Container, Grid Layout, Border Icon, Border Interval, CheckBox Switch, Action Refresh);
    private static readonly string[] Palette = ["#286F66", "#446993", "#705C92", "#986043", "#3E6879", "#356862"];

    private void BuildCategories()
    {
        for (var i = 0; i < Cue.Groups.Count; i++)
        {
            var group = Cue.Groups[i];
            var nav = new Button { Tag = group, Style = (Style)Resources["Nav"], HorizontalContentAlignment = HorizontalAlignment.Stretch };
            var line = new DockPanel();
            var count = new TextBlock { FontSize = 12, Foreground = Paint("#B0D6CB"), VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(count, Dock.Right);
            line.Children.Add(count);
            line.Children.Add(new TextBlock { Text = group, FontSize = 13, Margin = new Thickness(14, 0, 0, 0) });
            nav.Content = line;
            nav.Click += Navigate;
            AutomationProperties.SetName(nav, group);
            _groups.Add(group, (nav, count, Paint(Palette[i % Palette.Length])));
            Categories.Children.Add(nav);
        }
    }

    private static DrawingImage Thumbnail(Cue cue)
    {
        var drawing = new DrawingGroup();
        using (var dc = drawing.Open())
        {
            // Match the actual final pose and leave a consistent inset around every drawing.
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 240, 180));
            MotionArt.Draw(dc, cue.Kind, 1);
        }
        drawing.Freeze();
        return new DrawingImage(drawing);
    }

    private void AddReminder(Cue cue)
    {
        var rule = _settings.Reminders[cue.Kind];
        var container = new StackPanel();
        Schedule.Children.Add(container);
        var row = Row(container, 71, 0, 100, 85, 55);
        var name = Place(row, new DockPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 6, 4, 6) }, 0);
        var icon = new Border
        {
            Width = 54, Height = 44, CornerRadius = new CornerRadius(10), Margin = new Thickness(0, 0, 13, 0),
            Background = _groups[cue.Group].Color,
            Child = new Image { Source = Thumbnail(cue), Stretch = Stretch.Uniform }
        };
        name.Children.Add(icon);
        var labels = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var title = new TextBlock { Text = cue.Title, FontSize = 15, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
        labels.Children.Add(title);
        labels.Children.Add(new TextBlock
        {
            Text = cue.Caption, Foreground = Muted, Margin = new Thickness(0, 2, 6, 0), FontSize = 13,
            TextWrapping = TextWrapping.Wrap
        });
        name.Children.Add(labels);
        var interval = Place(row, NumberBox(cue.Title + " interval", "min", 1, 240, () => rule.Minutes, value => rule.Minutes = value), 1);
        var preview = Place(row, new Button
        {
            Width = 36, Height = 36, ToolTip = $"Preview · {cue.Caption}", Style = (Style)Resources["Action"],
            Content = new Path
            {
                Data = Geometry.Parse("M2,2 Q2,0 4,1 L14,7 Q16,8.3 14,9.6 L4,15.6 Q2,16.6 2,14.6 Z"),
                Stroke = Paint("#316C5E"), StrokeThickness = 1.65, Fill = Paint("#E1F2EB"),
                StrokeLineJoin = PenLineJoin.Round, Width = 16, Height = 17
            }
        }, 2);
        AutomationProperties.SetName(preview, "Preview " + cue.Title);
        preview.Click += (_, _) => StartPreview(cue, preview);
        void ShowEnabled()
        {
            title.Foreground = rule.Enabled ? Ink : Muted;
            icon.Opacity = rule.Enabled ? 1 : .68;
        }
        ShowEnabled();
        var toggle = Place(row, Toggle(cue.Title, rule.Enabled, value =>
        {
            rule.Enabled = value;
            ShowEnabled();
            UpdateCounts();
        }), 3);
        _rows.Add(cue, new ReminderRow(container, row, icon, interval, toggle, ShowEnabled));
    }

    private Border NumberBox(string name, string unit, int min, int max, Func<int> read, Action<int> write)
    {
        var normal = Paint("#D4E1DC");
        var host = new Border
        {
            Width = 84, Height = 34, BorderBrush = normal, Background = Brushes.White,
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(7),
            Cursor = Cursors.IBeam, ToolTip = $"{min}–{max} {unit} · Type or use the arrow keys"
        };
        var field = new TextBox
        {
            Tag = host,
            Width = 35, Padding = new Thickness(0), TextAlignment = TextAlignment.Right,
            Foreground = Ink, Background = Brushes.Transparent, BorderThickness = new Thickness(0),
            Text = read().ToString(), FontSize = 14, MaxLength = 3, VerticalContentAlignment = VerticalAlignment.Center
        };
        AutomationProperties.SetName(field, name + " in " + (unit == "min" ? "minutes" : "seconds"));
        var content = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        content.Children.Add(field);
        content.Children.Add(new TextBlock
        {
            Text = unit, FontSize = 13, Foreground = Muted, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(5,0,0,1)
        });
        host.Child = content;
        void Commit()
        {
            var value = int.TryParse(field.Text, out var number) ? Math.Clamp(number, min, max) : read();
            field.Text = value.ToString();
            if (value == read()) return;
            write(value);
            Save();
        }
        host.PreviewMouseLeftButtonDown += (_, e) =>
        {
            if (field.IsKeyboardFocused && field.IsMouseOver) return;
            field.Focus();
            field.SelectAll();
            e.Handled = true;
        };
        field.GotKeyboardFocus += (_, _) => { host.BorderBrush = Accent; field.SelectAll(); };
        field.LostKeyboardFocus += (_, _) => { host.BorderBrush = normal; Commit(); };
        field.PreviewTextInput += (_, e) => e.Handled = e.Text.Any(c => !char.IsAsciiDigit(c));
        field.PreviewKeyDown += (_, e) =>
        {
            if (e.Key is Key.Up or Key.Down)
            {
                int value = int.TryParse(field.Text, out var typed) ? typed : read();
                field.Text = Math.Clamp(value + (e.Key == Key.Up ? 1 : -1), min, max).ToString();
                Commit();
                field.SelectAll();
            }
            else if (e.Key is Key.Enter or Key.Escape)
            {
                if (e.Key == Key.Escape) field.Text = read().ToString();
                Keyboard.ClearFocus();
            }
            else return;
            e.Handled = true;
        };
        return host;
    }

    private CheckBox Toggle(string title, bool value, Action<bool> changed)
    {
        var control = new CheckBox { IsChecked = value, Style = (Style)Resources["Switch"] };
        AutomationProperties.SetName(control, title);
        control.Click += (_, _) =>
        {
            changed(control.IsChecked == true);
            Save();
        };
        return control;
    }

    private void BuildOptions()
    {
        TextBlock Option(string title, string detail, UIElement control, int width = 55)
        {
            var row = Row(Options, 66, 0, width);
            var labels = Place(row, new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 7, 12, 7) }, 0);
            labels.Children.Add(new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, FontSize = 14 });
            var description = new TextBlock { Text = detail, Foreground = Muted, FontSize = 13, Margin = new Thickness(0, 3, 0, 0), TextWrapping = TextWrapping.Wrap };
            labels.Children.Add(description);
            Place(row, control, 1);
            return description;
        }
        void Setting(string title, string detail, bool value, Action<bool> changed) =>
            Option(title, detail, Toggle(title, value, changed));

        Option("Display time", "How long each reminder stays on screen.",
            NumberBox("Display time", "sec", 3, 15, () => _settings.DurationSeconds, v => _settings.DurationSeconds = v), 90);
        Setting("Show captions", "Add a short prompt below each illustration.", _settings.ShowCaptions, v => _settings.ShowCaptions = v);
        Setting("Reduce motion", "Show a still illustration instead of an animation.",
            _settings.ReducedMotion, v => _settings.ReducedMotion = v);
        Setting("Show on all displays", "When off, use the display with the active window.", _settings.AllDisplays, v => _settings.AllDisplays = v);
        Setting("Pause in full screen", "Resume the countdown when you leave full screen.", _settings.PauseInFullscreen, v => _settings.PauseInFullscreen = v);
        Setting("Pause when idle", "After 5 idle minutes, hold the countdown until you return.", _settings.OnlyWhenActive, v => _settings.OnlyWhenActive = v);

        var startup = new CheckBox { Style = (Style)Resources["Switch"] };
        AutomationProperties.SetName(startup, "Start with Windows");
        var startupText = Option("Start with Windows", "Launch quietly in the tray when you sign in.", startup);
        try { startup.IsChecked = Desktop.AutoStart; }
        catch (Exception ex) when (App.IsFileError(ex))
        {
            startupText.Text = "Windows blocked access to startup settings.";
            startup.IsEnabled = false;
        }
        startup.Click += (_, _) =>
        {
            try { Desktop.AutoStart = startup.IsChecked == true; MarkSaved(true); }
            catch (Exception ex) when (App.IsFileError(ex))
            {
                startup.IsChecked = startup.IsChecked != true;
                MessageBox.Show(this, ex.Message, "Could not change startup", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        };

        var exitLock = new CheckBox { IsChecked = _settings.ExitLocked, Style = (Style)Resources["Switch"] };
        AutomationProperties.SetName(exitLock, "Lock Exit");
        _lockExplanation = Option("Lock Exit", "", exitLock);
        ExplainLock();
        exitLock.Click += (_, _) =>
        {
            if (exitLock.IsChecked == true && !_app.ExitLocked &&
                MessageBox.Show(this, "Exit will be disabled immediately, even if you switch this off again.\n\n" +
                    "To unlock, switch Lock Exit off, end Wellbeing in Task Manager or sign out, then reopen the app.",
                    "Lock Exit in the tray menu?", MessageBoxButton.YesNo, MessageBoxImage.Question,
                    MessageBoxResult.No) != MessageBoxResult.Yes)
            {
                exitLock.IsChecked = false;
                return;
            }
            _settings.ExitLocked = exitLock.IsChecked == true;
            Save();
            ExplainLock();
        };
    }

    private void ExplainLock() => _lockExplanation!.Text = !_app.ExitLocked
        ? "Disable Exit in the tray menu for the rest of this session."
        : _settings.ExitLocked ? "Locked. Switch off and restart Wellbeing to unlock."
        : "Still locked. End Wellbeing in Task Manager and reopen it to unlock.";

    private void Navigate(object sender, RoutedEventArgs e) => SelectPage((Button)sender);

    private void SelectPage(Button active)
    {
        _group = active.Tag as string;
        foreach (var button in _groups.Values.Select(pair => pair.Nav).Append(RemindersButton).Append(PreferencesButton))
        {
            button.Background = button == active ? Paint("#336F64") : Brushes.Transparent;
            button.Foreground = button == active ? Brushes.White : Paint("#C1DED7");
        }
        var schedule = active != PreferencesButton;
        Heading.Text = schedule ? _group ?? "All reminders" : "Preferences";
        Schedule.Visibility = Timing.Visibility = Selection.Visibility = schedule ? Visibility.Visible : Visibility.Collapsed;
        Options.Visibility = schedule ? Visibility.Collapsed : Visibility.Visible;
        if (schedule)
        {
            foreach (var (cue, row) in _rows)
                row.Container.Visibility = _group is null || cue.Group == _group ? Visibility.Visible : Visibility.Collapsed;
            UpdateCounts();
        }
        else Description.Text = "Adjust how Wellbeing fits into your day.";
        ListScroll.ScrollToHome();
    }

    private void UpdateCounts()
    {
        foreach (var (group, controls) in _groups)
        {
            var cues = Cue.All.Where(c => c.Group == group).ToArray();
            controls.Count.Text = $"{cues.Count(c => _settings.Reminders[c.Kind].Enabled)} / {cues.Length}";
        }
        var selected = _settings.Reminders.Values.Count(r => r.Enabled);
        Description.Text = $"{selected} of {Cue.All.Count} reminders enabled";
    }

    private void ShowSelection(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = Selection, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        void Item(string text, bool? value)
        {
            var item = new MenuItem { Header = text };
            item.Click += (_, _) => ApplySelection(value);
            menu.Items.Add(item);
        }
        var scope = _group is null ? "all reminders" : "this category";
        Item($"Enable {scope}", true);
        Item($"Disable {scope}", false);
        Item("Restore starter selection" + (_group is null ? "" : " in this category"), null);
        menu.IsOpen = true;
    }

    internal void ApplySelection(bool? enabled)
    {
        foreach (var (cue, row) in _rows)
        {
            if (_group is not null && _group != cue.Group) continue;
            var rule = _settings.Reminders[cue.Kind];
            rule.Enabled = enabled ?? cue.InStarterSet;
            row.Switch.IsChecked = rule.Enabled;
            row.Refresh();
        }
        UpdateCounts();
        Save();
    }

    private void TimingChanged(object sender, RoutedEventArgs e)
    {
        bool rotate = sender == RotateButton;
        if (_settings.RotateReminders == rotate) return;
        _settings.RotateReminders = rotate;
        UpdateTiming();
        Save();
    }

    private bool _compact;

    private void AdjustLayout(object sender, SizeChangedEventArgs e)
    {
        bool shortWindow = e.NewSize.Height < 640;
        Landscape.Visibility = shortWindow ? Visibility.Collapsed : Visibility.Visible;
        CompactBackground.Visibility = shortWindow ? Visibility.Visible : Visibility.Collapsed;
        Navigation.Margin = new Thickness(0, 0, 0, shortWindow ? 115 : 141);
        bool dense = e.NewSize.Height < 530;
        Brand.Margin = dense ? new Thickness(22, 8, 0, 5) : new Thickness(22, 22, 0, 18);
        foreach (var button in _groups.Values.Select(pair => pair.Nav).Append(RemindersButton).Append(PreferencesButton))
            button.Height = dense ? 29 : 37;

        bool compact = e.NewSize.Width < 790;
        if (compact == _compact) return;
        _compact = compact;
        NavigationColumn.Width = new GridLength(compact ? 216 : 234);
        MainContent.Margin = compact ? new Thickness(14, 35, 26, 16) : new Thickness(32, 35, 32, 16);
        RotationLead.Text = compact ? "Every" : "One reminder every";
        UpdateTiming();
    }

    private void UpdateTiming()
    {
        bool rotate = _settings.RotateReminders;
        foreach (var button in new[] { RotateButton, TimersButton })
        {
            var isActive = (button == RotateButton) == rotate;
            button.Foreground = isActive ? Accent : Muted;
            button.Background = isActive ? Brushes.White : Brushes.Transparent;
            button.FontWeight = isActive ? FontWeights.SemiBold : FontWeights.Normal;
            AutomationProperties.SetItemStatus(button, isActive ? "Selected" : "");
        }
        Every.Visibility = rotate ? Visibility.Collapsed : Visibility.Visible;
        RotationControls.Visibility = rotate ? Visibility.Visible : Visibility.Collapsed;
        var columns = ListHeader.ColumnDefinitions;
        columns[1].Width = new GridLength(rotate ? 0 : _compact ? 90 : 100);
        columns[2].Width = new GridLength(_compact ? 58 : 85);
        columns[3].Width = new GridLength(_compact ? 46 : 55);
        foreach (var row in _rows.Values)
        {
            for (var index = 1; index < columns.Count; index++)
                row.Layout.ColumnDefinitions[index].Width = columns[index].Width;
            row.Icon.Visibility = _compact && !rotate ? Visibility.Collapsed : Visibility.Visible;
            row.Interval.Visibility = Every.Visibility;
        }
    }

    private void Save() => MarkSaved(_app.Save());
    private void MarkSaved(bool saved)
    {
        Saved.Text = saved ? "Changes saved" : "Changes apply to this session only";
        Saved.Foreground = saved ? Accent : Paint("#9D391D");
    }

    internal void SetStatus(string text, bool running)
    {
        var canPause = _app.ManuallyPaused || _settings.Reminders.Values.Any(rule => rule.Enabled);
        if (Status.Text == text && PauseButton.IsEnabled == canPause && PauseButton.Tag is bool wasPaused && wasPaused == _app.ManuallyPaused) return;
        Status.Text = text;
        StatusLight.Fill = Paint(running ? "#88EFBA" : "#FFD597");
        PauseButton.Tag = _app.ManuallyPaused;
        PauseButton.IsEnabled = canPause;
        PauseLabel.Text = _app.ManuallyPaused ? "Resume reminders" : "Pause for 30 min";
        AutomationProperties.SetName(PauseButton, PauseLabel.Text);
        PauseIcon.Data = Geometry.Parse(_app.ManuallyPaused ? "M0 0 L10 6 0 12 Z" : "M0 0 H3 V11 H0Z M7 0 H10 V11 H7Z");
    }

    private void StartPreview(Cue cue, Button button)
    {
        _app.Dismiss();
        _previewButton = button;
        var player = new CuePlayer(cue, _settings);
        player.Completed += (_, _) => EndPreview();
        PreviewHost.Content = player;
        Shade.Visibility = Visibility.Visible;
        SettingsSurface.IsEnabled = false;
        Shade.Focus();
    }

    internal void EndPreview(bool restoreFocus = true)
    {
        if (PreviewHost.Content is not CuePlayer player) return;
        player.Stop();
        PreviewHost.Content = null;
        Shade.Visibility = Visibility.Collapsed;
        SettingsSurface.IsEnabled = true;
        if (restoreFocus && IsActive) _previewButton?.Focus();
        _previewButton = null;
    }

    private void TestDesktopClicked(object sender, RoutedEventArgs e) => _app.Preview(Cue.Get(ReminderKind.Blink));

    private void PauseClicked(object sender, RoutedEventArgs e)
    {
        if (_app.ManuallyPaused) _app.Resume();
        else _app.Pause(30);
    }

    private void Minimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void HideSettings(object sender, RoutedEventArgs e) => Close();
    private void StopPreview(object sender, MouseButtonEventArgs e) => EndPreview();
}
