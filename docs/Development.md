# Building and releasing Wellbeing

## Local development

Use a Windows x64 desktop, PowerShell 7, Git and the .NET 10 SDK with Windows Desktop support. The .NET 10 SDK may also be unpacked into **.tools/dotnet**. The release script checks that location before PATH. For the commands below, put the SDK on PATH in the current shell. Restore uses NuGet.org for the runtime packs. The app has no third-party NuGet dependencies.

```powershell
dotnet build Wellbeing.slnx -c Release --disable-build-servers
dotnet run --no-build -c Release --project src/Wellbeing
```

Pass `-- --background` to start quietly in the tray. Launching a second foreground copy signals the running process to open settings. A named local mutex identifies the current desktop session. Keep the mutex name synchronized with the installer.

## Code map

| Location | Responsibility |
| --- | --- |
| src/Wellbeing.Core | Reminder catalog, typed preferences, JSON persistence, rotation, individual timers and suspend/resume rules |
| src/Wellbeing/App.xaml.cs | Single instance, tray menu, session events, one-second polling in settings and two-second polling in the tray and overlay lifetime |
| src/Wellbeing/Desktop.cs | Windows idle time, monitor and full-screen checks, window styles and startup registration |
| src/Wellbeing/SettingsWindow.* | Reminder controls, input validation and preference changes |
| src/Wellbeing/Art | Transparent 240 × 180 WPF vector drawings with normalized progress from 0 to 1 |
| src/Wellbeing/Overlay.cs | Per-monitor presentation and click-through overlay lifetime |
| src/Wellbeing/CuePlayer.cs | Shared animation, caption, fade timing and still mode for previews and desktop reminders |
| scripts/Build-Icon.ps1 | Rebuilds the checked-in multi-resolution icon from vector geometry |
| installer/Wellbeing.iss | Current-user installation, upgrade manifest, Start menu entry and startup cleanup |

When adding a reminder, add a stable enum member, an entry in **Cue.cs** with a group, caption, individual interval and starter flag, then a drawing in **MotionArt**. The list thumbnail uses the final pose. Preserve existing serialized enum names. Make the ending pose understandable as a still. Update the guide and tests together.

### Scheduling and migration

The shared rotation queue interleaves enabled cues across the six groups. Each delivery removes one cue from the current round. Selection changes mix newly enabled cues with the remaining unplayed ones, excluding any disabled cues. An empty queue starts the next round. Automatic idle and full-screen pauses shift pending deadlines by the length of the pause. Manual pauses, screen locks and sleep preserve order but reset deadlines on resume. Individual mode schedules the oldest pending deadline first and uses enum order to break ties. A preview can defer delivery without consuming a timer.

A saved file without a rotateReminders property is treated as a 1.0 schedule. Load the six original defaults, overlay the stored choices and keep additions off. A missing file starts a fresh rotation. There is no background migration service.

## Verification

```powershell
dotnet run -c Release --project tests/Wellbeing.Tests --disable-build-servers
dotnet run -c Release --project tests/Wellbeing.DesktopTests --disable-build-servers -- --background
```

Both test runners return a nonzero exit code on failure. The first uses a controlled clock and temporary files. The second requires an interactive Windows desktop and briefly shows settings, an animated reminder and a still reminder. It uses a separate mutex and temporary preferences. Keep the foreground app steady during the focus check. Add `--timed` after `--background` to run the one-minute delivery check with the actual tray timer. This checks the overlay position against monitor bounds, the rendered pixel alpha and the last reminder on reopening settings. Use `--screenshots` to regenerate the settings images and save compact window renders in **artifacts/layout**.

### Manual checks before publishing

- Set one interval to 1 minute. Test a real scheduled reminder while typing or clicking in a different window. Confirm it disappears and leaves input alone.
- Check preview, pause, resume, closing to the tray and relaunching with an existing instance. Confirm there is only one process.
- Verify reduced motion, hidden captions and the Lock Exit recovery path. Test lock/unlock and sleep/resume where practical.
- With multiple monitors, try different scale factors, an active window on a secondary monitor and mirrored reminders. On a one-monitor machine record this limitation.
- Extract the ZIP into a fresh directory. Run the executable without a system-wide .NET prerequisite. Check the sign-in command and Start menu shortcut after setup. Confirm uninstall removes owned startup and shortcut entries while preserving preferences.

## Build packages

Bump **VersionPrefix** in **Directory.Build.props** for each new release. Add matching release notes under **docs/releases** and update both download links in **README.md**. Run the script from a clean checkout.

```powershell
pwsh -NoProfile -File scripts/Release.ps1
```

This runs both test suites, publishes a self-contained win-x64 app, adds the user guide and .NET notices, builds a ZIP and a per-user setup program, and computes SHA-256 checksums. The ZIP and setup program compress the download. The executable keeps its bundled assemblies uncompressed to reduce private memory use in the tray. Output goes to **artifacts/release/&lt;version&gt;**. Rebuilding a version replaces its local files. Keep the original published files for verification.

The installer builder downloads the [Inno Setup 6.7.4 release](https://github.com/jrsoftware/issrc/releases/tag/is-6_7_4), checks its pinned SHA-256 and uses a temporary portable compiler. For offline packaging, cache **innosetup-6.7.4.exe** under **.tools/installer** and restore the .NET publish packs in advance. The script produces unsigned builds. If signing is introduced, sign the app before packaging and the installer before checksumming.

## Publish manually

Use GitHub CLI with repository write access. No GitHub Actions workflow is required. Check the origin and branch, review the staged assets and confirm the version is new before creating the tag. The following example publishes to the configured origin.

```powershell
$version = ([xml](Get-Content -Raw Directory.Build.props)).Project.PropertyGroup.VersionPrefix
$tag = "v$version"
$folder = "artifacts/release/$version"
git status --short
git remote -v
Get-Content "$folder/SHA256SUMS.txt"
git tag -a $tag -m "Wellbeing $version"
git push origin HEAD
git push origin $tag
gh release create $tag "$folder/*-setup.exe" "$folder/*-portable.zip" "$folder/SHA256SUMS.txt" --verify-tag --title "Wellbeing $version" --notes-file "docs/releases/$tag.md"
gh release view $tag --json url,tagName,assets
```

Verify the remote tag commit and compare each uploaded asset digest with the local file. If the remote does not expose digests, download the release to a separate folder and compare hashes. For a public repository, download both assets without signing in. Verify the checksums against the local build, upgrade an existing installation and compare its files to the portable ZIP. Never replace an already distributed build in place.
