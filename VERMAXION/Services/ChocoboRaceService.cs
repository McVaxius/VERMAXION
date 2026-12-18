using System;
using System.Linq;
using Dalamud.Game.Command;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Keys;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Enums;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.System.Input;
using VERMAXION.IPC;
using VERMAXION.Models;

namespace VERMAXION.Services;

/// <summary>
/// Chocobo Racing queue service.
/// Uses the older ContentsFinder row-selection path for the normal fully-unlocked case.
/// Target progression selects the observed Sagolii Road entry and verifies its native identity.
/// This mirrors the VerminionService structure for consistency.
/// </summary>
public class ChocoboRaceService : IDisposable
{
    public const string CollectAndPauseTaskId = "Collect##ChocoCollectPause";
    private readonly ICommandManager commandManager;
    private readonly ICondition condition;
    private readonly IPluginLog log;
    private readonly ConfigManager configManager;
    private readonly ChokeAboIpcClient chokeAboIpcClient;
    private readonly LifestreamIPC lifestream;
    private readonly Func<string?> progressionStartBlock;

    private const uint InitialRaceCfcId = 497;
    private const uint SagoliiRouletteId = 18;
    internal const byte RandomRaceRouletteId = 21;
    // ContentRoulette 21 references 26 in UICategory. No-reward 25 references 27.
    // Use the internal representation only after the reward roulette is verified.
    private const byte RandomRaceConfirmationRouletteId = 26;
    private const int FirstRacingCourseCfcId = 497;
    private const int LastRacingCourseCfcId = 535;
    private const byte MaxRaceChocoboRank = 50;
    private const string GoldSaucerInfoAddon = "GoldSaucerInfo";
    private const string RacingChocoboPage = "GSInfoChocoboParam";

    private bool isActive = false;
    private ChocoboState state = ChocoboState.Idle;
    private DateTime stateEnteredAt = DateTime.MinValue;
    private int currentAttempt = 0;
    private int maxAttempts = 5;
    private bool joinAttempted = false;
    private bool dutySelected = false;
    private bool nativeRacingCategorySelected;
    private DateTime lastJoinRetry = DateTime.MinValue;
    private bool ordinarySelectionClearRequested;
    private bool ordinaryRowCheckRequested;
    private int ordinaryQueueBeforeJoin;
    private int ordinaryOwnedQueue;
    private uint ordinaryPoppedCourse;
    private bool ordinaryRaceAdmitted;
    private uint returnHomeOriginTerritory;
    private string rankGateCheckReason = string.Empty;
    private DateTime nextRankProbeAt;
    private bool rankWindowRequested;
    private nint ownedRankWindow;
    private bool rankTabRequested;
    private ulong racingCharacterId;
    private bool targetCycleEnabledForBatch;
    private bool startNewProductionBatch;
    private bool collectAndPauseForBatch;
    private readonly Func<bool> testAllowanceEnabled;
    private readonly Action cancelPendingReload;
    private bool targetReadyForBatch;
    private DateTime nextTargetStatusPollAt = DateTime.MinValue;
    // The native lease can outlive a local yield or reset.
    private DateTime targetCycleLeaseUntilUtc;
    private string targetCycleStatusReason = string.Empty;
    private DateTime allowanceSaveUtc;
    private ulong progressionContentId;
    private string progressionAccount = string.Empty;
    private string progressionCharacter = string.Empty;
    private bool queueCancellationRequested;
    private bool allowanceDirty;
    private bool resumeTargetCycle;
    private bool waitingForChokeAbo;
    private bool questInspectionCaptured;
    private bool tutorialInspectionCaptured;
    private bool raceResultInspectionCaptured;
    private int tutorialPromptIndex = -1;
    private DateTime tutorialPromptCheckUtc;
    private VirtualKey? tutorialHeldKey;
    private VirtualKey? tutorialNextKey;
    private DateTime tutorialKeyReleaseUtc;
    public DateTime NextContinuationUtc { get; private set; }

    public enum ChocoboState
    {
        Idle,
        WaitingForTargetCycle,
        UnlockingPrerequisite,
        CheckingRaceChocoboRank,
        ReturningHome,
        WaitingForHomeReady,
        OpeningDutyFinder,
        QueueingForDuty,
        WaitingForDutyPop,
        ClickingCommence,
        InDuty,
        WaitingForResult,
        DismissingResult,
        WaitingForPlayerAvailable,
        TestingGoldSaucerRank,
        Complete,
        Failed,
        Deferred,
    }

    public ChocoboState State => state;
    public int CurrentAttempt => currentAttempt;
    public bool IsActive => state != ChocoboState.Idle &&
                            state != ChocoboState.Complete &&
                            state != ChocoboState.Failed &&
                            state != ChocoboState.Deferred;
    public bool IsComplete => state == ChocoboState.Complete;
    public bool IsFailed => state == ChocoboState.Failed;
    public bool IsDeferred => state == ChocoboState.Deferred;
    public string StatusText => state switch
    {
        ChocoboState.Idle => "Idle",
        ChocoboState.WaitingForTargetCycle => $"Choke-abo target work: {targetCycleStatusReason}",
        ChocoboState.UnlockingPrerequisite => targetCycleStatusReason,
        ChocoboState.Deferred => $"Deferred: {targetCycleStatusReason}",
        ChocoboState.CheckingRaceChocoboRank => $"Checking rank before race {Math.Min(currentAttempt + 1, maxAttempts)}/{maxAttempts}",
        _ => $"{state} ({currentAttempt}/{maxAttempts})",
    };
    public string GoldSaucerRankTestStatus { get; private set; } = "Not tested yet.";

    public ChocoboRaceService(
        ICommandManager commandManager,
        IPluginLog log,
        ConfigManager configManager,
        ChokeAboIpcClient chokeAboIpcClient,
        LifestreamIPC lifestream,
        Func<string?> progressionStartBlock,
        Func<bool> testAllowanceEnabled,
        Action cancelPendingReload)
    {
        this.commandManager = commandManager;
        this.log = log;
        this.condition = Plugin.Condition;
        this.configManager = configManager;
        this.chokeAboIpcClient = chokeAboIpcClient;
        this.lifestream = lifestream;
        this.progressionStartBlock = progressionStartBlock;
        this.testAllowanceEnabled = testAllowanceEnabled;
        this.cancelPendingReload = cancelPendingReload;
        log.Information($"[ChocoboRace] Build marker chocobo-workflow-20261019-09; colour receipt2 collection-and-pause verification; Lazyparasite test budget={ChocoboDailyAllowance.LimitSeconds / 3600:0} hours only.");
    }

    public bool Start(bool resume = false, bool startNewBatch = false, bool collectAndPause = false)
    {
        if (IsActive || !Plugin.ClientState.IsLoggedIn || condition[ConditionFlag.LoggingOut])
            return false;
        var characterId = Plugin.PlayerState.ContentId;
        if (characterId == 0)
            return false;
        racingCharacterId = characterId;
        resumeTargetCycle = resume;
        startNewProductionBatch = startNewBatch;
        collectAndPauseForBatch = collectAndPause;
        waitingForChokeAbo = false;
        NextContinuationUtc = DateTime.MinValue;
        // Get configured number of races from active character config
        var activeConfig = configManager.GetActiveConfig();
        maxAttempts = activeConfig?.ChocoboRacesPerDay ?? 5;
        currentAttempt = 0;
        joinAttempted = false;
        dutySelected = false;
        lastJoinRetry = DateTime.MinValue;
        returnHomeOriginTerritory = 0;
        targetCycleEnabledForBatch = false;
        targetReadyForBatch = false;
        nextTargetStatusPollAt = DateTime.MinValue;
        targetCycleStatusReason = string.Empty;
        isActive = true;

        var mode = activeConfig?.ChocoboAutomationMode ?? ChocoboAutomationMode.AlwaysRace;
        if (collectAndPauseForBatch && (mode != ChocoboAutomationMode.TargetPedigree ||
            !chokeAboIpcClient.IsCollectionPauseAvailable || IsQueued() || condition[ConditionFlag.BoundByDuty]))
            return Defer("Enable the current Choke-abo build to start or resume offspring production.");
        if (!Enum.IsDefined(mode))
            return Defer($"Saved Chocobo automation mode value {(int)mode} is invalid.");

        if (mode == ChocoboAutomationMode.AlwaysRace)
        {
            if (chokeAboIpcClient.ShouldBlockRacing())
                return Defer("Choke-abo reports breeding with no race chocobo ready.");

            BeginNextRace();
            return IsActive;
        }

        if (activeConfig == null)
            return Defer("No active character configuration is available for Target Pedigree mode.");

        targetCycleEnabledForBatch = true;
        if (activeConfig.ChocoboProgressionPaused && !collectAndPauseForBatch)
            return Defer("Chocobo progression is paused; use Resume.");
        if (progressionContentId != characterId)
            targetCycleLeaseUntilUtc = default;
        progressionContentId = characterId;
        progressionAccount = configManager.CurrentAccountId;
        progressionCharacter = configManager.CurrentCharacterKey;
        queueCancellationRequested = false;
        if (activeConfig.ChocoboRacePending || IsRacingTerritory() && condition[ConditionFlag.BoundByDuty] ||
            IsQueued() && HasOwnedNativeQueue())
        {
            if (IsRacingTerritory() && condition[ConditionFlag.BoundByDuty])
            {
                ReconcileReloadAllowance(activeConfig);
                SetState(ChocoboState.InDuty);
                return true;
            }
            if (IsQueued() && HasOwnedNativeQueue())
            {
                ReconcileReloadAllowance(activeConfig);
                SetState(ChocoboState.WaitingForDutyPop);
                return true;
            }
            if (IsQueued() || condition[ConditionFlag.BoundByDuty] || !GameHelpers.IsPlayerAvailable())
                return Defer("Waiting for the previous race or queue to reconcile after reload.");
            ChocoboDailyAllowance.Sample(activeConfig, DateTime.UtcNow, false, testAllowanceEnabled(), afterReload: true);
            configManager.SaveCurrentAccount();
        }
        if (IsQueued() || condition[ConditionFlag.BoundByDuty]) return Defer("Existing duty or queue does not belong to this progression.");
        TrackAllowance(forceSave: true);
        if (!collectAndPauseForBatch && BeginPrerequisiteIfNeeded()) return IsActive;
        return HandleTargetCycleResult(
            RequestTargetCycle(activeConfig));
    }

