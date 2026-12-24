using Dalamud.Game.ClientState.Conditions;
using FFXIVClientStructs.FFXIV.Client.Game;
using GatherBuddy.Plugin;
using Lumina.Excel.Sheets;
using System;
using System.Collections.Generic;

namespace GatherBuddy.Crafting;

/// <summary>
/// Fork addition: runs a Vulcan crafting list several times in a row. Each pass builds a fresh plan, so the materials
/// used up by the previous pass are gathered again before the next one is crafted.
/// All members are used from the framework thread only.
/// </summary>
public static class CraftingListRepeater
{
    public const int MinRuns = 2;
    public const int MaxRuns = 99;
    public const int MinFreeBagSlots = 5;

    private static readonly TimeSpan DelayBetweenRuns = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan ReadyTimeout = TimeSpan.FromSeconds(120);

    private static CraftingListDefinition? _list;
    private static CraftingQueueProcessor? _processor;
    private static readonly HashSet<uint> _finalRecipeIds = [];
    private static readonly HashSet<uint> _userSkippedRecipeIds = [];
    private static int _currentRun;
    private static int _totalRuns;
    private static int _finalCraftsThisRun;
    private static bool _waitingForNextRun;
    private static DateTime _endedAt;

    static CraftingListRepeater()
        => CraftingGatherBridge.QueueEnding += OnQueueEnding;

    public static bool Active
        => _list != null;

    public static int CurrentRun
        => _currentRun;

    public static int TotalRuns
        => _totalRuns;

    /// <summary> Called right after a list was started by the user. </summary>
    public static void Begin(CraftingListDefinition list)
    {
        Clear();
        if (!list.Repeat || CraftingGatherBridge.ActiveQueueProcessor is not { } processor)
        {
            return;
        }

        _list = list.CreateRetainerPlanningSnapshot();
        // Finished items from the previous pass are still in the bags, so later passes must not count them.
        _list.SkipFinalIfEnough = false;
        // An ephemeral list is deleted after its first pass; later passes only use the snapshot.
        _list.Ephemeral = false;
        _totalRuns = Math.Clamp(list.RepeatCount, MinRuns, MaxRuns);
        _currentRun = 1;
        foreach (var recipe in _list.Recipes)
        {
            _finalRecipeIds.Add(recipe.RecipeId);
        }

        Track(processor);
        Communicator.Print($"Repeating '{_list.Name}': run 1 of {_totalRuns}. Use /vulcan stoploop to finish after the current run.");
    }

    /// <summary> Forget the remaining runs. A pass that is already running is left alone. </summary>
    public static bool Cancel(string reason)
    {
        if (_list == null)
        {
            return false;
        }

        GatherBuddy.Log.Information($"[CraftingListRepeater] Ended after run {_currentRun} of {_totalRuns}: {reason}");
        Communicator.Print($"Repeat for '{_list.Name}' ended at run {_currentRun} of {_totalRuns}: {reason}");
        Clear();
        return true;
    }

    public static void OnCraftFinished(Recipe? recipe, bool cancelled)
    {
        if (_list != null && !cancelled && (recipe == null || _finalRecipeIds.Contains(recipe.Value.RowId)))
        {
            _finalCraftsThisRun++;
        }
    }

    public static void Update()
    {
        if (_list == null)
        {
            return;
        }

        if (!_waitingForNextRun)
        {
            if (!ReferenceEquals(CraftingGatherBridge.ActiveQueueProcessor, _processor))
            {
                Cancel("the crafting list was replaced or closed.");
            }

            return;
        }

        if (CraftingGatherBridge.IsQueueActive || GatherBuddy.AutoGather?.Enabled == true)
        {
            Cancel("something else was started.");
            return;
        }

        var waited = DateTime.UtcNow - _endedAt;
        if (waited < DelayBetweenRuns)
        {
            return;
        }

        if (!IsReady())
        {
            if (waited > ReadyTimeout)
            {
                Cancel("your character was not ready to start the next run.");
            }

            return;
        }

        StartNextRun();
    }

