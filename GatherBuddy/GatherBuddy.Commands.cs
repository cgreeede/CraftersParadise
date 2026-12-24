using Dalamud.Game.Command;
using Dalamud.Game.Text.SeStringHandling;
using GatherBuddy.Config.Settings;
using GatherBuddy.Crafting;
using GatherBuddy.Enums;
using GatherBuddy.Plugin;
using GatherBuddy.Time;
using System;
using System.Collections.Generic;

namespace GatherBuddy;

public partial class GatherBuddy
{
    public const string IdentifyCommand = "identify";
    public const string GearChangeCommand = "gearchange";
    public const string TeleportCommand = "teleport";
    public const string MapMarkerCommand = "mapmarker";
    public const string AdditionalInfoCommand = "information";
    public const string SetWaymarksCommand = "waymarks";
    public const string AutoCommand = "auto";
    public const string AutoOnCommand = "auto on";
    public const string AutoOffCommand = "auto off";
    public const string FullIdentify = $"/gatherbuddy {IdentifyCommand}";
    public const string FullGearChange = $"/gatherbuddy {GearChangeCommand}";
    public const string FullTeleport = $"/gatherbuddy {TeleportCommand}";
    public const string FullMapMarker = $"/gatherbuddy {MapMarkerCommand}";
    public const string FullAdditionalInfo = $"/gatherbuddy {AdditionalInfoCommand}";
    public const string FullSetWaymarks = $"/gatherbuddy {SetWaymarksCommand}";
    public const string FullAuto = $"/gatherbuddy {AutoCommand}";
    public const string FullAutoOn = $"/gatherbuddy {AutoOnCommand}";
    public const string FullAutoOff = $"/gatherbuddy {AutoOffCommand}";

    private readonly Dictionary<string, CommandInfo> _commands = [];

    private void InitializeCommands()
    {
        _commands["/gatherbuddy"] = new CommandInfo(OnGatherBuddy)
        {
            HelpMessage = "Use to open the GatherBuddy interface.",
            ShowInHelp = false,
        };

        _commands["/gbr"] = new CommandInfo(OnGatherBuddy)
        {
            HelpMessage = "Use to open the GatherBuddy interface. Use /gbr cfg to view or change settings.",
            ShowInHelp = false,
        };

        _commands["/gather"] = new CommandInfo(OnGather)
        {
            HelpMessage = "Mark the nearest node containing the item supplied, teleport to the nearest aetheryte and equip appropriate gear.\n"
              + "You can use 'alarm' to gather the last triggered alarm or 'next' to gather the same item as before, but in the next-best location.",
            ShowInHelp = false,
        };

        _commands["/gatherbtn"] = new CommandInfo(OnGatherBtn)
        {
            HelpMessage =
                "Mark the nearest botanist node containing the item supplied, teleport to the nearest aetheryte and equip appropriate gear.",
            ShowInHelp = false,
        };

        _commands["/gathermin"] = new CommandInfo(OnGatherMin)
        {
            HelpMessage =
                "Mark the nearest miner node containing the item supplied, teleport to the nearest aetheryte and equip appropriate gear.",
            ShowInHelp = false,
        };

        _commands["/gatherfish"] = new CommandInfo(OnGatherFish)
        {
            HelpMessage =
                "Mark the nearest fishing spot containing the fish supplied, teleport to the nearest aetheryte and equip fishing gear.",
            ShowInHelp = false,
        };

        _commands["/gathergroup"] = new CommandInfo(OnGatherGroup)
        {
            HelpMessage = "Teleport to the node of a group corresponding to current time. Use /gathergroup for more details.",
            ShowInHelp = false,
        };

        _commands["/gbc"] = new CommandInfo(OnGatherBuddyShort)
        {
            HelpMessage = "Some quick toggles for config options. Use without argument for help.",
            ShowInHelp = false,
        };

        _commands["/gatherdebug"] = new CommandInfo(OnGatherDebug)
        {
            ShowInHelp = false,
        };

        _commands["/vulcan"] = new CommandInfo(OnVulcan)
        {
            HelpMessage = "Open the Vulcan crafting interface. Use with a list ID/name to jump to that list, or 'craft <recipeId|name> [qty]' to gather the materials and craft it right away. Use 'stoploop' to end a repeating list after its current run.",
            ShowInHelp = false,
        };

        _commands["/vvendor"] = new CommandInfo(OnVendor)
        {
            HelpMessage = "Open the Vulcan Vendors tab. Use 'buylist' to open the Vendor Buy List window.",
            ShowInHelp = false,
        };

        _commands["/vbuylist"] = new CommandInfo(OnVendorBuyList)
        {
            HelpMessage = "Open the Vulcan Vendor Buy List window.",
            ShowInHelp = false,
        };

        _commands["/vulcanmb"] = new CommandInfo(OnVulcanMarketboard)
        {
            HelpMessage = "Open the Vulcan Marketboard tab.",
            ShowInHelp = false,
        };

        _commands["/vcollect"] = new CommandInfo(OnCollectablesWindow)
        {
            HelpMessage = "Open the Collectables turn-in and purchase window.",
            ShowInHelp = false,
        };

        AddForkCommands();

        foreach (var (command, info) in _commands)
        {
            Dalamud.Commands.AddHandler(command, info);
        }
    }

