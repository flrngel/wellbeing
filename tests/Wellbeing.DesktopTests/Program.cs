using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Wellbeing.Art;
using Wellbeing.Core;
using Forms = System.Windows.Forms;

namespace Wellbeing.DesktopTests;

internal static class Program
{
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
        Console.WriteLine($"PASS  {message}");
    }

    [STAThread]
    private static int Main(string[] args)
    {
        var dir = Directory.CreateTempSubdirectory("Wellbeing-");
        var store = new PreferenceStore(Path.Combine(dir.FullName, "settings.json"));
        try
        {
            CheckArt();
            var app = new App(store, @"Local\Wellbeing.Tests." + Guid.NewGuid().ToString("N"));
            app.InitializeComponent();
            app.Dispatcher.InvokeAsync(async () =>
            {
                try
                {
                    await CheckDesktop(app, store, args.Contains("--screenshots"), args.Contains("--timed"));
                    app.Shutdown(0);
                }
                catch (Exception exception)
                {
                    Console.Error.WriteLine(exception);
                    app.Shutdown(1);
                }
            }, DispatcherPriority.ApplicationIdle);
            return app.Run();
        }
        finally { dir.Delete(true); }
    }

    private static async Task CheckDesktop(App app, PreferenceStore store, bool capture, bool timed)
    {
        Check(app.Tray?.Visible == true, "Tray icon appears");
        var menu = app.Tray!.ContextMenuStrip!;
        var previews = (Forms.ToolStripMenuItem)menu.Items[1];
        var sections = previews.DropDownItems.OfType<Forms.ToolStripMenuItem>().ToArray();
        var entries = sections.SelectMany(s => s.DropDownItems.OfType<Forms.ToolStripMenuItem>()).ToArray();
        Check(sections.Length == 6 && entries.Select(x => x.Text).SequenceEqual(Cue.All.Select(c => c.Title)),
            "All 36 previews are available in six tray categories");
        if (capture)
        {
            app.Settings.OnlyWhenActive = false;
            app.Settings.PauseInFullscreen = false;
            app.Save();
        }
        menu.Items[0].PerformClick();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var window = app.Windows.OfType<SettingsWindow>().Single();
        Check(window.IsVisible && window.Schedule.Children.Count == Cue.All.Count, "Settings show all 36 rows");
        if (capture) SaveScreenshot(window, "reminders");
        Check(window.LastReminder.Text == "No reminders yet", "A new tray session has no scheduled deliveries");
        window.TestDesktop.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Task.Delay(420);
        var testOverlay = app.Windows.OfType<Overlay>().Single();
        Check(testOverlay.IsVisible && testOverlay.Title == "Wellbeing · Blink" && !window.IsPreviewing &&
            ((CuePlayer)testOverlay.Content).Opacity > 0.9, "Test on desktop opens a visible Blink overlay");
        Check(window.LastReminder.Text == "No reminders yet", "A desktop test does not count as a scheduled reminder");
        app.Dismiss();
        await CheckEditingAndPreview(app, window, store);
        await CheckCompactLayout(window, capture);
        var groups = window.Categories.Children.OfType<Button>().ToArray();
        Check(groups.Length == 6, "Settings list all six categories");
        foreach (var group in groups)
        {
            group.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            window.UpdateLayout();
            var category = (string)group.Tag;
            int expected = Cue.All.Count(c => c.Group == category);
            Check(window.Schedule.Children.OfType<StackPanel>().Count(r => r.IsVisible) == expected &&
                window.Heading.Text == category, $"Filter {category} lists {expected} cues");
        }
        groups[3].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        window.TimersButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        window.UpdateLayout();
        Check(!store.Load().RotateReminders && window.Every.IsVisible && !window.RotationControls.IsVisible,
            "Individual timers expose local intervals and persist");
        if (capture) SaveScreenshot(window, "legs");
        var beforeSelection = store.Load();
        window.ApplySelection(true);
        var selected = store.Load();
        Check(Cue.All.All(c => selected.Reminders[c.Kind].Enabled ==
            (c.Group == groups[3].Tag.ToString() || beforeSelection.Reminders[c.Kind].Enabled)),
            "Bulk enable respects category and preserves other selections");
        window.ApplySelection(false);
        Check(Cue.All.Where(c => c.Group == groups[3].Tag.ToString()).All(c => !store.Load().Reminders[c.Kind].Enabled), "Disable category");
        window.ApplySelection(null);
        Check(Cue.All.All(c => app.Settings.Reminders[c.Kind].Enabled == c.InStarterSet), "Restore starter selection");
        window.RemindersButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        window.RotateButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        window.UpdateLayout();
        Check(store.Load().RotateReminders && !window.Every.IsVisible && window.RotationControls.IsVisible,
            "Rotation restores the shared interval without losing the individual timers");
        window.PreferencesButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        window.UpdateLayout();
        Check(window.Options.IsVisible && !window.Schedule.IsVisible, "Preferences navigation works");
        if (capture)
        {
            window.Close();
            app.Settings.OnlyWhenActive = app.Settings.PauseInFullscreen = true;
            app.Save();
            menu.Items[0].PerformClick();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            window = app.Windows.OfType<SettingsWindow>().Single();
            window.PreferencesButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            window.UpdateLayout();
            SaveScreenshot(window, "preferences");
        }
        app.Pause(15);
        Check(app.ManuallyPaused && app.Tray.Text.Contains("Paused until"), "Pause is reflected in the tray");
        app.Resume();
        Check(!app.ManuallyPaused, "Manual pause can be ended");
        window.Close();
        Check(app.Windows.Count == 0 && app.Tray.Visible, "Closing settings leaves the tray running");
        if (timed) await CheckScheduledDelivery(app);

        foreach (var (entry, cue) in entries.Zip(Cue.All))
        {
            entry.PerformClick();
            if (app.Windows.OfType<Overlay>().Single().Title != "Wellbeing · " + cue.Title)
                throw new InvalidOperationException("Incorrect preview for " + cue.Title);
        }
        app.Dismiss();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(app.Windows.Count == 0, "Every tray item opens the matching cue and replaces its predecessor");

        app.Settings.DurationSeconds = 3;
        var foreground = GetForegroundWindow();
        entries.Single(x => x.Text == Cue.Get(ReminderKind.Blink).Title).PerformClick();
        await Task.Delay(350);
        var first = app.Windows.OfType<Overlay>().Single();
        var hwnd = new WindowInteropHelper(first).Handle;
        const int required = 0x08000000 | 0x80 | 0x20 | 0x80000; // no activate, tool, transparent, layered
        var flags = GetWindowLong(hwnd, -20);
        Check((flags & required) == required && first.Topmost && !first.ShowActivated && !first.IsHitTestVisible,
            "Overlay is layered, topmost, non-activating, and click-through");
        Check(foreground == GetForegroundWindow(), "Foreground window is unchanged");
        var before = Raster((Visual)first.Content, 500, 320);
        await Task.Delay(950);
        Check(!before.SequenceEqual(Raster((Visual)first.Content, 500, 320)), "Live overlay animates");
        await Task.Delay(2200);
        Check(app.Windows.Count == 0, "Overlay closes on its own deadline");
        app.Settings.ReducedMotion = true;
        app.Settings.ShowCaptions = false;
        app.Settings.AllDisplays = true;
        app.Preview(Cue.Get(ReminderKind.Feet));
        await Task.Delay(120);
        Check(app.Windows.Count == Forms.Screen.AllScreens.Length, "One overlay per connected display");
        var panel = (StackPanel)app.Windows.OfType<Overlay>().First().Content;
        var still = Raster(panel, 240, 180);
        await Task.Delay(310);
        Check(panel.Children.Count == 1 && still.SequenceEqual(Raster(panel, 240, 180)), "Still, caption-free cue");
        app.Dismiss();
        app.Settings.ExitLocked = true;
        Check(app.Save() && app.ExitLocked && store.Load().ExitLocked, "Exit lock persists");
        app.Settings.ExitLocked = false;
        Check(app.Save() && app.ExitLocked && !store.Load().ExitLocked, "Unlock applies to the next session only");
        menu.Items[menu.Items.Count - 1].PerformClick();
        await Task.Delay(80);
        Check(app.Tray.Visible && !app.Dispatcher.HasShutdownStarted, "Locked Exit cannot shut down the tray");
    }

    private static async Task CheckScheduledDelivery(App app)
    {
        app.Settings.OnlyWhenActive = false;
        app.Settings.PauseInFullscreen = false;
        app.Settings.DurationSeconds = 3;
        app.Settings.RotationMinutes = 1;
        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        Check(app.Save() && app.Tray!.Text.Contains("Next in 1 min"), "One-minute tray timer starts");
        while (app.Windows.Count == 0 && elapsed.Elapsed < TimeSpan.FromSeconds(68))
            await Task.Delay(100);
        var reminder = app.Windows.OfType<Overlay>().SingleOrDefault();
        Check(elapsed.Elapsed.TotalSeconds >= 60 && reminder?.Title == "Wellbeing · " + Cue.Get(ReminderKind.Blink).Title,
            $"First scheduled reminder appears after a full interval ({elapsed.Elapsed.TotalSeconds:F1} s)");
        await Task.Delay(500);
        var player = (CuePlayer)reminder!.Content;
        Check(reminder.IsVisible && player.Opacity > 0.9 &&
            Raster(player, 500, 320).Where((_, i) => i % 4 == 3).Count(a => a > 128) > 1000,
            "Scheduled overlay renders non-transparent pixels");
        var origin = reminder.PointToScreen(new Point(0, 0));
        var corner = reminder.PointToScreen(new Point(reminder.ActualWidth, reminder.ActualHeight));
        Check(Forms.Screen.AllScreens.Any(screen => {
            var area = screen.WorkingArea;
            return Math.Abs(origin.X + corner.X - area.Left - area.Right) < 4 &&
                Math.Abs(origin.Y + corner.Y - area.Top - area.Bottom) < 4;
        }), "Scheduled overlay is centered in a real screen work area");
        await Task.Delay(3600);
        Check(app.Windows.Count == 0 && app.Tray!.Visible, "Scheduled reminder closes and keeps the tray running");
        app.Tray!.ContextMenuStrip!.Items[0].PerformClick();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var reopened = app.Windows.OfType<SettingsWindow>().Single();
        Check(reopened.LastReminder.Text.Contains("Blink") && reopened.LastReminder.Text.Contains(':'),
            "Reopened settings show the last scheduled cue and its time");
        reopened.Close();
    }

    private static async Task CheckEditingAndPreview(App app, SettingsWindow window, PreferenceStore store)
    {
        var interval = (Border)window.RotationControls.Children[1];
        var field = (TextBox)((StackPanel)interval.Child).Children[0];
        var original = app.Settings.RotationMinutes;
        field.Focus();
        field.Text = "23";
        window.Heading.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
            { RoutedEvent = Mouse.PreviewMouseDownEvent });
        Check(store.Load().RotationMinutes == 23, "Clicking blank space commits an interval edit");
        field.Focus();
        field.Text = original.ToString();
        Keyboard.ClearFocus();
        var container = (StackPanel)window.Schedule.Children[0];
        var row = (Grid)container.Children[1];
        var play = row.Children.OfType<Button>().Single();
        play.Focus();
        play.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(window.Shade.IsVisible && !app.Windows.OfType<Overlay>().Any(),
            "The settings preview stays inside the settings window");
        Check(window.Shade.IsKeyboardFocusWithin, "The preview has a keyboard dismissal target");
        app.Dismiss();
        Check(!window.Shade.IsVisible && play.IsKeyboardFocused, "Dismissal returns focus to the preview button");
        Check(store.Load().RotationMinutes == original, "Editing restores the original interval");
    }

    private static async Task CheckCompactLayout(SettingsWindow window, bool capture)
    {
        double originalWidth = window.Width, originalHeight = window.Height;
        window.Width = 640;
        window.Height = 440;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        if (capture) SaveScreenshot(window, "compact", "artifacts/layout");
        Check(window.Navigation.ScrollableHeight == 0, "All categories and preferences fit on a short display");
        Check(window.TestDesktop.IsVisible && window.Saved.ActualWidth >= 155, "Desktop test and saving status fit a compact window");
        var interval = (Border)window.RotationControls.Children[1];
        var edge = interval.TranslatePoint(new Point(interval.ActualWidth, 0), window);
        Check(edge.X < window.ActualWidth && window.RotationControls.TranslatePoint(new Point(), window).X >
            window.TimersButton.TranslatePoint(new Point(window.TimersButton.ActualWidth, 0), window).X,
            "Rotation label and field fit on a narrow display");
        window.TimersButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        if (capture) SaveScreenshot(window, "compact-timers", "artifacts/layout");
        var row = (Grid)((StackPanel)window.Schedule.Children[0]).Children[1];
        Check(row.ColumnDefinitions[0].ActualWidth >= 185, "Reminder titles remain readable with individual timers");
        window.RotateButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        window.Width = originalWidth;
        window.Height = originalHeight;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
    }

    private static void CheckArt()
    {
        Check(Cue.All.Select(x => x.Kind).Order().SequenceEqual(Enum.GetValues<ReminderKind>()), "Every reminder has one cue");
        foreach (var cue in Cue.All)
        {
            byte[]? first = null;
            for (var i = 0; i <= 120; ++i)
            {
                var v = new DrawingVisual();
                using (var dc = v.RenderOpen()) MotionArt.Draw(dc, cue.Kind, i / 120d);
                if (v.ContentBounds.IsEmpty || !new Rect(0, 0, 240, 180).Contains(v.ContentBounds))
                    throw new InvalidOperationException($"Clipped {cue.Title}, frame {i}");
                if (i % 30 != 0) continue;
                var pixels = Raster(v, 240, 180);
                int ink = Enumerable.Range(0, 240 * 180).Count(n => pixels[n * 4 + 3] > 110);
                if (ink is < 350 or > 13500 || pixels[3] != 0)
                    throw new InvalidOperationException($"Unexpected alpha coverage, {cue.Title}");
                if (i == 0) first = pixels;
                if (i == 60) Check(!first!.SequenceEqual(pixels), cue.Title + " changes pose");
            }
        }
    }

    private static byte[] Raster(Visual visual, int width, int height)
    {
        var bmp = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(visual);
        var pixels = new byte[width * height * 4];
        bmp.CopyPixels(pixels, width * 4, 0);
        return pixels;
    }

    private static void SaveScreenshot(Window window, string name, string folder = "docs/images")
    {
        Directory.CreateDirectory(folder);
        var content = (FrameworkElement)window.Content;
        var bmp = new RenderTargetBitmap((int)content.ActualWidth, (int)content.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(content);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bmp));
        using var stream = File.Create(Path.Combine(folder, $"{name}.png"));
        encoder.Save(stream);
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(nint hwnd, int index);
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
}
