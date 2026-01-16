User request 1: 2026-01-15 12:00:00

Refactor-focused summary (updated)
- Goal: starting from the current master (full working code), perform a controlled refactor so non-GUI code is moved into class library projects (DLLs) you control. Do not restore deleted files from history — the master is already intact. Focus purely on packaging, project structure, and a plugin loading strategy so solution compiles faster and is easier to maintain.
- Keep all WinForms UI (forms, designers, .resx) in the main application project. Move everything else into libraries.

Suggested project layout
- PluginBase (class library, .NET 8)
  - Purpose: core plugin API and memory-reading core.
  - Move/add: `IGameStats.cs`, `GameStatsBase.cs`, `GameStatsEventArgs.cs`, `AppTimer` (if exists), P/Invoke memory-reading helpers, caching helpers, and any small types required by game plugins.
  - Requirements: make types public, preserve unsafe code and P/Invoke, target .NET 8.

- GamePlugin.<GameName> (one class library per game, .NET 8)
  - Examples: `GamePlugin.AC4`, `GamePlugin.GoW2018`
  - Move/add: `AC4GameStats.cs`, `AC4CollectibleOffsets.cs` → `GamePlugin.AC4`; `GoW2018GameStats.cs` → `GamePlugin.GoW2018`
  - Each plugin references `PluginBase` only.

- CoreUtils (class library, .NET 8)
  - Purpose: shared non-UI utilities and managers.
  - Move/add: `RouteHelpers.cs`, `RouteHistoryManager.cs`, `SearchHistoryManager.cs`, `SettingsLifecycleManager.cs`, `LoggingSystem` (or `LoggingSystem.cs`), `UpdateManager.cs`, `RouteManager.cs`, `RouteLoader.cs`, `GlobalHotkeyManager.cs`, etc.
  - Keep UI-facing types in the app; internal services in CoreUtils.

- Main WinForms app
  - Keep UI files (forms, .Designer.cs, .resx) here.
  - Add project references to `PluginBase` and `CoreUtils`.
  - Plugins: load per-game plugin DLLs at runtime (do not statically reference all game plugin projects).

Plugin distribution & runtime loading (Livesplit-style)
- Each game plugin is independent and shipped as a single DLL (or release asset).
- Implement a Plugin Manager in the main app (or CoreUtils) that:
  - Downloads selected plugin DLLs into a local `plugins` folder (e.g., `%AppData%/RouteTracker/plugins/<GameKey>/<version>/`).
  - Loads plugins dynamically using an isolated AssemblyLoadContext or `Assembly.LoadFrom`.
  - Resolves and instantiates the plugin's `IGameStats` implementation (use an assembly-qualified type name in the plugin manifest).
  - Unload/reload strategy: design for AssemblyLoadContext unloads if you need hot-swap.

Practical step-by-step (recommended)
1. Create a new branch from current master:
   - Visual Studio: __Git > New Branch__ (name: `refactor-restore`) or terminal: `git checkout -b refactor-restore`.
2. Add projects:
   - __Project > Add New Project__ → create `Class Library` (.NET 8) projects: `PluginBase`, `CoreUtils`.
   - Optionally add placeholder `GamePlugin.AC4` and `GamePlugin.GoW2018` projects for local development; later you can switch to runtime-loaded DLLs.
3. Move files:
   - Cut the files listed in Suggested project layout into the appropriate new projects.
   - Make moved types `public` when they are consumed across projects.
   - Update namespaces if desired (keep existing namespace `Route_Tracker` or use `RouteTracker.PluginBase`, `RouteTracker.Plugins.AC4`).
4. Update project references:
   - Main app → reference `PluginBase`, `CoreUtils`.
   - Local plugin projects → reference `PluginBase` only (for development).
5. Adjust csproj and code:
   - Ensure new projects target `.NET 8`.
   - Add `AllowUnsafeBlocks` if required by P/Invoke/unsafe code.
   - Add necessary using directives and make minor API adjustments for accessibility.
6. Implement a small Plugin Manager prototype:
   - Support loading a plugin DLL from `plugins/<game>/current/`.
   - Provide a simple manifest JSON with assembly-qualified type name and display metadata.
   - Instantiate plugin via reflection: find a type implementing `IGameStats` and call its constructor (process handle + base addr injection will continue to live in GameConnectionManager).
7. Build and fix compile issues:
   - Resolve visibility, missing usings, and minor API differences.
   - Run the app and verify no runtime errors when loading plugins.
8. Iterate:
   - Move additional utilities into `CoreUtils`.
   - Replace local plugin project references with runtime-loading when ready.
   - Add tests or logging to validate plugin load/unload behavior.

