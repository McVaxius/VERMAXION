using System;
using AethertekUI;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using Dalamud.Game;
using Dalamud.Interface.Windowing;
using Dalamud.Bindings.ImGui;
using Lumina.Excel.Sheets;
using VERMAXION.Models;
using VERMAXION.Services;
using VERMAXION.CustomDeliveries;
using VERMAXION.Beastmaster;

namespace VERMAXION.Windows;

public class ConfigWindow : Window, IDisposable
{
    private readonly AethertekUI.Dalamud.MaterialSupportLog supportLog = new();
    private readonly AethertekUI.Dalamud.MaterialWindowMotion motion = new();
    private bool materialBackdropStylePushed;
    private readonly AethertekUI.Dalamud.MaterialWindowLock movementLock = new();
    private const string StylistRepositoryUrl = "https://raw.githubusercontent.com/NightmareXIV/MyDalamudPlugins/main/pluginmaster.json";
    private readonly Plugin plugin;
    private string editAccountAlias = "";
    private AutomationFeatureDefinition? characterFilter;
    private readonly List<DadDutyOption> dadDutyOptions = new();
    private string dadDungeonSearch = "";
    private bool dadDutyOptionsLoaded;
    private string[] dadLanPartyPresetOptions = DadRunRequestOptions.LanPartyPresetStubs;
    private DateTime dadLanPartyPresetRefreshUtc = DateTime.MinValue;
    private SetupWizardKind? activeWizard;
    private CharacterConfig? wizardDraft;
    private bool wizardPopupRequested;
    private bool pendingFishingCatalogRow;
    private bool focusFishingCatalogSearch;
    private string fishingCatalogSearch = string.Empty;
    private uint fishingCatalogRemoveItemId;
    private ConfigTab? requestedTab;
    private ConfigurationSection selectedConfigurationSection = ConfigurationSection.EveryAr;
    private bool scrollConfigurationToTop;
    private string taskSearch = string.Empty;
    private string characterSearch = string.Empty;
    private string selectedAutomationId = AutomationCatalog.MiscCommands;
    private bool confirmationPopupRequested;
    private string confirmationTitle = string.Empty;
    private string confirmationMessage = string.Empty;
    private System.Action? confirmedAction;
    private Func<bool>? confirmationContextValid;
    private Func<string>? confirmationWarning;
    private Func<bool>? wizardContextValid;
    private bool wizardFcBuffCadenceResetRequested;
    private string oceanFishingProviderSyncStatus = string.Empty;
    private bool? oceanFishingProviderSyncSucceeded;
    private ChokeAboTargetCycleCallResult? chokeAboTargetStatus;
    private ulong chokeAboTargetStatusContentId;
    private DateTime chokeAboTargetStatusNextRefreshUtc = DateTime.MinValue;
    private readonly List<ChocoboRaceAbility> chocoboAbilityOptions = new();
    private readonly List<Stain> chocoboColourOptions = new();
    private bool chocoboGoalOptionsLoaded;
    private string chocoboColourSearch = string.Empty;
    private string chocoboAbilitySearch = string.Empty;

    private enum ConfigTab
    {
        Settings,
        TaskOrder,
    }

    public void OpenWizard(SetupWizardKind kind)
    {
        var account = plugin.ConfigManager.GetSelectedAccount();
        wizardDraft = (account?.DefaultConfig ?? CharacterConfig.CreateNew()).Clone();
        activeWizard = kind;
        wizardContextValid = CaptureConfigurationContext();
        wizardFcBuffCadenceResetRequested = false;
        wizardPopupRequested = true;
    }

    public void OpenTaskOrder()
    {
        IsOpen = true;
        requestedTab = ConfigTab.TaskOrder;
    }

    public void OpenAutomationSettings(string automationId)
    {
        if (!AutomationCatalog.ById.ContainsKey(automationId))
            return;
        var settingsId = GetSettingsAutomationId(automationId);
        OpenAutomationSettings(GetSettingsSection(settingsId), settingsId);
    }

    public void OpenAutomationSettings(ConfigurationSection section)
        => OpenAutomationSettings(section, null);

    public void OpenAutomationSettings(ConfigurationSection section, string? automationId)
    {
        // Navigation retains the operator's account and character/default editing scope.
        IsOpen = true;
        requestedTab = ConfigTab.Settings;
        selectedAutomationId = automationId != null && AutomationCatalog.ById.ContainsKey(automationId)
            ? GetSettingsAutomationId(automationId)
            : AutomationCatalog.Features.First(feature => IsTaskNavigationEntry(feature) && GetSettingsSection(feature.Id) == section).Id;
        selectedConfigurationSection = GetSettingsSection(selectedAutomationId);
        taskSearch = string.Empty;
        scrollConfigurationToTop = true;
    }

    private static string GetSettingsAutomationId(string id) => id switch
    {
        AutomationCatalog.NagYourMomCasualCc or AutomationCatalog.NagYourMomFrontline or AutomationCatalog.NagYourMomRivalWings => AutomationCatalog.NagYourMom,
        _ => id,
    };

    private static bool IsTaskNavigationEntry(AutomationFeatureDefinition feature)
        => feature.Owner != AutomationOwner.ChildOption || feature.Id == AutomationCatalog.ReturnBeforeNag;

    private static ConfigurationSection GetSettingsSection(string id) => id switch
    {
        AutomationCatalog.VerminionQueue or AutomationCatalog.JumboCactpot or AutomationCatalog.FashionReport or
        AutomationCatalog.CustomDeliveries or AutomationCatalog.ChocoboStables or AutomationCatalog.RegisterRegistrables => ConfigurationSection.Weekly,
        AutomationCatalog.MiniCactpot or AutomationCatalog.ChocoboRacing or AutomationCatalog.AlliedSociety or
        AutomationCatalog.LootGoblinMapGather => ConfigurationSection.Daily,
        AutomationCatalog.RefillListings or AutomationCatalog.Beastmaster or AutomationCatalog.BeastmasterWeekly or
        AutomationCatalog.ReturnBeforeNag or AutomationCatalog.NagYourMom or
        AutomationCatalog.NagYourDad => ConfigurationSection.VariableTime,
        AutomationCatalog.EvercoldAdventurerActivity or AutomationCatalog.IslandSanctuary => ConfigurationSection.Wip,
        _ => ConfigurationSection.EveryAr,
    };

    private sealed class DadDutyOption
    {
        public uint Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public string ContentType { get; init; } = string.Empty;
        public string DisplayName => $"{Name} ({Id})";
        public string SearchText => $"{Name} {Id} {ContentType}";
    }

