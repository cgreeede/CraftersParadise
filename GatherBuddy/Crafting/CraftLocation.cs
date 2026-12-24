using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Types;
using GatherBuddy.Automation;
using GatherBuddy.Plugin;
using Lumina.Excel.Sheets;
using System;
using System.Numerics;

namespace GatherBuddy.Crafting;

/// <summary> Fork addition: where a crafting list is crafted. Saved with the list, so do not renumber. </summary>
public enum CraftLocation
{
    WhereGatheringEnds = 0,
    Apartment = 1,
    PrivateHouse = 2,
    FreeCompanyHouse = 3,
    SharedHouse = 4,
    Inn = 5,
}

public static class CraftLocations
{
    private const uint HousingWardUse = 13;
    private const uint HousingInteriorUse = 14;
    private const uint InnUse = 2;

    public static readonly CraftLocation[] All = Enum.GetValues<CraftLocation>();

    public static string Label(CraftLocation location)
        => location switch
        {
            CraftLocation.Apartment => "My apartment",
            CraftLocation.PrivateHouse => "My house",
            CraftLocation.FreeCompanyHouse => "Free company house",
            CraftLocation.SharedHouse => "Shared house",
            CraftLocation.Inn => "Inn room",
            _ => "Where gathering ends",
        };

    public static void Travel(CraftLocation location)
    {
        switch (location)
        {
            case CraftLocation.Apartment when Lifestream.EnterApartment != null:
            // Goes inside even if Lifestream is set to stop at the entrance.
            Lifestream.EnterApartment(true);
            break;
            case CraftLocation.Apartment:
            Lifestream.ExecuteCommand("apartment");
            break;
            case CraftLocation.PrivateHouse:
            Lifestream.ExecuteCommand("home");
            break;
            case CraftLocation.FreeCompanyHouse:
            Lifestream.ExecuteCommand("fc");
            break;
            case CraftLocation.SharedHouse:
            Lifestream.ExecuteCommand("shared");
            break;
            case CraftLocation.Inn:
            Lifestream.ExecuteCommand("inn");
            break;
        }
    }

    /// <summary> True when the given territory is the inside of the kind of place asked for. </summary>
    public static bool IsInside(CraftLocation location, uint territory)
        => location switch
        {
            CraftLocation.Apartment => IsApartmentRoom(territory),
            CraftLocation.Inn => IntendedUse(territory) == InnUse,
            CraftLocation.WhereGatheringEnds => true,
            _ => IsHousingInterior(territory) && !IsApartmentRoom(territory),
        };

    /// <summary> Houses also count when Lifestream stops outside, because it only walks in for registered houses. </summary>
    public static bool IsAcceptableArrival(CraftLocation location, uint territory)
        => IsInside(location, territory)
         || location is CraftLocation.Apartment && IsHousingInterior(territory)
         || location is CraftLocation.PrivateHouse or CraftLocation.FreeCompanyHouse or CraftLocation.SharedHouse
         && IntendedUse(territory) == HousingWardUse;

    private static bool IsHousingInterior(uint territory)
        => IntendedUse(territory) == HousingInteriorUse && !IsApartmentLobby(territory);

    private static bool IsApartmentLobby(uint territory)
        => territory is 573 or 574 or 575 or 654 or 985;

    private static bool IsApartmentRoom(uint territory)
        => territory is 608 or 609 or 610 or 655 or 999;

    private static uint IntendedUse(uint territory)
        => Dalamud.GameData.GetExcelSheet<TerritoryType>().GetRowOrDefault(territory)?.TerritoryIntendedUse.RowId ?? uint.MaxValue;
}

/// <summary> Fork addition: brings the character to the crafting location of a list, using Lifestream. </summary>
public sealed class CraftLocationTraveler(CraftLocation location)
{
    public enum Result
    {
        Arrived,
        Traveling,
        Failed,
    }

    private const int MaxAttempts = 2;
    private static readonly TimeSpan StartGrace = TimeSpan.FromSeconds(4);
    private static readonly TimeSpan ReadyTimeout = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan TravelTimeout = TimeSpan.FromMinutes(5);

    private DateTime _since = DateTime.UtcNow;
    private DateTime _settledSince = DateTime.MinValue;
    private int _attempts;
    private bool _underway;

    public string FailReason { get; private set; } = string.Empty;