    /// <summary>
    /// Fork addition: the commands shown to users. The original ones above stay registered, but hidden, because macros,
    /// scripts and <see cref="SeFunctions.MacroManager"/> use them.
    /// </summary>
    private void AddForkCommands()
    {
        Add("/cpr", OnGatherBuddy, "Open Crafters Paradise. Use '/cpr auto on' or '/cpr auto off' for auto-gather, or '/cpr cfg' to view or change settings.");
        Add("/cprcraft", OnVulcan, "Open the crafting window. Add a list name or ID to jump to that list.");
        Add("/cprmake", (command, arguments) => OnVulcan(command, $"craft {arguments}"), "Gather the materials for an item and craft it: /cprmake <item name or recipe ID> [quantity]");
        Add("/cprstop", (command, _) => OnVulcan(command, "stoploop"), "End a repeating crafting list after its current run.");
        Add("/cprgather", OnGather, "Go to the nearest node for an item. Use 'alarm' for the last alarm, or 'next' for the next-best location.");
        Add("/cprbtn", OnGatherBtn, "Like /cprgather, but only as a botanist.");
        Add("/cprmin", OnGatherMin, "Like /cprgather, but only as a miner.");
        Add("/cprfish", OnGatherFish, "Go to the nearest fishing spot for a fish.");
        Add("/cprgroup", OnGatherGroup, "Go to the node of a gather group that is up now. Use without a name for details.");
        Add("/cprtoggle", OnGatherBuddyShort, "Quick toggles, such as the gather window and alarms. Use without anything else for the list.");
        Add("/cprvendor", OnVendor, "Open the vendors tab.");
        Add("/cprbuylist", OnVendorBuyList, "Open the vendor buy list.");
        Add("/cprmarket", OnVulcanMarketboard, "Open the market board tab.");
        Add("/cprcollect", OnCollectablesWindow, "Open the collectables turn-in window.");

        void Add(string command, IReadOnlyCommandInfo.HandlerDelegate handler, string help)
            => _commands[command] = new CommandInfo(handler)
            {
                HelpMessage = help,
                ShowInHelp = true,
            };
    }

    private void DisposeCommands()
    {
        foreach (var command in _commands.Keys)
        {
            Dalamud.Commands.RemoveHandler(command);
        }
    }

