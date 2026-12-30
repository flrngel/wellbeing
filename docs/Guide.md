# Wellbeing for Windows

Wellbeing lives in the Windows notification area and shows short, silent reminders over your work. Use the prompts that fit your situation. You can ignore any cue, including a movement that feels uncomfortable.

## Getting started

1. Run the x64 setup program or extract the entire portable ZIP and open **Wellbeing.exe**. Both editions include the .NET runtime. Choose one edition per Windows account.
2. On **Reminders**, switch each reminder on or off. Select its number and type a new interval in minutes, or use the Up and Down keys. Press Enter or leave the field to save. Escape discards the current edit. Intervals range from 1 to 240 minutes.
3. Select the play triangle to preview a cue, even when its timer is off. While the settings preview is visible, click the dimmed window or press Escape to end it. Regular reminders let clicks and keyboard input pass through.
4. Close the window with **×** or Alt+F4. Look under the system tray's hidden icons if the green Wellbeing icon is missing. Click it or open Wellbeing again to return to settings.

## Choose your reminders

| Reminder | Default | Cue |
| --- | --- | --- |
| Blink | Every 10 min | Close your eyes gently. |
| Look away | Every 20 min | Focus on something far away. |
| Sit tall | Every 30 min | Straighten up and settle back into your chair. |
| Feet down | Every 35 min | Rest both feet on the floor or a footrest. |
| Relax shoulders | Every 45 min | Let your shoulders drop. |
| Relax hands | Off, 25 min | Uncurl your fingers. |
| Stand up | Every 60 min | Stand or change position. |
| Drink water | Off, 90 min | Take a sip of water. |

Intervals are customizable starting points. Wellbeing provides general reminders and cannot measure your posture, diagnose a condition or prevent injury.

## Timing and pauses

- The first reminder appears after its full interval. Changing an interval restarts that timer. Changing appearance leaves timers alone.
- Only one reminder appears at a time. When several are due, the oldest goes first. Scheduled cues stay at least one minute apart. Short intervals on several timers can lead to longer waits.
- Click **Pause for 30 min**, or right-click the tray icon to pause for 15 minutes, 30 minutes, one hour, or until local midnight. Select **Resume reminders** to start fresh. Manual pauses last for the current app session.
- With the default preferences, timers restart after five minutes of inactivity followed by input, or after leaving a full-screen app. A locked or sleeping computer also suspends reminders. When you return, the app starts fresh intervals and skips missed reminders.
- If you use a video player or game that occupies the whole monitor, try turning off **Pause in full screen**. Some exclusive full-screen programs may hide overlays.

## Appearance and startup

- **Display time** ranges from 3 to 15 seconds and starts at 6. **Show captions** adds a short prompt to each illustration. Turning it off leaves only the white drawing.
- **Reduce motion** switches to a still pose. Wellbeing controls this independently of the Windows animation setting.
- **Show on all displays** mirrors the same reminder. Otherwise it appears on the monitor containing the foreground window.
- **Start with Windows** is optional and opens directly in the tray. For the portable edition, place the extracted folder in a stable location before enabling startup. If you move it, switch startup on again at the new location.

## Exit and recovery

To quit, right-click the tray icon and select **Exit**. Turning on **Preferences → Lock Exit** requires confirmation and immediately disables that menu item for the rest of the session. The lock remains enabled across launches until you switch it off.

**To unlock**, turn off **Lock Exit**, then use Task Manager to end **Wellbeing.exe** or sign out of Windows. Open Wellbeing again. Exit is now available. Lock Exit never blocks Task Manager or Windows shutdown. It does not prevent pausing reminders.

## Local data

Wellbeing operates offline. It stores preferences in **%LOCALAPPDATA%\Wellbeing\settings.json**. It checks elapsed idle time and foreground window bounds locally. It does not record keys, read screen content, capture images or send analytics. The optional startup entry uses the current user's Windows Run key.

To reset, end Wellbeing, rename settings.json to settings.old and launch again. Malformed JSON is backed up alongside the original with a .corrupt suffix before the app uses defaults. A save error means the current change lasts only until the app closes.

## Updating or uninstalling

Close Wellbeing first. If it is locked, follow the unlock instructions above. Run a newer setup program over the existing installation, or replace the portable edition with a freshly extracted folder. To uninstall the installed edition, use **Settings → Apps → Installed apps → Wellbeing**. For the portable edition, turn off startup, exit the app and remove its folder. Your preferences remain in the local data folder until you remove them.
