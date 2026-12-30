# Wellbeing

A quiet Windows tray app for people who spend long stretches at a desk. A small white illustration appears over your work, shows a movement, then fades away. Your keyboard focus stays where it was.

![Animated examples of blinking, sitting taller, lowering both feet, and standing](docs/images/motion.gif)

[Download the latest release](https://github.com/flrngel/wellbeing/releases/latest) · [User guide](docs/Guide.md) · [Build and release](docs/Development.md)

## Get started

1. On Windows x64, run the **setup.exe** download, or unpack the **portable.zip** and open **Wellbeing.exe**. Both include the .NET runtime. The installer is per-user. This release is unsigned, so Windows may display an unknown-publisher warning.
2. Choose your reminders and type an interval in minutes. Select a triangle to preview the movement. Each timer can run every 1 to 240 minutes.
3. Close the window. Wellbeing stays in the tray. Click its icon to reopen settings or right-click to preview, pause, resume, or exit.

![Wellbeing reminder timing and preview controls](docs/images/reminders.png)

## Designed for desk work

- **Eyes** — Blink slowly or shift focus away from the screen.
- **Posture** — Sit tall, put both feet down, or relax your shoulders.
- **Movement** — Release your hands or stand up and change position.
- **Water** — Opt in to a reminder to take a sip.

Previews work even when the corresponding timer is off. Regular reminders are silent, ignore mouse input and never require acknowledgment. Timers wait at least a minute between cues. You can pause during full-screen work, after five idle minutes, or for a set time.

## Preferences

Choose the display duration, text captions, still illustrations, all-monitor mode and startup at sign-in. Preferences save locally in **%LOCALAPPDATA%\Wellbeing\settings.json**. The app has no accounts, analytics or network requests.

![Preferences for overlays, pauses, startup and Lock Exit](docs/images/preferences.png)

**Lock Exit** disables the tray's Exit command until the process ends. To unlock it, switch the setting off, end Wellbeing with Task Manager or sign out, then reopen it. Windows shutdown and Task Manager remain available.

See the [user guide](docs/Guide.md) for default intervals, troubleshooting, data storage, upgrades and removal.

## Design references

The movement prompts draw on [OSHA's illustrated workstation positions](https://www.osha.gov/etools/computer-workstations/positions) and the [American Optometric Association's guidance on blinking and distance viewing](https://www.aoa.org/healthy-eyes/eye-and-vision-conditions/computer-vision-syndrome). The timing controls reflect individual preferences. The defaults are product choices, with no claim that a schedule will prevent injury. A [systematic review of microbreaks](https://pubmed.ncbi.nlm.nih.gov/36044424/) found small average improvements in fatigue and vigor. [Windows user feedback about interruption](https://www.reddit.com/r/ShowYourApp/comments/1xxnzk2/i_made_a_small_break_reminder_for_windows_because/) also informed the short, dismiss-free presentation.

## Development

Build with .NET 10 on Windows. The project uses WPF for the interface and custom vector animation, Windows Forms for the notification icon and native window styles for click-through overlays. The [developer guide](docs/Development.md) covers local builds, desktop tests, packaging and the manual GitHub release process.