    public Result Update()
    {
        var territory = Dalamud.ClientState.TerritoryType;
        if (!_underway)
        {
            if (IsReady() && CraftLocations.IsInside(location, territory))
            {
                return Result.Arrived;
            }

            if (!Lifestream.Enabled)
            {
                return Fail("Lifestream is needed to travel there. Install or enable it");
            }

            if (!IsReady() || Lifestream.IsBusy())
            {
                return DateTime.UtcNow - _since > ReadyTimeout ? Fail("Your character was not free to travel") : Result.Traveling;
            }

            _attempts++;
            GatherBuddy.Log.Information($"[CraftLocation] Traveling to {location}, attempt {_attempts}");
            CraftLocations.Travel(location);
            _underway = true;
            _since = DateTime.UtcNow;
            _settledSince = DateTime.MinValue;
            return Result.Traveling;
        }

        var elapsed = DateTime.UtcNow - _since;
        if (elapsed > TravelTimeout)
        {
            Lifestream.Abort();
            return Fail("The trip took too long");
        }

        if (elapsed < StartGrace || Lifestream.IsBusy() || !IsReady())
        {
            _settledSince = DateTime.MinValue;
            return Result.Traveling;
        }

        // Stay settled for a moment, so a pause between two steps of the trip is not taken for the end of it.
        if (_settledSince == DateTime.MinValue)
        {
            _settledSince = DateTime.UtcNow;
        }

        if (DateTime.UtcNow - _settledSince < TimeSpan.FromSeconds(1.5))
        {
            return Result.Traveling;
        }

        if (CraftLocations.IsAcceptableArrival(location, territory))
        {
            return Result.Arrived;
        }

        if (_attempts >= MaxAttempts)
        {
            return Fail("Lifestream could not get you there");
        }

        _underway = false;
        _since = DateTime.UtcNow;
        return Result.Traveling;
    }

    private Result Fail(string reason)
    {
        FailReason = reason;
        return Result.Failed;
    }

    internal static bool IsReady()
        => Dalamud.Objects.LocalPlayer != null
         && !Dalamud.Conditions[ConditionFlag.BetweenAreas]
         && !Dalamud.Conditions[ConditionFlag.BetweenAreas51]
         && !Dalamud.Conditions[ConditionFlag.Casting]
         && !Dalamud.Conditions[ConditionFlag.InCombat]
         && !Dalamud.Conditions[ConditionFlag.Gathering]
         && !Dalamud.Conditions[ConditionFlag.Fishing]
         && !Dalamud.Conditions[ConditionFlag.Occupied]
         && !Dalamud.Conditions[ConditionFlag.OccupiedInQuestEvent]
         && GenericHelpers.IsScreenReady();
}

/// <summary> Fork addition: walks up to a mender in the room, such as an Allagan repair node, and repairs there. </summary>
public sealed class RoomMenderRepair(IGameObject mender)
{
    // Menders further away are walked to. Objects can only be used from a little closer than NPCs.
    private const float WalkDistance = 4f;
    private const float UseDistance = 6.5f;
    private static readonly TimeSpan MenuTimeout = TimeSpan.FromSeconds(15);

    private readonly RetainerBellNavigator _navigator = new();
    private readonly ulong _objectId = mender.GameObjectId;
    private readonly string _name = mender.Name.TextValue;
    private bool _started;
    private DateTime _menuDeadline;

    public CraftingTasks.TaskResult Walk()
    {
        if (Distance() <= WalkDistance)
        {
            _navigator.Stop();
            return CraftingTasks.TaskResult.Done;
        }

        if (!_started)
        {
            _started = true;
            GatherBuddy.Log.Information($"[RoomMender] Walking to '{_name}', {Distance():F1} yalms away");
            _navigator.StartNavigation(mender);
        }

        _navigator.Update();
        if (!_navigator.IsComplete)
        {
            return CraftingTasks.TaskResult.Retry;
        }

        _navigator.Stop();
        return Distance() <= UseDistance ? CraftingTasks.TaskResult.Done : CraftingTasks.TaskResult.Abort;
    }

    public CraftingTasks.TaskResult OpenMenu()
    {
        if (_menuDeadline == default)
        {
            _menuDeadline = DateTime.UtcNow + MenuTimeout;
        }

        var result = CraftingTasks.TaskSelectRepairFromMenu();
        return result == CraftingTasks.TaskResult.Retry && DateTime.UtcNow > _menuDeadline ? CraftingTasks.TaskResult.Abort : result;
    }

    public void Stop()
        => _navigator.Stop();

    private float Distance()
    {
        var player = Dalamud.Objects.LocalPlayer;
        return player == null || mender.GameObjectId != _objectId ? float.MaxValue : Vector3.Distance(player.Position, mender.Position);
    }
}