    private void BeginNextRace()
    {
        if (!targetCycleEnabledForBatch && (IsQueued() || condition[ConditionFlag.BoundByDuty]))
        {
            Defer("An existing duty or queue is active. Start Chocobo Racing again after it settles.");
            return;
        }

        if (targetCycleEnabledForBatch && IsRacingTerritory() && condition[ConditionFlag.BoundByDuty])
        {
            SetState(ChocoboState.InDuty);
            return;
        }
        if (targetCycleEnabledForBatch && testAllowanceEnabled() && ChocoboDailyAllowance.Remaining(configManager.GetActiveConfig(), DateTime.UtcNow) <= 0)
        {
            if (IsQueued())
            {
                SetState(ChocoboState.WaitingForDutyPop);
                if (!CancelOwnedQueue()) return;
            }
            NextContinuationUtc = ChocoboDailyAllowance.ResetAt(DateTime.UtcNow).AddDays(1);
            Defer("Lazyparasite racing test budget exhausted; breeding remains eligible. Testing resets at 09:00 UTC.");
            return;
        }
        if (targetCycleEnabledForBatch && IsQueued() && HasOwnedNativeQueue())
        {
            log.Information("[ChocoboRace] Taking ownership of the registrar's verified racing queue.");
            SetState(ChocoboState.WaitingForDutyPop);
            return;
        }
        if (IsRankGateEnabled())
        {
            BeginRankGateCheckForNextRace();
            return;
        }

        log.Information("[ChocoboRace] Using VERMAXION observable one-race loop");
        ContinueToNextRaceQueue();
    }

    public void RunTask()
    {
        log.Information("[VERMAXION] Manual Chocobo Racing triggered");
        if (configManager.GetActiveConfig().ChocoboAutomationMode == ChocoboAutomationMode.TargetPedigree)
        {
            ResumeProgression();
            return;
        }
        if (!Start())
            Plugin.ChatGui.Print($"[Vermaxion] Chocobo Racing deferred: {targetCycleStatusReason}");
    }

    public void RequestGoldSaucerRankTest()
    {
        if (IsActive)
        {
            GoldSaucerRankTestStatus = $"Busy: {state}.";
            Plugin.ChatGui.Print($"[Vermaxion] Chocobo rank test busy: {state}.");
            return;
        }

        racingCharacterId = Plugin.PlayerState.ContentId;
        GoldSaucerRankTestStatus = "Checking the registered racing chocobo...";
        BeginRankProbe(ChocoboState.TestingGoldSaucerRank);
    }

    public void Reset()
    {
        CloseRankWindow();
        racingCharacterId = 0;
        waitingForChokeAbo = false;
        ReleaseTutorialKey();
        StopOwnedUnlockQuest();
        TrackAllowance(forceSave: true);
        if (targetCycleEnabledForBatch && Plugin.ClientState.IsLoggedIn && !IsRacingTerritory()) CancelOwnedQueue();
        GameHelpers.KeyUp(VirtualKey.W);
        SetState(ChocoboState.Idle);
        isActive = false;
        collectAndPauseForBatch = false;
        stateEnteredAt = DateTime.MinValue;
        currentAttempt = 0;
        joinAttempted = false;
        dutySelected = false;
        lastJoinRetry = DateTime.MinValue;
        returnHomeOriginTerritory = 0;
        rankGateCheckReason = string.Empty;
        targetCycleEnabledForBatch = false;
        targetReadyForBatch = false;
        nextTargetStatusPollAt = DateTime.MinValue;
        targetCycleStatusReason = string.Empty;
    }

    internal void SuspendOwnedTargetCycle(ulong contentId, DateTime nowUtc)
    {
        if (contentId == 0 || contentId != progressionContentId || nowUtc >= targetCycleLeaseUntilUtc) return;
        targetCycleLeaseUntilUtc = default;
        var result = chokeAboIpcClient.SuspendTargetCycle(contentId);
        if (!result.Succeeded)
            log.Warning($"[ChocoboRace] Choke-abo suspension could not be confirmed: {result.Error}");
    }

    public void Dispose()
    {
        CloseRankWindow();
        ReleaseTutorialKey();
        GameHelpers.KeyUp(VirtualKey.W);
        TrackAllowance(forceSave: true);
        StopOwnedUnlockQuest();
    }

    public void ResumeProgression(bool startNewBatch = false)
    {
        if (IsActive) return;
        var config = configManager.GetActiveConfig();
        if (config.ChocoboAutomationMode != ChocoboAutomationMode.TargetPedigree)
        { Defer("Select Target Pedigree in Chocobo settings before resuming progression."); return; }
        if (!Enum.IsDefined(config.ChocoboBreedingGoal))
        { Defer("Choose a valid chocobo breeding goal before resuming."); return; }
        if ((startNewBatch || config.ChocoboBreedingGoal != ChocoboBreedingGoal.ReachPedigree) && !chokeAboIpcClient.IsWorkflowAvailable)
        { Defer("Offspring production requires the current Choke-abo V3 workflow endpoints."); return; }
        if (progressionStartBlock() is { } reason) { Defer(reason); return; }
        if ((IsQueued() || condition[ConditionFlag.BoundByDuty]) && !CanReconcileRacingActivity())
        { Defer("Wait for the current duty or queue to settle before manually resuming breeding."); return; }
        config.ChocoboProgressionPaused = false;
        configManager.SaveCurrentAccount();
        Start(resume: true, startNewBatch: startNewBatch);
    }

    public void PauseProgression()
    {
        cancelPendingReload();
        var config = configManager.GetActiveConfig();
        config.ChocoboProgressionPaused = true;
        configManager.SaveCurrentAccount();
        chokeAboIpcClient.PauseTargetCycle(Plugin.PlayerState.ContentId);
        Reset();
    }

    public void CollectAndPause()
    {
        if (IsActive) return;
        var config = configManager.GetActiveConfig();
        if (config.ChocoboAutomationMode != ChocoboAutomationMode.TargetPedigree || !chokeAboIpcClient.IsCollectionPauseAvailable)
        { Defer("Enable the current Choke-abo build to start or resume offspring production."); return; }
        if (progressionStartBlock() is { } reason) { Defer(reason); return; }
        var status = chokeAboIpcClient.GetTargetCycleStatus(Plugin.PlayerState.ContentId);
        if (!status.Succeeded || status.Status?.NextCoveringEligibilityUtc is not { } readyAt || readyAt > DateTimeOffset.UtcNow ||
            status.Status.GameActionInProgress || IsQueued() || condition[ConditionFlag.BoundByDuty])
        { Defer("Collection requires the existing eligible covering, its retained-parent pedigree and exactly one Proof of Covering."); return; }
        // Keep ordinary continuation stopped even if either plugin reloads before the receipt is saved.
        config.ChocoboProgressionPaused = true;
        configManager.SaveCurrentAccount();
        Start(resume: true, collectAndPause: true);
    }

    private bool IsRankGateEnabled()
    {
        var activeConfig = configManager.GetActiveConfig();
        return activeConfig?.SkipChocoboRacingAtRank50 == true;
    }

    internal static string? QuestIpcPrefix => Plugin.PluginInterface.InstalledPlugins
        .Where(plugin => plugin.IsLoaded && plugin.InternalName is "WigglyQuest" or "Questionable")
        .OrderByDescending(plugin => plugin.InternalName == "WigglyQuest")
        .Select(plugin => plugin.InternalName).FirstOrDefault();

    internal bool OwnsCurrentUnlockQuest()
    {
        var questId = configManager.GetActiveConfig().ChocoboUnlockQuestId;
        var prefix = QuestIpcPrefix;
        if (questId == 0 || prefix == null) return false;
        try
        {
            return Plugin.PluginInterface.GetIpcSubscriber<string?>($"{prefix}.GetCurrentQuestId").InvokeFunc() == questId.ToString();
        }
        catch { return false; }
    }

