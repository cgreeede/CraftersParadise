using GatherBuddy.Plugin;
using GatherBuddy.Vulcan.Vendors;
using System;
using System.Collections.Generic;

namespace GatherBuddy.Crafting;

/// <summary>
/// Fork addition: buys the materials of a crafting list that can't be gathered but are sold for gil, using a temporary
/// vendor buy list. Only ever spends gil, and nothing at all when the purchase would cost more than the list's limit.
/// </summary>
public sealed class VendorRestock(IReadOnlyDictionary<uint, int> materials, int gilLimit)
{
    public enum Result
    {
        Done,
        Working,
        Failed,
    }

    private static readonly TimeSpan ReadyTimeout = TimeSpan.FromSeconds(120);
    private static readonly TimeSpan BuyTimeout = TimeSpan.FromMinutes(20);

    private static readonly HashSet<Guid> FinishedLists = [];

    private DateTime _since = DateTime.UtcNow;
    private Guid? _listId;

    public string FailReason { get; private set; } = string.Empty;

    public Result Update()
    {
        var manager = GatherBuddy.VendorBuyListManager;
        var elapsed = DateTime.UtcNow - _since;
        if (_listId is { } listId)
        {
            if (manager.IsBusy)
            {
                if (elapsed <= BuyTimeout)
                {
                    return Result.Working;
                }

                Stop();
                return Fail("Buying took too long");
            }

            var missing = DescribeRemaining(listId);
            Release();
            return missing.Length == 0 ? Result.Done : Fail($"Could not buy {missing}");
        }

        var needed = FindMissing();
        if (needed.Count == 0)
        {
            return Result.Done;
        }

        // Asking for an item also starts loading the vendor data.
        VendorBuyListManager.CanAddSupportedItem(needed[0].ItemId);
        if (!VendorShopResolver.IsInitialized || !VendorNpcLocationCache.IsInitialized)
        {
            return elapsed > ReadyTimeout ? Fail("The vendor data did not load") : Result.Working;
        }

        var purchases = new List<(VendorShopEntry Entry, VendorNpc Vendor, uint Target)>();
        var cost = 0L;
        foreach (var (itemId, total, missing) in needed)
        {
            // Items that nobody sells for gil are left to the normal handling of missing materials.
            if (VendorBuyListManager.TryResolveGilEntry(itemId, out var entry, out var vendor))
            {
                purchases.Add((entry, vendor, total));
                cost += (long)entry.Cost * missing;
            }
        }

        if (purchases.Count == 0)
        {
            return Result.Done;
        }

        if (!VendorAutomationRequirements.IsAvailable)
        {
            return Fail("Buying from vendors needs Allagan Tools or Allagan Item Search");
        }

        if (cost > gilLimit)
        {
            return Fail($"The vendor items cost {cost:N0} gil, more than the list's limit of {gilLimit:N0}");
        }

        var gil = GetGil();
        if (cost > gil)
        {
            return Fail($"The vendor items cost {cost:N0} gil and you have {gil:N0}");
        }

        if (manager.IsBusy || !CraftLocationTraveler.IsReady() || Lifestream.Enabled && Lifestream.IsBusy())
        {
            return elapsed > ReadyTimeout ? Fail("Your character was not free to go shopping") : Result.Working;
        }

        // Lists with this prefix that are left over after a crash are removed when the plugin loads.
        var list = manager.CreateList($"{AutomationIpc.OwnedListPrefix}Crafting materials", setActive: false);
        _listId = list.Id;
        _since = DateTime.UtcNow;
        foreach (var (entry, vendor, target) in purchases)
        {
            manager.TryAddTarget(list.Id, entry, vendor, target, openWindow: false);
        }

        var result = manager.Start(list.Id);
        if (result is not (VendorBuyListManager.StartResult.Started or VendorBuyListManager.StartResult.WaitingForPreviousInteraction))
        {
            var status = manager.StatusText;
            Release();
            return Fail($"Shopping did not start: {status.TrimEnd('.')}");
        }

        Communicator.Print($"Buying {(purchases.Count == 1 ? purchases[0].Entry.ItemName : $"{purchases.Count} kinds of materials")} for about {cost:N0} gil.");
        return Result.Working;
    }

    public void Stop()
    {
        if (_listId == null)
        {
            return;
        }

        GatherBuddy.VendorBuyListManager.Stop();
        Release();
    }

    /// <summary> Removes temporary lists. They can't be deleted while the vendor window is still closing. </summary>
    public static void CleanUp()
    {
        if (FinishedLists.Count == 0 || GatherBuddy.VendorBuyListManager is not { IsBusy: false } manager)
        {
            return;
        }

        foreach (var listId in FinishedLists)
        {
            manager.DeleteList(listId);
        }

        FinishedLists.Clear();
    }

    private void Release()
    {
        if (_listId is { } listId)
        {
            FinishedLists.Add(listId);
            _listId = null;
        }
    }

    private Result Fail(string reason)
    {
        FailReason = reason;
        return Result.Failed;
    }

    /// <summary> Missing materials that can't be gathered or fished. Those are the job of the gathering step. </summary>
    private List<(uint ItemId, uint Total, uint Missing)> FindMissing()
    {
        var result = new List<(uint, uint, uint)>();
        foreach (var (itemId, total) in materials)
        {
            if (total <= 0 || GatherBuddy.GameData.Gatherables.ContainsKey(itemId) || GatherBuddy.GameData.Fishes.ContainsKey(itemId))
            {
                continue;
            }

            var have = Math.Max(0, VendorBuyListManager.GetCurrentInventoryAndArmoryCount(itemId));
            if (have < total)
            {
                result.Add((itemId, (uint)total, (uint)(total - have)));
            }
        }

        return result;
    }

    private static string DescribeRemaining(Guid listId)
    {
        var names = new List<string>();
        foreach (var entry in VendorBuyListManager.GetList(listId)?.Entries ?? [])
        {
            var remaining = VendorBuyListManager.GetRemainingQuantity(entry);
            if (remaining > 0)
            {
                names.Add($"{remaining} {entry.ItemName}");
            }
        }

        return string.Join(", ", names);
    }

    private static unsafe long GetGil()
    {
        var inventory = FFXIVClientStructs.FFXIV.Client.Game.InventoryManager.Instance();
        return inventory == null ? 0 : inventory->GetInventoryItemCount(VendorShopResolver.GilCurrencyItemId);
    }
}
