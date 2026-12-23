using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;
using VERMAXION.IPC;
using VERMAXION.Models;
using VERMAXION.CustomDeliveries;
using VERMAXION.Beastmaster;
using static VERMAXION.Services.GameHelpers;
using Quest = Lumina.Excel.Sheets.Quest;

namespace VERMAXION.Services;

public class VermaxionEngine
{
    private bool retainerSuppressionRequired;
    private bool retainerlessTimerRun;
    private ulong retainerlessTimerCharacterId;
    private string retainerlessTimerAccountId = string.Empty;
    internal bool IsRetainerlessTimerRun => IsRunning && retainerlessTimerRun;
    internal DateTime? LastRetainerlessTimerRunCompletedAtUtc { get; private set; }
    private bool TimerRunWithoutAutoRetainer => retainerlessTimerRun &&
        !autoRetainerIPC.SuppressionOwnedByVermaxion &&
        !Plugin.PluginInterface.InstalledPlugins.Any(plugin => plugin.InternalName == "AutoRetainer");
    private bool suppressionReleasedForHandoff;
    private bool retainerCleanupPending;
    private bool retainerUiOwned;
    private ulong retainerWorkCharacterId;
    private string retainerCleanupStatus = string.Empty;
    internal bool RequiresAutoRetainerSuppression => IsRunning && !suppressionReleasedForHandoff &&
        !TimerRunWithoutAutoRetainer &&
        (activePhaseFilter == RunTaskPhaseFilter.BeforeAR || retainerSuppressionRequired);

    internal void NotifyRetainerOwnershipLost(string reason)
    {
        retainerListingRefillService.SuspendForOwnershipLoss(reason);
        handoffQuietSince = DateTime.MinValue;
        nagReturnSettledSince = DateTime.MinValue;
    }

    private string? GetRetainerControlBlocker(bool waitingForRoute = false)
        => TimerRunWithoutAutoRetainer ? null : RetainerControlPolicy.GetBlocker(autoRetainerIPC.GetSuppressionSnapshot(),
            autoRetainerIPC.ReadBusyState(), arService.IsProcessing, waitingForRoute);

    public Func<string?> StartBlocker { get; set; } = static () => null;
    private static readonly TimeSpan HandoffQuietPeriod = TimeSpan.FromSeconds(2);
    private const uint MiniCactpotUnlockQuestId = 66024;
    private const uint JumboCactpotUnlockQuestId = 66025;
    private const uint FashionReportUnlockQuestId = 68617;
    private static readonly TimeSpan HandoffBlockerLogThrottle = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan HandoffBlockerWarningThrottle = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan NagYourMomLostStatusGrace = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan NagYourMomLostStatusLogThrottle = TimeSpan.FromSeconds(30);
    private bool seriesRankTestPending;
    private ulong seriesRankTestCharacterId;
    private DateTime nextSeriesRankTestCheckAt;
    private bool nagYourMomWaitingForSeriesRank;
    private bool nagYourMomWindowExpired;
    private DateTime? nagYourMomQueueDeadlineUtc;
    private static readonly string[] NagYourMomRouteOrder =
    [
        MomRunRoutes.CasualCc,
        MomRunRoutes.Frontline,
        MomRunRoutes.RivalWings,
    ];

    private static readonly string[] StartupMiscCommands =
    [
        "/dduck stop",
        "/rotation Cancel",
        "/at enable",
        "/vbmai off",
        "/bmrai off",
        "/wrath auto off",
		//"/vnavmesh stop",
		"/visland stop",
        "/ad stop",
        "/sice stop",
        "/ochillegal off",
        "/fr off",
		"/rotation Settings StartOnCountdown False",
    ];

    private static readonly string[] TaskOwnedAddonNames =
    [
        "SelectString",
        "SelectIconString",
        "SelectYesno",
        "Talk",
        "JournalAccept",
        "Request",
        "FreeCompany",
        "FreeCompanyAction",
        "FreeCompanyExchange",
        "ContentsFinder",
        "ContentsFinderConfirm",
        "GoldSaucerInfo",
        "RaceChocoboResult",
        "ChocoboResult",
        "LovmResult",
        "LotteryDaily",
        "LotteryWeeklyInput",
        "LotteryWeeklyRewardList",
        "FashionCheck",
        "FashionCheckScoreGauge",
        "Shop",
        "RetainerList",
        "RetainerSellList",
        "RetainerSell",
        "RetainerItemTransferList",
        "InventoryRetainerLarge",
        "InventoryRetainer",
        "RetainerGrid0",
        "RetainerGrid1",
        "RetainerGrid2",
        "RetainerGrid3",
        "RetainerGrid4",
        "RetainerCrystalGrid",
        "RetainerTaskAsk",
        "RetainerTaskResult",
        "ContextMenu",
        "RecommendEquip",
        "SatisfactionSupply",
        "SatisfactionSupplyResult",
    ];

    private static readonly Dictionary<string, EngineState> TaskStateById = new()
    {
        [PostProcessTaskOrder.RefillListings] = EngineState.RunningRetainerListingRefill,
        [PostProcessTaskOrder.RetainerEquipping] = EngineState.RunningRetainerEquipping,
        [PostProcessTaskOrder.FCBuffRefill] = EngineState.RunningFCBuff,
        [PostProcessTaskOrder.VendorStock] = EngineState.RunningVendorStock,
        [PostProcessTaskOrder.SilverChocoboFeathers] = EngineState.RunningSilverChocoboFeathers,
        [PostProcessTaskOrder.RegisterRegistrables] = EngineState.RunningRegisterRegistrables,
        [PostProcessTaskOrder.GearUpdater] = EngineState.RunningGearUpdater,
        [PostProcessTaskOrder.HighestCombatJob] = EngineState.RunningHighestCombatJob,
        [PostProcessTaskOrder.CurrentJobEquipment] = EngineState.RunningCurrentJobEquipment,
        [PostProcessTaskOrder.AlliedSociety] = EngineState.RunningAlliedSociety,
        [PostProcessTaskOrder.SeasonalGear] = EngineState.RunningSeasonalGear,
        [PostProcessTaskOrder.AfterArPark] = EngineState.RunningAfterArPark,
        [PostProcessTaskOrder.MinionRoulette] = EngineState.RunningMinionRoulette,
        [PostProcessTaskOrder.VerminionQueue] = EngineState.RunningVerminion,
        [PostProcessTaskOrder.MiniCactpot] = EngineState.RunningMiniCactpot,
        [PostProcessTaskOrder.JumboCactpot] = EngineState.RunningJumboCactpot,
        [PostProcessTaskOrder.FashionReport] = EngineState.RunningFashionReport,
        [PostProcessTaskOrder.CustomDeliveries] = EngineState.RunningCustomDeliveries,
        [PostProcessTaskOrder.ChocoboStables] = EngineState.RunningChocoboStables,
        [PostProcessTaskOrder.IslandSanctuary] = EngineState.RunningIslandSanctuary,
        [PostProcessTaskOrder.ChocoboRacing] = EngineState.RunningChocoboRacing,
        [PostProcessTaskOrder.Beastmaster] = EngineState.RunningBeastmaster,
        [PostProcessTaskOrder.BeastmasterWeekly] = EngineState.RunningBeastmasterWeekly,
        [PostProcessTaskOrder.LootGoblinMapGather] = EngineState.RunningLootGoblinMapGather,
        [PostProcessTaskOrder.NagYourMom] = EngineState.RunningNagYourMom,
        [PostProcessTaskOrder.NagYourDad] = EngineState.RunningNagYourDad,
    };

    private static readonly Dictionary<EngineState, string> TaskIdByState =
        TaskStateById.ToDictionary(pair => pair.Value, pair => pair.Key);

    private readonly IPluginLog log;
    private readonly Configuration configuration;
    private readonly ConfigManager configManager;
    private readonly ResetDetectionService resetService;
    private readonly FCBuffService fcBuffService;
    private readonly FCBuffInventoryService fcBuffInventoryService;
    private readonly VerminionService verminionService;
    private readonly CactpotService cactpotService;
    private readonly ChocoboRaceService chocoboRaceService;
    private readonly ChokeAboIpcClient chokeAboIpcClient;
    private readonly FashionReportService fashionReportService;
    private readonly CustomDeliveriesService customDeliveriesService;
    private readonly ChocoboStablesService chocoboStablesService;
    private bool stablesScanRequested;
    private readonly VendorStockService vendorStockService;
    private readonly FishingService fishingService;
    private readonly RegisterRegistrablesService registerRegistrablesService;
    private readonly GearUpdaterService gearUpdaterService;
    private readonly HighestCombatJobService highestCombatJobService;
    private readonly CurrentJobEquipmentService currentJobEquipmentService;
    private readonly SeasonalGearService seasonalGearService;
    private readonly AlliedSocietyService alliedSocietyService;
    private readonly AfterArParkService afterArParkService;
    private readonly MinionRouletteService minionRouletteService;
    private readonly IEquipmentAutomationRuntime equipmentRuntime;
    private readonly RetainerListingRefillService retainerListingRefillService;
    private readonly RetainerEquippingService retainerEquippingService;
    private readonly WorkshopBellService workshopBellService;
    private readonly ARPostProcessService arService;
    private readonly YesAlreadyIPC yesAlreadyIPC;
    private readonly IClientState clientState;
    private readonly MomIPCClient momIPCClient;
    private readonly DadIPCClient dadIPCClient;
    private readonly LootGoblinMapGatherService lootGoblinMapGatherService;
    private readonly AutoRetainerIPC autoRetainerIPC;
    private readonly VNavmeshIPC vNavmeshIPC;
    private readonly LifestreamIPC lifestreamIPC;
    private readonly VermaxionIncidentWriter incidentWriter;
    private readonly Plugin plugin;
    private BeastmasterTaskFrequency beastmasterRunFrequency;
    private ulong beastmasterRunOwner;
    private GearsetSnapshot? beastmasterGearset;
    private readonly GearsetConfirmationWindow beastmasterGearsetConfirmation = new();
    private DateTime beastmasterGearsetRequestedAt;
    private string beastmasterGearsetError = string.Empty;

    private EngineState state = EngineState.Idle;
    private RunTaskPhaseFilter activePhaseFilter = RunTaskPhaseFilter.All;
    private DateTime stateEnteredAt = DateTime.MinValue;
    private CharacterConfig? activeConfig = null;
    private bool weeklyResetDetected = false;
    private bool dailyResetDetected = false;
    private bool nagYourMomRequestIssued = false;
    private string nagYourMomActiveRequestId = string.Empty;
    private string nagYourMomActiveRoute = MomRunRoutes.CasualCc;
    private int nagYourMomRequestedRuns = 0;
    private int nagYourMomLastCompletedRuns = 0;
    private int nagYourMomRouteCursor = 0;
    private DateTime nagYourMomLostStatusSince = DateTime.MinValue;
    private DateTime nagYourMomLostStatusLastLoggedAt = DateTime.MinValue;
    private DadSelectionExecution? activeDadExecution;
    private DateTime nagReturnStartedAt = DateTime.MinValue;
    private DateTime nagReturnSettledSince = DateTime.MinValue;
    private bool nagReturnCommandIssued;
    private bool nagReturnActivityObserved;
    private ulong nagReturnContentId;
    private Vector3 nagReturnPosition;
    private uint nagReturnTerritory;
    private bool taskStartHoldLogged = false;
    private EngineState taskStartHoldState = EngineState.Idle;
    private JumboCactpotRouteDecision? activeJumboCactpotRoute = null;
    private DateTime handoffQuietSince = DateTime.MinValue;
    private DateTime handoffBlockerLastLoggedAt = DateTime.MinValue;
    private DateTime handoffMovementStopLastIssuedAt = DateTime.MinValue;
    private EngineState? ownedCleanupHandoffTask;
    private string handoffBlockerReason = string.Empty;
    private DateTime handoffBlockerSince = DateTime.MinValue;
    private DateTime handoffBlockerLastWarningAt = DateTime.MinValue;
    private DateTime orphanResultSettlingSince = DateTime.MinValue;
    private DateTime orphanResultLastPollAt = DateTime.MinValue;
    private DateTime orphanResultLastCallbackAt = DateTime.MinValue;
    private OceanFishingResultAddonSnapshot orphanResultAddonSnapshot = OceanFishingResultAddonSnapshot.NotPolled;
    private bool orphanResultCallbackDispatched;
    private bool orphanResultClosureLogged;
    private bool orphanResultTimeoutLogged;
    private readonly List<EngineState> runQueue = [];
    private int runQueueIndex = -1;
    private bool currentTaskOwnedWorkStarted;
    private bool runOwnedWorkStarted;
    private bool runHadFailure;
    private RunOutcome pendingRunOutcome = RunOutcome.None;
    private string pendingRunSummary = string.Empty;
    private bool requireEnabledConfig;
    private AutomationRunScope activeRunScope = AutomationRunScope.Full;
    private DateTime watchdogLastProgressAt = DateTime.MinValue;
    private string watchdogLastSignature = string.Empty;
    private string watchdogPauseReason = string.Empty;
    private readonly IReadOnlyDictionary<string, EngineTaskBinding> taskBindings;
    private bool miscHookRan;

    private sealed record EngineTaskBinding(
        string Id,
        EngineState State,
        Func<CharacterConfig, TaskEligibility> Eligibility,
        Action Tick,
        Action Reset,
        Action Cancel,
        Action Cleanup,
        Func<string> Status,
        Func<string> WatchdogProgress);

    public enum EngineState
    {
        Idle,
        Starting,
        CheckingResets,
        RunningFCBuff,
        RunningVendorStock,
        RunningRegisterRegistrables,
        RunningGearUpdater,
        RunningHighestCombatJob,
        RunningCurrentJobEquipment,
        RunningAlliedSociety,
        RunningSeasonalGear,
        RunningAfterArPark,
        RunningMinionRoulette,
        RunningRetainerListingRefill,
        RunningRetainerEquipping,
        RunningVerminion,
        RunningMiniCactpot,
        RunningJumboCactpot,
        RunningFashionReport,
        RunningCustomDeliveries,
        RunningChocoboStables,
        RunningChocoboRacing,
        RunningBeastmaster,
        RunningBeastmasterWeekly,
        RunningLootGoblinMapGather,
        RunningNagYourMom,
        RunningNagYourDad,
        SettlingTask,
        SettlingFinalHandoff,
        SignalingARDone,
        Complete,
        Error,
        RunningIslandSanctuary,
        RunningSilverChocoboFeathers,
    }

    private enum RunTaskPhaseFilter
    {
        All,
        BeforeAR,
        AfterAR,
    }

    private sealed record NagYourMomRoutePlan(
        string Route,
        string Label,
        int RemainingRuns,
        bool StopAtSeriesRank25);

    public EngineState State => state;
    public bool IsRunning => state != EngineState.Idle;
    internal bool CanHandleItemRequests => IsRunning && pendingRunOutcome is not (RunOutcome.Cancelled or RunOutcome.Failed);
    public string StatusText { get; private set; } = "Idle";
    public string NagYourMomStatusText { get; private set; } = "Idle";
    public string NagYourDadStatusText { get; private set; } = "Idle";
    public RunOutcome LastRunOutcome { get; private set; } = RunOutcome.None;
    public string LastRunSummary { get; private set; } = "No run recorded";
    public DateTime? LastRunCompletedAtUtc { get; private set; }
    public string ActiveHandoffBlocker => handoffBlockerReason;
    public bool OwnsActiveWork => IsRunning || runOwnedWorkStarted || arService.IsProcessing;
    public bool OwnsLiveWork => OwnsActiveWork || autoRetainerIPC.SuppressionOwnedByVermaxion;
    internal bool OwnsBeastmasterTask => state is EngineState.RunningBeastmaster or EngineState.RunningBeastmasterWeekly;
    public AutomationRegistryValidation RegistryValidation { get; }
    public bool RegistryReady => RegistryValidation.IsValid;
    public string RegistryDiagnostic => RegistryValidation.Message;
    public IReadOnlyList<AutomationPlanEntry> LastPlan { get; private set; } = [];
    public IReadOnlyCollection<string> RegisteredTaskIds => taskBindings.Keys.ToArray();
    
    public bool IsRunningDebug => IsRunning; // For debugging

