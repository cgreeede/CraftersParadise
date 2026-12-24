# Crafters Paradise

A Dalamud plugin (API 15) for Final Fantasy XIV that gathers materials, crafts your list, then does it again.

This is an **unofficial fork** of [GatherBuddy Reborn](https://github.com/FFXIV-CombatReborn/GatherBuddyReborn) 7.5.8.30 by The Combat
Reborn Team. They made nearly all of it. This fork adds repeating crafting lists. The Combat Reborn Team doesn't support it, so please
[report problems here](https://github.com/cgreeede/CraftersParadise/issues), not to them.

## Install

1. In `/xlplugins`, disable **GatherBuddy Reborn** and **Artisan**. Vulcan can't craft while Artisan is loaded.
2. Type `/xlsettings` and open **Experimental**.
3. Under **Custom Plugin Repositories**, paste this link, press **+**, then save:

       https://raw.githubusercontent.com/cgreeede/CraftersParadise/main/repo.json

4. In `/xlplugins`, search for **Crafters Paradise** and install it.

You also need [vnavmesh](https://github.com/awgil/ffxiv_navmesh) or NavReborn for automatic pathing. Lifestream is optional, for going home
to craft.

On first launch it copies your GatherBuddy Reborn settings and lists. The originals are not changed, and later changes are not shared.

## Repeat a crafting list

1. Type `/cpcraft` and open a list.
2. Under **Queue options**, turn on **Repeat list** and set **Total runs** (2 to 99).
3. Start the list as usual.

**Finish after this run** in the status window, or `/cpstop`, ends the loop after the current run. **Stop** ends it right away.

The loop also ends when materials are missing, a craft is cancelled, nothing on the list was crafted, fewer than 5 bag slots are free
between runs, or something else is started.

## Commands

| Command | What it does |
|---|---|
| `/cp` | Main window. Also `/cp auto on`, `/cp auto off`, `/cp cfg` |
| `/cpcraft` | Crafting window, or a list: `/cpcraft My List` |
| `/cpmake` | Gather for and craft an item: `/cpmake Maple Lumber 5` |
| `/cpstop` | End a repeating list after its current run |
| `/cpgather` | Go to a node for an item |
| `/cpbtn`, `/cpmin`, `/cpfish` | Same, as botanist, miner or fisher |
| `/cpgroup` | Go to the current node of a gather group |
| `/cptoggle` | Quick toggles |
| `/cpvendor`, `/cpbuylist`, `/cpmarket`, `/cpcollect` | Vendors, buy list, market board, collectables |

The GatherBuddy Reborn commands and IPC names still work, so existing macros and scripts don't need changes.

## Risk

Automation breaks the FFXIV terms of service and can get your account banned. Use it at your own risk.

## Build

With the .NET 10 SDK, XIVLauncher and Dalamud installed: `dotnet build GatherBuddy/GatherBuddy.csproj -c Release`

## License

Apache 2.0, see [LICENSE](LICENSE). Parts of Vulcan are under the BSD 3-Clause License, see [NOTICE](GatherBuddy/Vulcan/NOTICE.md).
Changes from the original are listed in [FORK_CHANGES.md](FORK_CHANGES.md).