    private bool BeginPrerequisiteIfNeeded()
    {
        var config = configManager.GetActiveConfig();
        ushort next = 0;
        foreach (var questId in new ushort[] { 434, 436, 565 })
            if (!QuestManager.IsQuestComplete(questId)) { next = questId; break; }
        if (config.ChocoboUnlockQuestId is 434 or 435 or 436 or 565 or 576 &&
            !QuestManager.IsQuestComplete(config.ChocoboUnlockQuestId)) next = config.ChocoboUnlockQuestId;
        if (next == 0 && !QuestManager.IsQuestComplete(576) &&
            TryReadLoadedRaceChocoboManagerRank(out var rank) && rank >= 40)
            next = 576;
        if (next == 0) return false;
        var quests = Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.Quest>();
        if (!quests.TryGetRow((uint)next + 65536, out var quest))
        { Defer("Required chocobo unlock quest data is unavailable."); return true; }
        var prefix = QuestIpcPrefix;
        if (prefix == null)
        { Defer($"{quest.Name} requires Questionable's existing single-quest route; Questionable is not loaded."); return true; }
        try
        {
            if (Plugin.PluginInterface.GetIpcSubscriber<bool>($"{prefix}.IsRunning").InvokeFunc())
            {
                if (config.ChocoboUnlockQuestId == next && OwnsCurrentUnlockQuest())
                {
                    targetCycleStatusReason = $"Completing {quest.Name} through Questionable.";
                    SetState(ChocoboState.UnlockingPrerequisite);
                }
                else Defer("Another Questionable quest owns the character.");
                return true;
            }
            if (Plugin.ObjectTable.LocalPlayer?.Level < quest.ClassJobLevel[0])
            { Defer($"{quest.Name} requires level {quest.ClassJobLevel[0]} on the current job."); return true; }
            if (Plugin.PluginInterface.GetIpcSubscriber<string, bool>($"{prefix}.IsQuestLocked").InvokeFunc(next.ToString()))
            {
                var missing = quest.PreviousQuest.Where(previous => previous.RowId != 0 &&
                    !QuestManager.IsQuestComplete((ushort)(previous.RowId & 0xFFFF))).ToArray();
                // World of Wonders is an existing Gold Saucer route; ordinary MSQ prerequisites stay outside this workflow.
                if (missing.Any(previous => previous.RowId == 65971))
                { next = 435; quest = quests.GetRow(65971); }
                else
                {
                    var names = string.Join(", ", missing.Select(previous => previous.Value.Name.ToString()));
                    Defer($"{quest.Name} is locked. Required level: {quest.ClassJobLevel[0]}. " +
                        (names.Length > 0 ? $"Unfinished prerequisite quests: {names}." : "The game's additional quest requirements are unmet."));
                    return true;
                }
            }
            config.ChocoboUnlockQuestId = next;
            configManager.SaveCurrentAccount();
            // This fork's resolver otherwise selects an in-progress class quest
            // after accepting the requested quest, ending its SingleQuest run.
            // Insert only our quest and remove only an entry we inserted.
            if (prefix == "WigglyQuest" && !Plugin.PluginInterface
                .GetIpcSubscriber<string, bool>("WigglyQuest.IsQuestInPriority").InvokeFunc(next.ToString()))
            {
                config.ChocoboUnlockPriorityInserted = true;
                configManager.SaveCurrentAccount();
                if (!Plugin.PluginInterface.GetIpcSubscriber<int, string, bool>("WigglyQuest.InsertQuestPriority")
                    .InvokeFunc(0, next.ToString()))
                { Defer($"Could not retain {quest.Name} as the selected single quest."); return true; }
            }
            if (!Plugin.PluginInterface.GetIpcSubscriber<string, bool>($"{prefix}.StartSingleQuest").InvokeFunc(next.ToString()))
            { Defer($"Questionable could not start the existing route for {quest.Name}."); return true; }
            targetCycleStatusReason = $"Completing {quest.Name} through Questionable; racing allowance is unchanged.";
            log.Information($"[ChocoboRace] Started owned single quest {next}: {quest.Name}");
            SetState(ChocoboState.UnlockingPrerequisite);
            nextTargetStatusPollAt = DateTime.UtcNow.AddSeconds(2);
        }
        catch (Exception ex) { Defer($"Chocobo quest route unavailable: {ex.Message}"); }
        return true;
    }

    private void UpdateUnlockQuest()
    {
        var config = configManager.GetActiveConfig();
        var questId = config.ChocoboUnlockQuestId;
        if (questId == 0) { Defer("Unlock quest ownership is missing."); return; }
        if (QuestManager.IsQuestComplete(questId))
        {
            StopOwnedUnlockQuest();
            config.ChocoboUnlockQuestId = 0;
            configManager.SaveCurrentAccount();
            log.Information($"[ChocoboRace] Verified unlock quest {questId} complete from game state.");
            commandManager.ProcessCommand("/chokeabo inspect");
            if (!BeginPrerequisiteIfNeeded())
                HandleTargetCycleResult(RequestTargetCycle(config));
            return;
        }
        try
        {
            if (QuestIpcPrefix is not { } prefix || !OwnsCurrentUnlockQuest() ||
                !Plugin.PluginInterface.GetIpcSubscriber<bool>($"{prefix}.IsRunning").InvokeFunc())
            {
                config.ChocoboProgressionPaused = true;
                configManager.SaveCurrentAccount();
                Defer("The owned chocobo unlock quest stopped before completion; use Resume to continue its current step.");
            }
        }
        catch (Exception ex) { Defer($"Cannot reconcile the owned unlock quest: {ex.Message}"); }
    }

    private void StopOwnedUnlockQuest()
    {
        if (progressionContentId == 0 || Plugin.PlayerState.ContentId != progressionContentId) return;
        if (OwnsCurrentUnlockQuest())
            commandManager.ProcessCommand(QuestIpcPrefix == "WigglyQuest" ? "/wqst stop" : "/qst stop");
        var config = configManager.GetActiveConfig();
        if (config.ChocoboUnlockPriorityInserted && config.ChocoboUnlockQuestId != 0 && QuestIpcPrefix == "WigglyQuest")
        {
            try
            {
                var present = Plugin.PluginInterface.GetIpcSubscriber<string, bool>("WigglyQuest.IsQuestInPriority")
                    .InvokeFunc(config.ChocoboUnlockQuestId.ToString());
                if (present && !Plugin.PluginInterface.GetIpcSubscriber<string, bool>("WigglyQuest.RemovePriorityQuest")
                    .InvokeFunc(config.ChocoboUnlockQuestId.ToString())) return;
                config.ChocoboUnlockPriorityInserted = false;
                configManager.SaveCurrentAccount();
            }
            catch (Exception ex) { log.Warning($"[ChocoboRace] Owned quest priority cleanup remains pending: {ex.Message}"); }
        }
    }

    private static unsafe bool TryReadLoadedRaceChocoboManagerRank(out int currentRank)
    {
        var manager = RaceChocoboManager.Instance();
        currentRank = manager != null && manager->State == RaceChocoboManager.RaceChocoboState.Loaded
            ? manager->Rank : 0;
        return IsValidRaceChocoboRank(currentRank);
    }

    internal static bool IsValidRaceChocoboRank(int rank) => rank is >= 1 and <= MaxRaceChocoboRank;

    private void BeginRankProbe(ChocoboState probeState)
    {
        CloseRankWindow();
        nextRankProbeAt = DateTime.MinValue;
        SetState(probeState);
    }

    private void CloseRankWindow()
    {
        if (ownedRankWindow != 0)
        {
            var window = Plugin.GameGui.GetAddonByName(GoldSaucerInfoAddon);
            if (!window.IsNull && window.Address == ownedRankWindow && window.IsVisible && window.IsReady)
                GameHelpers.TryFireReadyAddonCallback(GoldSaucerInfoAddon, true, -1);
        }

        ownedRankWindow = 0;
        rankWindowRequested = false;
        rankTabRequested = false;
    }

