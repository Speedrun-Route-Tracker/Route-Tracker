# Speedrun Route Tracker

A WPF tool that tracks a speedrun route. With a **game plugin** it reads the game's memory and ticks entries off for you;
with a plain **route file** (TSV or CSV) you tick entries off yourself with hotkeys, so it also works for consoles and
games that have no plugin. Three color themes (Dark, Light, Midnight) are built in.

**License: MIT.** Use it, change it, sell it, fork it, do whatever you want. See `LICENSE`.

---

## Building

`Route-Plugin-Base` is a git submodule, so clone with submodules:

```
git clone --recurse-submodules https://github.com/Speedrun-Route-Tracker/Route-Tracker.git
```

(or run `git submodule update --init` in an existing clone). Open `RouteTracker.sln` in Visual Studio **as administrator**
and run the `RouteTracker` project. Plugins live in their own repositories and are installed from *Plugins...* in the app.


## Quick start

1. Install the **.NET 8 SDK** and Visual Studio 2022 (with the ".NET desktop development" workload).
2. Open `RouteTracker.sln` in Visual Studio **as administrator**. The app asks for admin rights so it can read game memory.
3. Right-click the **RouteTracker** project > *Set as Startup Project*, then press F5.
4. Start the game, pick it in the **Select a game...** drop-down at the top, and play. No plugin for your game?
   Use **Load Route...** (below).

Building the app also builds the two bundled plugins and copies them next to the exe into `Plugins\<name>\`.

---

## What the window does

Top row (left to right): **Settings**, game picker, **Plugins...**, **Load Route...**, **Stats** drop-down,
search box (with history arrow), type filter, **Clear**.

| Control | What it does |
| --- | --- |
| Game picker | Starts the plugin for that game. The last one used is started again next launch. |
| Plugins... | Install, update or remove plugins (downloaded from GitHub). |
| Load Route... | Open a `.tsv` / `.csv` route file and track it by hand. You can also drop a file onto the window. |
| Stats | Tick *Game Stats* or *Route Stats* to open that window; untick (or close the window) to close it. |
| Search | Filters entries by name, type or coordinates. Press Enter to save the search in the history. |
| Type filter | Show only some kinds of entries (chests, viewpoints, ...). |
| Row checkbox | Only shows whether the entry is done. It is not clickable: entries are completed, skipped and undone with the **hotkeys**. |

Entries completed by the game tick themselves. Entries you complete by hand with the hotkeys stay completed (the game will
not undo them). A skipped entry is shown struck through. Progress is saved automatically.

### Hotkeys (default)

| Action | Keys |
| --- | --- |
| Complete the next entry | Ctrl+Shift+C |
| Skip the next entry | Ctrl+Shift+S |
| Undo (last completed, else last skipped) | Ctrl+Shift+Z |
| Clear search and filters | Escape |

Change them in *Settings > Hotkeys*. These defaults are used when `settings.yaml` is created for the first time.
Hotkeys only work while Route Tracker is focused unless you turn on **Global** (then they also work while the game is focused).

---

## Route files (TSV / CSV)

**Load Route...** reads any tab, comma or semicolon separated file. The first column is always the **name** and the
second column is always the **type**; they are detected by position, so no header is needed (a header row is skipped
if the first cell is "Name"). Everything after those two columns is ignored by the tracker: whether an entry is done is
just a yes/no that you control with the hotkeys or the right-click menu.

If a header row is present, optional **Location** and **Coordinates** columns are picked up by name
(Location is shown as "Current Location" for the first unfinished entry).

Quoted fields (`"Chest, big"`) and names with line breaks are supported, and UTF-8 / UTF-16 / old Windows files all work.
Example:

```
Cove chest	Chest
Hill viewpoint	Viewpoint
```

**Right-click an entry** for *Mark as completed*. A checkmark shows it is marked; click it again to unmark.
*Skip* hides an entry without marking it completed (it does not count towards progress), and *Undo* (hotkey)
reverses the last completion or skip.

A route file has no game connection, so nothing completes by itself. Complete entries with the hotkeys. Progress is saved
per file name and restored the next time you open the same file; the last file is reopened on startup.

---

## Layout

*Settings > Layout* lets you pick a preset (Normal, Compact, Mini, Overlay) or choose Custom and switch each part
on or off: toolbar, search and filter, summary, progress bar, status bar, type column, checkmarks, stacked summary,
slim window frame and text size. Right-click the toolbar, summary or status bar to reopen Settings or switch preset
quickly. The status bar always stays on if everything else is hidden, so you cannot lock yourself out.

---

## Settings

Settings are saved in `settings.yaml` next to the exe (a damaged file is kept as `settings.yaml.bad` and replaced by defaults).

- **Theme**: Dark, Light or Midnight. Changes are previewed live; *Cancel* undoes them.
- **Always on top**, **check for updates on startup**.
- **Completed entries**: show them at the top, at the bottom, or hide them.
- **Hotkeys**: complete / skip / undo, clear filters, open stats, toggle always-on-top, next sort mode.
  Click a box and press the keys; Backspace clears it. *Global* hotkeys also work while the game is focused.
  *Act on the selected entry* makes complete/skip/undo use the highlighted row instead of the next unfinished one.
- **Data**: reset progress, open the logs folder.

Files created next to the exe: `settings.yaml`, `Logs/` (the 10 newest runs), `Progress/` (route progress, with rolling backups).
Search history is kept in `%AppData%\RouteTracker`.

---

## Project layout

```
RouteTracker.sln
RouteTracker/            The WPF app (everything you can see)
  App.xaml(.cs)            Starts the app: creates the managers, applies the theme, opens the main window
  Views/                   One XAML window per screen (Main, Settings, Plugins, Game stats, Route stats, MessageDialog)
  Themes/                  Palette.<Name>.xaml = colors only, Controls.xaml = how every control looks
  Services/WindowService   Opens windows on behalf of the view models
  Util/                    ThemeManager, hotkeys (HotkeyGesture / HotkeyService), dark title bar, converters
  Assets/                  Icons
  app.manifest             Requests administrator rights, DPI and long-path settings
