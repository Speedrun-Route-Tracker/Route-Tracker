# Route Tracker

A tool for speedrunners that tracks progress along a pre-determined route. Game plugins read the game's save file to tick entries off for you, and any route file (TSV or CSV) can also be tracked by hand with hotkeys, so it works for consoles and games that have no plugin. Three color themes (Dark, Light, Midnight) are built in.

**License: MIT.** See `LICENSE` for the terms.

> **AI disclaimer:** This project was built with AI assistance. The original version was written with GitHub Copilot, and the WPF rewrite (GUI, plugin system and the AC4 plugin's save reading) was done with Claude. The game research, route design and direction are by the author, who reviews and tests the results.

---

## Game support

Each game is a plugin that lives in its own repository and is installed from **Plugins...** inside the app.

| Game | Status | Plugin repository |
| --- | --- | --- |
| Assassin's Creed 4: Black Flag | Complete (save reading, 1018 entry 100% route) | [Route-AC4](https://github.com/Speedrun-Route-Tracker/Route-AC4) |
| God of War (2018) | Early implementation (stats only, no route yet) | [Route-GoW](https://github.com/Speedrun-Route-Tracker/Route-GoW) |
| Alice (2010) | In development | [Route-Alice2010](https://github.com/Alice-2010/Route-Alice2010) |

No plugin for your game? Use **Load Route...** and tick entries off yourself. See [Planned Stuff.md](docs/Planned%20Stuff.md) for future game support.

---

## Features

### Tracking
- **Save reading:** plugins read the game's save file, so entries tick themselves off without touching the game. The save is read even when the game is not running.
- **Hand tracking:** complete, skip and undo entries with hotkeys or the right-click menu. Entries completed by hand stay completed.
- **Any route file:** open a `.tsv` / `.csv` file or drop it on the window. Entries you complete or skip by hand are restored the next time.
- **Route reloading:** the AC4 plugin has a route drop-down to swap routes on the fly and an optional auto reload when the route file changes.

### Interface
- **Layout presets:** Normal, Compact, Mini and Overlay, or Custom to switch each part of the window on or off (toolbar, search, summary, progress bar, status bar, type column, checkmarks, slim window frame, text size).
- **Search and filters:** search by name, type or coordinates, with a history, plus a type filter.
- **Separate stats windows:** Game Stats and Route Stats.
- **Themes:** Dark, Light and Midnight, previewed live.
- **Hotkeys:** complete, skip, undo, clear filters, open stats, always on top, next sort mode, open the plugins window and load a route file. They can be made global so they work while the game is focused.
- **Always on top** and completed entries shown at the top, at the bottom or hidden.

### Plugins and updates
- **Plugin installer:** install, update and remove plugins from GitHub in **Plugins...**.
- **Update check:** on startup the app can check for a new release and offer to open the release page.

### Data
- Settings are saved in `settings.yaml` next to the exe (a damaged file is kept as `settings.yaml.bad` and replaced by defaults).
- Entries you completed or skipped by hand are saved in `Progress/`. Progress read from the game is not saved.
- Logs are kept in `Logs/` (the 10 newest runs).

---

## Assassin's Creed 4: Black Flag

The plugin reads the save file to detect progress and ticks entries off from it.

- **Collectibles:** viewpoints, Mayan stones, chests, Animus fragments, assassin contracts, naval contracts, letters, manuscripts, music sheets, treasure maps, taverns and more
- **Progress:** story missions, Templar hunt, legendary ships, modern day
- **Included route:** a 100% route with 1018 entries
- **Optional borderless window:** a setting in the plugin. It is off by default and, when turned on, changes the running game window, so leave it off where that is not allowed.

Entries from other route files without the AC4 columns are tracked by hand.

---

## Important notes

- **Speedrun focus:** the tool is built for runners following a specific route. Routes are plain TSV files you can edit.
- **Save reading:** route tracking reads the save file and does not modify game files. Check your category's rules before using any tool in a verified run, since rules differ per game and tournament.
- **Administrator rights:** the app asks for administrator rights so plugins that need them can reach the game.

---

## System requirements

- Windows 10 or later
- .NET 8 Runtime (the .NET 8 SDK and Visual Studio 2022 if you build it yourself)
- The supported game, installed separately

---

## Quick start

1. Install the **.NET 8 SDK** and Visual Studio 2022 (with the ".NET desktop development" workload).
2. Clone with submodules, since `Route-Plugin-Base` is a submodule:
   ```
   git clone --recurse-submodules <this repository's URL>
   ```
   (or run `git submodule update --init` in an existing clone).
3. Open `RouteTracker.sln` in Visual Studio **as administrator**, set **RouteTracker** as the startup project and press F5.
4. Pick your game in the **Select a game...** drop-down, or use **Plugins...** to install one. No plugin for your game? Use **Load Route...**.

Building the app also builds the bundled plugins and copies them next to the exe into `Plugins\<name>\`.

---

## What the window does

Top row (left to right): **Settings**, game picker, **Plugins...**, **Load Route...**, **Stats** drop-down, search box (with history arrow), type filter, **Clear**.

| Control | What it does |
| --- | --- |
| Game picker | Starts the plugin for that game. The last one used is started again next launch. |
| Plugins... | Install, update or remove plugins (downloaded from GitHub). |
| Load Route... | Open a `.tsv` / `.csv` route file and track it by hand. You can also drop a file onto the window. |
| Stats | Tick *Game Stats* or *Route Stats* to open that window; untick (or close the window) to close it. |
| Search | Filters entries by name, type or coordinates. Press Enter to save the search in the history. |
| Type filter | Show only some kinds of entries (chests, viewpoints, ...). |
| Row checkbox | Only shows whether the entry is done. It is not clickable: entries are completed, skipped and undone with the **hotkeys**. |

Entries completed by the game tick themselves. A skipped entry is shown struck through.

### Hotkeys (default)

| Action | Keys |
| --- | --- |
| Complete the next entry | Ctrl+Shift+C |
| Skip the next entry | Ctrl+Shift+S |
| Undo (last completed, else last skipped) | Ctrl+Shift+Z |
| Clear search and filters | Escape |

Open plugins window and Load route file can also be bound in *Settings > Hotkeys* (unbound by default). Hotkeys only work while Route Tracker is focused unless you turn on **Global**.

---

## Route files (TSV / CSV)

**Load Route...** reads any tab, comma or semicolon separated file. The first column is the **name** and the second is the **type**, detected by position, so no header is needed (a header row is skipped if the first cell is "Name"). If a header row is present, optional **Location** and **Coordinates** columns are picked up by name.

Quoted fields and names with line breaks are supported, and UTF-8 / UTF-16 / old Windows files all work.

```
Cove chest	Chest
Hill viewpoint	Viewpoint
```

Right-click an entry for *Mark as completed* (click again to unmark). *Skip* hides an entry without counting it, and *Undo* reverses the last completion or skip.

---

## Project layout

```
RouteTracker.sln
RouteTracker/            The WPF app (everything you can see)
RouteTracker.Core/       Everything that is not UI (view models, managers, models)
Route-Plugin-Base/       The API plugins are built against (submodule)
Plugins/                 Bundled plugins (Route-AC4, Route-GoW)
docs/
  Writing a plugin.md    Step by step guide to adding a game
  Planned Stuff.md       Games and features planned for later
```

---

## Writing a plugin

The full guide is in [`docs/Writing a plugin.md`](docs/Writing%20a%20plugin.md). In short:

1. Create a class library (net8.0) and reference `Route-Plugin-Base` with `<Private>false</Private>` (the app already ships that dll).
2. Derive from `IPluginBase`: `Initialize()` fills `Route` with `RoutePart` entries and `Tick()` updates them with `part.ApplyGameCompletion(bool)`.
3. Build it as `Plugins\<name>\<name>.dll` next to the exe.
4. Set `<Version>` in the plugin's csproj and **bump it on every release**: the app reads the version from the dll.

To publish a plugin for the in-app installer, add it to `routes.json` in the routes repository and attach `<name>.zip` (with `<name>.dll` at the top level) to a GitHub release.

---

## Releasing a new version

Bump `<Version>` in `RouteTracker/RouteTracker.csproj` and publish a GitHub release with a matching tag. The update check compares the running version with the latest release and offers to open the release page.

---

## Troubleshooting

| Problem | Fix |
| --- | --- |
| "Run as administrator" status message | Start Visual Studio / the exe as administrator. |
| Nothing in the game picker | The `Plugins\` folder next to the exe is empty. Rebuild the solution or use *Plugins...* to install one. |
| Something crashed | Open *Settings > Open logs folder* and look at the newest file. |
| Settings acting strange | Delete `settings.yaml`; it is recreated with defaults. |

---

## Contributing

If you are interested in contributing, reach out on Discord: **TpRedNlnja**.

Areas where help is welcome:
- Additional game support
- UI/UX improvements
- Performance and code optimizations

---

## Credits

- Guidance on the original memory-reading implementation by **Ero** (Discord)
- Game research, route design and direction by **NotTpRedNinja**, the developer
- Code development assistance through **GitHub Copilot** (original version) and **Claude** (WPF rewrite)

---

## Legal notice

This tool does not modify game files. Route tracking only reads data from the game's save file. Use at your own discretion, as terms of service for online components and the rules of your speedrun category may vary.

**Disclaimer:** This project was developed with AI assistance (GitHub Copilot and Claude) alongside significant custom implementation and game research by the author.