    private void UpdateRankProbe(double elapsed, bool diagnostic)
    {
        if (!diagnostic && !IsRankGateEnabled())
        {
            CloseRankWindow();
            ContinueToNextRaceQueue();
            return;
        }

        var now = DateTime.UtcNow;
        if (now < nextRankProbeAt)
            return;
        nextRankProbeAt = now.AddMilliseconds(350);

        if (TryReadLoadedRaceChocoboManagerRank(out var rank))
        {
            CloseRankWindow();
            if (diagnostic)
            {
                GoldSaucerRankTestStatus = $"Registered racing chocobo rank {rank} from RaceChocoboManager.";
                Plugin.ChatGui.Print($"[Vermaxion] {GoldSaucerRankTestStatus}");
                SetState(ChocoboState.Complete);
            }
            else
                EvaluateRankGateResult(rank, "RaceChocoboManager");
            return;
        }

        var window = Plugin.GameGui.GetAddonByName(GoldSaucerInfoAddon);
        var page = Plugin.GameGui.GetAddonByName(RacingChocoboPage);
        var windowVisible = !window.IsNull && window.IsVisible;
        var racingPageReady = !page.IsNull && page.IsVisible && page.IsReady;
        if (elapsed >= 20)
        {
            var detail = $"No valid registered rank after 20 seconds (Gold Saucer ready={windowVisible && window.IsReady}, racing tab ready={racingPageReady}).";
            if (diagnostic)
            {
                CloseRankWindow();
                GoldSaucerRankTestStatus = detail;
                Plugin.ChatGui.Print($"[Vermaxion] {detail}");
                SetState(ChocoboState.Failed);
            }
            else
                FailRankGate(detail);
            return;
        }

        if (!windowVisible)
        {
            if (ownedRankWindow != 0)
            {
                // The user closed the window. Give the manager time to finish loading.
                ownedRankWindow = 0;
                rankTabRequested = true;
            }
            else if (!rankWindowRequested && elapsed >= 0.5 && GameHelpers.IsPlayerAvailable())
            {
                rankWindowRequested = true;
                log.Information("[ChocoboRace] Opening Gold Saucer to load the registered racing chocobo");
                CommandHelper.SendCommand("/goldsaucer");
            }
            return;
        }

        if (!window.IsReady)
            return;
        if (rankWindowRequested && !rankTabRequested && ownedRankWindow == 0)
        {
            ownedRankWindow = window.Address;
            nextRankProbeAt = now.AddSeconds(1);
            return;
        }

        if (!rankTabRequested && !racingPageReady)
            rankTabRequested = GameHelpers.TryClickNativeButton(GoldSaucerInfoAddon, null, 4);
    }

    private void BeginRankGateCheckForNextRace()
    {
        rankGateCheckReason = currentAttempt == 0
            ? "before first race"
            : $"before race {currentAttempt + 1}/{maxAttempts}";
        log.Information($"[ChocoboRace] Checking racing chocobo rank {rankGateCheckReason}");
        BeginRankProbe(ChocoboState.CheckingRaceChocoboRank);
    }

    private void StartFirstManualRace()
    {
        currentAttempt = 0;
        SetState(ChocoboState.ReturningHome);
        log.Information($"[ChocoboRace] Preparing Chocobo Racing cycle (0/{maxAttempts}) with /li home");
    }

    private void ContinueAfterRankGateAllowsRace(int rank, string source)
    {
        log.Information($"[ChocoboRace] Racing chocobo rank {rank} from {source}; continuing {rankGateCheckReason}");
        ContinueToNextRaceQueue();
    }

    private void ContinueToNextRaceQueue()
    {
        if (currentAttempt == 0 && !targetCycleEnabledForBatch)
        {
            StartFirstManualRace();
            return;
        }

        log.Information($"[ChocoboRace] Starting race {currentAttempt + 1}/{maxAttempts}");
        SetState(ChocoboState.OpeningDutyFinder);
    }

    private void CompleteBecauseRaceChocoboIsMaxRank(int rank, string source)
    {
        log.Information($"[ChocoboRace] Racing chocobo rank {rank} from {source}; completing daily racing task without queueing more races");
        SetState(ChocoboState.Complete);
    }

    private void FailRankGate(string reason)
    {
        CloseRankWindow();
        log.Warning($"[ChocoboRace] Could not read racing chocobo rank {rankGateCheckReason}: {reason}. Rank-50 skip is enabled, so the daily racing task is failing instead of racing blind.");
        SetState(ChocoboState.Failed);
    }

    private void EvaluateRankGateResult(int rank, string source)
    {
        if (rank == MaxRaceChocoboRank)
        {
            CompleteBecauseRaceChocoboIsMaxRank(rank, source);
            return;
        }

        ContinueAfterRankGateAllowsRace(rank, source);
    }

    /// <summary>
    /// Open the Duty Finder to a specific duty using AgentContentsFinder.
    /// </summary>
    /// <param name="contentFinderConditionId">ContentFinderCondition row ID</param>
    public static unsafe bool OpenDutyFinder(uint contentFinderConditionId)
    {
        try
        {
            var agent = AgentContentsFinder.Instance();
            if (agent == null)
            {
                Plugin.Log.Error("[DutyQueue] AgentContentsFinder is null");
                return false;
            }
            agent->OpenRegularDuty(contentFinderConditionId);
            Plugin.Log.Information($"[DutyQueue] Opened duty finder for CFC ID {contentFinderConditionId}");
            return true;
        }
        catch (Exception ex)
        {
            Plugin.Log.Error($"[DutyQueue] Failed to open duty finder: {ex.Message}");
            return false;
        }
    }