    private static void OnQueueEnding(CraftingQueueProcessor processor, bool stopped)
    {
        if (_list == null || !ReferenceEquals(processor, _processor))
        {
            return;
        }

        if (stopped)
        {
            Cancel("the list was stopped.");
        }
        else if (processor.CurrentQueueIndex < processor.QueueCount)
        {
            Cancel("a craft was cancelled.");
        }
        else if (FindSkippedItem(processor) is { } skipped)
        {
            Cancel($"materials for {skipped} were missing.");
        }
        else if (_finalCraftsThisRun == 0)
        {
            Cancel("nothing on the list was crafted.");
        }
        else if (_currentRun >= _totalRuns)
        {
            Cancel("all runs are done.");
        }
        else if (GetFreeBagSlots() < MinFreeBagSlots)
        {
            Cancel($"fewer than {MinFreeBagSlots} bag slots are free.");
        }
        else
        {
            _processor = null;
            _waitingForNextRun = true;
            _endedAt = DateTime.UtcNow;
        }
    }

    private static void StartNextRun()
    {
        var list = _list!;
        try
        {
            var plan = CraftingExecutionPlan.Create(list);
            if (plan.QueueView.Count == 0)
            {
                Cancel("there was nothing left to craft.");
                return;
            }

            CraftingGatherBridge.StartQueueCraftAndGather(plan, list.Consumables);
            if (CraftingGatherBridge.ActiveQueueProcessor is not { } processor)
            {
                Cancel("the next run did not start.");
                return;
            }

            _currentRun++;
            Track(processor);
            Communicator.Print($"Repeating '{list.Name}': run {_currentRun} of {_totalRuns}.");
        }
        catch (Exception ex)
        {
            GatherBuddy.Log.Error($"[CraftingListRepeater] Could not start the next run: {ex}");
            Cancel("the next run could not be started, see /xllog.");
        }
    }

    private static void Track(CraftingQueueProcessor processor)
    {
        _processor = processor;
        _waitingForNextRun = false;
        _finalCraftsThisRun = 0;
        _userSkippedRecipeIds.Clear();
        foreach (var item in processor.Queue)
        {
            if (item.Options.Skipping)
            {
                _userSkippedRecipeIds.Add(item.RecipeId);
            }
        }
    }

    /// <summary> Vulcan marks a recipe as skipped when its materials are still missing after a retry. </summary>
    private static string? FindSkippedItem(CraftingQueueProcessor processor)
    {
        foreach (var item in processor.Queue)
        {
            if (item.Options.Skipping && !_userSkippedRecipeIds.Contains(item.RecipeId))
            {
                return RecipeManager.GetRecipe(item.RecipeId)?.ItemResult.Value.Name.ExtractText() ?? $"recipe {item.RecipeId}";
            }
        }

        return null;
    }

    private static bool IsReady()
        => Dalamud.ClientState.IsLoggedIn
         && !Dalamud.Conditions[ConditionFlag.BetweenAreas]
         && !Dalamud.Conditions[ConditionFlag.BetweenAreas51]
         && !Dalamud.Conditions[ConditionFlag.Casting]
         && !Dalamud.Conditions[ConditionFlag.InCombat]
         && !Dalamud.Conditions[ConditionFlag.Unconscious]
         && !Dalamud.Conditions[ConditionFlag.Crafting]
         && !Dalamud.Conditions[ConditionFlag.PreparingToCraft]
         && !(Lifestream.Enabled && Lifestream.IsBusy());

    private static unsafe int GetFreeBagSlots()
    {
        var inventory = InventoryManager.Instance();
        return inventory == null ? 0 : (int)inventory->GetEmptySlotsInBag();
    }

    private static void Clear()
    {
        _list = null;
        _processor = null;
        _waitingForNextRun = false;
        _currentRun = 0;
        _totalRuns = 0;
        _finalCraftsThisRun = 0;
        _finalRecipeIds.Clear();
        _userSkippedRecipeIds.Clear();
    }
}