    private void OnGatherBuddy(string command, string arguments)
    {
        if (arguments.Equals("cfg", StringComparison.OrdinalIgnoreCase) || arguments.StartsWith("cfg ", StringComparison.OrdinalIgnoreCase))
        {
            foreach (var line in ConfigCommand.Run(ConfigStore, arguments[3..]))
            {
                Communicator.Print(line);
            }

            return;
        }

        if (arguments.Equals("vulcan", StringComparison.OrdinalIgnoreCase))
        {
            _vulcanWindow?.Toggle();
            return;
        }

        if (arguments.Equals("unpin", StringComparison.OrdinalIgnoreCase))
        {
            foreach (var window in WindowSystem.Windows)
            {
                window.IsPinned = false;
            }

            Communicator.Print("Disabled pinning on all GatherBuddy windows.");
            return;
        }

        if (arguments.Equals("unclick", StringComparison.OrdinalIgnoreCase))
        {
            foreach (var window in WindowSystem.Windows)
            {
                window.IsClickthrough = false;
            }

            Communicator.Print("Disabled clickthrough on all GatherBuddy windows.");
            return;
        }

        if (!Executor.DoCommand(arguments))
        {
            Interface.Toggle();
        }
    }

    private void OnGather(string command, string arguments)
    {
        if (arguments.Length == 0)
        {
            Communicator.NoItemName(command, "item");
        }
        else
        {
            Executor.GatherItemByName(arguments);
        }
    }

    private void OnGatherBtn(string command, string arguments)
    {
        if (arguments.Length == 0)
        {
            Communicator.NoItemName(command, "item");
        }
        else
        {
            Executor.GatherItemByName(arguments, GatheringType.Botanist);
        }
    }

    private void OnGatherMin(string command, string arguments)
    {
        if (arguments.Length == 0)
        {
            Communicator.NoItemName(command, "item");
        }
        else
        {
            Executor.GatherItemByName(arguments, GatheringType.Miner);
        }
    }

    private void OnGatherFish(string command, string arguments)
    {
        if (arguments.Length == 0)
        {
            Communicator.NoItemName(command, "fish");
        }
        else
        {
            Executor.GatherFishByName(arguments);
        }
    }

    private void OnGatherGroup(string command, string arguments)
    {
        if (arguments.Length == 0)
        {
            Communicator.Print(GatherGroupManager.CreateHelp());
            return;
        }

        var argumentParts = arguments.Split();
        var minute = (Time.EorzeaMinuteOfDay + (argumentParts.Length < 2 ? 0 : int.TryParse(argumentParts[1], out var offset) ? offset : 0))
          % RealTime.MinutesPerDay;
        if (!GatherGroupManager.TryGetValue(argumentParts[0], out var group))
        {
            Communicator.NoGatherGroup(argumentParts[0]);
            return;
        }

        var node = group.CurrentNode((uint)minute);
        if (node == null)
        {
            Communicator.NoGatherGroupItem(argumentParts[0], minute);
        }
        else
        {
            if (node.Annotation.Length > 0)
            {
                Communicator.Print(node.Annotation);
            }

            if (node.PreferLocation == null)
            {
                Executor.GatherItem(node.Item);
            }
            else
            {
                Executor.GatherLocation(node.PreferLocation);
            }
        }
    }

    private void OnGatherBuddyShort(string command, string arguments)
    {
        switch (arguments.ToLowerInvariant())
        {
            case "window":
            Config.ShowGatherWindow = !Config.ShowGatherWindow;
            break;
            case "alarm":
            if (Config.AlarmsEnabled)
            {
                AlarmManager.Disable();
            }
            else
            {
                AlarmManager.Enable();
            }

            break;
            case "spear":
            Config.ShowSpearfishHelper = !Config.ShowSpearfishHelper;
            break;
            case "fish":
            Config.ShowFishTimer = !Config.ShowFishTimer;
            break;
            case "edit":
            if (!Config.FishTimerEdit)
            {
                Config.ShowFishTimer = true;
                Config.FishTimerEdit = true;
            }
            else
            {
                Config.FishTimerEdit = false;
            }

            break;
            case "unlock":
            Config.MainWindowLockResize = false;
            break;
            case "collect":
            CollectableManager.Start();
            return;
            case "collectstop":
            CollectableManager.Stop();
            return;
            default:
            var shortHelpString = new SeStringBuilder().AddText("Use ").AddColoredText(command, Config.SeColorCommands)
                .AddText(" with one of the following arguments:\n")
                .AddColoredText("        window", Config.SeColorArguments).AddText(" - Toggle the Gather Window on or off.\n")
                .AddColoredText("        alarm", Config.SeColorArguments).AddText(" - Toggle Alarms on or off.\n")
                .AddColoredText("        spear", Config.SeColorArguments).AddText(" - Toggle the Spearfishing Helper on or off.\n")
                .AddColoredText("        fish", Config.SeColorArguments).AddText(" - Toggle the Fish Timer window on or off.\n")
                .AddColoredText("        edit", Config.SeColorArguments).AddText(" - Toggle edit mode for the fish timer.\n")
                .AddColoredText("        unlock", Config.SeColorArguments).AddText(" - Unlock the main window size.")
                .BuiltString;
            Communicator.Print(shortHelpString);
            return;
        }

        Config.Save();
    }