Visual Studio tips
- To add a new project: __Project > Add New Project__.
- To add a project reference: right-click project → __Add > Project Reference__.
- To create the branch: __Git > New Branch__ or use `git checkout -b refactor-restore`.
- To commit incremental moves: use small commits with messages like "Move IGameStats & GameStatsBase to PluginBase".

Notes and cautions
- Keep the memory-reading core in `PluginBase` so all game plugins reuse the exact implementation.
- Keep forms and designer files in the app — do not move `.Designer.cs` into libraries.
- When moving files, check for internal-only types that must become public for cross-project use.
- If you need help moving a specific file now, say which file and I will generate the exact csproj edits and updated code snippet.

Confirm and I will:
- create the branch name suggestion and give precise file-move commands and csproj edits, or
- generate a minimal `PluginBase` project csproj + example `IGameStats`/`GameStatsBase` files ready to paste into new projects.

User request 2: 2026-01-15 12:00:00

Question: how to handle the local plugin repos you already checked out and which approach to take (delete/overwrite/keep) while refactoring to a PluginBase + per-game plugin layout.

Recommended approach (concise)
1. Do NOT delete plugin repos. Treat them as authoritative sources (they contain history) — either keep them as separate repos or add them as submodules. Always keep a backup/commit before destructive actions.
2. Implement `PluginBase` first in your solution. Make its public API stable (public `IGameStats`, `GameStatsBase`, `GameStatsEventArgs`, memory read / caching APIs). This is the contract game plugins will compile against.
3. Integrate local plugin repos for development:
   - If you will actively edit plugins: add each plugin project to the same solution for now. Use __Project > Add Existing Project__ to include their csproj files. Then change each plugin project to reference the local `PluginBase` project (project reference) so you can compile everything together.
   - If you will treat plugins as external binaries only: leave their folders as-is and use the runtime plugin downloader/loader to consume their built DLLs. No need to add their projects to the solution.
4. Preferred long-term distribution:
   - Keep plugin repos separate and publish plugin DLLs via GitHub Releases / NuGet / direct download.
   - In the main app implement a Plugin Manager that downloads plugin DLLs into `%AppData%/RouteTracker/plugins/<GameKey>/<version>/` and loads them via an AssemblyLoadContext.
5. How to transition safely (step-by-step)
   - Create branch: __Git > New Branch__ (suggested: `refactor-restore`) or `git checkout -b refactor-restore`.
   - Add `PluginBase` project to solution and implement the API.
   - For each local plugin repo:
     - Option A (develop/edit): __Project > Add Existing Project__ → add plugin csproj to solution; update plugin csproj to reference `PluginBase` project; build and fix compile errors.
     - Option B (just use binary): build plugin repo separately (or use existing prebuilt DLL) and copy the DLL into a `plugins/<game>/current/` folder for runtime loading.
   - Once plugins compile against `PluginBase`, remove direct static references from the main app and switch to runtime-loading for release builds.
6. If you want versioned, reproducible plugin dependency management:
   - Use git submodules for local development: `git submodule add <repo-url> plugins/<GameKey>` so the main repo knows about plugin sources but keeps history separate.
   - Or publish `PluginBase` as a local NuGet package (dotnet pack) and have plugin repos consume that package; this is cleaner for CI and reduces local project changes.
7. Overwriting/cleanup rules
   - Never overwrite plugin repo folders blindly. If you want to replace a local plugin checkout with a fresh clone, first commit or stash local changes and then __git clean__/__git reset__ or remove the folder intentionally.
   - If you need to sync plugin projects to the new `PluginBase` API, update the plugin code in its repo and push that change in the plugin repo — do not overwrite it from the main app.
8. Quick practical commands (examples)
   - Create branch: `git checkout -b refactor-restore`
   - Add plugin repo as submodule: `git submodule add https://github.com/you/GamePlugin.AC4 plugins/GamePlugin.AC4`
   - Add existing plugin project to solution: Visual Studio → __Project > Add Existing Project__ → select `GamePlugin.AC4.csproj`
   - Add project reference: right-click plugin project → __Add > Project Reference__ → check `PluginBase`
   - Pack `PluginBase` for plugin consumption: `dotnet pack -c Release -o ../nupkgs` and reference the produced nupkg in plugin repos (optional).

Why this order works
- Creating `PluginBase` first guarantees a stable contract so plugin code compiles and you don't need to rewrite plugin logic later.
- Adding plugin projects to the same solution is safe for development and keeps edit/test iterations fast.
- Using submodules or package-based distribution preserves plugin history and allows independent plugin releases.

If you want, I will:
- generate the `PluginBase` csproj and minimal source files (IGameStats, GameStatsBase, GameStatsEventArgs) tailored to .NET 8 with AllowUnsafeBlocks set; or
- show exact csproj edits and the commands to add your local plugin projects to the solution and switch their references to the new `PluginBase`.

Which do you want me to do next?