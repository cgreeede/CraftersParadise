# Crafters Paradise: changes from GatherBuddy Reborn

Unofficial fork of FFXIV-CombatReborn/GatherBuddyReborn 7.5.8.30 (commit cde1b8f). Not supported by the Combat Reborn team.
Original licenses still apply: see LICENSE and GatherBuddy/Vulcan/NOTICE.md.

Changes (2026-12-24):
- New: GatherBuddy/Crafting/CraftingListRepeater.cs, which runs a Vulcan crafting list several times.
- CraftingListDefinition.cs: Repeat and RepeatCount list options.
- CraftingListEditor.cs: "Repeat list" switch and "Total runs" under Queue options.
- CraftingStatusWindow.cs: run counter and "Finish after this run" button.
- GatherBuddy.Commands.cs: /vulcan stoploop.
- GatherBuddy.cs, CraftingGatherBridge.cs, VulcanWindow.CraftingListsTab.Actions.cs: hooks for the above.
- Renamed to Crafters Paradise (internal name CraftersParadise). The IPC prefix is still GatherBuddyReborn.
- New: GatherBuddy/Plugin/UpstreamSettingsImport.cs, which copies GatherBuddy Reborn's settings on first launch.
- Refuses to load while GatherBuddy Reborn is enabled.
- Discord buttons replaced with a link to this repository's issues.
- Web requests identify themselves as CraftersParadise.
- README replaced; manifest.json replaced by repo.json.
- 1.0.2: /cpr commands added (they were /cp in 1.0.1). The original commands still work but are hidden from the help list.
- 1.1.0: "Craft at" list option (CraftLocation.cs), which travels with Lifestream before crafting and repairs at a mender in that place.
  Changed for it: CraftingQueueProcessor.cs, RepairManager.cs, CraftingListEditor.cs, CraftingListDefinition.cs, AutoGather.cs, IpcSubscribers.cs.
- 1.2.0: "Buy missing items from vendors" list option with a gil limit (VendorRestock.cs).
  Changed for it: CraftingQueueProcessor.cs, VendorBuyListManager.cs, CraftingListEditor.cs, CraftingListDefinition.cs, CraftingStatusWindow.cs, GatherBuddy.cs.