    public ConfigWindow(Plugin plugin)
        : base("Vermaxion Configuration##Config", ImGuiWindowFlags.None)
    {
        this.plugin = plugin;
        Plugin.Log.Information("[ChocoboUX] Build marker chocobo-ux-20260930-02; separate offspring quantities and explicit permit counterpart objective.");
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(520, 620),
            MaximumSize = new Vector2(1200, 900),
        };
    }

    public void Dispose() { }

    public override void OnClose()
    {
        characterFilter = null;
        ClearConfirmation();
        CloseWizard();
    }

    public override void PreDraw()
    {
        UIConstants.PushStyle(plugin.Configuration.CompactUi);
        if (VermaxionPresentation.HasMaterial || plugin.BackgroundBlurEnabled)
        {
            ImGui.PushStyleColor(ImGuiCol.WindowBg, Vector4.Zero);
            materialBackdropStylePushed = true;
        }
        motion.Prepare(this, reducedMotion: !plugin.Configuration.UiStylingEnabled, roundedCorners: plugin.Configuration.UiStylingEnabled);
        movementLock.Apply(this, plugin.Configuration.UiWindowsLocked);
    }

    public override void PostDraw()
    {
        movementLock.Restore(this);
        motion.Restore(this);
        ReleaseMaterialBackdropStyle();
        UIConstants.PopStyle();
    }

    private void BeginMaterialContent()
    {
        ReleaseMaterialBackdropStyle();
        plugin.DrawWindowBackdrop(this);
    }

    private void ReleaseMaterialBackdropStyle()
    {
        if (!materialBackdropStylePushed) return;
        ImGui.PopStyleColor();
        materialBackdropStylePushed = false;
    }

    public override void Draw()
    {
        motion.DrawChrome();
        BeginMaterialContent();
        using var structuralBackgrounds = AethertekUI.MaterialSkin.StructuralBackgroundStyle();
        UiGui.TitleWithButtons("Vermaxion Configuration", UiText.T("Vermaxion Configuration"), this);
        UIConstants.ApplicationHeading("Settings");
        var appearanceRoot = ImGui.GetID("");
        bool tabsOpen;
        using (MaterialText.PushLineHeight(new[] { "Characters", "Global", "Task Order", "Marketboard", "Window appearance", "About" }.Select(UiText.T).ToArray()))
            tabsOpen = ImGui.BeginTabBar("ConfigTabs", ImGuiTabBarFlags.FittingPolicyScroll);
        if (tabsOpen)
        {
            var settingsFlags = requestedTab == ConfigTab.Settings
                ? ImGuiTabItemFlags.SetSelected
                : ImGuiTabItemFlags.None;
            if (UiGui.BeginTabItem("Characters", settingsFlags))
            {
                if (requestedTab == ConfigTab.Settings)
                    requestedTab = null;
                DrawCharacterConfiguration();
                ImGui.EndTabItem();
            }
            if (UiGui.BeginTabItem("Global"))
            {
                DrawAccountSelector(plugin.ConfigManager);
                DrawGlobalSettingsTab();
                ImGui.EndTabItem();
            }
            var taskOrderFlags = requestedTab == ConfigTab.TaskOrder
                ? ImGuiTabItemFlags.SetSelected
                : ImGuiTabItemFlags.None;
            if (UiGui.BeginTabItem("Task Order", taskOrderFlags))
            {
                if (requestedTab == ConfigTab.TaskOrder)
                    requestedTab = null;
                if (ImGui.BeginChild("TaskOrderBody", new Vector2(0, 0), false, ImGuiWindowFlags.HorizontalScrollbar))
                    DrawTaskOrderTab();
                ImGui.EndChild();
                ImGui.EndTabItem();
            }
            if (UiGui.BeginTabItem("Marketboard"))
            {
                DrawAccountSelector(plugin.ConfigManager);
                DrawMarketboardSettings();
                ImGui.EndTabItem();
            }
            if (UiGui.BeginTabItem("Window appearance", ImGuiTabItemFlags.NoPushId))
            {
                ImGuiP.PushOverrideID(appearanceRoot);
                try
                {
                    UIConstants.Heading("Window appearance", plugin.Configuration.CompactUi);
                    plugin.DrawAppearanceSelector();
                    plugin.DrawWindowSettings();
                }
                finally { ImGui.PopID(); ImGui.EndTabItem(); }
            }
            if (UiGui.BeginTabItem("About"))
            {
                if (ImGui.BeginChild("AboutBody", new Vector2(0, 0), false, ImGuiWindowFlags.HorizontalScrollbar))
                    DrawAboutTab();
                ImGui.EndChild();
                ImGui.EndTabItem();
            }
            ImGui.EndTabBar();
        }

        DrawWizardPopup();
        DrawConfirmationPopup();
    }

    private void DrawTaskOrderTab()
    {
        var config = plugin.Configuration;
        if (PostProcessTaskOrder.Normalize(config))
            config.Save();

        if (!plugin.Engine.RegistryReady)
        {
            UiGui.TextColored(UIConstants.Amber, "CONFIGURED BUT NOT DISPATCHABLE");
            UiGui.TextWrapped(plugin.Engine.RegistryDiagnostic);
            ImGui.Separator();
        }

        UiGui.Text("Global post-process order");
        UiGui.TextWrapped("Before AR runs while AutoRetainer is suppressed after login. After AR runs in the normal post-process slot. Up and Down stay within a lane; moving between lanes is always explicit.");
        ImGui.Spacing();

        if (UIConstants.Button("Reset to default"))
        {
            RequestConfirmation(
                "Reset task order?",
                "Reset both global task-order lanes and every Before AR / After AR placement to the shipped defaults?",
                () =>
                {
                    PostProcessTaskOrder.ResetToDefault(config);
                    config.Save();
                });
        }

        ImGui.Separator();

        DrawTaskOrderLane(config, PostProcessTaskPhase.BeforeAR, "Before AR");
        ImGui.Spacing();
        DrawTaskOrderLane(config, PostProcessTaskPhase.AfterAR, "After AR");

        ImGui.Separator();
        DrawCatalogCategory(AutomationOwner.RunHook, "Run-start hook");
        DrawCatalogCategory(AutomationOwner.PreemptiveCoordinator, "Preemptive coordinator");
        UiGui.Text("Manual utility");
        UiGui.BulletText("Retainer Bell — manual utility; not part of ordered automation");
        DrawCatalogCategory(AutomationOwner.ConfigOnlyWip, "Configuration-only WIP");

        if (UIConstants.CollapsingHeading("Current prerequisite blockers"))
        {
            var blockers = AutomationCatalog.EngineTasks
                .Select(feature => (feature, eligibility: plugin.Engine.GetTaskEligibility(feature.Id)))
                .Where(item => item.eligibility.Status is TaskEligibilityStatus.Blocked or TaskEligibilityStatus.Unsupported)
                .ToList();
            if (blockers.Count == 0)
                UiGui.TextDisabled("No current prerequisite blockers.");
            foreach (var item in blockers)
                UiGui.BulletText($"{UiText.T(item.feature.Label)}: {UiText.T(item.eligibility.Reason)}");
        }
    }

    private void DrawTaskOrderLane(Configuration config, PostProcessTaskPhase phase, string label)
    {
        var lane = PostProcessTaskOrder.GetLane(
            config.PostProcessTaskOrder,
            config.PostProcessTaskPlacement,
            phase);
        UiGui.Text(UiText.F("{0} lane ({1})", UiText.T(label), lane.Count));
        var tableFlags = ImGuiTableFlags.Borders |
                         ImGuiTableFlags.RowBg |
                         ImGuiTableFlags.Resizable |
                         ImGuiTableFlags.ScrollY |
                         ImGuiTableFlags.SizingStretchProp;
        float laneActionWidth;
        using (MaterialControls.Push(MaterialControlContext.Toolbar))
            laneActionWidth = Math.Max(
                MaterialText.Measure(UiText.F("Move to {0}", UiText.T("Before"))).X,
                MaterialText.Measure(UiText.F("Move to {0}", UiText.T("After"))).X) + ImGui.GetStyle().FramePadding.X * 2;
        var laneColumnWidth = Math.Max(104f * UIConstants.Scale,
            laneActionWidth + ImGui.GetStyle().CellPadding.X * 2);
        using var tightRows = config.CompactUi ? MaterialTable.PushTightRows() : default;
        if (!ImGui.BeginTable($"TaskOrder_{phase}", 4, tableFlags, new Vector2(0, 230f)))
            return;

        ImGui.TableSetupScrollFreeze(0, 1);
        ImGui.TableSetupColumn("Move", ImGuiTableColumnFlags.WidthFixed, 72f);
        ImGui.TableSetupColumn("Task", ImGuiTableColumnFlags.WidthStretch, 1.2f);
        ImGui.TableSetupColumn("Cadence / owner / blocker", ImGuiTableColumnFlags.WidthStretch, 2f);
        ImGui.TableSetupColumn("Lane", ImGuiTableColumnFlags.WidthFixed, laneColumnWidth);
        UiGui.TableHeadersRow();

        for (var laneIndex = 0; laneIndex < lane.Count; laneIndex++)
        {
            var taskId = lane[laneIndex];
            var definition = AutomationCatalog.Get(taskId);
            var eligibility = plugin.Engine.GetTaskEligibility(taskId);
            ImGui.PushID($"Lane_{phase}_{taskId}");
            ImGui.TableNextRow();

            ImGui.TableSetColumnIndex(0);
            ImGui.BeginDisabled(laneIndex == 0);
            if (UIConstants.Button("Up"))
            {
                config.PostProcessTaskOrder = PostProcessTaskOrder.MoveWithinLane(
                    config.PostProcessTaskOrder,
                    config.PostProcessTaskPlacement,
                    taskId,
                    -1);
                config.Save();
            }
            ImGui.EndDisabled();
            ImGui.SameLine();
            ImGui.BeginDisabled(laneIndex == lane.Count - 1);
            if (UIConstants.Button("Dn"))
            {
                config.PostProcessTaskOrder = PostProcessTaskOrder.MoveWithinLane(
                    config.PostProcessTaskOrder,
                    config.PostProcessTaskPlacement,
                    taskId,
                    1);
                config.Save();
            }
            ImGui.EndDisabled();

            ImGui.TableSetColumnIndex(1);
            UiGui.TextWrapped($"{laneIndex + 1}. {UiText.T(definition.Label)}");

            ImGui.TableSetColumnIndex(2);
            UiGui.TextWrapped($"{UiText.T(definition.CadenceLabel)} · {UiText.T(definition.OwnershipLabel)}");
            if (eligibility.Status is TaskEligibilityStatus.Blocked or TaskEligibilityStatus.Unsupported)
                UiGui.TextWrapped(UiText.F("Blocked: {0}", UiText.T(eligibility.Reason)));
            else
                UiGui.TextDisabled($"{UiText.T(eligibility.Status.ToString())}: {UiText.T(eligibility.Reason)}");

            ImGui.TableSetColumnIndex(3);
            var destination = phase == PostProcessTaskPhase.BeforeAR
                ? PostProcessTaskPhase.AfterAR
                : PostProcessTaskPhase.BeforeAR;
            var destinationLabel = destination == PostProcessTaskPhase.BeforeAR ? "Before" : "After";
            var rawMoveLabel = $"Move to {destinationLabel}";
            var legacyCaption = UiText.F("Move to {0}", destinationLabel);
            var legacySize = new Vector2(MaterialText.Measure(legacyCaption).X + ImGui.GetStyle().FramePadding.X * 2, 0);
            // Keep the old fixed-column width when choosing the existing native button ID.
            if (UIConstants.ButtonWithCaption(rawMoveLabel, UiText.F("Move to {0}", UiText.T(destinationLabel)),
                new Vector2(laneActionWidth, legacySize.Y), false, Math.Min(legacySize.X, 104f)))
            {
                config.PostProcessTaskPlacement = PostProcessTaskOrder.ChangePhase(
                    config.PostProcessTaskPlacement,
                    taskId,
                    destination);
                config.Save();
            }

            ImGui.PopID();
        }

        if (lane.Count == 0)
        {
            ImGui.TableNextRow();
            ImGui.TableSetColumnIndex(1);
            UiGui.TextDisabled("No tasks are assigned to this lane.");
        }

        ImGui.EndTable();
    }

    private static void DrawCatalogCategory(AutomationOwner owner, string heading)
    {
        UiGui.Text(heading);
        foreach (var feature in AutomationCatalog.Features.Where(feature => feature.Owner == owner))
            UiGui.BulletText($"{UiText.T(feature.Label)} — {UiText.T(feature.CadenceLabel)}; {UiText.T(feature.OwnershipLabel)}");
    }

    private void DrawGlobalSettingsTab()
    {
        using var settingRows = UIConstants.PushSettingsRows();
        var config = plugin.Configuration;

        UiGui.TextWrapped("Shared settings for all accounts and characters. Per-character task settings are in Characters.");
        ImGui.Separator();
        if (ImGui.BeginChild("GlobalSettingsBody", new Vector2(0, 0), false, ImGuiWindowFlags.HorizontalScrollbar))
        {
            if (UIConstants.CollapsingHeading("Display & DTR", ImGuiTreeNodeFlags.DefaultOpen))
            {
            var compactUi = config.CompactUi;
            if (UIConstants.Checkbox("Compact UI", ref compactUi))
            {
                config.CompactUi = compactUi;
                config.Save();
            }
            UiGui.TextWrapped("Use tighter spacing and heading gaps across all windows. All controls remain available.");
            ImGui.Spacing();
            var autoWidthMainTaskColumns = config.AutoWidthMainTaskColumns;
            if (UIConstants.Checkbox(
                    UIConstants.ConfigLabels.AutoWidthMainTaskColumns,
                    ref autoWidthMainTaskColumns))
            {
                config.AutoWidthMainTaskColumns = autoWidthMainTaskColumns;
                config.Save();
            }
            DrawHelpMarker(UIConstants.Tooltips.AutoWidthMainTaskColumns);

            var krangleEnabled = config.KrangleEnabled;
            if (UIConstants.Checkbox(UIConstants.ConfigLabels.KrangleNames, ref krangleEnabled))
            {
                config.KrangleEnabled = krangleEnabled;
                if (!krangleEnabled) KrangleService.ClearCache();
                config.Save();
            }
            ImGui.SameLine();
            UiGui.TextDisabled("(?)");
            if (ImGui.IsItemHovered())
                UiGui.SetTooltip(UIConstants.Tooltips.KrangleNames);

            var dtrEnabled = config.DtrBarEnabled;
            if (UIConstants.Checkbox(UIConstants.ConfigLabels.DtrBarEntry, ref dtrEnabled))
            {
                config.DtrBarEnabled = dtrEnabled;
                config.Save();
            }
            ImGui.SameLine();
            UiGui.TextDisabled("(?)");
            if (ImGui.IsItemHovered())
                UiGui.SetTooltip("Show/hide the DTR bar entry (server info bar).");

            ImGui.SameLine();

            var dtrMode = config.DtrBarMode;
            var dtrModes = new[] { "Text Only", "Icon+Text", "Icon Only" };
            UIConstants.SetNextItemWidth(150f * UIConstants.Scale);
            if (UIConstants.Combo("DTR Mode", ref dtrMode, dtrModes, dtrModes.Length))
            {
                config.DtrBarMode = dtrMode;
                config.Save();
            }
            ImGui.SameLine();
            UiGui.TextDisabled("(?)");
            if (ImGui.IsItemHovered())
                UiGui.SetTooltip("DTR bar display mode:\nText Only: 'VMX: On/Off'\nIcon+Text: '● VMX'\nIcon Only: '●'");

            ImGui.Spacing();
            UiGui.Text("DTR Icons (max 3 characters)");
            ImGui.SameLine();
            UiGui.TextDisabled("(?)");
            if (ImGui.IsItemHovered())
                UiGui.SetTooltip("Customize the glyphs used for enabled/disabled icon modes.");
            UIConstants.SameLineIfFits("Open Lodestone Glyphs");
            if (UIConstants.Button("Open Lodestone Glyphs"))
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "https://na.finalfantasyxiv.com/lodestone/character/22423564/blog/4393835",
                    UseShellExecute = true
                });
            }
            if (ImGui.IsItemHovered())
                UiGui.SetTooltip("Opens Lodestone blog with available glyph codes");

            var enabledIcon = config.DtrIconEnabled;
            if (DrawIconInputs("Enabled", ref enabledIcon, "\uE03C"))
            {
                config.DtrIconEnabled = enabledIcon;
                config.Save();
            }

            var disabledIcon = config.DtrIconDisabled;
            if (DrawIconInputs("Disabled", ref disabledIcon, "\uE03D"))
            {
                config.DtrIconDisabled = disabledIcon;
                config.Save();
            }
            }

            if (UIConstants.CollapsingHeading("Automation & Recovery"))
            {

            var autoFillAndHandInRequests = config.AutoFillAndHandInRequests;
            if (UIConstants.Checkbox("Auto-fill and hand in requests", ref autoFillAndHandInRequests))
            {
                config.AutoFillAndHandInRequests = autoFillAndHandInRequests;
                config.Save();
            }
            DrawHelpMarker("Fill and submit item requests during Vermaxion runs.");

            var minimumTeleportGil = config.MinimumTeleportGil;
            UIConstants.SetNextItemWidth(GetCompactNumericInputWidth() * 1.5f);
            if (UIConstants.InputInt("Minimum gil for teleport tasks", ref minimumTeleportGil, 1000, 10000))
            {
                config.MinimumTeleportGil = minimumTeleportGil;
                config.Save();
            }
            DrawHelpMarker("Skip work that needs teleport travel below this balance. Local tasks and free travel remain available. Default: 10,000 gil. Set 0 to disable. Purchase reserves still apply.");

            var autoRestoreRetainerChecking = config.AutoRestoreRetainerCheckingAfterWork;
            if (UIConstants.Checkbox(
                    UIConstants.ConfigLabels.AutoRestoreRetainerCheckingAfterWork,
                    ref autoRestoreRetainerChecking))
            {
                config.AutoRestoreRetainerCheckingAfterWork = autoRestoreRetainerChecking;
                config.Save();
            }
            DrawHelpMarker(UIConstants.Tooltips.AutoRestoreRetainerCheckingAfterWork);
            ImGui.Indent();
            UiGui.TextWrapped("Works even when VERMAXION skips all tasks. Turn this off before intentionally disabling AutoRetainer checking for the current or previous character.");
            ImGui.Unindent();

            var enableCharacterSelectStallRecovery = config.EnableCharacterSelectStallRecovery;
            if (UIConstants.Checkbox(
                    UIConstants.ConfigLabels.EnableCharacterSelectStallRecovery,
                    ref enableCharacterSelectStallRecovery))
            {
                config.EnableCharacterSelectStallRecovery = enableCharacterSelectStallRecovery;
                config.Save();
            }
            DrawHelpMarker(UIConstants.Tooltips.EnableCharacterSelectStallRecovery);

            var listingActionDelay = Math.Clamp(config.RefillListingsActionDelayMs, 0, 2000);
            UIConstants.SetNextItemWidth(GetCompactNumericInputWidth() * 1.5f);
            if (UIConstants.InputInt("Listing action delay (ms)", ref listingActionDelay, 50, 250))
            {
                config.RefillListingsActionDelayMs = Math.Clamp(listingActionDelay, 0, 2000);
                config.Save();
            }
            DrawHelpMarker("Delay after ordinary Refill Listings actions. Range: 0–2000 ms. Default: 250 ms. Setting 0 performs the next action without an added delay. Timeouts, navigation, close retries, and UI-settlement waits are unchanged.");

            var listingInterItemDelay = Math.Clamp(config.RefillListingsInterItemDelayMs, 0, 2000);
            UIConstants.SetNextItemWidth(GetCompactNumericInputWidth() * 1.5f);
            if (UIConstants.InputInt("Listing inter-item delay (ms)", ref listingInterItemDelay, 50, 250))
            {
                config.RefillListingsInterItemDelayMs = Math.Clamp(listingInterItemDelay, 0, 2000);
                config.Save();
            }
            DrawHelpMarker("Delay after a returned listing is verified and before the next listing is selected. Range: 0–2000 ms. Default: 250 ms. Menu clicks, verification polling, timeouts, navigation, closing, and UI-settlement waits are unchanged.");


            ImGui.Spacing();
            ImGui.Separator();
            UiGui.Text(UiText.F($"Replayable setup wizards - {GetAccountDisplayName(plugin.ConfigManager, plugin.ConfigManager.SelectedAccountId)}"));
            ImGui.BeginDisabled(plugin.ConfigManager.GetSelectedAccount() == null);
            if (UIConstants.Button("Default & Sync"))
                OpenWizard(SetupWizardKind.DefaultAndSync);
            UIConstants.SameLineIfFits("FC Buff");
            if (UIConstants.Button("FC Buff"))
                OpenWizard(SetupWizardKind.FcBuff);
            UIConstants.SameLineIfFits("Fishing##Wizard");
            if (UIConstants.Button("Fishing##Wizard"))
                OpenWizard(SetupWizardKind.Fishing);
            UIConstants.SameLineIfFits("Retainer Equipping");
            if (UIConstants.Button("Retainer Equipping"))
                OpenWizard(SetupWizardKind.RetainerEquipping);
            ImGui.EndDisabled();
            UiGui.TextWrapped("Wizards stage changes and edit only the current account's Default Config after Apply. Existing characters remain unchanged until an explicit row sync or Apply Default to ALL.");
            }

            if (UIConstants.CollapsingHeading("Fishing"))
            {

            var oceanFishingWindowWatch = config.OceanFishingWindowWatchEnabled;
            if (UIConstants.Checkbox("Watch Ocean Fishing windows", ref oceanFishingWindowWatch))
            {
                config.OceanFishingWindowWatchEnabled = oceanFishingWindowWatch;
                config.Save();
            }
            DrawHelpMarker("Actively check for Ocean Fishing windows without AR pre/post processing. Relogs and fishes using your configured fishing settings.");

            var fishingMode = config.FishingExecutionMode;
            if (UIConstants.BeginCombo("Fishing mode", FormatFishingExecutionMode(fishingMode)))
            {
                foreach (var mode in Enum.GetValues<FishingExecutionMode>())
                {
                    var selected = mode == fishingMode;
                    if (UiGui.Selectable(FormatFishingExecutionMode(mode), selected))
                    {
                        config.FishingExecutionMode = mode;
                        config.Save();
                    }

                    if (selected)
                        ImGui.SetItemDefaultFocus();
                }
                ImGui.EndCombo();
            }
            DrawHelpMarker("Controls whether Fishing only runs on the current character or may relog through AutoRetainer to another enabled character on the current account.");

            var provider = config.OceanFishingProvider;
            ImGui.BeginDisabled(plugin.IsFishingRunActive);
            if (UIConstants.BeginCombo("Ocean Fishing provider", FormatOceanFishingProvider(provider)))
            {
                foreach (var candidate in Enum.GetValues<OceanFishingProvider>())
                {
                    var selected = candidate == provider;
                    if (UiGui.Selectable(FormatOceanFishingProvider(candidate), selected))
                    {
                        config.OceanFishingProvider = candidate;
                        config.Save();
                        oceanFishingProviderSyncSucceeded =
                            plugin.AutoHookIPC.TrySynchronizeAutoOceanFish(candidate, out oceanFishingProviderSyncStatus);
                    }

                    if (selected)
                        ImGui.SetItemDefaultFocus();
                }
                ImGui.EndCombo();
            }
            ImGui.EndDisabled();
            DrawHelpMarker(
                "VerMAXION + AutoHook owns placement, bait, facing, casting, and recovery. AutoHook AutoOceanFish gives AutoHook all in-duty fishing while VERMAXION retains preparation, registration, results, cleanup, and return.");
            if (plugin.IsFishingRunActive)
                UiGui.TextDisabled("Provider is locked to the active Fishing run snapshot.");
            ImGui.BeginDisabled(plugin.IsFishingRunActive ||
                                !OceanFishingProviderPolicy.VermaxionOwnsInDutyFishing(provider));
            var positioningMode = config.OceanFishingPositioningMode;
            UiGui.TextUnformatted("Ocean Fishing positioning");
            if (UiGui.RadioButton("Fixed locations", positioningMode == OceanFishingPositioningMode.FixedLocations))
            {
                config.OceanFishingPositioningMode = OceanFishingPositioningMode.FixedLocations;
                config.Save();
            }
            ImGui.SameLine();
            if (UiGui.RadioButton("Continuous rail", positioningMode == OceanFishingPositioningMode.ContinuousRail))
            {
                config.OceanFishingPositioningMode = OceanFishingPositioningMode.ContinuousRail;
                config.Save();
            }
            ImGui.SameLine();
            if (UiGui.RadioButton("Spacing mode", positioningMode == OceanFishingPositioningMode.Spacing))
            {
                config.OceanFishingPositioningMode = OceanFishingPositioningMode.Spacing;
                config.Save();
            }
            ImGui.EndDisabled();
            DrawHelpMarker("Applies when VERMAXION owns positioning. Fixed locations randomly chooses one of 32 built-in spots; Continuous rail randomly chooses along the rail. Both allow shared spots and ignore nearby players. Spacing mode enables passenger assignment and player clearance. Locked during a Fishing run.");
            if (!string.IsNullOrWhiteSpace(oceanFishingProviderSyncStatus))
            {
                UiGui.TextColored(
                    oceanFishingProviderSyncSucceeded == true
                        ? UIConstants.Metadata
                        : UIConstants.Amber,
                    oceanFishingProviderSyncStatus);
            }

            var routePreference = OceanFishingRoutePolicy.Normalize(config.OceanFishingRoutePreference);
            if (UIConstants.BeginCombo("Ocean Fishing route preference", routePreference.ToString()))
            {
                foreach (var preference in Enum.GetValues<OceanFishingRoutePreference>()
                             .Where(candidate => candidate != OceanFishingRoutePreference.Thavnair))
                {
                    var selected = preference == routePreference;
                    if (UiGui.Selectable(preference.ToString(), selected))
                    {
                        config.OceanFishingRoutePreference = preference;
                        config.Save();
                    }

                    if (selected)
                        ImGui.SetItemDefaultFocus();
                }
                ImGui.EndCombo();
            }
            DrawHelpMarker("Preferred Ocean Fishing route family for characters that do not have an explicit override.");

            var maxFisherLevel = config.FishingMaxFisherLevel;
            UIConstants.SetNextItemWidth(GetCompactNumericInputWidth());
            if (UIConstants.InputInt("Max Fisher level", ref maxFisherLevel))
            {
                config.FishingMaxFisherLevel = Math.Clamp(maxFisherLevel, 1, 100);
                config.Save();
            }
            DrawHelpMarker("Characters with Fisher at or above this level are skipped unless their active fishing window override applies.");

            var oceanFishingOffset = config.OceanFishingPreWindowOffsetMinutes;
            UIConstants.SetNextItemWidth(GetCompactNumericInputWidth());
            if (UIConstants.InputInt("Ocean Fishing pre-window offset", ref oceanFishingOffset))
            {
                config.OceanFishingPreWindowOffsetMinutes = Math.Clamp(
                    oceanFishingOffset,
                    FishingDefaults.MinOceanFishingPreWindowOffsetMinutes,
                    FishingDefaults.MaxOceanFishingPreWindowOffsetMinutes);
                config.Save();
            }
            DrawHelpMarker("Minutes relative to Ocean Fishing registration start. VERMAXION starts from this offset through the full 15-minute registration period; the closing boundary is excluded.");

            var logoutBetweenVoyages = config.LogoutBetweenScheduledOceanFishingVoyages;
            if (UIConstants.Checkbox(
                    "Log out between scheduled Ocean Fishing voyages",
                    ref logoutBetweenVoyages))
            {
                config.LogoutBetweenScheduledOceanFishingVoyages = logoutBetweenVoyages;
                config.Save();
            }
            DrawHelpMarker(
                "After a successful automatically scheduled voyage finishes result handling and optional cleanup, override Return after Fishing, restore external state, then log out and wake at the snapshotted Ocean Fishing startup gate. Disabling this checkbox prevents future holds but does not cancel a hold already underway; use Main Window FULL STOP to cancel it. The game client and Dalamud must remain open at character select; VERMAXION cannot wake a closed client.");
            UiGui.TextWrapped(
                "Scheduled logout overrides every Return after Fishing destination. Manual and test voyages, and scheduled voyages while this setting is disabled, still use the configured return.");
            UiGui.TextDisabled(UiText.F("Offline hold: {0}", UiText.T(plugin.ScheduledOfflineHoldCoordinator.StatusText)));
            if (config.ScheduledOfflineHold is { } hold)
            {
                UiGui.TextWrapped(
                    UiText.F($"Phase: {UiText.T(hold.Phase.ToString())} · wake {hold.WakeAtUtc:u} · ") +
                    UiText.F($"registration {hold.NextRegistrationStartUtc:u}–{hold.NextRegistrationEndUtc:u}"));
            }

            if (UIConstants.Button("Reset Fishing startup gate"))
                plugin.ResetFishingStartupGate();
            DrawHelpMarker("Clears the current Ocean Fishing startup-window attempt guard so an explicit Fishing run can retry.");

            DrawFishingStockCatalogEditor();
            }
        }
        ImGui.EndChild();
    }

    private void DrawCharacterConfiguration()
    {
        var manager = plugin.ConfigManager;
        var root = ImGui.GetID("");
        var available = ImGui.GetContentRegionAvail().X;
        if (available >= 760f * UIConstants.Scale)
        {
            var width = Math.Clamp(plugin.Configuration.LeftPanelWidth * UIConstants.Scale,
                220f * UIConstants.Scale, available * .35f);
            if (ImGui.BeginChild("##CharacterProfiles", new Vector2(width, 0), true))
            {
                ImGuiP.PushOverrideID(root);
                try
                {
                    DrawAccountSelector(manager);
                    DrawCharacterList(manager);
                }
                finally { ImGui.PopID(); }
            }
            ImGui.EndChild();
            ImGui.SameLine();
            if (ImGui.BeginChild("##CharacterSettingsEditor", Vector2.Zero, false))
            {
                ImGuiP.PushOverrideID(root);
                try
                {
                    DrawConfigurationScopeBanner(manager);
                    ImGui.Separator();
                    DrawSettingsTab();
                }
                finally { ImGui.PopID(); }
            }
            ImGui.EndChild();
        }
        else
        {
            DrawAccountSelector(manager);
            UiGui.Text(UIConstants.ConfigLabels.Characters);
            DrawCharacterScopePicker(manager);
            DrawConfigurationScopeBanner(manager);
            ImGui.Separator();
            DrawSettingsTab();
        }
    }

    private void DrawSettingsTab()
    {
        var configManager = plugin.ConfigManager;
        var config = plugin.Configuration;

        {
            UIConstants.Heading("Settings", config.CompactUi);
            UIConstants.SetNextItemWidth(-1f);
            if (UIConstants.BeginCombo("##TaskPicker", AutomationCatalog.Get(selectedAutomationId).Label))
            {
                UIConstants.SetNextItemWidth(-1f);
                UiGui.InputTextWithHint("##TaskSearch", "Find settings...", ref taskSearch, 128);

                var sectionLabels = new[]
                {
                    UIConstants.ConfigLabels.EveryARPostProcess,
                    UIConstants.ConfigLabels.WeeklyTasks,
                    UIConstants.ConfigLabels.DailyTasks,
                    UIConstants.ConfigLabels.VariableTimeTasks,
                    UIConstants.ConfigLabels.WipTasks,
                };
                var matches = AutomationCatalog.Features.Where(feature => IsTaskNavigationEntry(feature) &&
                    (string.IsNullOrWhiteSpace(taskSearch) || feature.Label.Contains(taskSearch.Trim(), StringComparison.OrdinalIgnoreCase) ||
                     UiText.T(feature.Label).Contains(taskSearch.Trim(), StringComparison.OrdinalIgnoreCase) ||
                     feature.Id.Contains(taskSearch.Trim(), StringComparison.OrdinalIgnoreCase))).ToList();

                foreach (var section in Enum.GetValues<ConfigurationSection>())
                {
                    UIConstants.Heading(sectionLabels[(int)section], true);
                    foreach (var feature in matches.Where(feature => GetSettingsSection(feature.Id) == section))
                        if (UIConstants.WrappedSelectable(feature.Label + "##" + feature.Id, selectedAutomationId == feature.Id))
                            SelectTask(feature);
                }
                if (matches.Count == 0) UiGui.TextWrapped("No tasks match this search.");
                ImGui.EndCombo();
            }
        }
        void SelectTask(AutomationFeatureDefinition feature)
        {
            selectedAutomationId = feature.Id;
            selectedConfigurationSection = GetSettingsSection(feature.Id);
            scrollConfigurationToTop = true;
        }
        var panelHeight = Math.Max(ImGui.GetTextLineHeightWithSpacing() * 10, ImGui.GetContentRegionAvail().Y);
        if (ImGui.BeginChild("SelectedTaskPanel", new Vector2(0, panelHeight), true))
        {
            UIConstants.Heading(AutomationCatalog.Get(selectedAutomationId).Label, config.CompactUi);
            UiGui.TextWrapped(string.IsNullOrEmpty(configManager.SelectedCharacterKey) ? "Account default settings" : "Character-specific settings");
            ImGui.Separator();
            var taskHeight = Math.Max(ImGui.GetTextLineHeightWithSpacing() * 6, ImGui.GetContentRegionAvail().Y);
            if (ImGui.BeginChild($"TaskSettings_{selectedAutomationId}", new Vector2(0, taskHeight), false))
            {
                if (scrollConfigurationToTop)
                {
                    ImGui.SetScrollY(0f);
                    scrollConfigurationToTop = false;
                }
                if (configManager.GetSelectedAccount() == null)
                    UiGui.TextWrapped("Select an account to edit its settings.");
                else
                    DrawCharacterSettings(configManager);
            }
            ImGui.EndChild();
        }
        ImGui.EndChild();
    }

    private void DrawAboutTab()
    {
        supportLog.Draw(Plugin.PluginInterface, key => UiText.T(key),
            path => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = path, UseShellExecute = true }), ex => Plugin.Log.Error(ex, "Dalamud log export failed."), Plugin.CommandManager);
        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "0.0.0.0";
        UiGui.Text(UiText.F($"Vermaxion v{version}"));
        UiGui.TextDisabled("Automates weekly and daily tasks triggered by AutoRetainer post-processing.");
        ImGui.Spacing();
        ImGui.Separator();

        UiGui.Text("Dependencies");
        ImGui.Spacing();

        UiGui.TextDisabled("Overall:");
        UiGui.BulletText("AutoRetainer - Triggers post-processing via IPC");
        UiGui.BulletText("YesAlready - Paused during operations to prevent interference");
        UiGui.BulletText("TextAdvance - Enables automatic text progression during dialogue");
        UiGui.BulletText("mom - Private CC runner/rank reader for nag your mom");
        UiGui.BulletText("dad - Private orchestrator for nag your dad");
        ImGui.Spacing();

        UiGui.TextDisabled("Mini Cactpot:");
        UiGui.BulletText("Saucy - Handles Mini Cactpot solving (/saucy -> Other Games -> Enable Auto Mini-Cactpot)");
        UiGui.BulletText("Lifestream - /li saucer (travel to the Gold Saucer main aetheryte)");
        UiGui.BulletText("vnavmesh - Navigation to Cactpot Board");
        ImGui.Spacing();

        UiGui.TextDisabled("Jumbo Cactpot:");
        UiGui.BulletText("Lifestream - /li Cactpot (navigate to Jumbo Cactpot area)");
        UiGui.BulletText("vnavmesh - Navigation to Broker/Cashier NPCs");
        ImGui.Spacing();

        UiGui.TextDisabled("Fishing:");
        UiGui.BulletText("XA Database - Fisher levels for current-account character selection");
        UiGui.BulletText("AutoRetainer - Character relog command handoff");
        UiGui.BulletText("Lifestream - Return/restock travel commands");
        UiGui.BulletText("AutoHook - Hook and reel behavior after Vermaxion casts");
        UiGui.BulletText("ADS - Repair when Fishing repair mode is enabled");
        ImGui.Spacing();

        UiGui.TextDisabled("Chocobo Racing:");
        UiGui.BulletText("VERMAXION - Handles observable one-race queue and completion loop");
        UiGui.BulletText("Choke-abo - Owns Target Pedigree planning, feeding, and breeding handoffs when that mode is selected");
        ImGui.Spacing();

        UiGui.TextDisabled("dad / Astrope:");
        UiGui.BulletText("dad - Receives one combined task payload and owns orchestration, readiness, claims, and routing");
        UiGui.BulletText("DadLanPartyModule - Internal Dad module lane for premade duty and Daily MSQ routing");
        UiGui.BulletText("DadAuraFarmerModule - Internal Dad module lane for commendation and Astrope routing");
        ImGui.Spacing();

        UiGui.TextDisabled("Lord of Verminion:");
        UiGui.BulletText("(Self-contained) - Duty queue via ContentsFinder");
        ImGui.Spacing();

        UiGui.TextDisabled("FC Buff Refill:");
        UiGui.BulletText("(Self-contained) - Checks Seal Sweetener status, purchases if needed");
        ImGui.Spacing();

        UiGui.TextDisabled("Gear Updater:");
        UiGui.BulletText("(Self-contained) - Cycles gearsets, auto-equips, saves");
        ImGui.Spacing();

        UiGui.TextDisabled("Minion Roulette:");
        UiGui.BulletText("(Self-contained) - /minion command");
        ImGui.Spacing();

        UiGui.TextDisabled("Seasonal Gear Roulette:");
        UiGui.BulletText("(Self-contained) - Random seasonal gear equip from predefined list");
        ImGui.Spacing();

        ImGui.Separator();
        UiGui.Text("Links");
        UiGui.BulletText("GitHub: https://github.com/McVaxius/VERMAXION");
        UiGui.BulletText("Author: DhogGPT");
    }

    private void DrawAccountSelector(ConfigManager configManager)
    {
        var accounts = configManager.Accounts;
        var currentId = configManager.SelectedAccountId;
        var preview = GetAccountDisplayName(configManager, currentId);

        UiGui.Text(UIConstants.ConfigLabels.Account);
        var previewWidth = MathF.Ceiling(MaterialText.Measure(UiText.T(preview)).X +
            ImGui.GetStyle().FramePadding.X * 2 + ImGui.GetFrameHeight());
        UIConstants.SameLineIfFits(string.Empty, previewWidth);

        UIConstants.SetNextItemWidth(Math.Min(320f * UIConstants.Scale, ImGui.GetContentRegionAvail().X));
        if (UIConstants.BeginCombo("##AccountCombo", preview))
        {
            foreach (var kvp in accounts)
            {
                var isSelected = kvp.Key == currentId;
                if (UiGui.Selectable("##AccountChoice_" + kvp.Key, isSelected, GetAccountDisplayName(configManager, kvp.Key)))
                {
                    configManager.SelectedAccountId = kvp.Key;
                    configManager.SelectedCharacterKey = "";
                    scrollConfigurationToTop = true;
                }
                if (isSelected)
                    ImGui.SetItemDefaultFocus();
            }
            ImGui.EndCombo();
        }

        // Rename button
        var account = configManager.GetSelectedAccount();
        if (account != null)
        {
            UIConstants.SameLineIfFits("Rename");
            if (UIConstants.Button("Rename##EditAccount"))
            {
                editAccountAlias = account.AccountAlias;
                ImGui.OpenPopup("EditAccountPopup");
            }

            bool editAccountPopupVisible;
            using (MaterialSkin.BackdropStyle(popup: true))
                editAccountPopupVisible = ImGui.BeginPopup("EditAccountPopup");
            if (editAccountPopupVisible)
            {
                plugin.DrawWindowBackdrop(this);
                UiGui.Text(UIConstants.ConfigLabels.AccountAlias);
                UIConstants.InputText("##EditAlias", ref editAccountAlias, 64);
                if (UIConstants.Button(UIConstants.ConfigLabels.Save) && !string.IsNullOrWhiteSpace(editAccountAlias))
                {
                    configManager.UpdateAccountAlias(editAccountAlias);
                    ImGui.CloseCurrentPopup();
                }
                ImGui.EndPopup();
            }
        }
    }

    private void DrawConfigurationScopeBanner(ConfigManager configManager)
    {
        var account = configManager.GetSelectedAccount();
        var charKey = configManager.SelectedCharacterKey;
        var isDefault = string.IsNullOrEmpty(charKey);
        var accountLabel = account == null
            ? UiText.T("No account selected")
            : string.IsNullOrWhiteSpace(account.AccountAlias)
                ? UiText.T("Unnamed account")
                : plugin.Configuration.KrangleEnabled ? KrangleService.KrangleName(CleanLuminaText(account.AccountAlias)) : account.AccountAlias;
        var editingLabel = UiText.T(isDefault ? "Account default" : "Character");
        var selectedLabel = isDefault ? UiText.T("Default Config") :
            plugin.Configuration.KrangleEnabled ? KrangleService.KrangleName(CleanLuminaText(charKey)) : charKey;
        var currentLabel = string.IsNullOrWhiteSpace(configManager.CurrentCharacterKey) ? UiText.T("Not logged in") :
            plugin.Configuration.KrangleEnabled ? KrangleService.KrangleName(CleanLuminaText(configManager.CurrentCharacterKey)) : configManager.CurrentCharacterKey;
        UiGui.TextWrapped(UiText.F($"Editing: {editingLabel} · Account: {accountLabel}"));
        UiGui.TextWrapped(UiText.F("Selected: {0} · Current: {1}", selectedLabel, currentLabel));

        if (account == null)
            return;

        if (isDefault)
        {
            var differing = account.Characters.Count(pair => !SettingsMatchDefault(account.DefaultConfig, pair.Value));
            UiGui.TextDisabled(UiText.F($"{differing} of {account.Characters.Count} characters differ from the account default settings."));
        }
        else
        {
            var selected = configManager.GetSelectedConfig();
            UiGui.TextDisabled(SettingsMatchDefault(account.DefaultConfig, selected)
                ? "Matches account default"
                : "Differs from account default");
        }
    }

    private static string CleanLuminaText(string text)
    {
        if (string.IsNullOrEmpty(text) || !text.Contains('\u0001'))
            return text;
        return text.Split('\u0001')[1] ?? text;
    }

    private void DrawCharacterScopePicker(ConfigManager configManager)
    {
        UIConstants.SetNextItemWidth(-1f);
        var key = configManager.SelectedCharacterKey;
        var label = string.IsNullOrEmpty(key) ? "Account default" :
            plugin.Configuration.KrangleEnabled ? KrangleService.KrangleName(key) : key;
        if (key == configManager.CurrentCharacterKey && key.Length > 0 && configManager.SelectedAccountId == configManager.CurrentAccountId)
            label = UiText.F("{0} (Current)", label);
        if (UIConstants.BeginCombo("##CharacterScope", label))
        {
            DrawCharacterList(configManager, inPopup: true);
            ImGui.EndCombo();
        }
        if (ImGui.IsItemHovered()) UiGui.SetTooltip(label);
    }

    private void DrawCharacterList(ConfigManager configManager, bool inPopup = false)
    {
        UIConstants.Heading(UIConstants.ConfigLabels.Characters, plugin.Configuration.CompactUi);
        DrawCharacterSortSelector();
        UIConstants.SetNextItemWidth(-1f);
        UiGui.InputTextWithHint("##CharacterSearch", "Search characters...", ref characterSearch, 128);

        UIConstants.SetNextItemWidth(-1f);
        UiGui.TextDisabled("Show characters with the selected setting enabled.");
        if (UIConstants.BeginCombo("##CharacterFilter", characterFilter?.Label ?? "All characters"))
        {
            if (UiGui.Selectable("All characters", characterFilter == null))
                characterFilter = null;
            if (characterFilter == null)
                ImGui.SetItemDefaultFocus();

            foreach (var feature in AutomationCatalog.Features)
            {
                var selected = characterFilter == feature;
                if (UiGui.Selectable(feature.Label, selected))
                    characterFilter = feature;
                if (selected)
                    ImGui.SetItemDefaultFocus();
            }
            ImGui.EndCombo();
        }
        if (ImGui.IsItemHovered())
            UiGui.SetTooltip("Show characters with the selected setting enabled.");
        ImGui.Separator();

        var root = ImGui.GetID("");
        var rowsVisible = ImGui.BeginChild("##CharacterListRows", new Vector2(0, inPopup ? 320f * UIConstants.Scale : 0), false,ImGuiWindowFlags.HorizontalScrollbar);
        if (rowsVisible)
        {
            ImGuiP.PushOverrideID(root);
            try
            {

                // Default config entry
                var isDefaultSelected = string.IsNullOrEmpty(configManager.SelectedCharacterKey);
                if (UiGui.Selectable("(Default Config)", isDefaultSelected))
                {
                    configManager.SelectedCharacterKey = "";
                    scrollConfigurationToTop = true;
                    if (inPopup) ImGui.CloseCurrentPopup();
                }

                // Current character (if exists and not default)
                var charName = Plugin.ObjectTable.LocalPlayer?.Name.ToString() ?? "";
                var worldName = Plugin.ObjectTable.LocalPlayer?.HomeWorld.Value.Name.ToString() ?? "";
                var currentChar = !string.IsNullOrEmpty(charName) && !string.IsNullOrEmpty(worldName)
                    ? $"{charName}@{worldName}"
                    : "";

                var filterProperty = characterFilter == null
                    ? null
                    : typeof(CharacterConfig).GetProperty(characterFilter.FlagProperty);
                foreach (var charKey in configManager.GetSortedCharacterKeys(plugin.Configuration.CharacterListSortMode))
                {
                    if (!string.IsNullOrWhiteSpace(characterSearch) && !charKey.Contains(characterSearch.Trim(), StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (characterFilter != null && filterProperty?.GetValue(configManager.GetSelectedConfigForKey(charKey)) is not true)
                        continue;

                    var displayName = plugin.Configuration.KrangleEnabled
                        ? KrangleService.KrangleName(CleanLuminaText(charKey))
                        : charKey;

                    var isSelected = configManager.SelectedCharacterKey == charKey;
                    var isCurrentCharacter = configManager.SelectedAccountId == configManager.CurrentAccountId
                        && string.Equals(charKey, currentChar, StringComparison.Ordinal);

                    if (UIConstants.WrappedSelectable((isCurrentCharacter ? $"{displayName} (Current)" : displayName) + "###Character_" + charKey, isSelected,isCurrentCharacter,
                        isCurrentCharacter?UiText.F("{0} (Current)",displayName):displayName))
                    {
                        configManager.SelectedCharacterKey = charKey;
                        scrollConfigurationToTop = true;
                        if (inPopup) ImGui.CloseCurrentPopup();
                    }


                    // Right-click context menu
                    bool characterContextVisible;
                    using (MaterialSkin.BackdropStyle(popup: true))
                        characterContextVisible = ImGui.BeginPopupContextItem($"CharContext_{charKey}");
                    if (characterContextVisible)
                    {
                        plugin.DrawWindowBackdrop(this);
                        if (UiGui.MenuItem("Reset to Default"))
                        {
                            var accountLabel = configManager.GetSelectedAccount()?.AccountAlias ?? "current account";
                            RequestConfirmation(
                                "Reset character settings?",
                                $"Replace all synchronized settings for {displayName} in {accountLabel} with the current Account default? Character completion history is reset only where the existing reset operation already does so.",
                                () => RunConfigMutationWithTargetPause(
                                    () => configManager.ResetCharacterToDefault(charKey),
                                    "current character reset to account default"),
                                () => GetPvpEnableWarning(configManager.GetSelectedAccount()?.DefaultConfig,
                                    new[] { configManager.GetSelectedConfigForKey(charKey) }, ConfigManager.CopyDefaultSettings));
                        }
                        if (UiGui.MenuItem("Delete"))
                        {
                            var accountLabel = configManager.GetSelectedAccount()?.AccountAlias ?? "current account";
                            RequestConfirmation(
                                "Delete character configuration?",
                                $"Delete the saved configuration for {displayName} from {accountLabel}? The character can be recreated from the Account default when seen again.",
                                () => configManager.DeleteCharacter(charKey));
                        }
                        ImGui.EndPopup();
                    }
                }
            }
            finally { ImGui.PopID(); }
        }
        ImGui.EndChild();
    }

    private void DrawCharacterSortSelector()
    {
        var sortMode = plugin.Configuration.CharacterListSortMode;
        UIConstants.SetNextItemWidth(Math.Min(180f * UIConstants.Scale, ImGui.GetContentRegionAvail().X));
        if (UIConstants.BeginCombo("##CharacterSortMode", FormatCharacterListSortMode(sortMode)))
        {
            foreach (var mode in Enum.GetValues<CharacterListSortMode>())
            {
                var selected = mode == sortMode;
                if (UiGui.Selectable(FormatCharacterListSortMode(mode), selected))
                {
                    plugin.Configuration.CharacterListSortMode = mode;
                    plugin.Configuration.Save();
                }

                if (selected)
                    ImGui.SetItemDefaultFocus();
            }

            ImGui.EndCombo();
        }
        if (ImGui.IsItemHovered())
            UiGui.SetTooltip("Character list sort order");
    }

    private void DrawCharacterSettings(ConfigManager configManager)
    {
        using var settingRows = UIConstants.PushSettingsRows(defaultActions: true);
        var charKey = configManager.SelectedCharacterKey;
        var cc = configManager.GetSelectedConfig();
        var isDefault = string.IsNullOrEmpty(charKey);
        var isRuntimeCharacter = configManager.SelectedAccountId == configManager.CurrentAccountId
            && string.Equals(charKey, configManager.CurrentCharacterKey, StringComparison.Ordinal);

        if (isDefault)
        {
            UiGui.TextDisabled(UIConstants.ConfigLabels.NewCharactersInheritThese);
            if (UIConstants.Button("Apply Default to ALL"))
            {
                var applied = RunConfigMutationWithTargetPause(
                    configManager.ApplyDefaultToAllCharacters,
                    "account default applied to all characters");
                Plugin.ChatGui.Print($"[Vermaxion] Default Config applied to {applied} characters.");
            }
            ImGui.SameLine();
            UiGui.TextDisabled("Explicitly replaces each existing character's synchronized settings.");
        }
        else if (!isRuntimeCharacter)
            UiGui.TextDisabled(UiText.F($"Runtime character is {configManager.CurrentCharacterKey}"));
        ImGui.Spacing();

        var changed = false;

        // Master enable
        var enabled = cc.Enabled;
        if (UIConstants.Checkbox($"{UIConstants.ConfigLabels.Enabled}##CharEnabled", ref enabled))
        {
            if (!enabled &&
                isRuntimeCharacter &&
                cc.ChocoboAutomationMode == ChocoboAutomationMode.TargetPedigree)
            {
                plugin.PauseCurrentTargetCycleBestEffort("current-character automation disabled");
            }
            cc.Enabled = enabled;
            changed = true;
        }
        DrawDefaultOverrideButton(isDefault, configManager, "CharEnabled", UIConstants.ConfigLabels.Enabled,
            (source, target) => target.Enabled = source.Enabled);

        ImGui.Spacing();

        // --- Feature Toggles ---
        if (BeginConfigurationSection(UIConstants.ConfigLabels.EveryARPostProcess, ConfigurationSection.EveryAr))
        {
            if (selectedAutomationId == AutomationCatalog.MiscCommands)
            {
                var miscCmd = cc.EnableMiscCmd;
                if (UIConstants.Checkbox(UIConstants.ConfigLabels.MiscCmd, ref miscCmd))
                {
                    cc.EnableMiscCmd = miscCmd;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "MiscCmd", UIConstants.ConfigLabels.MiscCmd,
                    (source, target) => target.EnableMiscCmd = source.EnableMiscCmd);
                UIConstants.SameLineIfFits("Send now##MiscCmdConfig");
                if (UIConstants.Button("Send now##MiscCmdConfig"))
                {
                    plugin.RunDashboardAction(plugin.Engine.SendRunShutdownCommandBundle);
                }
                ImGui.SameLine();
                UiGui.TextDisabled("(?)");
                if (ImGui.IsItemHovered())
                    UiGui.SetTooltip(UIConstants.Tooltips.MiscCmd);
                UiGui.TextWrapped("Commands: /dduck stop (FULL STOP: stops Deep Duck automation), /rotation Cancel, /at enable, /vbmai off, /bmrai off, /wrath auto off, /vnavmesh stop, /visland stop, /ad stop, /sice stop, /ochillegal off, /fr off, /rotation Settings StartOnCountdown False");
                UiGui.TextWrapped("Misc Cmd sends once at the start of every enabled AutoRetainer/manual VERMAXION run.");
            }

            if (selectedAutomationId == AutomationCatalog.FCBuffRefill)
            {
                var fcBuff = cc.EnableFCBuffRefill;
                if (UIConstants.Checkbox(UIConstants.ConfigLabels.FCBuffRefill, ref fcBuff))
                {
                    cc.EnableFCBuffRefill = fcBuff;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "FCBuffRefill", UIConstants.ConfigLabels.FCBuffRefill,
                    (source, target) => target.EnableFCBuffRefill = source.EnableFCBuffRefill);
                if (fcBuff)
                {
                    ImGui.Indent();
                    var allowActivation = cc.AllowFCBuffActivation;
                    if (UIConstants.Checkbox(UIConstants.ConfigLabels.AllowFCBuffActivation, ref allowActivation))
                    {
                        cc.AllowFCBuffActivation = allowActivation;
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "AllowFCBuffActivation", UIConstants.ConfigLabels.AllowFCBuffActivation,
                        (source, target) => target.AllowFCBuffActivation = source.AllowFCBuffActivation);
                    UiGui.TextWrapped("Purchasing and live stock reconciliation remain enabled when activation is off.");

                    var maintainStockTarget = cc.MaintainFCBuffStockTarget;
                    if (UIConstants.Checkbox(UIConstants.ConfigLabels.MaintainFCBuffStockTarget, ref maintainStockTarget))
                    {
                        cc.MaintainFCBuffStockTarget = maintainStockTarget;
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "MaintainFCBuffStockTarget", UIConstants.ConfigLabels.MaintainFCBuffStockTarget,
                        (source, target) => target.MaintainFCBuffStockTarget = source.MaintainFCBuffStockTarget);
                    UiGui.TextWrapped("Off buys the configured quantity only at zero stock. On reads live stock and buys only the shortfall; a run that activates one also buys one replacement.");

                    UiGui.Text("Frequency:");
                    ImGui.SameLine();
                    var fcBuffFrequency = cc.FCBuffFrequency;
                    if (UiGui.RadioButton("AR##FCBuffEveryAR", fcBuffFrequency == FCBuffFrequency.EveryAR))
                    {
                        cc.FCBuffFrequency = FCBuffFrequency.EveryAR;
                        changed = true;
                    }
                    ImGui.SameLine();
                    if (UiGui.RadioButton("Daily##FCBuffDaily", fcBuffFrequency == FCBuffFrequency.Daily))
                    {
                        cc.FCBuffFrequency = FCBuffFrequency.Daily;
                        changed = true;
                    }
                    ImGui.SameLine();
                    if (UiGui.RadioButton("Weekly##FCBuffWeekly", fcBuffFrequency == FCBuffFrequency.Weekly))
                    {
                        cc.FCBuffFrequency = FCBuffFrequency.Weekly;
                        changed = true;
                    }
                    ImGui.SameLine();
                    if (UiGui.RadioButton("Monthly##FCBuffMonthly", fcBuffFrequency == FCBuffFrequency.Monthly))
                    {
                        cc.FCBuffFrequency = FCBuffFrequency.Monthly;
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "FCBuffFrequency", "FC Buff frequency",
                        (source, target) => target.FCBuffFrequency = source.FCBuffFrequency);
                    DrawFCBuffHint(cc);
                    DrawResetButton("FC Buff cadence", cc.ResetFCBuffState);

                    var attempts = cc.FCBuffPurchaseAttempts;
                    if (UiGui.SliderInt(
                            UIConstants.ConfigLabels.MaxPurchaseAttempts,
                            ref attempts,
                            1,
                            FCBuffRecoveryPolicy.MaxPurchaseAttempts))
                    {
                        cc.FCBuffPurchaseAttempts = attempts;
                        changed = !configManager.TrySaveAccount(configManager.SelectedAccountId);
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "FCBuffPurchaseAttempts", UIConstants.ConfigLabels.MaxPurchaseAttempts,
                        (source, target) => target.FCBuffPurchaseAttempts = source.FCBuffPurchaseAttempts);

                    // FC Points threshold
                    var minPoints = cc.FCBuffMinPoints;
                    UIConstants.SetNextItemWidth(GetCompactNumericInputWidth());
                    if (UIConstants.InputInt(UIConstants.ConfigLabels.MinFCPoints, ref minPoints))
                    {
                        cc.FCBuffMinPoints = Math.Max(0, minPoints);
                        changed = !configManager.TrySaveAccount(configManager.SelectedAccountId);
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "FCBuffMinPoints", UIConstants.ConfigLabels.MinFCPoints,
                        (source, target) => target.FCBuffMinPoints = source.FCBuffMinPoints);

                    // Gil threshold
                    var minGil = cc.FCBuffMinGil;
                    UIConstants.SetNextItemWidth(GetCompactNumericInputWidth());
                    if (UIConstants.InputInt(UIConstants.ConfigLabels.MinGil, ref minGil))
                    {
                        cc.FCBuffMinGil = Math.Max(0, minGil);
                        changed = !configManager.TrySaveAccount(configManager.SelectedAccountId);
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "FCBuffMinGil", UIConstants.ConfigLabels.MinGil,
                        (source, target) => target.FCBuffMinGil = source.FCBuffMinGil);

                    ImGui.Unindent();
                }
            }

            if (selectedAutomationId == AutomationCatalog.MinionRoulette)
            {
                var minionRoulette = cc.EnableMinionRoulette;
                if (UIConstants.Checkbox(UIConstants.ConfigLabels.MinionRoulette, ref minionRoulette))
                {
                    cc.EnableMinionRoulette = minionRoulette;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "MinionRoulette", UIConstants.ConfigLabels.MinionRoulette,
                    (source, target) => target.EnableMinionRoulette = source.EnableMinionRoulette);
                ImGui.SameLine();
                UiGui.TextDisabled("(?)");
                if (ImGui.IsItemHovered())
                    UiGui.SetTooltip(UIConstants.Tooltips.MinionRoulette);

                // Minion Roulette state display
                if (cc.EnableMinionRoulette)
                {
                    ImGui.Indent();
                    UiGui.Text(UiText.F($"Attempts today: {cc.MinionRouletteAttemptsToday}"));
                    if (DrawResetButton("MinionRouletteDaily", cc.ResetMinionRouletteDailyState))
                        changed = true;
                    ImGui.Unindent();
                }
            }

            if (selectedAutomationId == AutomationCatalog.SeasonalGear)
            {
                var seasonalGear = cc.EnableSeasonalGearRoulette;
                if (UIConstants.Checkbox(UIConstants.ConfigLabels.SeasonalGearRoulette, ref seasonalGear))
                {
                    cc.EnableSeasonalGearRoulette = seasonalGear;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "SeasonalGearRoulette", UIConstants.ConfigLabels.SeasonalGearRoulette,
                    (source, target) => target.EnableSeasonalGearRoulette = source.EnableSeasonalGearRoulette);
                ImGui.SameLine();
                UiGui.TextDisabled("(?)");
                if (ImGui.IsItemHovered())
                    UiGui.SetTooltip(UIConstants.Tooltips.SeasonalGearRoulette);
            }

            if (selectedAutomationId == AutomationCatalog.GearUpdater)
            {
                var gearUpdater = cc.EnableGearUpdater;
                if (UIConstants.Checkbox(UIConstants.ConfigLabels.GearUpdater, ref gearUpdater))
                {
                    cc.EnableGearUpdater = gearUpdater;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "GearUpdater", UIConstants.ConfigLabels.GearUpdater,
                    (source, target) => target.EnableGearUpdater = source.EnableGearUpdater);
                ImGui.SameLine();
                UiGui.TextDisabled("(?)");
                if (ImGui.IsItemHovered())
                    UiGui.SetTooltip(UIConstants.Tooltips.GearUpdater);

                ImGui.Indent();
                var equipmentAutomationBusy = IsEquipmentAutomationBusy();
                ImGui.BeginDisabled(equipmentAutomationBusy);
                if (UIConstants.Button("Bootstrap missing gearsets"))
                    plugin.RunDashboardAction(plugin.GearUpdaterService.StartBootstrap);
                ImGui.EndDisabled();
                if (ImGui.IsItemHovered())
                {
                    UiGui.SetTooltip(equipmentAutomationBusy
                        ? "An engine or equipment task is active."
                        : "Persist the current job as an exact restoration anchor, then create exact gearsets for missing unlocked classes/jobs when a compatible main hand is already owned.");
                }
                UIConstants.SameLineIfFits("Copy Stylist repository URL");
                if (UIConstants.Button("Copy Stylist repository URL"))
                {
                    ImGui.SetClipboardText(StylistRepositoryUrl);
                    Plugin.ChatGui.Print("[Vermaxion] Stylist repository URL copied.");
                }
                UiGui.TextDisabled("Stylist is optional. Gear Updater falls back to VERMAXION's native recommended-equipment path when its IPC is unavailable.");
                ImGui.Unindent();
            }

            if (selectedAutomationId == AutomationCatalog.HighestCombatJob)
            {
                var highestCombatJob = cc.EnableHighestCombatJob;
                if (UIConstants.Checkbox("Highest Combat Job Selector", ref highestCombatJob))
                {
                    cc.EnableHighestCombatJob = highestCombatJob;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "HighestCombatJob", "Highest Combat Job Selector",
                    (source, target) => target.EnableHighestCombatJob = source.EnableHighestCombatJob);
                ImGui.SameLine();
                UiGui.TextDisabled("(?)");
                if (ImGui.IsItemHovered())
                    UiGui.SetTooltip("Selects the highest-level combat job (DOW/DOM only) through its saved gearset. Missing gearsets trigger the bounded native bootstrap first.");
            }

            if (selectedAutomationId == AutomationCatalog.CurrentJobEquipment)
            {
                var currentJobEquipment = cc.EnableCurrentJobEquipment;
                if (UIConstants.Checkbox("Current Job Equipment Updater", ref currentJobEquipment))
                {
                    cc.EnableCurrentJobEquipment = currentJobEquipment;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "CurrentJobEquipment", "Current Job Equipment Updater",
                    (source, target) => target.EnableCurrentJobEquipment = source.EnableCurrentJobEquipment);
                ImGui.SameLine();
                UiGui.TextDisabled("(?)");
                if (ImGui.IsItemHovered())
                    UiGui.SetTooltip("Uses the native recommended-equipment module and exact native gearset persistence for the current saved gearset only.");
            }

            if (selectedAutomationId == AutomationCatalog.AfterArPark)
            {
                var afterArPark = cc.EnableAfterArPark;
                if (UIConstants.Checkbox("After-AR Park", ref afterArPark))
                {
                    cc.EnableAfterArPark = afterArPark;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "AfterArPark", "After-AR Park",
                    (source, target) => target.EnableAfterArPark = source.EnableAfterArPark);
                DrawHelpMarker("Issues one configured /li route, then waits for Lifestream idle and an available player to remain settled. It times out without retrying.");
                if (cc.EnableAfterArPark)
                {
                    ImGui.Indent();
                    var destination = cc.AfterArParkDestination;
                    if (UIConstants.BeginCombo("Parking destination", FormatAfterArParkDestination(destination)))
                    {
                        foreach (var option in Enum.GetValues<AfterArParkDestination>())
                        {
                            var selected = option == destination;
                            if (UiGui.Selectable(FormatAfterArParkDestination(option), selected))
                            {
                                cc.AfterArParkDestination = option;
                                changed = true;
                            }
                            if (selected)
                                ImGui.SetItemDefaultFocus();
                        }
                        ImGui.EndCombo();
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "AfterArParkDestination", "After-AR parking destination",
                        (source, target) => target.AfterArParkDestination = source.AfterArParkDestination);

                    if (cc.AfterArParkDestination == AfterArParkDestination.Custom)
                    {
                        var customCommand = cc.AfterArParkCustomCommand;
                        if (UIConstants.InputText("Custom /li command", ref customCommand, 128))
                        {
                            cc.AfterArParkCustomCommand = customCommand;
                            changed = true;
                        }
                        DrawDefaultOverrideButton(isDefault, configManager, "AfterArParkCustomCommand", "After-AR custom command",
                            (source, target) => target.AfterArParkCustomCommand = source.AfterArParkCustomCommand);
                    }

                    if (!AfterArParkService.TryResolveCommand(
                            cc.AfterArParkDestination,
                            cc.AfterArParkCustomCommand,
                            out var parkCommand,
                            out var parkError))
                    {
                        UiGui.TextColored(UIConstants.Amber, parkError);
                    }
                    else
                    {
                        UiGui.TextDisabled(UiText.F($"One-shot route: {parkCommand}"));
                    }
                    ImGui.Unindent();
                }
            }

            if (selectedAutomationId == AutomationCatalog.SilverChocoboFeathers)
            {
                var featherExchangeEnabled = cc.EnableSilverChocoboFeathers;
                if (UIConstants.Checkbox("Exchange Silver Chocobo Feathers", ref featherExchangeEnabled))
                {
                    cc.EnableSilverChocoboFeathers = featherExchangeEnabled;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "SilverChocoboFeathers", "Silver Chocobo Feathers",
                    (source, target) => target.EnableSilverChocoboFeathers = source.EnableSilverChocoboFeathers);

                var mode = cc.SilverChocoboFeatherMode;
                if (UIConstants.BeginCombo("Gear tier", mode == SilverChocoboFeatherMode.BestWeCanEquip ? "Best we can equip" : "Best"))
                {
                    if (UIConstants.WrappedSelectable("Best", mode == SilverChocoboFeatherMode.Best))
                    {
                        cc.SilverChocoboFeatherMode = SilverChocoboFeatherMode.Best;
                        changed = true;
                    }
                    if (UIConstants.WrappedSelectable("Best we can equip", mode == SilverChocoboFeatherMode.BestWeCanEquip))
                    {
                        cc.SilverChocoboFeatherMode = SilverChocoboFeatherMode.BestWeCanEquip;
                        changed = true;
                    }
                    ImGui.EndCombo();
                }
                DrawDefaultOverrideButton(isDefault, configManager, "SilverChocoboFeatherMode", "Gear tier",
                    (source, target) => target.SilverChocoboFeatherMode = source.SilverChocoboFeatherMode);
            }

            if (selectedAutomationId == AutomationCatalog.VendorStock)
            {
                var vendorStock = cc.EnableVendorStock;
                if (UIConstants.Checkbox("Vendor Stock", ref vendorStock))
                {
                    cc.EnableVendorStock = vendorStock;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "VendorStock", "Vendor Stock",
                    (source, target) => target.EnableVendorStock = source.EnableVendorStock);
                ImGui.SameLine();
                UiGui.TextDisabled("(?)");
                if (ImGui.IsItemHovered())
                    UiGui.SetTooltip("Restocks configured consumables and Dark Matter after AR post-processing when inventory falls below the target amounts.");
                if (vendorStock)
                {
                    ImGui.Indent();

                    var gysahlTarget = cc.VendorStockGysahlGreensTarget;
                    UIConstants.SetNextItemWidth(GetCompactNumericInputWidth());
                    if (UIConstants.InputInt("Gysahl Greens target", ref gysahlTarget))
                    {
                        cc.VendorStockGysahlGreensTarget = Math.Max(0, gysahlTarget);
                        changed = !configManager.TrySaveAccount(configManager.SelectedAccountId);
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "VendorStockGysahlGreensTarget", "Gysahl Greens target",
                        (source, target) => target.VendorStockGysahlGreensTarget = source.VendorStockGysahlGreensTarget);

                    var darkMatterTarget = cc.VendorStockGrade8DarkMatterTarget;
                    UIConstants.SetNextItemWidth(GetCompactNumericInputWidth());
                    if (UIConstants.InputInt("Grade 8 Dark Matter target", ref darkMatterTarget))
                    {
                        cc.VendorStockGrade8DarkMatterTarget = Math.Max(0, darkMatterTarget);
                        changed = !configManager.TrySaveAccount(configManager.SelectedAccountId);
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "VendorStockGrade8DarkMatterTarget", "Grade 8 Dark Matter target",
                        (source, target) => target.VendorStockGrade8DarkMatterTarget = source.VendorStockGrade8DarkMatterTarget);

                    UiGui.TextDisabled("ADS selects the vendor route and buys only the missing stock. Requires ADS shop purchasing.");
                    ImGui.Unindent();
                }
            }

            if (selectedAutomationId == AutomationCatalog.Fishing)
            {
                var fishing = cc.EnableFishing;
                if (UIConstants.Checkbox("Fishing", ref fishing))
                {
                    cc.EnableFishing = fishing;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "Fishing", "Fishing",
                    (source, target) => target.EnableFishing = source.EnableFishing);
                DrawHelpMarker("Enables Fishing for this character. The global Ocean Fishing provider controls which plugin owns in-duty automation.");
                if (cc.EnableFishing)
                {
                    ImGui.Indent();
                    MaterialSettings.Section(UiText.T("Route"));

                    if (!isDefault)
                    {
                        var routeOverride = cc.OceanFishingRouteOverride;
                        var routeOverrideLabel = routeOverride.HasValue
                            ? OceanFishingRoutePolicy.Normalize(routeOverride.Value).ToString()
                            : "Use global";
                        if (UIConstants.BeginCombo("Ocean Fishing route override", routeOverrideLabel))
                        {
                            var useGlobal = routeOverride == null;
                            if (UiGui.Selectable("Use global", useGlobal))
                            {
                                cc.OceanFishingRouteOverride = null;
                                changed = true;
                            }

                            if (useGlobal)
                                ImGui.SetItemDefaultFocus();

                            foreach (var preference in Enum.GetValues<OceanFishingRoutePreference>()
                                         .Where(candidate => candidate != OceanFishingRoutePreference.Thavnair))
                            {
                                var selected = routeOverride.HasValue &&
                                               OceanFishingRoutePolicy.Normalize(routeOverride.Value) == preference;
                                if (UiGui.Selectable(preference.ToString(), selected))
                                {
                                    cc.OceanFishingRouteOverride = preference;
                                    changed = true;
                                }

                                if (selected)
                                    ImGui.SetItemDefaultFocus();
                            }
                            ImGui.EndCombo();
                        }
                        DrawHelpMarker("Use the global route preference or keep an explicit route family for this character.");
                    }

                    var alwaysFish = cc.AlwaysFishOnThisCharacterIfWindowOpen;
                    if (UIConstants.Checkbox("Always fish on this character if window open", ref alwaysFish))
                    {
                        cc.AlwaysFishOnThisCharacterIfWindowOpen = alwaysFish;
                        changed = true;
                    }
                    DrawHelpMarker("When a fishing window is already open, prefer this character even if another enabled character has a lower Fisher level.");

                    if (!isDefault && cc.AlwaysFishOnThisCharacterIfWindowOpen)
                    {
                        var account = configManager.GetSelectedAccount();
                        var duplicateAlwaysCount = account?.Characters.Count(pair =>
                            pair.Value.EnableFishing &&
                            pair.Value.AlwaysFishOnThisCharacterIfWindowOpen &&
                            !string.Equals(pair.Key, charKey, StringComparison.OrdinalIgnoreCase)) ?? 0;
                        if (duplicateAlwaysCount > 0)
                        {
                            UIConstants.SameLineIfFits("Disable on other characters");
                            if (UIConstants.Button("Disable on other characters"))
                            {
                                var cleared = configManager.DisableAlwaysFishOnOtherCharacters(charKey);
                                Plugin.ChatGui.Print($"[Vermaxion] Disabled always-fish on {cleared} other character(s).");
                            }
                            if (ImGui.IsItemHovered())
                                UiGui.SetTooltip("Clears the active-window fishing override from every other character on this account.");
                        }
                    }

                    var returnDestination = cc.FishingReturnDestination;
                    if (UIConstants.BeginCombo("Return destination", FormatFishingReturnDestination(returnDestination)))
                    {
                        foreach (var destination in Enum.GetValues<FishingReturnDestination>())
                        {
                            var selected = destination == returnDestination;
                            if (UiGui.Selectable(FormatFishingReturnDestination(destination), selected))
                            {
                                cc.FishingReturnDestination = destination;
                                if (destination != FishingReturnDestination.Custom)
                                    cc.FishingReturnCommand = GetDefaultFishingReturnCommand(destination);
                                changed = true;
                            }

                            if (selected)
                                ImGui.SetItemDefaultFocus();
                        }
                        ImGui.EndCombo();
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "FishingReturnDestination", "Fishing return destination",
                        (source, target) => target.FishingReturnDestination = source.FishingReturnDestination);
                    DrawHelpMarker("Where this character should go after the fishing duty or window ends. An eligible scheduled logout overrides this return.");

                    var returnCommand = cc.FishingReturnCommand;
                    if (UIConstants.InputText("Return slash command", ref returnCommand, 128))
                    {
                        cc.FishingReturnCommand = returnCommand;
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "FishingReturnCommand", "Fishing return command",
                        (source, target) => target.FishingReturnCommand = source.FishingReturnCommand);
                    DrawHelpMarker("Slash command sent for the selected return destination. Custom destinations require an explicit command.");

                    MaterialSettings.Section(UiText.T("Fishing stock for this config"));
                    changed |= DrawFishingStockGrid(cc, isDefault, configManager);

                    MaterialSettings.Section(UiText.T("Repairs"));
                    var repairMode = cc.FishingRepairMode;
                    if (UIConstants.BeginCombo("Fishing repair mode", FormatFishingRepairMode(repairMode)))
                    {
                        foreach (var mode in Enum.GetValues<FishingRepairMode>())
                        {
                            var selected = mode == repairMode;
                            if (UiGui.Selectable(FormatFishingRepairMode(mode), selected))
                            {
                                cc.FishingRepairMode = mode;
                                changed = true;
                            }

                            if (selected)
                                ImGui.SetItemDefaultFocus();
                        }
                        ImGui.EndCombo();
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "FishingRepairMode", "Fishing repair mode",
                        (source, target) => target.FishingRepairMode = source.FishingRepairMode);
                    DrawHelpMarker("ADS repair mode for this character before fishing starts. Disabled skips gear repair.");

                    if (cc.FishingRepairMode is FishingRepairMode.NpcNoInn or FishingRepairMode.NpcWithInn)
                    {
                        string[] cities = ["Automatic", "Ul'dah", "Gridania", "Limsa Lominsa", "Ishgard", "Crystarium", "Old Sharlayan", "Tuliyollal"];
                        var city = Math.Clamp((int)cc.FishingRepairCity, 0, cities.Length - 1);
                        ImGui.SetNextItemWidth(-1);
                        if (UIConstants.Combo("Fishing repair city", ref city, cities, cities.Length))
                        {
                            cc.FishingRepairCity = (RepairCity)city;
                            changed = true;
                        }
                        DrawDefaultOverrideButton(isDefault, configManager, "FishingRepairCity", "Fishing repair city",
                            (source, target) => target.FishingRepairCity = source.FishingRepairCity);
                        DrawHelpMarker("ADS checks city access and uses an eligible starter-city fallback when needed.");
                    }

                    var repairThreshold = cc.FishingRepairThresholdPercent;
                    UIConstants.SetNextItemWidth(GetCompactNumericInputWidth());
                    if (UIConstants.InputInt("Fishing repair threshold %", ref repairThreshold))
                    {
                        cc.FishingRepairThresholdPercent = Math.Clamp(repairThreshold, 0, 100);
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "FishingRepairThresholdPercent", "Fishing repair threshold",
                        (source, target) => target.FishingRepairThresholdPercent = source.FishingRepairThresholdPercent);
                    DrawHelpMarker("Repairs when this character's lowest equipped gear condition is at or below this percent.");

                    MaterialSettings.Section(UiText.T("Cleanup"));
                    var discardAfterVoyage = cc.FishingDiscardAfterVoyage;
                    if (UIConstants.Checkbox("Discard configured fish after voyage", ref discardAfterVoyage))
                    {
                        cc.FishingDiscardAfterVoyage = discardAfterVoyage;
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "FishingDiscardAfterVoyage", "Fishing discard cleanup",
                        (source, target) => target.FishingDiscardAfterVoyage = source.FishingDiscardAfterVoyage);
                    DrawHelpMarker("After FrenRider/ADS desynthesis and selling settle, runs /ays discard using AutoRetainer's configured discard list, protection and stack limits.");

                    var sellAfterVoyage = cc.FishingSellAfterVoyage;
                    if (UIConstants.Checkbox("Sell configured fish after voyage", ref sellAfterVoyage))
                    {
                        cc.FishingSellAfterVoyage = sellAfterVoyage;
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "FishingSellAfterVoyage", "Fishing sell cleanup",
                        (source, target) => target.FishingSellAfterVoyage = source.FishingSellAfterVoyage);
                    DrawHelpMarker("After FrenRider/ADS desynthesis settles, asks ADS to sell with AutoRetainer's configured list. Enable NPC selling in AutoRetainer. Unverified selling skips discard.");

                    MaterialSettings.Section(UiText.T("Food"));
                    var eatAnyFood = cc.FishingEatAnyFood;
                    if (UIConstants.Checkbox("Eat any food in bags (pre-fishing lobby)", ref eatAnyFood))
                    {
                        cc.FishingEatAnyFood = eatAnyFood;
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "FishingEatAnyFood", "Eat any fishing food",
                        (source, target) => target.FishingEatAnyFood = source.FishingEatAnyFood);
                    DrawHelpMarker("Eats food in the pre-fishing lobby so Well-Fed covers the voyage (no fishing time lost; only eats while stationary, so it never fights rail placement). ON = scan the bags and eat whatever food is there, preferring GP food. Set a specific item id below to override the scan. Both off = no food.");

                    var fishingFoodItemId = (int)cc.FishingFoodItemId;
                    UIConstants.SetNextItemWidth(GetCompactNumericInputWidth());
                    if (UIConstants.InputInt("Specific food item id (0 = auto)", ref fishingFoodItemId))
                    {
                        cc.FishingFoodItemId = (uint)Math.Max(0, fishingFoodItemId);
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "FishingFoodItemId", "Fishing food item id",
                        (source, target) => target.FishingFoodItemId = source.FishingFoodItemId);
                    DrawHelpMarker("Optional override: eat exactly this item id (NQ+HQ both count; must be in inventory). 0 = let 'Eat any food' pick.");

                    UiGui.TextDisabled("Requires XADB, AutoRetainer, Lifestream, AutoHook, vnavmesh, YesAlready, and ADS. ADS handles vendor purchases, selling, and repair.");
                    ImGui.Unindent();
                }
            }

            if (selectedAutomationId == AutomationCatalog.RetainerEquipping)
            {
                var retainerEquipping = cc.EnableRetainerEquipping;
                if (UIConstants.Checkbox("Retainer Equipping", ref retainerEquipping))
                {
                    cc.EnableRetainerEquipping = retainerEquipping;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "RetainerEquipping", "Retainer Equipping",
                    (source, target) => target.EnableRetainerEquipping = source.EnableRetainerEquipping);
                DrawHelpMarker("Upgrades only AutoRetainer-enabled retainers. Combat uses AutoRetainer-compatible average item level; gatherers use total Perception only.");
                if (cc.EnableRetainerEquipping)
                {
                    ImGui.Indent();
                    var sourceMode = cc.RetainerGearSourceMode;
                    if (UIConstants.BeginCombo("Gear source", FormatRetainerGearSourceMode(sourceMode)))
                    {
                        foreach (var mode in Enum.GetValues<RetainerGearSourceMode>())
                        {
                            var selected = mode == sourceMode;
                            if (UiGui.Selectable(FormatRetainerGearSourceMode(mode), selected))
                            {
                                cc.RetainerGearSourceMode = mode;
                                changed = true;
                            }
                            if (selected)
                                ImGui.SetItemDefaultFocus();
                        }
                        ImGui.EndCombo();
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "RetainerGearSourceMode", "Retainer gear source",
                        (source, target) => target.RetainerGearSourceMode = source.RetainerGearSourceMode);

                    var nonUniqueOnly = cc.RetainerGearNonUniqueOnly;
                    if (UIConstants.Checkbox("Use non-unique items only", ref nonUniqueOnly))
                    {
                        cc.RetainerGearNonUniqueOnly = nonUniqueOnly;
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "RetainerGearNonUniqueOnly", "Retainer non-unique filter",
                        (source, target) => target.RetainerGearNonUniqueOnly = source.RetainerGearNonUniqueOnly);

                    var combatTarget = cc.RetainerCombatItemLevelTarget;
                    UIConstants.SetNextItemWidth(GetCompactNumericInputWidth());
                    if (UIConstants.InputInt("Combat item-level target", ref combatTarget))
                    {
                        cc.RetainerCombatItemLevelTarget = Math.Max(0, combatTarget);
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "RetainerCombatItemLevelTarget", "Retainer combat item-level target",
                        (source, target) => target.RetainerCombatItemLevelTarget = source.RetainerCombatItemLevelTarget);

                    var perceptionTarget = cc.RetainerGatheringPerceptionTarget;
                    UIConstants.SetNextItemWidth(GetCompactNumericInputWidth());
                    if (UIConstants.InputInt("Gathering Perception target", ref perceptionTarget))
                    {
                        cc.RetainerGatheringPerceptionTarget = Math.Max(0, perceptionTarget);
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "RetainerGatheringPerceptionTarget", "Retainer gathering Perception target",
                        (source, target) => target.RetainerGatheringPerceptionTarget = source.RetainerGatheringPerceptionTarget);
                    UiGui.TextWrapped("Player-equipped gear is never used. Ignore Gearset excludes saved-gearset items; All Gear intentionally bypasses that membership filter. Venture reassignment is temporarily suppressed and the prior AutoRetainer collect-only state is restored on every exit path.");
                    ImGui.Unindent();
                }
            }

        }

        if (BeginConfigurationSection(UIConstants.ConfigLabels.WeeklyTasks, ConfigurationSection.Weekly))
        {
            if (selectedAutomationId == AutomationCatalog.VerminionQueue)
            {
                var verminion = cc.EnableVerminionQueue;
                if (UIConstants.Checkbox(UIConstants.ConfigLabels.VerminionQueue, ref verminion))
                {
                    cc.EnableVerminionQueue = verminion;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "VerminionQueue", UIConstants.ConfigLabels.VerminionQueue,
                    (source, target) => target.CopyVerminionSettingsFrom(source));
                if (DrawResetButton("VerminionState", cc.ResetVerminionState))
                    changed = true;
                if (VerminionService.WeeklyGoalReached(cc))
                {
                    ImGui.SameLine();
                    UiGui.TextColored(UIConstants.Metadata, "Complete");
                }
                UiGui.TextDisabled(UiText.Verminion(VerminionService.ProgressSummary(cc)));
                ImGui.Indent();
                changed |= VerminionWindow.DrawSettings(cc);
                if (UIConstants.Button("Open Verminion##Settings")) plugin.VerminionWindow.IsOpen = true;
                UiGui.TextWrapped("The standalone window runs on the current character. These settings belong to the selected configuration above.");
                if (UIConstants.CollapsingHeading("Next strategy and required minions##VerminionSettings"))
                    VerminionWindow.DrawPlan(cc, VerminionService.PlannedStage(cc, cc.VerminionProgress.CampaignRequested),
                        isRuntimeCharacter && Plugin.PlayerState.IsLoaded);
                ImGui.Unindent();
            }

            if (selectedAutomationId == AutomationCatalog.JumboCactpot)
            {
                var jumbo = cc.EnableJumboCactpot;
                if (UIConstants.Checkbox(UIConstants.ConfigLabels.JumboCactpot, ref jumbo))
                {
                    cc.EnableJumboCactpot = jumbo;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "JumboCactpot", UIConstants.ConfigLabels.JumboCactpot,
                    (source, target) => target.EnableJumboCactpot = source.EnableJumboCactpot);
                if (DrawResetButton("JumboCactpotState", cc.ResetJumboCactpotState))
                    changed = true;
                if (ResetDetectionService.IsJumboPurchasePendingPayout(cc.JumboCactpotLastCompleted, cc.JumboCactpotNextReset))
                {
                    ImGui.SameLine();
                    UiGui.TextColored(UIConstants.Metadata, "[Ticket Purchased]");
                }
                else if (ResetDetectionService.TaskIsCompleted(cc.JumboCactpotLastCompleted, cc.JumboCactpotNextReset))
                {
                    ImGui.SameLine();
                    UiGui.TextColored(UIConstants.Metadata, "Complete");
                }
                DrawJumboTaskHint(cc.JumboCactpotLastCompleted, cc.JumboCactpotNextReset);
                if (cc.EnableJumboCactpot)
                {
                    ImGui.Indent();

                    var numberMode = cc.JumboCactpotNumberMode;
                    if (UIConstants.BeginCombo("Jumbo number mode", FormatJumboNumberMode(numberMode)))
                    {
                        foreach (var mode in Enum.GetValues<JumboCactpotNumberMode>())
                        {
                            var selected = mode == numberMode;
                            if (UiGui.Selectable(FormatJumboNumberMode(mode), selected))
                            {
                                cc.JumboCactpotNumberMode = mode;
                                changed = true;
                            }

                            if (selected)
                                ImGui.SetItemDefaultFocus();
                        }

                        ImGui.EndCombo();
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "JumboCactpotNumberMode", "Jumbo number mode",
                        (source, target) => target.JumboCactpotNumberMode = source.JumboCactpotNumberMode);

                    if (cc.JumboCactpotNumberMode == JumboCactpotNumberMode.Fixed)
                    {
                        var fixedNumber = cc.JumboCactpotFixedNumber;
                        UIConstants.SetNextItemWidth(GetCompactNumericInputWidth() * 1.5f);
                        if (UIConstants.InputInt("Fixed 4-digit number", ref fixedNumber))
                        {
                            cc.JumboCactpotFixedNumber = Math.Clamp(fixedNumber, 0, 9999);
                            changed = true;
                        }
                        DrawDefaultOverrideButton(isDefault, configManager, "JumboCactpotFixedNumber", "Fixed 4-digit number",
                            (source, target) => target.JumboCactpotFixedNumber = source.JumboCactpotFixedNumber);

                        UiGui.TextDisabled(UiText.F($"Current fixed number: {cc.JumboCactpotFixedNumber:0000}"));
                    }
                    else
                    {
                        UiGui.TextDisabled("Uses a fresh random 4-digit number for each purchase.");
                    }

                    ImGui.Unindent();
                }
            }

            if (selectedAutomationId == AutomationCatalog.FashionReport)
            {
                var fashion = cc.EnableFashionReport;
                if (UIConstants.Checkbox("Fashion Report", ref fashion))
                {
                    cc.EnableFashionReport = fashion;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "FashionReport", "Fashion Report",
                    (source, target) => target.EnableFashionReport = source.EnableFashionReport);
                if (DrawResetButton("FashionReportState", cc.ResetFashionReportState))
                    changed = true;
                if (ResetDetectionService.TaskIsCompleted(cc.FashionReportLastCompleted, cc.FashionReportNextReset))
                {
                    ImGui.SameLine();
                    UiGui.TextColored(UIConstants.Metadata, "Complete");
                }
                else
                {
                    ImGui.SameLine();
                    UiGui.TextColored(UIConstants.Metadata, "Ready");
                }
                DrawFashionTaskHint(cc.FashionReportLastCompleted, cc.FashionReportNextReset);
            }

            if (selectedAutomationId == AutomationCatalog.CustomDeliveries)
            {
                var deliveries = cc.EnableCustomDeliveries;
                if (UIConstants.Checkbox("Custom Deliveries", ref deliveries))
                {
                    cc.EnableCustomDeliveries = deliveries;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "CustomDeliveries", "Custom Deliveries",
                    (source, target) => target.CopyCustomDeliveriesSettingsFrom(source));
                if (DrawResetButton("CustomDeliveriesState", cc.ResetCustomDeliveriesState))
                    changed = true;
                ImGui.Indent();
                changed |= DrawCustomDeliveriesSettings(cc.CustomDeliveriesSettings);
                UiGui.TextWrapped("Weekly character and NPC allowances come from the game. Reset clears saved completion times; it does not restore spent allowances.");
                if (isRuntimeCharacter && Plugin.PlayerState.IsLoaded)
                {
                    if (UIConstants.Button("Fetch achievement progress now##CustomDeliveries"))
                        plugin.CustomDeliveriesService.RequestAchievements();
                    MainWindow.DrawCustomDeliveryNpcOverview(plugin, cc.CustomDeliveriesSettings);
                }
                else
                    UiGui.TextDisabled("NPC ranks, job eligibility and achievement progress are shown for the loaded character.");
                ImGui.Unindent();
            }

            if (selectedAutomationId == AutomationCatalog.ChocoboStables)
            {
                changed |= DrawChocoboStablesSettings(cc, isRuntimeCharacter);
            }

            if (selectedAutomationId == AutomationCatalog.RegisterRegistrables)
            {
                var register = cc.EnableRegisterRegistrables;
                if (UIConstants.Checkbox("Register Registrables", ref register))
                {
                    cc.EnableRegisterRegistrables = register;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "RegisterRegistrables", "Register Registrables",
                    (source, target) =>
                    {
                        target.EnableRegisterRegistrables = source.EnableRegisterRegistrables;
                        target.RegisterUnregisteredItemsFromInventory = source.RegisterUnregisteredItemsFromInventory;
                        target.PersonalRegistrableItems = new List<uint>(source.PersonalRegistrableItems);
                    });

                DrawHelpMarker("Controls scheduled runs. Manual Run and the saved debug reload task remain available when unchecked.");
                ImGui.Indent();
                if (UiGui.RadioButton("All unregistered registrables discovered in inventory", cc.RegisterUnregisteredItemsFromInventory))
                {
                    cc.RegisterUnregisteredItemsFromInventory = true;
                    changed = true;
                }
                ImGui.SameLine();
                UiGui.TextDisabled("(?)");
                if (ImGui.IsItemHovered())
                {
                    UiGui.SetTooltip(
                        "Uses one snapshot of Inventory 1-4 and ignores the personal list for that run.\n" +
                        "Only direct mounts, minions, fashion accessories, facewear, orchestrion rolls,\n" +
                        "emotes/hairstyles, bardings, and Triple Triad cards that are still locked are used.");
                }

                if (UiGui.RadioButton("Specific items from my list", !cc.RegisterUnregisteredItemsFromInventory))
                {
                    cc.RegisterUnregisteredItemsFromInventory = false;
                    changed = true;
                }
                UIConstants.SameLineIfFits("Configure list##RegistrableConfig");
                if (UIConstants.Button("Configure list##RegistrableConfig"))
                {
                    plugin.RegistrableConfigWindow.IsOpen = true;
                }
                ImGui.Unindent();
            }

        }

        if (BeginConfigurationSection(UIConstants.ConfigLabels.DailyTasks, ConfigurationSection.Daily))
        {
            if (selectedAutomationId == AutomationCatalog.MiniCactpot)
            {
                var mini = cc.EnableMiniCactpot;
                if (UIConstants.Checkbox(UIConstants.ConfigLabels.MiniCactpot, ref mini))
                {
                    cc.EnableMiniCactpot = mini;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "MiniCactpot", UIConstants.ConfigLabels.MiniCactpot,
                    (source, target) => target.EnableMiniCactpot = source.EnableMiniCactpot);
                ImGui.SameLine();
                UiGui.TextDisabled("(?)");
                if (ImGui.IsItemHovered())
                    UiGui.SetTooltip("To enable: type /saucy, go to \"Other Games\" -> [x] Enable Auto Mini-Cactpot.\nVermaxion will teleport to Gold Saucer, walk to the Cactpot Board, and start the interaction.\nSaucy handles the actual mini-game solving.");
                if (DrawResetButton("MiniCactpotState", cc.ResetMiniCactpotState))
                    changed = true;
                if (ResetDetectionService.TaskIsCompleted(cc.MiniCactpotLastCompleted, cc.MiniCactpotNextReset))
                {
                    ImGui.SameLine();
                    UiGui.TextColored(UIConstants.Metadata, "Complete");
                }
                DrawDailyTaskHint(cc.MiniCactpotLastCompleted, cc.MiniCactpotNextReset, "Runs once per daily reset. Returns with /li home before the next task.");

                // Mini Cactpot additional options
                if (cc.EnableMiniCactpot)
                {
                    ImGui.Indent();

                    var requireSaucy = cc.RequireSaucyForMiniCactpot;
                    if (UIConstants.Checkbox("Require Saucy", ref requireSaucy))
                    {
                        cc.RequireSaucyForMiniCactpot = requireSaucy;
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "RequireSaucyForMiniCactpot", "Require Saucy",
                        (source, target) => target.RequireSaucyForMiniCactpot = source.RequireSaucyForMiniCactpot);
                    ImGui.SameLine();
                    UiGui.TextDisabled("(?)");
                    if (ImGui.IsItemHovered())
                        UiGui.SetTooltip("If enabled, Vermaxion will fail if Saucy is not available.\nIf disabled, Vermaxion will attempt to run without Saucy (may not work properly).");

                    UiGui.Text(UiText.F($"Tickets today: {cc.MiniCactpotTicketsToday}/3"));
                    ImGui.Unindent();
                }
            }

            if (selectedAutomationId == AutomationCatalog.ChocoboRacing)
            {
                var chocobo = cc.EnableChocoboRacing;
                if (UIConstants.Checkbox(UIConstants.ConfigLabels.ChocoboRacing, ref chocobo))
                {
                    if (!chocobo &&
                        isRuntimeCharacter &&
                        cc.ChocoboAutomationMode == ChocoboAutomationMode.TargetPedigree)
                    {
                        plugin.PauseCurrentTargetCycleBestEffort("Chocobo Racing disabled");
                    }
                    cc.EnableChocoboRacing = chocobo;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "ChocoboRacing", UIConstants.ConfigLabels.ChocoboRacing,
                    (source, target) => target.EnableChocoboRacing = source.EnableChocoboRacing);
                if (DrawResetButton("ChocoboRacingState", cc.ResetChocoboRacingState))
                    changed = true;
                if (ResetDetectionService.TaskIsCompleted(cc.ChocoboRacingLastCompleted, cc.ChocoboRacingNextReset))
                {
                    ImGui.SameLine();
                    UiGui.TextColored(UIConstants.Metadata, "Complete");
                }
                if (cc.ChocoboAutomationMode == ChocoboAutomationMode.AlwaysRace)
                    DrawDailyTaskHint(cc.ChocoboRacingLastCompleted, cc.ChocoboRacingNextReset, "Runs once per daily reset.");
                if (chocobo)
                {
                    ImGui.Indent();

                    var chocoboMode = cc.ChocoboAutomationMode;
                    var modePreview = Enum.IsDefined(chocoboMode)
                        ? chocoboMode == ChocoboAutomationMode.AlwaysRace ? "Always Race" : "Target Pedigree"
                        : $"Invalid ({(int)chocoboMode})";
                    if (UIConstants.BeginCombo("Automation mode", modePreview))
                    {
                        foreach (var mode in Enum.GetValues<ChocoboAutomationMode>())
                        {
                            var selected = mode == chocoboMode;
                            var label = mode == ChocoboAutomationMode.AlwaysRace ? "Always Race" : "Target Pedigree";
                            if (UiGui.Selectable(label, selected))
                            {
                                if (chocoboMode == ChocoboAutomationMode.TargetPedigree &&
                                    mode == ChocoboAutomationMode.AlwaysRace &&
                                    isRuntimeCharacter)
                                {
                                    plugin.PauseCurrentTargetCycleBestEffort("Chocobo automation changed to Always Race");
                                }

                                cc.ChocoboAutomationMode = mode;
                                chocoboMode = mode;
                                changed = true;
                            }
                            if (selected)
                                ImGui.SetItemDefaultFocus();
                        }
                        ImGui.EndCombo();
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "ChocoboAutomationMode", "Chocobo automation mode",
                        (source, target) => target.ChocoboAutomationMode = source.ChocoboAutomationMode);

                    if (cc.ChocoboAutomationMode == ChocoboAutomationMode.TargetPedigree)
                    {
                        DrawChocoboGoalSettings(cc, isRuntimeCharacter, ref changed);
                        var targetPedigree = cc.ChocoboTargetPedigree;
                        ImGui.BeginDisabled(cc.ChocoboBreedingGoal != ChocoboBreedingGoal.ReachPedigree);
                        UIConstants.SetNextItemWidth(GetCompactNumericInputWidth());
                        if (UIConstants.InputInt("Target pedigree", ref targetPedigree))
                        {
                            cc.ChocoboTargetPedigree = Math.Clamp(targetPedigree, 2, 9);
                            changed = true;
                        }
                        DrawDefaultOverrideButton(isDefault, configManager, "ChocoboTargetPedigree", "Chocobo target pedigree",
                            (source, target) => target.ChocoboTargetPedigree = source.ChocoboTargetPedigree);
                        ImGui.EndDisabled();

                        UiGui.TextDisabled(cc.ChocoboBreedingGoal != ChocoboBreedingGoal.ReachPedigree
                            ? "Matching offspring stay unregistered. A matching G9 racer retires at rank 40 to become breeding stock."
                            : cc.ChocoboBreedingMode == ChocoboBreedingMode.NpcPermits && cc.ChocoboProduceCounterpart
                                ? "Raise the missing counterpart to racing rank 40 for breeding."
                                : "Intermediate chocobos retire at racing rank 40; retain the target pedigree to racing rank 50.");

                        var breedingMode = (int)cc.ChocoboBreedingMode;
                        if (UIConstants.Combo("Breeding mode", ref breedingMode, "Owned parents\0NPC covering permits\0"))
                        { cc.ChocoboBreedingMode = (ChocoboBreedingMode)breedingMode; changed = true; }
                        UiGui.TextWrapped(cc.ChocoboBreedingMode == ChocoboBreedingMode.OwnedParents
                            ? "Use retained parents. Missing counterparts stop this mode; covering permits are purchased only in permit mode."
                            : "Use a retained parent and a matching-pedigree permit for the opposite sex. MGP purchases respect the reserve.");
                        if (cc.ChocoboBreedingMode == ChocoboBreedingMode.NpcPermits && cc.ChocoboBreedingGoal == ChocoboBreedingGoal.ReachPedigree)
                        {
                            var objective = cc.ChocoboProduceCounterpart ? 1 : 0;
                            if (UIConstants.Combo("Permit objective", ref objective, "Advance pedigree\0Produce a missing counterpart\0"))
                            {
                                if (isRuntimeCharacter)
                                    plugin.ChocoboRaceService.PauseProgression();
                                cc.ChocoboProduceCounterpart = objective == 1;
                                cc.ChocoboProgressionPaused = true;
                                changed = true;
                            }
                            UiGui.TextWrapped(cc.ChocoboProduceCounterpart
                                ? "Produce the missing sex at the highest reached pedigree. Use a parent one pedigree below it, or a retained G9 parent at G9. Keep duplicate sexes unregistered; raise the missing sex. Resume to apply."
                                : "Use the highest useful retained parent to advance by one pedigree.");
                        }
                        var feedPolicy = (int)cc.ChocoboFeedPolicy;
                        if (UIConstants.Combo("When feeding cannot proceed", ref feedPolicy, "Fall back\0Skip\0Stop\0"))
                        { cc.ChocoboFeedPolicy = (ChocoboFeedPolicy)feedPolicy; changed = true; }
                        var gilReserve = (int)Math.Min(int.MaxValue, cc.ChocoboGilReserve);
                        if (UIConstants.InputInt("Gil reserve", ref gilReserve))
                        { cc.ChocoboGilReserve = (uint)Math.Max(0, gilReserve); changed = true; }
                        var mgpReserve = (int)Math.Min(int.MaxValue, cc.ChocoboMgpReserve);
                        if (UIConstants.InputInt("MGP reserve", ref mgpReserve))
                        { cc.ChocoboMgpReserve = (uint)Math.Max(0, mgpReserve); changed = true; }
                        UiGui.TextDisabled("Use stocked feed first. Fall back tries Grade 1 within reserves, then skips. Stop requires Resume.");

                        var preferredFeedGrade = cc.ChocoboPreferredFeedGrade;
                        UIConstants.SetNextItemWidth(GetCompactNumericInputWidth());
                        if (UIConstants.InputInt("Preferred feed grade", ref preferredFeedGrade))
                        {
                            cc.ChocoboPreferredFeedGrade = Math.Clamp(preferredFeedGrade, 1, 3);
                            changed = true;
                        }
                        DrawDefaultOverrideButton(isDefault, configManager, "ChocoboPreferredFeedGrade", "Chocobo preferred feed grade",
                            (source, target) => target.ChocoboPreferredFeedGrade = source.ChocoboPreferredFeedGrade);

                        if (!ChokeAboTargetCycleProtocol.TryValidateSettings(
                                cc.ChocoboTargetPedigree,
                                cc.ChocoboRetirementRank,
                                cc.ChocoboPreferredFeedGrade,
                                out var targetSettingsError))
                        {
                            UiGui.TextColored(UIConstants.Amber, targetSettingsError);
                        }

                        if (isRuntimeCharacter)
                            DrawChokeAboTargetStatus();
                        else
                            UiGui.TextDisabled("Choke-abo status is shown only for the live current character.");
                    }

                    if (cc.ChocoboAutomationMode == ChocoboAutomationMode.AlwaysRace)
                    {
                    var races = cc.ChocoboRacesPerDay;
                    UiGui.Text($"{UiText.T(UIConstants.ConfigLabels.RacesPerDay)}:");
                    ImGui.SameLine();
                    UIConstants.SetNextItemWidth(GetCompactNumericInputWidth() * 2f);
                    if (UIConstants.InputInt("##ChocoboRacesPerDay", ref races, 1, 5))
                    {
                        // Clamp between 1 and 69420
                        races = Math.Clamp(races, 1, 69420);
                        cc.ChocoboRacesPerDay = races;
                        changed = !configManager.TrySaveAccount(configManager.SelectedAccountId);
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "ChocoboRacesPerDay", UIConstants.ConfigLabels.RacesPerDay,
                        (source, target) => target.ChocoboRacesPerDay = source.ChocoboRacesPerDay);

                    var skipChocoboAtRank50 = cc.SkipChocoboRacingAtRank50;
                    if (UIConstants.Checkbox(UIConstants.ConfigLabels.SkipChocoboRacingIfLevel50, ref skipChocoboAtRank50))
                    {
                        cc.SkipChocoboRacingAtRank50 = skipChocoboAtRank50;
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "SkipChocoboRacingAtRank50", UIConstants.ConfigLabels.SkipChocoboRacingIfLevel50,
                        (source, target) => target.SkipChocoboRacingAtRank50 = source.SkipChocoboRacingAtRank50);
                    ImGui.SameLine();
                    UiGui.TextDisabled("(?)");
                    if (ImGui.IsItemHovered())
                        UiGui.SetTooltip("Checks the registered chocobo's rank before each race and opens the Gold Saucer racing tab if needed. Rank 50 stops the daily racing task before another queue.");
                    }

                    ImGui.Unindent();
                }
            }

            if (selectedAutomationId == AutomationCatalog.AlliedSociety)
            {
                var alliedSociety = cc.EnableAlliedSociety;
                if (UIConstants.Checkbox("Allied Society", ref alliedSociety))
                {
                    cc.EnableAlliedSociety = alliedSociety;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "AlliedSociety", "Allied Society",
                    (source, target) => target.EnableAlliedSociety = source.EnableAlliedSociety);
                if (DrawResetButton("AlliedSocietyState", cc.ResetAlliedSocietyState))
                    changed = true;
                if (ResetDetectionService.TaskIsCompleted(cc.AlliedSocietyLastCompleted, cc.AlliedSocietyNextReset))
                {
                    ImGui.SameLine();
                    UiGui.TextColored(UIConstants.Metadata, "Complete");
                }
                DrawDailyTaskHint(cc.AlliedSocietyLastCompleted, cc.AlliedSocietyNextReset,
                    "Runs Questionable Companion's Allied Society rotation for this current character only.");
                if (cc.EnableAlliedSociety)
                {
                    ImGui.Indent();
                    var gearsetSelection = cc.AlliedSocietyGearsetSelection;
                    if (UiGui.RadioButton("Current Job##AlliedSociety", gearsetSelection == AlliedSocietyGearsetSelection.CurrentJob))
                    {
                        cc.AlliedSocietyGearsetSelection = AlliedSocietyGearsetSelection.CurrentJob;
                        changed = true;
                    }
                    ImGui.SameLine();
                    if (UiGui.RadioButton("Saved Gearset##AlliedSociety", gearsetSelection == AlliedSocietyGearsetSelection.SavedGearset))
                    {
                        cc.AlliedSocietyGearsetSelection = AlliedSocietyGearsetSelection.SavedGearset;
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "AlliedSocietyGearsetSelection", "Allied Society gearset mode",
                        (source, target) => target.AlliedSocietyGearsetSelection = source.AlliedSocietyGearsetSelection);

                    if (cc.AlliedSocietyGearsetSelection == AlliedSocietyGearsetSelection.SavedGearset)
                    {
                        var gearsets = plugin.EquipmentAutomationRuntime.GetValidGearsets();
                        var selectedGearset = gearsets.FirstOrDefault(gearset => gearset.GearsetId == cc.AlliedSocietyGearsetId);
                        var preview = selectedGearset == null
                            ? $"Invalid gearset {cc.AlliedSocietyGearsetId}"
                            : FormatGearset(selectedGearset);
                        if (UIConstants.BeginCombo("Saved gearset", preview))
                        {
                            foreach (var gearset in gearsets.OrderBy(gearset => gearset.GearsetId))
                            {
                                var selected = gearset.GearsetId == cc.AlliedSocietyGearsetId;
                                if (UiGui.Selectable(FormatGearset(gearset), selected))
                                {
                                    cc.AlliedSocietyGearsetId = gearset.GearsetId;
                                    changed = true;
                                }
                                if (selected)
                                    ImGui.SetItemDefaultFocus();
                            }
                            if (gearsets.Count == 0)
                                UiGui.TextDisabled("No valid saved gearsets are available on the current character.");
                            ImGui.EndCombo();
                        }
                        DrawDefaultOverrideButton(isDefault, configManager, "AlliedSocietyGearsetId", "Allied Society saved gearset",
                            (source, target) => target.AlliedSocietyGearsetId = source.AlliedSocietyGearsetId);
                        if (selectedGearset == null)
                            UiGui.TextColored(UIConstants.Amber, "A valid saved gearset must be selected before this task can start.");
                    }

                    UiGui.TextDisabled("Questionable Companion must be loaded with its AlliedSocietyRotationService public contract available.");
                    ImGui.Unindent();
                }
            }

            if (selectedAutomationId == AutomationCatalog.LootGoblinMapGather)
            {
                var lootGoblinMapGather = cc.EnableLootGoblinMapGather;
                if (UIConstants.Checkbox(UIConstants.ConfigLabels.LootGoblinMapGather, ref lootGoblinMapGather))
                {
                    cc.EnableLootGoblinMapGather = lootGoblinMapGather;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "LootGoblinMapGather", UIConstants.ConfigLabels.LootGoblinMapGather,
                    (source, target) => target.EnableLootGoblinMapGather = source.EnableLootGoblinMapGather);
                if (DrawResetButton("LootGoblinMapGatherState", cc.ResetLootGoblinMapGatherState))
                    changed = true;
                if (ResetDetectionService.TaskIsCompleted(cc.LootGoblinMapGatherLastCompleted, cc.LootGoblinMapGatherNextReset))
                {
                    ImGui.SameLine();
                    UiGui.TextColored(UIConstants.Metadata, "Complete");
                }
                DrawDailyTaskHint(cc.LootGoblinMapGatherLastCompleted, cc.LootGoblinMapGatherNextReset, "Runs once per daily reset through LootGoblin IPC.");
                if (cc.EnableLootGoblinMapGather)
                {
                    ImGui.Indent();
                    if (DrawLootGoblinMapDropdown(cc))
                        changed = true;
                    DrawDefaultOverrideButton(isDefault, configManager, "LootGoblinMapGatherItemId", "LootGoblin map",
                        (source, target) => target.LootGoblinMapGatherItemId = source.LootGoblinMapGatherItemId);

                    var runAfterGather = cc.LootGoblinMapGatherRunAfterGather;
                    if (UIConstants.Checkbox("Run map after gather", ref runAfterGather))
                    {
                        cc.LootGoblinMapGatherRunAfterGather = runAfterGather;
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "LootGoblinMapGatherRunAfterGather", "Run map after gather",
                        (source, target) => target.LootGoblinMapGatherRunAfterGather = source.LootGoblinMapGatherRunAfterGather);

                    if (cc.LootGoblinMapGatherRunAfterGather && !IsSelectedLootGoblinMapSafe(cc))
                        UiGui.TextColored(UIConstants.Amber, "Warning: run-after is safest only for solo outdoor maps without dungeons.");

                    ImGui.Unindent();
                }
            }

        }

        if (BeginConfigurationSection(UIConstants.ConfigLabels.VariableTimeTasks, ConfigurationSection.VariableTime))
        {
            if (selectedAutomationId is AutomationCatalog.Beastmaster or AutomationCatalog.BeastmasterWeekly)
            {
                var weekly = selectedAutomationId == AutomationCatalog.BeastmasterWeekly;
                var taskEnabled = weekly ? cc.EnableBeastmasterWeekly : cc.EnableBeastmaster;
                if (UIConstants.Checkbox(weekly ? "Enable Beastmaster weeklies" : "Enable Beastmaster training", ref taskEnabled))
                {
                    if (weekly) cc.EnableBeastmasterWeekly = taskEnabled;
                    else cc.EnableBeastmaster = taskEnabled;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, selectedAutomationId + "Enabled", "Beastmaster scheduling",
                    (source, target) =>
                    {
                        if (weekly) target.EnableBeastmasterWeekly = source.EnableBeastmasterWeekly;
                        else target.EnableBeastmaster = source.EnableBeastmaster;
                    });

                var frequency = weekly ? cc.BeastmasterWeeklyFrequency : cc.BeastmasterFrequency;
                if (UIConstants.BeginCombo("Frequency##BeastmasterFrequency", frequency == BeastmasterTaskFrequency.EveryAR ? "Every AR" : frequency.ToString()))
                {
                    foreach (var option in Enum.GetValues<BeastmasterTaskFrequency>())
                    {
                        if (UiGui.Selectable(option == BeastmasterTaskFrequency.EveryAR ? "Every AR" : option.ToString(), option == frequency))
                        {
                            if (weekly)
                            {
                                cc.BeastmasterWeeklyFrequency = option;
                                cc.BeastmasterWeeklyLastCompleted = cc.BeastmasterWeeklyNextReset = DateTime.MinValue;
                            }
                            else
                            {
                                cc.BeastmasterFrequency = option;
                                cc.BeastmasterLastCompleted = cc.BeastmasterNextReset = DateTime.MinValue;
                            }
                            changed = true;
                        }
                    }
                    ImGui.EndCombo();
                }
                DrawDefaultOverrideButton(isDefault, configManager, selectedAutomationId + "Frequency", "Beastmaster frequency",
                    (source, target) =>
                    {
                        if (weekly && target.BeastmasterWeeklyFrequency != source.BeastmasterWeeklyFrequency)
                        {
                            target.BeastmasterWeeklyFrequency = source.BeastmasterWeeklyFrequency;
                            target.BeastmasterWeeklyLastCompleted = target.BeastmasterWeeklyNextReset = DateTime.MinValue;
                        }
                        else if (!weekly && target.BeastmasterFrequency != source.BeastmasterFrequency)
                        {
                            target.BeastmasterFrequency = source.BeastmasterFrequency;
                            target.BeastmasterLastCompleted = target.BeastmasterNextReset = DateTime.MinValue;
                        }
                    });
                UiGui.TextWrapped(weekly
                    ? "Completes missing eligible native Challenge Log objectives independently of ordinary training."
                    : "Runs the scheduled fixed-run or conditional training setup at normal VMX opportunities.");
                UiGui.TextWrapped("Configure the run setup and training targets in Beastmaster VMX Schedule.");
                if (UIConstants.Button("Open VMX Schedule##BeastmasterSettings"))
                    plugin.BeastmasterWindow.OpenSchedule(weekly);
            }

            if (selectedAutomationId == AutomationCatalog.RefillListings)
            {
                var refillListings = cc.EnableRefillFromListings;
                if (UIConstants.Checkbox("Refill from listings", ref refillListings))
                {
                    cc.EnableRefillFromListings = refillListings;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "RefillFromListings", "Refill from listings",
                    (source, target) => target.EnableRefillFromListings = source.EnableRefillFromListings);
                ImGui.SameLine();
                UiGui.TextDisabled("(?)");
                if (ImGui.IsItemHovered())
                    UiGui.SetTooltip("Withdraws current retainer market listings back into player inventory on the selected schedule. If RetainerList is not already open, runs the selected Lifestream route before looking for a Summoning Bell.");
                if (cc.EnableRefillFromListings)
                {
                    ImGui.Indent();

                    var withdrawGil = cc.RefillFromListingsWithdrawGil;
                    if (UIConstants.Checkbox("Enable AutoRetainer gil withdrawal for this character's retainers", ref withdrawGil))
                    {
                        cc.RefillFromListingsWithdrawGil = withdrawGil;
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "RefillFromListingsWithdrawGil", "Refill from listings gil withdrawal",
                        (source, target) => target.RefillFromListingsWithdrawGil = source.RefillFromListingsWithdrawGil);
                    DrawHelpMarker("Enables AutoRetainer's withdraw-gil setting for this character's retainers on login or plugin reload and when Refill Listings starts. Preserves each retainer's withdrawal percentage. Turning this off stops applying the setting; it does not undo AutoRetainer settings.");

                    UiGui.Text("Frequency:");
                    ImGui.SameLine();
                    var refillFrequency = cc.RefillFromListingsFrequency;
                    if (UiGui.RadioButton("AR##RefillListingsEveryAR", refillFrequency == RefillFromListingsFrequency.EveryAR))
                    {
                        cc.RefillFromListingsFrequency = RefillFromListingsFrequency.EveryAR;
                        changed = true;
                    }
                    ImGui.SameLine();
                    if (UiGui.RadioButton("Daily##RefillListingsDaily", refillFrequency == RefillFromListingsFrequency.Daily))
                    {
                        cc.RefillFromListingsFrequency = RefillFromListingsFrequency.Daily;
                        changed = true;
                    }
                    ImGui.SameLine();
                    if (UiGui.RadioButton("Weekly##RefillListingsWeekly", refillFrequency == RefillFromListingsFrequency.Weekly))
                    {
                        cc.RefillFromListingsFrequency = RefillFromListingsFrequency.Weekly;
                        changed = true;
                    }
                    ImGui.SameLine();
                    if (UiGui.RadioButton("Monthly##RefillListingsMonthly", refillFrequency == RefillFromListingsFrequency.Monthly))
                    {
                        cc.RefillFromListingsFrequency = RefillFromListingsFrequency.Monthly;
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "RefillFromListingsFrequency", "Refill from listings frequency",
                        (source, target) => target.RefillFromListingsFrequency = source.RefillFromListingsFrequency);

                    UiGui.Text("Selection:");
                    ImGui.SameLine();
                    var refillSelection = cc.RefillFromListingsSelectionMode;
                    if (UiGui.RadioButton("All##RefillListingsAll", refillSelection == RefillFromListingsSelectionMode.All))
                    {
                        cc.RefillFromListingsSelectionMode = RefillFromListingsSelectionMode.All;
                        changed = true;
                    }
                    ImGui.SameLine();
                    if (UiGui.RadioButton("Random##RefillListingsRandom", refillSelection == RefillFromListingsSelectionMode.Random))
                    {
                        cc.RefillFromListingsSelectionMode = RefillFromListingsSelectionMode.Random;
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "RefillFromListingsSelectionMode", "Refill from listings selection",
                        (source, target) => target.RefillFromListingsSelectionMode = source.RefillFromListingsSelectionMode);

                    UiGui.Text("Route:");
                    ImGui.SameLine();
                    var refillRoute = cc.RefillFromListingsRoute;
                    if (UiGui.RadioButton("Workshop (/li ws)##RefillListingsWorkshop", refillRoute == RefillFromListingsRoute.Workshop))
                    {
                        cc.RefillFromListingsRoute = RefillFromListingsRoute.Workshop;
                        changed = true;
                    }
                    ImGui.SameLine();
                    if (UiGui.RadioButton("Inn (/li inn)##RefillListingsInn", refillRoute == RefillFromListingsRoute.Inn))
                    {
                        cc.RefillFromListingsRoute = RefillFromListingsRoute.Inn;
                        changed = true;
                    }
                    ImGui.SameLine();
                    if (UiGui.RadioButton("Limsa (/li limsa)##RefillListingsLimsa", refillRoute == RefillFromListingsRoute.Limsa))
                    {
                        cc.RefillFromListingsRoute = RefillFromListingsRoute.Limsa;
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "RefillFromListingsRoute", "Refill from listings route",
                        (source, target) => target.RefillFromListingsRoute = source.RefillFromListingsRoute);

                    ImGui.SameLine();
                    UiGui.TextDisabled("(?)");
                    if (ImGui.IsItemHovered())
                        UiGui.SetTooltip("When RetainerList is closed, VERMAXION runs the selected /li route first, waits for it to settle, then finds and opens the route bell.");

                    var minFreeInventorySlots = Math.Clamp(cc.RefillFromListingsMinFreeInventorySlots, 10, 100);
                    if (minFreeInventorySlots != cc.RefillFromListingsMinFreeInventorySlots)
                    {
                        cc.RefillFromListingsMinFreeInventorySlots = minFreeInventorySlots;
                        changed = true;
                    }

                    UIConstants.SetNextItemWidth(GetCompactNumericInputWidth() * 1.5f);
                    if (UIConstants.InputInt("Minimum free inventory slots##RefillListingsMinFreeInventorySlots", ref minFreeInventorySlots, 1, 5))
                    {
                        cc.RefillFromListingsMinFreeInventorySlots = Math.Clamp(minFreeInventorySlots, 10, 100);
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "RefillFromListingsMinFreeInventorySlots", "Refill from listings minimum free inventory slots",
                        (source, target) => target.RefillFromListingsMinFreeInventorySlots = source.RefillFromListingsMinFreeInventorySlots);

                    DrawRefillFromListingsHint(cc);
                    if (DrawResetButton("RefillFromListingsState", cc.ResetRefillFromListingsState))
                        changed = true;

                    ImGui.Unindent();
                }
            }

            if (selectedAutomationId == AutomationCatalog.ReturnBeforeNag)
            {
                var returnBeforeNag = cc.EnableReturnBeforeNag;
                if (UIConstants.Checkbox("Return before nag your mom / dad", ref returnBeforeNag))
                {
                    cc.EnableReturnBeforeNag = returnBeforeNag;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "ReturnBeforeNag", "Return before nag your mom / dad",
                    (source, target) => target.EnableReturnBeforeNag = source.EnableReturnBeforeNag);
                if (cc.EnableReturnBeforeNag)
                {
                    ImGui.Indent();
                    var returnCommand = cc.ReturnBeforeNagCommand ?? string.Empty;
                    if (UIConstants.InputText("Return command##BeforeNag", ref returnCommand, 256))
                    {
                        cc.ReturnBeforeNagCommand = returnCommand;
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "ReturnBeforeNagCommand", "Return before mom / dad command",
                        (source, target) => target.ReturnBeforeNagCommand = source.ReturnBeforeNagCommand);
                    if (!cc.TryGetReturnBeforeNagCommand(out _))
                        UiGui.TextDisabled("Enter one nonempty slash command on a single line; mom / dad will not start with invalid input.");
                    UiGui.TextDisabled("Shared by mom and dad. Waits for travel and two seconds without movement before each new request.");
                    ImGui.Unindent();
                }
            }

            if (selectedAutomationId == AutomationCatalog.NagYourMom)
            {
                var nagYourMom = cc.EnableNagYourMom;
                if (UIConstants.Checkbox(UIConstants.ConfigLabels.NagYourMom, ref nagYourMom))
                {
                    cc.EnableNagYourMom = nagYourMom;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "NagYourMom", UIConstants.ConfigLabels.NagYourMom,
                    (source, target) => target.EnableNagYourMom = source.EnableNagYourMom);
                ImGui.SameLine();
                UiGui.TextDisabled("(?)");
                if (ImGui.IsItemHovered())
                    UiGui.SetTooltip(UIConstants.Tooltips.NagYourMom);
                if (DrawResetButton("NagYourMomDailyState", cc.ResetNagYourMomDailyState))
                    changed = true;
                if (cc.EnableNagYourMom)
                {
                    ImGui.Indent();

                    var momCasualCc = cc.EnableNagYourMomCasualCc;
                    if (UIConstants.Checkbox(UIConstants.ConfigLabels.NagYourMomCasualCc, ref momCasualCc))
                    {
                        cc.EnableNagYourMomCasualCc = momCasualCc;
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "NagYourMomCasualCc", UIConstants.ConfigLabels.NagYourMomCasualCc,
                        (source, target) => target.EnableNagYourMomCasualCc = source.EnableNagYourMomCasualCc);
                    if (cc.EnableNagYourMomCasualCc)
                    {
                        ImGui.Indent();
                        var momRunsPerDay = cc.NagYourMomRunsPerDay;
                        UIConstants.SetNextItemWidth(GetCompactNumericInputWidth() * 1.5f);
                        if (UIConstants.InputInt(UIConstants.ConfigLabels.NagYourMomRunsPerDay, ref momRunsPerDay))
                        {
                            cc.NagYourMomRunsPerDay = Math.Max(0, momRunsPerDay);
                            changed = !configManager.TrySaveAccount(configManager.SelectedAccountId);
                        }
                        DrawDefaultOverrideButton(isDefault, configManager, "NagYourMomRunsPerDay", UIConstants.ConfigLabels.NagYourMomRunsPerDay,
                            (source, target) => target.NagYourMomRunsPerDay = source.NagYourMomRunsPerDay);
                        UiGui.TextDisabled(UiText.F($"CC attempts today: {cc.NagYourMomAttemptsToday}/{cc.NagYourMomRunsPerDay}"));
                        ImGui.Unindent();
                    }

                    var momFrontline = cc.EnableNagYourMomFrontline;
                    ImGui.PushStyleColor(ImGuiCol.Text, UIConstants.Amber);
                    var frontlineChanged = UIConstants.Checkbox(UIConstants.ConfigLabels.NagYourMomFrontline, ref momFrontline);
                    ImGui.PopStyleColor();
                    if (frontlineChanged)
                    {
                        if (momFrontline)
                            RequestConfirmation("Enable Frontline?", string.Empty,
                                () =>
                                {
                                    cc.EnableNagYourMomFrontline = true;
                                    configManager.SaveSelectedAccount();
                                },
                                () => PvpEnableWarning(UIConstants.ConfigLabels.NagYourMomFrontline));
                        else
                        {
                            cc.EnableNagYourMomFrontline = false;
                            changed = true;
                        }
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "NagYourMomFrontline", UIConstants.ConfigLabels.NagYourMomFrontline,
                        (source, target) => target.EnableNagYourMomFrontline = source.EnableNagYourMomFrontline);
                    if (cc.EnableNagYourMomFrontline)
                    {
                        ImGui.Indent();
                        var frontlineRuns = cc.NagYourMomFrontlineRunsPerDay;
                        UIConstants.SetNextItemWidth(GetCompactNumericInputWidth() * 1.5f);
                        if (UIConstants.InputInt(UIConstants.ConfigLabels.NagYourMomFrontlineRunsPerDay, ref frontlineRuns))
                        {
                            cc.NagYourMomFrontlineRunsPerDay = Math.Max(0, frontlineRuns);
                            changed = !configManager.TrySaveAccount(configManager.SelectedAccountId);
                        }
                        DrawDefaultOverrideButton(isDefault, configManager, "NagYourMomFrontlineRunsPerDay", UIConstants.ConfigLabels.NagYourMomFrontlineRunsPerDay,
                            (source, target) => target.NagYourMomFrontlineRunsPerDay = source.NagYourMomFrontlineRunsPerDay);
                        UiGui.TextDisabled(UiText.F($"Frontline attempts today: {cc.NagYourMomFrontlineAttemptsToday}/{cc.NagYourMomFrontlineRunsPerDay}"));
                        ImGui.Unindent();
                    }

                    var momRivalWings = cc.EnableNagYourMomRivalWings;
                    ImGui.PushStyleColor(ImGuiCol.Text, UIConstants.Amber);
                    var rivalWingsChanged = UIConstants.Checkbox(UIConstants.ConfigLabels.NagYourMomRivalWings, ref momRivalWings);
                    ImGui.PopStyleColor();
                    if (rivalWingsChanged)
                    {
                        if (momRivalWings)
                            RequestConfirmation("Enable Rival Wings?", string.Empty,
                                () =>
                                {
                                    cc.EnableNagYourMomRivalWings = true;
                                    configManager.SaveSelectedAccount();
                                },
                                () => PvpEnableWarning(UIConstants.ConfigLabels.NagYourMomRivalWings));
                        else
                        {
                            cc.EnableNagYourMomRivalWings = false;
                            changed = true;
                        }
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "NagYourMomRivalWings", UIConstants.ConfigLabels.NagYourMomRivalWings,
                        (source, target) => target.EnableNagYourMomRivalWings = source.EnableNagYourMomRivalWings);
                    if (cc.EnableNagYourMomRivalWings)
                    {
                        ImGui.Indent();
                        var rivalWingsRuns = cc.NagYourMomRivalWingsRunsPerDay;
                        UIConstants.SetNextItemWidth(GetCompactNumericInputWidth() * 1.5f);
                        if (UIConstants.InputInt(UIConstants.ConfigLabels.NagYourMomRivalWingsRunsPerDay, ref rivalWingsRuns))
                        {
                            cc.NagYourMomRivalWingsRunsPerDay = Math.Max(0, rivalWingsRuns);
                            changed = !configManager.TrySaveAccount(configManager.SelectedAccountId);
                        }
                        DrawDefaultOverrideButton(isDefault, configManager, "NagYourMomRivalWingsRunsPerDay", UIConstants.ConfigLabels.NagYourMomRivalWingsRunsPerDay,
                            (source, target) => target.NagYourMomRivalWingsRunsPerDay = source.NagYourMomRivalWingsRunsPerDay);
                        UiGui.TextDisabled(UiText.F($"Rival Wings attempts today: {cc.NagYourMomRivalWingsAttemptsToday}/{cc.NagYourMomRivalWingsRunsPerDay}"));
                        ImGui.Unindent();
                    }

                    if (DrawJobCombo(UIConstants.ConfigLabels.NagYourMomJob, cc.NagYourMomJob, false, out var momJob))
                    {
                        cc.NagYourMomJob = momJob;
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "NagYourMomJob", UIConstants.ConfigLabels.NagYourMomJob,
                        (source, target) => target.NagYourMomJob = NormalizeJobAbbreviation(source.NagYourMomJob));

                    var localStart = cc.NagYourMomWindowStartLocal;
                    if (UIConstants.InputText(UIConstants.ConfigLabels.NagYourMomWindowStartLocal, ref localStart, 16))
                    {
                        cc.NagYourMomWindowStartLocal = localStart.Trim();
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "NagYourMomWindowStartLocal", UIConstants.ConfigLabels.NagYourMomWindowStartLocal,
                        (source, target) => target.NagYourMomWindowStartLocal = source.NagYourMomWindowStartLocal);

                    var localEnd = cc.NagYourMomWindowEndLocal;
                    if (UIConstants.InputText(UIConstants.ConfigLabels.NagYourMomWindowEndLocal, ref localEnd, 16))
                    {
                        cc.NagYourMomWindowEndLocal = localEnd.Trim();
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "NagYourMomWindowEndLocal", UIConstants.ConfigLabels.NagYourMomWindowEndLocal,
                        (source, target) => target.NagYourMomWindowEndLocal = source.NagYourMomWindowEndLocal);

                    var stopAt25 = cc.NagYourMomStopAtSeriesRank25;
                    if (UIConstants.Checkbox(UIConstants.ConfigLabels.NagYourMomStopAtSeriesRank25, ref stopAt25))
                    {
                        cc.NagYourMomStopAtSeriesRank25 = stopAt25;
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "NagYourMomStopAtSeriesRank25", UIConstants.ConfigLabels.NagYourMomStopAtSeriesRank25,
                        (source, target) => target.NagYourMomStopAtSeriesRank25 = source.NagYourMomStopAtSeriesRank25);

                    UiGui.TextDisabled(UiText.F("Engine status: {0}", UiText.T(plugin.Engine.NagYourMomStatusText)));
                    UiGui.TextWrapped("AR-only task. VERMAXION evaluates this during the normal post-process pass, checks the local machine time window, then asks mom for due routes in order: CC, Frontline, Rival Wings.");
                    ImGui.Unindent();
                }
            }

            if (selectedAutomationId == AutomationCatalog.NagYourDad)
            {
                var nagYourDad = cc.EnableNagYourDad;
                if (UIConstants.Checkbox(UIConstants.ConfigLabels.NagYourDad, ref nagYourDad))
                {
                    cc.EnableNagYourDad = nagYourDad;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "NagYourDad", UIConstants.ConfigLabels.NagYourDad,
                    (source, target) => target.EnableNagYourDad = source.EnableNagYourDad);
                ImGui.SameLine();
                UiGui.TextDisabled("(?)");
                if (ImGui.IsItemHovered())
                    UiGui.SetTooltip(UIConstants.Tooltips.NagYourDad);
                if (cc.EnableNagYourDad)
                {
                    ImGui.Indent();
                    DrawDadSelectionSelector(cc, ref changed);
                    DrawDefaultOverrideButton(isDefault, configManager, "NagYourDadSelection", "DAD preset or schedule",
                        (source, target) =>
                        {
                            target.NagYourDadSelectionKind = source.NagYourDadSelectionKind;
                            target.NagYourDadSelectionId = source.NagYourDadSelectionId;
                            target.NagYourDadSelectionDisplayName = source.NagYourDadSelectionDisplayName;
                        });
                    var dadStatus = plugin.DadIPCClient.GetStatus();
                    UiGui.TextDisabled(UiText.F($"DAD IPC: {UiText.T(plugin.DadIPCClient.IsReady() ? "Ready" : "Unavailable")} | launch: {UiText.T(dadStatus.Status.ToString())}"));
                    UiGui.TextWrapped(UiText.F("DAD status: {0}", UiText.T(dadStatus.Summary)));
                    UiGui.TextDisabled(UiText.F("VERMAXION status: {0}", UiText.T(plugin.Engine.NagYourDadStatusText)));
                    UiGui.TextWrapped("VERMAXION launches the selected saved DAD preset through the scheduler path, or the selected DAD schedule through its exact schedule run path.");
                    ImGui.Unindent();
                }
                if (ShouldDrawLegacyDadTaskBuilder())
                {
                    ImGui.Indent();

                    UiGui.TextWrapped("Dungeon count tells dad how many times to run the selected Duty Finder duty.");
                    var dadDungeonCount = cc.NagYourDadDungeonCount;
                    UIConstants.SetNextItemWidth(GetCompactNumericInputWidth() * 1.5f);
                    if (UIConstants.InputInt(UIConstants.ConfigLabels.NagYourDadDungeonCount, ref dadDungeonCount))
                    {
                        cc.NagYourDadDungeonCount = Math.Max(0, dadDungeonCount);
                        changed = true;
                        configManager.SaveSelectedAccount();
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "NagYourDadDungeonCount", UIConstants.ConfigLabels.NagYourDadDungeonCount,
                        (source, target) => target.NagYourDadDungeonCount = source.NagYourDadDungeonCount);

                    UiGui.TextWrapped("Dungeon frequency controls when dad should queue the selected duty from AR-triggered VERMAXION runs.");
                    var dadDungeonFrequencyIndex = DadRunRequestOptions.GetFrequencyIndex(cc.NagYourDadDungeonFrequency);
                    if (UIConstants.Combo(UIConstants.ConfigLabels.NagYourDadDungeonFrequency, ref dadDungeonFrequencyIndex, DadRunRequestOptions.DungeonFrequencies, DadRunRequestOptions.DungeonFrequencies.Length))
                    {
                        cc.NagYourDadDungeonFrequency = DadRunRequestOptions.DungeonFrequencies[dadDungeonFrequencyIndex];
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "NagYourDadDungeonFrequency", UIConstants.ConfigLabels.NagYourDadDungeonFrequency,
                        (source, target) => target.NagYourDadDungeonFrequency = DadRunRequestOptions.NormalizeFrequency(source.NagYourDadDungeonFrequency));

                    UiGui.TextWrapped("Dungeon is the Duty Finder duty dad should run. Search by name or row id.");
                    DrawDadDutySelector(cc, ref changed);
                    DrawDefaultOverrideButton(isDefault, configManager, "NagYourDadDungeonName", UIConstants.ConfigLabels.NagYourDadDungeonName,
                        (source, target) =>
                        {
                            target.NagYourDadDungeonContentFinderConditionId = source.NagYourDadDungeonContentFinderConditionId;
                            target.NagYourDadDungeonName = source.NagYourDadDungeonName;
                        });

                    UiGui.TextWrapped("Dungeon job is the job hint dad should use. Leave blank for current job.");
                    if (DrawJobCombo(UIConstants.ConfigLabels.NagYourDadDungeonJob, cc.NagYourDadDungeonJob, true, out var dadDungeonJob))
                    {
                        cc.NagYourDadDungeonJob = dadDungeonJob;
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "NagYourDadDungeonJob", UIConstants.ConfigLabels.NagYourDadDungeonJob,
                        (source, target) => target.NagYourDadDungeonJob = NormalizeJobAbbreviation(source.NagYourDadDungeonJob));

                    UiGui.TextWrapped("dad will prefer Trust when available, then fall back to Duty Support when Trust is not possible.");
                    UiGui.TextDisabled("Execution preference: Trust, then Duty Support");

                    UiGui.TextWrapped("LAN Party queue mode tells dad to use DadLanPartyModule with the selected LAN Party-style preset for premade duty routing.");
                    var dadQueueViaLanParty = cc.NagYourDadQueueViaLanParty;
                    if (UIConstants.Checkbox(UIConstants.ConfigLabels.NagYourDadQueueViaLanParty, ref dadQueueViaLanParty))
                    {
                        cc.NagYourDadQueueViaLanParty = dadQueueViaLanParty;
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "NagYourDadQueueViaLanParty", UIConstants.ConfigLabels.NagYourDadQueueViaLanParty,
                        (source, target) => target.NagYourDadQueueViaLanParty = source.NagYourDadQueueViaLanParty);
                    if (cc.NagYourDadQueueViaLanParty)
                    {
                        ImGui.Indent();
                        UiGui.TextWrapped("LAN Party preset is the Dad-provided preset consumed by DadLanPartyModule for this dungeon queue path.");
                        DrawDadLanPartyPresetSelector(cc, ref changed);
                        DrawDefaultOverrideButton(isDefault, configManager, "NagYourDadLanPartyPreset", UIConstants.ConfigLabels.NagYourDadLanPartyPreset,
                            (source, target) => target.NagYourDadLanPartyPreset = source.NagYourDadLanPartyPreset);
                        ImGui.Unindent();
                    }

                    UiGui.TextWrapped("Unsynced is a dad hint for duties that cannot use Trust or Duty Support.");
                    var dadDungeonUnsynced = cc.NagYourDadDungeonUnsynced;
                    if (UIConstants.Checkbox(UIConstants.ConfigLabels.NagYourDadDungeonUnsynced, ref dadDungeonUnsynced))
                    {
                        cc.NagYourDadDungeonUnsynced = dadDungeonUnsynced;
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "NagYourDadDungeonUnsynced", UIConstants.ConfigLabels.NagYourDadDungeonUnsynced,
                        (source, target) => target.NagYourDadDungeonUnsynced = source.NagYourDadDungeonUnsynced);

                    UiGui.TextWrapped("Daily MSQ asks dad to run DadLanPartyModule against the configured LAN Party-style preset.");
                    var dadDailyMsq = cc.NagYourDadDailyMsq;
                    if (UIConstants.Checkbox(UIConstants.ConfigLabels.NagYourDadDailyMsq, ref dadDailyMsq))
                    {
                        cc.NagYourDadDailyMsq = dadDailyMsq;
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "NagYourDadDailyMsq", UIConstants.ConfigLabels.NagYourDadDailyMsq,
                        (source, target) => target.NagYourDadDailyMsq = source.NagYourDadDailyMsq);
                    if (cc.NagYourDadDailyMsq)
                    {
                        ImGui.Indent();
                        if (cc.NagYourDadQueueViaLanParty)
                        {
                            UiGui.TextDisabled(UiText.F($"Uses LAN Party preset selected above: {cc.NagYourDadLanPartyPreset}"));
                        }
                        else
                        {
                            UiGui.TextWrapped("LAN Party preset is the Dad-provided preset for DadLanPartyModule Daily MSQ routing.");
                            DrawDadLanPartyPresetSelector(cc, ref changed);
                            DrawDefaultOverrideButton(isDefault, configManager, "NagYourDadLanPartyPresetDailyMsq", UIConstants.ConfigLabels.NagYourDadLanPartyPreset,
                                (source, target) => target.NagYourDadLanPartyPreset = source.NagYourDadLanPartyPreset);
                        }
                        ImGui.Unindent();
                    }

                    UiGui.TextWrapped("Commendation attempts tells dad how many commendation-focused runs to attempt.");
                    var dadCommendationAttempts = cc.NagYourDadCommendationAttempts;
                    UIConstants.SetNextItemWidth(GetCompactNumericInputWidth() * 1.5f);
                    if (UIConstants.InputInt(UIConstants.ConfigLabels.NagYourDadCommendationAttempts, ref dadCommendationAttempts))
                    {
                        cc.NagYourDadCommendationAttempts = Math.Max(0, dadCommendationAttempts);
                        changed = true;
                        configManager.SaveSelectedAccount();
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "NagYourDadCommendationAttempts", UIConstants.ConfigLabels.NagYourDadCommendationAttempts,
                        (source, target) => target.NagYourDadCommendationAttempts = source.NagYourDadCommendationAttempts);

                    UiGui.TextWrapped("Astrope attempts tells dad how many Astrope commendation attempts to schedule inside the local time window.");
                    var dadAstropeAttempts = cc.NagYourDadAstropeAttempts;
                    UIConstants.SetNextItemWidth(GetCompactNumericInputWidth() * 1.5f);
                    if (UIConstants.InputInt(UIConstants.ConfigLabels.NagYourDadAstropeAttempts, ref dadAstropeAttempts))
                    {
                        cc.NagYourDadAstropeAttempts = Math.Max(0, dadAstropeAttempts);
                        changed = true;
                        configManager.SaveSelectedAccount();
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "NagYourDadAstropeAttempts", UIConstants.ConfigLabels.NagYourDadAstropeAttempts,
                        (source, target) => target.NagYourDadAstropeAttempts = source.NagYourDadAstropeAttempts);

                    UiGui.TextWrapped("Astrope local start is the first local machine time dad may run Astrope attempts.");
                    var dadWindowStart = cc.NagYourDadWindowStartLocal;
                    if (UIConstants.InputText(UIConstants.ConfigLabels.NagYourDadWindowStartLocal, ref dadWindowStart, 16))
                    {
                        cc.NagYourDadWindowStartLocal = dadWindowStart.Trim();
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "NagYourDadWindowStartLocal", UIConstants.ConfigLabels.NagYourDadWindowStartLocal,
                        (source, target) => target.NagYourDadWindowStartLocal = source.NagYourDadWindowStartLocal);

                    UiGui.TextWrapped("Astrope local end is the last local machine time dad may run Astrope attempts.");
                    var dadWindowEnd = cc.NagYourDadWindowEndLocal;
                    if (UIConstants.InputText(UIConstants.ConfigLabels.NagYourDadWindowEndLocal, ref dadWindowEnd, 16))
                    {
                        cc.NagYourDadWindowEndLocal = dadWindowEnd.Trim();
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "NagYourDadWindowEndLocal", UIConstants.ConfigLabels.NagYourDadWindowEndLocal,
                        (source, target) => target.NagYourDadWindowEndLocal = source.NagYourDadWindowEndLocal);

                    UiGui.TextDisabled(UiText.F("Engine status: {0}", UiText.T(plugin.Engine.NagYourDadStatusText)));
                    UiGui.TextWrapped("AR-only task. VERMAXION builds one combined dad payload from the configured dungeon, MSQ, commendation, and Astrope asks. Dad then owns cross-account orchestration. If dad is unavailable or rejects the payload, VERMAXION moves on and retries on the next AR pass.");
                    ImGui.Unindent();
                }
            }

        }

        if (BeginConfigurationSection(UIConstants.ConfigLabels.WipTasks, ConfigurationSection.Wip))
        {
            if (selectedAutomationId == AutomationCatalog.IslandSanctuary)
            {
                changed |= IslandSanctuaryView.DrawSettings(cc);
                DrawDefaultOverrideButton(isDefault, configManager, "IslandSanctuary", "Island Sanctuary",
                    (source, target) =>
                    {
                        target.EnableIslandSanctuary = source.EnableIslandSanctuary;
                        target.IslandSanctuary = source.IslandSanctuary.Clone();
                    });
                if (UIConstants.Button("Open Island Sanctuary##Settings")) plugin.IslandSanctuaryWindow.Open(settings: true);
                UiGui.TextWrapped(IslandSanctuaryView.Unavailable);
            }
            if (selectedAutomationId == AutomationCatalog.EvercoldAdventurerActivity)
            {
                var evercoldActivity = cc.EnableEvercoldAdventurerActivity;
                if (UIConstants.Checkbox("Adventurer Activity (Evercold) [WIP]", ref evercoldActivity))
                {
                    cc.EnableEvercoldAdventurerActivity = evercoldActivity;
                    changed = true;
                }
                DrawDefaultOverrideButton(isDefault, configManager, "EvercoldAdventurerActivity", "Adventurer Activity (Evercold)",
                    (source, target) => target.EnableEvercoldAdventurerActivity = source.EnableEvercoldAdventurerActivity);
                if (cc.EnableEvercoldAdventurerActivity)
                {
                    ImGui.Indent();

                    var currentPoints = cc.EvercoldAdventurerActivityCurrentPoints;
                    UIConstants.SetNextItemWidth(GetCompactNumericInputWidth() * 2f);
                    if (UIConstants.InputInt("Current points", ref currentPoints))
                    {
                        cc.EvercoldAdventurerActivityCurrentPoints = Math.Max(0, currentPoints);
                        if (cc.EvercoldAdventurerActivityTargetPoints > 0)
                            cc.EvercoldAdventurerActivityCurrentPoints = Math.Min(cc.EvercoldAdventurerActivityCurrentPoints, cc.EvercoldAdventurerActivityTargetPoints);
                        changed = true;
                    }

                    var targetPoints = cc.EvercoldAdventurerActivityTargetPoints;
                    UIConstants.SetNextItemWidth(GetCompactNumericInputWidth() * 2f);
                    if (UIConstants.InputInt("Point cap", ref targetPoints))
                    {
                        cc.EvercoldAdventurerActivityTargetPoints = Math.Max(0, targetPoints);
                        if (cc.EvercoldAdventurerActivityTargetPoints > 0)
                            cc.EvercoldAdventurerActivityCurrentPoints = Math.Min(cc.EvercoldAdventurerActivityCurrentPoints, cc.EvercoldAdventurerActivityTargetPoints);
                        changed = true;
                    }
                    DrawDefaultOverrideButton(isDefault, configManager, "EvercoldAdventurerActivityTargetPoints", "Evercold point cap",
                        (source, target) => target.EvercoldAdventurerActivityTargetPoints = source.EvercoldAdventurerActivityTargetPoints);

                    var evercoldDone = cc.EvercoldAdventurerActivityCompleted;
                    if (UIConstants.Checkbox("Done##EvercoldActivityDone", ref evercoldDone))
                    {
                        cc.EvercoldAdventurerActivityCompleted = evercoldDone;
                        changed = true;
                    }
                    if (DrawResetButton("EvercoldAdventurerActivityState", cc.ResetEvercoldAdventurerActivityState))
                        changed = true;

                    UiGui.TextDisabled("Config-only WIP entry. Automation will stop at the point cap when real Evercold logic is added.");
                    ImGui.Unindent();
                }
            }

        }

        ImGui.Spacing();
        ImGui.Separator();

        if (UIConstants.CollapsingHeading("Profile actions & saved task state"))
        {
            // Reset buttons
            if (UIConstants.Button("Reset Weekly Section"))
            {
                RequestTaskStateReset("weekly task state", charKey, cc.ResetWeeklySectionState);
            }
            UIConstants.SameLineIfFits("Reset Daily Section");
            if (UIConstants.Button("Reset Daily Section"))
            {
                RequestTaskStateReset("daily task state", charKey, cc.ResetDailySectionState);
            }
            if (UIConstants.Button("Reset All Character Task State"))
            {
                RequestTaskStateReset("all saved task state", charKey, cc.ResetAllTaskState);
            }

            ImGui.Spacing();

            // Apply Default to All button (only visible when editing default config)
            if (isDefault)
            {
                var account = configManager.GetSelectedAccount();
                var differing = account?.Characters.Values.Count(character =>
                    !SettingsMatchDefault(account.DefaultConfig, character)) ?? 0;
                if (UIConstants.Button($"Apply Default Settings to ALL Characters ({differing})", new Vector2(-1, 30)))
                {
                    var count = RunConfigMutationWithTargetPause(
                        configManager.ApplyDefaultToAllCharacters,
                        "all default settings applied to all characters");
                    Plugin.Log.Information($"[Config] Applied default settings to {count} characters");
                    Plugin.ChatGui.Print($"[Vermaxion] Default settings applied to {count} characters.");
                }
                UiGui.TextDisabled("Copies all toggles and values from Default to every character. Preserves completion flags.");
            }
        }

        if (changed)
            configManager.SaveSelectedAccount();
    }

    private void DrawMarketboardSettings()
    {
        using var settingRows = UIConstants.PushSettingsRows();
        var manager = plugin.ConfigManager;
        if (manager.GetSelectedAccount() == null)
        { UiGui.TextWrapped("Select an account to edit marketboard settings."); return; }
        var settings = manager.GetSelectedConfig().ChocoboStablesSettings;
        UiGui.TextWrapped("Purchasing settings for the account and profile shown above.");
        ImGui.Separator();
        var enabled = settings.BuyOnionFromMarketboard;
        var changed = false;
        if (UIConstants.Checkbox("Buy a Thavnairian Onion when needed (Emptor)", ref enabled))
        { settings.BuyOnionFromMarketboard = enabled; changed = true; }
        var unitLimit = settings.OnionMaxUnitPrice;
        if (UIConstants.InputInt("Maximum onion unit price (gil)", ref unitLimit))
        { settings.OnionMaxUnitPrice = Math.Max(0, unitLimit); changed = true; }
        var budget = settings.OnionGilBudget;
        if (UIConstants.InputInt("Total gil limit per onion purchase (including tax)", ref budget))
        { settings.OnionGilBudget = Math.Max(0, budget); changed = true; }
        UiGui.TextWrapped("Buys one onion on the current world only when your own rank 10-19 stabled chocobo is capped and no onion is in inventory. Both limits must be positive. Requires Emptor API 5; using the onion remains manual. When buying is disabled, the existing free quest-reward acquisition remains available.");
        if (changed) manager.SaveSelectedAccount();
    }

    private bool DrawChocoboStablesSettings(Models.CharacterConfig cc, bool currentCharacter)
    {
        var changed = false;
        var enabled = cc.EnableChocoboStables;
        if (UIConstants.Checkbox("Chocobo Stables", ref enabled)) { cc.EnableChocoboStables = enabled; changed = true; }
        ImGui.Indent();
        var settings = cc.ChocoboStablesSettings;
        static string DestinationLabel(Models.StableDestination value) => value switch
        {
            Models.StableDestination.SharedEstate1 => "Shared Estate 1",
            Models.StableDestination.SharedEstate2 => "Shared Estate 2",
            Models.StableDestination.SharedEstate3 => "Shared Estate 3",
            Models.StableDestination.PersonalEstate => "Personal Estate",
            Models.StableDestination.Apartment => "Apartment",
            _ => "FC Estate",
        };
        if (UIConstants.BeginCombo("Stable destination", DestinationLabel(settings.Destination)))
        {
            foreach (var value in Enum.GetValues<Models.StableDestination>())
                if (UiGui.Selectable(DestinationLabel(value), value == settings.Destination))
                {
                    settings.Destination = value; settings.OtherOwner = settings.OtherChocobo = string.Empty;
                    cc.ChocoboStablesNextTrainingUtc = DateTime.MinValue; changed = true;
                }
            ImGui.EndCombo();
        }
        if (currentCharacter)
        {
            var fc = ChocoboStablesService.HasFreeCompany();
            UiGui.TextDisabled(fc == true ? "FC membership: member" : fc == false ? "FC membership: no FC" : "FC membership: unavailable");
        }
        static string TargetLabel(Models.StableTarget value) => value switch
        {
            Models.StableTarget.AllTrainable => "All trainable",
            Models.StableTarget.SpecificOther => "Specific other chocobo",
            _ => "Own chocobo",
        };
        if (UIConstants.BeginCombo("Chocobo to train", TargetLabel(settings.Target)))
        {
            foreach (var target in Enum.GetValues<Models.StableTarget>())
                if (UiGui.Selectable(TargetLabel(target), settings.Target == target))
                { settings.Target = target; cc.ChocoboStablesNextTrainingUtc = DateTime.MinValue; changed = true; }
            ImGui.EndCombo();
        }
        if (settings.Target == Models.StableTarget.AllTrainable)
            UiGui.TextWrapped("Train each ready, uncapped bird below rank 20 in this stable once. Uses inventory roots; stops on missing stock or uncertain results. Counts are temporary. Onion progression is separate.");
        var clean = settings.CleanStable;
        if (UIConstants.Checkbox("Clean stable when needed", ref clean)) { settings.CleanStable = clean; changed = true; }
        if (currentCharacter)
        {
            var service = plugin.ChocoboStablesService;
            var blocker = service.GetStartBlockedReason(settings, true);
            ImGui.BeginDisabled(IsEquipmentAutomationBusy() || plugin.Engine.IsRunning || blocker != null);
            if (UIConstants.Button("Scan selected stable##StableRoster")) plugin.Engine.ManualStartChocoboStables(true);
            ImGui.EndDisabled();
            if (blocker != null) UiGui.TextWrapped(blocker);
            var roster = service.GetRoster(settings.Destination);
            if (settings.Target == Models.StableTarget.SpecificOther)
            {
                var preview = string.IsNullOrEmpty(settings.OtherChocobo) ? "Scan first, then select a chocobo" : $"{settings.OtherChocobo} ({settings.OtherOwner})";
                if (UIConstants.BeginCombo("Scanned other chocobo", preview))
                {
                    var index = 0;
                    foreach (var bird in roster.Where(b => b.Owner != Plugin.ObjectTable.LocalPlayer?.Name.TextValue))
                    {
                        if (UiGui.Selectable($"{bird.Name} ({bird.Owner}) - {bird.Progression}; {bird.Training}##StableBird{index++}", bird.Matches(settings.OtherOwner, settings.OtherChocobo)))
                        {
                            settings.OtherOwner = bird.Owner; settings.OtherChocobo = bird.Name;
                            cc.ChocoboStablesNextTrainingUtc = DateTime.MinValue; changed = true;
                        }
                    }
                    ImGui.EndCombo();
                }
            }
            UiGui.TextWrapped(service.StatusText);
            UiGui.TextDisabled(UiText.F($"Cleanliness: {UiText.T(service.Cleanliness.ToString())}; Krakka Root: {service.FeedStock}; Brooms: {service.BroomStock}; Onions: {service.OnionStock}"));
            foreach (var bird in roster)
                UiGui.TextWrapped(UiText.F($"{bird.Name} ({bird.Owner}): {bird.Progression}; training {bird.Training}"));
        }
        else UiGui.TextDisabled("Load this character to scan its selected estate and select another chocobo.");
        UiGui.TextWrapped("Runs through configured AutoRetainer phases, the enabled account timer, or manual actions. Idle alone does not start a run.");
        UiGui.TextWrapped("Training uses one inventory Krakka Root (8165) per bird; optional cleaning uses a Magicked Stable Broom (8168). Missing brooms do not stop training.");
        if (settings.Target == Models.StableTarget.OwnChocobo)
        {
            UiGui.TextWrapped("Buys one onion on the current world only when your own rank 10-19 stabled chocobo is capped and no onion is in inventory. Both limits must be positive. Requires Emptor API 5; using the onion remains manual. When buying is disabled, the existing free quest-reward acquisition remains available.");
            UiGui.TextWrapped("Onion acquisition uses the Marketboard settings or unfinished free quest rewards. Free quests require Wiggly Quest, the right job and level, MSQ progress and supported routes.");
        }
        ImGui.Unindent();
        return changed;
    }

    private static bool DrawCustomDeliveriesSettings(CustomDeliveriesSettings settings)
    {
        var changed = false;
        string PolicyLabel(DeliveryNpcPolicy policy) => policy == DeliveryNpcPolicy.BonusesOnly ? "Bonuses only" : "Closest to 150";
        if (UIConstants.BeginCombo("NPC policy##CustomDeliveries", PolicyLabel(settings.NpcPolicy)))
        {
            foreach (var policy in Enum.GetValues<DeliveryNpcPolicy>())
                if (UiGui.Selectable(PolicyLabel(policy), settings.NpcPolicy == policy))
                {
                    settings.NpcPolicy = policy;
                    changed = true;
                }
            ImGui.EndCombo();
        }
        UiGui.TextWrapped(settings.NpcPolicy == DeliveryNpcPolicy.ClosestTo150
            ? "Uses verified achievement progress below 150, preferring the closest NPC and stopping at 150. Unknown progress stays excluded."
            : "Uses only delivery types that offer a bonus. Non-bonus routes are excluded.");

        UiGui.Text("Allowed delivery types");
        foreach (var type in new[] { DeliveryTypes.Crafting, DeliveryTypes.Mining, DeliveryTypes.Botany, DeliveryTypes.Fishing })
        {
            var allowed = settings.AllowedTypes.HasFlag(type);
            if (UIConstants.Checkbox($"{type}##DeliveryType", ref allowed))
            {
                settings.AllowedTypes = allowed ? settings.AllowedTypes | type : settings.AllowedTypes & ~type;
                changed = true;
            }
            if (type != DeliveryTypes.Fishing) ImGui.SameLine();
        }
        UiGui.TextDisabled("Equal routes prefer crafting, mining, botany, then fishing.");

        UiGui.Text("Eligible crafting jobs");
        for (uint jobId = 8; jobId <= 15; jobId++)
        {
            var job = Plugin.DataManager.GetExcelSheet<ClassJob>().GetRow(jobId);
            var selected = settings.EligibleCraftJobs.Contains(jobId);
            if (UIConstants.Checkbox($"{job.Abbreviation.ExtractText()}##DeliveryJob{jobId}", ref selected))
            {
                if (selected) settings.EligibleCraftJobs.Add(jobId); else settings.EligibleCraftJobs.Remove(jobId);
                changed = true;
            }
            if (jobId != 11 && jobId != 15) ImGui.SameLine();
        }
        if (UIConstants.BeginCombo("Crafting job selection##CustomDeliveries", settings.CraftJobType.ToString()))
        {
            foreach (var choice in Enum.GetValues<DeliveryJobChoice>())
                if (UiGui.Selectable(choice.ToString(), settings.CraftJobType == choice))
                {
                    settings.CraftJobType = choice;
                    changed = true;
                }
            ImGui.EndCombo();
        }
        if (settings.CraftJobType == DeliveryJobChoice.Specific &&
            UIConstants.BeginCombo("Preferred crafting job##CustomDeliveries", Plugin.DataManager.GetExcelSheet<ClassJob>().GetRow(settings.SelectedCraftJob).Abbreviation.ExtractText()))
        {
            for (uint jobId = 8; jobId <= 15; jobId++)
            {
                var job = Plugin.DataManager.GetExcelSheet<ClassJob>().GetRow(jobId);
                if (UiGui.Selectable(job.Name.ExtractText(), settings.SelectedCraftJob == jobId))
                {
                    settings.SelectedCraftJob = jobId;
                    changed = true;
                }
            }
            ImGui.EndCombo();
        }

        UiGui.Text("Eligible gathering jobs");
        foreach (uint jobId in new uint[] { 16, 17 })
        {
            var selected = settings.EligibleGatherJobs.Contains(jobId);
            if (UIConstants.Checkbox($"{Plugin.DataManager.GetExcelSheet<ClassJob>().GetRow(jobId).Name.ExtractText()}##DeliveryJob{jobId}", ref selected))
            {
                if (selected) settings.EligibleGatherJobs.Add(jobId); else settings.EligibleGatherJobs.Remove(jobId);
                changed = true;
            }
            if (jobId == 16) ImGui.SameLine();
        }
        if (UIConstants.BeginCombo("Preferred gathering job##CustomDeliveries", Plugin.DataManager.GetExcelSheet<ClassJob>().GetRow(settings.SelectedGatherJob).Name.ExtractText()))
        {
            foreach (uint jobId in new uint[] { 16, 17 })
                if (UiGui.Selectable(Plugin.DataManager.GetExcelSheet<ClassJob>().GetRow(jobId).Name.ExtractText(), settings.SelectedGatherJob == jobId))
                {
                    settings.SelectedGatherJob = jobId;
                    changed = true;
                }
            ImGui.EndCombo();
        }

        var baitId = (int)Math.Min(settings.FishingBaitId, int.MaxValue);
        UIConstants.SetNextItemWidth(GetCompactNumericInputWidth() * 2f);
        if (UIConstants.InputInt("Fishing bait item ID##CustomDeliveries", ref baitId))
        {
            settings.FishingBaitId = (uint)Math.Max(0, baitId);
            changed = true;
        }
        changed |= UIConstants.InputText("AutoHook preset##CustomDeliveries", ref settings.FishingPresetName, 128);
        UiGui.TextWrapped("Default bait: Versatile Lure (29717). Entering 0 resets to 29717. A blank preset creates an AutoHook preset for the requested collectible; a named preset uses your existing setup. Fishing requires an eligible fisher gearset, bait and a valid fishing position.");
        changed |= UIConstants.Checkbox("Fetch achievement progress automatically##CustomDeliveries", ref settings.AutoFetchAchievements);
        changed |= UIConstants.Checkbox("Show overview when deliveries are incomplete##CustomDeliveries", ref settings.AutoShowIfIncomplete);
        changed |= UIConstants.Checkbox("Show delivery debug details##CustomDeliveries", ref settings.ShowDebugUI);
        return changed;
    }

    private void DrawDadSelectionSelector(CharacterConfig cc, ref bool changed)
    {
        var catalog = plugin.DadIPCClient.GetSelectionCatalog();
        var all = catalog.Presets.Concat(catalog.Schedules).ToList();
        var selected = all.FirstOrDefault(item =>
            item.Kind == cc.NagYourDadSelectionKind &&
            string.Equals(item.Id, cc.NagYourDadSelectionId, StringComparison.OrdinalIgnoreCase));
        var fallback = string.IsNullOrWhiteSpace(cc.NagYourDadSelectionDisplayName)
            ? string.IsNullOrWhiteSpace(cc.NagYourDadSelectionId)
                ? "Select DAD preset or schedule"
                : cc.NagYourDadSelectionId
            : cc.NagYourDadSelectionDisplayName;
        var preview = selected == null
            ? cc.NagYourDadSelectionKind == DadSelectionKind.None ? fallback : $"{cc.NagYourDadSelectionKind}: {fallback}"
            : $"{selected.Kind}: {selected.DisplayName}";

        UIConstants.SetNextItemWidth(460f * UIConstants.Scale);
        if (UIConstants.BeginCombo("DAD Preset or Schedule", preview))
        {
            if (UiGui.Selectable("None", cc.NagYourDadSelectionKind == DadSelectionKind.None))
            {
                cc.NagYourDadSelectionKind = DadSelectionKind.None;
                cc.NagYourDadSelectionId = string.Empty;
                cc.NagYourDadSelectionDisplayName = string.Empty;
                changed = true;
            }

            DrawDadSelectionGroup("Presets", catalog.Presets, cc, ref changed);
            DrawDadSelectionGroup("Schedules", catalog.Schedules, cc, ref changed);
            ImGui.EndCombo();
        }

        if (!catalog.Available)
            UiGui.TextDisabled(catalog.Summary);
        else if (selected == null && cc.NagYourDadSelectionKind != DadSelectionKind.None)
            UiGui.TextDisabled(UiText.F($"Saved selection is not currently present in DAD; retaining fallback '{fallback}' without guessing a migration."));
        else
            UiGui.TextDisabled(catalog.Summary);
    }

    private static void DrawDadSelectionGroup(
        string label,
        IReadOnlyList<DadSelectionCatalogItem> items,
        CharacterConfig cc,
        ref bool changed)
    {
        ImGui.Separator();
        UiGui.TextDisabled(label);
        foreach (var item in items)
        {
            var isSelected = cc.NagYourDadSelectionKind == item.Kind &&
                             string.Equals(cc.NagYourDadSelectionId, item.Id, StringComparison.OrdinalIgnoreCase);
            if (UiGui.Selectable($"{item.DisplayName}##dad-selection-{item.Kind}-{item.Id}", isSelected))
            {
                cc.NagYourDadSelectionKind = item.Kind;
                cc.NagYourDadSelectionId = item.Id;
                cc.NagYourDadSelectionDisplayName = item.DisplayName;
                changed = true;
            }
            if (isSelected)
                ImGui.SetItemDefaultFocus();
        }
        if (items.Count == 0)
            UiGui.TextDisabled(UiText.F("No DAD {0} available.", UiText.T(label.ToLowerInvariant())));
    }

    private static bool ShouldDrawLegacyDadTaskBuilder() => false;

    private void DrawDadDutySelector(CharacterConfig cc, ref bool changed)
    {
        LoadDadDutyOptions();

        var selected = dadDutyOptions.FirstOrDefault(option => option.Id == cc.NagYourDadDungeonContentFinderConditionId);
        var selectedLabel = selected?.DisplayName ?? "Select Duty Finder duty";

        UIConstants.SetNextItemWidth(420f * UIConstants.Scale);
        if (!UIConstants.BeginCombo(UIConstants.ConfigLabels.NagYourDadDungeonName, selectedLabel))
            return;

        UiGui.Text("Search:");
        UIConstants.SetNextItemWidth(390f * UIConstants.Scale);
        UIConstants.InputText("##DadDutySearch", ref dadDungeonSearch, 80);
        ImGui.Separator();

        if (dadDutyOptions.Count == 0)
        {
            UiGui.TextDisabled("Duty Finder list unavailable from Lumina.");
            ImGui.EndCombo();
            return;
        }

        var filter = dadDungeonSearch.Trim();
        var shown = 0;
        foreach (var option in dadDutyOptions)
        {
            if (!string.IsNullOrWhiteSpace(filter) &&
                option.SearchText.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0)
            {
                continue;
            }

            var isSelected = option.Id == cc.NagYourDadDungeonContentFinderConditionId;
            if (UiGui.Selectable(option.DisplayName, isSelected))
            {
                cc.NagYourDadDungeonContentFinderConditionId = option.Id;
                cc.NagYourDadDungeonName = option.Name;
                changed = true;
            }

            if (isSelected)
                ImGui.SetItemDefaultFocus();

            shown++;
            if (shown >= 40)
                break;
        }

        if (shown == 0)
            UiGui.TextDisabled("No matching Duty Finder duties.");

        ImGui.EndCombo();
    }

    private void DrawDadLanPartyPresetSelector(CharacterConfig cc, ref bool changed)
    {
        var presets = GetDadLanPartyPresetOptions(cc.NagYourDadLanPartyPreset);
        var presetIndex = DadRunRequestOptions.GetLanPartyPresetIndex(cc.NagYourDadLanPartyPreset, presets);
        if (UIConstants.Combo(UIConstants.ConfigLabels.NagYourDadLanPartyPreset, ref presetIndex, presets, presets.Length))
        {
            cc.NagYourDadLanPartyPreset = presets[presetIndex];
            changed = true;
        }
    }

    private string[] GetDadLanPartyPresetOptions(string selectedPreset)
    {
        if (DateTime.UtcNow - dadLanPartyPresetRefreshUtc > TimeSpan.FromSeconds(10))
        {
            dadLanPartyPresetRefreshUtc = DateTime.UtcNow;
            var dadPresets = plugin.DadIPCClient.GetLanPartyPresets();
            if (dadPresets.Length > 0)
                dadLanPartyPresetOptions = dadPresets;
        }

        if (string.IsNullOrWhiteSpace(selectedPreset) ||
            dadLanPartyPresetOptions.Any(option => string.Equals(option, selectedPreset, StringComparison.OrdinalIgnoreCase)))
        {
            return dadLanPartyPresetOptions;
        }

        return dadLanPartyPresetOptions.Concat([selectedPreset]).ToArray();
    }

    private void LoadDadDutyOptions()
    {
        if (dadDutyOptionsLoaded)
            return;

        dadDutyOptionsLoaded = true;
        dadDutyOptions.Clear();

        try
        {
            var sheet = Plugin.DataManager.GetExcelSheet<ContentFinderCondition>(ClientLanguage.English);
            if (sheet is null)
                return;

            foreach (var row in sheet)
            {
                if (row.RowId == 0 || row.ContentType.ValueNullable is null || row.TerritoryType.ValueNullable is null)
                    continue;

                var name = CleanLuminaText(row.Name.ToString()).Trim();
                if (string.IsNullOrWhiteSpace(name))
                    continue;

                var contentType = CleanLuminaText(row.ContentType.Value.Name.ToString()).Trim();
                dadDutyOptions.Add(new DadDutyOption
                {
                    Id = row.RowId,
                    Name = name,
                    ContentType = contentType,
                });
            }

            dadDutyOptions.Sort((left, right) =>
            {
                var nameComparison = string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase);
                return nameComparison != 0 ? nameComparison : left.Id.CompareTo(right.Id);
            });
        }
        catch (Exception ex)
        {
            Plugin.Log.Warning($"[Config] Failed to load dad Duty Finder list: {ex.Message}");
        }
    }

    private string GetAccountDisplayName(ConfigManager configManager, string accountId)
    {
        if (string.IsNullOrWhiteSpace(accountId))
            return "No account selected";
        if (!configManager.Accounts.TryGetValue(accountId, out var acc))
            return accountId;

        var alias = acc.AccountAlias;
        if (plugin.Configuration.KrangleEnabled && !string.IsNullOrEmpty(alias))
            alias = KrangleService.KrangleName(CleanLuminaText(alias));

        return string.IsNullOrWhiteSpace(alias) ? accountId : $"{alias} ({accountId})";
    }

    private static bool DrawIconInputs(string label, ref string icon, string defaultIcon)
    {
        var changed = false;

        var tempIcon = icon;
        UIConstants.SetNextItemWidth(80f * UIConstants.Scale);
        if (UIConstants.InputText($"##{label}Icon", ref tempIcon, 10))
        {
            icon = tempIcon;
            changed = true;
        }
        UIConstants.SameLineIfFits($"Reset##{label}Reset");
        if (UIConstants.Button($"Reset##{label}Reset"))
        {
            icon = defaultIcon;
            changed = true;
        }
        ImGui.SameLine();
        UiGui.TextDisabled(UiText.F($"({defaultIcon})"));
        if (ImGui.IsItemHovered())
            UiGui.SetTooltip("Default icon. Enter Unicode like \\uE03C or paste glyphs directly");

        // Add code field next to symbol field
        ImGui.SameLine();
        UiGui.Text("Code:");
        ImGui.SameLine();
        var iconCode = GetUnicodeCode(icon);
        UIConstants.SetNextItemWidth(60f * UIConstants.Scale);
        if (UIConstants.InputText($"##{label}Code", ref iconCode, 10))
        {
            // Convert code back to Unicode character
            if (iconCode.StartsWith("\\u") && iconCode.Length >= 6)
            {
                try
                {
                    var code = Convert.ToInt32(iconCode.Substring(2), 16);
                    icon = char.ConvertFromUtf32(code);
                    changed = true;
                }
                catch
                {
                    // Invalid code, keep original
                }
            }
        }

        return changed;
    }

    private bool BeginConfigurationSection(string label, ConfigurationSection section)
    {
        if (selectedConfigurationSection != section)
            return false;

        return true;
    }

    private static void DrawHelpMarker(string tooltip)
    {
        UIConstants.SameLineIfFits("(?)");
        UiGui.TextDisabled("(?)");
        if (ImGui.IsItemHovered())
            UiGui.SetTooltip(tooltip);
    }

    private static string GetUnicodeCode(string icon)
    {
        if (string.IsNullOrEmpty(icon) || icon.Length != 1)
            return "\\uE03C";

        var code = (int)icon[0];
        return $"\\u{code:X4}";
    }

    private static void DrawWeeklyTaskHint(DateTime lastCompleted, DateTime nextReset, string pendingText)
    {
        if (ResetDetectionService.TaskIsCompleted(lastCompleted, nextReset))
        {
            UiGui.TextWrapped(UiText.F($"Completed until {FormatUtc(nextReset)}"));
        }
        else
        {
            UiGui.TextDisabled(pendingText);
        }
    }

    private bool DrawLootGoblinMapDropdown(CharacterConfig config)
    {
        var maps = plugin.LootGoblinIPCClient.GetGatherableMaps();
        var selected = maps.FirstOrDefault(map => map.ItemId == config.LootGoblinMapGatherItemId);
        var preview = selected?.DisplayName ?? $"Map {config.LootGoblinMapGatherItemId}";
        var changed = false;

        UiGui.Text("Map:");
        ImGui.SameLine();
        UIConstants.SetNextItemWidth(320f * UIConstants.Scale);
        if (UIConstants.BeginCombo("##LootGoblinMapGatherItemId", preview))
        {
            foreach (var map in maps)
            {
                var isSelected = map.ItemId == config.LootGoblinMapGatherItemId;
                if (UiGui.Selectable(map.DisplayName, isSelected))
                {
                    config.LootGoblinMapGatherItemId = map.ItemId;
                    changed = true;
                }

                if (isSelected)
                    ImGui.SetItemDefaultFocus();
            }

            if (maps.Count == 0)
                UiGui.TextDisabled("LootGoblin IPC unavailable or no gatherable maps exported.");

            ImGui.EndCombo();
        }

        return changed;
    }

    private bool IsSelectedLootGoblinMapSafe(CharacterConfig config)
    {
        var selected = plugin.LootGoblinIPCClient
            .GetGatherableMaps()
            .FirstOrDefault(map => map.ItemId == config.LootGoblinMapGatherItemId);

        return selected != null && LootGoblinMapSafetyPolicy.IsSoloOutdoorSafe(selected);
    }

    private static void DrawDailyTaskHint(DateTime lastCompleted, DateTime nextReset, string pendingText)
    {
        if (ResetDetectionService.TaskIsCompleted(lastCompleted, nextReset))
        {
            UiGui.TextWrapped(UiText.F($"Completed until {FormatUtc(nextReset)}"));
        }
        else
        {
            UiGui.TextDisabled(pendingText);
        }
    }

    private static void DrawRefillFromListingsHint(CharacterConfig config)
    {
        switch (config.RefillFromListingsFrequency)
        {
            case RefillFromListingsFrequency.EveryAR:
                UiGui.TextDisabled("Runs every AutoRetainer/manual VERMAXION run through the selected Lifestream bell route.");
                return;

            case RefillFromListingsFrequency.Monthly:
                if (IsRefillFromListingsMonthlyComplete(config))
                    UiGui.TextDisabled(UiText.F($"Completed until {FormatUtc(config.RefillFromListingsNextReset)}"));
                else
                    UiGui.TextDisabled("Runs once per UTC calendar month through the selected Lifestream bell route.");
                return;

            case RefillFromListingsFrequency.Daily:
                DrawDailyTaskHint(config.RefillFromListingsLastCompleted, config.RefillFromListingsNextReset, "Runs once per daily reset through the selected Lifestream bell route.");
                return;

            case RefillFromListingsFrequency.Weekly:
            default:
                DrawWeeklyTaskHint(config.RefillFromListingsLastCompleted, config.RefillFromListingsNextReset, "Runs once per weekly reset through the selected Lifestream bell route.");
                return;
        }
    }

    private static void DrawFCBuffHint(CharacterConfig config)
    {
        switch (config.FCBuffFrequency)
        {
            case FCBuffFrequency.EveryAR:
                UiGui.TextDisabled("Runs every automatic AR post-process. Run now always bypasses cadence.");
                return;
            case FCBuffFrequency.Daily:
                DrawDailyTaskHint(config.FCBuffLastCompleted, config.FCBuffNextReset, "Runs once per daily reset.");
                return;
            case FCBuffFrequency.Weekly:
                DrawWeeklyTaskHint(config.FCBuffLastCompleted, config.FCBuffNextReset, "Runs once per Tuesday weekly reset.");
                return;
            case FCBuffFrequency.Monthly:
            default:
                if (ResetDetectionService.TaskIsCompleted(config.FCBuffLastCompleted, config.FCBuffNextReset))
                    UiGui.TextDisabled(UiText.F($"Completed until {FormatUtc(config.FCBuffNextReset)}"));
                else
                    UiGui.TextDisabled("Runs once per UTC calendar month.");
                return;
        }
    }

    private static bool IsRefillFromListingsMonthlyComplete(CharacterConfig config)
    {
        if (config.RefillFromListingsLastCompleted == DateTime.MinValue)
            return false;

        var now = DateTime.UtcNow;
        var lastCompleted = config.RefillFromListingsLastCompleted.ToUniversalTime();
        if (lastCompleted.Year != now.Year || lastCompleted.Month != now.Month)
            return false;

        return config.RefillFromListingsNextReset == DateTime.MinValue || now < config.RefillFromListingsNextReset.ToUniversalTime();
    }

    private static float GetCompactNumericInputWidth()
        => UIConstants.MinimumFieldWidth;

    private void DrawChokeAboTargetStatus()
    {
        var contentId = Plugin.PlayerState.ContentId;
        var now = DateTime.UtcNow;
        var config = plugin.ConfigManager.GetActiveConfig();
        ImGui.Separator();
        UiGui.Text(config.ChocoboProgressionPaused ? "Progression paused" : "Progression enabled");
        ImGui.BeginDisabled(config.ChocoboBreedingGoal != ChocoboBreedingGoal.ReachPedigree && !plugin.ChokeAboIpcClient.IsWorkflowAvailable);
        if (UIConstants.Button("Resume##ChocoboProgression"))
            plugin.RunDashboardAction(() => plugin.ChocoboRaceService.ResumeProgression());
        ImGui.EndDisabled();
        UIConstants.SameLineIfFits("Pause##ChocoboProgression");
        if (UIConstants.Button("Pause##ChocoboProgression")) plugin.ChocoboRaceService.PauseProgression();
        UIConstants.SameLineIfFits("Stop##ChocoboProgression");
        if (UIConstants.Button("Stop##ChocoboProgression")) plugin.ChocoboRaceService.PauseProgression();
        UIConstants.SameLineIfFits("Collect and pause##ChocoCollection");
        ImGui.BeginDisabled(plugin.ChocoboRaceService.IsActive || !plugin.ChokeAboIpcClient.IsCollectionPauseAvailable);
        if (UIConstants.Button("Collect and pause##ChocoCollection"))
            plugin.RunDashboardAction(plugin.ChocoboRaceService.CollectAndPause);
        ImGui.EndDisabled();
        UiGui.TextDisabled("Collect one eligible offspring and pause before another covering.");
        if (config.ChocoboBreedingGoal != ChocoboBreedingGoal.ReachPedigree)
        {
            UiGui.TextWrapped("Matching offspring stay unregistered. A matching G9 racer retires at rank 40 to become breeding stock.");
            ImGui.BeginDisabled(!plugin.ChokeAboIpcClient.IsWorkflowAvailable ||
                !chokeAboTargetStatus.HasValue || chokeAboTargetStatus.Value.Status?.ProductionComplete != true);
            if (UIConstants.Button("Start new batch##ChocoboProduction"))
                plugin.RunDashboardAction(() => plugin.ChocoboRaceService.ResumeProgression(startNewBatch: true));
            ImGui.EndDisabled();
        }
        if (contentId != chokeAboTargetStatusContentId || now >= chokeAboTargetStatusNextRefreshUtc)
        {
            chokeAboTargetStatusContentId = contentId;
            chokeAboTargetStatus = plugin.ChokeAboIpcClient.GetTargetCycleStatus(contentId);
            chokeAboTargetStatusNextRefreshUtc = now.AddSeconds(1);
        }

        if (!chokeAboTargetStatus.HasValue)
        {
            UiGui.TextColored(UIConstants.Amber, "Breeding status unavailable. Enable Choke-abo to continue.");
            return;
        }

        var result = chokeAboTargetStatus.Value;
        if (!result.Succeeded || result.Status == null)
        {
            UiGui.TextColored(
                UIConstants.Amber,
                UiText.F($"Breeding status unavailable: {result.Error}"));
            return;
        }

        var status = result.Status;
        if (status.OffspringGoal != ChocoboBreedingGoal.ReachPedigree)
        {
            UiGui.TextUnformatted(status.OffspringGoal == ChocoboBreedingGoal.AbilityOffspring ? "Offspring printer" : "Colour seeker");
            UiGui.Text(UiText.F($"Matching G9 offspring: {status.MatchingOffspringProduced:N0} / {status.MatchingOffspringRequested:N0}"));
            var progress = status.MatchingOffspringRequested > 0
                ? Math.Clamp((float)status.MatchingOffspringProduced / status.MatchingOffspringRequested, 0, 1) : 0;
            var progressCaption = UiText.T("Matching offspring retained unregistered");
            var shapedProgressCaption = MaterialText.RequiresShaping(progressCaption);
            using (MaterialText.PushLineHeight(progressCaption))
            {
                ImGui.ProgressBar(progress, new Vector2(-1, 0), shapedProgressCaption ? string.Empty : progressCaption);
                if (shapedProgressCaption && ImGui.IsItemVisible())
                {
                    var min = ImGui.GetItemRectMin();
                    var max = ImGui.GetItemRectMax();
                    var captionSize = MaterialText.Measure(progressCaption);
                    var captionPadding = ImGui.GetStyle().FramePadding.X;
                    var captionPosition = new Vector2(
                        Math.Clamp(min.X + (max.X - min.X) * progress + ImGui.GetStyle().ItemSpacing.X,
                            min.X + captionPadding, Math.Max(min.X + captionPadding, max.X - captionSize.X - captionPadding)),
                        min.Y + (max.Y - min.Y - captionSize.Y) * .5f);
                    var drawList = ImGui.GetWindowDrawList();
                    drawList.PushClipRect(min, max, true);
                    try { MaterialText.AddText(drawList, captionPosition, ImGui.GetColorU32(ImGuiCol.Text), progressCaption); }
                    finally { drawList.PopClipRect(); }
                }
            }
            if (status.ProductionComplete)
                UiGui.TextColored(UIConstants.Text, "Complete: offspring quantity reached. Use Start new batch to repeat this goal.");
        }
        UiGui.TextUnformatted(status.RacingRank > 0 ? UiText.F($"Registered pedigree: G{status.Pedigree}    Racing rank: {status.RacingRank}/50")
            : status.RacerDataAvailable ? "No registered racing chocobo." : "Registered racer data is unavailable.");
        if (status.RacingRank > 0 && status.RacerDataAvailable)
        {
            DrawChocoboAbility("Inherited ability", status.InheritedAbilityId);
            DrawChocoboAbility("Learned ability", status.LearnedAbilityId);
            if (Plugin.DataManager.GetExcelSheet<Stain>().TryGetRow(status.ColourId, out var colour))
            {
                DrawChocoboColour(colour, "CurrentRacer");
                ImGui.SameLine();
                UiGui.TextUnformatted(UiText.F($"Colour: {colour.Name.ExtractText()}"));
            }
        }
        else if (status.RacingRank > 0)
            UiGui.TextDisabled("Racer ability and colour data are unavailable.");
        UiGui.TextWrapped(UiText.F("Next action: {0}", UiText.T(status.Reason)));
        if (status.ProgressionComplete)
            UiGui.TextColored(UIConstants.Text, "Complete: pedigree and racing-rank goal reached. Racer retained.");
        if (status.NextCoveringEligibilityUtc.HasValue)
        {
            var ready = status.NextCoveringEligibilityUtc.Value;
            var remaining = ready - DateTimeOffset.UtcNow;
            UiGui.TextWrapped(remaining > TimeSpan.Zero
                ? UiText.F("Collection ready in {0} - {1} local", remaining.ToString(@"hh\:mm\:ss", UiText.Current.Culture), ready.ToLocalTime().ToString("f", UiText.Current.Culture))
                : "Covering is ready for collection.");
        }
    }

    private void DrawChocoboGoalSettings(CharacterConfig config, bool isCurrentCharacter, ref bool changed)
    {
        var goal = (int)config.ChocoboBreedingGoal;
        UIConstants.SetNextItemWidth(280f * UIConstants.Scale);
        if (UIConstants.Combo("Breeding goal", ref goal, "Reach pedigree and racing rank 50\0Offspring printer - inherited ability\0Colour seeker\0"))
        {
            if (isCurrentCharacter)
                plugin.ChocoboRaceService.PauseProgression();
            config.ChocoboBreedingGoal = (ChocoboBreedingGoal)goal;
            config.ChocoboProgressionPaused = true;
            if (config.ChocoboBreedingGoal != ChocoboBreedingGoal.ReachPedigree)
            {
                config.ChocoboTargetPedigree = 9;
                config.ChocoboProduceCounterpart = false;
            }
            changed = true;
        }
        if (config.ChocoboBreedingGoal == ChocoboBreedingGoal.ReachPedigree)
            return;
        if (!Enum.IsDefined(config.ChocoboBreedingGoal))
        {
            UiGui.TextColored(UIConstants.Amber, "Choose a valid breeding goal before continuing.");
            return;
        }

        if (!chocoboGoalOptionsLoaded)
        {
            chocoboAbilityOptions.AddRange(Plugin.DataManager.GetExcelSheet<ChocoboRaceAbility>()
                .Where(ability => ability.RowId > 0 && ability.RowId <= byte.MaxValue && !string.IsNullOrWhiteSpace(ability.Name.ExtractText()))
                .OrderBy(ability => ability.Name.ExtractText()));
            chocoboColourOptions.AddRange(Plugin.DataManager.GetExcelSheet<Stain>()
                .Where(colour => colour.RowId > 0 && colour.RowId <= byte.MaxValue && !colour.IsMetallic && !string.IsNullOrWhiteSpace(colour.Name.ExtractText()))
                .OrderBy(colour => colour.Shade).ThenBy(colour => colour.SubOrder));
            chocoboGoalOptionsLoaded = true;
        }
        UiGui.TextWrapped("Produce pedigree-9 offspring. Only confirmed matches count toward the requested quantity; a matching parent must be available.");
        if (config.ChocoboBreedingGoal == ChocoboBreedingGoal.AbilityOffspring)
        {
            var preview = chocoboAbilityOptions.Where(ability => ability.RowId == config.ChocoboDesiredInheritedAbilityId)
                .Select(ability => ability.Name.ExtractText()).FirstOrDefault() ?? "Choose an inherited ability";
            UIConstants.SetNextItemWidth(280f * UIConstants.Scale);
            if (UIConstants.BeginCombo("Desired inherited ability", preview))
            {
                UIConstants.SetNextItemWidth(280f * UIConstants.Scale);
                UiGui.InputTextWithHint("##ChocoboAbilitySearch", "Find an inherited ability", ref chocoboAbilitySearch, 80);
                foreach (var ability in chocoboAbilityOptions)
                {
                    if (!ability.Name.ExtractText().Contains(chocoboAbilitySearch, StringComparison.OrdinalIgnoreCase))
                        continue;
                    ImGui.PushID((int)ability.RowId);
                    DrawChocoboGameIcon(ability.Icon);
                    ImGui.SameLine();
                    if (UiGui.Selectable(ability.Name.ExtractText(), ability.RowId == config.ChocoboDesiredInheritedAbilityId))
                    {
                        config.ChocoboDesiredInheritedAbilityId = ability.RowId;
                        changed = true;
                    }
                    if (ImGui.IsItemHovered())
                        UiGui.SetTooltip(ability.Description.ExtractText());
                    ImGui.PopID();
                }
                ImGui.EndCombo();
            }
            var quantity = config.ChocoboDesiredAbilityOffspringCount;
            UIConstants.SetNextItemWidth(120f * UIConstants.Scale);
            if (UIConstants.InputInt("Matching offspring to produce##Ability", ref quantity))
            {
                config.ChocoboDesiredAbilityOffspringCount = Math.Max(1, quantity);
                changed = true;
            }
            UiGui.TextDisabled("The inherited ability is the breeding target. A learned ability alone does not count.");
            if (config.ChocoboDesiredInheritedAbilityId != 0)
                UiGui.TextWrapped(UiText.F($"Printer target: {config.ChocoboDesiredAbilityOffspringCount:N0} pedigree-9 offspring with {preview} as their inherited ability."));
            else
                UiGui.TextColored(UIConstants.Amber, "Choose the inherited ability to print.");
        }
        else
        {
            var quantity = config.ChocoboDesiredColourOffspringCount;
            UIConstants.SetNextItemWidth(120f * UIConstants.Scale);
            if (UIConstants.InputInt("Matching offspring to produce##Colour", ref quantity))
            {
                config.ChocoboDesiredColourOffspringCount = Math.Max(1, quantity);
                changed = true;
            }
            UiGui.TextWrapped("Accept any selected colour. The quantity is a total across the selected colours.");
            UiGui.TextWrapped("Offspring inherit one parent's colour. A suitable G9 parent must already have a selected colour.");
            UIConstants.SetNextItemWidth(280f * UIConstants.Scale);
            UiGui.InputTextWithHint("##ChocoboColourSearch", "Find a colour", ref chocoboColourSearch, 80);
            if (ImGui.BeginChild("AcceptableChocoboColours", new Vector2(0, 190), true))
            {
                foreach (var colour in chocoboColourOptions)
                {
                    var name = colour.Name.ExtractText();
                    if (!name.Contains(chocoboColourSearch, StringComparison.OrdinalIgnoreCase))
                        continue;
                    ImGui.PushID((int)colour.RowId);
                    var selected = config.ChocoboAcceptableColourIds.Contains(colour.RowId);
                    if (UIConstants.Checkbox("##Accept", ref selected))
                    {
                        if (selected) config.ChocoboAcceptableColourIds.Add(colour.RowId);
                        else config.ChocoboAcceptableColourIds.Remove(colour.RowId);
                        changed = true;
                    }
                    ImGui.SameLine();
                    DrawChocoboColour(colour, "Choice");
                    ImGui.SameLine();
                    UiGui.TextUnformatted(name);
                    ImGui.PopID();
                }
            }
            ImGui.EndChild();
            UiGui.Text(UiText.F($"Acceptable colours selected: {config.ChocoboAcceptableColourIds.Count}"));
            var selectedNames = config.ChocoboAcceptableColourIds.Select(id =>
                chocoboColourOptions.Where(colour => colour.RowId == id).Select(colour => colour.Name.ExtractText())
                    .FirstOrDefault() ?? $"Unavailable colour ({id})");
            UiGui.TextWrapped(UiText.F($"Colour target: {config.ChocoboDesiredColourOffspringCount:N0} pedigree-9 offspring in any of the selected colours."));
            if (config.ChocoboAcceptableColourIds.Count > 0)
            {
                UiGui.TextWrapped(string.Join(", ", selectedNames));
                if (UIConstants.Button("Clear acceptable colours"))
                {
                    config.ChocoboAcceptableColourIds.Clear();
                    changed = true;
                }
            }
            else
                UiGui.TextColored(UIConstants.Amber, "Select at least one acceptable colour.");
        }
        if (!plugin.ChokeAboIpcClient.IsWorkflowAvailable)
            UiGui.TextColored(UIConstants.Amber, "Enable the current Choke-abo build to start or resume offspring production.");
        UiGui.TextWrapped("Each covering takes 24 hours. Matching offspring are retained unregistered; owned mode never buys a covering permit.");
        UiGui.TextWrapped("These goals are saved separately. Existing pedigree progression remains available; Pause and Stop preserve a pending covering.");
    }

    private static void DrawChocoboAbility(string label, uint abilityId)
    {
        if (abilityId != 0 && Plugin.DataManager.GetExcelSheet<ChocoboRaceAbility>().TryGetRow(abilityId, out var ability))
        {
            DrawChocoboGameIcon(ability.Icon);
            ImGui.SameLine();
            UiGui.TextUnformatted($"{UiText.T(label)}: {ability.Name.ExtractText()}");
        }
        else
            UiGui.TextDisabled(UiText.F("{0}: none", UiText.T(label)));
    }

    private static void DrawChocoboGameIcon(uint iconId)
    {
        var texture = Plugin.TextureProvider.GetFromGameIcon(iconId).GetWrapOrDefault();
        if (texture != null)
            ImGui.Image(texture.Handle, new Vector2(24, 24));
    }

    private static void DrawChocoboColour(Stain colour, string id)
        => ImGui.ColorButton($"##ChocoboColour{id}", new Vector4(((colour.Color >> 16) & 255) / 255f, ((colour.Color >> 8) & 255) / 255f, (colour.Color & 255) / 255f, 1),
            ImGuiColorEditFlags.NoTooltip, new Vector2(22, 22));

    private T RunConfigMutationWithTargetPause<T>(Func<T> mutation, string reason)
    {
        var targetWasActive = IsCurrentTargetAutomationEnabled();
        var result = mutation();
        if (targetWasActive && !IsCurrentTargetAutomationEnabled())
            plugin.PauseCurrentTargetCycleBestEffort(reason, targetModeWasActive: true);
        return result;
    }

    private void RunConfigMutationWithTargetPause(System.Action mutation, string reason)
        => RunConfigMutationWithTargetPause(
            () =>
            {
                mutation();
                return true;
            },
            reason);

    private bool IsCurrentTargetAutomationEnabled()
    {
        var active = plugin.ConfigManager.GetActiveConfig();
        return active?.Enabled == true &&
               active.EnableChocoboRacing &&
               active.ChocoboAutomationMode == ChocoboAutomationMode.TargetPedigree;
    }

    private bool DrawResetButton(string id, System.Action reset)
    {
        ImGui.SameLine();
        if (!UIConstants.Button($"Reset##{id}"))
            return false;

        var scope = string.IsNullOrWhiteSpace(plugin.ConfigManager.SelectedCharacterKey)
            ? "the current Account default"
            : plugin.ConfigManager.SelectedCharacterKey;
        RequestConfirmation(
            "Reset saved task state?",
            $"Reset {id} state for {scope}? This affects only the named configuration scope.",
            () =>
            {
                reset();
                plugin.ConfigManager.SaveSelectedAccount();
            });
        return false;
    }

    private void RequestTaskStateReset(string label, string charKey, System.Action reset)
    {
        var scope = string.IsNullOrWhiteSpace(charKey) ? "the current Account default" : charKey;
        RequestConfirmation(
            "Reset saved task state?",
            $"Reset {label} for {scope}? This affects only the named configuration scope.",
            () =>
            {
                reset();
                plugin.ConfigManager.SaveSelectedAccount();
            });
    }

    private bool DrawFishingStockGrid(CharacterConfig config, bool isDefault, ConfigManager configManager)
    {
        var changed = false;
        var stockIdRoot = ImGui.GetID(string.Empty);
        using var controls = MaterialTable.PushControls();
        using var rows = MaterialTable.PushTightRows();
        var scale = UIConstants.Scale;
        var enabledWidth = MathF.Max(32f * scale, MaterialText.Measure(UiText.T("Enabled")).X + 4f * scale);
        var itemWidth = plugin.Configuration.FishingStockCatalog
            .Select(row => MaterialText.Measure(GetItemName(row.ItemId)).X)
            .DefaultIfEmpty(0).Max();
        itemWidth = MathF.Max(itemWidth, MaterialText.Measure(UiText.T("Item")).X) + 4f * scale;
        var targetWidth = MathF.Max(GetCompactNumericInputWidth(), MaterialText.Measure(UiText.T("Target")).X + 4f * scale)
            + 2 * ImGui.GetStyle().CellPadding.X;
        var reorderWidth = MathF.Max(GetCompactNumericInputWidth(), MaterialText.Measure(UiText.T("Reorder at")).X + 4f * scale)
            + 2 * ImGui.GetStyle().CellPadding.X;
        var defaultWidth = ImGui.GetFrameHeight() + 4f * scale;
        var innerWidth = enabledWidth + itemWidth + targetWidth + reorderWidth + defaultWidth
            + 10 * ImGui.GetStyle().CellPadding.X + 6f * scale;
        var scrolling = innerWidth > ImGui.GetContentRegionAvail().X;
        var headerHeight = new[] { "Enabled", "Item", "Target", "Reorder at" }
            .Max(label => MathF.Max(ImGui.GetTextLineHeight(), MaterialText.Measure(UiText.T(label)).Y));
        var rowHeight = MathF.Max(ImGui.GetFrameHeight(), MaterialControls.Metrics.Height);
        var height = scrolling ? MathF.Ceiling(headerHeight + plugin.Configuration.FishingStockCatalog.Count * rowHeight
            + ImGui.GetStyle().ScrollbarSize + 2 * ImGui.GetStyle().WindowPadding.Y + 2f * scale) : 0;
        var flags = ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.SizingFixedFit;
        if (scrolling) flags |= ImGuiTableFlags.ScrollX;
        if (!ImGui.BeginTable("CharacterFishingStock", 5,
            flags, new Vector2(0, height), scrolling ? innerWidth : 0))
            return false;
        try
        {
            ImGui.TableSetupColumn("Enabled", ImGuiTableColumnFlags.WidthFixed, enabledWidth);
            ImGui.TableSetupColumn("Item", ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableSetupColumn("Target", ImGuiTableColumnFlags.WidthFixed, targetWidth);
            ImGui.TableSetupColumn("Reorder at", ImGuiTableColumnFlags.WidthFixed, reorderWidth);
            ImGui.TableSetupColumn("Default / override", ImGuiTableColumnFlags.WidthFixed | ImGuiTableColumnFlags.NoHeaderWidth, defaultWidth);
            var headerTop = ImGui.GetCursorScreenPos().Y;
            UiGui.TableHeadersRow(iconColumn: 4, headerIcon: MaterialIcon.Return);
            var headerBottom = ImGui.GetItemRectMax().Y;
            for (var column = 0; column < 5; column++)
            {
                if (!ImGui.TableSetColumnIndex(column)) continue;
                var left = ImGui.GetCursorScreenPos().X;
                if (!ImGui.IsMouseHoveringRect(new Vector2(left, headerTop),
                    new Vector2(left + ImGui.GetContentRegionAvail().X, headerBottom))) continue;
                if (column == 0)
                    UiGui.SetTooltip("Enabled rows are processed in catalog order. ADS is asked for the exact missing quantity. Optional bait failures are reported; fishing only blocks when Versatile Lure reaches zero.");
                else if (column == 2)
                    UiGui.SetTooltip("Buy only missing stock up to this target.");
                else if (column == 3)
                    UiGui.SetTooltip("Reorder point. 0 = buy whenever below target (default). Above 0 = only buy back up to target once inventory drops to this or lower.");
            }
            foreach (var row in plugin.Configuration.FishingStockCatalog)
            {
                if (!config.FishingStockItems.TryGetValue(row.ItemId, out var stock))
                {
                    stock = new FishingStockSetting { Enabled = row.DefaultEnabled, Target = row.DefaultTarget, Min = row.DefaultMin };
                    config.FishingStockItems[row.ItemId] = stock;
                }
                ImGui.TableNextRow();
                ImGuiP.PushOverrideID(stockIdRoot);
                ImGui.PushID($"CharacterFishingStock_{row.ItemId}");
                try
                {
                    ImGui.TableSetColumnIndex(0);
                    var enabled = stock.Enabled;
                    if (UIConstants.Checkbox("##Enabled", ref enabled)) { stock.Enabled = enabled; changed = true; }
                    ImGui.TableSetColumnIndex(1);
                    UiGui.Text(GetItemName(row.ItemId));
                    ImGui.TableSetColumnIndex(2);
                    ImGui.SetNextItemWidth(-1);
                    var target = stock.Target;
                    if (UIConstants.InputInt("##Target", ref target)) { stock.Target = Math.Max(0, target); changed = true; }
                    ImGui.TableSetColumnIndex(3);
                    ImGui.SetNextItemWidth(-1);
                    var minimum = stock.Min;
                    if (UIConstants.InputInt("##Min", ref minimum)) { stock.Min = Math.Max(0, minimum); changed = true; }
                    if (ImGui.IsItemHovered())
                        UiGui.SetTooltip("Reorder point. 0 = buy whenever below target (default). Above 0 = only buy back up to target once inventory drops to this or lower.");
                    ImGui.TableSetColumnIndex(4);
                    DrawDefaultOverrideButton(isDefault, configManager, $"FishingStock_{row.ItemId}",
                        $"{GetItemName(row.ItemId)} fishing stock", (source, destination) =>
                        {
                            if (source.FishingStockItems.TryGetValue(row.ItemId, out var defaultStock))
                                destination.FishingStockItems[row.ItemId] = defaultStock.Clone();
                            else
                                destination.FishingStockItems.Remove(row.ItemId);
                        }, inline: true);
                }
                finally { ImGui.PopID(); ImGui.PopID(); }
            }
        }
        finally { ImGui.EndTable(); }
        return changed;
    }

    private void DrawDefaultOverrideButton(
        bool isDefault,
        ConfigManager configManager,
        string id,
        string label,
        Action<CharacterConfig, CharacterConfig> copy,
        bool inline = false)
    {
        var account = configManager.GetSelectedAccount();
        if (account == null)
            return;

        if (!inline)
            UIConstants.SameLineIfFits(string.Empty, ImGui.GetFrameHeight());

        if (!isDefault)
        {
            var selected = configManager.GetSelectedConfig();
            var matches = SettingMatchesDefault(account.DefaultConfig, selected, copy);
            ImGui.BeginDisabled(matches);
            try
            {
                if (DrawDefaultActionIcon($"Use default##{id}", matches ? MaterialIcon.Link : MaterialIcon.Return,
                        active: !matches))
                {
                    void ApplyDefault() => RunConfigMutationWithTargetPause(
                        () =>
                        {
                            copy(account.DefaultConfig, selected);
                            configManager.SaveSelectedAccount();
                        },
                        $"account default changed {label}");
                    if (GetPvpEnableWarning(account.DefaultConfig, new[] { selected }, copy).Length > 0)
                        RequestConfirmation($"Use default for {label}?", string.Empty, ApplyDefault,
                            () => GetPvpEnableWarning(account.DefaultConfig, new[] { selected }, copy));
                    else
                        ApplyDefault();
                }
                if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                    UiGui.SetTooltip(matches ? UiText.T("Uses account default")
                        : UiText.T("Character override") + "\n" + UiText.T("Use default"));
            }
            finally { ImGui.EndDisabled(); }
            return;
        }

        var differing = account.Characters.Values.Count(character =>
            !SettingMatchesDefault(account.DefaultConfig, character, copy));
        ImGui.BeginDisabled(differing == 0);
        try
        {
            if (DrawDefaultActionIcon($"Apply to all##{id}", MaterialIcon.Copy, active: differing > 0))
            {
                var count = RunConfigMutationWithTargetPause(
                    () => configManager.ApplyDefaultSettingToAllCharacters(label, copy),
                    $"account default {label} applied to all characters");
                Plugin.Log.Information($"[Config] Applied default {label} to {count} characters");
                Plugin.ChatGui.Print($"[Vermaxion] Default {label} applied to {count} characters.");
            }
            if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                UiGui.SetTooltip(UiText.T("Apply to all") + "\n" + UiText.F($"{differing} characters differ"));
        }
        finally { ImGui.EndDisabled(); }
    }

    private static bool DrawDefaultActionIcon(string label, MaterialIcon icon, bool active)
    {
        var side = ImGui.GetFrameHeight();
        // Retain the existing text button's native ID, including its original wrapping decision.
        var pressed = UIConstants.ButtonWithCaption(label, string.Empty, new Vector2(side), false,
            UIConstants.ButtonWidth(label));
        var iconSize = Math.Min(18 * UIConstants.Scale, side - 4 * UIConstants.Scale);
        MaterialIcons.Draw(icon, ImGui.GetItemRectMin() + new Vector2((side - iconSize) * .5f), iconSize,
            active ? UIConstants.Blue : UIConstants.Metadata);
        return pressed;
    }

    private static bool SettingMatchesDefault(
        CharacterConfig defaultConfig,
        CharacterConfig target,
        Action<CharacterConfig, CharacterConfig> copy)
    {
        var projected = target.Clone();
        copy(defaultConfig, projected);
        return AccountConfigPersistence.AreEquivalent(target, projected);
    }

    private static bool SettingsMatchDefault(CharacterConfig defaultConfig, CharacterConfig target)
    {
        var projected = target.Clone();
        ConfigManager.CopyDefaultSettings(defaultConfig, projected);
        return AccountConfigPersistence.AreEquivalent(target, projected);
    }

    private static bool DrawJobCombo(string label, string value, bool includeCurrentJobOption, out string selectedJob)
    {
        selectedJob = NormalizeJobAbbreviation(value);
        var preview = selectedJob;
        if (string.IsNullOrWhiteSpace(preview))
            preview = includeCurrentJobOption ? "Current job" : "Select job";

        var changed = false;
        if (!UIConstants.BeginCombo(label, preview))
            return false;

        if (includeCurrentJobOption)
        {
            var selected = string.IsNullOrWhiteSpace(selectedJob);
            if (UiGui.Selectable("Current job", selected))
            {
                selectedJob = string.Empty;
                changed = true;
            }

            if (selected)
                ImGui.SetItemDefaultFocus();

            ImGui.Separator();
        }

        foreach (var job in DadRunRequestOptions.JobHintExamples)
        {
            var normalizedJob = NormalizeJobAbbreviation(job);
            var selected = string.Equals(selectedJob, normalizedJob, StringComparison.Ordinal);
            if (UiGui.Selectable(normalizedJob, selected))
            {
                selectedJob = normalizedJob;
                changed = true;
            }

            if (selected)
                ImGui.SetItemDefaultFocus();
        }

        ImGui.EndCombo();
        return changed;
    }

    private bool IsEquipmentAutomationBusy()
        => plugin.Engine.IsRunning ||
           plugin.CustomDeliveriesService.IsActive ||
           plugin.GearUpdaterService.IsActive ||
           plugin.HighestCombatJobService.IsActive ||
           plugin.CurrentJobEquipmentService.IsActive ||
           plugin.SeasonalGearService.IsActive ||
           plugin.AlliedSocietyService.IsActive ||
           plugin.AlliedSocietyService.OwnsRotation;

    private static string FormatAfterArParkDestination(AfterArParkDestination destination)
        => destination switch
        {
            AfterArParkDestination.Home => "Home (/li home)",
            AfterArParkDestination.Limsa => "Limsa (/li limsa)",
            AfterArParkDestination.FreeCompany => "Free Company (/li fc)",
            AfterArParkDestination.Inn => "Inn (/li inn)",
            AfterArParkDestination.Workshop => "Workshop (/li ws)",
            AfterArParkDestination.Custom => "Custom /li command",
            _ => "Invalid",
        };

    private static string FormatGearset(GearsetSnapshot gearset)
        => $"{gearset.GearsetId + 1}: {gearset.Name} (Lv. {gearset.Level})";

    private static string NormalizeJobAbbreviation(string value)
        => value?.Trim().ToUpperInvariant() ?? string.Empty;

    private static void DrawFashionTaskHint(DateTime lastCompleted, DateTime nextReset)
    {
        if (ResetDetectionService.TaskIsCompleted(lastCompleted, nextReset))
        {
            UiGui.TextWrapped(UiText.F($"Completed until {FormatUtc(nextReset)}"));
            return;
        }

        var now = DateTime.UtcNow;
        if (ResetDetectionService.IsFashionReportAvailable(now))
        {
            UiGui.TextDisabled(UiText.F($"Ready now. Window closes at {FormatUtc(ResetDetectionService.GetCurrentFashionReportWindowEnd(now))}."));
        }
        else
        {
            UiGui.TextDisabled(UiText.F($"Available Friday at {FormatUtc(ResetDetectionService.GetNextFashionReportAvailability(now))}. Runs through weekly reset."));
        }
    }

    private static void DrawJumboTaskHint(DateTime lastCompleted, DateTime nextReset)
    {
        var dataCenterName = ResetDetectionService.GetCurrentCharacterJumboDataCenterName();
        if (ResetDetectionService.IsJumboPurchasePendingPayout(lastCompleted, nextReset))
        {
            UiGui.TextDisabled(UiText.F($"Ticket purchased. Payout opens for {dataCenterName} at {FormatUtc(nextReset)}."));
            return;
        }

        if (ResetDetectionService.TaskIsCompleted(lastCompleted, nextReset))
        {
            UiGui.TextWrapped(UiText.F($"Completed until {FormatUtc(nextReset)}"));
            return;
        }

        var now = DateTime.UtcNow;
        if (ResetDetectionService.IsJumboCactpotPayoutAvailable(now))
        {
            UiGui.TextDisabled(UiText.F($"Ready to turn in now for {dataCenterName}. Weekly reset at {FormatUtc(ResetDetectionService.GetNextWeeklyReset(now))}."));
        }
        else
        {
            UiGui.TextDisabled(UiText.F($"Ready to purchase now. Payout opens for {dataCenterName} at {FormatUtc(ResetDetectionService.GetNextJumboCactpotPayoutAvailability(now))}."));
        }
    }

    private static string FormatUtc(DateTime timestamp)
    {
        return timestamp == DateTime.MinValue
            ? UiText.T("unknown")
            : timestamp.ToUniversalTime().ToString("yyyy-MM-dd HH:mm 'UTC'", UiText.Current.Culture);
    }

    private static string FormatJumboNumberMode(JumboCactpotNumberMode mode)
    {
        return mode switch
        {
            JumboCactpotNumberMode.Fixed => "Fixed",
            _ => "Random",
        };
    }

    private static string FormatFishingExecutionMode(FishingExecutionMode mode)
        => mode switch
        {
            FishingExecutionMode.AutoRetainerRelogCurrentAccount => "AR postprocess / current account relog",
            _ => "Current character only",
        };

    private static string FormatCharacterListSortMode(CharacterListSortMode mode)
        => mode switch
        {
            CharacterListSortMode.Name => "Name",
            CharacterListSortMode.Server => "Server",
            CharacterListSortMode.CreationDate => "Creation date",
            _ => mode.ToString(),
        };

    private static string FormatFishingReturnDestination(FishingReturnDestination destination)
        => destination switch
        {
            FishingReturnDestination.None => "None",
            FishingReturnDestination.Limsa => "Limsa",
            FishingReturnDestination.FreeCompany => "Free Company",
            FishingReturnDestination.Inn => "Inn",
            FishingReturnDestination.Custom => "Custom",
            _ => "Home",
        };

    private static string GetDefaultFishingReturnCommand(FishingReturnDestination destination)
        => destination switch
        {
            FishingReturnDestination.None => string.Empty,
            FishingReturnDestination.Limsa => "/li limsa",
            FishingReturnDestination.FreeCompany => "/li fc",
            FishingReturnDestination.Inn => "/li inn",
            FishingReturnDestination.Custom => string.Empty,
            _ => "/li home",
        };

    private static string FormatFishingRepairMode(FishingRepairMode mode)
        => mode switch
        {
            FishingRepairMode.Self => "ADS self repair",
            FishingRepairMode.NpcNoInn => "ADS NPC no-inn",
            FishingRepairMode.NpcNoTeleportNoInn => "ADS NPC no-teleport/no-inn",
            FishingRepairMode.NpcWithInn => "ADS NPC with inn",
            _ => "Disabled",
        };

    private void DrawFishingStockCatalogEditor()
    {
        var configuration = plugin.Configuration;
        var configManager = plugin.ConfigManager;
        var changed = false;

        ImGui.Spacing();
        UiGui.Text("Ordered fishing-stock catalog");
        UiGui.TextWrapped(UiText.F($"Sync target account: {GetAccountDisplayName(configManager, configManager.SelectedAccountId)}"));
        UiGui.TextWrapped("Catalog defaults are global. Sync actions apply them to the selected account.");

        for (var index = 0; index < configuration.FishingStockCatalog.Count; index++)
        {
            var row = configuration.FishingStockCatalog[index];
            ImGui.PushID($"FishingCatalog_{row.ItemId}");

            if (UIConstants.Button("-"))
            {
                fishingCatalogRemoveItemId = row.ItemId;
                ImGui.OpenPopup("Remove fishing-stock item?");
            }
            UIConstants.SameLineIfFits("+");
            if (UIConstants.Button("+"))
            {
                pendingFishingCatalogRow = true;
                fishingCatalogSearch = string.Empty;
                focusFishingCatalogSearch = true;
            }
            ImGui.SameLine();
            UiGui.TextWrapped(GetItemName(row.ItemId));

            var target = row.DefaultTarget;
            UIConstants.SetNextItemWidth(GetCompactNumericInputWidth());
            if (UIConstants.InputInt("Default target", ref target))
            {
                row.DefaultTarget = Math.Max(0, target);
                changed = true;
            }
            var defaultMin = row.DefaultMin;
            UIConstants.SetNextItemWidth(GetCompactNumericInputWidth());
            if (UIConstants.InputInt("Default reorder point", ref defaultMin))
            {
                row.DefaultMin = Math.Max(0, defaultMin);
                changed = true;
            }
            if (ImGui.IsItemHovered())
                UiGui.SetTooltip("Default reorder point (0 = buy whenever below target).");
            var enabled = row.DefaultEnabled;
            if (UIConstants.Checkbox("Enabled by default", ref enabled))
            {
                row.DefaultEnabled = enabled;
                changed = true;
            }
            var currentAccount = configManager.GetSelectedAccount();
            var differingRecords = currentAccount == null
                ? 0
                : new[] { currentAccount.DefaultConfig }
                    .Concat(currentAccount.Characters.Values)
                    .Count(record => !FishingStockRowMatches(record, row));
            ImGui.BeginDisabled(currentAccount == null);
            if (UIConstants.Button($"Sync row ({differingRecords})"))
            {
                var count = configManager.SyncFishingStockRowToSelectedAccount(row);
                Plugin.ChatGui.Print($"[Vermaxion] {GetItemName(row.ItemId)} defaults synchronized to {count} current-account records.");
            }

            ImGui.EndDisabled();
            UiGui.TextWrapped(UiText.F($"Affected account: {GetAccountDisplayName(configManager, configManager.SelectedAccountId)}"));
            ImGui.Separator();

            if (UiGui.BeginConfirmationPopup("Remove fishing-stock item?", ImGuiWindowFlags.AlwaysAutoResize))
            {
                UiGui.TextWrapped(UiText.F($"Remove {GetItemName(fishingCatalogRemoveItemId)} from the global catalog?"));
                UiGui.TextWrapped("This also purges its account-default and character values. Re-adding it starts clean.");
                if (UIConstants.Button("Remove"))
                {
                    configManager.RemoveFishingStockCatalogEntry(configuration, fishingCatalogRemoveItemId);
                    fishingCatalogRemoveItemId = 0;
                    ImGui.CloseCurrentPopup();
                }
                UIConstants.SameLineIfFits("Cancel");
                if (UIConstants.Button("Cancel"))
                {
                    fishingCatalogRemoveItemId = 0;
                    ImGui.CloseCurrentPopup();
                }
                ImGui.EndPopup();
            }

            ImGui.PopID();
        }

        if (pendingFishingCatalogRow)
        {
            ImGui.PushID("PendingFishingCatalogRow");
            ImGui.BeginDisabled();
            UIConstants.Button("-");
            ImGui.EndDisabled();
            UIConstants.SameLineIfFits("+");
            if (UIConstants.Button("+"))
            {
                fishingCatalogSearch = string.Empty;
                focusFishingCatalogSearch = true;
            }
            ImGui.SameLine();
            UIConstants.SetNextItemWidth(Math.Max(80f, ImGui.GetContentRegionAvail().X));
            if (focusFishingCatalogSearch)
            {
                ImGui.SetKeyboardFocusHere();
                focusFishingCatalogSearch = false;
            }
            UiGui.InputTextWithHint("##ItemSearch", "Search for an item...", ref fishingCatalogSearch, 128);
            UiGui.TextDisabled("New row defaults: target 99, disabled.");

            if (!string.IsNullOrWhiteSpace(fishingCatalogSearch))
            {
                var query = fishingCatalogSearch.Trim();
                var matches = Plugin.DataManager.GetExcelSheet<Item>()
                    .Where(item => item.RowId != 0 &&
                                   !string.IsNullOrWhiteSpace(item.Name.ToString()) &&
                                   item.Name.ToString().Contains(query, StringComparison.OrdinalIgnoreCase))
                    .Take(20)
                    .ToList();

                if (ImGui.BeginChild("FishingCatalogMatches", new Vector2(0, 120f * UIConstants.Scale), true))
                {
                    foreach (var item in matches)
                    {
                        if (!UiGui.Selectable($"{item.Name}##{item.RowId}"))
                            continue;

                        if (configManager.AddFishingStockCatalogEntry(configuration, item.RowId, 99, false))
                        {
                            pendingFishingCatalogRow = false;
                            fishingCatalogSearch = string.Empty;
                        }
                        else
                        {
                            Plugin.ChatGui.PrintError("[Vermaxion] That item is already in the fishing-stock catalog.");
                        }
                    }
                }
                ImGui.EndChild();
            }

            if (UIConstants.Button("Cancel blank row"))
            {
                pendingFishingCatalogRow = false;
                fishingCatalogSearch = string.Empty;
            }
            ImGui.PopID();
        }
        else if (UIConstants.Button("+ Add fishing-stock item"))
        {
            pendingFishingCatalogRow = true;
            fishingCatalogSearch = string.Empty;
            focusFishingCatalogSearch = true;
        }

        var account = configManager.GetSelectedAccount();
        var allDifferingRecords = account == null
            ? 0
            : new[] { account.DefaultConfig }
                .Concat(account.Characters.Values)
                .Count(record => configuration.FishingStockCatalog.Any(row => !FishingStockRowMatches(record, row)));
        ImGui.BeginDisabled(account == null);
        if (UIConstants.Button($"Sync ALL catalog defaults ({allDifferingRecords})"))
        {
            var count = configManager.SyncAllFishingStockRowsToSelectedAccount(configuration.FishingStockCatalog);
            Plugin.ChatGui.Print($"[Vermaxion] All fishing-stock defaults synchronized to {count} current-account records.");
        }
        ImGui.EndDisabled();
        UiGui.TextWrapped(UiText.F($"Affected account: {GetAccountDisplayName(configManager, configManager.SelectedAccountId)}"));
        UiGui.TextWrapped("Changing a global default does not alter existing account or character values until a row or all-catalog sync is explicitly used.");

        if (changed)
            configuration.Save();
    }

    private static bool FishingStockRowMatches(CharacterConfig config, FishingStockCatalogEntry row)
        => config.FishingStockItems.TryGetValue(row.ItemId, out var stock) &&
           stock.Enabled == row.DefaultEnabled &&
           stock.Target == row.DefaultTarget &&
           stock.Min == row.DefaultMin;

    private string GetItemName(uint itemId)
    {
        var sheet = Plugin.DataManager.GetExcelSheet<Item>();
        return sheet.GetRowOrDefault(itemId)?.Name.ToString() is { Length: > 0 } name
            ? name
            : $"Item {itemId}";
    }

    private void DrawWizardPopup()
    {
        if (activeWizard != null && wizardContextValid?.Invoke() != true)
            CloseWizard();

        if (wizardPopupRequested)
        {
            ImGui.OpenPopup("Setup Wizard");
            wizardPopupRequested = false;
        }

        var open = true;
        if (!UiGui.BeginConfirmationPopup("Setup Wizard", ref open, ImGuiWindowFlags.AlwaysAutoResize))
        {
            CloseWizard();
            return;
        }

        if (!open || activeWizard == null || wizardDraft == null)
        {
            ImGui.CloseCurrentPopup();
            ImGui.EndPopup();
            CloseWizard();
            return;
        }

        UiGui.Text(UiText.F($"{FormatWizardKind(activeWizard.Value)} wizard"));
        UiGui.TextWrapped(UiText.F($"Account: {GetAccountDisplayName(plugin.ConfigManager, plugin.ConfigManager.SelectedAccountId)} - Default Config"));
        ImGui.Separator();
        UiGui.TextWrapped("Changes are staged here. Apply writes only to this account's Default Config and never starts automation.");

        switch (activeWizard.Value)
        {
            case SetupWizardKind.DefaultAndSync:
            {
                var enabled = wizardDraft.Enabled;
                if (UIConstants.Checkbox("Enable inherited character automation", ref enabled))
                    wizardDraft.Enabled = enabled;
                UiGui.TextWrapped("New characters inherit Default Config. Existing characters remain unchanged until you use a row-level sync or Apply Default to ALL in the Default Config view.");
                break;
            }
            case SetupWizardKind.FcBuff:
            {
                var enabled = wizardDraft.EnableFCBuffRefill;
                if (UIConstants.Checkbox("Enable FC Buff", ref enabled))
                    wizardDraft.EnableFCBuffRefill = enabled;
                var allowActivation = wizardDraft.AllowFCBuffActivation;
                if (UIConstants.Checkbox(UIConstants.ConfigLabels.AllowFCBuffActivation, ref allowActivation))
                    wizardDraft.AllowFCBuffActivation = allowActivation;
                var maintainStockTarget = wizardDraft.MaintainFCBuffStockTarget;
                if (UIConstants.Checkbox(UIConstants.ConfigLabels.MaintainFCBuffStockTarget, ref maintainStockTarget))
                    wizardDraft.MaintainFCBuffStockTarget = maintainStockTarget;
                var frequency = wizardDraft.FCBuffFrequency;
                if (UIConstants.BeginCombo("Frequency", frequency.ToString()))
                {
                    foreach (var option in Enum.GetValues<FCBuffFrequency>())
                    {
                        var selected = option == frequency;
                        if (UiGui.Selectable(option.ToString(), selected))
                            wizardDraft.FCBuffFrequency = option;
                        if (selected)
                            ImGui.SetItemDefaultFocus();
                    }
                    ImGui.EndCombo();
                }
                if (UIConstants.Button("Reset saved cadence state on Apply"))
                    wizardFcBuffCadenceResetRequested = true;
                if (wizardFcBuffCadenceResetRequested)
                    UiGui.TextDisabled("Cadence completion state will be reset to due when this wizard is applied.");
                var quantity = wizardDraft.FCBuffPurchaseAttempts;
                if (UIConstants.InputInt(UIConstants.ConfigLabels.MaxPurchaseAttempts, ref quantity))
                    wizardDraft.FCBuffPurchaseAttempts = Math.Clamp(
                        quantity,
                        1,
                        FCBuffRecoveryPolicy.MaxPurchaseAttempts);
                var points = wizardDraft.FCBuffMinPoints;
                if (UIConstants.InputInt("Minimum FC points", ref points))
                    wizardDraft.FCBuffMinPoints = Math.Max(0, points);
                var gil = wizardDraft.FCBuffMinGil;
                if (UIConstants.InputInt("Minimum gil", ref gil))
                    wizardDraft.FCBuffMinGil = Math.Max(0, gil);
                UiGui.TextWrapped("Requires Free Company action access. Target mode buys only the live shortfall and replaces an action this run activates; without it, positive stock still suppresses purchasing. Stock is decremented only after confirmed VERMAXION activation.");
                break;
            }
            case SetupWizardKind.Fishing:
            {
                var enabled = wizardDraft.EnableFishing;
                if (UIConstants.Checkbox("Enable Fishing", ref enabled))
                    wizardDraft.EnableFishing = enabled;
                foreach (var row in plugin.Configuration.FishingStockCatalog)
                {
                    if (!wizardDraft.FishingStockItems.TryGetValue(row.ItemId, out var stock))
                    {
                        stock = new FishingStockSetting
                        {
                            Enabled = row.DefaultEnabled,
                            Target = row.DefaultTarget,
                            Min = row.DefaultMin,
                        };
                        wizardDraft.FishingStockItems[row.ItemId] = stock;
                    }
                    ImGui.PushID($"WizardFishing_{row.ItemId}");
                    var stockEnabled = stock.Enabled;
                    if (UIConstants.Checkbox(GetItemName(row.ItemId), ref stockEnabled))
                        stock.Enabled = stockEnabled;
                    ImGui.Spacing();
                    var target = stock.Target;
                    UIConstants.SetNextItemWidth(72f * UIConstants.Scale);
                    if (UIConstants.InputInt("target", ref target))
                        stock.Target = Math.Max(0, target);
                    ImGui.SameLine();
                    var wizardMin = stock.Min;
                    UIConstants.SetNextItemWidth(72f * UIConstants.Scale);
                    if (UIConstants.InputInt("min", ref wizardMin))
                        stock.Min = Math.Max(0, wizardMin);
                    ImGui.PopID();
                }
                UiGui.TextWrapped("Requires ADS and the listed fishing dependencies. Optional bait purchase failures are reported; Versatile Lure blocks only when none remains.");
                break;
            }
            case SetupWizardKind.RetainerEquipping:
            {
                var enabled = wizardDraft.EnableRetainerEquipping;
                if (UIConstants.Checkbox("Enable Retainer Equipping", ref enabled))
                    wizardDraft.EnableRetainerEquipping = enabled;
                var sourceMode = wizardDraft.RetainerGearSourceMode;
                if (UIConstants.BeginCombo("Gear source", FormatRetainerGearSourceMode(sourceMode)))
                {
                    foreach (var mode in Enum.GetValues<RetainerGearSourceMode>())
                    {
                        var selected = mode == sourceMode;
                        if (UiGui.Selectable(FormatRetainerGearSourceMode(mode), selected))
                            wizardDraft.RetainerGearSourceMode = mode;
                        if (selected)
                            ImGui.SetItemDefaultFocus();
                    }
                    ImGui.EndCombo();
                }
                var nonUnique = wizardDraft.RetainerGearNonUniqueOnly;
                if (UIConstants.Checkbox("Use non-unique items only", ref nonUnique))
                    wizardDraft.RetainerGearNonUniqueOnly = nonUnique;
                var combatTarget = wizardDraft.RetainerCombatItemLevelTarget;
                if (UIConstants.InputInt("Combat item-level target", ref combatTarget))
                    wizardDraft.RetainerCombatItemLevelTarget = Math.Max(0, combatTarget);
                var perceptionTarget = wizardDraft.RetainerGatheringPerceptionTarget;
                if (UIConstants.InputInt("Gathering Perception target", ref perceptionTarget))
                    wizardDraft.RetainerGatheringPerceptionTarget = Math.Max(0, perceptionTarget);
                UiGui.TextWrapped("Only AutoRetainer-enabled retainers are touched. Player-equipped items are excluded. Venture reassignment suppression is temporary and restored to its prior state.");
                break;
            }
        }

        ImGui.Separator();
        var account = plugin.ConfigManager.GetSelectedAccount();
        var impact = account == null
            ? new List<SetupWizardFieldChange>()
            : SetupWizardPolicy.GetImpact(activeWizard.Value, account.DefaultConfig, wizardDraft).ToList();
        if (activeWizard == SetupWizardKind.FcBuff && wizardFcBuffCadenceResetRequested)
        {
            impact.Add(new SetupWizardFieldChange(
                "FCBuffCadenceState",
                "Cadence completion state",
                "Saved",
                "Due"));
        }
        UiGui.Text("Changes to Account default");
        if (impact.Count == 0)
        {
            UiGui.TextDisabled("No fields will change.");
        }
        else if (ImGui.BeginTable(
                     "WizardImpact",
                     3,
                     ImGuiTableFlags.Borders |
                     ImGuiTableFlags.RowBg |
                     ImGuiTableFlags.ScrollY |
                     ImGuiTableFlags.SizingStretchProp,
                     new Vector2(0, Math.Min(180f, 28f + impact.Count * 24f))))
        {
            ImGui.TableSetupScrollFreeze(0, 1);
            ImGui.TableSetupColumn("Field", ImGuiTableColumnFlags.WidthStretch, 1.4f);
            ImGui.TableSetupColumn("Current", ImGuiTableColumnFlags.WidthStretch, 1f);
            ImGui.TableSetupColumn("Staged", ImGuiTableColumnFlags.WidthStretch, 1f);
            UiGui.TableHeadersRow();
            foreach (var change in impact)
            {
                ImGui.TableNextRow();
                ImGui.TableSetColumnIndex(0);
                UiGui.TextWrapped(change.Label);
                ImGui.TableSetColumnIndex(1);
                UiGui.TextWrapped(change.Before);
                ImGui.TableSetColumnIndex(2);
                UiGui.TextWrapped(change.After);
            }
            ImGui.EndTable();
        }

        ImGui.Separator();
        ImGui.BeginDisabled(impact.Count == 0);
        if (UIConstants.Button("Apply to account default"))
        {
            if (ApplyWizard(applyToAllCharacters: false))
            {
                ImGui.CloseCurrentPopup();
                CloseWizard();
            }
        }
        UIConstants.SameLineIfFits("Apply default to all characters");
        if (UIConstants.Button("Apply default to all characters"))
        {
            if (ApplyWizard(applyToAllCharacters: true))
            {
                ImGui.CloseCurrentPopup();
                CloseWizard();
            }
        }
        ImGui.EndDisabled();
        UIConstants.SameLineIfFits("Cancel");
        if (UIConstants.Button("Cancel"))
        {
            ImGui.CloseCurrentPopup();
            CloseWizard();
        }

        ImGui.EndPopup();
    }

    private bool ApplyWizard(bool applyToAllCharacters)
    {
        if (activeWizard == null || wizardDraft == null || wizardContextValid?.Invoke() != true)
            return false;

        var account = plugin.ConfigManager.GetSelectedAccount();
        if (account == null)
        {
            Plugin.ChatGui.PrintError("[Vermaxion] Select an account before applying a setup wizard.");
            return false;
        }

        SetupWizardPolicy.Apply(activeWizard.Value, wizardDraft, account.DefaultConfig);
        if (activeWizard == SetupWizardKind.FcBuff && wizardFcBuffCadenceResetRequested)
            account.DefaultConfig.ResetFCBuffState();

        plugin.ConfigManager.SaveSelectedAccount();
        var appliedCharacterCount = applyToAllCharacters
            ? RunConfigMutationWithTargetPause(
                plugin.ConfigManager.ApplyDefaultToAllCharacters,
                "setup wizard default applied to all characters")
            : 0;
        if (applyToAllCharacters && activeWizard == SetupWizardKind.FcBuff && wizardFcBuffCadenceResetRequested)
        {
            foreach (var character in account.Characters.Values)
                character.ResetFCBuffState();
            plugin.ConfigManager.SaveSelectedAccount();
        }
        plugin.Configuration.SetupWizardCompleted = true;
        plugin.Configuration.SetupWizardStateMigrated = true;
        plugin.Configuration.Save();
        Plugin.ChatGui.Print(applyToAllCharacters
            ? $"[Vermaxion] Setup wizard applied to this account's Default Config and {appliedCharacterCount} characters."
            : "[Vermaxion] Setup wizard applied to this account's Default Config. Existing characters were not changed.");
        return true;
    }

    private void CloseWizard()
    {
        activeWizard = null;
        wizardDraft = null;
        wizardPopupRequested = false;
        wizardFcBuffCadenceResetRequested = false;
        wizardContextValid = null;
    }

    private static string PvpEnableWarning(string mode)
        => $"Other players may be watching for automated play in {mode}. Enable it anyway?";

    private static string GetPvpEnableWarning(CharacterConfig? source, IEnumerable<CharacterConfig>? targets,
        Action<CharacterConfig, CharacterConfig> copy)
    {
        if (source == null || targets == null) return string.Empty;
        var frontline = false;
        var rivalWings = false;
        foreach (var target in targets)
        {
            var projected = target.Clone();
            copy(source, projected);
            frontline |= !target.EnableNagYourMomFrontline && projected.EnableNagYourMomFrontline;
            rivalWings |= !target.EnableNagYourMomRivalWings && projected.EnableNagYourMomRivalWings;
        }
        var warnings = new List<string>();
        if (frontline) warnings.Add(PvpEnableWarning(UIConstants.ConfigLabels.NagYourMomFrontline));
        if (rivalWings) warnings.Add(PvpEnableWarning(UIConstants.ConfigLabels.NagYourMomRivalWings));
        return string.Join("\n\n", warnings);
    }

    private Func<bool> CaptureConfigurationContext()
    {
        var manager = plugin.ConfigManager;
        var accountId = manager.SelectedAccountId;
        var characterKey = manager.SelectedCharacterKey;
        var account = manager.GetSelectedAccount();
        var profile = account == null ? null : manager.GetSelectedConfig();
        return () => manager.SelectedAccountId == accountId
            && manager.SelectedCharacterKey == characterKey
            && ReferenceEquals(manager.GetSelectedAccount(), account)
            && (account == null || ReferenceEquals(manager.GetSelectedConfig(), profile));
    }

    private void RequestConfirmation(string title, string message, System.Action action, Func<string>? warning = null)
    {
        confirmationTitle = title;
        confirmationMessage = message;
        confirmedAction = action;
        confirmationContextValid = CaptureConfigurationContext();
        confirmationWarning = warning;
        confirmationPopupRequested = true;
    }

    private void ClearConfirmation()
    {
        confirmedAction = null;
        confirmationContextValid = null;
        confirmationWarning = null;
        confirmationPopupRequested = false;
    }

    private void DrawConfirmationPopup()
    {
        if (confirmedAction != null && confirmationContextValid?.Invoke() != true)
            ClearConfirmation();

        if (confirmationPopupRequested)
        {
            ImGui.OpenPopup("Confirm configuration action");
            confirmationPopupRequested = false;
        }

        ImGui.SetNextWindowSize(new Vector2(ImGui.GetFontSize() * 34f, 0), ImGuiCond.Always);
        var open = true;
        if (!UiGui.BeginConfirmationPopup(
                "Confirm configuration action",
                ref open,
                ImGuiWindowFlags.AlwaysAutoResize))
        {
            ClearConfirmation();
            return;
        }

        if (!open || confirmedAction == null || ImGui.IsKeyPressed(ImGuiKey.Escape))
        {
            ClearConfirmation();
            ImGui.CloseCurrentPopup();
            ImGui.EndPopup();
            return;
        }

        UiGui.Text(confirmationTitle);
        ImGui.Separator();
        if (confirmationMessage.Length > 0) UiGui.TextWrapped(confirmationMessage);
        var warning = confirmationWarning?.Invoke() ?? string.Empty;
        if (warning.Length > 0)
        {
            ImGui.Spacing();
            UiGui.TextWrapped(warning);
        }
        ImGui.Spacing();
        if (UIConstants.Button(warning.Length > 0 ? "Yes" : "Confirm"))
        {
            var action = confirmedAction;
            ClearConfirmation();
            action?.Invoke();
            ImGui.CloseCurrentPopup();
        }
        ImGui.SameLine();
        if (UIConstants.Button(warning.Length > 0 ? "No" : "Cancel"))
        {
            ClearConfirmation();
            ImGui.CloseCurrentPopup();
        }

        ImGui.EndPopup();
    }

    private static string FormatOceanFishingProvider(OceanFishingProvider provider)
        => provider switch
        {
            OceanFishingProvider.AutoHookAutoOceanFish => "AutoHook AutoOceanFish",
            _ => "VerMAXION + AutoHook",
        };

    private static string FormatWizardKind(SetupWizardKind kind)
        => kind switch
        {
            SetupWizardKind.FcBuff => "FC Buff",
            SetupWizardKind.Fishing => "Fishing",
            SetupWizardKind.RetainerEquipping => "Retainer Equipping",
            _ => "Default & Sync",
        };

    private static string FormatRetainerGearSourceMode(RetainerGearSourceMode mode)
        => mode switch
        {
            RetainerGearSourceMode.IgnoreArmory => "Ignore Armoury Chest",
            RetainerGearSourceMode.IgnoreGearset => "Ignore saved gearsets",
            RetainerGearSourceMode.AllGear => "All inventory and Armoury gear",
            _ => mode.ToString(),
        };
}