    public void Update()
    {
        TrackAllowance();
        if (targetCycleEnabledForBatch && state == ChocoboState.Deferred && !chokeAboIpcClient.IsV3Available)
            waitingForChokeAbo = true;
        if (waitingForChokeAbo && chokeAboIpcClient.IsV3Available)
        {
            waitingForChokeAbo = false;
            NextContinuationUtc = DateTime.MinValue;
        }
        if (state == ChocoboState.Idle ||
            state == ChocoboState.Complete ||
            state == ChocoboState.Failed ||
            state == ChocoboState.Deferred)
            return;

        if (!Plugin.ClientState.IsLoggedIn || Plugin.PlayerState.ContentId != racingCharacterId)
        {
            Reset();
            return;
        }
        if (targetCycleEnabledForBatch && testAllowanceEnabled() && !IsRacingTerritory() &&
            state is ChocoboState.OpeningDutyFinder or ChocoboState.QueueingForDuty or ChocoboState.WaitingForDutyPop or ChocoboState.ClickingCommence &&
            ChocoboDailyAllowance.Remaining(configManager.GetActiveConfig(), DateTime.UtcNow) <= 0)
        {
            if (CancelOwnedQueue())
            {
                NextContinuationUtc = ChocoboDailyAllowance.ResetAt(DateTime.UtcNow).AddDays(1);
                Defer("Lazyparasite racing test budget exhausted; waiting until 09:00 UTC for another test race.");
            }
            return;
        }

        var elapsed = (DateTime.UtcNow - stateEnteredAt).TotalSeconds;

        switch (state)
        {
            case ChocoboState.UnlockingPrerequisite:
                if (!questInspectionCaptured && elapsed >= 60)
                {
                    questInspectionCaptured = true;
                    commandManager.ProcessCommand("/chokeabo inspect");
                }
                if (DateTime.UtcNow < nextTargetStatusPollAt || !GameHelpers.IsPlayerAvailable()) return;
                nextTargetStatusPollAt = DateTime.UtcNow.AddSeconds(2);
                UpdateUnlockQuest();
                return;
            case ChocoboState.WaitingForTargetCycle:
                if (DateTime.UtcNow < nextTargetStatusPollAt)
                    return;

                HandleTargetCycleResult(
                    RequestTargetCycle(configManager.GetActiveConfig()));
                return;

            case ChocoboState.CheckingRaceChocoboRank:
            case ChocoboState.TestingGoldSaucerRank:
                UpdateRankProbe(elapsed, state == ChocoboState.TestingGoldSaucerRank);
                return;

            case ChocoboState.ReturningHome:
                if (elapsed < 0.5)
                    return;

                returnHomeOriginTerritory = Plugin.ClientState.TerritoryType;
                log.Information("[ChocoboRace] Returning home before opening ContentsFinder: /li home");
                if (!lifestream.ExecuteCommand("/li home")) { SetState(ChocoboState.Failed); return; }
                SetState(ChocoboState.WaitingForHomeReady);
                return;

            case ChocoboState.WaitingForHomeReady:
                if (elapsed < 3)
                    return;

                if (Plugin.ClientState.TerritoryType != returnHomeOriginTerritory && GameHelpers.IsPlayerAvailable())
                {
                    log.Information("[ChocoboRace] /li home completed, opening duty finder");
                    SetState(ChocoboState.OpeningDutyFinder);
                }
                else if (elapsed > 12 && GameHelpers.IsPlayerAvailable())
                {
                    log.Information("[ChocoboRace] /li home settled without a territory change, opening duty finder");
                    SetState(ChocoboState.OpeningDutyFinder);
                }
                else if (elapsed > 25)
                {
                    log.Warning("[ChocoboRace] Timed out waiting for /li home to settle, opening duty finder anyway");
                    SetState(ChocoboState.OpeningDutyFinder);
                }
                return;

            case ChocoboState.OpeningDutyFinder:
                if (elapsed < 1) return;
                log.Information($"[ChocoboRace] Starting Chocobo Racing queue (attempt {currentAttempt + 1}/{maxAttempts})");
                
                if (targetCycleEnabledForBatch ? OpenDutyFinder(InitialRaceCfcId) : OpenOrdinaryRaceDutyFinder())
                {
                    joinAttempted = false;
                    dutySelected = false;
                    nativeRacingCategorySelected = false;
                    lastJoinRetry = DateTime.MinValue;
                    SetState(ChocoboState.QueueingForDuty);
                }
                else
                {
                    log.Error("[ChocoboRace] Failed to open duty finder");
                    SetState(ChocoboState.Failed);
                }
                break;

            case ChocoboState.QueueingForDuty:
                if (targetCycleEnabledForBatch)
                {
                    if (elapsed < 6) return;
                    if (IsQueued() && HasOwnedNativeQueue())
                    {
                        SetState(ChocoboState.WaitingForDutyPop);
                        return;
                    }
                    if (joinAttempted)
                    {
                        if (elapsed > 30)
                        {
                            NextContinuationUtc = DateTime.MaxValue;
                            Defer("Sagolii Road admission was not confirmed by the native queue.");
                        }
                        return;
                    }
                    if (!nativeRacingCategorySelected && GameHelpers.TryClickNativeButton("ContentsFinder", null, 50))
                    {
                        nativeRacingCategorySelected = true;
                        lastJoinRetry = DateTime.UtcNow;
                        return;
                    }
                    if (DateTime.UtcNow - lastJoinRetry < TimeSpan.FromSeconds(1)) return;
                    var sagoliiLabel = Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.ContentRoulette>()
                        .GetRow(SagoliiRouletteId).Category.ExtractText().Trim();
                    if (nativeRacingCategorySelected && !dutySelected &&
                        GameHelpers.TrySelectNativeListEntry("ContentsFinder", sagoliiLabel))
                    {
                        dutySelected = true;
                        lastJoinRetry = DateTime.UtcNow;
                        return;
                    }
                    if (dutySelected && !HasOnlySagoliiSelection() &&
                        GameHelpers.TryCheckNativeListRow("ContentsFinder", sagoliiLabel, 5))
                    {
                        lastJoinRetry = DateTime.UtcNow;
                        return;
                    }
                    if (dutySelected && HasOnlySagoliiSelection() && GameHelpers.TryClickNativeButton("ContentsFinder", null, 74))
                    {
                        joinAttempted = true;
                        lastJoinRetry = DateTime.UtcNow;
                        return;
                    }
                    commandManager.ProcessCommand("/chokeabo inspect ContentsFinder");
                    NextContinuationUtc = DateTime.MaxValue;
                    Defer("The observed Sagolii Road selection or Join control could not be verified.");
                    return;
                }
                UpdateOrdinaryRaceRegistration(elapsed);
                return;

            case ChocoboState.WaitingForDutyPop:
                if (!targetCycleEnabledForBatch)
                {
                    if (TryReadOrdinaryRacePop(out ordinaryPoppedCourse))
                        SetState(ChocoboState.ClickingCommence);
                    else if (elapsed >= 360 &&
                        (!TryReadOrdinaryQueue(out var stamp) || stamp != ordinaryOwnedQueue))
                        FailOrdinaryRace("A matching pop for the owned Chocobo Racing queue was not confirmed.");
                    return;
                }

                // Check for ContentsFinderConfirm addon (duty pop)
                if (GameHelpers.IsAddonVisible("ContentsFinderConfirm"))
                {
                    log.Information("[ChocoboRace] Race pop! Clicking Commence");
                    SetState(ChocoboState.ClickingCommence);
                }
                // Also check if already in duty
                else if (condition[ConditionFlag.BoundByDuty])
                {
                    log.Information("[ChocoboRace] Already in duty");
                    SetState(ChocoboState.InDuty);
                }
                else if (elapsed > 120) // 2 min timeout
                {
                    log.Warning("[ChocoboRace] Duty queue timeout - retrying");
                    SetState(ChocoboState.OpeningDutyFinder);
                }
                break;

            case ChocoboState.ClickingCommence:
                if (!targetCycleEnabledForBatch)
                {
                    if (!TryReadOrdinaryRacePop(out ordinaryPoppedCourse))
                    {
                        SetState(ChocoboState.WaitingForDutyPop);
                        return;
                    }
                    if (GameHelpers.TryCommenceDuty())
                    {
                        log.Information("[ChocoboRace] Sent Commence for the verified reward-bearing race; waiting for entry.");
                        SetState(ChocoboState.InDuty);
                    }
                    else if (elapsed >= 10)
                        FailOrdinaryRace("Could not send Commence for the verified racing confirmation.");
                    return;
                }
                if (elapsed < 1) return;
                if (!HasOwnedNativeQueue())
                {
                    NextContinuationUtc = DateTime.MaxValue;
                    Defer("The pending duty is not a verified racing queue.");
                    return;
                }
                if (GameHelpers.IsAddonVisible("ContentsFinderConfirm"))
                {
                    log.Information("[ChocoboRace] Clicking Commence on ContentsFinderConfirm");
                    ResetTutorialForAdmission();
                    // Fire commence callback - typically callback index 8 = Commence button
                    GameHelpers.FireAddonCallback("ContentsFinderConfirm", true, 8);
                    SetState(ChocoboState.InDuty);
                }
                else
                {
                    SetState(ChocoboState.WaitingForDutyPop);
                }
                break;

            case ChocoboState.InDuty:
                if (!targetCycleEnabledForBatch && !ordinaryRaceAdmitted)
                {
                    ordinaryRaceAdmitted = IsInConfirmedOrdinaryRace();
                    if (!ordinaryRaceAdmitted && elapsed >= 45)
                        FailOrdinaryRace("The expected racing course was not confirmed after Commence.");
                    return;
                }
                if (Plugin.ClientState.TerritoryType == 417)
                    UpdateTutorialInput();
                if (Plugin.ClientState.TerritoryType == 417 && !tutorialInspectionCaptured && elapsed >= 8 &&
                    !condition[ConditionFlag.BetweenAreas] && !condition[ConditionFlag.BetweenAreas51])
                {
                    tutorialInspectionCaptured = true;
                    commandManager.ProcessCommand("/chokeabo inspect");
                }
                // Press W during the race and wait for RaceChocoboResult addon to appear
                if (GameHelpers.IsAddonVisible("RaceChocoboResult"))
                {
                    if (targetCycleEnabledForBatch && !raceResultInspectionCaptured)
                    {
                        raceResultInspectionCaptured = true;
                        commandManager.ProcessCommand("/chokeabo inspect RaceChocoboResult");
                    }
                    log.Information("[ChocoboRace] Race ended, RaceChocoboResult addon visible");
                    SetState(ChocoboState.WaitingForResult);
                }
                else if (!condition[ConditionFlag.BoundByDuty] && elapsed > 10)
                {
                    if (!targetCycleEnabledForBatch)
                    {
                        FailOrdinaryRace("The racing duty ended without a verified result.");
                        return;
                    }
                    log.Information("[ChocoboRace] Duty ended");
                    SetState(ChocoboState.WaitingForPlayerAvailable);
                }
                else if (elapsed > 600) // 10 min timeout
                {
                    log.Warning("[ChocoboRace] Race timeout");
                    SetState(ChocoboState.Failed);
                }
                else if (Plugin.ClientState.TerritoryType != 417 && elapsed > 5 && elapsed < 7) // Hold W key after 5 seconds
                {
                    GameHelpers.KeyDown(VirtualKey.W);
                }
                break;

            case ChocoboState.WaitingForResult:
                if (elapsed < 1) return;
                // Release W key when race ends
                GameHelpers.KeyUp(VirtualKey.W);
                
                // Check both possible addon names and log which one we're using
                bool raceResult = GameHelpers.IsAddonVisible("RaceChocoboResult");
                bool chocoboResult = GameHelpers.IsAddonVisible("ChocoboResult");
                
                if (raceResult)
                {
                    if (targetCycleEnabledForBatch)
                    {
                        if (TryLeaveNativeRaceResult()) SetState(ChocoboState.DismissingResult);
                        else if (elapsed > 10)
                        {
                            NextContinuationUtc = DateTime.MaxValue;
                            Defer("The native racing result Leave button is unavailable.");
                        }
                        return;
                    }
                    log.Information("[ChocoboRace] Dismissing RaceChocoboResult screen");
                    GameHelpers.FireAddonCallback("RaceChocoboResult", true, 1);
                    SetState(ChocoboState.DismissingResult);
                }
                else if (chocoboResult)
                {
                    log.Information("[ChocoboRace] Dismissing ChocoboResult screen");
                    GameHelpers.FireAddonCallback("ChocoboResult", true, 1);
                    SetState(ChocoboState.DismissingResult);
                }
                else
                {
                    SetState(ChocoboState.WaitingForPlayerAvailable);
                }
                break;

            case ChocoboState.DismissingResult:
                if (elapsed < 1) return;
                bool raceResultCheck = GameHelpers.IsAddonVisible("RaceChocoboResult");
                bool chocoboResultCheck = GameHelpers.IsAddonVisible("ChocoboResult");
                if (targetCycleEnabledForBatch && raceResultCheck)
                {
                    if (elapsed > 10)
                    {
                        NextContinuationUtc = DateTime.MaxValue;
                        Defer("The native racing result Leave action has not closed its window.");
                    }
                    return;
                }
                
                if (raceResultCheck)
                {
                    // Try again to dismiss RaceChocoboResult
                    GameHelpers.FireAddonCallback("RaceChocoboResult", true, 1);
                }
                else if (chocoboResultCheck)
                {
                    // Try again to dismiss ChocoboResult
                    GameHelpers.FireAddonCallback("ChocoboResult", true, 1);
                }
                SetState(ChocoboState.WaitingForPlayerAvailable);
                break;

            case ChocoboState.WaitingForPlayerAvailable:
                // Wait until player is available for next race
                if (elapsed < 2) return;
                if (GameHelpers.IsPlayerAvailable())
                {
                    currentAttempt++;
                    log.Information($"[ChocoboRace] Race {currentAttempt}/{maxAttempts} complete");

                    if (targetCycleEnabledForBatch)
                    {
                        var activeConfig = configManager.GetActiveConfig();
                        ChocoboDailyAllowance.Sample(activeConfig, DateTime.UtcNow, false, testAllowanceEnabled());
                        configManager.SaveCurrentAccount();
                        if (activeConfig == null || activeConfig.ChocoboAutomationMode != ChocoboAutomationMode.TargetPedigree)
                        {
                            Defer("Target Pedigree mode changed before the post-race Choke-abo handoff.");
                            return;
                        }

                        HandleTargetCycleResult(
                            RequestTargetCycle(activeConfig));
                    }
                    else if (currentAttempt >= maxAttempts)
                    {
                        log.Information($"[ChocoboRace] All {maxAttempts} races complete!");
                        SetState(ChocoboState.Complete);
                    }
                    else
                    {
                        BeginNextRace();
                    }
                }
                else if (elapsed > 30)
                {
                    log.Error("[ChocoboRace] Timed out waiting for verified player availability after race");
                    SetState(ChocoboState.Failed);
                }
                break;

        }
    }

