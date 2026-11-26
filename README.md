# KeyQuest

[Deutsche Version](README.de.md)

KeyQuest is a native Windows app for learning Windows keyboard shortcuts. Shortcuts
are ordered by a weighted usefulness score, which produces the tiers **S, A, B and
C**. Four learning modes, XP/levels, streaks, daily goals, badges, a heatmap and
spaced repetition make sure you don't practise a shortcut just once.

**Fully offline:** no accounts, no telemetry, no external services. All data lives
under `%LOCALAPPDATA%\KeyQuest`.

---

## Download

Ready-made Windows builds are under **Releases** (right-hand sidebar).

**Recommended: installer.** Download `KeyQuest-<version>-win-x64-setup.exe` and run
it. It installs the complete app to `C:\Program Files\KeyQuest`, adds a Start menu
entry and offers an optional desktop shortcut. Administrator rights are required.
Your progress, statistics and settings stay under `%LOCALAPPDATA%\KeyQuest` and are
preserved when you update or uninstall.

**Portable build.** Download `KeyQuest-<version>-win-x64.zip` and extract it
**completely** – the exe needs its companion files next to it, in particular
`resources.pri` and the Windows App SDK DLLs. Run `KeyQuest.exe`. No installation,
no administrator rights and no separate .NET runtime are needed; the runtime is
included in the package.

`KeyQuest-win-x64.exe` is also provided as a single file. On its own it will not
start reliably because `resources.pri` and the Windows App SDK DLLs are missing;
please use the installer or the ZIP instead.

The builds are not signed, so SmartScreen will warn you on first launch:
**More info → Run anyway**. The MIT license file is included in every package.

The UI starts in German; switch it to English under *Settings → Language*
(including shortcut descriptions and key names).

