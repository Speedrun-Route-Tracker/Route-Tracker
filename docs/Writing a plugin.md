# Writing a plugin

A plugin is a small class library (a `.dll`) that teaches Route Tracker how to read one game.
Route Tracker handles the window, hotkeys, searching, progress saving and the update check; the plugin only has to
**provide the route** and **say which entries the game says are done**.

If you only have a list of entries and no memory addresses, you do not need a plugin at all:
use **Load Route...** with a TSV/CSV file (see the README) and complete entries with the hotkeys.

## What you need

* Visual Studio 2022/6 with the .NET desktop workload, and the .NET 8 SDK.
* The game's process name (the exe name without `.exe`, as shown in Task Manager > Details).
* The memory addresses / pointer chains for what you want to track (find them with Cheat Engine, see `docs/reference`).
* Your route as a TSV file (see below).

## 1\. Create the project

Copy `Plugins/Route-GoW` (the smallest plugin) to `Plugins/Route-YourGame` and rename the files, or create a new
**Class Library (.NET 8)** and give it these settings:

```xml
<PropertyGroup>
  <TargetFramework>net8.0</TargetFramework>
  <AssemblyName>Route-YourGame</AssemblyName>
  <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
  <!-- Shown in the Plugins window. Bump it on every release. -->
  <Version>1.0.0</Version>
</PropertyGroup>

<ItemGroup>
  <!-- Private=false: the app already ships Route-Plugin-Base.dll. A second copy breaks type matching. -->
  <ProjectReference Include="..\\..\\Route-Plugin-Base\\Route-Plugin-Base.csproj">
    <Private>false</Private>
  </ProjectReference>
</ItemGroup>
```

Add the new project to the solution, and to `RouteTracker/RouteTracker.csproj` next to the other two plugins (with
`ReferenceOutputAssembly="false"`) plus a copy line in the `CopyBundledPlugins` target, so it is placed in `Plugins\\` on build.

## 2\. Write the plugin class

```csharp
using Route\_Plugin\_Base;
using Route\_Plugin\_Base.Utils;

namespace Route\_YourGame
{
    public class YourGamePlugin : IPluginBase
    {
        private readonly GameConnection \_connection = new("YourGameProcessName");

        public override string Name => "Your Game";                       // shown in the game picker
        public override Version Version => typeof(YourGamePlugin).Assembly.GetName().Version ?? new Version(1, 0, 0);

        public override bool IsConnected => \_connection.IsConnected;      // shown in the status bar
        public override string Status => \_connection.Status;

        public override void Initialize()
        {
            // Called once when the plugin is picked. Fill the route.
            Route.Clear();
            RouteFileResult file = RouteFileParser.Load(Path.Combine(PluginFolder(), "Routes", "My Route.tsv"));
            Route.AddRange(file.Parts);
            IsInitialized = true;
        }

        public override void Tick()
        {
            // Called every 500 ms on a background thread while the plugin is active.
            if (!\_connection.EnsureConnected())
                return;                                                   // game not running (yet)

            // Read memory here (see "Reading memory") and tell every entry whether the game says it is done:
            foreach (RoutePart part in Route)
                part.ApplyGameCompletion(/\* is it done? \*/ false);
        }

        public override void Shutdown() => \_connection.Disconnect();

        private static string PluginFolder() => Path.GetDirectoryName(typeof(YourGamePlugin).Assembly.Location)!;
    }
}
```

Things to know:

* `Route` is the list the app displays. Each entry is a `RoutePart` with `Name`, `Type`, `Location` and `Coordinates`.
You may derive from `RoutePart` to carry your own data (see `Ac4RoutePart`: the stat and the number needed to complete it).
* `ApplyGameCompletion(bool)` is the right way to complete entries: it leaves entries alone that the player
skipped or completed by hand with the hotkeys, so the game never undoes what the player decided.
* The app locks `RouteLock` while it calls `Initialize`, `Tick` and `Shutdown`. Do not start your own threads that touch `Route`.
* Do not read memory while the game is on a loading screen or in the main menu: pointers are not valid there and every
collectible would look lost. Return early from `Tick` (the AC4 plugin shows how).
* To show values in the **Game Stats** window, return them from `Stats` (a name / value dictionary). Update it each tick.
* Use `Log("message")` to write to the app's log file.

## 3\. Reading memory

`GameStatsBase` (optional helper) gives you cached reads through pointer chains. Derive from it, one method per stat:

```csharp
int chests = Read<int>(baseAddress, \[0x1234, 0x10, 0x8]);          // 32 bit game: 4 byte pointers
long value = Read64Bit<long>(baseAddress, \[0x1234, 0x10, 0x8]);    // 64 bit game: 8 byte pointers
```

A pointer chain starts at an address (usually the game module's base address plus a fixed offset). For **each** offset in the
list the pointer stored at the current address is read, and then the offset is added to it. The value is read at the address
that comes out at the end. If any pointer along the way is null, or the read fails, you get `0`/`default` back.
See `Plugins/Route-AC4/GameStats.cs` and `Plugins/Route-GoW/GameStats.cs` for real examples.

If the plugin cannot attach, the status text tells the user to run Route Tracker as administrator.

## 4\. The route file

A TSV (tab separated) or CSV file. Columns are detected by position:

|Column|Meaning|
|-|-|
|1st|Name: what is shown in the list|
|2nd|Type: category for the type filter (Chest, Viewpoint, ...)|
|rest|Ignored by the generic loader. Optional header names `Location` / `Coordinates` are read if a header row exists|

A header row is optional (it is skipped when its first cell is "Name"). Other columns are ignored by `RouteFileParser`; read them yourself if your plugin needs them (the AC4 plugin has its own
loader for its Condition / Location Condition columns). Skipped and manually completed entries are saved by entry number + name + type, so do not reorder
or rename entries of a route that people are already using.

## 5\. Test it

1. Set the app as the startup project, start Visual Studio as administrator, press F5.
2. Start the game, pick your plugin in the game picker.
3. Check **Stats > Game Stats** to see that values are read, then walk the route and watch the entries tick.
4. Logs are in the `Logs` folder next to the exe (Settings > Open logs folder).

## 6\. Releasing

Bump `<Version>`, build in Release, zip the plugin folder contents as `Route-YourGame.zip` (with the dll named `Route-YourGame.dll`; the old
`\_x64` / `\_x32` names still work but are not needed, since pointer size is handled by `Read` / `Read64Bit`) and attach it to a GitHub release. Add the plugin to `routes.json` in the
Route-Tracker-Routes repository so it appears under *Plugins... > Available online*.

