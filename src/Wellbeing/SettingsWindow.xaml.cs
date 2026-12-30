using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Wellbeing.Core;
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

    internal SettingsWindow(App app)
    {
        _app = app;
        _settings = app.Settings;
        InitializeComponent();
        Width = Math.Min(Width, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        AppVersion.Text = $"v{App.Version}";
        DrawPines();
        foreach (var cue in Cue.All) AddReminder(cue);
        BuildOptions();
        SelectPage(true);
        Closing += (_, _) => Keyboard.ClearFocus();
        PreviewKeyDown += (_, e) =>
        {
            if (Shade.IsVisible && e.Key == Key.Escape)
            {
                _app.Dismiss();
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

    private void AddReminder(Cue cue)
    {
        var rule = _settings.Reminders[cue.Kind];
        var row = Row(Schedule, 62, 0, 100, 95, 55);
        var name = Place(row, new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center }, 0);
        var icon = new Border
        {
            Width = 38, Height = 38, CornerRadius = new CornerRadius(11), Background = Paint(cue.Tint),
            Child = new Path
            {
                Data = Geometry.Parse(cue.Icon), Width = 24, Height = 24, HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center, Stroke = Paint(cue.Color), StrokeThickness = 1.8,
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round
            }
        };
        name.Children.Add(icon);
        var title = new TextBlock
        {
            Text = cue.Title, FontSize = 15, Margin = new Thickness(13, 0, 0, 0),
            FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, ToolTip = cue.Caption
        };
        name.Children.Add(title);
        Place(row, NumberBox(cue.Title + " interval", "min", 1, 240, () => rule.Minutes, value => rule.Minutes = value), 1);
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
        preview.Click += (_, _) => _app.Preview(cue);
        void ShowEnabled()
        {
            title.Foreground = rule.Enabled ? Ink : Muted;
            icon.Opacity = rule.Enabled ? 1 : .68;
        }
        ShowEnabled();
        Place(row, Toggle(cue.Title, rule.Enabled, value =>
        {
            rule.Enabled = value;
            ShowEnabled();
        }), 3);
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
        Setting("Pause in full screen", "Restart timers when you leave a full-screen app.", _settings.PauseInFullscreen, v => _settings.PauseInFullscreen = v);
        Setting("Pause when idle", "After 5 idle minutes, restart timers on your return.", _settings.OnlyWhenActive, v => _settings.OnlyWhenActive = v);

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

    private void Navigate(object sender, RoutedEventArgs e) => SelectPage(sender == RemindersButton);

    private void SelectPage(bool schedule)
    {
        foreach (var button in new[] { RemindersButton, PreferencesButton })
        {
            bool selected = (button == RemindersButton) == schedule;
            button.Background = selected ? Paint("#336F64") : Brushes.Transparent;
            button.Foreground = selected ? Brushes.White : Paint("#C1DED7");
        }
        Heading.Text = schedule ? "Reminders" : "Preferences";
        Description.Text = schedule ? "Choose a reminder and set how often it appears." : "Adjust how Wellbeing fits into your day.";
        Schedule.Visibility = schedule ? Visibility.Visible : Visibility.Collapsed;
        Options.Visibility = schedule ? Visibility.Collapsed : Visibility.Visible;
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

    internal void SetPreview(bool active)
    {
        Shade.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
        Schedule.IsEnabled = Options.IsEnabled = !active;
    }

    private void PauseClicked(object sender, RoutedEventArgs e)
    {
        if (_app.ManuallyPaused) _app.Resume();
        else _app.Pause(30);
    }

    private void Minimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void HideSettings(object sender, RoutedEventArgs e) => Close();
    private void StopPreview(object sender, MouseButtonEventArgs e) => _app.Dismiss();
}