RouteTracker.Core/       Everything that is not UI (no WPF here, so it can be tested without a window)
  ViewModels/              What the windows bind to (MainViewModel is the main logic)
  Managers/                Settings, plugin loading, progress saving, logging, update check, the plugin timer
  Models/                  AppSettings, PluginInfo
  Services/IWindowService  What the view models are allowed to ask the UI to do
Route-Plugin-Base/       The API plugins are built against (IPluginBase, RoutePart, memory reading helpers)
Plugins/
  Route-AC4/               Assassin's Creed 4: Black Flag (with its 862 entry route)
  Route-GoW/               God of War (2018): stats only, no route yet
docs/
  Writing a plugin.md      Step by step guide to adding a game
  reference/               Cheat Engine table / script, auto splitter and offset notes for AC4
  legacy/                  Old guides from the WinForms version (kept for the pointer-finding parts)
  Planned Stuff.md         Games and features planned for later
```

### How it fits together

1. `App.xaml.cs` creates the managers and the `MainViewModel`, applies the saved theme and shows `MainWindow`.
2. Picking a game makes `MainViewModel` start that plugin. `PluginRunner` calls the plugin's `Tick()` every 500 ms on a background thread.
3. The plugin reads the game's memory and updates its `Route` list (completed / not completed). The route is locked (`RouteLock`) while this happens.
4. After each tick the UI thread copies the changes into the row view models; the list updates in place, so only the rows that changed are redrawn.

### Why the list is fast

The route list is virtualized: WPF only creates row controls for the rows you can see and reuses them while you scroll
(`Themes/Controls.xaml`, ListBox style). Searching and filtering change the list in place (add / remove / move) instead of
rebuilding it, so typing in the search box stays smooth even with hundreds of entries.

---

## Changing the look

- **Colors**: edit the colors in `Themes/Palette.Dark.xaml` (or Light / Midnight). Nothing else needs to change.
- **Add a theme**: copy a palette file to `Themes/Palette.<Name>.xaml`, change the colors, add `<Name>` to the `AppTheme`
  enum in `RouteTracker.Core/Models/AppSettings.cs`, and add a line for it to `ThemeOptions` in `SettingsViewModel.cs`.
  Every palette must define the same keys.
- **Shapes, spacing, hover effects**: `Themes/Controls.xaml`. It only uses `{DynamicResource ...}` for colors, which is
  what lets the theme change while the app is running. Keep it that way when you add styles.
- **Layout of the main window**: `Views/MainWindow.xaml`.

---

## Writing a plugin

The full guide is in [`docs/Writing a plugin.md`](docs/Writing%20a%20plugin.md). In short:

1. Create a class library (net8.0) and reference `Route-Plugin-Base` with `<Private>false</Private>` (the app already ships that dll).
2. Derive from `IPluginBase`:
   - `Initialize()` fills `Route` with `RoutePart` entries (`Name`, `Type`, `Location`, `Coordinates`, ...).
   - `Tick()` reads the game and calls `part.ApplyGameCompletion(bool)` for each entry.
   - `Stats` returns the values shown in the Game Stats window.
3. Use `GameConnection` (finds and attaches to the game process) and `GameStatsBase` (cached memory reads) for the memory work.
   Pointer chains follow the original rule: each offset is applied after reading the pointer.
4. Build it as `Plugins\<name>\<name>.dll`  next to the exe.
5. Set `<Version>` in the plugin's csproj and **bump it on every release**: the app reads the version from the dll.

To publish a plugin for the in-app installer, add it to `routes.json` in the Route-Tracker-Routes repository and attach
`<name>.zip` to a GitHub release.

---

## Releasing a new version

Bump `<Version>` in `RouteTracker/RouteTracker.csproj` and publish a GitHub release with a matching tag. The update check
compares the running version with the latest release and offers to open the release page.

---

## Troubleshooting

| Problem | Fix |
| --- | --- |
| "Run as administrator" status message | Start Visual Studio / the exe as administrator. |
| Game stays "not connected" | Check the process name in the plugin (`AC4BFSP`, `GoW`). |
| Nothing in the game picker | The `Plugins\` folder next to the exe is empty. Rebuild the solution or use *Plugins...* to install one. |
| Something crashed | Open *Settings > Open logs folder* and look at the newest file. |
| Settings acting strange | Delete `settings.yaml`; it is recreated with defaults. |
