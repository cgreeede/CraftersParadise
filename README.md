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

1. Type `/cprcraft` and open a list.
2. Under **Queue options**, turn on **Repeat list** and set **Total runs** (2 to 99).
3. Start the list as usual.

**Finish after this run** in the status window, or `/cprstop`, ends the loop after the current run. **Stop** ends it right away.

The loop also ends when materials are missing, a craft is cancelled, nothing on the list was crafted, fewer than 5 bag slots are free
between runs, or something else is started.

## Buy materials from vendors

Under **Queue options**, turn on **Buy missing items from vendors** and set a **Gil limit per run**. After gathering, materials that can't be
gathered but are sold for gil are bought before crafting. If they would cost more than the limit, nothing is bought and the list pauses.
Needs Allagan Tools or Allagan Item Search. Other currencies are never spent.

## Choose where to craft

With [Lifestream](https://github.com/NightmareXIV/Lifestream) installed, open a list and set **Craft at** under **Queue options**: your
apartment, your house, your free company house, a shared house or an inn room. After gathering, you go there before crafting starts.

If a mender or an Allagan repair node is in the room, repairs are done there when **Enable repair** and **Prioritize NPC repair** are on in
the crafting settings. Place it close to the entrance. If it can't be reached, the usual repair options are used instead.

## Commands

| Command | What it does |
|---|---|
| `/cpr` | Main window. Also `/cpr auto on`, `/cpr auto off`, `/cpr cfg` |
| `/cprcraft` | Crafting window, or a list: `/cprcraft My List` |
| `/cprmake` | Gather for and craft an item: `/cprmake Maple Lumber 5` |
| `/cprstop` | End a repeating list after its current run |
| `/cprgather` | Go to a node for an item |
| `/cprbtn`, `/cprmin`, `/cprfish` | Same, as botanist, miner or fisher |
| `/cprgroup` | Go to the current node of a gather group |
| `/cprtoggle` | Quick toggles |
| `/cprvendor`, `/cprbuylist`, `/cprmarket`, `/cprcollect` | Vendors, buy list, market board, collectables |

The GatherBuddy Reborn commands and IPC names still work, so existing macros and scripts don't need changes.

## Risk

Automation breaks the FFXIV terms of service and can get your account banned. Use it at your own risk.

## Build

With the .NET 10 SDK, XIVLauncher and Dalamud installed: `dotnet build GatherBuddy/GatherBuddy.csproj -c Release`

## License

Apache 2.0, see [LICENSE](LICENSE). Parts of Vulcan are under the BSD 3-Clause License, see [NOTICE](GatherBuddy/Vulcan/NOTICE.md).
Changes from the original are listed in [FORK_CHANGES.md](FORK_CHANGES.md).
