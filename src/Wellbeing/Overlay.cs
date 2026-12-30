using System.Windows;
using System.Windows.Media;
using Wellbeing.Core;
using Screen = System.Windows.Forms.Screen;

namespace Wellbeing;

internal sealed class Overlay : Window
{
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

        var player = new CuePlayer(cue, preferences);
        player.Completed += (_, _) => Close();
        Content = player;
        SourceInitialized += (_, _) => Desktop.PrepareOverlay(this, screen);
        // A cross-monitor move can trigger a DPI resize during initialization.
        Loaded += (_, _) => Desktop.Center(this, screen);
        Closed += (_, _) => player.Stop();
    }
}
