using Dalamud.Game.ClientState.Conditions;
using ECommons.Automation.LegacyTaskManager;
using ECommons.UIHelpers.AddonMasterImplementations;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Callback = ECommons.Automation.Callback;

namespace VERMAXION.Services;

internal sealed unsafe class ItemRequestHandin(Func<bool> isActive)
{
    private const string Owner = "VERMAXION.ItemRequestHandin";
    private const string RequestAddon = "Request";
    private const string ItemMenuAddon = "ContextIconMenu";
    private const int OpenSlotMenu = 2;
    private const int ChooseMenuEntry = 0;
    private const int RequestItemMenuAction = 1021003;
    private const ulong HandOverDelayFrames = 4;
    private const int HandOverIntervalMilliseconds = 500;

    private readonly TaskManager fillTasks = new() { AbortOnTimeout = true };
    private (nint Address, uint Id) activeRequest;
    private ulong handOverAfterFrame;
    private long nextHandOverAt;
    private int selectedSlots;
    private bool fillCancelled;
    private string? pauseKey;
    private HashSet<string>? stopRequests;

    internal bool IsFilling => fillTasks.IsBusy;

    internal void Update()
    {
        if (!isActive())
        {
            Stop();
            return;
        }

        PauseDialogAutomation();
        var request = GetReadyRequest();
        if (request == null)
        {
            ResetRequest();
            return;
        }

        var identity = ((nint)request, (uint)request->AtkUnitBase.Id);
        var frame = Plugin.PluginInterface.UiBuilder.FrameCount;
        if (activeRequest != identity)
        {
            ResetRequest();
            activeRequest = identity;
            handOverAfterFrame = frame + HandOverDelayFrames;
        }

        var now = Environment.TickCount64;
        var handover = new AddonMaster.Request(request);
        if (frame >= handOverAfterFrame && now >= nextHandOverAt &&
            handover.HandOverButton != null && handover.IsHandOverEnabled && handover.IsFilled)
        {
            nextHandOverAt = now + HandOverIntervalMilliseconds;
            handover.HandOver();
            Plugin.Log.Debug("[ItemRequest] Clicked Hand Over.");
            return;
        }

        if (fillCancelled || fillTasks.IsBusy || selectedSlots > 0)
            return;

        for (var slot = 0; slot < request->EntryCount; slot++)
        {
            var slotIndex = slot;
            fillTasks.Enqueue(() => FillSlot(identity, slotIndex));
        }
    }

    private bool FillSlot((nint Address, uint Id) identity, int slot)
    {
        if (!isActive() || fillCancelled)
            return true;

        var request = GetReadyRequest();
        if (request == null || ((nint)request, (uint)request->AtkUnitBase.Id) != identity || slot >= request->EntryCount)
            return true;

        var menu = Plugin.GameGui.GetAddonByName(ItemMenuAddon);
        if (menu.IsNull || !menu.IsVisible)
        {
            Callback.Fire(&request->AtkUnitBase, false, OpenSlotMenu, slot, 0, 0);
            return false;
        }

        Callback.Fire((AtkUnitBase*)menu.Address, false, ChooseMenuEntry, 0, RequestItemMenuAction, 0, 0);
        selectedSlots++;
        Plugin.Log.Debug($"[ItemRequest] Selected the first menu entry for slot {slot + 1}.");
        return true;
    }

    private static AddonRequest* GetReadyRequest()
    {
        var handle = Plugin.GameGui.GetAddonByName(RequestAddon);
        if (handle.IsNull || !handle.IsVisible || !handle.IsReady)
            return null;

        var condition = Plugin.Condition;
        return condition[ConditionFlag.OccupiedInQuestEvent] || condition[ConditionFlag.OccupiedInEvent] ||
               condition[ConditionFlag.Occupied30] || condition[ConditionFlag.Occupied33] ||
               condition[ConditionFlag.Occupied38] || condition[ConditionFlag.Occupied39] ||
               condition[ConditionFlag.OccupiedSummoningBell] || condition[ConditionFlag.WatchingCutscene] ||
               condition[ConditionFlag.WatchingCutscene78] || condition[ConditionFlag.OccupiedInCutSceneEvent] ||
               condition[ConditionFlag.Mounting71] || condition[ConditionFlag.CarryingObject] ||
               condition[ConditionFlag.CarryingItem]
            ? (AddonRequest*)handle.Address
            : null;
    }

    internal void CancelFill()
    {
        if (!fillTasks.IsBusy)
            return;

        fillCancelled = true;
        fillTasks.Abort();
    }

    private void ResetRequest()
    {
        if (activeRequest.Address == 0)
            return;

        fillTasks.Abort();
        activeRequest = default;
        selectedSlots = 0;
        fillCancelled = false;
    }

    private void PauseDialogAutomation()
    {
        if (stopRequests == null &&
            Plugin.CommandManager.Commands.TryGetValue("/at", out var command) &&
            command.Handler.Method.DeclaringType?.Assembly.GetName().Name is { } commandOwner)
        {
            // The registered command identifies the owner of the shared pause channel.
            var key = $"{commandOwner}.StopRequests";
            if (Plugin.PluginInterface.TryGetData<HashSet<string>>(key, out var requests) && requests != null)
            {
                pauseKey = key;
                stopRequests = requests;
            }
        }

        stopRequests?.Add(Owner);
    }

    internal void Stop()
    {
        ResetRequest();
        if (pauseKey == null)
            return;

        stopRequests?.Remove(Owner);
        Plugin.PluginInterface.RelinquishData(pauseKey);
        stopRequests = null;
        pauseKey = null;
    }
}