    private void SetState(ChocoboState newState)
    {
        if (state == ChocoboState.InDuty && newState != ChocoboState.InDuty) GameHelpers.KeyUp(VirtualKey.W);
        if (newState != ChocoboState.InDuty) ReleaseTutorialKey();
        TrackAllowance(forceSave: true);
        log.Information($"[ChocoboRace] {state} -> {newState}");
        state = newState;
        if (newState == ChocoboState.UnlockingPrerequisite) questInspectionCaptured = false;
        stateEnteredAt = DateTime.UtcNow;
        isActive = newState != ChocoboState.Idle &&
                   newState != ChocoboState.Complete &&
                   newState != ChocoboState.Failed &&
                   newState != ChocoboState.Deferred;
    }

    private void ReleaseTutorialKey()
    {
        tutorialNextKey = null;
        if (tutorialHeldKey is not { } key) return;
        GameHelpers.KeyUp(key);
        tutorialHeldKey = null;
    }

    private unsafe void ResetTutorialForAdmission()
    {
        ReleaseTutorialKey();
        raceResultInspectionCaptured = false;
        tutorialInspectionCaptured = false;
        var chat = FFXIVClientStructs.FFXIV.Client.UI.Misc.RaptureLogModule.Instance();
        tutorialPromptIndex = chat == null ? -1 : checked((int)chat->GetCurrentLogIndex());
    }

    private static unsafe VirtualKey? ReadTutorialKey(InputId inputId)
    {
        var input = FFXIVClientStructs.FFXIV.Client.UI.UIInputData.Instance();
        var binding = input == null ? null : input->GetKeybind(inputId);
        if (binding == null) return null;
        foreach (var setting in binding->KeySettings)
            if ((byte)setting.Key != 0 && (byte)setting.KeyModifier == 0)
                return (VirtualKey)setting.Key;
        return null;
    }

    private unsafe void UpdateTutorialInput()
    {
        if (!targetCycleEnabledForBatch || Plugin.PlayerState.ContentId != progressionContentId ||
            !condition[ConditionFlag.BoundByDuty] || condition[ConditionFlag.BetweenAreas] || condition[ConditionFlag.BetweenAreas51]) return;
        var now = DateTime.UtcNow;
        if (now - stateEnteredAt < TimeSpan.FromSeconds(3)) return;
        if (tutorialHeldKey != null && now >= tutorialKeyReleaseUtc)
        {
            var next = tutorialNextKey;
            ReleaseTutorialKey();
            if (next is { } nextKey)
            {
                tutorialHeldKey = nextKey;
                tutorialKeyReleaseUtc = now.AddSeconds(2);
                log.Information($"[ChocoboRace] Tutorial steering continuation; input={nextKey}");
                GameHelpers.KeyDown(nextKey);
            }
        }
        if (now < tutorialPromptCheckUtc) return;
        tutorialPromptCheckUtc = now.AddSeconds(1);
        var addonLabels = Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.Addon>();
        if (GameHelpers.IsAddonVisible("SelectString") &&
            GameHelpers.TryGetAddonText("SelectString", 2, out var prompt) && prompt == addonLabels.GetRow(9111).Text.ExtractText())
        {
            ReleaseTutorialKey();
            tutorialPromptIndex = -1;
            GameHelpers.TrySelectNativeListEntry("SelectString", addonLabels.GetRow(4).Text.ExtractText());
            return;
        }
        var chat = FFXIVClientStructs.FFXIV.Client.UI.Misc.RaptureLogModule.Instance();
        if (chat == null) return;
        var instructions = Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.NpcYell>();
        var acceleratePrompt = instructions.GetRow(2384).Text.ExtractText().ReplaceLineEndings(" ");
        var slowDownPrompt = instructions.GetRow(2411).Text.ExtractText().ReplaceLineEndings(" ");
        var steerPrompt = instructions.GetRow(2412).Text.ExtractText().ReplaceLineEndings(" ");
        var jumpPanelPrompt = instructions.GetRow(2414).Text.ExtractText().ReplaceLineEndings(" ");
        var jumpCofferPrompt = instructions.GetRow(2415).Text.ExtractText().ReplaceLineEndings(" ");
        var newest = checked((int)chat->GetCurrentLogIndex());
        for (var index = newest; index >= Math.Max(0, newest - 100) && index > tutorialPromptIndex; --index)
        {
            if (!chat->GetLogMessageDetail(index, out _, out var bytes, out var kind, out _, out _, out _) ||
                kind != (ushort)Dalamud.Game.Text.XivChatType.SystemMessage) continue;
            var message = Dalamud.Game.Text.SeStringHandling.SeString.Parse(bytes).TextValue.Trim().ReplaceLineEndings(" ");
            if (message.Length == 0) continue;
            var steerBothWays = message == steerPrompt;
            InputId? inputId = message == slowDownPrompt || message.Contains("Move Back", StringComparison.Ordinal) ? InputId.MOVE_BACK :
                message == acceleratePrompt || message.Contains("Move Forward", StringComparison.Ordinal) ? InputId.MOVE_FORE :
                steerBothWays || message.Contains("Move Left", StringComparison.Ordinal) ? InputId.MOVE_LEFT :
                message.Contains("Move Right", StringComparison.Ordinal) ? InputId.MOVE_RIGHT :
                message == jumpPanelPrompt || message == jumpCofferPrompt || message.Contains("Jump key", StringComparison.Ordinal) ? InputId.JUMP : null;
            if (inputId == null) continue;
            var key = ReadTutorialKey(inputId.Value);
            if (key == null)
            {
                NextContinuationUtc = DateTime.MaxValue;
                Defer($"Tutorial {inputId} has no unmodified keyboard binding available.");
                return;
            }
            tutorialPromptIndex = index;
            ReleaseTutorialKey();
            GameHelpers.KeyUp(VirtualKey.W);
            tutorialHeldKey = key;
            tutorialNextKey = inputId == InputId.MOVE_LEFT && (steerBothWays || message.Contains("Move Right", StringComparison.Ordinal))
                ? ReadTutorialKey(InputId.MOVE_RIGHT) : null;
            tutorialKeyReleaseUtc = now.AddSeconds(inputId == InputId.MOVE_FORE ? 25 : 2);
            log.Information($"[ChocoboRace] Tutorial instruction {index}: {message}; binding={inputId}; input={key}");
            GameHelpers.KeyDown(key.Value);
            return;
        }
    }

    private ChokeAboTargetCycleCallResult RequestTargetCycle(CharacterConfig config)
    {
        var requestedAt = DateTime.UtcNow;
        var result = chokeAboIpcClient.EnsureTargetCycle(progressionContentId, config, resume: resumeTargetCycle,
            startNewBatch: startNewProductionBatch, collectAndPause: collectAndPauseForBatch,
            enforceTestAllowance: testAllowanceEnabled());
        if (result.Succeeded)
        {
            resumeTargetCycle = false;
            startNewProductionBatch = false;
            if (result.Status is { ContentId: var contentId, Phase: ChokeAboTargetCyclePhase.Planning
                    or ChokeAboTargetCyclePhase.PurchasingFeed or ChokeAboTargetCyclePhase.Feeding
                    or ChokeAboTargetCyclePhase.RetirementPendingCapture or ChokeAboTargetCyclePhase.CoveringPendingCapture
                    or ChokeAboTargetCyclePhase.CoveringWait or ChokeAboTargetCyclePhase.AdoptionPendingCapture
                    or ChokeAboTargetCyclePhase.RegistrationPendingCapture or ChokeAboTargetCyclePhase.PurchasingSupplies }
                && contentId == progressionContentId)
            {
                // Choke-abo V3 expires an accepted request ten seconds after the ensure call.
                targetCycleLeaseUntilUtc = requestedAt.AddSeconds(10);
            }
        }
        return result;
    }

