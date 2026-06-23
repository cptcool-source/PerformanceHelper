# PerformanceHelper

A Rust uMod/Oxide plugin that gives players a performance-help panel, chat command access, conservative client console suggestions, and a lightweight server-health snapshot.

## What this plugin does

- Adds a **chat command**: `/perfhelp`
- Adds a **console command**: `perfhelp.open`
- Shows a simple **CUI panel** with:
  - Quick FPS tips
  - Advanced optimization notes
  - Suggested client-side F1 console commands
  - A lightweight server snapshot
- Lets admins refresh the cached snapshot from inside the UI

## What this plugin does NOT do

This plugin **cannot force-run client console commands** on a player's PC.

Rust server plugins can:
- run **server-side** logic
- show UI
- send chat messages
- run server commands in some contexts

They cannot:
- change a player's graphics settings directly
- edit client config files
- force local OS or driver optimizations
- guarantee a client console command is executed on the player's machine

So this plugin is intentionally designed as a **guided optimizer**, not an automatic client optimizer.

## Installation

1. Make sure your Rust server is running **uMod/Oxide**.
2. Upload `PerformanceHelper.cs` to:

```text
oxide/plugins/
```

3. Reload the plugin or restart the server.
4. Grant admin permission if needed:

```text
oxide.grant user YOURNAME performancehelper.admin
```

Or by Steam ID:

```text
oxide.grant user 7656119XXXXXXXXXX performancehelper.admin
```

## Commands

### Player

- `/perfhelp`
- `perfhelp.open`

### Internal UI actions

These are used by the UI buttons:

- `perfhelp.close`
- `perfhelp.say.quick`
- `perfhelp.say.advanced`
- `perfhelp.say.commands`
- `perfhelp.say.server`
- `perfhelp.refresh` (admin only)

## Permission

- `performancehelper.admin`

## Config

The plugin creates a config file after first load. You can edit it in:

```text
oxide/config/PerformanceHelper.json
```

### Main config options

- `EnableChatCommand`
- `EnableConsoleCommand`
- `ChatCommand`
- `ConsoleCommand`
- `ShowServerSnapshotToPlayers`
- `ShowClientCommandSuggestions`
- `EnableAutoRefreshSnapshot`
- `SnapshotRefreshSeconds`
- `ClientConsoleSuggestions`
- `QuickTips`
- `AdvancedTips`

## Recommended default client suggestions

The included defaults are intentionally conservative:

```text
graphics.max_gibs 0
grass.on false
foliage.distance 50
decal.max_decals 500
fps.limit 0
```

Players should test these one at a time.

## Notes for further development

Good next upgrades:

1. Add **permission-based profiles** like `low`, `medium`, and `raid` tip presets.
2. Add a **better admin dashboard** with more server metrics.
3. Integrate with another profiling plugin by reading cached results instead of doing expensive real-time scans.
4. Add localized messages.
5. Add a cleaner tabbed UI.
6. Add a server rule toggle to hide potentially controversial suggestions like `grass.on false`.

## GitHub structure suggestion

```text
PerformanceHelper/
├── README.md
└── PerformanceHelper.cs
```

## Reality check on your original idea

Your original idea was a button or command that runs every useful optimization for a player while they are connected.

That is only partially possible.

### Possible

- Open a UI panel
- Show recommended client commands
- Send copyable text to chat
- Show server-side health info
- Apply server-side optimizations you control

### Not possible through a normal Rust server plugin

- Force-run player F1 client commands
- Change local graphics settings directly
- Edit config files on the player's PC
- Apply Windows, BIOS, driver, or network tweaks automatically

That means the best practical design is:

**server plugin + guided client instructions + optional server-side optimizations**

## Reference points

Useful places to keep checking as Rust changes over time:

- uMod Rust docs
- Oxide Rust API pages
- Rustafied optimization guides
- Current community testing around Rust graphics/console settings

## License

Use, modify, and publish as needed for your server or GitHub project.
