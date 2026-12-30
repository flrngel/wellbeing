using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Wellbeing.Art;
using Wellbeing.Core;
using Screen = System.Windows.Forms.Screen;

namespace Wellbeing;

internal sealed class Overlay : Window
{
    private readonly DispatcherTimer _timer = new(DispatcherPriority.Render);
    private readonly Stopwatch _elapsed = new();
    private readonly Figure _figure;
    private readonly bool _still;
    private readonly double _duration;
    private readonly StackPanel _content;

    public Overlay(Cue cue, Screen screen, Preferences preferences)
    {
        Title = "Wellbeing · " + cue.Title;
        ShowActivated = ShowInTaskbar = Focusable = IsHitTestVisible = false;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = Topmost = true;
        Background = Brushes.Transparent;
        Width = 500;
        Height = 320;
        _duration = preferences.DurationSeconds;
        _still = preferences.ReducedMotion;

        _content = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            Opacity = _still ? 1 : 0,
            Effect = Shadow(25, 0.55)
        };
        _figure = new Figure(cue.Kind) { Width = 240, Height = 180, Effect = Shadow(5, 0.94) };
        _content.Children.Add(_figure);
        if (preferences.ShowCaptions)
        {
            _content.Children.Add(new Border
            {
                HorizontalAlignment = HorizontalAlignment.Center, CornerRadius = new CornerRadius(20),
                Background = new SolidColorBrush(Color.FromArgb(204, 18, 38, 36)),
                Padding = new Thickness(17, 7, 17, 9),
                Child = new TextBlock
                {
                    Text = cue.Caption, TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap, MaxWidth = 412, FontSize = 18,
                    FontWeight = FontWeights.SemiBold, Foreground = Brushes.White, FontFamily = new FontFamily("Segoe UI")
                }
            });
        }
        Content = _content;
        SourceInitialized += (_, _) => Desktop.PrepareOverlay(this, screen);
        Loaded += (_, _) =>
        {
            // A cross-monitor move can trigger a DPI resize during initialization.
            Desktop.Center(this, screen);
            _elapsed.Start();
            _timer.Start();
        };
        Closed += (_, _) => { _timer.Stop(); _timer.Tick -= OnFrame; };
        _timer.Interval = TimeSpan.FromSeconds(_still ? _duration : 1.0 / 48);
        _timer.Tick += OnFrame;
        if (_still) _figure.SetProgress(1);
    }

    private static DropShadowEffect Shadow(double blur, double opacity) =>
        new() { BlurRadius = blur, ShadowDepth = 1, Opacity = opacity, Color = Colors.Black };

    private void OnFrame(object? sender, EventArgs e)
    {
        var t = _elapsed.Elapsed.TotalSeconds;
        if (_still || t >= _duration) { Close(); return; }
        double alpha = Math.Clamp(Math.Min(t / 0.25, (_duration - t) / 0.4), 0, 1);
        _content.Opacity = alpha * alpha * (3 - 2 * alpha);
        _figure.SetProgress(Math.Clamp((t - 0.12) / Math.Min(_duration - 0.55, 5), 0, 1));
    }

    private sealed class Figure(ReminderKind kind) : FrameworkElement
    {
        private double _progress;
        public void SetProgress(double value)
        {
            if (_progress == value) return;
            _progress = value;
            InvalidateVisual();
        }
        protected override void OnRender(DrawingContext dc) => MotionArt.Draw(dc, kind, _progress);
    }
}