    private bool HandleTargetCycleResult(ChokeAboTargetCycleCallResult result)
    {
        if (!collectAndPauseForBatch && result.Succeeded && result.Status is { RacingRank: >= 40, Phase: ChokeAboTargetCyclePhase.Blocked } &&
            !QuestManager.IsQuestComplete(576))
        {
            resumeTargetCycle = true;
            if (BeginPrerequisiteIfNeeded()) return IsActive;
        }
        if (result.Status?.Phase == ChokeAboTargetCyclePhase.Paused || collectAndPauseForBatch &&
            (!result.Succeeded || result.Status?.Phase is ChokeAboTargetCyclePhase.Blocked or ChokeAboTargetCyclePhase.TargetReady))
        {
            configManager.GetActiveConfig().ChocoboProgressionPaused = true;
            configManager.SaveCurrentAccount();
        }
        var decision = ChocoboTargetCyclePolicy.DecideHandoff(result, currentAttempt, maxAttempts);
        targetCycleStatusReason = string.IsNullOrWhiteSpace(decision.Reason)
            ? "Choke-abo returned no target-cycle reason."
            : decision.Reason;

        switch (decision.Action)
        {
            case ChocoboTargetHandoffAction.Wait:
                if (state != ChocoboState.WaitingForTargetCycle)
                    SetState(ChocoboState.WaitingForTargetCycle);
                nextTargetStatusPollAt = DateTime.UtcNow.AddSeconds(1);
                return true;

            case ChocoboTargetHandoffAction.Race:
                targetReadyForBatch |= decision.TargetReady;
                log.Information($"[ChocoboRace] Choke-abo yielded racing: {targetCycleStatusReason}");
                BeginNextRace();
                return true;

            case ChocoboTargetHandoffAction.Complete:
                if (result.Status?.ProgressionComplete == true || result.Status?.ProductionComplete == true)
                {
                    configManager.GetActiveConfig().ChocoboProgressionPaused = true;
                    configManager.SaveCurrentAccount();
                }
                log.Information($"[ChocoboRace] Daily race batch completed after Choke-abo handoff: {targetCycleStatusReason}");
                SetState(ChocoboState.Complete);
                return true;

            default:
                waitingForChokeAbo = !result.Succeeded && !chokeAboIpcClient.IsV3Available;
                NextContinuationUtc = result.Status?.NextCoveringEligibilityUtc?.UtcDateTime ?? DateTime.MaxValue;
                return Defer(targetCycleStatusReason);
        }
    }

    private bool Defer(string reason)
    {
        if (state != ChocoboState.Deferred || targetCycleStatusReason != reason)
            log.Information($"[ChocoboRace] Deferred: {reason}");
        targetCycleStatusReason = reason;
        SetState(ChocoboState.Deferred);
        return false;
    }

    private void TrackAllowance(bool forceSave = false)
    {
        var now = DateTime.UtcNow;
        if (progressionContentId == 0)
        {
            if (!Plugin.ClientState.IsLoggedIn || !Plugin.PlayerState.IsLoaded ||
                string.IsNullOrEmpty(configManager.CurrentCharacterKey)) return;
            var current = configManager.GetActiveConfig();
            if (current.ChocoboAutomationMode != ChocoboAutomationMode.TargetPedigree || !current.ChocoboRacePending) return;
            progressionContentId = Plugin.PlayerState.ContentId;
            progressionAccount = configManager.CurrentAccountId;
            progressionCharacter = configManager.CurrentCharacterKey;
            allowanceDirty |= ChocoboDailyAllowance.Sample(current, now,
                !GameHelpers.IsAddonVisible("RaceChocoboResult") &&
                (IsRacingTerritory() && condition[ConditionFlag.BoundByDuty] || IsQueued() && HasOwnedNativeQueue()), testAllowanceEnabled(), afterReload: true);
        }
        if (!configManager.Accounts.TryGetValue(progressionAccount, out var account) ||
            !account.Characters.TryGetValue(progressionCharacter, out var config)) return;
        var activity = testAllowanceEnabled() && Plugin.ClientState.IsLoggedIn && Plugin.PlayerState.ContentId == progressionContentId &&
            !GameHelpers.IsAddonVisible("RaceChocoboResult") &&
            (IsRacingTerritory() && condition[ConditionFlag.BoundByDuty] || IsQueued() && HasOwnedNativeQueue());
        var activityChanged = config.ChocoboRacePending != activity;
        allowanceDirty |= ChocoboDailyAllowance.Sample(config, now, activity, testAllowanceEnabled());
        if (activityChanged || allowanceDirty && (forceSave || now - allowanceSaveUtc >= TimeSpan.FromSeconds(5)))
        {
            configManager.SaveAccount(progressionAccount);
            allowanceSaveUtc = now;
            allowanceDirty = false;
        }
    }

    private void ReconcileReloadAllowance(CharacterConfig config)
    {
        var now = DateTime.UtcNow;
        ChocoboDailyAllowance.Sample(config, now, !GameHelpers.IsAddonVisible("RaceChocoboResult"), testAllowanceEnabled(), afterReload: true);
        configManager.SaveCurrentAccount();
    }

    private static bool IsRacingTerritory() => Plugin.ClientState.TerritoryType is 389 or 390 or 391 or 417;

    private unsafe bool OpenOrdinaryRaceDutyFinder()
    {
        var agent = AgentContentsFinder.Instance();
        var finder = ContentsFinder.Instance();
        if (agent == null || finder == null || HasActiveNativeQueue(finder->QueueInfo.QueueState) ||
            IsQueued() || !GameHelpers.IsPlayerAvailable())
            return false;

        ordinarySelectionClearRequested = false;
        ordinaryRowCheckRequested = false;
        ordinaryQueueBeforeJoin = 0;
        ordinaryOwnedQueue = 0;
        ordinaryPoppedCourse = 0;
        ordinaryRaceAdmitted = false;
        agent->OpenRouletteDuty(RandomRaceRouletteId);
        log.Information($"[ChocoboRace] Opening reward-bearing Random (roulette {RandomRaceRouletteId})");
        return true;
    }

    private unsafe void UpdateOrdinaryRaceRegistration(double elapsed)
    {
        var finder = ContentsFinder.Instance();
        var agent = AgentContentsFinder.Instance();
        if (finder == null || agent == null)
        {
            FailOrdinaryRace("The native Duty Finder is unavailable.");
            return;
        }

        var now = DateTime.UtcNow;
        if (joinAttempted)
        {
            if (TryReadOrdinaryQueue(out ordinaryOwnedQueue))
            {
                log.Information($"[ChocoboRace] Verified reward-bearing queue {ordinaryOwnedQueue}");
                SetState(ChocoboState.WaitingForDutyPop);
            }
            else if (now - lastJoinRetry >= TimeSpan.FromSeconds(20))
                FailOrdinaryRace("Join was dispatched but the native queue did not confirm the requested race.");
            return;
        }

        if (HasActiveNativeQueue(finder->QueueInfo.QueueState) || IsQueued() || condition[ConditionFlag.BoundByDuty])
        {
            FailOrdinaryRace("An external duty or queue became active before Join.");
            return;
        }

        if (elapsed >= 30)
        {
            FailOrdinaryRace($"Could not verify the single reward-bearing Random selection. " +
                $"Duty Finder reported {agent->SelectedDuty.ContentType}:{agent->SelectedDuty.Id} with {agent->SelectedContent.Count} checked entries.");
            return;
        }

        if (elapsed < 0.5 || now - lastJoinRetry < TimeSpan.FromMilliseconds(500) ||
            !GameHelpers.IsAddonReady("ContentsFinder") || !GameHelpers.IsAddonVisible("ContentsFinder"))
            return;

        var checkedCount = agent->SelectedContent.Count;
        if (checkedCount > 0 && (checkedCount != 1 || !IsRandomRaceRoulette(agent->SelectedContent[0])))
        {
            if (!ordinarySelectionClearRequested && GameHelpers.TryFireReadyAddonCallback("ContentsFinder", true, 12, 1))
            {
                ordinarySelectionClearRequested = true;
                lastJoinRetry = now;
            }
            return;
        }

        if (IsRandomRaceRoulette(agent->SelectedDuty) && checkedCount == 1)
        {
            ordinaryQueueBeforeJoin = finder->QueueInfo.EnteredQueueTimestamp;
            if (!GameHelpers.TryClickNativeButton("ContentsFinder", null, 74))
            {
                FailOrdinaryRace("The observed Duty Finder Join control is unavailable.");
                return;
            }
            joinAttempted = true;
            lastJoinRetry = now;
            return;
        }

        var sheet = Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.ContentRoulette>();
        if (!sheet.TryGetRow(RandomRaceRouletteId, out var roulette))
        {
            FailOrdinaryRace("The reward-bearing Random roulette row is unavailable.");
            return;
        }
        var label = roulette.Category.ToString().Trim();
        if (label.Length == 0)
            return;

        if (!IsRandomRaceRoulette(agent->SelectedDuty))
        {
            if (!dutySelected && GameHelpers.TrySelectNativeListEntry("ContentsFinder", label))
            {
                dutySelected = true;
                lastJoinRetry = now;
            }
        }
        else if (!ordinaryRowCheckRequested && GameHelpers.TryCheckNativeListRow("ContentsFinder", label, 5))
        {
            ordinaryRowCheckRequested = true;
            lastJoinRetry = now;
        }
    }