    public VermaxionEngine(
        IPluginLog log,
        Configuration configuration,
        ConfigManager configManager,
        ResetDetectionService resetService,
        FCBuffService fcBuffService,
        FCBuffInventoryService fcBuffInventoryService,
        VerminionService verminionService,
        CactpotService cactpotService,
        ChocoboRaceService chocoboRaceService,
        ChokeAboIpcClient chokeAboIpcClient,
        FashionReportService fashionReportService,
        CustomDeliveriesService customDeliveriesService,
        ChocoboStablesService chocoboStablesService,
        VendorStockService vendorStockService,
        FishingService fishingService,
        RegisterRegistrablesService registerRegistrablesService,
        GearUpdaterService gearUpdaterService,
        HighestCombatJobService highestCombatJobService,
        CurrentJobEquipmentService currentJobEquipmentService,
        SeasonalGearService seasonalGearService,
        AlliedSocietyService alliedSocietyService,
        AfterArParkService afterArParkService,
        MinionRouletteService minionRouletteService,
        IEquipmentAutomationRuntime equipmentRuntime,
        RetainerListingRefillService retainerListingRefillService,
        RetainerEquippingService retainerEquippingService,
        WorkshopBellService workshopBellService,
        ARPostProcessService arService,
        YesAlreadyIPC yesAlreadyIPC,
        IClientState clientState,
        MomIPCClient momIPCClient,
        DadIPCClient dadIPCClient,
        LootGoblinMapGatherService lootGoblinMapGatherService,
        AutoRetainerIPC autoRetainerIPC,
        VNavmeshIPC vNavmeshIPC,
        LifestreamIPC lifestreamIPC,
        VermaxionIncidentWriter incidentWriter,
        Plugin plugin)
    {
        this.log = log;
        this.configuration = configuration;
        this.configManager = configManager;
        this.resetService = resetService;
        this.fcBuffService = fcBuffService;
        this.fcBuffInventoryService = fcBuffInventoryService;
        this.verminionService = verminionService;
        this.cactpotService = cactpotService;
        this.chocoboRaceService = chocoboRaceService;
        this.chokeAboIpcClient = chokeAboIpcClient;
        this.fashionReportService = fashionReportService;
        this.customDeliveriesService = customDeliveriesService;
        this.chocoboStablesService = chocoboStablesService;
        this.vendorStockService = vendorStockService;
        this.fishingService = fishingService;
        this.registerRegistrablesService = registerRegistrablesService;
        this.gearUpdaterService = gearUpdaterService;
        this.highestCombatJobService = highestCombatJobService;
        this.currentJobEquipmentService = currentJobEquipmentService;
        this.seasonalGearService = seasonalGearService;
        this.alliedSocietyService = alliedSocietyService;
        this.afterArParkService = afterArParkService;
        this.minionRouletteService = minionRouletteService;
        this.equipmentRuntime = equipmentRuntime;
        this.retainerListingRefillService = retainerListingRefillService;
        retainerListingRefillService.ControlBlocker = GetRetainerControlBlocker;
        this.retainerEquippingService = retainerEquippingService;
        this.workshopBellService = workshopBellService;
        this.arService = arService;
        this.yesAlreadyIPC = yesAlreadyIPC;
        this.clientState = clientState;
        this.momIPCClient = momIPCClient;
        this.dadIPCClient = dadIPCClient;
        this.lootGoblinMapGatherService = lootGoblinMapGatherService;
        this.autoRetainerIPC = autoRetainerIPC;
        this.vNavmeshIPC = vNavmeshIPC;
        this.lifestreamIPC = lifestreamIPC;
        this.incidentWriter = incidentWriter;
        this.plugin = plugin;

        var registrations = CreateTaskBindings();
        RegistryValidation = AutomationCatalog.ValidateRuntimeRegistry(
            registrations.Select(binding => binding.Id),
            PostProcessTaskOrder.Definitions.Select(definition => definition.Id));
        taskBindings = registrations
            .GroupBy(binding => binding.Id, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        if (!RegistryValidation.IsValid)
            log.Error($"[Engine][Registry] {RegistryValidation.Message}");

        // Subscribe to territory change events to close menus after teleporting
        clientState.TerritoryChanged += OnTerritoryChanged;
    }

    private IReadOnlyList<EngineTaskBinding> CreateTaskBindings()
    {
        EngineTaskBinding Bind(
            string id,
            Func<CharacterConfig, TaskEligibility> eligibility,
            Action tick,
            Action reset,
            Func<string> status,
            Action? cancel = null,
            Action? cleanup = null,
            Func<string>? watchdogProgress = null)
            => new(
                id,
                TaskStateById[id],
                eligibility,
                tick,
                reset,
                cancel ?? reset,
                cleanup ?? reset,
                status,
                watchdogProgress ?? status);

        Action stopBeastmaster = plugin.StopBeastmaster;
        var featherExchanges = plugin.SilverChocoboFeatherService;
        var bindings = new[]
        {
            Bind(PostProcessTaskOrder.RefillListings, EvaluateRefillListings, retainerListingRefillService.Update,
                () => { retainerListingRefillService.Reset(); workshopBellService.Reset(); },
                () => retainerListingRefillService.StatusText, retainerListingRefillService.Cancel),
            Bind(PostProcessTaskOrder.RetainerEquipping, EvaluateRetainerEquipping, retainerEquippingService.Update,
                retainerEquippingService.Cancel, () => retainerEquippingService.StatusText,
                retainerEquippingService.Cancel, retainerEquippingService.CleanupAfterDispatch),
            Bind(PostProcessTaskOrder.FCBuffRefill, EvaluateFcBuff, fcBuffService.Update, fcBuffService.Reset,
                () => fcBuffService.StatusText),
            Bind(PostProcessTaskOrder.VendorStock, EvaluateVendorStock, vendorStockService.Update, vendorStockService.Reset,
                () => vendorStockService.StatusText),
            Bind(PostProcessTaskOrder.SilverChocoboFeathers, featherExchanges.GetEligibility, featherExchanges.Update, featherExchanges.Cancel,
                () => featherExchanges.StatusText),
            Bind(PostProcessTaskOrder.RegisterRegistrables, EvaluateRegisterRegistrables, registerRegistrablesService.Update,
                registerRegistrablesService.Reset, () => registerRegistrablesService.State.ToString()),
            Bind(PostProcessTaskOrder.GearUpdater, EvaluateGearUpdater, gearUpdaterService.Update, gearUpdaterService.Reset,
                () => gearUpdaterService.StatusText, () => gearUpdaterService.Cancel()),
            Bind(PostProcessTaskOrder.HighestCombatJob, EvaluateHighestCombatJob, highestCombatJobService.Update,
                highestCombatJobService.Reset, () => highestCombatJobService.StatusText, () => highestCombatJobService.Cancel()),
            Bind(PostProcessTaskOrder.CurrentJobEquipment, EvaluateCurrentJobEquipment, currentJobEquipmentService.Update,
                currentJobEquipmentService.Reset, () => currentJobEquipmentService.StatusText, () => currentJobEquipmentService.Cancel()),
            Bind(PostProcessTaskOrder.AlliedSociety, EvaluateAlliedSociety, alliedSocietyService.Update,
                alliedSocietyService.Reset, () => alliedSocietyService.StatusText, () => alliedSocietyService.Cancel()),
            Bind(PostProcessTaskOrder.SeasonalGear, EvaluateSeasonalGear, seasonalGearService.Update, seasonalGearService.Reset,
                () => seasonalGearService.StatusText, () => seasonalGearService.Cancel()),
            Bind(PostProcessTaskOrder.AfterArPark, EvaluateAfterArPark, afterArParkService.Update,
                afterArParkService.Reset, () => afterArParkService.StatusText, () => afterArParkService.Cancel()),
            Bind(PostProcessTaskOrder.MinionRoulette, EvaluateMinionRoulette, minionRouletteService.Update,
                minionRouletteService.Reset, () => minionRouletteService.StatusText),
            Bind(PostProcessTaskOrder.VerminionQueue, EvaluateVerminion, verminionService.Update, verminionService.Reset,
                () => verminionService.StatusText),
            Bind(PostProcessTaskOrder.MiniCactpot, EvaluateMiniCactpot, cactpotService.Update, cactpotService.Reset,
                () => cactpotService.StatusText),
            Bind(PostProcessTaskOrder.JumboCactpot, EvaluateJumboCactpot, cactpotService.Update, cactpotService.Reset,
                () => cactpotService.StatusText),
            Bind(PostProcessTaskOrder.FashionReport, EvaluateFashionReport, fashionReportService.Update,
                fashionReportService.Reset, () => fashionReportService.State.ToString()),
            Bind(PostProcessTaskOrder.CustomDeliveries, EvaluateCustomDeliveries, () => { },
                customDeliveriesService.Reset, () => customDeliveriesService.StatusText,
                customDeliveriesService.Cancel, watchdogProgress: () => customDeliveriesService.WatchdogProgress),
            Bind(PostProcessTaskOrder.ChocoboStables, EvaluateChocoboStables, () => { },
                chocoboStablesService.Reset, () => chocoboStablesService.StatusText, chocoboStablesService.Cancel),
            Bind(PostProcessTaskOrder.IslandSanctuary, config => EvaluateIslandSanctuary(config),
                () => plugin.IslandSanctuaryRun.Update(configManager.CurrentCharacterKey),
                plugin.IslandSanctuaryRun.Reset, () => plugin.IslandSanctuaryRun.StatusText,
                plugin.IslandSanctuaryRun.Cancel, watchdogProgress: () => plugin.IslandSanctuaryRun.WatchdogProgress),
            Bind(PostProcessTaskOrder.ChocoboRacing, EvaluateChocoboRacing, chocoboRaceService.Update,
                chocoboRaceService.Reset, () => chocoboRaceService.StatusText),
            Bind(PostProcessTaskOrder.Beastmaster, config => EvaluateBeastmaster(config, false), () => { },
                () => { }, () => plugin.BeastmasterService.StatusText, stopBeastmaster,
                watchdogProgress: () => $"{plugin.BeastmasterService.StatusText}|{plugin.BeastmasterService.CurrentRun}|{plugin.BeastmasterService.RouteStep}"),
            Bind(PostProcessTaskOrder.BeastmasterWeekly, config => EvaluateBeastmaster(config, true), () => { },
                () => { }, () => plugin.BeastmasterService.StatusText, stopBeastmaster,
                watchdogProgress: () => $"{plugin.BeastmasterService.StatusText}|{plugin.BeastmasterService.CurrentRun}|{plugin.BeastmasterService.RouteStep}"),
            Bind(PostProcessTaskOrder.LootGoblinMapGather, EvaluateLootGoblin, lootGoblinMapGatherService.Update,
                lootGoblinMapGatherService.Reset, () => lootGoblinMapGatherService.StatusText, lootGoblinMapGatherService.Cancel),
            Bind(PostProcessTaskOrder.NagYourMom, EvaluateNagYourMom, () => { }, () => { },
                () => NagYourMomStatusText, () => { momIPCClient.CancelActiveRun(); }),
            Bind(PostProcessTaskOrder.NagYourDad, EvaluateNagYourDad, () => { }, () => { },
                () => NagYourDadStatusText,
                () => { if (activeDadExecution != null) dadIPCClient.CancelSelection(activeDadExecution); }),
        };

        return bindings;
    }

    public TaskEligibility GetTaskEligibility(string id)
    {
        var config = configManager.GetActiveConfig();
        if (config == null)
            return TaskEligibility.Blocked("No active character configuration is available.");
        return taskBindings.TryGetValue(id, out var binding)
            ? ApplyTeleportGilFloor(id, config, binding.Eligibility(config))
            : TaskEligibility.Unsupported($"No runtime binding is registered for '{id}'.");
    }

    private TaskEligibility ApplyTeleportGilFloor(string id, CharacterConfig config, TaskEligibility eligibility)
    {
        if (!eligibility.IsRunnable || configuration.MinimumTeleportGil == 0) return eligibility;
        var territory = clientState.TerritoryType;
        var needsTeleport = id switch
        {
            PostProcessTaskOrder.VerminionQueue when config.VerminionProgress.PendingMatch != 0 => false,
            PostProcessTaskOrder.ChocoboRacing when chocoboRaceService.CanReconcileRacingActivity() => false,
            PostProcessTaskOrder.VendorStock => config.VendorStockGysahlGreensTarget > GameHelpers.GetInventoryItemCount(4868) ||
                config.VendorStockGrade8DarkMatterTarget > GameHelpers.GetInventoryItemCount(33916),
            PostProcessTaskOrder.RefillListings => !IsAddonVisible("RetainerList"),
            PostProcessTaskOrder.IslandSanctuary => false,
            PostProcessTaskOrder.AfterArPark => AfterArParkService.TryResolveCommand(config.AfterArParkDestination,
                config.AfterArParkCustomCommand, out var command, out _) && TeleportGilPolicy.CommandNeedsTeleport(command, territory),
            PostProcessTaskOrder.NagYourMom or PostProcessTaskOrder.NagYourDad => config.EnableReturnBeforeNag &&
                config.TryGetReturnBeforeNagCommand(out var returnCommand) && TeleportGilPolicy.CommandNeedsTeleport(returnCommand, territory),
            _ => TeleportGilPolicy.TaskNeedsTeleport(id, territory),
        };
        if (!needsTeleport) return eligibility;
        return TeleportGilPolicy.Apply(eligibility, GameHelpers.ReadGilBalance(), configuration.MinimumTeleportGil, needsTeleport);
    }

    private TaskEligibility EvaluateIslandSanctuary(CharacterConfig config, bool manual = false)
        => plugin.IslandSanctuaryRun.Eligibility(config, configManager.CurrentCharacterKey, manual);

    private static TaskEligibility Enabled(bool enabled, string label)
        => enabled ? TaskEligibility.Runnable() : TaskEligibility.Disabled($"{label} is disabled for this character.");

    private TaskEligibility EvaluateRefillListings(CharacterConfig config)
        => !config.EnableRefillFromListings
            ? TaskEligibility.Disabled("Refill Listings is disabled for this character.")
            : ShouldRunRefillFromListings(config)
                ? TaskEligibility.Runnable()
                : TaskEligibility.NotDue($"Refill Listings is not due for its {config.RefillFromListingsFrequency} cadence.");

    private TaskEligibility EvaluateFcBuff(CharacterConfig config)
        => !config.EnableFCBuffRefill
            ? TaskEligibility.Disabled("FC Buff Refill is disabled for this character.")
            : !Plugin.PluginInterface.InstalledPlugins.Any(candidate => candidate.IsLoaded && candidate.InternalName == "ADS")
                ? TaskEligibility.Blocked("ADS is required for FC Buff Refill. Install and enable ADS.")
            : ShouldRunFCBuff(config)
                ? TaskEligibility.Runnable()
                : TaskEligibility.NotDue($"FC Buff Refill is not due for its {config.FCBuffFrequency} cadence.");

    private static TaskEligibility EvaluateVendorStock(CharacterConfig config)
        => !config.EnableVendorStock
            ? TaskEligibility.Disabled("Vendor Stock is disabled for this character.")
            : config.VendorStockGysahlGreensTarget <= 0 && config.VendorStockGrade8DarkMatterTarget <= 0
                ? TaskEligibility.Blocked("Vendor Stock has no positive item target configured.")
                : TaskEligibility.Runnable();

    private static TaskEligibility EvaluateRegisterRegistrables(CharacterConfig config)
        => !config.EnableRegisterRegistrables
            ? TaskEligibility.Disabled("Register Registrables is disabled for this character.")
            : RegistrableRegistrationPolicy.GetStartBlockedReason(
                featureEnabled: true,
                config.RegisterUnregisteredItemsFromInventory,
                config.PersonalRegistrableItems.Count) is { } reason
                ? TaskEligibility.Blocked(reason)
                : TaskEligibility.Runnable();

    private TaskEligibility EvaluateGearUpdater(CharacterConfig config)
    {
        if (!config.EnableGearUpdater)
            return TaskEligibility.Disabled("Gear Updater is disabled for this character.");
        return equipmentRuntime.GetValidGearsets().Count > 0 ||
               equipmentRuntime.CharacterContentId != 0 && equipmentRuntime.CurrentJobId != 0
            ? TaskEligibility.Runnable()
            : TaskEligibility.Blocked("Gear Updater cannot bootstrap without stable current-character and job data.");
    }

    private TaskEligibility EvaluateHighestCombatJob(CharacterConfig config)
    {
        if (!config.EnableHighestCombatJob)
            return TaskEligibility.Disabled("Highest Combat Job is disabled for this character.");
        return EquipmentAutomationPolicy.SelectHighestCombatJob(
                   equipmentRuntime.GetValidGearsets(),
                   equipmentRuntime.CurrentJobId) != null ||
               equipmentRuntime.CharacterContentId != 0 && equipmentRuntime.CurrentJobId != 0
            ? TaskEligibility.Runnable()
            : TaskEligibility.Blocked("Highest Combat Job cannot bootstrap without stable current-character and job data.");
    }

    private TaskEligibility EvaluateCurrentJobEquipment(CharacterConfig config)
        => !config.EnableCurrentJobEquipment
            ? TaskEligibility.Disabled("Current Job Equipment is disabled for this character.")
            : EquipmentAutomationPolicy.SelectCurrentGearset(
                equipmentRuntime.GetValidGearsets(), equipmentRuntime.CurrentGearsetId, equipmentRuntime.CurrentJobId) == null
                ? TaskEligibility.Blocked("Current Job Equipment requires the active job to match a valid saved gearset.")
                : TaskEligibility.Runnable();

    private TaskEligibility EvaluateAlliedSociety(CharacterConfig config)
    {
        if (!config.EnableAlliedSociety)
            return TaskEligibility.Disabled("Allied Society is disabled for this character.");
        if (!ResetDetectionService.TaskNeedsRun(config.AlliedSocietyLastCompleted, config.AlliedSocietyNextReset))
            return TaskEligibility.NotDue($"Allied Society is not due until {config.AlliedSocietyNextReset:u}.");
        if (alliedSocietyService.GetCombatProviderBlocker?.Invoke() is { } blocker)
            return TaskEligibility.Blocked(blocker);

        var gearsets = equipmentRuntime.GetValidGearsets();
        var selected = config.AlliedSocietyGearsetSelection switch
        {
            AlliedSocietyGearsetSelection.CurrentJob => EquipmentAutomationPolicy.SelectCurrentGearset(
                gearsets,
                equipmentRuntime.CurrentGearsetId,
                equipmentRuntime.CurrentJobId),
            AlliedSocietyGearsetSelection.SavedGearset => gearsets.FirstOrDefault(
                gearset => gearset.GearsetId == config.AlliedSocietyGearsetId),
            _ => null,
        };
        return selected == null
            ? TaskEligibility.Blocked(config.AlliedSocietyGearsetSelection == AlliedSocietyGearsetSelection.SavedGearset
                ? "Allied Society requires a valid selected saved gearset."
                : "Allied Society Current Job requires a valid active saved gearset.")
            : TaskEligibility.Runnable();
    }

    private TaskEligibility EvaluateSeasonalGear(CharacterConfig config)
        => !config.EnableSeasonalGearRoulette
            ? TaskEligibility.Disabled("Seasonal Gear is disabled for this character.")
            : equipmentRuntime.FindSeasonalInventoryItems(
                EquipmentAutomationPolicy.DeduplicateCuratedItemIds(SeasonalGearService.CuratedItemIds)).Count == 0
                ? TaskEligibility.Blocked("Seasonal Gear found no curated equippable items in inventory or the Armoury Chest.")
                : TaskEligibility.Runnable();

    private static TaskEligibility EvaluateAfterArPark(CharacterConfig config)
    {
        if (!config.EnableAfterArPark)
            return TaskEligibility.Disabled("After-AR Park is disabled for this character.");
        return AfterArParkService.TryResolveCommand(
            config.AfterArParkDestination,
            config.AfterArParkCustomCommand,
            out _,
            out var error)
            ? TaskEligibility.Runnable()
            : TaskEligibility.Blocked(error);
    }

    private static TaskEligibility EvaluateMinionRoulette(CharacterConfig config)
        => Enabled(config.EnableMinionRoulette, "Minion Roulette");

    private static TaskEligibility EvaluateRetainerEquipping(CharacterConfig config)
        => EvaluateRetainerEquipping(config, ignoreSchedulingFlag: false);

    private static TaskEligibility EvaluateRetainerEquipping(
        CharacterConfig config,
        bool ignoreSchedulingFlag)
        => !ignoreSchedulingFlag && !config.EnableRetainerEquipping
            ? TaskEligibility.Disabled("Retainer Equipping is disabled for this character.")
            : config.RetainerCombatItemLevelTarget <= 0 &&
              config.RetainerGatheringPerceptionTarget <= 0
                ? TaskEligibility.Blocked("Retainer Equipping requires a combat item-level or gathering Perception target above zero.")
                : TaskEligibility.Runnable();

    private static TaskEligibility Due(bool enabled, string label, DateTime completed, DateTime next)
        => !enabled
            ? TaskEligibility.Disabled($"{label} is disabled for this character.")
            : ResetDetectionService.TaskNeedsRun(completed, next)
                ? TaskEligibility.Runnable()
                : TaskEligibility.NotDue($"{label} is not due until {next:u}.");

    private static TaskEligibility EvaluateVerminion(CharacterConfig config)
        => !config.EnableVerminionQueue
            ? TaskEligibility.Disabled("Verminion is disabled for this character.")
            : VerminionService.WeeklyGoalReached(config)
                ? TaskEligibility.NotDue("The selected Verminion goal is complete.")
                : TaskEligibility.Runnable();

    private static TaskEligibility EvaluateMiniCactpot(CharacterConfig config)
    {
        if (!config.EnableMiniCactpot)
            return TaskEligibility.Disabled("Mini Cactpot is disabled for this character.");
        if (!HasCompletedQuest(MiniCactpotUnlockQuestId))
            return TaskEligibility.Blocked("Mini Cactpot requires completion of the quest \"Scratch It Rich\".");
        return Due(true, "Mini Cactpot", config.MiniCactpotLastCompleted, config.MiniCactpotNextReset);
    }

    private TaskEligibility EvaluateJumboCactpot(CharacterConfig config)
    {
        if (!config.EnableJumboCactpot)
            return TaskEligibility.Disabled("Jumbo Cactpot is disabled for this character.");
        if (!HasCompletedQuest(JumboCactpotUnlockQuestId))
            return TaskEligibility.Blocked("Jumbo Cactpot requires completion of the quest \"Hitting the Cactpot\".");
        var now = DateTime.UtcNow;
        var decision = JumboCactpotRoutingPolicy.Decide(
            now,
            ResetDetectionService.IsJumboCactpotPayoutAvailable(now),
            config.JumboCactpotUnclaimedTickets,
            config.JumboCactpotPayoutAvailableAt,
            ResetDetectionService.TaskNeedsRun(config.JumboCactpotLastCompleted, config.JumboCactpotNextReset));
        return decision.Route == JumboCactpotRoute.Wait
            ? TaskEligibility.NotDue("Jumbo Cactpot has no payout or ticket-purchase route due now.")
            : TaskEligibility.Runnable($"Route: {decision.Route}.");
    }

    private static TaskEligibility EvaluateFashionReport(CharacterConfig config)
    {
        if (!config.EnableFashionReport)
            return TaskEligibility.Disabled("Fashion Report is disabled for this character.");
        if (!HasCompletedQuest(FashionReportUnlockQuestId))
            return TaskEligibility.Blocked("Fashion Report requires completion of the quest \"Passion for Fashion\".");
        if (!ResetDetectionService.IsFashionReportAvailable(DateTime.UtcNow))
            return TaskEligibility.Blocked("Fashion Report is outside its Friday-to-reset availability window.");
        return ResetDetectionService.TaskNeedsRun(config.FashionReportLastCompleted, config.FashionReportNextReset)
            ? TaskEligibility.Runnable()
            : TaskEligibility.NotDue($"Fashion Report is not due until {config.FashionReportNextReset:u}.");
    }

    private static bool HasCompletedQuest(uint questId)
    {
        var quests = Plugin.DataManager.GetExcelSheet<Quest>();
        return quests.TryGetRow(questId, out var quest) && Plugin.UnlockState.IsQuestCompleted(quest);
    }

    private TaskEligibility EvaluateCustomDeliveries(CharacterConfig config)
        => EvaluateCustomDeliveries(config, ignoreSchedulingFlag: false);

    private TaskEligibility EvaluateCustomDeliveries(CharacterConfig config, bool ignoreSchedulingFlag)
    {
        if (!ignoreSchedulingFlag && !config.EnableCustomDeliveries)
            return TaskEligibility.Disabled("Custom Deliveries is disabled for this character.");
        if (!customDeliveriesService.RemainingAllowances.HasValue)
            return TaskEligibility.Blocked(customDeliveriesService.DataRefreshError
                ?? "Custom-delivery allowances are unknown until current-character data is available.");
        if (customDeliveriesService.RemainingAllowances == 0)
            return TaskEligibility.NotDue("The character has used all weekly custom-delivery allowances.");
        return customDeliveriesService.GetStartBlockedReason(config.CustomDeliveriesSettings) is { } reason
            ? TaskEligibility.Blocked(reason)
            : TaskEligibility.Runnable();
    }

    private TaskEligibility EvaluateChocoboStables(CharacterConfig config)
        => EvaluateChocoboStables(config, false);

    private TaskEligibility EvaluateChocoboStables(CharacterConfig config, bool manual)
    {
        if (!manual && !config.EnableChocoboStables) return TaskEligibility.Disabled("Chocobo Stables is disabled for this character.");
        if (!manual && config.ChocoboStablesSettings.Target != StableTarget.AllTrainable && config.ChocoboStablesNextTrainingUtc > DateTime.UtcNow)
            return TaskEligibility.NotDue($"Selected chocobo's training cooldown runs until {config.ChocoboStablesNextTrainingUtc:u}.");
        return chocoboStablesService.GetStartBlockedReason(config.ChocoboStablesSettings, manual && stablesScanRequested) is { } reason
            ? TaskEligibility.Blocked(reason) : TaskEligibility.Runnable();
    }

    private TaskEligibility EvaluateBeastmaster(CharacterConfig config, bool weekly, bool ignoreScheduling = false)
    {
        var label = weekly ? "Beastmaster weeklies" : "Beastmaster";
        if (!ignoreScheduling && !(weekly ? config.EnableBeastmasterWeekly : config.EnableBeastmaster))
            return TaskEligibility.Disabled($"{label} is disabled for this character.");

        var frequency = weekly ? config.BeastmasterWeeklyFrequency : config.BeastmasterFrequency;
        var completed = weekly ? config.BeastmasterWeeklyLastCompleted : config.BeastmasterLastCompleted;
        var nextReset = weekly ? config.BeastmasterWeeklyNextReset : config.BeastmasterNextReset;
        if (!ignoreScheduling && frequency != BeastmasterTaskFrequency.EveryAR &&
            !ResetDetectionService.TaskNeedsRun(completed, nextReset))
            return TaskEligibility.NotDue($"{label} is not due until {nextReset:u}.");

        // Eligibility never treats cached ranks or a local timestamp as native weekly credit.
        // The service refreshes observations before deciding whether the selected work is complete.
        if (weekly)
        {
            plugin.BeastmasterService.RefreshWeeklyStatus(plugin.IsCharacterRegistered);
            var shared = plugin.GetBeastmasterSettings(config);
            var settings = config.Beastmaster.ScheduledSetup!.ApplyTo(shared);
            var rows = plugin.BeastmasterService.WeeklyObjectives;
            var selected = BeastmasterWeeklyPolicy.SelectedObjectives(settings, rows);
            if (selected.Count == 0 && (settings.WeeklyBoards is { Count: 0 } || settings.WeeklyBoards == null &&
                rows.Count == 5 && rows.All(row => row.State != BeastmasterWeeklyState.Unavailable)))
                return TaskEligibility.NotDue("No weekly boards selected.");
            if (selected.Count > 0 && selected.All(row => row.State == BeastmasterWeeklyState.Complete))
                return TaskEligibility.NotDue("Selected weekly challenges are complete.");
        }
        return plugin.CanStartScheduledBeastmaster(weekly, out var reason)
            ? TaskEligibility.Runnable()
            : TaskEligibility.Blocked(reason);
    }

    private TaskEligibility EvaluateChocoboRacing(CharacterConfig config)
    {
        var eligibility = config.ChocoboAutomationMode == ChocoboAutomationMode.TargetPedigree
            ? !config.EnableChocoboRacing ? TaskEligibility.Disabled("Chocobo progression is disabled.")
                : config.ChocoboProgressionPaused ? TaskEligibility.Blocked("Chocobo progression is paused; use Resume.")
                : TaskEligibility.Runnable()
            : Due(
            config.EnableChocoboRacing,
            "Chocobo Racing",
            config.ChocoboRacingLastCompleted,
            config.ChocoboRacingNextReset);
        if (!eligibility.IsRunnable)
            return eligibility;

        if (!Enum.IsDefined(config.ChocoboAutomationMode))
            return TaskEligibility.Blocked($"Saved Chocobo automation mode value {(int)config.ChocoboAutomationMode} is invalid.");

        if (config.ChocoboAutomationMode == ChocoboAutomationMode.AlwaysRace)
        {
            return chokeAboIpcClient.ShouldBlockRacing()
                ? TaskEligibility.Blocked("Choke-abo is breeding and no race chocobo is ready.")
                : eligibility;
        }

        if (!ChokeAboTargetCycleProtocol.TryValidateSettings(
                config.ChocoboTargetPedigree,
                config.ChocoboRetirementRank,
                config.ChocoboPreferredFeedGrade,
                out var settingsError))
        {
            return TaskEligibility.Blocked(settingsError);
        }

        var status = chokeAboIpcClient.GetTargetCycleStatus(Plugin.PlayerState.ContentId);
        return !status.Succeeded || status.Status == null
            ? TaskEligibility.Blocked(status.Error)
            : TaskEligibility.Runnable($"Choke-abo V3 phase: {status.Status.Phase}. {status.Status.Reason}");
    }

    private static TaskEligibility EvaluateLootGoblin(CharacterConfig config)
        => Due(config.EnableLootGoblinMapGather, "LootGoblin Map Gather", config.LootGoblinMapGatherLastCompleted, config.LootGoblinMapGatherNextReset);

    private TaskEligibility EvaluateNagYourMom(CharacterConfig config)
    {
        if (!config.EnableNagYourMom)
            return TaskEligibility.Disabled("nag your mom is disabled for this character.");
        if (string.IsNullOrWhiteSpace(config.NagYourMomJob))
            return TaskEligibility.Blocked("Set a mom job.");
        if (!TryParseLocalTime(config.NagYourMomWindowStartLocal, out var start) ||
            !TryParseLocalTime(config.NagYourMomWindowEndLocal, out var end))
            return TaskEligibility.Blocked("The mom local-time window is invalid.");
        if (!MomSchedule.TryGetQueueDeadlineUtc(config.NagYourMomWindowStartLocal, config.NagYourMomWindowEndLocal, DateTime.Now, out _))
            return TaskEligibility.NotDue($"Outside mom window ({config.NagYourMomWindowStartLocal}-{config.NagYourMomWindowEndLocal}).");
        RollNagYourMomLocalDay(config);
        if (!NagYourMomRouteOrder.Any(route => IsNagYourMomRouteDue(config, route)))
            return TaskEligibility.NotDue("All enabled mom routes reached their local-day caps.");
        var readiness = momIPCClient.GetReadiness();
        if (!readiness.SupportsQueueDeadline)
            return TaskEligibility.Blocked(MomSchedule.DeadlineSupportBlocker);
        return readiness.CanStart
            ? TaskEligibility.Runnable()
            : TaskEligibility.Blocked(string.IsNullOrWhiteSpace(readiness.BlockReason) ? readiness.Summary : readiness.BlockReason);
    }

    private TaskEligibility EvaluateNagYourDad(CharacterConfig config)
    {
        if (!ShouldRunNagYourDadNow(config, out var reason))
            return !config.EnableNagYourDad ? TaskEligibility.Disabled(reason) : TaskEligibility.Blocked(reason);
        return dadIPCClient.IsReady()
            ? TaskEligibility.Runnable()
            : TaskEligibility.Blocked("DAD IPC is unavailable or not ready.");
    }

    public bool StartPostProcess()
    {
        return TryBeginRun(RunTaskPhaseFilter.AfterAR, requireEnabled: true, requireWorldReady: false, automatedRun: true, "post-processing");
    }

    public bool StartBeforeAutoRetainer()
    {
        return TryBeginRun(RunTaskPhaseFilter.BeforeAR, requireEnabled: true, requireWorldReady: true, automatedRun: true, "before-AR");
    }

    internal bool StartRetainerlessTimerRun()
        => configuration.Enabled &&
           configManager.GetCurrentAccount()?.Characters.ContainsKey(configManager.CurrentCharacterKey) == true &&
           TryBeginRun(RunTaskPhaseFilter.All, requireEnabled: true, requireWorldReady: true,
               automatedRun: true, "retainerless timer", timerOwnedRun: true);

    private bool TryGetBeforeArWorldReady(out string reason)
    {
        var localPlayer = Plugin.ObjectTable.LocalPlayer;
        var charName = localPlayer?.Name.ToString() ?? "";
        var worldName = localPlayer?.HomeWorld.Value.Name.ToString() ?? "";
        var contentId = Plugin.PlayerState.ContentId;
        var loggedIn = clientState.IsLoggedIn;
        var hasLocalPlayer = localPlayer != null;
        var betweenAreas = Plugin.Condition[ConditionFlag.BetweenAreas];
        var betweenAreas51 = Plugin.Condition[ConditionFlag.BetweenAreas51];
        var playerAvailable = IsPlayerAvailable();

        if (loggedIn &&
            hasLocalPlayer &&
            !string.IsNullOrEmpty(charName) &&
            !string.IsNullOrEmpty(worldName) &&
            contentId != 0 &&
            !betweenAreas &&
            !betweenAreas51 &&
            playerAvailable)
        {
            reason = $"character={charName}@{worldName}, contentId={contentId:X16}";
            return true;
        }

        reason = $"loggedIn={loggedIn}, hasLocalPlayer={hasLocalPlayer}, character='{charName}', world='{worldName}', contentId={contentId:X16}, BetweenAreas={betweenAreas}, BetweenAreas51={betweenAreas51}, playerAvailable={playerAvailable}";
        return false;
    }

    public bool ManualStart()
    {
        return TryBeginRun(RunTaskPhaseFilter.All, requireEnabled: false, requireWorldReady: false, automatedRun: false, "manual");
    }

    public void TestNagYourMomSeriesRank()
    {
        if (seriesRankTestPending)
            return;

        seriesRankTestCharacterId = Plugin.PlayerState.ContentId;
        ApplySeriesRankTestResult(momIPCClient.GetSeriesRank());
    }

    private void ApplySeriesRankTestResult(SeriesRankSnapshot snapshot)
    {
        seriesRankTestPending = snapshot.Pending && string.IsNullOrWhiteSpace(snapshot.FailureReason);
        nextSeriesRankTestCheckAt = DateTime.UtcNow.AddSeconds(2);
        NagYourMomStatusText = seriesRankTestPending
            ? "Series rank test: Checking..."
            : snapshot.Success
            ? $"Series rank test: {snapshot.Rank}"
            : $"Series rank test failed: {snapshot.FailureReason}";
        Plugin.ChatGui.Print($"[Vermaxion] {NagYourMomStatusText}");
    }

    private void UpdateNagYourMomSeriesRankTest()
    {
        if (seriesRankTestCharacterId != 0
            && (!clientState.IsLoggedIn || Plugin.PlayerState.ContentId != seriesRankTestCharacterId))
        {
            // mom clears its read at the session boundary; don't cancel a new character's request.
            seriesRankTestPending = false;
            seriesRankTestCharacterId = 0;
            NagYourMomStatusText = "Idle";
            return;
        }

        if (!seriesRankTestPending || DateTime.UtcNow < nextSeriesRankTestCheckAt)
            return;

        nextSeriesRankTestCheckAt = DateTime.UtcNow.AddSeconds(2);
        var snapshot = momIPCClient.GetSeriesRankStatus();
        if (!snapshot.Pending || !string.IsNullOrWhiteSpace(snapshot.FailureReason))
            ApplySeriesRankTestResult(snapshot);
    }

    public void CancelNagYourMomSeriesRankTest()
    {
        if (seriesRankTestPending || nagYourMomWaitingForSeriesRank)
        {
            momIPCClient.CancelSeriesRank();
            NagYourMomStatusText = "Series rank test cancelled.";
        }
        seriesRankTestPending = false;
        seriesRankTestCharacterId = 0;
    }

    public bool ManualStartRetainerEquipping()
    {
        return TryBeginRun(
            RunTaskPhaseFilter.All,
            requireEnabled: false,
            requireWorldReady: false,
            automatedRun: false,
            "manual Retainer Equipping",
            AutomationRunScope.SingleTask(PostProcessTaskOrder.RetainerEquipping));
    }

    internal bool ManualStartSilverChocoboFeathers()
        => TryBeginRun(RunTaskPhaseFilter.All, requireEnabled: true, requireWorldReady: true,
            automatedRun: false, "manual Silver Chocobo Feathers",
            AutomationRunScope.SingleTask(PostProcessTaskOrder.SilverChocoboFeathers));

    internal bool ManualStartRefillListings()
        => TryBeginRun(RunTaskPhaseFilter.All, requireEnabled: false, requireWorldReady: false,
            automatedRun: false, "manual Refill Listings",
            AutomationRunScope.SingleTask(PostProcessTaskOrder.RefillListings));

    public bool ManualStartIslandSanctuary()
        => TryBeginRun(RunTaskPhaseFilter.All, requireEnabled: false, requireWorldReady: false,
            automatedRun: false, "manual Island Sanctuary",
            AutomationRunScope.SingleTask(PostProcessTaskOrder.IslandSanctuary));

    public bool ManualStartCustomDeliveries()
        => TryBeginRun(RunTaskPhaseFilter.All, requireEnabled: false, requireWorldReady: false,
            automatedRun: false, "manual Custom Deliveries",
            AutomationRunScope.SingleTask(PostProcessTaskOrder.CustomDeliveries));

    internal bool ManualStartBeastmaster(bool weekly)
        => TryBeginRun(RunTaskPhaseFilter.All, requireEnabled: false, requireWorldReady: false,
            automatedRun: false, weekly ? "manual Beastmaster weeklies" : "manual Beastmaster",
            AutomationRunScope.SingleTask(weekly ? PostProcessTaskOrder.BeastmasterWeekly : PostProcessTaskOrder.Beastmaster));

    internal void RebindBeastmasterRunToCurrentCharacter()
    {
        if (!currentTaskOwnedWorkStarted || beastmasterGearset != null ||
            state is not (EngineState.RunningBeastmaster or EngineState.RunningBeastmasterWeekly) ||
            !Plugin.PlayerState.IsLoaded || Plugin.PlayerState.ContentId == 0) return;
        if (beastmasterRunOwner != Plugin.PlayerState.ContentId)
        {
            var config = GetLiveActiveConfig();
            beastmasterRunFrequency = state == EngineState.RunningBeastmasterWeekly
                ? config.BeastmasterWeeklyFrequency : config.BeastmasterFrequency;
        }
        beastmasterRunOwner = Plugin.PlayerState.ContentId;
        if (retainerlessTimerRun)
        {
            retainerlessTimerCharacterId = Plugin.PlayerState.ContentId;
            retainerlessTimerAccountId = configManager.CurrentAccountId;
        }
        ResetWatchdog();
    }

    public void RecordSkippedOpportunity(string summary)
    {
        if (!IsRunning)
            RecordRunCompletion(RunOutcome.Skipped, summary);
    }

    public bool ManualStartChocoboStables(bool scanOnly = false)
    {
        if (IsRunning) return false;
        stablesScanRequested = scanOnly;
        var accepted = TryBeginRun(RunTaskPhaseFilter.All, requireEnabled: false, requireWorldReady: false,
            automatedRun: false, "manual Chocobo Stables", AutomationRunScope.SingleTask(PostProcessTaskOrder.ChocoboStables));
        if (!accepted) stablesScanRequested = false;
        return accepted;
    }

    private bool TryBeginRun(
        RunTaskPhaseFilter phaseFilter,
        bool requireEnabled,
        bool requireWorldReady,
        bool automatedRun,
        string source,
        AutomationRunScope? runScope = null,
        bool timerOwnedRun = false)
    {
        if (!RegistryValidation.IsValid)
        {
            log.Error($"[Engine][Registry] Rejecting {source}: {RegistryValidation.Message}");
            if (arService.IsProcessing)
                arService.FinishPostProcess(force: true);
            autoRetainerIPC.ReleaseSuppressionIfOwned(force: true);
            RecordRunCompletion(RunOutcome.Failed, RegistryValidation.Message);
            SetState(EngineState.Idle);
            return false;
        }

        var startBlocker = StartBlocker();
        if (!string.IsNullOrWhiteSpace(startBlocker))
        {
            log.Information($"[Engine] Rejected {source} start: {startBlocker}");
            return false;
        }

        if (!LifecyclePolicy.CanStart(IsRunning))
        {
            log.Warning($"[Engine] Rejected overlapping {source} start while state={state}");
            return false;
        }

        runScope ??= AutomationRunScope.Full;
        if (runScope.SingleTaskId != null &&
            !taskBindings.ContainsKey(runScope.SingleTaskId))
        {
            log.Warning($"[Engine] Rejected {source}: no engine binding exists for '{runScope.SingleTaskId}'.");
            return false;
        }

        ResetRunTracking();
        retainerlessTimerRun = timerOwnedRun;
        retainerlessTimerCharacterId = timerOwnedRun ? Plugin.PlayerState.ContentId : 0;
        retainerlessTimerAccountId = timerOwnedRun ? configManager.CurrentAccountId : string.Empty;
        retainerSuppressionRequired = timerOwnedRun || automatedRun && runScope.SingleTaskId != null ||
            runScope.SingleTaskId is PostProcessTaskOrder.RefillListings or PostProcessTaskOrder.CustomDeliveries or PostProcessTaskOrder.ChocoboStables or PostProcessTaskOrder.IslandSanctuary or
                PostProcessTaskOrder.Beastmaster or PostProcessTaskOrder.BeastmasterWeekly;
        suppressionReleasedForHandoff = false;
        retainerCleanupPending = false;
        activePhaseFilter = phaseFilter;
        activeRunScope = runScope;
        requireEnabledConfig = requireEnabled;
        activeConfig = configManager.GetActiveConfig();
        NagYourMomStatusText = "Idle";
        NagYourDadStatusText = "Idle";

        if (requireWorldReady && !TryGetBeforeArWorldReady(out var worldReadyReason))
        {
            log.Warning($"[Engine] Skipping before-AR start because world is not ready: {worldReadyReason}");
            BeginImmediateFinalization(RunOutcome.Skipped, "Before-AR world was not ready");
            return true;
        }

        if (activeConfig == null || (requireEnabled && !activeConfig.Enabled))
        {
            log.Information($"[Engine] Skipping {source}: config missing or disabled");
            BeginImmediateFinalization(RunOutcome.Skipped, $"{source} config missing or disabled");
            return true;
        }

        log.Information($"[Engine] === Starting Vermaxion {source} run ===");
        SetState(EngineState.CheckingResets);
        return true;
    }

    public void Cancel()
    {
        StopTargetProgression();
        log.Warning("[Engine] Cancelled by user");
        CancelForSettling("Cancelled");
    }

    public void Stop(bool userRequested = true)
    {
        if (userRequested) StopTargetProgression();
        log.Information("[Engine] Stopped by user");
        CancelForSettling("Stopped");
    }

    public void ForceStop(bool preserveVerminionResult = false)
    {
        StopTargetProgression();
        CancelNagYourMomSeriesRankTest();
        log.Warning("[Engine] Full Stop force-releasing ownership");
        momIPCClient.CancelActiveRun();
        dadIPCClient.CancelActiveRun();
        lootGoblinMapGatherService.Cancel();
        CancelTaskServices();
        vNavmeshIPC.Stop();
        TryCloseOwnedUiBestEffort(preserveVerminionResult: preserveVerminionResult);
        retainerListingRefillService.Reset();
        if (arService.IsProcessing)
            arService.FinishPostProcess(force: true);
        yesAlreadyIPC.Unpause();
        autoRetainerIPC.ReleaseSuppressionIfOwned(force: true);
        ResetHandoffTracking();
        RecordRunCompletion(RunOutcome.ForceStopped, "Full Stop force-released ownership");
        ResetRunTracking();
        SetState(EngineState.Idle);
    }

    private void StopTargetProgression()
    {
        if (Plugin.PlayerState.ContentId != 0 && configManager.GetActiveConfig().ChocoboAutomationMode == ChocoboAutomationMode.TargetPedigree)
            chocoboRaceService.PauseProgression();
    }

    public void SendRunShutdownCommandBundle()
    {
        foreach (var command in StartupMiscCommands)
            CommandHelper.SendCommand(command);

        log.Information("[Engine] Sent Misc Cmd startup bundle");
    }

    private void SendStartupMiscCommandBundleIfEnabled()
    {
        if (activeConfig?.EnableMiscCmd != true)
        {
            log.Information("[Engine] Misc Cmd startup bundle disabled for this character");
            return;
        }

        SendRunShutdownCommandBundle();
    }

    public int GetPendingTaskCount()
    {
        return Math.Max(0, runQueue.Count - Math.Max(0, runQueueIndex + 1));
    }

    public void Update()
    {
        UpdateNagYourMomSeriesRankTest();
        if (state == EngineState.Idle)
            return;

        try
        {
            if (state == EngineState.RunningChocoboRacing && !clientState.IsLoggedIn)
            {
                chocoboRaceService.Reset();
                yesAlreadyIPC.Unpause();
                autoRetainerIPC.ReleaseSuppressionIfOwned(force: true);
                if (arService.IsProcessing || arService.IsRequested)
                    arService.FinishPostProcess(force: true, mode: ARPostProcessFinishMode.ReleaseOnly);
                ResetHandoffTracking();
                pendingRunOutcome = RunOutcome.Cancelled;
                pendingRunSummary = "Chocobo Racing interrupted by logout";
                CompleteRun();
                return;
            }

            if (retainerlessTimerRun && pendingRunOutcome != RunOutcome.Cancelled &&
                (!clientState.IsLoggedIn || Plugin.PlayerState.ContentId != retainerlessTimerCharacterId ||
                 configManager.CurrentAccountId != retainerlessTimerAccountId ||
                 currentTaskOwnedWorkStarted && state is (EngineState.RunningBeastmaster or EngineState.RunningBeastmasterWeekly) &&
                 !Plugin.PlayerState.IsLoaded))
            {
                if (currentTaskOwnedWorkStarted && beastmasterGearset == null &&
                    state is (EngineState.RunningBeastmaster or EngineState.RunningBeastmasterWeekly))
                {
                    StatusText = "Waiting for the current character to be ready";
                    ResetWatchdog();
                    return;
                }
                CancelForSettling("Timer character session ended");
            }
            if (currentTaskOwnedWorkStarted && beastmasterGearset == null &&
                state is (EngineState.RunningBeastmaster or EngineState.RunningBeastmasterWeekly))
            {
                var service = plugin.BeastmasterService;
                // The independently updated service owns its existing recovery delay.
                // Reuse the engine's state time to pace another observation after a hiccup,
                // including a failed recovery dispatch or a completion-save exception.
                if (service.State == BeastmasterService.RunState.Recovering ||
                    DateTime.UtcNow - stateEnteredAt < BeastmasterReadRecovery.Delay)
                {
                    StatusText = service.StatusText;
                    return;
                }
            }
            if (retainerUiOwned && Plugin.PlayerState.ContentId != retainerWorkCharacterId)
            {
                retainerListingRefillService.CancelForCharacterChange();
                retainerUiOwned = false;
                retainerCleanupPending = false;
            }
            if (RequiresAutoRetainerSuppression && GetRetainerControlBlocker(waitingForRoute: true) is { } ownershipBlocker)
            {
                NotifyRetainerOwnershipLost(ownershipBlocker);
                StatusText = ownershipBlocker;
                return;
            }
            if (TickTaskWatchdog())
                return;
            UpdateCore();
        }
        catch (Exception ex)
        {
            log.Error($"[Engine] Unhandled engine exception while state={state}: {ex}");
            WriteIncident("engine-exception", ex.Message);
            if (RecoverOwnedBeastmaster($"Engine hiccup: {ex.Message}")) return;
            CleanupFaultingWork(state, "engine exception");
            runHadFailure = true;
            pendingRunOutcome = RunOutcome.Failed;
            pendingRunSummary = $"Unhandled exception in {state}: {ex.Message}";
            if (LifecyclePolicy.RequiresSettling(runOwnedWorkStarted))
                BeginFinalHandoffSettling();
            else
                SetState(EngineState.SignalingARDone);
        }
    }

    private void UpdateCore()
    {
        var elapsed = (DateTime.UtcNow - stateEnteredAt).TotalSeconds;

        switch (state)
        {
            case EngineState.Starting:
                if (RequiresAutoRetainerSuppression && GetRetainerControlBlocker() is { } startBlocker)
                {
                    StatusText = startBlocker;
                    return;
                }
                if (elapsed < 1.5) return; // AR settle delay
                RevalidatePlannedQueue();
                var miscHookRunnable = AutomationRunScopePolicy.ShouldRunMiscHook(
                    activeRunScope,
                    activeConfig?.EnableMiscCmd == true,
                    activePhaseFilter == RunTaskPhaseFilter.BeforeAR);
                if (!AutomationRunHookPolicy.HasApplicableWork(runQueue.Count > 0, miscHookRunnable))
                {
                    BeginImmediateFinalization(RunOutcome.Skipped, "Planned tasks were no longer runnable before dispatch");
                    break;
                }

                if (miscHookRunnable && !miscHookRan)
                {
                    SendRunShutdownCommandBundle();
                    miscHookRan = true;
                    runOwnedWorkStarted = true;
                }

                if (runQueue.Count == 0)
                {
                    BeginImmediateFinalization(RunOutcome.Succeeded, "Misc Commands run-start hook completed");
                    break;
                }

                yesAlreadyIPC.Pause();
                DispatchNextQueuedTask();
                break;

            case EngineState.CheckingResets:
                activeConfig = GetLiveActiveConfig();
                if (activeConfig == null || (requireEnabledConfig && !activeConfig.Enabled))
                {
                    BeginImmediateFinalization(RunOutcome.Skipped, "Config became unavailable or disabled before planning");
                    break;
                }

                weeklyResetDetected = resetService.CheckWeeklyReset(activeConfig!);
                dailyResetDetected = resetService.CheckDailyReset(activeConfig!);
                
                // NEW: Migrate from legacy flags if needed
                resetService.MigrateFromLegacyFlags(activeConfig!);

                configManager.SaveCurrentAccount();

                log.Information($"[Engine] Weekly reset: {weeklyResetDetected}, Daily reset: {dailyResetDetected}, Saturday: {resetService.IsSaturday()}");
                BuildRunQueue(activeConfig);
                var miscOnlyApplicable = AutomationRunScopePolicy.ShouldRunMiscHook(
                    activeRunScope,
                    activeConfig.EnableMiscCmd,
                    activePhaseFilter == RunTaskPhaseFilter.BeforeAR);
                if (!AutomationRunHookPolicy.HasApplicableWork(runQueue.Count > 0, miscOnlyApplicable))
                {
                    BeginImmediateFinalization(RunOutcome.Skipped, BuildNoRunnableWorkSummary());
                    break;
                }

                log.Information($"[Engine] Runnable queue: [{string.Join(", ", runQueue.Select(taskState => TaskIdByState[taskState]))}]");
                SetState(EngineState.Starting);
                break;

            case EngineState.RunningFCBuff:
                if (activeConfig!.EnableFCBuffRefill)
                {
                    if (!fcBuffService.IsActive && !fcBuffService.IsComplete && !fcBuffService.IsFailed)
                    {
                        // Clean slate before starting FC Buff
                        log.Information("[Engine] Clean slate: clearing open UI before FC Buff");
                        ResetInteractionState();

                        MarkCurrentTaskWorkStarted();
                        fcBuffService.Start(activeConfig.FCBuffPurchaseAttempts);
                        return;
                    }

                    taskBindings[PostProcessTaskOrder.FCBuffRefill].Tick();

                    if (fcBuffService.IsComplete || fcBuffService.IsFailed)
                    {
                        if (fcBuffService.IsFailed)
                        {
                            log.Warning("[Engine] FC buff refill failed - continuing");
                            runHadFailure = true;
                        }
                        else
                        {
                            PersistFCBuffCompletion(
                                GetLiveActiveConfig().FCBuffFrequency,
                                fcBuffService.CompletedViaRankOneToSevenShortcut);
                        }
                        fcBuffService.Reset();
                        AdvanceToNextTask(EngineState.RunningFCBuff);
                    }
                }
                else
                {
                    AdvanceToNextTask(EngineState.RunningFCBuff);
                }
                break;

            case EngineState.RunningVendorStock:
                if (activeConfig!.EnableVendorStock)
                {
                    if (!vendorStockService.IsActive && !vendorStockService.IsComplete && !vendorStockService.IsFailed)
                    {
                        log.Information("[Engine] Starting Vendor Stock");
                        ResetInteractionState();
                        MarkCurrentTaskWorkStarted();
                        vendorStockService.Start();
                        return;
                    }

                    taskBindings[PostProcessTaskOrder.VendorStock].Tick();

                    if (vendorStockService.IsComplete)
                    {
                        log.Information("[Engine] Vendor Stock completed");
                        vendorStockService.Reset();
                        AdvanceToNextTask(EngineState.RunningVendorStock);
                    }
                    else if (vendorStockService.IsFailed)
                    {
                        log.Warning("[Engine] Vendor Stock failed - continuing");
                        runHadFailure = true;
                        vendorStockService.Reset();
                        AdvanceToNextTask(EngineState.RunningVendorStock);
                    }
                }
                else
                {
                    AdvanceToNextTask(EngineState.RunningVendorStock);
                }
                break;

            case EngineState.RunningSilverChocoboFeathers:
            {
                var featherExchanges = plugin.SilverChocoboFeatherService;
                if (!currentTaskOwnedWorkStarted)
                {
                    featherExchanges.Start(GetLiveActiveConfig());
                    if (featherExchanges.IsRunning)
                    {
                        MarkCurrentTaskWorkStarted();
                        break;
                    }
                }
                else
                {
                    taskBindings[PostProcessTaskOrder.SilverChocoboFeathers].Tick();
                    if (featherExchanges.IsRunning) break;
                }

                runHadFailure |= featherExchanges.IsFailed;
                AdvanceToNextTask(EngineState.RunningSilverChocoboFeathers);
                break;
            }

            case EngineState.RunningRegisterRegistrables:
                if (activeConfig!.EnableRegisterRegistrables)
                {
                    if (!registerRegistrablesService.IsActive && !registerRegistrablesService.IsComplete && !registerRegistrablesService.IsFailed)
                    {
                        log.Information("[Engine] Starting Register Registrables");
                        MarkCurrentTaskWorkStarted();
                        registerRegistrablesService.Start();
                        return;
                    }

                    taskBindings[PostProcessTaskOrder.RegisterRegistrables].Tick();

                    if (registerRegistrablesService.IsComplete)
                    {
                        log.Information("[Engine] Register Registrables completed");
                        registerRegistrablesService.Reset();
                        AdvanceToNextTask(EngineState.RunningRegisterRegistrables);
                    }
                    else if (registerRegistrablesService.IsFailed)
                    {
                        log.Warning("[Engine] Register Registrables failed - continuing");
                        runHadFailure = true;
                        registerRegistrablesService.Reset();
                        AdvanceToNextTask(EngineState.RunningRegisterRegistrables);
                    }
                }
                else
                {
                    AdvanceToNextTask(EngineState.RunningRegisterRegistrables);
                }
                break;

            case EngineState.RunningGearUpdater:
                TickSimpleRegisteredTask(
                    EngineState.RunningGearUpdater,
                    activeConfig!.EnableGearUpdater,
                    () => gearUpdaterService.IsActive,
                    () => gearUpdaterService.IsComplete,
                    () => gearUpdaterService.IsFailed,
                    gearUpdaterService.Start);
                break;

            case EngineState.RunningHighestCombatJob:
                TickSimpleRegisteredTask(
                    EngineState.RunningHighestCombatJob,
                    activeConfig!.EnableHighestCombatJob,
                    () => highestCombatJobService.IsActive,
                    () => highestCombatJobService.IsComplete,
                    () => highestCombatJobService.IsFailed,
                    highestCombatJobService.Start);
                break;

            case EngineState.RunningCurrentJobEquipment:
                TickSimpleRegisteredTask(
                    EngineState.RunningCurrentJobEquipment,
                    activeConfig!.EnableCurrentJobEquipment,
                    () => currentJobEquipmentService.IsActive,
                    () => currentJobEquipmentService.IsComplete,
                    () => currentJobEquipmentService.IsFailed,
                    currentJobEquipmentService.Start);
                break;

            case EngineState.RunningAlliedSociety:
                if (!activeConfig!.EnableAlliedSociety)
                {
                    alliedSocietyService.Reset();
                    AdvanceToNextTask(EngineState.RunningAlliedSociety);
                    break;
                }

                if (!alliedSocietyService.IsActive && !alliedSocietyService.IsComplete && !alliedSocietyService.IsFailed)
                {
                    log.Information("[Engine] Starting Allied Society");
                    MarkCurrentTaskWorkStarted();
                    alliedSocietyService.Start(activeConfig);
                    return;
                }

                taskBindings[PostProcessTaskOrder.AlliedSociety].Tick();
                if (alliedSocietyService.IsComplete)
                {
                    var completedAt = DateTime.UtcNow;
                    PersistCurrentCharacterConfig(config =>
                    {
                        config.AlliedSocietyLastCompleted = completedAt;
                        config.AlliedSocietyNextReset = ResetDetectionService.GetNextDailyReset(completedAt);
                    }, "Allied Society completion");
                    log.Information($"[Engine] Allied Society completed: {alliedSocietyService.StatusText}");
                    alliedSocietyService.Reset();
                    AdvanceToNextTask(EngineState.RunningAlliedSociety);
                }
                else if (alliedSocietyService.IsFailed)
                {
                    runHadFailure = true;
                    log.Warning($"[Engine] Allied Society failed and remains unstamped: {alliedSocietyService.StatusText}");
                    var providerLost = alliedSocietyService.StoppedForCombatProviderLoss;
                    if (!providerLost || !alliedSocietyService.OwnsRotation)
                        alliedSocietyService.Reset();
                    AdvanceToNextTask(EngineState.RunningAlliedSociety, onlyOwnedCleanup: providerLost);
                }
                break;

            case EngineState.RunningSeasonalGear:
                TickSimpleRegisteredTask(
                    EngineState.RunningSeasonalGear,
                    activeConfig!.EnableSeasonalGearRoulette,
                    () => seasonalGearService.IsActive,
                    () => seasonalGearService.IsComplete,
                    () => seasonalGearService.IsFailed,
                    seasonalGearService.Start);
                break;

            case EngineState.RunningAfterArPark:
                TickSimpleRegisteredTask(
                    EngineState.RunningAfterArPark,
                    activeConfig!.EnableAfterArPark,
                    () => afterArParkService.IsActive,
                    () => afterArParkService.IsComplete,
                    () => afterArParkService.IsFailed,
                    () => afterArParkService.Start(activeConfig));
                break;

            case EngineState.RunningMinionRoulette:
                TickSimpleRegisteredTask(
                    EngineState.RunningMinionRoulette,
                    activeConfig!.EnableMinionRoulette,
                    () => minionRouletteService.IsActive,
                    () => minionRouletteService.IsComplete,
                    () => minionRouletteService.IsFailed,
                    minionRouletteService.Start);
                break;

            case EngineState.RunningRetainerEquipping:
                TickSimpleRegisteredTask(
                    EngineState.RunningRetainerEquipping,
                    AutomationRunScopePolicy.IsTaskSchedulingEnabled(
                        activeRunScope,
                        PostProcessTaskOrder.RetainerEquipping,
                        activeConfig!.EnableRetainerEquipping),
                    () => retainerEquippingService.IsActive,
                    () => retainerEquippingService.IsComplete,
                    () => retainerEquippingService.IsFailed,
                    () => retainerEquippingService.Start(activeConfig!));
                break;

            case EngineState.RunningRetainerListingRefill:
                activeConfig = GetLiveActiveConfig();
                if (retainerListingRefillService.IsActive || retainerListingRefillService.IsFailed ||
                    retainerListingRefillService.IsComplete || GetActiveRunEligibility(PostProcessTaskOrder.RefillListings, activeConfig!).IsRunnable)
                {
                    if (!retainerListingRefillService.IsActive && !retainerListingRefillService.IsComplete && !retainerListingRefillService.IsFailed)
                    {
                        if (GetRetainerControlBlocker() is { } refillBlocker)
                        {
                            StatusText = refillBlocker;
                            return;
                        }
                        log.Information("[Engine] Starting Retainer Listing Refill");
                        MarkCurrentTaskWorkStarted();
                        retainerUiOwned = true;
                        retainerWorkCharacterId = Plugin.PlayerState.ContentId;
                        retainerListingRefillService.Start(activeConfig!);
                        return;
                    }

                    taskBindings[PostProcessTaskOrder.RefillListings].Tick();

                    if (retainerListingRefillService.IsComplete)
                    {
                        log.Information("[Engine] Retainer Listing Refill completed");
                        PersistRefillFromListingsCompletion(activeConfig!.RefillFromListingsFrequency);
                        retainerListingRefillService.Reset();
                        AdvanceToNextTask(EngineState.RunningRetainerListingRefill);
                    }
                    else if (retainerListingRefillService.IsFailed)
                    {
                        log.Warning($"[Engine] Retainer Listing Refill failed - continuing: {retainerListingRefillService.LastError}");
                        runHadFailure = true;
                        AdvanceToNextTask(EngineState.RunningRetainerListingRefill);
                    }
                }
                else
                {
                    AdvanceToNextTask(EngineState.RunningRetainerListingRefill);
                }
                break;

            case EngineState.RunningVerminion:
                activeConfig = GetLiveActiveConfig();
                if (verminionService.IsActive || verminionService.IsComplete || verminionService.IsFailed ||
                    activeConfig!.EnableVerminionQueue && !VerminionService.WeeklyGoalReached(activeConfig))
                {
                    if (!verminionService.IsActive && !verminionService.IsComplete && !verminionService.IsFailed)
                    {
                        // Let Verminion reconcile a saved admission before closing any native UI.
                        if (activeConfig!.VerminionProgress.PendingMatch == 0)
                        {
                            log.Information("[Engine] Clean slate: clearing open UI before Verminion");
                            ResetInteractionState();
                        }

                        MarkCurrentTaskWorkStarted();
                        verminionService.Start();
                        return;
                    }

                    taskBindings[PostProcessTaskOrder.VerminionQueue].Tick();

                    if (verminionService.IsComplete)
                    {
                        // The coordinator stamps only the goal supported by current game evidence.
                        verminionService.Reset();
                        AdvanceToNextTask(EngineState.RunningVerminion);
                    }
                    else if (verminionService.IsFailed)
                    {
                        log.Warning("[Engine] Verminion failed - continuing");
                        runHadFailure = true;
                        verminionService.Reset();
                        AdvanceToNextTask(EngineState.RunningVerminion);
                    }
                }
                else
                {
                    AdvanceToNextTask(EngineState.RunningVerminion);
                }
                break;

            case EngineState.RunningMiniCactpot:
                activeConfig = GetLiveActiveConfig();
                if (activeConfig!.EnableMiniCactpot &&
                    ResetDetectionService.TaskNeedsRun(activeConfig.MiniCactpotLastCompleted, activeConfig.MiniCactpotNextReset))
                {
                    if (!cactpotService.IsActive && !cactpotService.IsComplete && !cactpotService.IsFailed)
                    {
                        if (ShouldHoldNonDutyTaskStart("Mini Cactpot"))
                            return;

                        // Clean slate before starting Mini Cactpot
                        log.Information("[Engine] Clean slate: clearing open UI before Mini Cactpot");
                        ResetInteractionState();

                        MarkCurrentTaskWorkStarted();
                        cactpotService.StartMiniCactpot();
                        return;
                    }

                    taskBindings[PostProcessTaskOrder.JumboCactpot].Tick();

                    if (cactpotService.IsComplete)
                    {
                        var completedAt = DateTime.UtcNow;
                        PersistCurrentCharacterConfig(config =>
                        {
                            config.MiniCactpotLastCompleted = completedAt;
                            config.MiniCactpotNextReset = ResetDetectionService.GetNextDailyReset(completedAt);
                            config.MiniCactpotCompletedToday = true;
                            config.MiniCactpotTicketsToday = Math.Max(config.MiniCactpotTicketsToday, 3);
                        }, "Mini Cactpot completion");
                        cactpotService.Reset();
                        AdvanceToNextTask(EngineState.RunningMiniCactpot);
                    }
                    else if (cactpotService.IsFailed)
                    {
                        log.Warning("[Engine] Mini Cactpot failed - continuing");
                        runHadFailure = true;
                        PersistCurrentCharacterConfig(config =>
                        {
                            config.MiniCactpotCompletedToday = false;
                            config.MiniCactpotTicketsToday = Math.Clamp(config.MiniCactpotTicketsToday, 0, 3);
                        }, "Mini Cactpot partial failure");
                        cactpotService.Reset();
                        AdvanceToNextTask(EngineState.RunningMiniCactpot);
                    }
                }
                else
                {
                    AdvanceToNextTask(EngineState.RunningMiniCactpot);
                }
                break;

            case EngineState.RunningJumboCactpot:
                activeConfig = GetLiveActiveConfig();
                if (activeConfig!.EnableJumboCactpot)
                {
                    var now = DateTime.UtcNow;
                    var purchaseDue = ResetDetectionService.TaskNeedsRun(
                        activeConfig.JumboCactpotLastCompleted,
                        activeConfig.JumboCactpotNextReset);
                    var route = activeJumboCactpotRoute ?? JumboCactpotRoutingPolicy.Decide(
                        now,
                        ResetDetectionService.IsJumboCactpotPayoutAvailable(now),
                        activeConfig.JumboCactpotUnclaimedTickets,
                        activeConfig.JumboCactpotPayoutAvailableAt,
                        purchaseDue);

                    if (!cactpotService.IsActive && !cactpotService.IsComplete && !cactpotService.IsFailed)
                    {
                        if (route.Route == JumboCactpotRoute.Wait)
                        {
                            log.Information("[Engine] Jumbo Cactpot routing decision is wait: tickets={Tickets}, payoutAt={PayoutAt:u}, purchaseDue={PurchaseDue}",
                                activeConfig.JumboCactpotUnclaimedTickets?.ToString() ?? "unknown",
                                activeConfig.JumboCactpotPayoutAvailableAt,
                                purchaseDue);
                            AdvanceToNextTask(EngineState.RunningJumboCactpot);
                            break;
                        }

                        if (ShouldHoldNonDutyTaskStart("Jumbo Cactpot"))
                            return;

                        activeJumboCactpotRoute = route;
                        log.Information("[Engine] Jumbo Cactpot routing decision: now={Now:u}, dc={DataCenter}, route={Route}, expectedClaims={ExpectedClaims}, purchaseDue={PurchaseDue}",
                            now,
                            ResetDetectionService.GetCurrentCharacterJumboDataCenterName(),
                            route.Route,
                            route.ExpectedClaims?.ToString() ?? "discovery",
                            route.PurchaseDue);

                        // Clean slate before starting Jumbo Cactpot
                        log.Information("[Engine] Clean slate: clearing open UI before Jumbo Cactpot");
                        ResetInteractionState();
                        MarkCurrentTaskWorkStarted();

                        if (route.UsesCashier)
                        {
                            log.Information("[Engine] Starting Jumbo Cactpot cashier route {Route}", route.Route);
                            cactpotService.StartJumboCactpotCheck(route);
                        }
                        else
                        {
                            log.Information("[Engine] Starting Jumbo Cactpot ticket purchase");
                            cactpotService.StartJumboCactpot();
                        }
                        return;
                    }

                    taskBindings[PostProcessTaskOrder.MiniCactpot].Tick();

                    if (cactpotService.IsComplete)
                    {
                        var completedAt = DateTime.UtcNow;
                        PersistCurrentCharacterConfig(config =>
                        {
                            switch (cactpotService.JumboCompletionKind)
                            {
                                case JumboCactpotCompletionKind.PurchaseBatchEstablished:
                                    config.JumboCactpotLastCompleted = completedAt;
                                    config.JumboCactpotNextReset = ResetDetectionService.GetNextJumboCactpotPayoutAvailability(completedAt);
                                    config.JumboCactpotCompletedThisWeek = false;
                                    config.JumboCactpotUnclaimedTickets = 3;
                                    config.JumboCactpotPayoutAvailableAt = config.JumboCactpotNextReset;
                                    break;
                                case JumboCactpotCompletionKind.ScheduledPayoutComplete:
                                    config.JumboCactpotLastCompleted = completedAt;
                                    config.JumboCactpotNextReset = ResetDetectionService.GetNextWeeklyReset(completedAt);
                                    config.JumboCactpotCompletedThisWeek = true;
                                    config.JumboCactpotUnclaimedTickets = 0;
                                    config.JumboCactpotPayoutAvailableAt = DateTime.MinValue;
                                    break;
                                case JumboCactpotCompletionKind.PreservedExistingCompletion:
                                    config.JumboCactpotUnclaimedTickets = 0;
                                    config.JumboCactpotPayoutAvailableAt = DateTime.MinValue;
                                    break;
                                default:
                                    throw new InvalidOperationException("Jumbo Cactpot completed without a verified completion kind.");
                            }
                        }, "Jumbo Cactpot completion");
                        cactpotService.Reset();
                        activeJumboCactpotRoute = null;
                        AdvanceToNextTask(EngineState.RunningJumboCactpot);
                    }
                    else if (cactpotService.IsFailed)
                    {
                        log.Warning("[Engine] Jumbo Cactpot failed - continuing");
                        runHadFailure = true;
                        MarkJumboCactpotFailed(route.Route);
                        cactpotService.Reset();
                        activeJumboCactpotRoute = null;
                        AdvanceToNextTask(EngineState.RunningJumboCactpot);
                    }
                }
                else
                {
                    AdvanceToNextTask(EngineState.RunningJumboCactpot);
                }
                break;

            case EngineState.RunningFashionReport:
                activeConfig = GetLiveActiveConfig();
                if (activeConfig!.EnableFashionReport &&
                    ResetDetectionService.IsFashionReportAvailable(DateTime.UtcNow) &&
                    ResetDetectionService.TaskNeedsRun(activeConfig.FashionReportLastCompleted, activeConfig.FashionReportNextReset))
                {
                    if (!fashionReportService.IsActive && !fashionReportService.IsComplete && !fashionReportService.IsFailed)
                    {
                        // Clean slate before starting Fashion Report
                        log.Information("[Engine] Clean slate: clearing open UI before Fashion Report");
                        ResetInteractionState();

                        log.Information("[Engine] Starting Fashion Report (Friday 09:00 UTC through weekly reset)");
                        MarkCurrentTaskWorkStarted();
                        fashionReportService.Start();
                        return;
                    }

                    taskBindings[PostProcessTaskOrder.FashionReport].Tick();

                    if (fashionReportService.IsComplete)
                    {
                        var completedAt = DateTime.UtcNow;
                        PersistCurrentCharacterConfig(config =>
                        {
                            config.FashionReportLastCompleted = completedAt;
                            config.FashionReportNextReset = ResetDetectionService.GetNextWeeklyReset(completedAt);
                            config.FashionReportCompletedThisWeek = true;
                        }, "Fashion Report completion");
                        fashionReportService.Reset();
                        AdvanceToNextTask(EngineState.RunningFashionReport);
                    }
                    else if (fashionReportService.IsFailed)
                    {
                        log.Warning("[Engine] Fashion Report failed - continuing");
                        runHadFailure = true;
                        MarkWeeklyTaskFailed(
                            taskName: "Fashion Report",
                            clearLegacyFlag: config => config.FashionReportCompletedThisWeek = false);
                        fashionReportService.Reset();
                        AdvanceToNextTask(EngineState.RunningFashionReport);
                    }
                }
                else
                {
                    AdvanceToNextTask(EngineState.RunningFashionReport);
                }
                break;

            case EngineState.RunningCustomDeliveries:
                activeConfig = GetLiveActiveConfig();
                if (!activeConfig.EnableCustomDeliveries &&
                    !(activeRunScope.BypassSelectedScheduling && activeRunScope.SingleTaskId == PostProcessTaskOrder.CustomDeliveries))
                {
                    customDeliveriesService.Cancel();
                    if (customDeliveriesService.IsActive) break;
                    AdvanceToNextTask(EngineState.RunningCustomDeliveries);
                    break;
                }
                if (!currentTaskOwnedWorkStarted)
                {
                    var eligibility = GetActiveRunEligibility(PostProcessTaskOrder.CustomDeliveries, activeConfig);
                    if (!eligibility.IsRunnable)
                    {
                        log.Information($"[Engine] Custom Deliveries skipped: {eligibility.Reason}");
                        AdvanceToNextTask(EngineState.RunningCustomDeliveries);
                        break;
                    }
                    ResetInteractionState();
                    MarkCurrentTaskWorkStarted();
                    customDeliveriesService.Start(activeConfig.CustomDeliveriesSettings);
                    return;
                }

                StatusText = customDeliveriesService.StatusText;
                if (!customDeliveriesService.IsComplete && !customDeliveriesService.IsFailed)
                    break;
                if (customDeliveriesService.IsActive)
                    break; // Retain task ownership while native fishing cleanup is pending.
                if (customDeliveriesService.IsComplete && customDeliveriesService.CompletedTurnins > 0)
                {
                    var completedAt = DateTime.UtcNow;
                    PersistCurrentCharacterConfig(config =>
                    {
                        config.CustomDeliveriesLastCompleted = completedAt;
                        config.CustomDeliveriesNextReset = ResetDetectionService.GetNextWeeklyReset(completedAt);
                    }, "Custom Deliveries verified turn-ins completed");
                    log.Information($"[Engine] Custom Deliveries completed with {customDeliveriesService.CompletedTurnins} observed turn-ins.");
                }
                else if (customDeliveriesService.IsFailed)
                {
                    runHadFailure = true;
                    log.Warning($"[Engine] Custom Deliveries failed: {customDeliveriesService.StatusText}");
                }
                customDeliveriesService.Reset();
                AdvanceToNextTask(EngineState.RunningCustomDeliveries);
                break;

            case EngineState.RunningChocoboStables:
                activeConfig = GetLiveActiveConfig();
                if (!activeConfig.EnableChocoboStables && !activeRunScope.BypassSelectedScheduling)
                {
                    chocoboStablesService.Cancel();
                    stablesScanRequested = false;
                    AdvanceToNextTask(EngineState.RunningChocoboStables);
                    break;
                }
                if (!currentTaskOwnedWorkStarted)
                {
                    var eligibility = GetActiveRunEligibility(PostProcessTaskOrder.ChocoboStables, activeConfig);
                    if (!eligibility.IsRunnable) { stablesScanRequested = false; AdvanceToNextTask(EngineState.RunningChocoboStables); break; }
                    ResetInteractionState();
                    MarkCurrentTaskWorkStarted();
                    var onlyScan = activeRunScope.SingleTaskId == PostProcessTaskOrder.ChocoboStables && stablesScanRequested;
                    stablesScanRequested = false;
                    chocoboStablesService.Start(activeConfig.ChocoboStablesSettings, onlyScan);
                    return;
                }
                StatusText = chocoboStablesService.StatusText;
                if (chocoboStablesService.IsActive) break;
                if (chocoboStablesService.IsBatch && activeConfig.ChocoboStablesNextTrainingUtc != DateTime.MinValue)
                    PersistCurrentCharacterConfig(config => config.ChocoboStablesNextTrainingUtc = DateTime.MinValue,
                        "Stable batches use per-bird native cooldowns");
                if (chocoboStablesService.CanRecordTrainingCompletion)
                    PersistCurrentCharacterConfig(config =>
                    {
                        config.ChocoboStablesLastCompleted = DateTime.UtcNow;
                        config.ChocoboStablesNextTrainingUtc = chocoboStablesService.NextTrainingUtc;
                    }, "Chocobo stable training verified");
                else if (chocoboStablesService.IsFailed)
                {
                    runHadFailure = true;
                    log.Warning($"[Engine] Chocobo Stables failed: {chocoboStablesService.StatusText}");
                }
                if (chocoboStablesService.IsBatch && activeRunScope.SingleTaskId == PostProcessTaskOrder.ChocoboStables)
                {
                    pendingRunOutcome = chocoboStablesService.IsFailed ? RunOutcome.PartialFailure
                        : chocoboStablesService.CanRecordTrainingCompletion ? RunOutcome.Succeeded : RunOutcome.Skipped;
                    pendingRunSummary = chocoboStablesService.StatusText;
                }
                AdvanceToNextTask(EngineState.RunningChocoboStables);
                break;

            case EngineState.RunningIslandSanctuary:
            {
                var island = plugin.IslandSanctuaryRun;
                var config = GetLiveActiveConfig();
                var manual = activeRunScope.SingleTaskId == PostProcessTaskOrder.IslandSanctuary && activeRunScope.BypassSelectedScheduling;
                if (!manual && !config.EnableIslandSanctuary)
                {
                    island.Cancel();
                    AdvanceToNextTask(EngineState.RunningIslandSanctuary);
                    break;
                }
                if (!currentTaskOwnedWorkStarted)
                {
                    if (!GetActiveRunEligibility(PostProcessTaskOrder.IslandSanctuary, config).IsRunnable)
                    { AdvanceToNextTask(EngineState.RunningIslandSanctuary); break; }
                    MarkCurrentTaskWorkStarted();
                    island.Start(config, configManager.CurrentCharacterKey, manual);
                }
                else
                    taskBindings[PostProcessTaskOrder.IslandSanctuary].Tick();
                StatusText = island.StatusText;
                // Credit only this runtime character, and only supported, provider-confirmed chores.
                // Default settings copies deliberately never copy these cycle receipts.
                if (string.Equals(island.OwnerCharacter, configManager.CurrentCharacterKey, StringComparison.OrdinalIgnoreCase) &&
                    CalypsoIslandStatus.ValidCycle(island.ConfirmedCycle))
                {
                    var agenda = island.ConfirmedChores.Contains(IslandChore.Agenda);
                    var exports = island.ConfirmedChores.Contains(IslandChore.Exports);
                    if (agenda && config.IslandAgendaConfirmedCycle != island.ConfirmedCycle ||
                        exports && config.IslandExportsConfirmedCycle != island.ConfirmedCycle)
                        PersistCurrentCharacterConfig(current =>
                        {
                            if (agenda) current.IslandAgendaConfirmedCycle = island.ConfirmedCycle;
                            if (exports) current.IslandExportsConfirmedCycle = island.ConfirmedCycle;
                        }, "provider-confirmed Island chores");
                }
                if (island.IsActive) break;
                if (island.IsFailed)
                {
                    runHadFailure = true;
                    log.Warning($"[Engine] Island routine failed: {island.StatusText}");
                }
                if (activeRunScope.SingleTaskId == PostProcessTaskOrder.IslandSanctuary)
                {
                    pendingRunOutcome = island.IsFailed ? RunOutcome.PartialFailure : RunOutcome.Succeeded;
                    pendingRunSummary = island.StatusText;
                }
                AdvanceToNextTask(EngineState.RunningIslandSanctuary);
                break;
            }

            case EngineState.RunningBeastmaster:
            case EngineState.RunningBeastmasterWeekly:
                TickScheduledBeastmaster(state == EngineState.RunningBeastmasterWeekly);
                break;

            case EngineState.RunningChocoboRacing:
                activeConfig = GetLiveActiveConfig();
                if (activeConfig!.EnableChocoboRacing &&
                    (activeConfig.ChocoboAutomationMode == ChocoboAutomationMode.TargetPedigree ||
                     ResetDetectionService.TaskNeedsRun(activeConfig.ChocoboRacingLastCompleted, activeConfig.ChocoboRacingNextReset)))
                {
                    if (!chocoboRaceService.IsActive &&
                        !chocoboRaceService.IsComplete &&
                        !chocoboRaceService.IsFailed &&
                        !chocoboRaceService.IsDeferred)
                    {
                        if (!chocoboRaceService.Start())
                        {
                            log.Information($"[Engine] Chocobo Racing deferred: {chocoboRaceService.StatusText}");
                            AdvanceToNextTask(EngineState.RunningChocoboRacing);
                            break;
                        }

                        if (chocoboRaceService.State != ChocoboRaceService.ChocoboState.WaitingForTargetCycle)
                        {
                            log.Information("[Engine] Clean slate: clearing open UI before Chocobo Racing");
                            ResetInteractionState();
                        }

                        MarkCurrentTaskWorkStarted();
                        return;
                    }

                    taskBindings[PostProcessTaskOrder.ChocoboRacing].Tick();

                    switch (ChocoboTargetCyclePolicy.ClassifyTerminal(
                                chocoboRaceService.IsComplete,
                                chocoboRaceService.IsFailed,
                                chocoboRaceService.IsDeferred))
                    {
                        case ChocoboTaskTerminalAction.PersistCompletion:
                        {
                            var completedAt = DateTime.UtcNow;
                            PersistCurrentCharacterConfig(config =>
                            {
                                config.ChocoboRacingLastCompleted = completedAt;
                                config.ChocoboRacingNextReset = ResetDetectionService.GetNextDailyReset(completedAt);
                                config.ChocoboRacingCompletedToday = true;
                            }, "Chocobo Racing completion");
                            chocoboRaceService.Reset();
                            AdvanceToNextTask(EngineState.RunningChocoboRacing);
                            break;
                        }
                        case ChocoboTaskTerminalAction.PersistFailure:
                            log.Warning("[Engine] Chocobo Racing failed - continuing");
                            runHadFailure = true;
                            MarkDailyTaskFailed(
                                taskName: "Chocobo Racing",
                                clearLegacyFlag: config => config.ChocoboRacingCompletedToday = false);
                            chocoboRaceService.Reset();
                            AdvanceToNextTask(EngineState.RunningChocoboRacing);
                            break;
                        case ChocoboTaskTerminalAction.AdvanceDeferred:
                            log.Information($"[Engine] Chocobo Racing yielded without timestamps: {chocoboRaceService.StatusText}");
                            chocoboRaceService.Reset();
                            AdvanceToNextTask(EngineState.RunningChocoboRacing);
                            break;
                    }
                }
                else
                {
                    AdvanceToNextTask(EngineState.RunningChocoboRacing);
                }
                break;

            case EngineState.RunningLootGoblinMapGather:
                activeConfig = GetLiveActiveConfig();
                if (activeConfig!.EnableLootGoblinMapGather &&
                    ResetDetectionService.TaskNeedsRun(activeConfig.LootGoblinMapGatherLastCompleted, activeConfig.LootGoblinMapGatherNextReset))
                {
                    if (!lootGoblinMapGatherService.IsActive && !lootGoblinMapGatherService.IsComplete && !lootGoblinMapGatherService.IsFailed)
                    {
                        log.Information("[Engine] Starting LootGoblin Map Gather");
                        ResetInteractionState();
                        MarkCurrentTaskWorkStarted();
                        lootGoblinMapGatherService.Start(activeConfig);
                        return;
                    }

                    taskBindings[PostProcessTaskOrder.LootGoblinMapGather].Tick();

                    if (lootGoblinMapGatherService.IsComplete)
                    {
                        var completedAt = DateTime.UtcNow;
                        PersistCurrentCharacterConfig(config =>
                        {
                            config.LootGoblinMapGatherLastCompleted = completedAt;
                            config.LootGoblinMapGatherNextReset = ResetDetectionService.GetNextDailyReset(completedAt);
                        }, "LootGoblin Map Gather completion");
                        lootGoblinMapGatherService.Reset();
                        AdvanceToNextTask(EngineState.RunningLootGoblinMapGather);
                    }
                    else if (lootGoblinMapGatherService.IsFailed)
                    {
                        log.Warning($"[Engine] LootGoblin Map Gather failed - will retry later: {lootGoblinMapGatherService.StatusText}");
                        runHadFailure = true;
                        lootGoblinMapGatherService.Reset();
                        AdvanceToNextTask(EngineState.RunningLootGoblinMapGather);
                    }
                }
                else
                {
                    AdvanceToNextTask(EngineState.RunningLootGoblinMapGather);
                }
                break;

            case EngineState.RunningNagYourMom:
                activeConfig = GetLiveActiveConfig();
                RollNagYourMomLocalDay(activeConfig!);
                var nagRoutePlan = new NagYourMomRoutePlan(MomRunRoutes.CasualCc, "Casual CC", 0, false);
                if (!nagYourMomRequestIssued && !TryGetNextNagYourMomRoute(activeConfig!, out nagRoutePlan, out var nagSkipReason))
                {
                    NagYourMomStatusText = nagSkipReason;
                    AdvanceToNextTask(EngineState.RunningNagYourMom);
                    break;
                }

                if (!nagYourMomRequestIssued)
                {
                    if (nagRoutePlan.Route == MomRunRoutes.RivalWings)
                    {
                        var gate = momIPCClient.GetRivalWingsAchievementGate();
                        if (gate.DisableRouteRecommended || gate.BothComplete)
                        {
                            DisableNagYourMomRoute(MomRunRoutes.RivalWings, string.IsNullOrWhiteSpace(gate.DisableRouteReason) ? gate.Summary : gate.DisableRouteReason);
                            nagYourMomRouteCursor++;
                            break;
                        }
                    }

                    var momReadiness = momIPCClient.GetReadiness(useCache: false);
                    if (!momReadiness.IpcRegistered)
                    {
                        NagYourMomStatusText = momReadiness.Summary;
                        log.Warning($"[Engine] nag your mom unavailable - mom IPC missing: {momReadiness.Summary}");
                        AdvanceToNextTask(EngineState.RunningNagYourMom);
                        break;
                    }

                    if (!momReadiness.SupportsQueueDeadline)
                    {
                        NagYourMomStatusText = MomSchedule.DeadlineSupportBlocker;
                        AdvanceToNextTask(EngineState.RunningNagYourMom);
                        break;
                    }

                    if (!TickReturnBeforeNag(activeConfig!))
                        break;

                    if (!MomSchedule.TryGetQueueDeadlineUtc(activeConfig!.NagYourMomWindowStartLocal,
                        activeConfig.NagYourMomWindowEndLocal, DateTime.Now, out var queueDeadlineUtc))
                    {
                        NagYourMomStatusText = "mom window closed before dispatch; mom task complete for this cycle.";
                        AdvanceToNextTask(EngineState.RunningNagYourMom);
                        break;
                    }

                    var stopAtSeriesRank25 = nagRoutePlan.StopAtSeriesRank25;
                    var startResult = momIPCClient.StartRun(nagRoutePlan.RemainingRuns, activeConfig!.NagYourMomJob, stopAtSeriesRank25, nagRoutePlan.Route,
                        queueDeadlineUtc: queueDeadlineUtc);
                    nagYourMomWaitingForSeriesRank = startResult.WaitingForSeriesRank;
                    NagYourMomStatusText = startResult.Summary;

                    if (ApplyMomDisableRouteRecommendation(startResult))
                    {
                        nagYourMomRouteCursor++;
                        break;
                    }

                    if (startResult.Status is not (MomRunStatus.Queued or MomRunStatus.Running or MomRunStatus.Completed))
                    {
                        var rejectionReadiness = momIPCClient.GetReadiness(useCache: false);
                        log.Warning(
                            $"[Engine] nag your mom start rejected: status={startResult.Status}, summary={startResult.Summary}, route={startResult.Route}, pluginEnabled={rejectionReadiness.PluginEnabled}, ipcReady={rejectionReadiness.IpcReady}, canStart={rejectionReadiness.CanStart}, blockReason={rejectionReadiness.BlockReason}, startupSummary={rejectionReadiness.StartupSummary}");
                        nagYourMomRouteCursor++;
                        break;
                    }

                    TrackAcceptedNagYourMomRequest(startResult, nagRoutePlan);
                    nagYourMomQueueDeadlineUtc = queueDeadlineUtc;
                    nagYourMomWindowExpired = startResult.WindowExpired;
                    CreditNagYourMomObservedResult(startResult);
                    MarkCurrentTaskWorkStarted();
                    log.Information($"[Engine] nag your mom accepted: route={startResult.Route}, job={activeConfig!.NagYourMomJob}, requestedRuns={nagYourMomRequestedRuns}, stopAtSeriesRank25={stopAtSeriesRank25}, status={startResult.Status}");

                    if (startResult.Status == MomRunStatus.Completed)
                    {
                        if (MomSchedule.CompletesCycle(startResult))
                        {
                            NagYourMomStatusText = $"{startResult.Summary} mom task complete for this cycle; remaining routes skipped.";
                            AdvanceToNextTask(EngineState.RunningNagYourMom);
                            break;
                        }
                        ClearNagYourMomTracking();
                        nagYourMomRouteCursor++;
                        log.Information("[Engine] nag your mom completed immediately");
                        break;
                    }

                    nagYourMomRequestIssued = true;
                    return;
                }

                nagYourMomWaitingForSeriesRank = false;
                if (!momIPCClient.TryGetStatus(out var currentMomStatus)
                    || !string.Equals(currentMomStatus.RequestId, nagYourMomActiveRequestId, StringComparison.Ordinal))
                {
                    if (!string.Equals(currentMomStatus.RequestId, nagYourMomActiveRequestId, StringComparison.Ordinal))
                        currentMomStatus.Summary = "Waiting for status of the accepted mom request.";
                    NagYourMomStatusText = currentMomStatus.Summary;
                    if (ShouldWaitForLostNagYourMomStatus(currentMomStatus.Summary))
                        return;

                    var creditedAfterLostStatus = nagYourMomLastCompletedRuns;
                    runHadFailure = true;
                    log.Warning($"[Engine] nag your mom status lost after active request; advancing as failed after grace. reason={currentMomStatus.FailureReason}, creditedRuns={creditedAfterLostStatus}, requestedRuns={nagYourMomRequestedRuns}");
                    ClearNagYourMomTracking();
                    nagYourMomRouteCursor++;
                    break;
                }

                NagYourMomStatusText = currentMomStatus.Summary;
                nagYourMomWaitingForSeriesRank = currentMomStatus.WaitingForSeriesRank;
                nagYourMomWindowExpired = currentMomStatus.WindowExpired;
                ApplyMomDisableRouteRecommendation(currentMomStatus);
                nagYourMomLostStatusSince = DateTime.MinValue;
                var newlyCreditedMomRuns = CreditNagYourMomObservedResult(currentMomStatus);
                if (currentMomStatus.Status is MomRunStatus.Queued or MomRunStatus.Running)
                    return;

                if (currentMomStatus.Status == MomRunStatus.Idle)
                {
                    if (ShouldWaitForLostNagYourMomStatus("mom returned Idle during an active Nag Mom request."))
                        return;

                    var creditedAfterIdle = nagYourMomLastCompletedRuns;
                    runHadFailure = true;
                    log.Warning($"[Engine] nag your mom returned Idle during active request; advancing as failed after grace. creditedRuns={creditedAfterIdle}, requestedRuns={nagYourMomRequestedRuns}");
                    ClearNagYourMomTracking();
                    nagYourMomRouteCursor++;
                    break;
                }

                if (currentMomStatus.Status == MomRunStatus.Completed)
                {
                    var creditedRuns = newlyCreditedMomRuns;
                    if (MomSchedule.CompletesCycle(currentMomStatus))
                    {
                        NagYourMomStatusText = $"{currentMomStatus.Summary} mom task complete for this cycle; remaining routes skipped.";
                        AdvanceToNextTask(EngineState.RunningNagYourMom);
                        break;
                    }
                    ClearNagYourMomTracking();
                    nagYourMomRouteCursor++;
                    log.Information($"[Engine] nag your mom completed successfully: route={currentMomStatus.Route}, creditedRuns={creditedRuns}, completedRuns={currentMomStatus.CompletedRunCount}, requestedRuns={currentMomStatus.RequestedRunCount}");
                }
                else
                {
                    var creditedRuns = newlyCreditedMomRuns;
                    runHadFailure = true;
                    ClearNagYourMomTracking();
                    nagYourMomRouteCursor++;
                    log.Warning($"[Engine] nag your mom ended with status {currentMomStatus.Status}: {currentMomStatus.Summary}; creditedRuns={creditedRuns}, completedRuns={currentMomStatus.CompletedRunCount}, requestedRuns={currentMomStatus.RequestedRunCount}");
                }

                break;

            case EngineState.RunningNagYourDad:
                activeConfig = GetLiveActiveConfig();
                if (!ShouldRunNagYourDadNow(activeConfig!, out var dadSkipReason))
                {
                    NagYourDadStatusText = dadSkipReason;
                    AdvanceToNextTask(EngineState.RunningNagYourDad);
                    break;
                }

                if (activeDadExecution == null)
                {
                    if (!dadIPCClient.IsReady())
                    {
                        NagYourDadStatusText = "dad IPC is not ready.";
                        log.Warning("[Engine] dad IPC is not ready - deferring until the next AR opportunity");
                        AdvanceToNextTask(EngineState.RunningNagYourDad);
                        break;
                    }

                    if (!TickReturnBeforeNag(activeConfig!))
                        break;

                    activeDadExecution = dadIPCClient.StartSelection(
                        activeConfig!.NagYourDadSelectionKind,
                        activeConfig.NagYourDadSelectionId,
                        activeConfig.NagYourDadSelectionDisplayName);
                    NagYourDadStatusText = activeDadExecution.StatusText;

                    if (activeDadExecution.IsTerminal)
                    {
                        if (activeDadExecution.Success)
                        {
                            MarkCurrentTaskWorkStarted();
                            log.Information($"[Engine] nag your dad completed immediately: {activeDadExecution.StatusText}");
                        }
                        else
                        {
                            runHadFailure = true;
                            log.Warning($"[Engine] nag your dad start failed: {activeDadExecution.StatusText}");
                        }
                        activeDadExecution = null;
                        AdvanceToNextTask(EngineState.RunningNagYourDad);
                        break;
                    }

                    MarkCurrentTaskWorkStarted();
                    return;
                }

                activeDadExecution = dadIPCClient.PollSelection(activeDadExecution);
                NagYourDadStatusText = activeDadExecution.StatusText;
                if (!activeDadExecution.IsTerminal)
                    return;

                if (activeDadExecution.Success)
                    log.Information($"[Engine] nag your dad completed successfully: {activeDadExecution.StatusText}");
                else
                {
                    runHadFailure = true;
                    log.Warning($"[Engine] nag your dad ended with status {activeDadExecution.StatusText}");
                }

                activeDadExecution = null;
                AdvanceToNextTask(EngineState.RunningNagYourDad);
                break;

            case EngineState.SettlingTask:
                if (!TickHandoffSettling("task handoff"))
                    break;

                ResetHandoffTracking();
                DispatchNextQueuedTask(handoffSettled: true);
                break;

            case EngineState.SettlingFinalHandoff:
                if (!TickHandoffSettling("final handoff", finalHandoff: true))
                    break;

                ResetHandoffTracking();
                SetState(EngineState.SignalingARDone);
                break;

            case EngineState.SignalingARDone:
                var finalBlocker = GetFinalHandoffBlocker();
                if (finalBlocker != null)
                {
                    log.Information($"[Engine] Final handoff blocker appeared after quiet period: {finalBlocker}");
                    BeginFinalHandoffSettling();
                    break;
                }

                // Release the current run's lease before FinishPostProcess can arm the next login.
                if (RequiresAutoRetainerSuppression)
                {
                    if (!autoRetainerIPC.ReleaseSuppressionIfOwned())
                    {
                        StatusText = "Waiting to release AutoRetainer suppression";
                        break;
                    }
                    suppressionReleasedForHandoff = true;
                }
                if (arService.IsProcessing)
                {
                    if (!arService.FinishPostProcess())
                    {
                        StatusText = "Waiting to signal AutoRetainer";
                        break;
                    }

                    log.Information("[Engine] Signaled AR to continue");
                }

                yesAlreadyIPC.Unpause();
                CompleteRun();
                break;
        }
    }

    private void TickScheduledBeastmaster(bool weekly)
    {
        var expectedState = weekly ? EngineState.RunningBeastmasterWeekly : EngineState.RunningBeastmaster;
        var label = weekly ? "Beastmaster weeklies" : "Beastmaster";
        var service = plugin.BeastmasterService;
        if (!currentTaskOwnedWorkStarted || beastmasterGearset != null)
        {
            if (beastmasterGearset != null)
            {
                if (plugin.ReadCombatProviderBlocker(TaskIdByState[expectedState]) is { } blocker)
                {
                    FailScheduledBeastmasterPreparation(expectedState, blocker);
                    return;
                }
                if (beastmasterRunOwner == 0 || equipmentRuntime.CharacterContentId != beastmasterRunOwner)
                {
                    FailScheduledBeastmasterPreparation(expectedState, "Character changed while equipping the Beastmaster gearset.");
                    return;
                }
                beastmasterGearsetConfirmation.Poll(equipmentRuntime);
                if (!equipmentRuntime.IsGearsetEquipped(beastmasterGearset.GearsetId, beastmasterGearset.ClassJobId))
                {
                    if (equipmentRuntime.UtcNow - beastmasterGearsetRequestedAt >= TimeSpan.FromSeconds(15))
                        FailScheduledBeastmasterPreparation(expectedState,
                            $"Beastmaster gearset {beastmasterGearset.GearsetId} did not become active within 15 seconds. {beastmasterGearsetError}".Trim());
                    else
                        StatusText = $"Waiting for Beastmaster gearset {beastmasterGearset.GearsetId}. {beastmasterGearsetError}".Trim();
                    return;
                }
                beastmasterGearsetConfirmation.Reset();
            }
            var config = GetLiveActiveConfig();
            var eligibility = GetActiveRunEligibility(TaskIdByState[expectedState], config);
            if (!eligibility.IsRunnable)
            {
                if (beastmasterGearset != null && eligibility.Status == TaskEligibilityStatus.Blocked)
                {
                    FailScheduledBeastmasterPreparation(expectedState, eligibility.Reason);
                    return;
                }
                AdvanceToNextTask(expectedState, onlyOwnedCleanup: true);
                return;
            }
            if (ShouldHoldNonDutyTaskStart(label)) return;
            if (!plugin.TryGetScheduledBeastmasterGearset(out var gearset, out var preparationReason))
            {
                FailScheduledBeastmasterPreparation(expectedState, preparationReason);
                return;
            }
            if (gearset != null)
            {
                if (beastmasterGearset != null)
                {
                    if (equipmentRuntime.UtcNow - beastmasterGearsetRequestedAt >= TimeSpan.FromSeconds(15))
                        FailScheduledBeastmasterPreparation(expectedState, "The equipped Beastmaster job could not be verified before Crewcible start.");
                    else
                        StatusText = "Waiting for the equipped Beastmaster job to become available.";
                    return;
                }
                if (plugin.ReadCombatProviderBlocker(TaskIdByState[expectedState]) is { } blocker)
                {
                    FailScheduledBeastmasterPreparation(expectedState, blocker);
                    return;
                }
                // One owned request, using the same confirmation window as other equipment tasks.
                beastmasterGearset = gearset;
                beastmasterRunOwner = equipmentRuntime.CharacterContentId;
                beastmasterGearsetRequestedAt = equipmentRuntime.UtcNow;
                MarkCurrentTaskWorkStarted();
                beastmasterGearsetError = equipmentRuntime.TryEquipGearset(gearset.GearsetId, out var error)
                    ? string.Empty : error;
                beastmasterGearsetConfirmation.Open(equipmentRuntime.UtcNow);
                StatusText = $"Equipping Beastmaster gearset {gearset.GearsetId}. {beastmasterGearsetError}".Trim();
                return;
            }
            if (!plugin.StartScheduledBeastmaster(weekly, out var reason))
            {
                runHadFailure = true;
                log.Warning($"[Engine] {label} could not start: {reason}");
                AdvanceToNextTask(expectedState, onlyOwnedCleanup: true);
                return;
            }
            beastmasterRunFrequency = weekly ? config.BeastmasterWeeklyFrequency : config.BeastmasterFrequency;
            beastmasterRunOwner = Plugin.PlayerState.ContentId;
            ResetScheduledBeastmasterPreparation();
            MarkCurrentTaskWorkStarted();
            return;
        }

        StatusText = service.StatusText;
        if (service.IsActive || service.IsPaused) return;
        if (service.State == BeastmasterService.RunState.Complete && beastmasterRunOwner != 0 &&
            beastmasterRunOwner == Plugin.PlayerState.ContentId)
        {
            if (!weekly && !service.CanFinalizeOrdinaryCompletion) return;
            if (service.BoardRunCompleted)
            {
                var config = GetLiveActiveConfig();
                // Schedule edits govern the next trigger; team and run choices stay snapshotted.
                beastmasterRunFrequency = weekly ? config.BeastmasterWeeklyFrequency : config.BeastmasterFrequency;
                var completedAt = DateTime.UtcNow;
                var nextReset = beastmasterRunFrequency switch
                {
                    BeastmasterTaskFrequency.Daily => ResetDetectionService.GetNextDailyReset(completedAt),
                    BeastmasterTaskFrequency.Weekly => weekly
                        ? service.WeeklyResetUtc ?? DateTime.MinValue
                        : ResetDetectionService.GetNextWeeklyReset(completedAt),
                    BeastmasterTaskFrequency.Monthly => GetFirstDayOfNextUtcMonth(completedAt),
                    _ => DateTime.MinValue,
                };
                if (weekly && beastmasterRunFrequency == BeastmasterTaskFrequency.Weekly && nextReset == DateTime.MinValue)
                {
                    runHadFailure = true;
                    log.Warning("[Engine] Beastmaster weekly reset is unavailable; cadence remains unstamped.");
                    AdvanceToNextTask(expectedState);
                    return;
                }
                if (weekly)
                {
                    config.BeastmasterWeeklyLastCompleted = completedAt;
                    config.BeastmasterWeeklyNextReset = nextReset;
                }
                else
                {
                    config.BeastmasterLastCompleted = completedAt;
                    config.BeastmasterNextReset = nextReset;
                }
            }

            // Save even an already-satisfied training goal before its optional command.
            // A terminating command cannot be sent on the void, best-effort save path.
            if (!configManager.TrySaveAccount(configManager.CurrentAccountId))
            {
                runHadFailure = true;
                service.DiscardCompletionCommand("Completion command skipped because Crewcible completion could not be saved.");
                StatusText = service.StatusText;
                log.Warning("[Engine] Crewcible completion could not be saved; no completion command was sent.");
                AdvanceToNextTask(expectedState);
                return;
            }
            log.Information(service.BoardRunCompleted
                ? $"[Engine] {label} completed: {service.StatusText}"
                : $"[Engine] {label} required no board run; cadence remains unstamped: {service.StatusText}");
            if (!weekly)
            {
                if (!service.TryExecuteCompletionCommand()) return;
                // The command may have synchronously stopped VMX or started a new run.
                if (state != expectedState || !currentTaskOwnedWorkStarted || service.IsActive || service.IsPaused)
                    return;
            }
        }
        else
        {
            service.DiscardCompletionCommand("Completion command skipped because the completed run is no longer current.");
            runHadFailure = true;
            log.Warning($"[Engine] {label} did not complete; cadence remains unstamped: {service.StatusText}");
        }
        AdvanceToNextTask(expectedState, service.StoppedForCombatProviderLoss);
    }

    private void TickSimpleRegisteredTask(
        EngineState expectedState,
        bool enabled,
        Func<bool> isActive,
        Func<bool> isComplete,
        Func<bool> isFailed,
        Action start)
    {
        var taskId = TaskIdByState[expectedState];
        var binding = taskBindings[taskId];
        if (!enabled)
        {
            binding.Cleanup();
            AdvanceToNextTask(expectedState);
            return;
        }

        if (!isActive() && !isComplete() && !isFailed())
        {
            log.Information($"[Engine] Starting {AutomationCatalog.Get(taskId).Label}");
            MarkCurrentTaskWorkStarted();
            start();
            return;
        }

        binding.Tick();
        if (!isComplete() && !isFailed())
            return;

        if (isFailed())
        {
            runHadFailure = true;
            log.Warning($"[Engine] {AutomationCatalog.Get(taskId).Label} failed: {binding.Status()}");
        }
        else
        {
            log.Information($"[Engine] {AutomationCatalog.Get(taskId).Label} completed: {binding.Status()}");
        }

        binding.Cleanup();
        AdvanceToNextTask(expectedState);
    }

    private void MarkWeeklyTaskFailed(string taskName, Action<CharacterConfig> clearLegacyFlag)
    {
        PersistCurrentCharacterConfig(config =>
        {
            clearLegacyFlag(config);
        }, $"{taskName} failure");
        log.Warning($"[Engine] {taskName} failed and remains unstamped for a future retry.");
    }

    private void MarkDailyTaskFailed(string taskName, Action<CharacterConfig> clearLegacyFlag)
    {
        PersistCurrentCharacterConfig(config =>
        {
            clearLegacyFlag(config);
        }, $"{taskName} failure");
        log.Warning($"[Engine] {taskName} failed and remains unstamped for a future retry.");
    }

    private void MarkJumboCactpotFailed(JumboCactpotRoute route)
    {
        PersistCurrentCharacterConfig(config =>
        {
            config.JumboCactpotCompletedThisWeek = false;
        }, "Jumbo Cactpot failure");
        log.Warning("[Engine] Jumbo Cactpot route {Route} failed and remains unstamped for a future retry.", route);
    }

    private void PersistRefillFromListingsCompletion(RefillFromListingsFrequency frequency)
    {
        if (frequency == RefillFromListingsFrequency.EveryAR)
            return;

        var completedAt = DateTime.UtcNow;
        PersistCurrentCharacterConfig(config =>
        {
            config.RefillFromListingsLastCompleted = completedAt;
            config.RefillFromListingsNextReset = GetNextRefillFromListingsReset(frequency, completedAt);
        }, "Retainer Listing Refill completion");
    }

    private void PersistFCBuffCompletion(FCBuffFrequency frequency, bool usedRankOneToSevenShortcut)
    {
        var completedAt = DateTime.UtcNow;
        var completion = FCBuffRecoveryPolicy.GetCompletionTimestamps(
            frequency,
            usedRankOneToSevenShortcut,
            completedAt);
        if (completion == null)
            return;

        PersistCurrentCharacterConfig(config =>
        {
            config.FCBuffLastCompleted = completion.Value.LastCompleted;
            config.FCBuffNextReset = completion.Value.NextReset;
        }, "FC Buff Refill completion");
    }

    private bool ShouldRunFCBuff(CharacterConfig config)
        => FCBuffRecoveryPolicy.ShouldRun(
            config.FCBuffFrequency,
            fcBuffService.GetCurrentFreeCompanyRank(),
            config.FCBuffLastCompleted,
            config.FCBuffNextReset,
            DateTime.UtcNow);

    private static bool ShouldRunRefillFromListings(CharacterConfig config)
    {
        if (!config.EnableRefillFromListings)
            return false;

        var now = DateTime.UtcNow;
        return config.RefillFromListingsFrequency switch
        {
            RefillFromListingsFrequency.EveryAR => true,
            RefillFromListingsFrequency.Daily => ResetDetectionService.TaskNeedsRun(config.RefillFromListingsLastCompleted, config.RefillFromListingsNextReset),
            RefillFromListingsFrequency.Weekly => ResetDetectionService.TaskNeedsRun(config.RefillFromListingsLastCompleted, config.RefillFromListingsNextReset),
            RefillFromListingsFrequency.Monthly => ShouldRunMonthlyRefill(config, now),
            _ => ResetDetectionService.TaskNeedsRun(config.RefillFromListingsLastCompleted, config.RefillFromListingsNextReset),
        };
    }

    private static bool ShouldRunMonthlyRefill(CharacterConfig config, DateTime now)
    {
        if (config.RefillFromListingsLastCompleted == DateTime.MinValue)
            return true;

        var lastCompleted = config.RefillFromListingsLastCompleted.ToUniversalTime();
        if (lastCompleted.Year != now.Year || lastCompleted.Month != now.Month)
            return true;

        return config.RefillFromListingsNextReset != DateTime.MinValue && now >= config.RefillFromListingsNextReset;
    }

    private static DateTime GetNextRefillFromListingsReset(RefillFromListingsFrequency frequency, DateTime now)
    {
        return frequency switch
        {
            RefillFromListingsFrequency.Daily => ResetDetectionService.GetNextDailyReset(now),
            RefillFromListingsFrequency.Weekly => ResetDetectionService.GetNextWeeklyReset(now),
            RefillFromListingsFrequency.Monthly => GetFirstDayOfNextUtcMonth(now),
            _ => DateTime.MinValue,
        };
    }

    private static DateTime GetFirstDayOfNextUtcMonth(DateTime now)
    {
        var utc = now.ToUniversalTime();
        var nextMonth = utc.Month == 12
            ? new DateTime(utc.Year + 1, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            : new DateTime(utc.Year, utc.Month + 1, 1, 0, 0, 0, DateTimeKind.Utc);
        return nextMonth;
    }

    private bool ShouldHoldNonDutyTaskStart(string taskName)
    {
        var blockReason = GetNonDutyTaskStartBlockReason();
        if (blockReason == null)
        {
            taskStartHoldLogged = false;
            taskStartHoldState = EngineState.Idle;
            return false;
        }

        StatusText = $"Waiting for duty/queue before {taskName}";
        if (!taskStartHoldLogged || taskStartHoldState != state)
        {
            log.Warning($"[Engine] Holding {taskName} start until duty/queue clears: {blockReason}");
            taskStartHoldLogged = true;
            taskStartHoldState = state;
        }

        return true;
    }

    private static string? GetNonDutyTaskStartBlockReason()
    {
        if (Plugin.Condition[ConditionFlag.BoundByDuty])
            return "BoundByDuty condition is active";
        if (Plugin.Condition[ConditionFlag.InDutyQueue])
            return "InDutyQueue condition is active";
        if (Plugin.Condition[ConditionFlag.WaitingForDuty])
            return "WaitingForDuty condition is active";
        if (Plugin.Condition[ConditionFlag.WaitingForDutyFinder])
            return "WaitingForDutyFinder condition is active";
        if (IsAddonVisible("ContentsFinderConfirm"))
            return "ContentsFinderConfirm is visible";
        if (IsAddonVisible("ContentsFinder"))
            return "ContentsFinder is visible";
        if (!IsPlayerAvailable())
            return "player is not available";

        return null;
    }

    private void FailScheduledBeastmasterPreparation(EngineState currentTask, string reason)
    {
        runHadFailure = true;
        StatusText = reason;
        log.Warning($"[Engine] Scheduled Crewcible could not prepare Beastmaster: {reason}");
        AdvanceToNextTask(currentTask, onlyOwnedCleanup: true);
    }

    private void ResetScheduledBeastmasterPreparation()
    {
        beastmasterGearset = null;
        beastmasterGearsetRequestedAt = DateTime.MinValue;
        beastmasterGearsetError = string.Empty;
        beastmasterGearsetConfirmation.Reset();
    }

    private void AdvanceToNextTask(EngineState currentTask, bool onlyOwnedCleanup = false)
    {
        // No scheduled command may leak into the manual completion path after ownership ends.
        if (currentTask is EngineState.RunningBeastmaster or EngineState.RunningBeastmasterWeekly)
        {
            ResetScheduledBeastmasterPreparation();
            plugin.BeastmasterService.DiscardCompletionCommand();
        }
        if (onlyOwnedCleanup)
            ownedCleanupHandoffTask = currentTask;
        if (!currentTaskOwnedWorkStarted)
        {
            log.Information($"[Engine] {currentTask} did not start owned work; advancing without settling");
            DispatchNextQueuedTask();
            return;
        }

        currentTaskOwnedWorkStarted = false;
        SetState(EngineState.SettlingTask);
    }

    private void BeginFinalHandoffSettling()
    {
        var externalBlockerPresent = arService.IsProcessing && GetExternalHandoffBlocker() != null;
        if (LifecyclePolicy.RequiresFinalSettling(
                runOwnedWorkStarted,
                arService.IsProcessing,
                externalBlockerPresent))
            SetState(EngineState.SettlingFinalHandoff);
        else
            SetState(EngineState.SignalingARDone);
    }

    private void BeginImmediateFinalization(RunOutcome outcome, string summary)
    {
        pendingRunOutcome = outcome;
        pendingRunSummary = summary;
        BeginFinalHandoffSettling();
    }

    private void CancelForSettling(string status)
    {
        ownedCleanupHandoffTask = null;
        CancelNagYourMomSeriesRankTest();
        momIPCClient.CancelActiveRun();
        if (activeDadExecution != null)
            dadIPCClient.CancelSelection(activeDadExecution);
        lootGoblinMapGatherService.Cancel();
        CancelTaskServices();
        vNavmeshIPC.Stop();
        TryCloseOwnedUiBestEffort();
        NagYourMomStatusText = status;
        NagYourDadStatusText = status;
        pendingRunOutcome = RunOutcome.Cancelled;
        pendingRunSummary = status;
        BeginFinalHandoffSettling();
    }

    private void MarkCurrentTaskWorkStarted()
    {
        ownedCleanupHandoffTask = null;
        currentTaskOwnedWorkStarted = true;
        runOwnedWorkStarted = true;
        RecordWatchdogProgress("owned work started");
    }

    private void ResetTaskServices()
    {
        ResetScheduledBeastmasterPreparation();
        foreach (var reset in taskBindings.Values.Select(binding => binding.Reset).Distinct())
            reset();
        fcBuffInventoryService.Reset();
        workshopBellService.Reset();
    }

    private void CancelTaskServices()
    {
        ResetScheduledBeastmasterPreparation();
        ResetReturnBeforeNag(cancelTravel: true);
        foreach (var cancel in taskBindings.Values.Select(binding => binding.Cancel).Distinct())
            cancel();
        fcBuffInventoryService.Reset();
        workshopBellService.Reset();
    }

    private bool TickTaskWatchdog()
    {
        if (!TaskIdByState.ContainsKey(state))
        {
            ResetWatchdog();
            return false;
        }

        var now = DateTime.UtcNow;
        var pauseReason = GetTaskWatchdogPauseReason();
        if (pauseReason != null)
        {
            if (!string.Equals(watchdogPauseReason, pauseReason, StringComparison.Ordinal))
                log.Information($"[Engine][Watchdog] Suspended in {state}: {pauseReason}");
            watchdogPauseReason = pauseReason;
            watchdogLastProgressAt = now;
            watchdogLastSignature = BuildWatchdogSignature();
            return false;
        }

        if (!string.IsNullOrEmpty(watchdogPauseReason))
        {
            log.Information($"[Engine][Watchdog] Re-armed in {state} after {watchdogPauseReason}");
            watchdogPauseReason = string.Empty;
            watchdogLastProgressAt = now;
            watchdogLastSignature = BuildWatchdogSignature();
            return false;
        }

        var signature = BuildWatchdogSignature();
        if (!string.Equals(signature, watchdogLastSignature, StringComparison.Ordinal))
        {
            watchdogLastSignature = signature;
            watchdogLastProgressAt = now;
            return false;
        }

        if (watchdogLastProgressAt == DateTime.MinValue)
        {
            watchdogLastProgressAt = now;
            return false;
        }

        if (!TaskWatchdogPolicy.ShouldTimeout(now, watchdogLastProgressAt, paused: false))
            return false;

        var timedOutState = state;
        var taskId = TaskIdByState[timedOutState];
        var stalledFor = now - watchdogLastProgressAt;
        var summary = $"{taskId} stalled for {stalledFor.TotalMinutes:F1} minutes without observable progress";
        if (RecoverOwnedBeastmaster(summary))
        {
            log.Warning($"[Engine][Watchdog] {summary}; retaining the current Crewcible task for recovery");
            WriteIncident("task-watchdog-timeout", summary);
            return true;
        }
        log.Error($"[Engine][Watchdog] {summary}; cleaning task and continuing queue");
        WriteIncident("task-watchdog-timeout", summary);
        CleanupFaultingWork(timedOutState, "watchdog timeout");
        runHadFailure = true;
        AdvanceToNextTask(timedOutState);
        return true;
    }

    private bool RecoverOwnedBeastmaster(string reason)
    {
        if (!currentTaskOwnedWorkStarted || beastmasterGearset != null ||
            state is not (EngineState.RunningBeastmaster or EngineState.RunningBeastmasterWeekly))
            return false;
        var service = plugin.BeastmasterService;
        try
        {
            // A completed plan still needs its normal completion/cadence handling.
            // Otherwise reuse the service's five-second recovery without cancelling it.
            if (!service.IsPaused && service.State != BeastmasterService.RunState.Complete) service.Recover(reason);
        }
        catch (Exception ex)
        {
            log.Error($"[Engine] Crewcible recovery observation failed; retaining the current task: {ex}");
        }
        StatusText = service.StatusText;
        stateEnteredAt = DateTime.UtcNow;
        ResetWatchdog();
        return true;
    }

    private string? GetTaskWatchdogPauseReason()
    {
        if (state is (EngineState.RunningBeastmaster or EngineState.RunningBeastmasterWeekly) && plugin.BeastmasterService.IsPaused)
            return "Crewcible is paused";
        if (state == EngineState.RunningCustomDeliveries && customDeliveriesService.IsFishing)
            return "owned fishing handler enforces its ten-minute qualifying-fish deadline";
        if (state == EngineState.RunningChocoboStables && chocoboStablesService.IsAcquiringOnion)
            return "Owned onion acquisition is still active";
        if (state == EngineState.RunningNagYourMom && nagYourMomRequestIssued
            && (nagYourMomWindowExpired || DateTime.UtcNow >= nagYourMomQueueDeadlineUtc))
            return "mom window closed; awaiting confirmed withdrawal or match exit";
        if (state == EngineState.RunningNagYourMom && nagYourMomWaitingForSeriesRank)
            return "mom is checking series rank";
        if (!clientState.IsLoggedIn)
            return "client logged out";
        if (Plugin.ObjectTable.LocalPlayer == null)
            return "local player unavailable";
        if (Plugin.Condition[ConditionFlag.BoundByDuty] || Plugin.Condition[ConditionFlag.BoundByDuty56])
            return "duty-bound";
        if (Plugin.Condition[ConditionFlag.InDutyQueue]
            || Plugin.Condition[ConditionFlag.WaitingForDuty]
            || Plugin.Condition[ConditionFlag.WaitingForDutyFinder])
            return "duty queue/wait";
        if (Plugin.Condition[ConditionFlag.InCombat] || Plugin.Condition[ConditionFlag.Casting])
            return "combat/casting";
        if (Plugin.Condition[ConditionFlag.BetweenAreas] || Plugin.Condition[ConditionFlag.BetweenAreas51])
            return "zoning";
        if (Plugin.Condition[ConditionFlag.Occupied]
            || Plugin.Condition[ConditionFlag.OccupiedInQuestEvent]
            || Plugin.Condition[ConditionFlag.OccupiedInCutSceneEvent]
            || Plugin.Condition[ConditionFlag.WatchingCutscene])
            return "occupied/cutscene";
        if (!IsPlayerAvailable())
            return "player unavailable";
        return null;
    }

    private string BuildWatchdogSignature()
        => string.Join(
            '|',
            state,
            runQueueIndex,
            TaskIdByState.TryGetValue(state, out var id) && taskBindings.TryGetValue(id, out var binding)
                ? binding.WatchdogProgress()
                : StatusText,
            workshopBellService.StatusText);

    private void RecordWatchdogProgress(string reason)
    {
        watchdogLastProgressAt = DateTime.UtcNow;
        watchdogLastSignature = BuildWatchdogSignature();
        watchdogPauseReason = string.Empty;
        log.Debug($"[Engine][Watchdog] Progress: {reason}");
    }

    private void ResetWatchdog()
    {
        watchdogLastProgressAt = DateTime.MinValue;
        watchdogLastSignature = string.Empty;
        watchdogPauseReason = string.Empty;
    }

    private void CleanupFaultingWork(EngineState faultingState, string reason)
    {
        ResetReturnBeforeNag(cancelTravel: true);
        if (TaskIdByState.TryGetValue(faultingState, out var taskId) &&
            taskBindings.TryGetValue(taskId, out var binding))
        {
            binding.Cancel();
        }
        else
        {
            CancelTaskServices();
        }

        vNavmeshIPC.Stop();
        TryCloseOwnedUiBestEffort();
        log.Warning($"[Engine] Cleaned faulting work in {faultingState} after {reason}");
    }

    private void WriteIncident(string type, string summary)
    {
        try
        {
            var taskId = TaskIdByState.TryGetValue(state, out var id) ? id : string.Empty;
            incidentWriter.Write(new VermaxionIncident(
                DateTime.UtcNow,
                type,
                state.ToString(),
                taskId,
                summary,
                $"queueIndex={runQueueIndex}; queue=[{string.Join(',', runQueue)}]; ownedTask={currentTaskOwnedWorkStarted}; ownedRun={runOwnedWorkStarted}; blocker={GetHandoffBlocker() ?? "none"}; signature={BuildWatchdogSignature()}"));
        }
        catch (Exception ex)
        {
            log.Error($"[Engine] Failed to write Vermaxion incident: {ex.Message}");
        }
    }

    private bool TickHandoffSettling(string phase, bool finalHandoff = false)
    {
        TickHandoffCleanup();
        yesAlreadyIPC.Pause();

        if (retainerUiOwned && (retainerCleanupPending || retainerListingRefillService.HasPendingRetainerUi))
            retainerCleanupPending = retainerListingRefillService.TickFinalUiClose(out retainerCleanupStatus);

        if (finalHandoff && arService.IsProcessing && !fishingService.IsActive)
            TickOrphanOceanFishingResult();

        var blocker = finalHandoff ? GetFinalHandoffBlocker() : GetHandoffBlocker();
        var now = DateTime.UtcNow;
        if (blocker != null)
        {
            var blockerChanged = !string.Equals(handoffBlockerReason, blocker, StringComparison.Ordinal);
            handoffQuietSince = DateTime.MinValue;
            handoffBlockerReason = blocker;
            StatusText = $"Settling: {blocker}";

            if (blockerChanged)
            {
                handoffBlockerSince = now;
                handoffBlockerLastWarningAt = DateTime.MinValue;
                log.Information($"[Engine] Waiting for {phase}: {blocker}");
                handoffBlockerLastLoggedAt = now;
            }
            else if (handoffBlockerLastLoggedAt == DateTime.MinValue ||
                     now - handoffBlockerLastLoggedAt >= HandoffBlockerLogThrottle)
            {
                log.Information($"[Engine] Waiting for {phase}: {blocker}");
                handoffBlockerLastLoggedAt = now;
            }

            if (handoffBlockerSince != DateTime.MinValue &&
                now - handoffBlockerSince >= HandoffBlockerWarningThrottle &&
                (handoffBlockerLastWarningAt == DateTime.MinValue ||
                 now - handoffBlockerLastWarningAt >= HandoffBlockerWarningThrottle))
            {
                log.Warning($"[Engine] Handoff remains blocked for {(now - handoffBlockerSince).TotalSeconds:F0}s: {blocker}. Ownership retained; Full Stop is the only forced release.");
                handoffBlockerLastWarningAt = now;
            }

            return false;
        }

        if (handoffQuietSince == DateTime.MinValue)
        {
            handoffQuietSince = now;
            handoffBlockerReason = string.Empty;
            handoffBlockerLastLoggedAt = DateTime.MinValue;
            log.Information($"[Engine] {phase} is quiet; holding ownership for {HandoffQuietPeriod.TotalSeconds:F0}s");
        }

        var quietFor = now - handoffQuietSince;
        StatusText = $"Settling: quiet {quietFor.TotalSeconds:F1}/{HandoffQuietPeriod.TotalSeconds:F1}s";
        if (quietFor < HandoffQuietPeriod)
            return false;

        log.Information($"[Engine] {phase} quiet-period complete");
        if (retainerUiOwned)
        {
            retainerListingRefillService.Reset();
        }
        return true;
    }

    private string? GetHandoffBlocker()
        => GetServiceOwnedHandoffBlocker() ?? GetExternalHandoffBlocker();

    private string? GetFinalHandoffBlocker()
    {
        if (runOwnedWorkStarted)
            return GetServiceOwnedHandoffBlocker() ??
                   GetExternalHandoffBlocker(requireActiveSession: fishingService.IsActive);

        return arService.IsProcessing
            ? GetExternalHandoffBlocker(requireActiveSession: fishingService.IsActive)
            : null;
    }

    private string? GetServiceOwnedHandoffBlocker()
    {
        if (plugin.IslandSanctuaryRun.IsActive || plugin.IslandSanctuaryRun.IsCleanupPending)
            return plugin.IslandSanctuaryRun.StatusText;
        if (plugin.BeastmasterService.IsActive || plugin.BeastmasterService.IsPaused)
            return $"Beastmaster service active ({plugin.BeastmasterService.StatusText})";
        if (retainerCleanupPending)
            return retainerCleanupStatus;
        if (RequiresAutoRetainerSuppression && GetRetainerControlBlocker() is { } ownershipBlocker)
            return ownershipBlocker;
        if (fcBuffService.IsActive)
            return $"FC Buff service active ({fcBuffService.StatusText})";
        if (fcBuffInventoryService.IsActive)
            return "FC Buff Inventory service active";
        if (vendorStockService.IsActive)
            return "Vendor Stock service active";
        if (plugin.SilverChocoboFeatherService.HasOwnedExchange)
            return plugin.SilverChocoboFeatherService.StatusText;
        if (fishingService.IsActive)
            return $"Fishing service active ({fishingService.StatusText})";
        if (registerRegistrablesService.IsActive)
            return "Register Registrables service active";
        if (retainerListingRefillService.IsActive)
            return "Retainer Listing Refill service active";
        if (workshopBellService.IsActive)
            return "Workshop Bell service active";
        if (verminionService.IsActive)
            return $"Verminion service active ({verminionService.StatusText})";
        if (cactpotService.IsActive)
            return $"Cactpot service active ({cactpotService.StatusText})";
        if (fashionReportService.IsActive)
            return $"Fashion Report service active ({fashionReportService.State})";
        if (customDeliveriesService.IsActive)
            return $"Custom Deliveries service active ({customDeliveriesService.StatusText})";
        if (chocoboStablesService.IsActive)
            return $"Chocobo Stables service active ({chocoboStablesService.StatusText})";
        if (chocoboRaceService.IsActive)
            return $"Chocobo Racing service active ({chocoboRaceService.StatusText})";
        if (gearUpdaterService.IsActive)
            return $"Gear Updater active ({gearUpdaterService.StatusText})";
        if (highestCombatJobService.IsActive)
            return $"Highest Combat Job active ({highestCombatJobService.StatusText})";
        if (currentJobEquipmentService.IsActive)
            return $"Current Job Equipment active ({currentJobEquipmentService.StatusText})";
        if (alliedSocietyService.IsActive || alliedSocietyService.OwnsRotation)
            return $"Allied Society active ({alliedSocietyService.StatusText})";
        if (seasonalGearService.IsActive)
            return $"Seasonal Gear active ({seasonalGearService.StatusText})";
        if (afterArParkService.IsActive)
            return $"After-AR Park active ({afterArParkService.StatusText})";
        if (minionRouletteService.IsActive)
            return $"Minion Roulette active ({minionRouletteService.StatusText})";

        var visibleAddon = TaskOwnedAddonNames.FirstOrDefault(IsAddonVisible);
        if (visibleAddon != null)
            return $"{visibleAddon} addon is visible";

        return null;
    }

    private string? GetExternalHandoffBlocker(bool requireActiveSession = true)
    {
        if (!plugin.IslandSanctuaryRun.IsActive && !plugin.IslandSanctuaryRun.IsCleanupPending &&
            plugin.IslandSanctuaryRun.ProviderStatus is { Busy: true })
            return "Calypso is busy with other work; no request was sent.";
        var resultAddon = GameHelpers.GetIKDResultAddonSnapshot();
        return ExternalHandoffPolicy.GetBlocker(new ExternalHandoffSnapshot(
            clientState.TerritoryType,
            resultAddon.Visible,
            resultAddon.Ready,
            lifestreamIPC.IsBusy(),
            Plugin.Condition[ConditionFlag.BoundByDuty] || Plugin.Condition[ConditionFlag.BoundByDuty56],
            Plugin.Condition[ConditionFlag.InDutyQueue] ||
            Plugin.Condition[ConditionFlag.WaitingForDuty] ||
            Plugin.Condition[ConditionFlag.WaitingForDutyFinder],
            Plugin.Condition[ConditionFlag.BetweenAreas] || Plugin.Condition[ConditionFlag.BetweenAreas51],
            Plugin.Condition[ConditionFlag.Occupied] ||
            Plugin.Condition[ConditionFlag.OccupiedInQuestEvent] ||
            Plugin.Condition[ConditionFlag.OccupiedInCutSceneEvent] ||
            Plugin.Condition[ConditionFlag.WatchingCutscene],
            Plugin.Condition[ConditionFlag.InCombat] || Plugin.Condition[ConditionFlag.Casting],
            clientState.IsLoggedIn,
            IsPlayerAvailable()), requireActiveSession);
    }

    private void TickOrphanOceanFishingResult()
    {
        var now = DateTime.UtcNow;
        if (orphanResultSettlingSince == DateTime.MinValue)
            orphanResultSettlingSince = now;

        var elapsed = now - orphanResultSettlingSince;
        var sinceLastPoll = orphanResultLastPollAt == DateTime.MinValue
            ? TimeSpan.MaxValue
            : now - orphanResultLastPollAt;
        if (elapsed >= OceanFishingResultClosePolicy.InitialDelay &&
            sinceLastPoll >= OceanFishingResultClosePolicy.PollInterval)
        {
            orphanResultAddonSnapshot = GameHelpers.GetIKDResultAddonSnapshot();
            orphanResultLastPollAt = now;
        }

        if (elapsed >= OceanFishingResultClosePolicy.Timeout &&
            orphanResultAddonSnapshot.Visible &&
            !orphanResultTimeoutLogged)
        {
            orphanResultTimeoutLogged = true;
            log.Warning(
                $"[Engine][IKDResult] Orphan result remained visible after {OceanFishingResultClosePolicy.Timeout.TotalSeconds:F0}s; " +
                $"continuing close attempts and retaining AR ownership. {orphanResultAddonSnapshot.Detail}");
        }

        var decision = OceanFishingResultClosePolicy.Decide(new OceanFishingResultCloseSnapshot(
            elapsed,
            sinceLastPoll,
            orphanResultLastCallbackAt == DateTime.MinValue
                ? TimeSpan.MaxValue
                : now - orphanResultLastCallbackAt,
            orphanResultAddonSnapshot.Found,
            orphanResultAddonSnapshot.Visible,
            orphanResultAddonSnapshot.Ready,
            orphanResultCallbackDispatched,
            ResultClosed: false,
            PostVoyageTransitionObserved: false,
            PostVoyageSettled: false));

        if (decision.Action == OceanFishingResultCloseAction.FireCallback)
        {
            if (GameHelpers.TryCloseReadyIKDResult(out var firedSnapshot, out var closeError))
            {
                orphanResultAddonSnapshot = firedSnapshot;
                orphanResultCallbackDispatched = true;
                orphanResultLastCallbackAt = now;
                log.Information($"[Engine][IKDResult] Fired close callback: IKDResult true 0; {firedSnapshot.Detail}");
            }
            else
            {
                orphanResultAddonSnapshot = firedSnapshot;
                if (!string.IsNullOrWhiteSpace(closeError))
                    log.Warning($"[Engine][IKDResult] Ready close callback failed; retaining AR ownership: {closeError}");
            }
        }
        else if (decision.ResultClosed && orphanResultCallbackDispatched && !orphanResultClosureLogged)
        {
            orphanResultClosureLogged = true;
            log.Information($"[Engine][IKDResult] Orphan result window closed; {orphanResultAddonSnapshot.Detail}");
        }
    }

    internal static bool ShouldPreserveVerminionCommence(bool preparingVerminionReload, VerminionProgress progress,
        bool matchingQueue, string prompt, string expectedDutyName) => preparingVerminionReload && progress.PendingMatch != 0 &&
        VerminionDutyRules.IsVerminion(progress.PendingDuty) && matchingQueue &&
        expectedDutyName.Length > 0 && prompt == expectedDutyName;

    private void TryCloseOwnedUiBestEffort(UiCloseFallbackMode fallbackMode = UiCloseFallbackMode.Always,
        bool preserveVerminionResult = false)
    {
        // Vendor menus and their cleanup belong to ADS, including shared confirmation dialogs.
        if (AdsOwnsVendorUi()) return;
        // Pending native entry and combat-provider restoration remain owned by Beastmaster.
        if (plugin.BeastmasterService.IsActive || plugin.BeastmasterService.IsPaused) return;
        if (RequiresAutoRetainerSuppression && GetRetainerControlBlocker() != null)
            return;
        if (retainerUiOwned)
        {
            if (retainerCleanupPending || retainerListingRefillService.HasPendingRetainerUi)
                retainerCleanupPending = retainerListingRefillService.TickFinalUiClose(out retainerCleanupStatus);
            // Refill cleanup must not fall through to generic Talk/ESC handling.
            return;
        }
        var knownAddonWasVisible = TaskOwnedAddonNames.Any(IsAddonVisible);
        var keepVerminionResult = preserveVerminionResult && IsAddonVisible("LovmResult");
        var keepVerminionCommence = false;
        if (preserveVerminionResult && configManager.GetActiveConfig().VerminionProgress is { PendingMatch: not 0 } progress &&
            VerminionDutyRules.IsVerminion(progress.PendingDuty))
        {
            keepVerminionCommence = ShouldPreserveVerminionCommence(preserveVerminionResult, progress,
                VerminionGameInteraction.HasBattleQueue(progress.PendingDuty),
                TryGetAddonText("ContentsFinderConfirm", 49, out var prompt) ? prompt : string.Empty,
                VerminionGameInteraction.BattleDutyName(progress.PendingDuty));
        }

        foreach (var addonName in TaskOwnedAddonNames)
            if ((!keepVerminionResult || addonName != "LovmResult") &&
                (!keepVerminionCommence || addonName is not ("ContentsFinder" or "ContentsFinderConfirm")))
                TryCloseAddonByCallback(addonName);

        // The selected reload task must reconcile its saved admission/result first.
        // Explicit FULL STOP retains the normal cleanup behavior.
        if (!keepVerminionResult && !keepVerminionCommence &&
            UiCloseFallbackPolicy.ShouldPressFallbackEscape(fallbackMode, knownAddonWasVisible))
            ResetInteractionState();
    }

    private void ResetHandoffTracking()
    {
        handoffQuietSince = DateTime.MinValue;
        handoffBlockerLastLoggedAt = DateTime.MinValue;
        handoffMovementStopLastIssuedAt = DateTime.MinValue;
        handoffBlockerReason = string.Empty;
        handoffBlockerSince = DateTime.MinValue;
        handoffBlockerLastWarningAt = DateTime.MinValue;
    }

    private void TickHandoffCleanup()
    {
        if (ownedCleanupHandoffTask != null)
            return;

        var now = DateTime.UtcNow;
        if (handoffMovementStopLastIssuedAt != DateTime.MinValue &&
            now - handoffMovementStopLastIssuedAt < TimeSpan.FromSeconds(1))
        {
            return;
        }

        handoffMovementStopLastIssuedAt = now;
        vNavmeshIPC.Stop();
    }

    private void BuildRunQueue(CharacterConfig config)
    {
        runQueue.Clear();
        runQueueIndex = -1;
        LastPlan = BuildAutomationPlan(config);
        foreach (var entry in LastPlan)
            log.Information($"[Engine][Plan] {entry}");

        var eligibility = taskBindings.ToDictionary(
            pair => pair.Key,
            pair => GetActiveRunEligibility(pair.Key, config),
            StringComparer.Ordinal);
        var scopedOrder = AutomationRunScopePolicy.FilterOrderedIds(
            GetNormalizedTaskOrder(),
            activeRunScope);
        var runnableIds = AutomationDispatchPlanner.BuildRunnableQueue(scopedOrder, eligibility);
        runQueue.AddRange(runnableIds.Select(id => TaskStateById[id]));
    }

    private IReadOnlyList<AutomationPlanEntry> BuildAutomationPlan(CharacterConfig config)
    {
        var entries = new List<AutomationPlanEntry>(AutomationCatalog.Features.Count);
        foreach (var feature in AutomationCatalog.Features)
        {
            var phase = feature.DefaultPhase.ToString();
            TaskEligibility eligibility;
            if (feature.Owner == AutomationOwner.EngineTask)
            {
                var configuredPhase = configuration.PostProcessTaskPlacement.TryGetValue(feature.Id, out var placement)
                    ? placement
                    : feature.DefaultPhase;
                phase = configuredPhase.ToString();
                if (!AutomationRunScopePolicy.IncludesTask(activeRunScope, feature.Id))
                {
                    eligibility = TaskEligibility.Blocked("Excluded from this manual single-task run.");
                }
                else
                {
                    var phaseMatches = activePhaseFilter == RunTaskPhaseFilter.All ||
                                       activePhaseFilter == RunTaskPhaseFilter.BeforeAR && configuredPhase == PostProcessTaskPhase.BeforeAR ||
                                       activePhaseFilter == RunTaskPhaseFilter.AfterAR && configuredPhase == PostProcessTaskPhase.AfterAR;
                    eligibility = phaseMatches
                        ? GetActiveRunEligibility(feature.Id, config)
                        : TaskEligibility.Blocked($"Assigned to {configuredPhase}, outside this {activePhaseFilter} run.");
                }
            }
            else if (feature.Owner == AutomationOwner.RunHook)
            {
                eligibility = !activeRunScope.AllowRunHooks
                    ? TaskEligibility.Blocked("Suppressed for this manual single-task run.")
                    : !config.EnableMiscCmd
                    ? TaskEligibility.Disabled("Misc Commands is disabled for this character.")
                    : activePhaseFilter == RunTaskPhaseFilter.BeforeAR
                        ? TaskEligibility.Blocked("Misc Commands does not arm or run a Before-AR pass by itself.")
                        : TaskEligibility.Runnable("Runs once at the start of this applicable engine run.");
            }
            else if (feature.Owner == AutomationOwner.PreemptiveCoordinator)
            {
                eligibility = config.EnableFishing
                    ? TaskEligibility.Unsupported("Owned by FishingStartupCoordinator before engine dispatch; it is not reorderable.")
                    : TaskEligibility.Disabled("Fishing is disabled for this character.");
            }
            else if (feature.Owner == AutomationOwner.ConfigOnlyWip)
            {
                eligibility = TaskEligibility.Unsupported("Configuration-only WIP; no runtime dispatch is advertised.");
            }
            else
            {
                var property = typeof(CharacterConfig).GetProperty(feature.FlagProperty);
                var enabled = property?.GetValue(config) as bool? == true;
                eligibility = enabled
                    ? TaskEligibility.Unsupported("Child route option; dispatched only through nag your mom.")
                    : TaskEligibility.Disabled("Child route option is disabled.");
            }

            entries.Add(new AutomationPlanEntry(
                feature.Id,
                feature.Label,
                feature.OwnershipLabel,
                phase,
                eligibility.Status,
                eligibility.Reason));
        }

        return entries;
    }

    private string BuildNoRunnableWorkSummary()
    {
        var reasons = LastPlan
            .Where(entry => entry.Status is TaskEligibilityStatus.Blocked or TaskEligibilityStatus.Unsupported)
            .Select(entry => $"{entry.Label}: {entry.Reason}")
            .Take(4)
            .ToList();
        return reasons.Count == 0
            ? "All configured engine tasks are disabled or not due"
            : $"No runnable work. {string.Join(" | ", reasons)}";
    }

    private void DispatchNextQueuedTask(bool handoffSettled = false)
    {
        currentTaskOwnedWorkStarted = false;
        while (++runQueueIndex < runQueue.Count)
        {
            var nextState = runQueue[runQueueIndex];
            var taskId = TaskIdByState[nextState];
            var liveConfig = GetLiveActiveConfig();
            var eligibility = GetActiveRunEligibility(taskId, liveConfig);
            if (!eligibility.IsRunnable)
            {
                log.Information($"[Engine] Skipping queued task after dispatch revalidation: {taskId} ({eligibility.Status}: {eligibility.Reason})");
                continue;
            }

            if (nextState is EngineState.RunningRetainerListingRefill or EngineState.RunningCustomDeliveries or EngineState.RunningChocoboStables or EngineState.RunningIslandSanctuary or
                EngineState.RunningBeastmaster or EngineState.RunningBeastmasterWeekly)
                retainerSuppressionRequired = true;
            if (nextState != EngineState.RunningRetainerListingRefill)
                retainerUiOwned = false;
            SetState(nextState);
            return;
        }

        // The last task already supplied the quiet period; SignalingARDone still checks for new blockers.
        if (handoffSettled)
            SetState(EngineState.SignalingARDone);
        else
            BeginFinalHandoffSettling();
    }

    private void RevalidatePlannedQueue()
    {
        var liveConfig = GetLiveActiveConfig();
        runQueue.RemoveAll(taskState => !GetActiveRunEligibility(TaskIdByState[taskState], liveConfig).IsRunnable);
        runQueueIndex = -1;
    }

    private TaskEligibility GetActiveRunEligibility(string taskId, CharacterConfig config)
        => ApplyTeleportGilFloor(taskId, config, EvaluateActiveRunEligibility(taskId, config));

    private TaskEligibility EvaluateActiveRunEligibility(string taskId, CharacterConfig config)
    {
        if (activeRunScope.BypassSelectedScheduling && activeRunScope.SingleTaskId == PostProcessTaskOrder.IslandSanctuary && taskId == PostProcessTaskOrder.IslandSanctuary)
            return EvaluateIslandSanctuary(config, manual: true);
        if (activeRunScope.BypassSelectedScheduling && activeRunScope.SingleTaskId == taskId &&
            taskId is PostProcessTaskOrder.Beastmaster or PostProcessTaskOrder.BeastmasterWeekly)
            return EvaluateBeastmaster(config, taskId == PostProcessTaskOrder.BeastmasterWeekly, ignoreScheduling: true);
        if (activeRunScope.BypassSelectedScheduling && activeRunScope.SingleTaskId == PostProcessTaskOrder.ChocoboStables && taskId == PostProcessTaskOrder.ChocoboStables)
            return EvaluateChocoboStables(config, true);
        if (activeRunScope.BypassSelectedScheduling &&
            activeRunScope.SingleTaskId == PostProcessTaskOrder.CustomDeliveries &&
            taskId == PostProcessTaskOrder.CustomDeliveries)
            return EvaluateCustomDeliveries(config, ignoreSchedulingFlag: true);
        if (activeRunScope.BypassSelectedScheduling &&
            activeRunScope.SingleTaskId == PostProcessTaskOrder.RefillListings &&
            taskId == PostProcessTaskOrder.RefillListings)
            return TaskEligibility.Runnable();
        if (activeRunScope.BypassSelectedScheduling &&
            string.Equals(
                activeRunScope.SingleTaskId,
                PostProcessTaskOrder.RetainerEquipping,
                StringComparison.Ordinal) &&
            string.Equals(taskId, PostProcessTaskOrder.RetainerEquipping, StringComparison.Ordinal))
        {
            return EvaluateRetainerEquipping(config, ignoreSchedulingFlag: true);
        }

        return taskBindings[taskId].Eligibility(config);
    }

    private List<string> GetNormalizedTaskOrder()
    {
        if (PostProcessTaskOrder.Normalize(configuration))
            configuration.Save();

        if (activePhaseFilter == RunTaskPhaseFilter.All)
            return configuration.PostProcessTaskOrder;

        var phase = activePhaseFilter == RunTaskPhaseFilter.BeforeAR
            ? PostProcessTaskPhase.BeforeAR
            : PostProcessTaskPhase.AfterAR;

        return configuration.PostProcessTaskOrder
            .Where(id => configuration.PostProcessTaskPlacement.TryGetValue(id, out var placement) && placement == phase)
            .ToList();
    }

    private bool HasRunnableTaskForPhase(CharacterConfig config, PostProcessTaskPhase phase)
    {
        return GetRunnableTaskIdsForPhase(config, phase).Any();
    }

    public IReadOnlyList<string> GetRunnableTaskIdsForPhase(PostProcessTaskPhase phase)
    {
        return GetRunnableTaskIdsForPhase(configManager.GetActiveConfig(), phase);
    }

    private List<string> GetRunnableTaskIdsForPhase(CharacterConfig config, PostProcessTaskPhase phase)
    {
        if (PostProcessTaskOrder.Normalize(configuration))
            configuration.Save();

        return LifecyclePolicy.BuildRunnableQueue(
            configuration.PostProcessTaskOrder,
            id => configuration.PostProcessTaskPlacement.TryGetValue(id, out var placement) && placement == phase,
            id => taskBindings.TryGetValue(id, out var binding) && ApplyTeleportGilFloor(id, config, binding.Eligibility(config)).IsRunnable);
    }

    private bool ShouldRunTask(string id, CharacterConfig config)
        => taskBindings.TryGetValue(id, out var binding) && ApplyTeleportGilFloor(id, config, binding.Eligibility(config)).IsRunnable;

    private void CompleteRun()
    {
        var outcome = pendingRunOutcome != RunOutcome.None
            ? pendingRunOutcome
            : runHadFailure
                ? RunOutcome.PartialFailure
                : runOwnedWorkStarted
                    ? RunOutcome.Succeeded
                    : RunOutcome.Skipped;
        var summary = !string.IsNullOrWhiteSpace(pendingRunSummary)
            ? pendingRunSummary
            : outcome switch
            {
                RunOutcome.Succeeded => "All planned work completed",
                RunOutcome.PartialFailure => "Run completed with one or more task failures",
                RunOutcome.Skipped => "No runnable work",
                _ => outcome.ToString(),
            };

        RecordRunCompletion(outcome, summary);
        log.Information($"[Engine] === Vermaxion run complete: outcome={outcome}, summary={summary} ===");
        ResetRunTracking();
        SetState(EngineState.Idle);
    }

    private void RecordRunCompletion(RunOutcome outcome, string summary)
    {
        LastRunOutcome = outcome;
        LastRunSummary = summary;
        LastRunCompletedAtUtc = DateTime.UtcNow;
        if (retainerlessTimerRun)
            LastRetainerlessTimerRunCompletedAtUtc = LastRunCompletedAtUtc;
    }

    private void ResetRunTracking()
    {
        ResetScheduledBeastmasterPreparation();
        retainerSuppressionRequired = false;
        retainerlessTimerRun = false;
        retainerlessTimerCharacterId = 0;
        retainerlessTimerAccountId = string.Empty;
        suppressionReleasedForHandoff = false;
        retainerCleanupPending = false;
        retainerUiOwned = false;
        retainerWorkCharacterId = 0;
        retainerCleanupStatus = string.Empty;
        runQueue.Clear();
        runQueueIndex = -1;
        currentTaskOwnedWorkStarted = false;
        runOwnedWorkStarted = false;
        ownedCleanupHandoffTask = null;
        runHadFailure = false;
        pendingRunOutcome = RunOutcome.None;
        pendingRunSummary = string.Empty;
        requireEnabledConfig = false;
        miscHookRan = false;
        activeConfig = null;
        activePhaseFilter = RunTaskPhaseFilter.All;
        activeRunScope = AutomationRunScope.Full;
        ResetOrphanResultTracking();
        ResetWatchdog();
    }

    private void ResetOrphanResultTracking()
    {
        orphanResultSettlingSince = DateTime.MinValue;
        orphanResultLastPollAt = DateTime.MinValue;
        orphanResultLastCallbackAt = DateTime.MinValue;
        orphanResultAddonSnapshot = OceanFishingResultAddonSnapshot.NotPolled;
        orphanResultCallbackDispatched = false;
        orphanResultClosureLogged = false;
        orphanResultTimeoutLogged = false;
    }

    private void SetState(EngineState newState)
    {
        ResetReturnBeforeNag(cancelTravel: true);
        log.Debug($"[Engine] State: {state} -> {newState}");
        state = newState;
        stateEnteredAt = DateTime.UtcNow;
        RecordWatchdogProgress($"state entered {newState}");

        StatusText = newState switch
        {
            EngineState.Idle => "Idle",
            EngineState.Starting => "Starting...",
            EngineState.CheckingResets => "Checking resets",
            EngineState.RunningFCBuff => "FC Buff Refill",
            EngineState.RunningVendorStock => "Vendor Stock",
            EngineState.RunningSilverChocoboFeathers => "Silver Chocobo Feathers",
            EngineState.RunningRegisterRegistrables => "Register Registrables",
            EngineState.RunningGearUpdater => "Gear Updater",
            EngineState.RunningHighestCombatJob => "Highest Combat Job",
            EngineState.RunningCurrentJobEquipment => "Current Job Equipment",
            EngineState.RunningAlliedSociety => "Allied Society",
            EngineState.RunningSeasonalGear => "Seasonal Gear",
            EngineState.RunningAfterArPark => "After-AR Park",
            EngineState.RunningMinionRoulette => "Minion Roulette",
            EngineState.RunningRetainerListingRefill => "Retainer Listing Refill",
            EngineState.RunningRetainerEquipping => "Retainer Equipping",
            EngineState.RunningVerminion => "Verminion Queue",
            EngineState.RunningMiniCactpot => "Mini Cactpot",
            EngineState.RunningJumboCactpot => "Jumbo Cactpot",
            EngineState.RunningFashionReport => "Fashion Report",
            EngineState.RunningCustomDeliveries => "Custom Deliveries",
            EngineState.RunningChocoboStables => "Chocobo Stables",
            EngineState.RunningIslandSanctuary => "Island Sanctuary",
            EngineState.RunningChocoboRacing => "Chocobo Racing",
            EngineState.RunningBeastmaster => "Beastmaster",
            EngineState.RunningBeastmasterWeekly => "Beastmaster weeklies",
            EngineState.RunningLootGoblinMapGather => "LootGoblin Map Gather",
            EngineState.RunningNagYourMom => "nag your mom",
            EngineState.RunningNagYourDad => "nag your dad",
            EngineState.SettlingTask => "Settling task handoff",
            EngineState.SettlingFinalHandoff => "Settling final handoff",
            EngineState.SignalingARDone => "Signaling AR",
            EngineState.Complete => "Complete",
            EngineState.Error => "Error",
            _ => "Unknown",
        };

        if (newState != EngineState.RunningNagYourMom)
        {
            ClearNagYourMomTracking();
            nagYourMomRouteCursor = 0;
        }
        if (newState != EngineState.RunningNagYourDad)
            activeDadExecution = null;
        if (newState != EngineState.RunningLootGoblinMapGather && lootGoblinMapGatherService.IsComplete)
            lootGoblinMapGatherService.Reset();
        if (newState != EngineState.RunningJumboCactpot)
            activeJumboCactpotRoute = null;
        if (newState != EngineState.RunningMiniCactpot && newState != EngineState.RunningJumboCactpot)
        {
            taskStartHoldLogged = false;
            taskStartHoldState = EngineState.Idle;
        }

        if (newState is EngineState.SettlingTask or EngineState.SettlingFinalHandoff)
        {
            ResetHandoffTracking();
            if (ownedCleanupHandoffTask == null)
                TickHandoffCleanup();
            yesAlreadyIPC.Pause();
        }
    }

    private CharacterConfig GetLiveActiveConfig()
    {
        activeConfig = configManager.GetActiveConfig();
        return activeConfig;
    }

    private void PersistCurrentCharacterConfig(Action<CharacterConfig> update, string reason)
    {
        var liveConfig = GetLiveActiveConfig();
        update(liveConfig);
        configManager.SaveCurrentAccount();
        log.Information($"[Engine] Persisted {reason} for {configManager.CurrentCharacterKey}");
    }

    private static bool TryParseLocalTime(string value, out TimeSpan result)
    {
        return TimeSpan.TryParse(value, out result);
    }

    private bool TickReturnBeforeNag(CharacterConfig config)
    {
        if (nagReturnStartedAt == DateTime.MinValue && !config.EnableReturnBeforeNag)
            return true;

        var now = DateTime.UtcNow;
        var player = Plugin.ObjectTable.LocalPlayer;
        if (nagReturnStartedAt == DateTime.MinValue)
        {
            nagReturnStartedAt = now;
            nagReturnContentId = Plugin.PlayerState.ContentId;
            nagReturnPosition = player?.Position ?? Vector3.Zero;
            nagReturnTerritory = clientState.TerritoryType;
        }

        if (nagReturnContentId == 0 || Plugin.PlayerState.ContentId != nagReturnContentId)
            return FailReturnBeforeNag("Character changed during return travel.");
        if (now - nagReturnStartedAt >= TimeSpan.FromMinutes(3))
            return FailReturnBeforeNag("Return travel did not finish within three minutes; no retry or mom / dad request was issued.");
        if (!lifestreamIPC.TryReadBusy(out var lifestreamBusy) ||
            !vNavmeshIPC.TryGetPathfindInProgress(out var pathfinding) ||
            !vNavmeshIPC.TryGetPathIsRunning(out var moving))
            return FailReturnBeforeNag("Could not read Lifestream or vnav travel status.");

        var playerAvailable = clientState.IsLoggedIn && player != null && IsPlayerAvailable();
        var positionChanged = player != null && player.Position != nagReturnPosition;
        var territoryChanged = clientState.TerritoryType != nagReturnTerritory;
        var busy = lifestreamBusy || pathfinding || moving || !playerAvailable;
        if (nagReturnCommandIssued && (busy || positionChanged || territoryChanged))
            nagReturnActivityObserved = true;

        if (!nagReturnCommandIssued)
        {
            if (!config.TryGetReturnBeforeNagCommand(out var command))
                return FailReturnBeforeNag("Return command must be one nonempty slash command on a single line.");
            if (busy || GetNonDutyTaskStartBlockReason() != null)
            {
                SetReturnBeforeNagStatus("Waiting for travel and character readiness before return.");
                return false;
            }

            if (TeleportGilPolicy.CommandNeedsTeleport(command, clientState.TerritoryType) &&
                lifestreamIPC.GetTeleportBlockedReason() is { } gilReason)
                return FailReturnBeforeNag(gilReason);

            // Capture immediately before dispatch so earlier movement cannot acknowledge this command.
            nagReturnPosition = player!.Position;
            nagReturnTerritory = clientState.TerritoryType;
            nagReturnCommandIssued = true;
            MarkCurrentTaskWorkStarted();
            if (!CommandHelper.TrySendCommand(command))
                return FailReturnBeforeNag("Return command could not be dispatched.");
            log.Information("[Engine][ReturnBeforeNag] Return command dispatched once; waiting for travel and settlement.");
            SetReturnBeforeNagStatus("Waiting for return travel to start.");
            return false;
        }

        nagReturnPosition = player?.Position ?? nagReturnPosition;
        nagReturnTerritory = clientState.TerritoryType;
        if (!nagReturnActivityObserved || busy || positionChanged || territoryChanged || GetNonDutyTaskStartBlockReason() != null)
        {
            nagReturnSettledSince = DateTime.MinValue;
            SetReturnBeforeNagStatus(nagReturnActivityObserved
                ? "Waiting for return travel and character movement to finish."
                : "Waiting for return travel to start.");
            return false;
        }

        if (nagReturnSettledSince == DateTime.MinValue)
            nagReturnSettledSince = now;
        if (now - nagReturnSettledSince < TimeSpan.FromSeconds(2))
        {
            SetReturnBeforeNagStatus("Return travel idle; waiting for two seconds without movement.");
            return false;
        }

        log.Information("[Engine][ReturnBeforeNag] Lifestream, vnav and character settled for two seconds; allowing the new handoff.");
        ResetReturnBeforeNag();
        return true;
    }

    private void SetReturnBeforeNagStatus(string status)
    {
        StatusText = status;
        if (state == EngineState.RunningNagYourMom)
            NagYourMomStatusText = status;
        else
            NagYourDadStatusText = status;
    }

    private bool FailReturnBeforeNag(string reason)
    {
        SetReturnBeforeNagStatus(reason);
        log.Warning($"[Engine][ReturnBeforeNag] {reason}");
        runHadFailure = true;
        CleanupFaultingWork(state, "return travel failed");
        AdvanceToNextTask(state);
        return false;
    }

    private void ResetReturnBeforeNag(bool cancelTravel = false)
    {
        if (cancelTravel && nagReturnCommandIssued)
        {
            CommandHelper.SendCommand("/lifestream cancel");
            vNavmeshIPC.Stop();
        }
        nagReturnStartedAt = DateTime.MinValue;
        nagReturnSettledSince = DateTime.MinValue;
        nagReturnCommandIssued = false;
        nagReturnActivityObserved = false;
        nagReturnContentId = 0;
        nagReturnPosition = Vector3.Zero;
        nagReturnTerritory = 0;
    }

    private void RollNagYourMomLocalDay(CharacterConfig config)
    {
        var localToday = DateTime.Now.Date;
        var ccCurrent = config.NagYourMomLastLocalDate.Date == localToday;
        var frontlineCurrent = config.NagYourMomFrontlineLastLocalDate.Date == localToday;
        var rivalWingsCurrent = config.NagYourMomRivalWingsLastLocalDate.Date == localToday;
        if (ccCurrent && frontlineCurrent && rivalWingsCurrent)
            return;

        PersistCurrentCharacterConfig(current =>
        {
            if (!ccCurrent)
            {
                current.NagYourMomAttemptsToday = 0;
                current.NagYourMomLastLocalDate = localToday;
            }

            if (!frontlineCurrent)
            {
                current.NagYourMomFrontlineAttemptsToday = 0;
                current.NagYourMomFrontlineLastLocalDate = localToday;
            }

            if (!rivalWingsCurrent)
            {
                current.NagYourMomRivalWingsAttemptsToday = 0;
                current.NagYourMomRivalWingsLastLocalDate = localToday;
            }
        }, "nag your mom local-day rollover");
    }

    private bool ShouldCountNagYourMom(CharacterConfig config)
    {
        if (!config.EnableNagYourMom || string.IsNullOrWhiteSpace(config.NagYourMomJob))
            return false;

        RollNagYourMomLocalDay(config);
        return NagYourMomRouteOrder.Any(route => IsNagYourMomRouteDue(config, route));
    }

    private bool ShouldRunNagYourMomNow(CharacterConfig config)
    {
        if (!ShouldCountNagYourMom(config))
            return false;
        if (!TryParseLocalTime(config.NagYourMomWindowStartLocal, out var start) ||
            !TryParseLocalTime(config.NagYourMomWindowEndLocal, out var end))
        {
            return false;
        }

        return MomSchedule.TryGetQueueDeadlineUtc(config.NagYourMomWindowStartLocal, config.NagYourMomWindowEndLocal, DateTime.Now, out _);
    }

    private bool TryGetNextNagYourMomRoute(CharacterConfig config, out NagYourMomRoutePlan plan, out string reason)
    {
        plan = new NagYourMomRoutePlan(MomRunRoutes.CasualCc, "Casual CC", 0, false);
        reason = "nag your mom disabled";

        if (!config.EnableNagYourMom)
            return false;

        if (string.IsNullOrWhiteSpace(config.NagYourMomJob))
        {
            reason = "Set a mom job";
            return false;
        }

        if (!TryParseLocalTime(config.NagYourMomWindowStartLocal, out var start) || !TryParseLocalTime(config.NagYourMomWindowEndLocal, out var end))
        {
            reason = "Invalid mom local-time window";
            return false;
        }

        if (!MomSchedule.TryGetQueueDeadlineUtc(config.NagYourMomWindowStartLocal, config.NagYourMomWindowEndLocal, DateTime.Now, out _))
        {
            reason = $"Outside mom window ({config.NagYourMomWindowStartLocal}-{config.NagYourMomWindowEndLocal})";
            return false;
        }

        for (var index = nagYourMomRouteCursor; index < NagYourMomRouteOrder.Length; index++)
        {
            var route = NagYourMomRouteOrder[index];
            if (!IsNagYourMomRouteDue(config, route))
                continue;

            nagYourMomRouteCursor = index;
            plan = new NagYourMomRoutePlan(
                route,
                FormatNagYourMomRouteLabel(route),
                GetRemainingNagYourMomRuns(config, route),
                route == MomRunRoutes.CasualCc && config.NagYourMomStopAtSeriesRank25);
            reason = "Ready";
            return true;
        }

        reason = "mom route daily caps hit or routes disabled";
        return false;
    }

    private static bool IsNagYourMomRouteDue(CharacterConfig config, string route)
        => IsNagYourMomRouteEnabled(config, route)
           && GetNagYourMomRouteCap(config, route) > 0
           && GetNagYourMomRouteAttempts(config, route) < GetNagYourMomRouteCap(config, route);

    private static bool IsNagYourMomRouteEnabled(CharacterConfig config, string route)
        => route switch
        {
            MomRunRoutes.Frontline => config.EnableNagYourMomFrontline,
            MomRunRoutes.RivalWings => config.EnableNagYourMomRivalWings,
            _ => config.EnableNagYourMomCasualCc,
        };

    private static int GetNagYourMomRouteCap(CharacterConfig config, string route)
        => route switch
        {
            MomRunRoutes.Frontline => config.NagYourMomFrontlineRunsPerDay,
            MomRunRoutes.RivalWings => config.NagYourMomRivalWingsRunsPerDay,
            _ => config.NagYourMomRunsPerDay,
        };

    private static int GetNagYourMomRouteAttempts(CharacterConfig config, string route)
        => route switch
        {
            MomRunRoutes.Frontline => config.NagYourMomFrontlineAttemptsToday,
            MomRunRoutes.RivalWings => config.NagYourMomRivalWingsAttemptsToday,
            _ => config.NagYourMomAttemptsToday,
        };

    private static int GetRemainingNagYourMomRuns(CharacterConfig config, string route)
        => Math.Max(0, GetNagYourMomRouteCap(config, route) - GetNagYourMomRouteAttempts(config, route));

    private static string FormatNagYourMomRouteLabel(string route)
        => route switch
        {
            MomRunRoutes.Frontline => "Frontline",
            MomRunRoutes.RivalWings => "Rival Wings",
            _ => "Casual CC",
        };

    private void TrackAcceptedNagYourMomRequest(MomRunResult result, NagYourMomRoutePlan plan)
    {
        nagYourMomActiveRequestId = result.RequestId ?? string.Empty;
        nagYourMomActiveRoute = string.IsNullOrWhiteSpace(result.Route) ? plan.Route : result.Route;
        nagYourMomRequestedRuns = result.RequestedRunCount > 0 ? result.RequestedRunCount : plan.RemainingRuns;
        nagYourMomLastCompletedRuns = 0;
        nagYourMomLostStatusSince = DateTime.MinValue;
        nagYourMomLostStatusLastLoggedAt = DateTime.MinValue;
    }

    private void ClearNagYourMomTracking()
    {
        nagYourMomWindowExpired = false;
        nagYourMomQueueDeadlineUtc = null;
        nagYourMomWaitingForSeriesRank = false;
        nagYourMomRequestIssued = false;
        nagYourMomActiveRequestId = string.Empty;
        nagYourMomActiveRoute = MomRunRoutes.CasualCc;
        nagYourMomRequestedRuns = 0;
        nagYourMomLastCompletedRuns = 0;
        nagYourMomLostStatusSince = DateTime.MinValue;
        nagYourMomLostStatusLastLoggedAt = DateTime.MinValue;
    }

    private int CreditNagYourMomObservedResult(MomRunResult result)
    {
        var route = string.IsNullOrWhiteSpace(result.Route) ? nagYourMomActiveRoute : result.Route;
        var runsToCredit = MomSchedule.ObserveCompletedRuns(result, ref nagYourMomLastCompletedRuns);

        return CreditNagYourMomRunCount(route, runsToCredit, result.Summary);
    }

    private int CreditNagYourMomRunCount(string route, int runCount, string statusText)
    {
        var creditableRuns = Math.Max(0, runCount);
        if (creditableRuns == 0)
        {
            NagYourMomStatusText = statusText;
            return 0;
        }

        var liveConfig = GetLiveActiveConfig();
        var runsToCredit = Math.Min(creditableRuns, GetRemainingNagYourMomRuns(liveConfig, route));
        if (runsToCredit <= 0)
        {
            NagYourMomStatusText = statusText;
            return 0;
        }

        PersistCurrentCharacterConfig(current =>
        {
            CreditNagYourMomRoute(current, route, runsToCredit);
        }, $"nag your mom {FormatNagYourMomRouteLabel(route)} run credit ({runsToCredit})");

        NagYourMomStatusText = statusText;
        return runsToCredit;
    }

    private static void CreditNagYourMomRoute(CharacterConfig config, string route, int runsToCredit)
    {
        var localDate = DateTime.Now.Date;
        switch (route)
        {
            case MomRunRoutes.Frontline:
                config.NagYourMomFrontlineAttemptsToday = Math.Min(
                    config.NagYourMomFrontlineRunsPerDay,
                    config.NagYourMomFrontlineAttemptsToday + runsToCredit);
                config.NagYourMomFrontlineLastLocalDate = localDate;
                break;

            case MomRunRoutes.RivalWings:
                config.NagYourMomRivalWingsAttemptsToday = Math.Min(
                    config.NagYourMomRivalWingsRunsPerDay,
                    config.NagYourMomRivalWingsAttemptsToday + runsToCredit);
                config.NagYourMomRivalWingsLastLocalDate = localDate;
                break;

            default:
                config.NagYourMomAttemptsToday = Math.Min(
                    config.NagYourMomRunsPerDay,
                    config.NagYourMomAttemptsToday + runsToCredit);
                config.NagYourMomLastLocalDate = localDate;
                break;
        }
    }

    private bool ApplyMomDisableRouteRecommendation(MomRunResult result)
    {
        if (!result.DisableRouteRecommended)
            return false;

        return DisableNagYourMomRoute(result.Route, string.IsNullOrWhiteSpace(result.DisableRouteReason) ? result.Summary : result.DisableRouteReason);
    }

    private bool DisableNagYourMomRoute(string route, string reason)
    {
        if (route != MomRunRoutes.RivalWings)
            return false;

        NagYourMomStatusText = string.IsNullOrWhiteSpace(reason)
            ? "Rival Wings skipped because mom recommends disabling this route; the checkbox was preserved."
            : $"Rival Wings skipped: {reason} The checkbox was preserved.";
        log.Warning($"[Engine] {NagYourMomStatusText}");
        return true;
    }

    private bool ShouldWaitForLostNagYourMomStatus(string reason)
    {
        var now = DateTime.UtcNow;
        if (nagYourMomWindowExpired || now >= nagYourMomQueueDeadlineUtc)
        {
            NagYourMomStatusText = $"{reason} Window closed; retaining mom ownership until withdrawal or match exit is confirmed.";
            return true;
        }
        var dutyOrQueueActive = IsNagYourMomDutyOrQueueActive();

        if (dutyOrQueueActive)
        {
            nagYourMomLostStatusSince = DateTime.MinValue;
            NagYourMomStatusText = $"{reason} Waiting for active duty/queue to clear.";
            LogNagYourMomLostStatusWait(reason, dutyOrQueueActive, now);
            return true;
        }

        if (nagYourMomLostStatusSince == DateTime.MinValue)
        {
            nagYourMomLostStatusSince = now;
            LogNagYourMomLostStatusWait(reason, dutyOrQueueActive, now);
        }

        if (now - nagYourMomLostStatusSince < NagYourMomLostStatusGrace)
        {
            NagYourMomStatusText = $"{reason} Waiting for mom status recovery.";
            return true;
        }

        return false;
    }

    private void LogNagYourMomLostStatusWait(string reason, bool dutyOrQueueActive, DateTime now)
    {
        if (nagYourMomLostStatusLastLoggedAt != DateTime.MinValue &&
            now - nagYourMomLostStatusLastLoggedAt < NagYourMomLostStatusLogThrottle)
        {
            return;
        }

        log.Warning($"[Engine] nag your mom status unavailable during active request; waiting. reason={reason}, dutyOrQueueActive={dutyOrQueueActive}, requestId={nagYourMomActiveRequestId}, completedRuns={nagYourMomLastCompletedRuns}, requestedRuns={nagYourMomRequestedRuns}");
        nagYourMomLostStatusLastLoggedAt = now;
    }

    private static bool IsNagYourMomDutyOrQueueActive()
    {
        if (Plugin.Condition[ConditionFlag.BoundByDuty] || Plugin.Condition[ConditionFlag.BoundByDuty56])
            return true;
        if (Plugin.Condition[ConditionFlag.InDutyQueue])
            return true;
        if (Plugin.Condition[ConditionFlag.WaitingForDuty])
            return true;
        if (Plugin.Condition[ConditionFlag.WaitingForDutyFinder])
            return true;
        if (Plugin.Condition[ConditionFlag.BetweenAreas] || Plugin.Condition[ConditionFlag.BetweenAreas51])
            return true;
        if (IsAddonVisible("ContentsFinderConfirm") || IsAddonVisible("ContentsFinder"))
            return true;

        return false;
    }

    private bool ShouldCountNagYourDad(CharacterConfig config)
    {
        if (!config.EnableNagYourDad)
            return false;

        return HasNagYourDadConfiguredWork(config);
    }

    private bool ShouldRunNagYourDadNow(CharacterConfig config, out string reason)
    {
        reason = "nag your dad disabled";

        if (!config.EnableNagYourDad)
            return false;

        if (!HasNagYourDadConfiguredWork(config))
        {
            reason = "Select a DAD preset or schedule";
            return false;
        }

        reason = "Ready";
        return true;
    }

    private static bool HasNagYourDadConfiguredWork(CharacterConfig config)
        => config.NagYourDadSelectionKind is DadSelectionKind.Preset or DadSelectionKind.Schedule &&
           !string.IsNullOrWhiteSpace(config.NagYourDadSelectionId);

    /// <summary>
    /// Handle territory changes to close menus that might be stuck after teleporting.
    /// This prevents pathing issues when services try to navigate after area changes.
    /// </summary>
    private void OnTerritoryChanged(ushort territoryType)
        => OnTerritoryChanged((uint)territoryType);

    private void OnTerritoryChanged(uint territoryType)
    {
        if (!IsRunning || retainerUiOwned)
            return;
        try
        {
            log.Information($"[Engine] Territory changed to {territoryType} - clearing known task UI");
            TryCloseOwnedUiBestEffort(UiCloseFallbackMode.OnlyWhenKnownAddonVisible);
        }
        catch (Exception ex)
        {
            log.Error($"[Engine] Error handling territory change: {ex.Message}");
        }
    }
}
