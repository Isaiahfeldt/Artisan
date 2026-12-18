<!-- Repository Header Begin -->
<div align="center">
<img src="https://github.com/PunishXIV/Artisan/blob/main/PunishImages/artisan-icon.png?raw=true" alt="Artisan IconUrl" width="15%">
<br>
<img src="https://github.com/PunishXIV/Artisan/blob/050a58be7b0ce94c959c17e43dabecb65e38a55c/PunishImages/artisan.png" width="30%" />

Crafting Automation Plugin/Helper for FFXIV

[![image](https://discordapp.com/api/guilds/1001823907193552978/embed.png?style=banner2)](https://discord.gg/Zzrcc8kmvy)

Repo Url: 

`https://love.puni.sh/ment.json`
</div>

## Upstream 5.0 integration

The fork follows upstream 5.0.3 with version **5.0.3.2**. Ctrl-click and the in-game marketboard context-menu shortcut work in both ingredient cards and the ingredient table, and now submit the search automatically (see below). Shift-click copying and named-list commands are retained. The new `/artisan repeat` command takes precedence over list-name lookup; use `/artisan "repeat"` for a list with that name.

## Open a crafting list by name

Use `/artisan retainer-main` to open that saved crafting list directly, without opening the main Artisan window or starting crafting. Names match in full, ignoring capitalization. Spaces are supported: `/artisan Retainer Main` or `/artisan "Retainer Main"`.

Existing commands keep priority. Quote a list name that overlaps a command, for example `/artisan "settings"`. Repeating the command brings the existing list editor forward. Missing names produce an error; duplicate names show the matching IDs so you can use `/artisan lists <ID>`. As with the existing ID command, opening is blocked while a crafting list is processing.

## Ingredient marketboard shortcut

**Ctrl+left-click** an ingredient name, or right-click it and choose **Search in game marketboard**. Artisan opens a nearby marketboard (or uses the one already open), closes any item listing you are looking at, fills in the ingredient name, and runs the search. Shift-click and Ctrl+Shift-click still copy the name.

Version **5.0.3.2** brings back automatic search with a different method from the earlier attempts that crashed:

- It closes an open listing with the window's own hide call, then waits until the search window has been ready for 200 ms before touching it. It only closes listings that belong to the marketboard search window.
- It fills the name with the text box's normal API, capped at the box's 40-character limit.
- It runs the search through the game's own `AddonItemSearch.SetModeFilter` and `RunSearch`, as bound by the FFXIVClientStructs that ships with Dalamud. This is the same sequence HaselTweaks' "Search the markets" uses. There is no hand-written signature, no raw string or agent writes, no synthesized button event, and no simulated keypress.

To go back to fill-only, right-click an ingredient and untick **Submit marketboard search automatically**; you then press Enter yourself.

In-game validation is pending for: search with the board already open, search after walking up to a board, Ctrl+click while a listing is open, and a name longer than 40 characters.

Custom repository URL:

```text
https://raw.githubusercontent.com/Isaiahfeldt/ffxiv/main/pluginmaster.json
```

Build with .NET 10, initialized C# submodules, and stable Dalamud assemblies:

```sh
dotnet restore Artisan/Artisan.csproj -p:Configuration=Release -p:Platform=x64 -p:EnableWindowsTargeting=true -p:DalamudLibPath="$DALAMUD_HOME/"
dotnet build Artisan/Artisan.csproj --no-restore -c Release -m:1 -p:Platform=x64 -p:EnableWindowsTargeting=true -p:DalamudLibPath="$DALAMUD_HOME/"
dotnet run --project Artisan.Checks
```