    private static bool HasActiveNativeQueue(ContentsFinderQueueState state)
        => state is ContentsFinderQueueState.Pending or
            ContentsFinderQueueState.Queued or
            ContentsFinderQueueState.Ready or
            ContentsFinderQueueState.Accepted;

    internal static bool IsRandomRaceRoulette(ContentsId entry)
        => entry.ContentType == ContentsType.Roulette && entry.Id == RandomRaceRouletteId;

    // These are the thirteen rank brackets for the three regular courses.
    // A course ID proves the venue. The owned roulette proves reward eligibility.
    internal static bool IsRegularRacingCourse(uint cfc)
        => cfc is >= FirstRacingCourseCfcId and <= LastRacingCourseCfcId;

    private unsafe bool TryReadOrdinaryQueue(out int timestamp)
    {
        timestamp = 0;
        var finder = ContentsFinder.Instance();
        if (!joinAttempted || finder == null)
            return false;
        var queue = &finder->QueueInfo;
        if (!HasActiveNativeQueue(queue->QueueState) || !ConfirmsOrdinaryRaceQueue(
                ordinaryQueueBeforeJoin, queue->EnteredQueueTimestamp, queue->QueuedContentRouletteId, queue->QueuedEntries))
            return false;
        timestamp = queue->EnteredQueueTimestamp;
        return true;
    }

    internal static bool ConfirmsOrdinaryRaceQueue(int previousTimestamp, int observedTimestamp, byte rouletteId, ReadOnlySpan<ContentsId> entries)
    {
        if (observedTimestamp <= 0 || observedTimestamp == previousTimestamp || rouletteId is not (0 or RandomRaceRouletteId))
            return false;
        var matching = false;
        foreach (var entry in entries)
        {
            if (entry.Id == 0)
                continue;
            if (matching || !IsRandomRaceRoulette(entry))
                return false;
            matching = true;
        }
        return matching || rouletteId == RandomRaceRouletteId;
    }

    private unsafe bool TryReadOrdinaryRacePop(out uint course)
    {
        course = 0;
        var finder = ContentsFinder.Instance();
        var addon = Plugin.GameGui.GetAddonByName("ContentsFinderConfirm");
        if (finder == null || addon.IsNull || !addon.IsVisible || !addon.IsReady)
            return false;

        var queue = &finder->QueueInfo;
        if (!MatchesOrdinaryRaceQueueStamp(
            ordinaryOwnedQueue, queue->EnteredQueueTimestamp, queue->QueuedContentRouletteId))
            return false;
        var pop = queue->PoppedQueueEntry;
        var matchingTitle = queue->QueueState == ContentsFinderQueueState.Ready && pop.Id == 0
            && HasOrdinaryRaceTitle((AddonContentsFinderConfirm*)addon.Address);
        if (!IsOrdinaryRaceConfirmationReady(queue->QueueState, pop, matchingTitle))
            return false;

        if (pop.ContentType == ContentsType.Regular)
            course = pop.Id;
        return true;
    }

    internal static bool MatchesOrdinaryRaceQueueStamp(int ownedTimestamp, int observedTimestamp, byte rouletteId)
        => ownedTimestamp > 0 && ownedTimestamp == observedTimestamp &&
            (rouletteId == 0 || IsOrdinaryRaceConfirmationRoulette(rouletteId));

    // A populated native pop and the ready addon can arrive before the queue state changes.
    // Only the Ready state can use the title when the native pop ID is missing.
    internal static bool IsOrdinaryRaceConfirmationReady(ContentsFinderQueueState state, ContentsId pop, bool matchingTitle)
        => (state is ContentsFinderQueueState.Queued or ContentsFinderQueueState.Ready)
            && MatchesOrdinaryRacePop(pop, state == ContentsFinderQueueState.Ready && matchingTitle);

    internal static bool MatchesOrdinaryRacePop(ContentsId pop, bool matchingTitle)
        => pop.Id == 0 ? matchingTitle :
            pop.ContentType == ContentsType.Roulette && IsOrdinaryRaceConfirmationRoulette(pop.Id) ||
            pop.ContentType == ContentsType.Regular && IsRegularRacingCourse(pop.Id);

    private static bool IsOrdinaryRaceConfirmationRoulette(uint id)
        => id is RandomRaceRouletteId or RandomRaceConfirmationRouletteId;

    private static unsafe bool HasOrdinaryRaceTitle(AddonContentsFinderConfirm* addon)
    {
        if (addon->AtkTextNode230 == null)
            return false;
        var title = addon->AtkTextNode230->NodeText.ToString().Trim();
        if (title.Length == 0)
            return false;
        var duties = Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.ContentFinderCondition>();
        for (var id = (uint)FirstRacingCourseCfcId; id <= LastRacingCourseCfcId; id++)
            if (duties.TryGetRow(id, out var duty) && duty.Name.ExtractText().Trim() == title)
                return true;
        return false;
    }

    private unsafe bool IsInConfirmedOrdinaryRace()
    {
        var game = GameMain.Instance();
        if (!condition[ConditionFlag.BoundByDuty] || game == null)
            return false;
        var cfc = game->CurrentContentFinderConditionId;
        return IsRegularRacingCourse(cfc) && (ordinaryPoppedCourse == 0 || ordinaryPoppedCourse == cfc);
    }

    private void FailOrdinaryRace(string reason)
    {
        log.Warning($"[ChocoboRace] {reason}");
        SetState(ChocoboState.Failed);
    }

    private static unsafe bool HasOnlySagoliiSelection()
    {
        var agent = AgentContentsFinder.Instance();
        if (agent == null || agent->SelectedDuty.ContentType != ContentsType.Roulette || agent->SelectedDuty.Id != SagoliiRouletteId) return false;
        var count = 0;
        foreach (var entry in agent->SelectedContent)
        {
            if (++count > 1 || entry.ContentType != ContentsType.Roulette || entry.Id != SagoliiRouletteId) return false;
        }
        return count == 1;
    }

    internal bool CanReconcileRacingActivity()
    {
        var config = configManager.GetActiveConfig();
        return config.Enabled && config.EnableChocoboRacing &&
            config.ChocoboAutomationMode == ChocoboAutomationMode.TargetPedigree &&
            (condition[ConditionFlag.BoundByDuty] && IsRacingTerritory() || IsQueued() && HasOwnedNativeQueue());
    }

    private bool IsQueued() => condition[ConditionFlag.InDutyQueue] || condition[ConditionFlag.WaitingForDutyFinder] || condition[ConditionFlag.WaitingForDuty] ||
        GameHelpers.IsAddonVisible("ContentsFinderConfirm");

    private static unsafe bool TryLeaveNativeRaceResult()
    {
        var handle = Plugin.GameGui.GetAddonByName("RaceChocoboResult");
        if (handle.IsNull || !handle.IsReady || !handle.IsVisible) return false;
        var addon = (FFXIVClientStructs.FFXIV.Client.UI.AddonRaceChocoboResult*)handle.Address;
        var button = addon->LeaveButton;
        return button != null && button->OwnerNode != null && button->IsEnabled &&
            GameHelpers.TryClickNativeButton("RaceChocoboResult", null, button->OwnerNode->NodeId);
    }

    private static unsafe bool HasOwnedNativeQueue()
    {
        var finder = ContentsFinder.Instance();
        if (finder == null) return false;
        // ContentType 19 includes other Gold Saucer duties. Check the actual
        // racing territories before cancelling a queue owned by this workflow.
        bool Racing(uint id) => Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.ContentFinderCondition>()
            .GetRowOrDefault(id)?.TerritoryType.RowId is 389 or 390 or 391 or 417;
        bool Owned(ContentsType type, uint id) => type == ContentsType.Regular && Racing(id) ||
            type == ContentsType.Roulette && id == SagoliiRouletteId;
        var queued = false;
        foreach (var entry in finder->QueueInfo.QueuedEntries)
        {
            if (entry.Id == 0) continue;
            if (!Owned(entry.ContentType, entry.Id)) return false;
            queued = true;
        }
        return queued || GameHelpers.IsAddonVisible("ContentsFinderConfirm") &&
            Owned(finder->QueueInfo.PoppedQueueEntry.ContentType, finder->QueueInfo.PoppedQueueEntry.Id);
    }

    private unsafe bool CancelOwnedQueue()
    {
        if (IsRacingTerritory() || !targetCycleEnabledForBatch || Plugin.PlayerState.ContentId != progressionContentId) return false;
        var waiting = IsQueued();
        if (!waiting) return true;
        if (!HasOwnedNativeQueue())
        {
            targetCycleStatusReason = "Queue ownership could not be reconciled; no new race will be admitted.";
            return false;
        }
        if (!queueCancellationRequested)
        {
            queueCancellationRequested = true;
            ContentsFinder.Instance()->QueueInfo.CancelQueue();
        }
        return false;
    }
}