Requirements: Windows 10 (1809+) or Windows 11, x64. For ARM64, build it yourself
(see [Build and run](#build-and-run)).

> The builds are produced automatically by GitHub Actions on Windows. A complete
> UI test run on a Windows machine is still outstanding; reports about startup
> problems are welcome.

---

## Features

- **129 shortcuts** in SQLite, seven categories, filter by tier/category/search.
- **German and English**: the complete UI, all categories and all 129 shortcut
  descriptions are bilingual. Switch under *Settings → Language* without restarting.
- **Weighted score** instead of a fixed list:
  `0.4·importance + 0.3·frequency + 0.2·time saved + 0.1·(6−difficulty)`
  → S ≥ 4.50, A ≥ 3.80, B ≥ 3.00, otherwise C. Tier S is the default.
- **Keycaps**: "Ctrl + Shift + Esc" rendered as individual keycaps; modifier order
  and letter case are normalized.
- **Flashcards**: shortcut → reveal the answer → Got it / Didn't get it.
- **Quiz**: 4 options, 10 questions per round, randomly chosen from the selected tier.
- **Drill**: real keyboard input, live display of the keys you press, 60-second
  timer, time bonus.
- **Spaced repetition**: SM-2-light, due shortcuts first; wrong answers go into a
  repeat queue.
- **Gamification**: XP per tier (S 20, A 15, B 10, C 5), levels with progress bar,
  daily streak, daily goal, daily challenge, weekly leaderboard, six badges, a
  12-week heatmap, accuracy and reaction time.
- **UX**: Mica (Windows 11) with Acrylic fallback, dark/light/system, Fluent Design,
  keyboard navigation, help via `?`/`F1`, German and English UI, key names follow
  the UI language (can be overridden).
- **Onboarding** for Office / Developer / Power User with a personalized start list.
- **Settings** including JSON export/import and resetting your progress.
- **Feedback**: subtle in-memory sounds and confetti on level-ups/badges, can be
  disabled globally.

The full list of shortcuts with category, score and tier is in
[`docs/shortcuts.md`](docs/shortcuts.md).

---

## Architecture

```
KeyQuest.sln
├─ src/
│  ├─ KeyQuest.Core/                 net8.0, no UI dependencies
│  │  ├─ Models/                     ShortcutItem, Progress, Badges, Settings, stats
│  │  ├─ Logic/                      KeyChord parser, Scoring, SM-2, XP/level, SessionPlanner
│  │  ├─ Data/                       Database, SeedData.g.cs, Repositories
│  │  └─ Services/                   Settings, Gamification, Export/Import
│  └─ KeyQuest/                      WinUI 3 (Windows App SDK, .NET 8)
│     ├─ Views/                      Dashboard, Library, Learn, Cards, Quiz, Drill,
│     │                              Statistics, Settings, Onboarding
│     ├─ ViewModels/                 MVVM with CommunityToolkit.Mvvm
│     ├─ Controls/                   KeycapStrip, HeatmapControl, ConfettiOverlay
│     ├─ Converters/                 Visibility, tier colors, badge opacity, feedback
│     └─ Services/                   Composition root, sounds, file picker, navigation
├─ tests/KeyQuest.Core.Tests/        xUnit for parser, score, SM-2, seed, sessions
├─ tools/seed/                       shortcuts.json + generator/validator
├─ tools/installer/                  Inno Setup script for setup.exe
└─ docs/shortcuts.md                 generated shortcut list
```

MVVM separation:

- **Views** contain only layout and unavoidable UI events (keyboard focus, file
  dialogs, confirmation dialogs).
- **ViewModels** hold state and commands and talk only to core services/repositories.
- **Core** contains all business logic and is testable without WinUI.
- **SQLite** is the only persistence layer; there is no networking layer.

### Why a core library?

The parser, score, SM-2, XP curve, badge rules and seed validation can be tested
without Windows UI. The WinUI layer stays thin and the `x:Bind` surface stays small.

---

## Data model

File: `%LOCALAPPDATA%\KeyQuest\keyquest.db` (SQLite, WAL mode).

| Table | Contents |
| --- | --- |
| `Shortcuts` | Id, keys, category, description, tier, importance, frequency, time saving, difficulty, Windows version, tags |
| `Progress` | ShortcutId, SM-2 fields (repetitions, ease factor, interval days, due UTC), counters, average reaction time, mastered |
| `ReviewLog` | every answer with mode, correct/incorrect, reaction time, local day and hour |
| `Sessions` | completed rounds with mode, start/end, count, hits and XP |
| `DailyStats` | XP, answers, hits, drills and reaction-time sums per local day |
| `UnlockedBadges` | unlocked badges with timestamp |
| `Settings` | key/value for theme, sounds, confetti, daily goal, default tier, UI language (`de`/`en`), key names, onboarding, persona |

On first launch the seed is imported in a transaction and a due progress row is
created for every shortcut. If the file is corrupted, it is backed up with a
timestamp as `.bak-…` and a fresh database is created. Progress survives a restart
because every change is written immediately.

### Export / import

The JSON export contains progress, sessions, daily stats, badges and settings.
Import replaces the current state completely; a confirmation dialog is shown first.
Shortcut IDs are mapped by key (not by database ID), so an import also works after
rebuilding the database.

---

## Prioritization

```
Score = 0.4·importance + 0.3·frequency + 0.2·time saving + 0.1·(6−difficulty)
```

All factors are between 1 and 5. The score is rounded to two decimals so the
thresholds apply exactly.

| Tier | Score | Meaning |
| --- | --- | --- |
| S | ≥ 4.50 | Learn first |
| A | ≥ 3.80 | Very useful |
| B | ≥ 3.00 | Worth knowing later |
| C | < 3.00 | Niche knowledge |

Current distribution: **S 17, A 33, B 50, C 29** (129 shortcuts).

The factors live in `tools/seed/shortcuts.json`. After changing them:

```bash
python3 tools/seed/generate.py
```

The script checks duplicates (normalized, i.e. independent of modifier order),
factor bounds, categories and the expected spec tiers. It generates
`src/KeyQuest.Core/Data/SeedData.g.cs` and `docs/shortcuts.md`. The C# file is
generated on purpose and should not be edited by hand.

---

## Learning and gamification logic

- **SM-2-light**: correct → ease +0.1 (max. 2.8), intervals 1 → 3 → `interval·ease`;
  incorrect → ease −0.2 (min. 1.3), repetitions back to 0, due again after one day.
  `Mastered` after four correct answers in a row.
- **Repeat queue**: in a review, incorrectly answered cards are appended to the end
  of the session once.
- **Drill time bonus**: `clamp(round((4000 − ms) / 400), 0, 10)` extra XP.
- **Levels**: level 1 at 0 XP, level 2 at 100 XP, then +50 XP per level
  (250, 450, 700, 1000 …).
- **Streak**: consecutive local days with at least one answer; a day without
  activity so far leaves today's streak intact until the day ends.
- **Daily goal**: 50 XP by default, adjustable from 10 to 500.
- **Daily challenge**: five S/A shortcuts derived deterministically from the date so
  they stay stable after a restart; +25 XP from four hits onwards.
- **Weekly leaderboard**: your own best sessions since Monday (offline, no accounts
  – deliberately no invented global ranking).
- **Badges**: First 10, S-tier mastered, 7 days in a row, perfect round,
  100 drills, night owl (22:00–05:00).
- **Heatmap**: 84 days, intensity based on daily XP.

---

## Controls

| Key | Action |
| --- | --- |
| `F1` or `?` | Open help |
| `Tab` / arrow keys | Move through navigation and buttons |
| `Space` | Activate the focused button; reveal a flashcard |
| `1` / `2` | Flashcard: didn't get it / got it |
| `1` – `4` | Quiz: choose an answer option |
| Real keyboard | Drill: press the displayed shortcut |

**Drill safety:** Windows intercepts many shortcuts itself. `Win+L` locks the PC,
`Alt+F4` closes the app, `Ctrl+Shift+Esc` opens Task Manager. Such system shortcuts
are skipped in Drill (with a note in the UI) and only practised in Quiz and
flashcards. Win-key combinations are generally disabled in Drill. The number of
skipped shortcuts is shown on the Drill page.

---

## Prerequisites

- Windows 10 (1809+) or Windows 11, x64 or ARM64.
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).
- Visual Studio 2022 (17.8+) with the **"WinUI application development"** workload
  (or equivalent Windows App SDK build tools) for the XAML compiler.
- Python 3.9+ for regenerating the seed.

The app is **unpackaged** (`WindowsPackageType=None`) and needs no MSIX, installation
or administrator rights. The Windows App SDK runtime is included
(`WindowsAppSDKSelfContained`).

---

## Build and run

In the project folder (PowerShell or Git Bash):

```powershell
dotnet restore
dotnet build src/KeyQuest/KeyQuest.csproj -c Release -p:Platform=x64
```

Run directly:

```powershell
dotnet run --project src/KeyQuest/KeyQuest.csproj -c Debug -p:Platform=x64 -r win-x64
```

Create a distributable folder (self-contained, including the .NET runtime). Use
MSBuild from Visual Studio rather than `dotnet publish`: only there are the Appx/MRT
tasks that Windows App SDK 1.6 needs to produce `resources.pri`.

```powershell
msbuild src/KeyQuest/KeyQuest.csproj /restore /t:Publish `
  /p:Configuration=Release /p:Platform=x64 /p:RuntimeIdentifier=win-x64 `
  /p:SelfContained=true /p:WindowsAppSDKSelfContained=true `
  "/p:PublishDir=$PWD/publish/"

# For an unpackaged app the generated PRI must be named resources.pri:
Copy-Item src\KeyQuest\bin\x64\Release\net8.0-windows10.0.19041.0\win-x64\KeyQuest.pri `
  publish\resources.pri -Force
```

Then run `publish\KeyQuest.exe`. For ARM64 use `-p:Platform=ARM64 -r win-arm64`.
These are exactly the steps performed by
[`.github/workflows/windows-build.yml`](.github/workflows/windows-build.yml); on a
`v*` tag the ZIP, portable exe and installer are attached to a release
automatically.

### Building the installer locally

With Inno Setup 6 installed:

```powershell
iscc "/dMyAppVersion=1.0.0" "/dMySourceDir=$PWD\publish" tools\installer\KeyQuest.iss
```

The result is `KeyQuest-1.0.0-win-x64-setup.exe` in the project folder.

### Tests and seed validation

```powershell
dotnet test tests/KeyQuest.Core.Tests/KeyQuest.Core.Tests.csproj
python3 tools/seed/generate.py
```

The tests cover modifier order/letter case, German and English keycap names,
special keys, the Drill safety filter, score thresholds, the XP table, the level
curve, SM-2, seed uniqueness, spec tiers, daily-challenge determinism, quiz options
and badge rules.

> The WinUI 3 XAML compiler only runs on Windows. On Linux/macOS you can test the
> core logic, but not build the app itself.

---

## Data, privacy and reset

- Database: `%LOCALAPPDATA%\KeyQuest\keyquest.db`
- Error log (only after crashes): `%LOCALAPPDATA%\KeyQuest\error.log`
- No network access, no telemetry, no accounts, no external assets.
- "Reset progress" deletes learning progress, sessions, statistics and badges;
  settings are kept. Alternatively delete the `%LOCALAPPDATA%\KeyQuest` folder.
- Export a JSON backup before importing.

---

## Deliberate limits

- **No global keyboard hook.** Drill only reacts while the KeyQuest window has
  focus. This is safer and prevents the app from intercepting keys system-wide.
- **System shortcuts disabled in Drill** (see above), including Win+L, Alt+F4,
  Alt+Tab and Ctrl+Shift+Esc.
- **Win key in Drill:** Windows handles the Win key itself, so it is not allowed as
  a modifier in Drill.
- **Weekly leaderboard instead of global ranking:** without accounts and networking
  there is no meaningful global ranking. KeyQuest shows your own weekly sessions.
- **Curated catalog:** 129 shortcuts, no automatic detection of installed apps.
  New entries go through `tools/seed/shortcuts.json` and the generator.
- **Mica** requires Windows 11; on Windows 10 it falls back to Acrylic automatically.

---

## Acceptance criteria – implementation

| Criterion | Implementation |
| --- | --- |
| Runs without internet or login | no network dependencies, no accounts; local SQLite |
| Progress survives a restart | every answer is written to SQLite immediately |
| Modifier order and letter case don't matter | `KeyChord` normalizes and compares modifier set + main key |
| S tier first by default, filters update immediately | default tier S, library filters react to every change |
| No English UI texts by default, no external services | German UI by default; complete English UI optional in settings |
| Four learning modes | flashcards, quiz, drill, spaced repetition |
| ~120 shortcuts, weighted score | 129 entries, formula and tiers checked by the seed validator |
| Gamification | XP, levels, streak, daily goal, challenge, weekly list, 6 badges, heatmap |
| Onboarding | Office / Developer / Power User with personalized start list |
| Settings | tiers, sounds, theme, daily goal, JSON export/import |
| Responsive from 1024 px | dashboard switches to one column below 1100 px; other pages scroll |

---

## Project status

The source code is complete. `KeyQuest.Core` also builds on Linux/macOS, where the
75 core tests and the seed validator run (including the check that every shortcut
has an English description). The WinUI app is built by GitHub Actions on Windows and
published as a self-contained ZIP, a portable exe and an Inno Setup installer. A
complete UI test run on a Windows machine is still outstanding.

---

## License

[MIT](LICENSE) – free to use, modify and redistribute with the copyright notice.

Trademarks and product names (Windows, Office, Visual Studio, etc.) belong to their
respective owners; this project is not affiliated with Microsoft.
