# Wellbeing

A quiet Windows tray app for people who spend long stretches at a desk. A small white illustration appears over your work, shows a movement, then fades away. Your keyboard focus stays where it was.

![Animated examples of a head, neck and torso reset, uncrossing legs, leveling wrists, relaxing elbows, raising a phone and centering a display](docs/images/corrections.gif)

**[Install for Windows x64](https://github.com/flrngel/wellbeing/releases/download/v1.1.2/Wellbeing-1.1.2-win-x64-setup.exe)** · [Portable ZIP](https://github.com/flrngel/wellbeing/releases/download/v1.1.2/Wellbeing-1.1.2-win-x64-portable.zip) · [Release notes and checksums](https://github.com/flrngel/wellbeing/releases/latest) · [User guide](docs/Guide.md)

## Get started

1. On Windows x64, run the **setup.exe** download, or unpack the **portable.zip** and open **Wellbeing.exe**. Both include the .NET runtime. The installer is per-user. This release is unsigned, so Windows may display an unknown-publisher warning.
2. Click **Test on desktop** for an immediate Blink reminder over your work. Choose from 36 reminders in six categories. Select a triangle to preview a movement inside settings. Use **Select** to enable or disable a whole category.
3. Close the window. Wellbeing stays in the tray. Click its icon to reopen settings or right-click to preview a desktop reminder, pause, resume, or exit.

![Wellbeing reminder timing and preview controls](docs/images/reminders.png)

## Choose a routine

**Rotation** gives each enabled movement a turn. The starter set includes 19 reminders and shows a single cue every 10 minutes of active use. Choose your own interval from 1 to 240 minutes.

**Individual timers** let you choose an interval for each reminder. Wellbeing remembers these values when you switch to Rotation. Existing 1.0 settings keep their previous schedule and selections on upgrade. To try all the starter choices, open **All reminders → Select → Restore starter selection** and choose **Rotation**.

![Individual timers for the six leg and foot reminders](docs/images/legs.png)

| Category | Count | Examples |
| --- | ---: | --- |
| Head & neck | 6 | Bring your head back, stop leaning on a hand, lift your phone |
| Back & shoulders | 6 | Settle against the backrest, ease a sideways lean, turn to face your work |
| Arms & hands | 7 | Bring elbows in, keep wrists level, loosen a mouse grip |
| Legs & feet | 6 | Uncross your legs, free a tucked foot, move your ankles |
| Desk setup | 6 | Center the screen, bring input devices closer, raise your notes |
| Eyes & breaks | 5 | Blink, look away, stand, take a short walk, drink water |

Preview any reminder, even when its timer is off. Scheduled reminders let clicks pass through and never require acknowledgment. The sidebar shows the countdown and the last scheduled reminder in this session. Idle and full-screen pauses hold the remaining time.

![Blink, sit tall, lower both feet, and stand](docs/images/motion.gif)

## Preferences

Choose the display duration, text captions, still illustrations, all-monitor mode and startup at sign-in. Preferences save locally in **%LOCALAPPDATA%\Wellbeing\settings.json**. The app has no accounts, analytics or network requests.

![Preferences for overlays, pauses, startup and Lock Exit](docs/images/preferences.png)

**Lock Exit** disables the tray's Exit command until the process ends. To unlock it, switch the setting off, end Wellbeing with Task Manager or sign out, then reopen it. Windows shutdown and Task Manager remain available.

See the [user guide](docs/Guide.md) for default intervals, troubleshooting, data storage, upgrades and removal.

## Design references

The movement prompts draw on [OSHA's illustrated workstation positions](https://www.osha.gov/etools/computer-workstations/positions), [HSE's desk setup checklist](https://www.hse.gov.uk/msd/dse/good-posture.htm) and the [American Optometric Association's guidance on blinking and distance viewing](https://www.aoa.org/healthy-eyes/eye-and-vision-conditions/computer-vision-syndrome). The timing controls reflect individual preferences. The defaults are product choices, with no claim that a schedule will prevent injury. A [systematic review of microbreaks](https://pubmed.ncbi.nlm.nih.gov/36044424/) found small average improvements in fatigue and vigor. [Windows user feedback about interruption](https://www.reddit.com/r/ShowYourApp/comments/1xxnzk2/i_made_a_small_break_reminder_for_windows_because/) also informed the brief reminders that disappear automatically.

## Development

Build with .NET 10 on Windows. The project uses WPF for the interface and custom vector animation, Windows Forms for the notification icon and native window styles for click-through overlays. The [developer guide](docs/Development.md) covers local builds, desktop tests, packaging and the manual GitHub release process.