    private void OnVulcan(string command, string arguments)
    {
        var trimmed = arguments.Trim();
        if (trimmed.Length == 0)
        {
            _vulcanWindow?.Toggle();
            return;
        }

        var parts = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts[0].Equals("craft", StringComparison.OrdinalIgnoreCase))
        {
            OnVulcanCraft(parts);
            return;
        }

        if (trimmed.Equals("stoploop", StringComparison.OrdinalIgnoreCase))
        {
            if (!CraftingListRepeater.Cancel("no more runs will be started."))
            {
                Communicator.Print("No crafting list is repeating.");
            }

            return;
        }

        _vulcanWindow?.OpenToList(trimmed);
    }

    private void OnVendor(string command, string arguments)
    {
        if (arguments.Trim().Equals("buylist", StringComparison.OrdinalIgnoreCase))
        {
            _vendorBuyListWindow?.Open();
            return;
        }

        _vulcanWindow?.OpenToVendors();
    }

    private void OnVendorBuyList(string command, string arguments)
        => _vendorBuyListWindow?.Open();

    private void OnVulcanMarketboard(string command, string arguments)
        => _vulcanWindow?.OpenToMarketboard();

    private void OnCollectablesWindow(string command, string arguments)
        => CollectablesWindow?.Open();

    private void OnVulcanCraft(string[] parts)
    {
        if (parts.Length < 2)
        {
            Communicator.Print("Usage: /cprmake <item name or recipe ID> [quantity]");
            return;
        }

        var rest = parts[1..];
        var quantity = 1;
        string recipeArg;

        if (rest.Length >= 2 && int.TryParse(rest[^1], out var qty) && qty > 0)
        {
            quantity = qty;
            recipeArg = string.Join(" ", rest[..^1]);
        }
        else
        {
            recipeArg = string.Join(" ", rest);
        }

        Lumina.Excel.Sheets.Recipe? recipe = null;
        if (uint.TryParse(recipeArg, out var recipeId))
        {
            recipe = RecipeManager.GetRecipe(recipeId);
            if (recipe == null)
            {
                Communicator.Print($"No recipe found with ID {recipeId}.");
                return;
            }
        }
        else
        {
            var matches = RecipeManager.FindByItemName(recipeArg);
            if (matches.Count == 0)
            {
                Communicator.Print($"No recipe found matching '{recipeArg}'.");
                return;
            }

            if (matches.Count > 1)
            {
                Communicator.Print($"Multiple recipes match '{recipeArg}'. Use the recipe ID:");
                var classJobSheet = Dalamud.GameData.GetExcelSheet<Lumina.Excel.Sheets.ClassJob>();
                foreach (var m in matches)
                {
                    var jobAbbr = classJobSheet?.GetRow(m.CraftType.RowId + 8).Abbreviation.ExtractText() ?? "??";
                    Communicator.Print($"  {m.ItemResult.Value.Name.ExtractText()} [{jobAbbr}] - ID: {m.RowId}");
                }
                return;
            }

            recipe = matches[0];
        }

        var itemName = recipe.Value.ItemResult.Value.Name.ExtractText();
        var tempList = new CraftingListDefinition
        {
            ID = -1,
            Name = $"Command: {itemName} x{quantity}",
        };
        tempList.Recipes.Add(new CraftingListItem(recipe.Value.RowId, quantity));

        GatherBuddy.Log.Information($"[Commands] /vulcan craft: {itemName} x{quantity} (recipe {recipe.Value.RowId})");
        Communicator.Print($"Starting: {itemName} x{quantity}");
        Gui.VulcanWindow.StartCraftingList(tempList);
    }

    private static void OnGatherDebug(string command, string arguments)
    {
        var parts = arguments.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var subcommand = parts.Length > 0 ? parts[0].ToLowerInvariant() : "";

        Communicator.Print($"[Debug] Subcommand: '{subcommand}', Args: '{arguments}'");

        switch (subcommand)
        {
            case "findrecipe":
            if (parts.Length < 2)
            {
                Communicator.Print("Usage: /gatherdebug findrecipe <itemName>\n" +
                    "Example: /gatherdebug findrecipe Rarefied Sykon");
                return;
            }

            var searchName = string.Join(" ", parts, 1, parts.Length - 1);
            var recipeSheet = Dalamud.GameData.GetExcelSheet<Lumina.Excel.Sheets.Recipe>();
            if (recipeSheet == null)
            {
                Communicator.Print("Failed to load recipe sheet");
                return;
            }

            var matches = new List<Lumina.Excel.Sheets.Recipe>(10);
            foreach (var candidate in recipeSheet)
            {
                if (!candidate.ItemResult.Value.Name.ExtractText().Contains(searchName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                matches.Add(candidate);
                if (matches.Count == 10)
                {
                    break;
                }
            }

            if (matches.Count == 0)
            {
                Communicator.Print($"No recipes found matching '{searchName}'");
            }
            else
            {
                Communicator.Print($"Found {matches.Count} recipe(s) matching '{searchName}':");
                foreach (var recipe in matches)
                {
                    var itemName = recipe.ItemResult.Value.Name.ExtractText();
                    Communicator.Print($"  {itemName} - Recipe ID: {recipe.RowId}");
                }
            }
            return;

            case "recipenote":
            if (parts.Length < 3)
            {
                Communicator.Print("Usage: /gatherdebug recipenote <ingredientIndex> <clickCount> [hq] [open|recipeId]\n" +
                    "Example: /gatherdebug recipenote 0 5 hq       (click ingredient 0, 5 times HQ)\n" +
                    "Example: /gatherdebug recipenote 0 5 hq open  (open Recipe Note, then click)\n" +
                    "Example: /gatherdebug recipenote 0 5 hq 30503 (open recipe 30503, then click)");
                return;
            }

            if (!uint.TryParse(parts[1], out var index))
            {
                Communicator.Print($"Invalid ingredient index: {parts[1]}");
                return;
            }

            if (!int.TryParse(parts[2], out var count))
            {
                Communicator.Print($"Invalid click count: {parts[2]}");
                return;
            }

            var isHQ = parts.Length > 3 && parts[3].Equals("hq", StringComparison.OrdinalIgnoreCase);
            var autoOpen = Array.Exists(parts, p => p.Equals("open", StringComparison.OrdinalIgnoreCase));

            uint recipeId = 0;
            // Check if last arg is a recipe ID (number > 1000)
            if (parts.Length > 3)
            {
                var lastArg = parts[^1];
                if (uint.TryParse(lastArg, out var id) && id > 1000)
                {
                    recipeId = id;
                    autoOpen = true; // Implies open
                }
            }

            Crafting.CraftingGameInterop.DebugClickRecipeNote(index, count, isHQ, autoOpen, recipeId);
            return;

            case "wary":
            Dalamud.ToastGui.ShowQuest("The fish have become wary of your presence. It might be time to shift your position...");
            Communicator.Print("Debug: Triggered 'wary' quest toast [EN] (ID 5517)");
            break;
            case "amiss":
            Dalamud.ToastGui.ShowQuest("The fish sense something amiss. Perhaps it is time to try another location.");
            Communicator.Print("Debug: Triggered 'amiss' quest toast [EN] (ID 3516)");
            break;
            case "wary-de":
            Dalamud.ToastGui.ShowQuest("Die Fische in der Umgebung sind auf dich aufmerksam geworden. Besser, du wechselst den Ort ...");
            Communicator.Print("Debug: Triggered 'wary' quest toast [DE] (ID 5517)");
            break;
            case "amiss-de":
            Dalamud.ToastGui.ShowQuest("Die Fische sind misstrauisch und kommen keinen Ilm näher. Versuch es lieber an einer anderen Stelle.");
            Communicator.Print("Debug: Triggered 'amiss' quest toast [DE] (ID 3516)");
            break;
            case "wary-fr":
            Dalamud.ToastGui.ShowQuest("Les poissons des environs commencent à se méfier de vous. Il est temps d'aller voir ailleurs...");
            Communicator.Print("Debug: Triggered 'wary' quest toast [FR] (ID 5517)");
            break;
            case "amiss-fr":
            Dalamud.ToastGui.ShowQuest("Les poissons sont devenus méfiants. Vous devriez aller pêcher dans un autre endroit.");
            Communicator.Print("Debug: Triggered 'amiss' quest toast [FR] (ID 3516)");
            break;
            case "wary-jp":
            Dalamud.ToastGui.ShowQuest("周辺の魚が警戒し始めている。そろそろ移動した方が良さそうだ……");
            Communicator.Print("Debug: Triggered 'wary' quest toast [JP] (ID 5517)");
            break;
            case "amiss-jp":
            Dalamud.ToastGui.ShowQuest("魚たちに警戒されてしまったようだ……。少し場所を変えたほうがいいだろう。");
            Communicator.Print("Debug: Triggered 'amiss' quest toast [JP] (ID 3516)");
            break;
            case "repair":
            Communicator.Print("[Debug] Forcing repair mode for testing...");
            Crafting.CraftingGatherBridge.TestRepairSystem();
            break;
            case "repairstop":
            Communicator.Print("[Debug] Stopping repair test...");
            Crafting.CraftingGatherBridge.StopQueue();
            Crafting.CraftingTasks.StopNavigation();
            break;
            case "repairnpcs":
            var repairNPCs = Crafting.RepairNPCHelper.RepairNPCs;
            if (repairNPCs.Count == 0)
            {
                Communicator.Print("[Debug] No repair NPCs found. Run /gatherdebug repairpopulate first.");
            }
            else
            {
                Communicator.Print($"[Debug] Found {repairNPCs.Count} repair NPCs:");
                for (var npcIndex = 0; npcIndex < repairNPCs.Count && npcIndex < 10; npcIndex++)
                {
                    var npc = repairNPCs[npcIndex];
                    var territorySheet = Dalamud.GameData.GetExcelSheet<Lumina.Excel.Sheets.TerritoryType>();
                    var territory = territorySheet?.GetRow(npc.TerritoryType);
                    var placeName = territory?.PlaceName.ValueNullable?.Name.ExtractText() ?? "Unknown";
                    Communicator.Print($"  {npc.Name} - {placeName} ({npc.TerritoryType})");
                }
                if (repairNPCs.Count > 10)
                {
                    Communicator.Print($"  ... and {repairNPCs.Count - 10} more");
                }
            }
            break;
            case "repairpopulate":
            Communicator.Print("[Debug] Populating repair NPCs (this may take a moment)...");
            System.Threading.Tasks.Task.Run(() =>
            {
                try
                {
                    Crafting.RepairNPCHelper.PopulateRepairNPCs();
                    Communicator.Print($"[Debug] Populated {Crafting.RepairNPCHelper.RepairNPCs.Count} repair NPCs");
                }
                catch (Exception ex)
                {
                    Communicator.Print($"[Debug] Error: {ex.Message}");
                }
            });
            break;
            default:
            DebugMode = !DebugMode;
            break;
        }
    }
}
