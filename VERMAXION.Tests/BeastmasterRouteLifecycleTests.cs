extern alias live;
extern alias host;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Resources;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Gui = host::FFXIVClientStructs.FFXIV.Component.GUI;
using NativeGame = host::FFXIVClientStructs.FFXIV.Client.Game;
using NativeGameUi = host::FFXIVClientStructs.FFXIV.Client.Game.UI;
using NativeEvent = host::FFXIVClientStructs.FFXIV.Client.Game.Event;
using NativeInstance = host::FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;
using NativeUi = host::FFXIVClientStructs.FFXIV.Client.UI;
using Newtonsoft.Json.Linq;
using Xunit;

namespace VERMAXION.Tests;

// This collection changes only synthetic, process-local host services and restores
// them afterwards. It must not overlap other tests that replace host services.
[CollectionDefinition("Beastmaster production host", DisableParallelization = true)]
public sealed class BeastmasterProductionHostCollection { }

[Collection("Beastmaster production host")]
public sealed class BeastmasterRouteLifecycleTests
{
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly Assembly Production = typeof(live::VERMAXION.Plugin).Assembly;
    private static readonly Type ServiceType = Production.GetType("VERMAXION.Beastmaster.BeastmasterService", true)!;
    private static readonly Type RouteType = Production.GetType("VERMAXION.Beastmaster.BeastmasterRoute", true)!;

    [Theory]
    [InlineData(1u, 51734u, 0, true, false)]
    [InlineData(2u, 51734u, 9, true, false)]
    [InlineData(3u, 51735u, 10, true, true)]
    [InlineData(4u, 51735u, 11, true, true)]
    [InlineData(5u, 51735u, 0, false, false)]
    [InlineData(1u, 51734u, -1, true, false)]
    public void FarmingCurrencyUsesTheRealCompletedBoardBoundaryAndRetainsExistingBoardTeamAndLootChoices(
        uint board, uint rewardId, int held, bool loaded, bool reached)
    {
        using var host = new HostFixture();
        var service = PrepareFarmingBoundary(host, live::VERMAXION.Beastmaster.BeastmasterRunGoal.CurrencyTarget, board, reached ? 3 : 1);
        var settings = Read<live::VERMAXION.Beastmaster.BeastmasterSettings>(service, "Settings");
        settings.GoalRewardItemId = rewardId;
        host.EnableGoalReaders();
        host.CurrencyLoaded = loaded;
        host.CurrencyAmount = held;
        Invoke(service, "FinishRun");
        Assert.Equal("Complete", Field(service, "State")!.ToString());
        Assert.Equal(1, Read<int>(service, "CurrentRun"));
        Assert.True(Read<bool>(service, "BoardRunCompleted"));
        Assert.Equal(reached ? "Farming target reached." : loaded && held >= 0
            ? "Board allowance complete; farming target not reached."
            : "Board allowance complete; farming progress is unconfirmed.", Read<string>(service, "StatusText"));
        var progress = Read<live::VERMAXION.Beastmaster.BeastmasterGoalProgress>(service, "DisplayGoalProgress");
        Assert.Equal(loaded && held >= 0 ? live::VERMAXION.Beastmaster.BeastmasterGoalReadState.Observed
            : live::VERMAXION.Beastmaster.BeastmasterGoalReadState.Unknown, progress.State);
        if (loaded && held >= 0) Assert.Equal((uint)held, progress.Current);
        Assert.Equal(loaded ? 1 : 0, host.CurrencyReads);
        Assert.True(host.CurrencyReadFlagsValid);
        if (loaded) Assert.Equal(rewardId, host.LastCurrencyItemId);
        Assert.Equal(0, host.AchievementRequests);
        Assert.Equal(board, settings.Board);
        Assert.Equal(new uint[] { 13, 20, 27 }, settings.CustomTeam);
        Assert.False(settings.Loot);
        Assert.False(settings.Treasure);
        Assert.False(settings.Shop);
        Assert.Empty(host.OpenedBoards);
    }

    [Theory]
    [InlineData(0u, false)]
    [InlineData(2u, true)]
    [InlineData(3u, true)]
    public void FarmingAchievementRequiresOwnNativeRequestThenExactLoadedProgress(uint current, bool reached)
    {
        using var host = new HostFixture();
        var service = PrepareFarmingBoundary(host, live::VERMAXION.Beastmaster.BeastmasterRunGoal.LegendaryAchievement, 2, 1);
        host.EnableGoalReaders();
        var entry = live::VERMAXION.Beastmaster.BeastmasterSelection.LegendaryAchievements.First(achievement => achievement.Maximum >= 3);
        var settings = Read<live::VERMAXION.Beastmaster.BeastmasterSettings>(service, "Settings");
        settings.GoalAchievementId = entry.Id;
        Invoke(service, "FinishRun");
        Assert.Equal(1, host.AchievementRequests);
        Assert.Equal(entry.Id, host.LastAchievementRequest);
        Assert.Equal("Leaving", Field(service, "State")!.ToString());
        Assert.Equal(live::VERMAXION.Beastmaster.BeastmasterGoalReadState.Pending,
            Read<live::VERMAXION.Beastmaster.BeastmasterGoalProgress>(service, "DisplayGoalProgress").State);
        Invoke(service, "FinishRun");
        Assert.Equal(1, host.AchievementRequests);
        host.SetGoalAchievement(2, entry.Id, current, entry.Maximum);
        Invoke(service, "FinishRun");
        Assert.Equal("Complete", Field(service, "State")!.ToString());
        Assert.Equal(reached ? "Farming target reached." : "Board allowance complete; farming target not reached.",
            Read<string>(service, "StatusText"));
        Assert.Equal(live::VERMAXION.Beastmaster.BeastmasterGoalReadState.Observed,
            Read<live::VERMAXION.Beastmaster.BeastmasterGoalProgress>(service, "DisplayGoalProgress").State);
        Assert.Equal(1, host.AchievementRequests);
    }

    [Theory]
    [InlineData("foreign requested")]
    [InlineData("old same-ID loaded")]
    [InlineData("wrong requested ID")]
    [InlineData("wrong loaded ID")]
    [InlineData("zero maximum")]
    [InlineData("current beyond maximum")]
    [InlineData("target beyond maximum")]
    [InlineData("replaced request")]
    public void FarmingAchievementRejectsUnownedStaleAndMalformedNativeProgress(string obstruction)
    {
        using var host = new HostFixture();
        var service = PrepareFarmingBoundary(host, live::VERMAXION.Beastmaster.BeastmasterRunGoal.LegendaryAchievement, 3, 1);
        host.EnableGoalReaders();
        var entry = live::VERMAXION.Beastmaster.BeastmasterSelection.LegendaryAchievements.First(achievement => achievement.Maximum >= 3);
        Read<live::VERMAXION.Beastmaster.BeastmasterSettings>(service, "Settings").GoalAchievementId = entry.Id;
        if (obstruction == "foreign requested") host.SetGoalAchievement(1, entry.Id + 1, 7, 100);
        if (obstruction == "wrong requested ID") host.GoalRequestedIdOverride = entry.Id + 1;
        if (obstruction == "old same-ID loaded")
        {
            host.SetGoalAchievement(2, entry.Id, 2, entry.Maximum);
            host.AchievementRequestEntersPending = false;
        }
        Invoke(service, "FinishRun");
        if (obstruction is not ("foreign requested" or "old same-ID loaded" or "wrong requested ID"))
        {
            host.SetGoalAchievement(obstruction == "replaced request" ? 1 : 2,
                obstruction is "wrong loaded ID" or "replaced request" ? entry.Id + 1 : entry.Id,
                obstruction == "current beyond maximum" ? entry.Maximum + 1 : 2,
                obstruction == "zero maximum" ? 0 : obstruction == "target beyond maximum" ? 1 : entry.Maximum);
            Invoke(service, "FinishRun");
        }
        Assert.Equal("Complete", Field(service, "State")!.ToString());
        Assert.Equal("Board allowance complete; farming progress is unconfirmed.", Read<string>(service, "StatusText"));
        Assert.Equal(live::VERMAXION.Beastmaster.BeastmasterGoalReadState.Unknown,
            Read<live::VERMAXION.Beastmaster.BeastmasterGoalProgress>(service, "DisplayGoalProgress").State);
        Assert.Equal(obstruction == "foreign requested" ? 0 : 1, host.AchievementRequests);
        if (obstruction == "foreign requested") Assert.Equal((1, entry.Id + 1, 7u, 100u), host.GoalAchievement);
    }

    [Theory]
    [InlineData("character")]
    [InlineData("character round trip")]
    [InlineData("identity gap")]
    [InlineData("run")]
    [InlineData("board")]
    [InlineData("target")]
    [InlineData("settings reference")]
    [InlineData("native context")]
    public void FarmingAchievementCannotCompleteAReplacedBoardOrOwnerContext(string replacement)
    {
        using var host = new HostFixture();
        var service = PrepareFarmingBoundary(host, live::VERMAXION.Beastmaster.BeastmasterRunGoal.LegendaryAchievement, 4, 1);
        host.EnableGoalReaders();
        var settings = Read<live::VERMAXION.Beastmaster.BeastmasterSettings>(service, "Settings");
        var entry = live::VERMAXION.Beastmaster.BeastmasterSelection.LegendaryAchievements.First(achievement => achievement.Maximum >= 3);
        settings.GoalAchievementId = entry.Id;
        Invoke(service, "FinishRun");
        host.SetGoalAchievement(2, entry.Id, 2, entry.Maximum);
        switch (replacement)
        {
            case "character": host.Character++; break;
            case "character round trip": host.Character++; Invoke(service, "Update"); host.Character--; break;
            case "identity gap": host.PlayerLoaded = false; Invoke(service, "Update"); host.PlayerLoaded = true; break;
            case "run": Set(service, "CurrentRun", 2); break;
            case "board": settings.Board = 5; break;
            case "target": settings.GoalTargetAmount = 1; break;
            case "settings reference": Set(service, "runSettings", settings.Clone()); break;
            case "native context": host.ReplaceGoalUi(); host.SetGoalAchievement(2, entry.Id, 2, entry.Maximum); break;
        }
        Assert.True((bool)Invoke(service, "ReadTargetGoalAfterBoard")!);
        Assert.True((bool)Invoke(service, "ReadTargetGoalAfterBoard")!);
        Assert.Equal(live::VERMAXION.Beastmaster.BeastmasterGoalReadState.Unknown,
            Read<live::VERMAXION.Beastmaster.BeastmasterGoalProgress>(service, "goalProgress").State);
        Assert.Equal(1, host.AchievementRequests);
        Assert.Equal("Leaving", Field(service, "State")!.ToString());
    }

    [Fact]
    public void ManualStopAfterBoardPrecedesFarmingProgressRequests()
    {
        using var host = new HostFixture();
        var service = PrepareFarmingBoundary(host, live::VERMAXION.Beastmaster.BeastmasterRunGoal.LegendaryAchievement, 5, 3);
        host.EnableGoalReaders();
        Set(service, "StopAfterNextOutcome", true);
        Invoke(service, "FinishRun");
        Assert.Equal(0, host.AchievementRequests);
        Assert.Equal(0, host.CurrencyReads);
        Assert.Equal("Idle", Field(service, "State")!.ToString());
        Assert.Equal("Stopped after a clear; left the Crucible.", Read<string>(service, "StatusText"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LegendaryGoalCannotAdoptADifferentLiveBoardBeforeOrDuringARun(bool active)
    {
        using var host = new HostFixture { Territory = 1340 };
        host.EnableNativeUi();
        host.EnableBeastmasterJob();
        var service = host.CreateService();
        var settings = new live::VERMAXION.Beastmaster.BeastmasterSettings
        { Goal = live::VERMAXION.Beastmaster.BeastmasterRunGoal.LegendaryAchievement,
          GoalAchievementId = 4044, GoalTargetAmount = 1, Board = 1 };
        if (active)
        {
            Set(service, "runSettings", settings);
            Set(service, "owner", host.Character);
            Set(service, "CurrentRun", 3);
            Set(service, "operatorStopped", false);
            Set(service, "State", Enum.Parse(ServiceType.GetNestedType("RunState", BindingFlags.NonPublic)!, "Running"));
            Assert.False((bool)Invoke(service, "RestartFromCurrent", settings, true, false)!);
            Assert.Same(settings, Field(service, "runSettings"));
            Assert.Equal(1u, settings.Board);
            Assert.Equal(3, Read<int>(service, "CurrentRun"));
            Assert.Equal("Running", Field(service, "State")!.ToString());
        }
        else
        {
            object?[] arguments = [settings, false, null];
            Assert.False((bool)Invoke(service, "CanStartConfigured", arguments)!);
            Assert.Equal("Select the board named by the Legendary achievement.", arguments[2]);
            Assert.Null(Field(service, "runSettings"));
        }
        Assert.Empty(host.OpenedBoards);
    }

    private static object PrepareFarmingBoundary(HostFixture host,
        live::VERMAXION.Beastmaster.BeastmasterRunGoal goal, uint board, int allowance)
    {
        host.Territory = 148;
        host.EnableNativeUi();
        host.EnableIdleDutyQueue();
        var service = host.CreateService();
        host.EnableBattle(service);
        var settings = new live::VERMAXION.Beastmaster.BeastmasterSettings
        {
            Goal = goal, GoalTargetAmount = goal == live::VERMAXION.Beastmaster.BeastmasterRunGoal.CurrencyTarget ? 10u : 2u,
            GoalRewardItemId = 51734, Board = board, RunCount = allowance,
            TeamMode = live::VERMAXION.Beastmaster.CrucibleTeamMode.Custom, CustomTeam = [13, 20, 27],
            Loot = false, Treasure = false, Shop = false,
        };
        Set(service, "runSettings", settings);
        Set(service, "owner", host.Character);
        Set(service, "operatorStopped", false);
        Set(service, "CurrentRun", 1);
        Set(service, "resultSeen", true);
        Set(service, "resultRanksObserved", true);
        Set(service, "State", Enum.Parse(ServiceType.GetNestedType("RunState", BindingFlags.NonPublic)!, "Leaving"));
        Invoke(service, "RememberRunDisplay", false);
        return service;
    }

    [Fact]
    public void CheckboxTestsSwitchAcrossAllFiveBoardsWithoutRegisteringTeamsOrEntering()
    {
        using var host = new HostFixture();
        host.Territory = 148;
        host.EnableNativeUi();
        var layout = host.AddRankingCheckbox(true);
        var party = host.AddRegistrationWindow("XBMPetParty");
        var list = host.AddRegistrationWindow("XBMStageList");
        host.ShowAddon(list, false);
        var service = host.CreateService();
        foreach (var board in new uint[] { 1, 2, 3, 4, 5 })
        {
            var settings = live::VERMAXION.Beastmaster.BeastmasterRunSetup.ForBoardTest(new(), board);
            Set(service, "runSettings", settings);
            Set(service, "rankingCheckboxTest", true);
            Set(service, "fastRankScanPending", true);
            Set(service, "boardStep", 0);
            host.AllowOpenBoardUpdate();
            Assert.False((bool)Invoke(service, "OpenBoard", board)!);
            Assert.False(host.IsAddonVisible(party));
            host.AllowOpenBoardUpdate();
            Assert.False((bool)Invoke(service, "OpenBoard", board)!);
            Assert.False(host.IsAddonVisible(layout));
            Assert.False((bool)Invoke(service, "OpenBoard", board)!);
            Assert.False(Read<bool>(service, "fastRankScanPending"));

            host.ShowAddon(list, true);
            host.AllowOpenBoardUpdate();
            Assert.False((bool)Invoke(service, "OpenBoard", board)!);
            host.AllowOpenBoardUpdate();
            Assert.False((bool)Invoke(service, "OpenBoard", board)!);
            Assert.Equal(board, host.OpenedBoards.Last());
            Assert.True((bool)Invoke(service, "OpenBoard", board)!);
            Invoke(service, "BoardRegistrationOpened");
            Assert.Equal("Confirming", Field(service, "State")!.ToString());
            // The native team has no fields. Checkbox tests must not read or
            // rewrite it, even when moving from First Board to Second Board.
            Assert.True((bool)Invoke(service, "ValidateEntryTeam")!);
            var submitted = false;
            Assert.False(host.EnsureRanking(layout, ref submitted));
            Assert.True(host.EnsureRanking(layout, ref submitted));
            host.SubmitPrepared(service, layout, true);
            Assert.Equal("Complete", Field(service, "State")!.ToString());
            Assert.True(host.IsAddonVisible(layout));
            Assert.Equal(0, host.ChallengeCallbacks);
            Assert.Equal(0, host.TeamPreparationCallbacks);
            Assert.Null(Field(service, "entryAttempt"));
            Assert.False(Read<bool>(service, "BoardRunCompleted"));
        }
        Assert.Equal(new uint[] { 1, 2, 3, 4, 5 }, host.OpenedBoards);
        Assert.Equal(10, host.RankingInputs.Count);
        Assert.Equal(10, host.ClosedRegistrationWindows);
    }

    [Fact]
    public void TeamAdditionWaitsForTemporaryBestiaryReadinessWithinTheExistingLimit()
    {
        using var host = new HostFixture();
        host.EnableNativeUi();
        var notebook = host.AddRegistrationWindow("XBMMonsterNotebook");
        host.SetAddonReady(notebook, false);
        var service = host.CreateService();
        var setup = Field(service, "teamSetup")!;
        var now = DateTime.UtcNow;
        Set(setup, "goal", new List<uint> { 11, 19, 32 });
        var batch = (List<uint>)Field(setup, "batch")!;
        batch.Add(11);
        Set(setup, "step", Enum.Parse(setup.GetType().GetNestedType("Step", BindingFlags.NonPublic)!, "AddBatch"));
        Set(setup, "stepSince", now);
        var team = new List<uint> { 19, 32 };
        Assert.False((bool)Invoke(setup, "AddBatch", team, now.AddMilliseconds(100))!);
        Assert.False((bool)Invoke(setup, "AddBatch", team, now.AddSeconds(1))!);
        Assert.Null(Field(setup, "Error"));
        Assert.Equal(new uint[] { 11 }, batch);
        Assert.True((bool)Invoke(setup, "AddBatch", team, now.AddSeconds(6))!);
        Assert.Equal("Team setup stopped because a native window did not finish updating.", Field(setup, "Error"));
        Assert.Equal(0, host.TeamPreparationCallbacks);
        Assert.Equal(0, host.ChallengeCallbacks);
        Assert.Null(Field(service, "entryAttempt"));
        Assert.True(host.IsAddonVisible(notebook));
    }

    [Fact]
    public void OrdinaryRegistrationStillPreparesAndValidatesTheTeam()
    {
        using var host = new HostFixture();
        host.EnableNativeUi();
        var service = host.CreateService();
        Invoke(service, "BoardRegistrationOpened");
        Assert.Equal("SettingTeam", Field(service, "State")!.ToString());
        Assert.False((bool)Invoke(service, "ValidateEntryTeam")!);
        Assert.Equal(0, host.ChallengeCallbacks);
        Assert.Null(Field(service, "entryAttempt"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CheckboxTestSubmissionBoundaryNeverConfirmsOrCreatesAnEntryEvenIfNativeStateReportsChecked(bool nativeChecked)
    {
        using var host = new HostFixture();
        host.EnableNativeUi();
        var layout = host.AddRankingCheckbox(false);
        var service = host.CreateService();
        Set(service, "rankingCheckboxTest", true);
        Set(service, "rankedEntryClickSubmitted", true);
        host.SubmitPrepared(service, layout, nativeChecked);
        Assert.Equal(0, host.ChallengeCallbacks);
        Assert.Null(Field(service, "entryAttempt"));
        Assert.Equal("Complete", Field(service, "State")!.ToString());
        Assert.False(Read<bool>(service, "BoardRunCompleted"));
        Assert.False(Read<bool>(service, "completionCommandPending"));
        Assert.True(host.IsAddonVisible(layout));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OrdinarySubmissionStillRequiresReadyRankingAndUsesTheNormalConfirmBoundary(bool rankingReady)
    {
        using var host = new HostFixture();
        host.EnableNativeUi();
        var layout = host.AddRankingCheckbox(false);
        var service = host.CreateService();
        host.SubmitPrepared(service, layout, rankingReady);
        Assert.Equal(rankingReady ? 1 : 0, host.ChallengeCallbacks);
        Assert.Equal(rankingReady, Field(service, "entryAttempt") != null);
    }

    [Fact]
    public void CheckboxTestCannotAdoptOrConfirmAnEntryPrompt()
    {
        using var host = new HostFixture();
        host.Territory = 148;
        host.EnableNativeUi();
        host.AddYesNo();
        var service = host.CreateService();
        Set(service, "rankingCheckboxTest", true);
        Set(service, "operatorStopped", false);
        Set(service, "State", Enum.Parse(ServiceType.GetNestedType("RunState", BindingFlags.NonPublic)!, "Confirming"));
        Assert.False((bool)Invoke(service, "TryConfirmEntryPrompt")!);
        Assert.Equal(0, host.YesClicks);
        Assert.Null(Field(service, "entryAttempt"));
        Assert.Equal("Confirming", Field(service, "State")!.ToString());
    }

    [Fact]
    public void LockedThirdDegreeCheckboxTestCannotDispatchOrReportSuccess()
    {
        using var host = new HostFixture();
        host.SetHigherDegreesUnlocked(false);
        var service = host.CreateService();
        var shared = new live::VERMAXION.Beastmaster.BeastmasterSettings();
        var settings = live::VERMAXION.Beastmaster.BeastmasterRunSetup.ForBoardTest(shared, 1);
        object?[] readiness = [settings, null];
        Assert.False((bool)Invoke(service, "CanStartBoardTest", readiness)!);
        Assert.Equal("Difficulty 3 requires completion of quest 71045.", readiness[1]);
        Assert.False((bool)Invoke(service, "StartRankingCheckboxTest", shared, 1u)!);
        Assert.Equal("Idle", Field(service, "State")!.ToString());
        Assert.DoesNotContain("reports checked", Read<string>(service, "StatusText"));
        Assert.Empty(host.RankingInputs);
        Assert.Equal(0, host.ChallengeCallbacks);
        Assert.Null(Field(service, "entryAttempt"));
    }

    [Fact]
    public void CheckboxPreparationFailureEndsTheTestWithoutRecoveryOrEntry()
    {
        using var host = new HostFixture();
        host.EnableNativeUi();
        var service = host.CreateService();
        Set(service, "rankingCheckboxTest", true);
        Set(service, "operatorStopped", false);
        Invoke(service, "Fail", "Synthetic unavailable ranking control.");
        Assert.Equal("Complete", Field(service, "State")!.ToString());
        Assert.Equal(0, host.ChallengeCallbacks);
        Assert.Null(Field(service, "entryAttempt"));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public void RankedEntryUsesComponentInputAndWaitsForIndependentNativeAcknowledgement(bool nativeAccepts, bool wasDispatching)
    {
        using var host = new HostFixture();
        host.EnableNativeUi();
        host.NativeEventDispatchEnabled = wasDispatching;
        var layout = host.AddRankingCheckbox(nativeAccepts);
        var submitted = false;
        Assert.False(host.EnsureRanking(layout, ref submitted));
        Assert.True(submitted);
        Assert.Equal(new[] { (Gui.AtkEventType.MouseDown, 351), (Gui.AtkEventType.MouseClick, 517) }, host.RankingInputs);
        Assert.True(host.RankingInputMetadataValid);
        Assert.Equal(wasDispatching, host.NativeEventDispatchEnabled);
        Assert.Equal(nativeAccepts, host.RankingChecked);
        Assert.Equal(nativeAccepts ? 1 : 0, host.RankingOwnerNotifications);
        Assert.Equal(nativeAccepts, host.EnsureRanking(layout, ref submitted));
        Assert.Equal(wasDispatching, host.NativeEventDispatchEnabled);
        Assert.Equal(2, host.RankingInputs.Count);

        // A missing native acknowledgement must never become success or trigger a retry.
        host.RankingChecked = false;
        Assert.False(host.EnsureRanking(layout, ref submitted));
        Assert.False(host.RankingChecked);
        Assert.Equal(2, host.RankingInputs.Count);

        // Each new entry resets preparation, even if the native address is reused.
        submitted = false;
        Assert.False(host.EnsureRanking(layout, ref submitted));
        Assert.Equal(4, host.RankingInputs.Count);
        Assert.Equal(nativeAccepts, host.EnsureRanking(layout, ref submitted));
    }

    [Theory]
    [InlineData("missing down")]
    [InlineData("missing click")]
    [InlineData("duplicate click")]
    [InlineData("foreign listener")]
    [InlineData("global click")]
    [InlineData("disabled")]
    [InlineData("wrong label")]
    [InlineData("dispatch full")]
    public void RankedEntryLeavesUnavailableOrAmbiguousNativeInputUntouched(string defect)
    {
        using var host = new HostFixture();
        host.EnableNativeUi();
        var layout = host.AddRankingCheckbox(true, defect);
        var submitted = false;
        Assert.False(host.EnsureRanking(layout, ref submitted));
        Assert.False(submitted);
        Assert.False(host.RankingChecked);
        Assert.Empty(host.RankingInputs);
    }

    [Fact]
    public void RankedEntryDoesNotToggleAnAlreadyCheckedNativeControl()
    {
        using var host = new HostFixture();
        host.EnableNativeUi();
        var layout = host.AddRankingCheckbox(true);
        host.RankingChecked = true;
        var submitted = false;
        Assert.True(host.EnsureRanking(layout, ref submitted));
        Assert.False(submitted);
        Assert.Empty(host.RankingInputs);
    }

    [Fact]
    public void StationaryRunResumesAtThirtySecondsAndSpacesFurtherAttempts()
    {
        using var host = new HostFixture();
        var service = CreateStationaryRun(host);
        var now = DateTime.UtcNow;

        Assert.False(ShouldResume(now));
        Assert.False(ShouldResume(now.AddMilliseconds(29_999)));
        Assert.True(ShouldResume(now.AddSeconds(30)));
        Assert.False(ShouldResume(now.AddMilliseconds(59_999)));
        Assert.True(ShouldResume(now.AddSeconds(60)));

        bool ShouldResume(DateTime at) => (bool)Invoke(service, "ShouldResumeStationaryRun", at)!;
    }

    [Theory]
    [InlineData(1f, 0f, 0f)]
    [InlineData(0f, 1f, 0f)]
    [InlineData(0f, 0f, 1f)]
    public void MovementOnAnyAxisStartsANewThirtySecondInterval(float x, float y, float z)
    {
        using var host = new HostFixture();
        var service = CreateStationaryRun(host);
        var now = DateTime.UtcNow;
        Assert.False(ShouldResume(now));
        host.Position += new Vector3(x, y, z);
        Assert.False(ShouldResume(now.AddSeconds(29)));
        Assert.False(ShouldResume(now.AddMilliseconds(58_999)));
        Assert.True(ShouldResume(now.AddSeconds(59)));

        bool ShouldResume(DateTime at) => (bool)Invoke(service, "ShouldResumeStationaryRun", at)!;
    }

    [Theory]
    [InlineData("combat")]
    [InlineData("paused")]
    [InlineData("stopped")]
    [InlineData("outside Crucible")]
    [InlineData("different board")]
    [InlineData("outside duty")]
    [InlineData("dead")]
    [InlineData("zoning")]
    [InlineData("logged out")]
    [InlineData("unloaded character")]
    [InlineData("different character")]
    [InlineData("no owner")]
    [InlineData("finished")]
    [InlineData("result seen")]
    [InlineData("result observed")]
    public void IneligibleRunDiscardsStationaryTimeInsteadOfResuming(string reason)
    {
        using var host = new HostFixture();
        var service = CreateStationaryRun(host);
        var now = DateTime.UtcNow;
        Assert.False(ShouldResume(now));
        switch (reason)
        {
            case "combat": host.Conditions.Add("InCombat"); break;
            case "paused": Set(service, "IsPaused", true); break;
            case "stopped": Set(service, "operatorStopped", true); break;
            case "outside Crucible": host.Territory = 1; break;
            case "different board": host.Territory = 1343; break;
            case "outside duty": host.Conditions.Remove("BoundByDuty"); break;
            case "dead": host.PlayerDead = true; break;
            case "zoning": host.Conditions.Add("BetweenAreas"); break;
            case "logged out": host.LoggedIn = false; break;
            case "unloaded character": host.PlayerLoaded = false; break;
            case "different character": host.Character = 18; break;
            case "no owner": Set(service, "owner", 0UL); break;
            case "finished": Set(service, "State", Enum.Parse(ServiceType.GetNestedType("RunState", BindingFlags.NonPublic)!, "Complete")); break;
            case "result seen": Set(service, "resultSeen", true); break;
            case "result observed": Set(service, "ResultObserved", true); break;
        }
        Assert.False(ShouldResume(now.AddMinutes(1)));
        Assert.Equal(default, Read<DateTime>(service, "stationarySince"));

        host.Conditions.Clear(); host.Conditions.Add("BoundByDuty");
        host.Territory = 1342; host.PlayerDead = false; host.LoggedIn = host.PlayerLoaded = true; host.Character = 17;
        Set(service, "IsPaused", false); Set(service, "operatorStopped", false); Set(service, "owner", 17UL);
        Set(service, "State", Enum.Parse(ServiceType.GetNestedType("RunState", BindingFlags.NonPublic)!, "Running"));
        Set(service, "resultSeen", false); Set(service, "ResultObserved", false);
        Assert.False(ShouldResume(now.AddMinutes(1)));
        Assert.False(ShouldResume(now.AddMilliseconds(89_999)));
        Assert.True(ShouldResume(now.AddSeconds(90)));

        bool ShouldResume(DateTime at) => (bool)Invoke(service, "ShouldResumeStationaryRun", at)!;
    }

    [Theory]
    [InlineData("logged out")]
    [InlineData("unloaded character")]
    [InlineData("different character")]
    [InlineData("no owner")]
    public void UpdateIdentityWaitDiscardsAnAlreadyAgedStationaryInterval(string reason)
    {
        using var host = new HostFixture();
        var service = CreateStationaryRun(host);
        Set(service, "stationarySince", DateTime.UtcNow.AddMinutes(-1));
        if (reason == "logged out") host.LoggedIn = false;
        if (reason == "unloaded character") host.PlayerLoaded = false;
        if (reason == "different character") host.Character = 18;
        if (reason == "no owner") Set(service, "owner", 0UL);
        Invoke(service, "Update");
        Assert.Equal(default, Read<DateTime>(service, "stationarySince"));
        Assert.Empty(host.Warnings);
    }

    [Fact]
    public void StationaryUpdateInvokesExistingResumeAndRetainsRunAndPendingMenus()
    {
        using var host = new HostFixture();
        var service = CreateStationaryRun(host);
        var settings = Field(service, "runSettings");
        var menus = Field(service, "menus")!;
        Set(menus, "confirmationWindow", "XBMContentsTreasure");
        Set(menus, "confirmationAddress", (nint)123);
        var readRecovery = Field(service, "registrationReadRecovery")!;
        Invoke(readRecovery, "Ready", "SyntheticTreasure", (nint)1, DateTime.UtcNow);
        Set(service, "CurrentRun", 7);
        Set(service, "completionCommandPending", true);
        Set(service, "StopAfterNextOutcome", true);
        Set(service, "stationaryPosition", host.Position);
        Set(service, "stationarySince", DateTime.UtcNow.AddSeconds(-31));

        Invoke(service, "Update");

        Assert.Single(host.Warnings, message => message.Contains("Stationary for 30 seconds", StringComparison.Ordinal));
        // RestartFromCurrent clears this registration observation before its
        // native BST check; the fixture intentionally has no native job sheet.
        Assert.Null(Field(readRecovery, "window"));
        Assert.Equal(7, Read<int>(service, "CurrentRun"));
        Assert.Same(settings, Field(service, "runSettings"));
        Assert.True(Read<bool>(service, "completionCommandPending"));
        Assert.True(Read<bool>(service, "StopAfterNextOutcome"));
        Assert.False(Read<bool>(service, "resultSeen"));
        Assert.False(Read<bool>(service, "ResultObserved"));
        Assert.False(Read<bool>(service, "BoardRunCompleted"));
        Assert.Same(menus, Field(service, "menus"));
        Assert.Equal("XBMContentsTreasure", Field(menus, "confirmationWindow"));
        Assert.Equal((nint)123, Field(menus, "confirmationAddress"));
    }

    private static object CreateStationaryRun(HostFixture host)
    {
        host.Territory = 1342; host.Position = new(-695, 0, -16);
        host.Conditions.Add("BoundByDuty");
        var service = host.CreateService();
        Set(service, "runSettings", new live::VERMAXION.Beastmaster.BeastmasterSettings { Board = 4 });
        Set(service, "owner", 17UL); Set(service, "operatorStopped", false);
        Set(service, "State", Enum.Parse(ServiceType.GetNestedType("RunState", BindingFlags.NonPublic)!, "Running"));
        return service;
    }

    [Theory]
    [InlineData(4u, 7, true)]
    [InlineData(4u, 7, false)]
    [InlineData(1u, 1, true)]
    [InlineData(1u, 1, false)]
    public void I715SettledNavigationDoesNotStrandReattachedStandardBoard(uint board, int waypoint, bool stationary)
    {
        using var host = new HostFixture { Territory = 1338 + board };
        host.EnableBeastmasterJob();
        host.Conditions.Add("BoundByDuty");
        var service = host.CreateService();
        host.EnemyHp = 0;
        host.EnableBattle(service);
        var settings = new live::VERMAXION.Beastmaster.BeastmasterSettings
        {
            Board = board, Degree = live::VERMAXION.Beastmaster.CrucibleDegree.Standard,
            Goal = live::VERMAXION.Beastmaster.BeastmasterRunGoal.TrainOwned,
            TeamMode = live::VERMAXION.Beastmaster.CrucibleTeamMode.Leveling,
            LevelingMode = live::VERMAXION.Beastmaster.CrucibleLevelingMode.Full,
            TrainingTargetRank = 25, RunCount = 12,
        };
        Set(service, "runSettings", settings);
        Set(service, "owner", 17UL); Set(service, "operatorStopped", false);
        Set(service, "CurrentRun", 7);
        Set(service, "StopAfterNextOutcome", true);
        Set(service, "State", Enum.Parse(ServiceType.GetNestedType("RunState", BindingFlags.NonPublic)!, "Running"));
        var oldRoute = CreateRoute(service, host.Territory);
        Set(oldRoute, "Step", waypoint);
        Set(service, "route", oldRoute);
        var action = ((JArray)Field(oldRoute, "actions")!)[waypoint]!;
        Assert.Equal("MoveTo", action.Value<string>("Name"));
        var destination = new Vector3(action["Position"]!.Value<float>("X"),
            action["Position"]!.Value<float>("Y"), action["Position"]!.Value<float>("Z"));
        if (board == 4) Assert.Equal(new Vector3(-705, 0, -16.5f), destination);
        host.Position = destination + new Vector3(0, 0, 4);

        // The old accepted command has ended without displacement. Native status
        // independently confirms no path/query, but a redundant Stop is rejected.
        Set(service, "ownsNavigation", true);
        host.StopAccepted = false;
        if (stationary)
        {
            Set(service, "stationaryPosition", host.Position);
            Set(service, "stationarySince", DateTime.UtcNow.AddSeconds(-31));
            Invoke(service, "Update");
            Assert.Single(host.Warnings, message => message.Contains("Stationary for 30 seconds", StringComparison.Ordinal));
        }
        else Assert.True((bool)Invoke(service, "StartConfigured", settings, false)!);

        Assert.True(Field(service, "State")!.ToString() == "Running",
            $"Reattachment state: {Field(service, "State")}; status: {Read<string>(service, "StatusText")}");
        var resumed = Field(service, "route")!;
        Assert.NotSame(oldRoute, resumed);
        Invoke(service, "Update");
        Assert.Equal(waypoint, Read<int>(resumed, "Step"));
        Assert.Single(host.MovementCommands);
        Assert.Same(settings, Field(service, "runSettings"));
        Assert.Equal(7, Read<int>(service, "CurrentRun"));
        Assert.Equal(25, settings.TrainingTargetRank);
        Assert.True(Read<bool>(service, "StopAfterNextOutcome"));
        Assert.False(Read<bool>(service, "BoardRunCompleted"));

        // A submitted command without movement must not consume its waypoint.
        AgeMovement(resumed);
        Invoke(service, "Update");
        Assert.Equal(waypoint, Read<int>(resumed, "Step"));
        host.Position = destination;
        AgeMovement(resumed);
        Invoke(service, "Update");
        Assert.Equal(waypoint + 1, Read<int>(resumed, "Step"));
        Assert.False(Read<bool>(service, "BoardRunCompleted"));
    }

    [Fact]
    public void I715UnconsumedMasterMovePreservesGroundRecoveryUntilDisplacementOrItsExistingStallDeadline()
    {
        using var host = new HostFixture();
        host.EnableBeastmasterJob();
        var service = CreateStationaryRun(host);
        host.EnemyHp = 0; host.EnableBattle(service);
        var settings = (live::VERMAXION.Beastmaster.BeastmasterSettings)Field(service, "runSettings")!;
        settings.Goal = live::VERMAXION.Beastmaster.BeastmasterRunGoal.TrainOwned;
        settings.TeamMode = live::VERMAXION.Beastmaster.CrucibleTeamMode.Leveling;
        settings.LevelingMode = live::VERMAXION.Beastmaster.CrucibleLevelingMode.Full;
        settings.TrainingTargetRank = 25;
        var route = CreateRoute(service, 1342);
        Set(route, "Step", 7); Set(service, "route", route);
        host.Position = new(-699.93744f, 0, -8.134799f);
        var origin = host.Position;
        var destination = new Vector3(-705, 0, -16.5f);
        var navigation = Field(service, "navigation")!;
        var recovery = Field(navigation, "groundRecovery")!;

        Invoke(service, "Update");
        Assert.Equal("/vnav moveto -705.00 0.00 -16.50", Assert.Single(host.MovementCommands));
        var firstProgressAt = Read<DateTime>(recovery, "lastProgressAt");
        Assert.NotEqual(DateTime.MinValue, firstProgressAt);

        // A settled computation does not establish actual displacement.
        // Half a second without arrival must retain existing recovery history.
        AgeMovement(route);
        Invoke(service, "Update");
        Assert.Equal(origin, host.Position);
        Assert.Equal(7, Read<int>(route, "Step"));
        Assert.DoesNotContain("/vnav stop", host.Commands);
        Assert.Equal(firstProgressAt, Read<DateTime>(recovery, "lastProgressAt"));
        Assert.Equal(destination, Read<Vector3?>(recovery, "destination"));

        // Exercise the existing tracker through the real navigation wrapper;
        // only its observation clock is aged, without waiting or adding retries.
        var beforeDeadline = DateTime.UtcNow.AddSeconds(-11);
        Set(recovery, "lastProgressAt", beforeDeadline);
        AgeMovement(route); Invoke(service, "Update");
        Assert.Single(host.MovementCommands);
        Assert.DoesNotContain("/vnav stop", host.Commands);
        Assert.Equal(beforeDeadline, Read<DateTime>(recovery, "lastProgressAt"));

        Set(recovery, "lastProgressAt", DateTime.UtcNow.AddSeconds(-12.1));
        for (var tick = 0; tick < 2 && host.MovementCommands.Count == 1; ++tick)
        {
            AgeMovement(route);
            Invoke(service, "Update");
        }
        Assert.Equal(2, host.MovementCommands.Count);
        Assert.All(host.MovementCommands, command => Assert.Equal("/vnav moveto -705.00 0.00 -16.50", command));
        Assert.Contains(host.Warnings, message => message.Contains("without a recovery jump", StringComparison.Ordinal));
        Assert.DoesNotContain("/vnav stop", host.Commands);
        Assert.Equal(origin, host.Position);
        Assert.Equal(7, Read<int>(route, "Step"));

        host.Position = destination;
        AgeMovement(route); Invoke(service, "Update");
        Assert.Equal(8, Read<int>(route, "Step"));
        Assert.Contains("/vnav stop", host.Commands);
        Assert.Null(Field(recovery, "destination"));
        Assert.False(Read<bool>(service, "BoardRunCompleted"));
        Assert.False(Read<bool>(service, "ResultObserved"));
        Assert.Equal(25, settings.TrainingTargetRank);
    }

    [Fact]
    public void I715ArrivalDuringRetrySuppressionAdvancesWithoutAnotherMovementRequest()
    {
        using var host = new HostFixture();
        host.EnableBeastmasterJob();
        var service = CreateStationaryRun(host);
        host.EnemyHp = 0; host.EnableBattle(service);
        var route = CreateRoute(service, 1342);
        Set(route, "Step", 7); Set(service, "route", route);
        host.Position = new(-699.93744f, 0, -8.134799f);
        var destination = new Vector3(-705, 0, -16.5f);

        Invoke(service, "Update");
        Assert.Single(host.MovementCommands);
        AgeMovement(route); Invoke(service, "Update");
        Assert.Equal(7, Read<int>(route, "Step"));
        Invoke(service, "Update"); // The existing tracker suppresses an early retry.
        Assert.Single(host.MovementCommands);
        Assert.False(Read<bool>(route, "movementStarted"));

        host.Position = destination;
        Invoke(service, "Update");
        Assert.Equal(8, Read<int>(route, "Step"));
        Assert.Single(host.MovementCommands);
        Assert.False(Read<bool>(service, "BoardRunCompleted"));
        Assert.False(Read<bool>(service, "ResultObserved"));
    }

    [Theory]
    [InlineData("not ready", false)] [InlineData("not ready", true)]
    [InlineData("pending", false)] [InlineData("pending", true)]
    [InlineData("running", false)] [InlineData("running", true)]
    [InlineData("unreadable", false)] [InlineData("unreadable", true)]
    public void I715ReattachmentWaitsForReadableSettledNavigationAndActualArrival(string guard, bool stopAccepted)
    {
        using var host = new HostFixture();
        host.EnableBeastmasterJob();
        var service = CreateStationaryRun(host);
        host.EnemyHp = 0;
        host.EnableBattle(service);
        var oldRoute = CreateRoute(service, 1342);
        Set(oldRoute, "Step", 7); Set(service, "route", oldRoute);
        var destination = new Vector3(-705, 0, -16.5f);
        host.Position = destination + new Vector3(0, 0, 4);
        Set(service, "ownsNavigation", guard != "not ready");
        host.StopAccepted = stopAccepted;
        host.NavigationReady = guard != "not ready";
        host.Pathfinding = guard == "pending";
        host.PathRunning = guard == "running";
        host.NavigationUnavailable = guard == "unreadable";

        Assert.True((bool)Invoke(service, "StartConfigured", Field(service, "runSettings")!, false)!);
        Assert.True(Field(service, "State")!.ToString() == "Running", Read<string>(service, "StatusText"));
        var resumed = Field(service, "route")!;
        for (var tick = 0; tick < 2; ++tick)
        {
            AgeMovement(resumed);
            Invoke(service, "Update");
            Assert.Equal(7, Read<int>(resumed, "Step"));
            Assert.Empty(host.MovementCommands);
        }

        host.NavigationReady = true; host.NavigationUnavailable = false;
        host.Pathfinding = host.PathRunning = false;
        for (var tick = 0; tick < 3 && host.MovementCommands.Count == 0; ++tick)
        {
            AgeMovement(resumed);
            Invoke(service, "Update");
        }
        Assert.Equal("/vnav moveto -705.00 0.00 -16.50", Assert.Single(host.MovementCommands));
        Assert.Equal(7, Read<int>(resumed, "Step"));

        host.Pathfinding = true;
        AgeMovement(resumed); Invoke(service, "Update");
        Assert.Equal(7, Read<int>(resumed, "Step"));
        host.Pathfinding = false; host.PathRunning = true;
        AgeMovement(resumed); Invoke(service, "Update");
        Assert.Equal(7, Read<int>(resumed, "Step"));
        host.PathRunning = false;
        AgeMovement(resumed); Invoke(service, "Update");
        Assert.Equal(7, Read<int>(resumed, "Step")); // Settled still does not mean displaced.

        host.Position = destination;
        for (var tick = 0; tick < 2 && Read<int>(resumed, "Step") == 7; ++tick)
        {
            AgeMovement(resumed);
            Invoke(service, "Update");
        }
        Assert.Equal(8, Read<int>(resumed, "Step"));
        Assert.False(Read<bool>(service, "BoardRunCompleted"));
        Assert.False(Read<bool>(service, "ResultObserved"));
    }

    [Fact]
    public void I715ReattachmentRetainsNativeMenuUntilItClosesBeforeMoving()
    {
        using var host = new HostFixture();
        host.EnableBeastmasterJob(); host.EnableNativeUi();
        var service = CreateStationaryRun(host);
        host.EnemyHp = 0; host.EnableBattle(service);
        var oldRoute = CreateRoute(service, 1342);
        Set(oldRoute, "Step", 7); Set(service, "route", oldRoute);
        host.Position = new(-705, 0, -12.5f);
        var question = host.AddRegistrationWindow("SelectYesno");

        Assert.True((bool)Invoke(service, "StartConfigured", Field(service, "runSettings")!, false)!);
        var resumed = Field(service, "route")!;
        Invoke(service, "Update");
        Assert.True(host.IsAddonVisible(question));
        Assert.Empty(host.MovementCommands);
        Assert.Equal(0, host.YesClicks);
        Assert.Equal(0, host.ChallengeCallbacks);

        host.ShowAddon(question, false);
        Invoke(service, "Update");
        Assert.Equal(7, Read<int>(resumed, "Step"));
        Assert.Equal("/vnav moveto -705.00 0.00 -16.50", Assert.Single(host.MovementCommands));
        Assert.False(Read<bool>(service, "BoardRunCompleted"));
    }

    [Theory]
    [InlineData(true)] [InlineData(false)]
    public void I715PauseAndStopSuppressStationaryContinuation(bool pause)
    {
        using var host = new HostFixture();
        host.EnableBeastmasterJob();
        var service = CreateStationaryRun(host);
        host.EnemyHp = 0; host.EnableBattle(service);
        var route = CreateRoute(service, 1342);
        Set(route, "Step", 7); Set(service, "route", route);
        host.Position = new(-705, 0, -12.5f);
        Invoke(service, pause ? "Pause" : "Stop");
        Set(service, "stationaryPosition", host.Position);
        Set(service, "stationarySince", DateTime.UtcNow.AddSeconds(-31));
        Invoke(service, "Update"); Invoke(service, "Update");

        Assert.Empty(host.MovementCommands);
        Assert.Empty(host.Warnings);
        Assert.Equal(7, Read<int>(route, "Step"));
        Assert.False(Read<bool>(service, "BoardRunCompleted"));
        Assert.False(Read<bool>(service, "ResultObserved"));
        Assert.Equal(pause ? "Running" : "Idle", Field(service, "State")!.ToString());
        Assert.Equal(pause, Read<bool>(service, "IsPaused"));
    }

    [Theory]
    [InlineData(1339u)]
    [InlineData(1340u)]
    [InlineData(1341u)]
    [InlineData(1342u)]
    [InlineData(1343u)]
    public void RevivalProtectionKeepsMovementButWithholdsAbilitiesAndNativeAutoattacksUntilTheStatusEnds(uint territory)
    {
        using var host = new HostFixture { Territory = territory, Position = new(120, 0, -420), PreparationReady = false };
        var service = host.CreateService();
        Set(service, "runSettings", new live::VERMAXION.Beastmaster.BeastmasterSettings
            { Board = territory - 1338, Degree = live::VERMAXION.Beastmaster.CrucibleDegree.Third });
        Invoke(service, "RecordFightContext", new live::VERMAXION.Beastmaster.BeastmasterFightContext(2, false));
        host.EnableBattle(service);
        host.Conditions.Add("InCombat");
        host.PlayerStatus = 418;
        host.AutoAttacking = true;
        var route = CreateRoute(service, territory);

        Invoke(route, "UpdateBattle");
        Assert.False(Read<bool>(host.CombatState!, "AllowAttacks"));
        Assert.True(Read<bool>(Field(service, "combat")!, "IsRunning"));
        Assert.True(Read<bool>(host.CombatState!, "UseBmrMovement"));
        Assert.True(Read<bool>(host.CombatState!, "Active"));
        Assert.False(host.AutoAttacking);
        Assert.Null(host.BattleTarget);
        Assert.Equal(0UL, Read<ulong>(route, "autoAttackTarget"));
        Assert.Equal((1u, 0xE0000000UL), Assert.Single(host.AutoattackCalls));
        Assert.Equal(0, host.PreparationCalls);

        // Repeated updates keep dodging without toggling an already-disabled
        // autoattack on. There is no elapsed-time guess for this protection.
        Invoke(route, "UpdateBattle");
        Assert.Single(host.AutoattackCalls);
        Assert.False(Read<bool>(host.CombatState!, "AllowAttacks"));
        Assert.Equal(0, host.PreparationCalls);

        host.PlayerStatus = 0;
        // An already active battle does not depend on the old menu context or
        // another out-of-combat preparation request after revival.
        Set(service, "fightContext", null);
        Invoke(route, "UpdateBattle");
        Assert.Equal(0, host.PreparationCalls);
        Assert.True(Read<bool>(host.CombatState!, "AllowAttacks"));
        Assert.True(host.AutoAttacking);
        Assert.NotNull(host.BattleTarget);
        Assert.Equal(1001UL, Read<ulong>(route, "autoAttackTarget"));
        Assert.Equal(new[] { (1u, 0xE0000000UL), (1u, 1001UL) }, host.AutoattackCalls);

        Assert.True((bool)Invoke(Field(service, "combat")!, "TryRelease", new object?[] { null })!);
        Assert.Null(Field(host.CombatState!, "Owner"));
        Assert.False(Read<bool>(host.CombatState!, "Active"));
    }

    [Fact]
    public void NativeCrucibleItemRequestRequiresMatchingSlotAndReadyActionsAndReportsConsumptionSeparately()
    {
        using var host = new HostFixture();
        var service = host.CreateService(); host.EnableBattle(service); host.EnableCrucibleItems();
        var native = Production.GetType("VERMAXION.Beastmaster.InstanceContentCrucible", true)!;
        bool Request(uint slot, uint item, out int count)
        {
            object?[] args = [slot, item, 0, 0];
            var accepted = (bool)native.GetMethod("TryUseItem", Static)!.Invoke(null, args)!;
            count = (int)args[3]!; return accepted;
        }
        int? Count() => (int?)native.GetMethod("ItemCount", Static)!.Invoke(null, [137u]);
        host.ItemSlot(2, 137); host.ItemSlot(5, 137);
        Assert.Equal(2, Count());
        Assert.False(Request(1, 137, out _)); // HUD slot shifted before dispatch.
        Assert.False(Request(uint.MaxValue, 137, out _));
        Assert.False(Request(2, 0, out _));
        host.ItemActionState(123, 0, false); Assert.False(Request(2, 137, out _));
        host.ItemActionState(0, 0.1f, false); Assert.False(Request(2, 137, out _));
        host.ItemActionState(0, 0, true); Assert.False(Request(2, 137, out _));
        host.ItemActionState(0, 0, false);
        host.Territory = 148; Assert.False(Request(2, 137, out _)); Assert.Null(Count());
        host.Territory = 1339; host.CrucibleDirectorValid = false;
        Assert.False(Request(2, 137, out _)); Assert.Null(Count());
        host.CrucibleDirectorValid = true;
        Assert.Empty(host.ItemRequests);
        Assert.True(Request(2, 137, out var count)); Assert.Equal(2, count);
        Assert.Equal(new[] { (2u, 0) }, host.ItemRequests);
        Assert.Equal(2, Count()); // The void native dispatch is not an effect receipt.
        host.ItemSlot(2, 0); Assert.Equal(1, Count());
    }

    [Fact]
    public void ActualItemMenuPrioritizesOwnedProtectionAndOnlyAcknowledgesObservedConsumption()
    {
        using var host = new HostFixture();
        host.EnableNativeUi();
        var service = host.CreateService(); host.EnableBattle(service); host.EnableCrucibleItems();
        host.UseBoard(new live::VERMAXION.Beastmaster.CrucibleBoard(1, "Fixture arena", [], []));
        host.Conditions.Add("InCombat"); host.PlayerCurrentHp = 20;
        Assert.True((bool)Invoke(Field(service, "combat")!, "TryActivate", new object?[] { null, true, null, false })!);
        Set(host.CombatState!, "ProtectionItem", 137u);
        host.AddItemHud(137, 140); host.ItemSlot(0, 137); host.ItemSlot(1, 140);
        var menus = Field(service, "menus")!; var now = DateTime.UtcNow;
        host.ItemActionState(123, 0, false);
        Invoke(menus, "UpdateItems", now);
        Assert.Empty(host.ItemRequests);
        Assert.Equal(DateTime.MinValue, Read<DateTime>(menus, "itemLastUse"));
        host.ItemActionState(0, 0, false);
        Invoke(menus, "UpdateItems", now.AddMilliseconds(251));
        Assert.Equal(new[] { (0u, 0) }, host.ItemRequests); // Tome before low-HP potion.
        Assert.NotNull(Field(menus, "requestedItem"));
        Assert.DoesNotContain(host.Information, message => message.Contains("confirms consumption"));
        Invoke(menus, "UpdateItems", now.AddMilliseconds(502));
        Assert.NotNull(Field(menus, "requestedItem")); // Dispatch alone cannot acknowledge it.
        host.ItemSlot(0, 0);
        Invoke(menus, "UpdateItems", now.AddMilliseconds(753));
        Assert.Null(Field(menus, "requestedItem"));
        Assert.Single(host.Information, message => message.Contains("confirms consumption"));
        Assert.Single(host.ItemRequests); // Observation runs during the existing request interval.
        Invoke(menus, "Reset");
        Assert.Null(Field(menus, "requestedItem"));
    }

    [Fact]
    public void RevivalProtectionDefersEphemeralItemsBeforeReadingTheirNativeHud()
    {
        using var host = new HostFixture();
        var service = host.CreateService();
        host.EnableBattle(service);
        var menus = Field(service, "menus")!;
        var now = DateTime.UtcNow;
        host.PlayerStatus = 418;
        Invoke(menus, "UpdateItems", now);
        Assert.Equal(0, host.MainHudReads);

        host.PlayerStatus = 0;
        Invoke(menus, "UpdateItems", now.AddMilliseconds(251));
        Assert.Equal(1, host.MainHudReads);
    }

    [Fact]
    public void NativeTargetPermissionWithholdsTheResolvedActorThenAllowsItsNeutralMechanicTarget()
    {
        using var host = new HostFixture { Position = new(120, 0, -420) };
        var service = host.CreateService();
        host.EnableBattle(service);
        host.Conditions.Add("InCombat");
        var route = CreateRoute(service, 1339);
        Set(service, "route", route);
        Invoke(route, "UpdateBattle");
        Assert.True(host.AutoAttacking);

        host.TargetCanAttack = false; // The native target ID remains 1001 while its offense is restricted.
        Invoke(route, "UpdateBattle");
        Assert.False(host.AutoAttacking);
        Assert.Null(host.BattleTarget);
        Assert.False(Read<bool>(host.CombatState!, "AllowAttacks"));
        Assert.True(Read<bool>(host.CombatState!, "Active"));
        var calls = host.AutoattackCalls.Count;
        Invoke(route, "UpdateBattle");
        Assert.Equal(calls, host.AutoattackCalls.Count);

        host.EnemyHostile = false; // A neutral roundbomb is still an explicit native encounter target.
        host.TargetCanAttack = true;
        Invoke(route, "UpdateBattle");
        Assert.True(host.AutoAttacking);
        Assert.NotNull(host.BattleTarget);
        Assert.True(Read<bool>(host.CombatState!, "AllowAttacks"));
        Assert.Equal(1001UL, Read<ulong>(route, "autoAttackTarget"));
    }

    [Theory]
    [InlineData(1u)]
    [InlineData(2u)]
    [InlineData(3u)]
    [InlineData(4u)]
    [InlineData(5u)]
    public void EveryStandardBoardOpensAndContinuesAutomaticallyWithGenericFamiliars(uint board)
    {
        using var host = new HostFixture { Territory = 1338 + board, Position = new(120, 0, -420), PreparationReady = false };
        var service = host.CreateService();
        Set(service, "runSettings", new live::VERMAXION.Beastmaster.BeastmasterSettings { Board = board });
        host.EnableBattle(service);
        for (var encounter = 0; encounter < 2; ++encounter)
        {
            var route = CreateRoute(service, host.Territory, resume: encounter > 0);
            Set(service, "route", route);
            // The first tick acquires generic control; a fresh native encounter
            // initially advertises the strict preparation hold.
            Invoke(route, "UpdateBattle");
            Invoke(route, "UpdateBattle");
            Assert.True(host.AutoAttacking);
            Assert.True(Read<bool>(host.CombatState!, "AllowAttacks"));
            Assert.False(Read<bool>(host.CombatState!, "UseScriptedFamiliars"));
            Assert.Equal(1001UL, Read<ulong>(route, "autoAttackTarget"));
            Assert.Equal(0, host.PreparationCalls);

            host.Conditions.Add("InCombat");
            host.HoldOffense = true;
            Invoke(route, "UpdateBattle");
            Assert.False(host.AutoAttacking);
            Assert.False(Read<bool>(host.CombatState!, "AllowAttacks"));
            host.HoldOffense = false;
            Invoke(route, "UpdateBattle");
            Assert.True(host.AutoAttacking);
            Assert.True((bool)Invoke(service, "SuspendCombat")!);
            Assert.False(host.AutoAttacking);
            Assert.False(Read<bool>(host.CombatState!, "UseScriptedFamiliars"));
            host.Conditions.Remove("InCombat");
        }
        Assert.All(host.CombatActivations, activation => Assert.False(activation.Scripted));
        Assert.True((bool)Invoke(Field(service, "combat")!, "TryRelease", new object?[] { null })!);
        Assert.Null(Field(host.CombatState!, "Owner"));
    }

    [Theory]
    [InlineData(1u)]
    [InlineData(2u)]
    [InlineData(3u)]
    [InlineData(4u)]
    [InlineData(5u)]
    public void FamiliarModeTransitionsDoNotLeakBetweenStandardAndStrictRunsOnAnyBoard(uint board)
    {
        using var host = new HostFixture { Territory = 1338 + board, Position = new(120, 0, -420), PreparationReady = false };
        var service = host.CreateService();
        var settings = new live::VERMAXION.Beastmaster.BeastmasterSettings { Board = board };
        Set(service, "runSettings", settings);
        host.EnableBattle(service);
        var route = CreateRoute(service, host.Territory);
        Set(service, "route", route);
        Invoke(route, "UpdateBattle");
        Invoke(route, "UpdateBattle");
        Assert.True(host.AutoAttacking);
        var owner = Field(host.CombatState!, "Owner");
        foreach (var degree in new[] { live::VERMAXION.Beastmaster.CrucibleDegree.First,
            live::VERMAXION.Beastmaster.CrucibleDegree.Second, live::VERMAXION.Beastmaster.CrucibleDegree.Third })
        {
            Assert.True((bool)Invoke(service, "SuspendCombat")!);
            settings.Degree = degree;
            Invoke(service, "RecordFightContext", new live::VERMAXION.Beastmaster.BeastmasterFightContext(2, false));
            host.PreparationReady = false;
            Invoke(route, "UpdateBattle");
            Assert.False(host.AutoAttacking);
            Assert.True(Read<bool>(host.CombatState!, "UseScriptedFamiliars"));
            var controls = host.CombatControls;
            Invoke(route, "UpdateBattle");
            Assert.Equal(controls, host.CombatControls);
            Assert.False(host.AutoAttacking);
            host.PreparationReady = true;
            Invoke(route, "UpdateBattle");
            Assert.True(host.AutoAttacking);
            Assert.True(Read<bool>(host.CombatState!, "UseScriptedFamiliars"));
            Assert.True((bool)Invoke(service, "SuspendCombat")!);
            Assert.True(Read<bool>(host.CombatState!, "UseScriptedFamiliars"));

            settings.Degree = live::VERMAXION.Beastmaster.CrucibleDegree.Standard;
            Set(service, "fightContext", null);
            Set(service, "arenaPrepared", false);
            host.PreparationReady = false;
            var preparations = host.PreparationCalls;
            Invoke(route, "UpdateBattle");
            Invoke(route, "UpdateBattle");
            Assert.True(host.AutoAttacking);
            Assert.False(Read<bool>(host.CombatState!, "UseScriptedFamiliars"));
            Assert.Equal(preparations, host.PreparationCalls);
            Assert.Equal(owner, Field(host.CombatState!, "Owner"));
        }
        Assert.True((bool)Invoke(service, "SuspendCombat")!);
        Assert.True((bool)Invoke(Field(service, "combat")!, "TryRelease", new object?[] { null })!);
    }

    [Theory]
    [InlineData(false, "timeout")] [InlineData(true, "timeout")]
    [InlineData(false, "character")] [InlineData(true, "character")]
    [InlineData(false, "verified")] [InlineData(true, "verified")]
    [InlineData(false, "provider")] [InlineData(true, "late provider")]
    public void ScheduledCrewciblePreparesAnExistingBstGearsetAndContinuesAfterSwitchFailure(bool weekly, string outcome)
    {
        using var host = new HostFixture { Territory = 144 };
        host.EnableIdleDutyQueue();
        host.EnableBeastmasterJob(false);
        var services = (Type)Field(host, "svc")!;
        var now = new DateTime(2026, 11, 10, 12, 0, 0, DateTimeKind.Utc);
        var equipped = false;
        var character = host.Character;
        var equipRequests = 0;
        var confirmations = 0;
        var companionReady = true;
        var unlocked = true;
        var gearsets = new List<live::VERMAXION.Models.GearsetSnapshot>
        {
            new(8, 1, true, true, 100, "BST eight", [1u]),
            new(3, 1, true, true, 100, "BST three", [1u]),
            new(1, 2, true, true, 100, "Other job", [2u]),
        };
        var runtime = DispatchProxy.Create<live::VERMAXION.Models.IEquipmentAutomationRuntime, HostProxy>();
        ((HostProxy)(object)runtime).Handler = (method, args) =>
        {
            switch (method.Name)
            {
                case "get_UtcNow": return now;
                case "get_CharacterContentId": return character;
                case "GetUnlockedJobs": return unlocked
                    ? new live::VERMAXION.Models.UnlockedJobSnapshot[] { new(1, true, true, 100, "Beastmaster", "BST") }
                    : Array.Empty<live::VERMAXION.Models.UnlockedJobSnapshot>();
                case "GetValidGearsets": return gearsets;
                case "TryEquipGearset":
                    equipRequests++;
                    Assert.Equal(3, args![0]);
                    args[1] = "Synthetic equip rejection";
                    return false;
                case "TryConfirmGearsetChangePrompt": confirmations++; return false;
                case "IsGearsetEquipped":
                    if (equipped && outcome == "late provider") companionReady = false;
                    return equipped && (int)args![0]! == 3 && (uint)args[1]! == 1;
                default: return method.ReturnType == typeof(void) || !method.ReturnType.IsValueType
                    ? null : Activator.CreateInstance(method.ReturnType);
            }
        };
        var profile = new live::VERMAXION.Models.CharacterConfig
        {
            Enabled = true, EnableBeastmaster = true, EnableBeastmasterWeekly = true, EnableMinionRoulette = true,
        };
        var manager = (live::VERMAXION.Services.ConfigManager)RuntimeHelpers.GetUninitializedObject(typeof(live::VERMAXION.Services.ConfigManager));
        manager.CurrentAccountId = "scheduled-bst";
        Set(manager, "accounts", new Dictionary<string, live::VERMAXION.Models.AccountConfig>
        {
            [manager.CurrentAccountId] = new() { AccountId = manager.CurrentAccountId, DefaultConfig = profile },
        });
        var plugin = (live::VERMAXION.Plugin)RuntimeHelpers.GetUninitializedObject(typeof(live::VERMAXION.Plugin));
        Set(plugin, "combatProviderDependency", TaskDependencyPolicyTests.CreateReadyCombatProvider(() => companionReady));
        Set(plugin, "Configuration", new live::VERMAXION.Configuration { MinimumTeleportGil = 0 });
        Set(plugin, "ConfigManager", manager);
        Set(plugin, "EquipmentAutomationRuntime", runtime);
        Set(plugin, "BeastmasterService", host.CreateService());
        Set(plugin, "characterRegistrationCompletedThisLogin", true);
        foreach (var name in new[] { "FishingRunLifecycle", "FishingService", "FishingRelogCoordinator", "FishingStartupCoordinator", "VerminionService" })
            Set(plugin, name, RuntimeHelpers.GetUninitializedObject(typeof(live::VERMAXION.Plugin).GetProperty(name, Instance)!.PropertyType));
        Set(Field(plugin, "VerminionService")!, "configManager", manager);
        Invoke(host, "Replace", typeof(live::VERMAXION.Plugin), "PlayerState", services.GetProperty("PlayerState", Static)!.GetValue(null));

        object?[] admission = [weekly, null];
        Assert.True((bool)Invoke(plugin, "CanStartScheduledBeastmaster", admission)!);
        object?[] select = [null, null];
        Assert.True((bool)Invoke(plugin, "TryGetScheduledBeastmasterGearset", select)!);
        Assert.Equal(3, ((live::VERMAXION.Models.GearsetSnapshot)select[0]!).GearsetId);
        unlocked = false;
        Assert.False((bool)Invoke(plugin, "TryGetScheduledBeastmasterGearset", select)!);
        Assert.Contains("unlocked", (string)select[1]!);
        unlocked = true;
        gearsets.Clear();
        Assert.False((bool)Invoke(plugin, "CanStartScheduledBeastmaster", admission)!);
        Assert.Contains("usable saved Beastmaster gearset", (string)admission[1]!);
        unlocked = false;
        host.EnableBeastmasterJob();
        Assert.True((bool)Invoke(plugin, "TryGetScheduledBeastmasterGearset", select)!);
        Assert.Null(select[0]); // Already BST needs no saved gearset or unlocked-job snapshot.
        host.Conditions.Add("BetweenAreas");
        Assert.False((bool)Invoke(plugin, "CanStartScheduledBeastmaster", admission)!);
        Assert.Equal("Wait until the current character is ready", admission[1]);
        host.Conditions.Clear();
        host.EnableBeastmasterJob(false);
        unlocked = true;
        gearsets.Add(new(3, 1, true, true, 100, "BST three", [1u]));

        var engineType = typeof(live::VERMAXION.Services.VermaxionEngine);
        var engine = (live::VERMAXION.Services.VermaxionEngine)RuntimeHelpers.GetUninitializedObject(engineType);
        Set(engine, "plugin", plugin);
        Set(engine, "configManager", manager);
        Set(engine, "configuration", Field(plugin, "Configuration"));
        Set(engine, "equipmentRuntime", runtime);
        Set(engine, "alliedSocietyService", new live::VERMAXION.Services.AlliedSocietyService(runtime, null!, null!, null!,
            Read<host::Dalamud.Plugin.Services.IPluginLog>(host, "log"), new live::VERMAXION.IPC.QuestionableCompanionAlliedSocietyBridge()));
        Set(engine, "clientState", services.GetProperty("ClientState", Static)!.GetValue(null));
        Set(engine, "log", Field(host, "log"));
        Set(engine, "vNavmeshIPC", Field(host, "navigation"));
        Set(engine, "yesAlreadyIPC", new live::VERMAXION.IPC.YesAlreadyIPC((host::Dalamud.Plugin.Services.IPluginLog)Field(host, "log")!));
        Set(engine, "workshopBellService", RuntimeHelpers.GetUninitializedObject(typeof(live::VERMAXION.Services.WorkshopBellService)));
        Set(engine, "lootGoblinMapGatherService", RuntimeHelpers.GetUninitializedObject(typeof(live::VERMAXION.Services.LootGoblinMapGatherService)));
        Set(engine, "activeRunScope", live::VERMAXION.Models.AutomationRunScope.Full);
        Set(engine, "beastmasterGearsetConfirmation", Activator.CreateInstance(Production.GetType("VERMAXION.Models.GearsetConfirmationWindow", true)!, true));
        var task = weekly ? live::VERMAXION.Services.VermaxionEngine.EngineState.RunningBeastmasterWeekly
            : live::VERMAXION.Services.VermaxionEngine.EngineState.RunningBeastmaster;
        var next = live::VERMAXION.Services.VermaxionEngine.EngineState.RunningMinionRoulette;
        Set(engine, "state", task);
        Set(engine, "runQueue", new List<live::VERMAXION.Services.VermaxionEngine.EngineState> { task, next });
        Set(engine, "runQueueIndex", 0);
        var bindingType = engineType.GetNestedType("EngineTaskBinding", BindingFlags.NonPublic)!;
        var bindings = (System.Collections.IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(string), bindingType))!;
        void Bind(string id, live::VERMAXION.Services.VermaxionEngine.EngineState state,
            Func<live::VERMAXION.Models.CharacterConfig, live::VERMAXION.Models.TaskEligibility> eligibility)
            => bindings.Add(id, Activator.CreateInstance(bindingType, Instance, null,
                [id, state, eligibility, new Action(() => { }), new Action(() => { }), new Action(() => { }), new Action(() => { }),
                 new Func<string>(() => "synthetic status"), new Func<string>(() => "synthetic progress")], null));
        Bind(weekly ? live::VERMAXION.PostProcessTaskOrder.BeastmasterWeekly : live::VERMAXION.PostProcessTaskOrder.Beastmaster,
            task, config => (live::VERMAXION.Models.TaskEligibility)Invoke(engine, "EvaluateBeastmaster", config, weekly, false)!);
        Bind(live::VERMAXION.PostProcessTaskOrder.MinionRoulette, next, _ => live::VERMAXION.Models.TaskEligibility.Runnable());
        Set(engine, "taskBindings", bindings);

        Invoke(engine, "TickScheduledBeastmaster", weekly);
        Assert.Equal(1, equipRequests);
        Assert.True(Read<bool>(engine, "currentTaskOwnedWorkStarted"));
        Assert.Equal(3, Read<live::VERMAXION.Models.GearsetSnapshot>(engine, "beastmasterGearset").GearsetId);
        Invoke(engine, "TickScheduledBeastmaster", weekly);
        Assert.Equal(1, confirmations);
        Assert.Equal(task, Read<live::VERMAXION.Services.VermaxionEngine.EngineState>(engine, "state"));
        Assert.False((bool)Invoke(engine, "RecoverOwnedBeastmaster", "synthetic interruption")!);
        if (outcome == "character") character++;
        else if (outcome == "provider") companionReady = false;
        else if (outcome == "late provider") equipped = true;
        else if (outcome == "verified")
        {
            equipped = true;
            host.EnableBeastmasterJob();
            host.Conditions.Add("BetweenAreas");
        }
        else now = now.AddSeconds(16);
        Invoke(engine, "TickScheduledBeastmaster", weekly);
        Assert.True(Read<bool>(engine, "runHadFailure"));
        Assert.Equal(live::VERMAXION.Services.VermaxionEngine.EngineState.SettlingTask,
            Read<live::VERMAXION.Services.VermaxionEngine.EngineState>(engine, "state"));
        Assert.Null(Field(engine, "beastmasterGearset"));
        Assert.False(Read<bool>(engine, "currentTaskOwnedWorkStarted"));
        Assert.Equal(1, equipRequests);
        var failure = outcome switch
        {
            "character" => "Character changed",
            "verified" => "Wait until the current character is ready",
            "provider" or "late provider" => "God Mod Companion is not ready",
            _ => "Synthetic equip rejection",
        };
        Assert.Contains(host.Warnings, message => message.Contains(failure, StringComparison.Ordinal));
        Assert.Equal(default, profile.BeastmasterLastCompleted);
        Assert.Equal(default, profile.BeastmasterWeeklyLastCompleted);
        Assert.DoesNotContain("/vnav stop", host.Commands);
        Invoke(engine, "TickHandoffCleanup");
        Assert.DoesNotContain("/vnav stop", host.Commands);
        Invoke(engine, "DispatchNextQueuedTask", true);
        Assert.Equal(next, Read<live::VERMAXION.Services.VermaxionEngine.EngineState>(engine, "state"));
        Assert.Equal(1, Read<int>(engine, "runQueueIndex"));
    }

    [Theory]
    [InlineData("scheduled")]
    [InlineData("manual")]
    public void AlliedSocietyProviderLossDoesNotRetryAnUnconfirmedStop(string route)
    {
        using var host = new HostFixture();
        var now = new DateTime(2026, 11, 18, 12, 0, 0, DateTimeKind.Utc);
        var log = Read<host::Dalamud.Plugin.Services.IPluginLog>(host, "log");
        var equipment = DispatchProxy.Create<live::VERMAXION.Models.IEquipmentAutomationRuntime, HostProxy>();
        ((HostProxy)(object)equipment).Handler = (method, _) => method.Name == "get_UtcNow"
            ? now : throw new InvalidOperationException(method.Name);
        var bridge = new live::VERMAXION.IPC.QuestionableCompanionAlliedSocietyBridge();
        var owned = new AlliedSocietyRotation();
        Set(bridge, "ownedService", owned);
        Set(bridge, "stopMethod", typeof(AlliedSocietyRotation).GetMethod(nameof(AlliedSocietyRotation.Stop)));
        var allied = new live::VERMAXION.Services.AlliedSocietyService(equipment, null!, null!, null!, log, bridge);
        const string providerLoss = "Synthetic Allied Society combat provider is unavailable.";
        Set(allied, "GetCombatProviderBlocker", (Func<string?>)(() => providerLoss));
        Set(allied, "State", live::VERMAXION.Services.AlliedSocietyService.RunState.MonitoringRotation);
        Set(allied, "startingContentId", host.Character);
        Set(allied, "selectedGearset", new live::VERMAXION.Models.GearsetSnapshot(5, 21, true, true, 100, "Test gearset", [1]));

        var engine = (live::VERMAXION.Services.VermaxionEngine)RuntimeHelpers.GetUninitializedObject(typeof(live::VERMAXION.Services.VermaxionEngine));
        var profile = new live::VERMAXION.Models.CharacterConfig { EnableAlliedSociety = true };
        Set(engine, "activeConfig", profile);
        Set(engine, "alliedSocietyService", allied);
        Set(engine, "log", log);
        Set(engine, "vNavmeshIPC", Field(host, "navigation"));
        Set(engine, "yesAlreadyIPC", new live::VERMAXION.IPC.YesAlreadyIPC(log));
        Set(engine, "workshopBellService", RuntimeHelpers.GetUninitializedObject(typeof(live::VERMAXION.Services.WorkshopBellService)));
        Set(engine, "lootGoblinMapGatherService", RuntimeHelpers.GetUninitializedObject(typeof(live::VERMAXION.Services.LootGoblinMapGatherService)));
        Set(engine, "state", live::VERMAXION.Services.VermaxionEngine.EngineState.RunningAlliedSociety);
        Set(engine, "currentTaskOwnedWorkStarted", true);

        var bindingType = engine.GetType().GetNestedType("EngineTaskBinding", BindingFlags.NonPublic)!;
        var bindings = (System.Collections.IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(string), bindingType))!;
        var id = live::VERMAXION.PostProcessTaskOrder.AlliedSociety;
        bindings.Add(id, Activator.CreateInstance(bindingType, Instance, null,
            [id, engine.State, new Func<live::VERMAXION.Models.CharacterConfig, live::VERMAXION.Models.TaskEligibility>(_ => live::VERMAXION.Models.TaskEligibility.Runnable()),
             new Action(allied.Update), new Action(allied.Reset), new Action(() => { }), new Action(() => { }),
             new Func<string>(() => allied.StatusText), new Func<string>(() => allied.StatusText)], null));
        Set(engine, "taskBindings", bindings);

        var scheduled = route != "manual";
        if (scheduled)
        {
            Invoke(engine, "UpdateCore");
            Assert.Equal(live::VERMAXION.Services.VermaxionEngine.EngineState.SettlingTask, engine.State);
        }
        else
            allied.Update();

        Assert.True(allied.OwnsRotation);
        Assert.Equal(providerLoss, allied.StatusText);
        Assert.Equal(host.Character, Read<ulong>(allied, "startingContentId"));

        Assert.Equal(1, owned.StopCalls);
        now = now.AddSeconds(2);
        if (scheduled) Invoke(engine, "TickHandoffCleanup");
        else allied.Update();

        Assert.Equal(1, owned.StopCalls);
        Assert.True(allied.OwnsRotation);
        Assert.False(allied.IsActive);
        Assert.Equal(providerLoss, allied.StatusText);
        Assert.Equal(default, profile.AlliedSocietyLastCompleted);
        Assert.DoesNotContain("/vnav stop", host.Commands);
    }

    private sealed class AlliedSocietyRotation
    {
        public int StopCalls { get; private set; }

        public void Stop()
        {
            if (++StopCalls <= 2)
                throw new InvalidOperationException("Synthetic StopRotation failure.");
        }
    }

    [Fact]
    public void PublicStartInsideEveryBoardUsesReadinessInsteadOfRejectingHigherDegreeAdoption()
    {
        using var host = new HostFixture();
        host.Conditions.Add("BetweenAreas");
        var service = host.CreateService();
        foreach (var board in Enumerable.Range(1, 5))
            foreach (var degree in new[] { live::VERMAXION.Beastmaster.CrucibleDegree.Standard,
                live::VERMAXION.Beastmaster.CrucibleDegree.First,
                live::VERMAXION.Beastmaster.CrucibleDegree.Second, live::VERMAXION.Beastmaster.CrucibleDegree.Third })
            {
                host.Territory = 1338u + (uint)board;
                var settings = new live::VERMAXION.Beastmaster.BeastmasterSettings { Board = (uint)board, Degree = degree };
                object?[] check = [settings, false, null];
                Assert.False((bool)Invoke(service, "CanStartConfigured", check)!);
                Assert.Equal("Wait until the current character is ready", check[2]);
                Assert.False((bool)Invoke(service, "StartConfigured", settings, false)!);
                Assert.Equal("Wait until the current character is ready", Read<string>(service, "StatusText"));
            }
    }

    [Theory]
    [InlineData(1u, false)] [InlineData(1u, true)]
    [InlineData(2u, false)] [InlineData(2u, true)]
    [InlineData(3u, false)] [InlineData(3u, true)]
    [InlineData(4u, false)] [InlineData(4u, true)]
    [InlineData(5u, false)] [InlineData(5u, true)]
    public void FreshInsideBoardAdoptionWithoutOldFightContextEngagesInAndOutOfCombat(uint board, bool inCombat)
    {
        using var host = new HostFixture { Territory = 1338 + board, Position = new(120, 0, -420), PreparationReady = false };
        var service = host.CreateService();
        Set(service, "runSettings", new live::VERMAXION.Beastmaster.BeastmasterSettings
            { Board = board, Degree = live::VERMAXION.Beastmaster.CrucibleDegree.Third });
        host.EnableBattle(service);
        if (inCombat) host.Conditions.Add("InCombat");
        Invoke(service, "BeginRoute", true, false);
        Assert.Null(Field(service, "fightContext"));
        var route = Field(service, "route")!;
        Invoke(route, "UpdateBattle"); Invoke(route, "UpdateBattle");
        Assert.True(host.AutoAttacking);
        Assert.True(Read<bool>(host.CombatState!, "Active"));
        Assert.False(Read<bool>(host.CombatState!, "UseScriptedFamiliars"));
        Assert.Equal(0, host.PreparationCalls);
        Assert.True((bool)Invoke(service, "SuspendCombat")!);
        Invoke(service, "RecordFightContext", new live::VERMAXION.Beastmaster.BeastmasterFightContext(2, false));
        host.Conditions.Clear();
        Invoke(route, "UpdateBattle");
        Assert.True(Read<bool>(host.CombatState!, "UseScriptedFamiliars"));
        Assert.Equal(1, host.PreparationCalls);
        Assert.False(host.AutoAttacking);
        Assert.True((bool)Invoke(Field(service, "combat")!, "TryRelease", new object?[] { null })!);
    }

    [Fact]
    public void PasRemainingTeamPreparesItsMatchingPlanAndSurvivesRevival()
    {
        using var host = new HostFixture { Territory = 1339, Position = new(520, 0, -419), PreparationReady = false };
        var service = host.CreateService();
        Set(service, "runSettings", new live::VERMAXION.Beastmaster.BeastmasterSettings
            { Board = 1, Degree = live::VERMAXION.Beastmaster.CrucibleDegree.Third });
        host.EnableBattle(service);
        var fight = new live::VERMAXION.Beastmaster.BeastmasterFightContext(6, false) { UseRemainingTeam = true };
        Invoke(service, "RecordFightContext", fight);
        Set(service, "CurrentRun", 3);
        Set(service, "State", Enum.Parse(ServiceType.GetNestedType("RunState", BindingFlags.NonPublic)!, "Running"));

        // This is the same BeginRoute branch used by Continue/stationary resume.
        // It retains the selected final fight and the current run ordinal.
        Invoke(service, "BeginRoute", true, true);
        Assert.Equal(fight, Field(service, "fightContext"));
        Assert.Equal(3, Read<int>(service, "CurrentRun"));
        var route = Field(service, "route")!;
        Invoke(route, "UpdateBattle");
        Assert.Equal(1, host.PreparationCalls);
        Assert.False(host.AutoAttacking);
        Assert.True(Read<bool>(host.CombatState!, "UseScriptedFamiliars"));
        host.PreparationReady = true;
        Invoke(route, "UpdateBattle"); Invoke(route, "UpdateBattle");
        Assert.True(host.AutoAttacking);
        var preparedCalls = host.PreparationCalls;

        host.Conditions.Add("InCombat"); host.PlayerStatus = 418;
        Invoke(route, "UpdateBattle");
        Assert.False(host.AutoAttacking);
        Assert.True(Read<bool>(host.CombatState!, "UseScriptedFamiliars"));
        Assert.True(Read<bool>(host.CombatState!, "UseBmrMovement"));
        host.PlayerStatus = 0;
        Invoke(route, "UpdateBattle");
        Assert.True(host.AutoAttacking);
        Assert.Equal(preparedCalls, host.PreparationCalls);

        Assert.True((bool)Invoke(service, "SuspendCombat")!);
        host.Conditions.Clear();
        Invoke(service, "BeginRoute", true, true);
        Assert.Equal(fight, Field(service, "fightContext"));
        route = Field(service, "route")!;
        Invoke(route, "UpdateBattle"); Invoke(route, "UpdateBattle");
        Assert.True(host.AutoAttacking);
        Assert.True(Read<bool>(host.CombatState!, "UseScriptedFamiliars"));
        Assert.True(host.PreparationCalls >= preparedCalls);

        // A later ordinary fight returns to its documented preparation path.
        Assert.True((bool)Invoke(service, "SuspendCombat")!);
        host.PreparationReady = false;
        preparedCalls = host.PreparationCalls;
        Invoke(service, "RecordFightContext", new live::VERMAXION.Beastmaster.BeastmasterFightContext(2, false));
        Invoke(route, "UpdateBattle");
        Assert.True(Read<bool>(host.CombatState!, "UseScriptedFamiliars"));
        Assert.False(host.AutoAttacking);
        Assert.Equal(preparedCalls + 1, host.PreparationCalls);
        Assert.True((bool)Invoke(Field(service, "combat")!, "TryRelease", new object?[] { null })!);
    }

    [Fact]
    public void ArenaPreparationPrecedesTargetAndAutoattackWithoutCancellingItsPendingRequest()
    {
        using var host = new HostFixture { Position = new(120, 0, -420), PreparationReady = false };
        var service = host.CreateService();
        host.EnableBattle(service);
        Set(service, "runSettings", new live::VERMAXION.Beastmaster.BeastmasterSettings
            { Board = 1, Degree = live::VERMAXION.Beastmaster.CrucibleDegree.Third });
        Invoke(service, "RecordFightContext", new live::VERMAXION.Beastmaster.BeastmasterFightContext(2, false));
        var route = CreateRoute(service, 1339);
        Set(service, "route", route);
        Invoke(route, "UpdateBattle");
        Assert.Equal(1, host.PreparationCalls);
        Assert.Equal(1, host.CombatControls);
        Assert.Empty(host.AutoattackCalls);
        Assert.False(Read<bool>(host.CombatState!, "AllowAttacks"));
        Assert.True(Read<bool>(Field(service, "combat")!, "IsRunning"));
        Invoke(route, "UpdateBattle");
        Assert.Equal(2, host.PreparationCalls);
        Assert.Equal(1, host.CombatControls);
        Assert.Empty(host.AutoattackCalls);

        host.PreparationReady = true;
        Invoke(route, "UpdateBattle");
        Assert.Equal(3, host.PreparationCalls);
        Assert.Equal(2, host.CombatControls);
        Assert.True(Read<bool>(host.CombatState!, "AllowAttacks"));
        Assert.True(host.AutoAttacking);
        Assert.Equal((1u, 1001UL), Assert.Single(host.AutoattackCalls));
    }

    [Fact]
    public void RandomBattleContextRequiresBothReadyNativeFightPanelsAndKeepsItsRollUnobservedOtherwise()
    {
        using var host = new HostFixture();
        host.EnableNativeUi();
        var service = host.CreateService();
        Read<live::VERMAXION.Beastmaster.BeastmasterSettings>(service, "Settings").Board = 2;
        var menus = Field(service, "menus")!;
        var stop = new live::VERMAXION.Beastmaster.CrucibleBoardStop(10,
            live::VERMAXION.Beastmaster.CrucibleStopKind.Random, 0, 0, 0, Vector2.Zero, 0)
            { RandomBattleIds = new uint[] { 12 } };
        host.UseBoard(new live::VERMAXION.Beastmaster.CrucibleBoard(2, "Synthetic board", [stop], []));
        Assert.Null(Invoke(menus, "ReadPendingFight"));
        var party = host.AddRegistrationWindow("XBMPetParty");
        Assert.Null(Invoke(menus, "ReadPendingFight")); // A camp party window is insufficient.
        var layout = host.AddRegistrationWindow("XBMStageDetailList");
        var context = Invoke(menus, "ReadPendingFight")!;
        Assert.Equal(12u, Read<uint>(context, "BattleId"));
        Assert.True(Read<bool>(context, "RandomOutcome"));
        Assert.Equal(0, host.ChallengeCallbacks);
        Assert.Equal(0, host.TeamPreparationCallbacks);
        host.SetAddonReady(layout, false);
        Assert.Null(Invoke(menus, "ReadPendingFight"));
        host.SetAddonReady(layout, true);
        host.ShowAddon(party, false);
        Assert.Null(Invoke(menus, "ReadPendingFight"));
        Assert.Equal(0u, stop.BattleId);
    }

    [Fact]
    public void NativeBoardSheetShapesDistinguishLocalBattleIndicesAndRandomOutcomeEvidence()
    {
        // Fabricated EXD bytes use the current generated Lumina schema, whose
        // Unknown0 ushort is named BattleDetail in modern XIVAPI. No game file is read.
        var excel = Assembly.Load("Lumina.Excel");
        var pageType = Assembly.Load("Lumina").GetType("Lumina.Excel.ExcelPage", true)!;
        object Row(string name, uint row, ushort subrow, byte[] bytes)
        {
            var page = Activator.CreateInstance(pageType, Instance, null, [null, bytes, (ushort)0], null)!;
            return Activator.CreateInstance(excel.GetType("Lumina.Excel.Sheets." + name, true)!,
                [page, 0u, row, subrow])!;
        }
        var stage = Row("XBMContentStageEvent", 2, 1, [2, 1, 1, 8]);
        var battle = Row("XBMContentBattle", 2, 1, [0, 7]);
        var bossStage = Row("XBMContentStageEvent", 2, 13, [4, 10, 0, 18]);
        var boss = Row("XBMContentBattle", 2, 0, [0, 13]);
        Assert.Equal((sbyte)1, Read<sbyte>(stage, "Unknown2"));
        Assert.Equal((ushort)7, Read<ushort>(battle, "Unknown0"));
        Assert.Equal((sbyte)0, Read<sbyte>(bossStage, "Unknown2"));
        Assert.Equal((ushort)13, Read<ushort>(boss, "Unknown0"));

        var fixedStop = new live::VERMAXION.Beastmaster.CrucibleBoardStop(1,
            live::VERMAXION.Beastmaster.CrucibleStopKind.Enemy, Read<sbyte>(stage, "Unknown2"), 0, 0, Vector2.Zero, 0)
            { BattleId = Read<ushort>(battle, "Unknown0") };
        Assert.Null(fixedStop.ResolveFight(false));
        Assert.Equal(7u, fixedStop.ResolveFight(true)!.Value.BattleId);
        Assert.False(fixedStop.ResolveFight(true)!.Value.RandomOutcome);

        var randomTable = Row("XBMContentRandomStageEvent", 2, 0, [0, 1]);
        var randomBattle = Row("XBMRandomStageEvent", Read<ushort>(randomTable, "Unknown0"), 0, [2, 6]);
        var randomCamp = Row("XBMRandomStageEvent", 1, 1, [6, 1]);
        var demon = Row("XBMContentBattle", 2, 6, [0, 12]);
        Assert.Equal((byte)2, Read<byte>(randomBattle, "Unknown0"));
        Assert.Equal((sbyte)6, Read<sbyte>(randomBattle, "Unknown1"));
        Assert.Equal((byte)6, Read<byte>(randomCamp, "Unknown0"));
        var randomStop = new live::VERMAXION.Beastmaster.CrucibleBoardStop(10,
            live::VERMAXION.Beastmaster.CrucibleStopKind.Random, 0, 0, 0, Vector2.Zero, 0)
            { RandomBattleIds = new uint[] { Read<ushort>(demon, "Unknown0") } };
        Assert.Null(randomStop.ResolveFight(false)); // Possibility alone does not observe a roll.
        Assert.Equal(12u, randomStop.ResolveFight(true)!.Value.BattleId);
        Assert.True(randomStop.ResolveFight(true)!.Value.RandomOutcome);
        Assert.Equal(0u, randomStop.BattleId); // The static board cache never claims the roll changed.
        Assert.Null((randomStop with { RandomBattleIds = new uint[] { 12, 13 } }).ResolveFight(true));
        Assert.Null((randomStop with { RandomBattleIds = new uint[] { 12, 0 } }).ResolveFight(true));
    }

    [Fact]
    public void EncounterOffenseHoldCancelsCachedAutoattackAndResumesTheSameTargetOnlyAfterRelease()
    {
        using var host = new HostFixture { Position = new(120, 0, -420) };
        var service = host.CreateService();
        host.EnableBattle(service);
        host.Conditions.Add("InCombat");
        var route = CreateRoute(service, 1339);
        Set(service, "route", route);
        Invoke(route, "UpdateBattle");
        Assert.True(host.AutoAttacking);
        Assert.Equal(1001UL, Read<ulong>(route, "autoAttackTarget"));

        host.HoldOffense = true;
        Invoke(route, "UpdateBattle");
        Assert.False(host.AutoAttacking);
        Assert.Null(host.BattleTarget);
        Assert.False(Read<bool>(host.CombatState!, "AllowAttacks"));
        Assert.True(Read<bool>(host.CombatState!, "Active"));
        Assert.True(Read<bool>(host.CombatState!, "UseBmrMovement"));
        Assert.Equal(0UL, Read<ulong>(route, "autoAttackTarget"));
        var calls = host.AutoattackCalls.Count;
        Invoke(route, "UpdateBattle");
        Assert.Equal(calls, host.AutoattackCalls.Count);

        host.HoldOffense = false;
        Invoke(route, "UpdateBattle");
        Assert.True(host.AutoAttacking);
        Assert.True(Read<bool>(host.CombatState!, "AllowAttacks"));
        Assert.Equal(1001UL, Read<ulong>(route, "autoAttackTarget"));
        host.AutoAttacking = false; // Native suppression can clear AA without changing the target.
        Invoke(route, "UpdateBattle");
        Assert.True(host.AutoAttacking);
        Assert.True((bool)Invoke(service, "SuspendCombat")!);
        Assert.False(host.AutoAttacking);
        Assert.False(Read<bool>(host.CombatState!, "Active"));
    }

    [Fact]
    public void OtherStatusesDoNotDelayTheOrdinaryCombatHandoff()
    {
        using var host = new HostFixture { Position = new(120, 0, -420) };
        var service = host.CreateService();
        host.EnableBattle(service);
        host.Conditions.Add("InCombat");
        host.PlayerStatus = 43; // Weakness is not revival protection.
        var route = CreateRoute(service, 1339);
        Invoke(route, "UpdateBattle");
        Assert.True(Read<bool>(host.CombatState!, "AllowAttacks"));
        Assert.True(host.AutoAttacking);
        Assert.Equal((1u, 1001UL), Assert.Single(host.AutoattackCalls));
    }

    [Fact]
    public void CheckboxTestsSkipAllSuppliesBeforeReadingNativeStateOrCallingAds()
    {
        using var host = new HostFixture();
        var service = host.CreateService(); // ADS and native inventory are intentionally absent.
        Set(service, "runSettings", new live::VERMAXION.Beastmaster.BeastmasterSettings
        { FoodItemId = 1, ExtractMateria = true });
        Set(service, "operatorStopped", false);
        Set(service, "rankingCheckboxTest", true);

        Assert.False((bool)Invoke(service, "TryPrepareRegistrationRepair")!);
        Assert.False((bool)Invoke(service, "TryPrepareRegistrationExtraction")!);
        Assert.False((bool)Invoke(service, "TryPrepareFood", false)!);
        Assert.False((bool)Invoke(service, "TryPrepareFood", true)!);
        Assert.Null(Field(service, "repairBoundarySettings"));
        Assert.False(Read<bool>(service, "extractionPrepared"));
        Assert.Equal(default, Read<DateTime>(service, "foodPendingUntil"));
        Assert.Empty(host.Commands);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ManuallyAppliedFoodInCombatDoesNotCountAsAutomaticRefresh(bool betweenFights)
    {
        using var host = new HostFixture();
        var service = host.CreateService();
        host.EnableBattle(service);
        Set(service, "runSettings", new live::VERMAXION.Beastmaster.BeastmasterSettings { FoodItemId = 1 });
        Set(service, "operatorStopped", false);
        host.Conditions.Add("InCombat");
        host.PlayerStatus = 48;
        host.PlayerStatusRemaining = 3600;

        Assert.False((bool)Invoke(service, "TryPrepareFood", betweenFights)!);
        Assert.Equal(default, Read<DateTime>(service, "foodPendingUntil"));
        Assert.StartsWith("Existing Well Fed:", Read<string>(service, "FoodStatus"));
        Assert.Empty(host.AutoattackCalls);
        Assert.Empty(host.Commands);
    }

    [Fact]
    public void UnreadClearRequirementsCannotBecomeAnEmptyGearReservation()
    {
        using var host = new HostFixture();
        var service = host.CreateService();
        var settings = new live::VERMAXION.Beastmaster.BeastmasterSettings
            { Board = 5, Degree = live::VERMAXION.Beastmaster.CrucibleDegree.Third };
        Set(service, "runSettings", settings);
        var menus = Field(service, "menus")!;
        var requirements = menus.GetType().GetMethod("TryRequiredClearGear", Instance)!;
        object?[] args = [null];
        Assert.False((bool)requirements.Invoke(menus, args)!);
        Assert.Empty((uint[])args[0]!);
        Assert.StartsWith("Waiting for native clear gear requirements:", Read<string>(menus, "Status"));
        Assert.Equal(0, host.LootCloseCallbacks);
        Assert.Empty(host.Commands);
        settings.Degree = live::VERMAXION.Beastmaster.CrucibleDegree.Standard;
        Assert.True((bool)requirements.Invoke(menus, args)!);
        Assert.Empty((uint[])args[0]!);
    }

    [Theory]
    [InlineData(1339u)]
    [InlineData(1340u)]
    [InlineData(1341u)]
    [InlineData(1342u)]
    [InlineData(1343u)]
    public void EachBoardHasAFoodBoundaryOnItsWalkwayBeforeTheTeamMenu(uint territory)
    {
        using var host = new HostFixture { Territory = territory };
        var service = host.CreateService();
        var route = CreateRoute(service, territory);
        host.Position = RoutePosition(route, "MoveTo", 0) + new Vector3(0, 0, 8);
        Assert.True(Read<bool>(route, "FoodBoundary"));
    }

    [Theory]
    [InlineData("boss step")]
    [InlineData("position recovery")]
    [InlineData("arena recovery")]
    [InlineData("combat")]
    [InlineData("nearby hostile")]
    [InlineData("arena position")]
    [InlineData("dead player")]
    [InlineData("zero HP")]
    [InlineData("area transition")]
    [InlineData("completed route")]
    [InlineData("result window")]
    [InlineData("team window")]
    public void FoodBoundaryRequiresASafeLivingBoardWalkway(string obstruction)
    {
        using var host = new HostFixture();
        var service = host.CreateService();
        host.EnableBattle(service);
        host.EnemyHp = 0;
        var route = CreateRoute(service, 1339);
        var actions = (JArray)Field(route, "actions")!;
        host.Position = RoutePosition(route, "MoveTo", 0) + new Vector3(0, 0, 8);
        Assert.True(Read<bool>(route, "FoodBoundary"));

        switch (obstruction)
        {
            case "boss step":
                Set(route, "Step", actions.Select((action, index) => (action, index))
                    .First(entry => entry.action!.Value<string>("Name") == "Boss").index);
                break;
            case "position recovery": Set(route, "recoveringPosition", true); break;
            case "arena recovery": Set(route, "recoveringArena", true); break;
            case "combat": host.Conditions.Add("InCombat"); break;
            case "nearby hostile": host.EnemyHp = 100; break;
            case "arena position": host.Position = new(120, 0, -420); break;
            case "dead player": host.PlayerDead = true; break;
            case "zero HP": host.PlayerCurrentHp = 0; break;
            case "area transition": host.Conditions.Add("BetweenAreas"); break;
            case "completed route": Set(route, "Step", actions.Count); break;
            case "result window":
                host.EnableNativeUi(); host.AddRegistrationWindow("XBMResult"); break;
            case "team window":
                host.EnableNativeUi(); host.AddRegistrationWindow("XBMPetParty"); break;
            default: throw new InvalidOperationException(obstruction);
        }
        Assert.False(Read<bool>(route, "FoodBoundary"));
    }

    [Fact]
    public void PendingBoardFoodPausesTheRouteAndItsBoundedTimeoutResumesMovement()
    {
        using var host = new HostFixture();
        var service = host.CreateService();
        host.EnableBattle(service);
        host.EnemyHp = 0;
        Set(service, "runSettings", new live::VERMAXION.Beastmaster.BeastmasterSettings { FoodItemId = 1 });
        Set(service, "operatorStopped", false);
        var route = CreateRoute(service, 1339);
        Set(service, "route", route);
        var actions = (JArray)Field(route, "actions")!;
        Set(route, "Step", actions.Select((action, index) => (action, index))
            .First(entry => entry.action!.Value<string>("Name") == "MoveTo").index);
        host.Position = RoutePosition(route, "MoveTo", 0) + new Vector3(0, 0, 8);
        Set(route, "movementStarted", true);
        Set(service, "foodPendingUntil", DateTime.UtcNow.AddSeconds(5));

        Invoke(route, "Update");
        Assert.False(Read<bool>(route, "movementStarted"));
        Assert.Empty(host.MovementCommands);

        Set(service, "foodPendingUntil", DateTime.UtcNow.AddSeconds(-1));
        Invoke(route, "Update");
        Assert.True(Read<bool>(route, "movementStarted"));
        Assert.Single(host.MovementCommands);
        Assert.Equal(default, Read<DateTime>(service, "foodPendingUntil"));
        Assert.Contains("not confirmed", Read<string>(service, "FoodStatus"));
    }

    [Fact]
    public void ArenaObservationStartsCombatBeforeConsideringPendingFood()
    {
        using var host = new HostFixture { Position = new(120, 0, -420) };
        var service = host.CreateService();
        host.EnableBattle(service);
        Set(service, "runSettings", new live::VERMAXION.Beastmaster.BeastmasterSettings { FoodItemId = 1 });
        Set(service, "operatorStopped", false);
        var route = CreateRoute(service, 1339);
        Set(service, "route", route);
        var pending = DateTime.UtcNow.AddSeconds(5);
        Set(service, "foodPendingUntil", pending);

        Invoke(route, "Update");
        Assert.True(Read<bool>(route, "recoveringArena"));
        Assert.False(Read<bool>(route, "FoodBoundary"));
        Assert.True(Read<bool>(host.CombatState!, "AllowAttacks"));
        Assert.Equal(pending, Read<DateTime>(service, "foodPendingUntil"));
        Assert.Empty(host.MovementCommands);
    }

    [Fact]
    public void CancelledEntranceMoveWaitsForExistingRecoveryOrActualArrival()
    {
        using var host = new HostFixture();
        var service = host.CreateService();
        var route = CreateRoute(service, 1339);
        var destination = RoutePosition(route, "MoveTo", 0);
        host.Position = destination + new Vector3(0, 0, 8);

        Invoke(route, "Update"); // The bundled route's initial WaitFor(IsReady).
        Assert.Equal(1, Read<int>(route, "Step"));
        Invoke(route, "Update");
        Assert.Single(host.MovementCommands);
        AgeMovement(route);
        // The command was accepted but the intro cancelled it before any movement.
        Invoke(route, "Update");
        Assert.Equal(1, Read<int>(route, "Step"));
        Assert.False(Read<bool>(route, "movementStarted"));
        Invoke(route, "Update");
        Assert.Equal(1, Read<int>(route, "Step"));
        Assert.Single(host.MovementCommands); // Retain the existing stall window instead of rapid reissue.
        Assert.DoesNotContain("/vnav stop", host.Commands);

        host.Position = destination;
        AgeMovement(route);
        Invoke(route, "Update");
        Assert.Equal(2, Read<int>(route, "Step"));
        Assert.False(Read<bool>(service, "ownsNavigation"));
    }

    [Theory]
    [InlineData("OccupiedInCutSceneEvent")]
    [InlineData("BetweenAreas")]
    [InlineData("SufferingStatusAffliction2")]
    [InlineData("SufferingStatusAffliction63")]
    public void IntroOrLoadingRetainsTheMoveAndStopsAnInterruptedOwnedPath(string condition)
    {
        using var host = new HostFixture();
        var service = host.CreateService();
        var route = CreateRoute(service, 1339);
        var destination = RoutePosition(route, "MoveTo", 0);
        host.Position = destination + new Vector3(0, 0, 8);
        host.Conditions.Add(condition);

        Assert.False(Approach(route, destination));
        Assert.Empty(host.MovementCommands);
        host.Conditions.Clear();
        Assert.False(Approach(route, destination));
        Assert.Single(host.MovementCommands);
        host.Conditions.Add(condition);
        AgeMovement(route);
        Assert.False(Approach(route, destination));
        Assert.False(Read<bool>(route, "movementStarted"));
        Assert.Contains("/vnav stop", host.Commands);

        host.Conditions.Clear();
        Assert.False(Approach(route, destination));
        Assert.Equal(2, host.MovementCommands.Count);
    }

    [Fact]
    public void LaterPositionedTileWaitsForPathfindingAndForActualHorizontalAndVerticalArrival()
    {
        using var host = new HostFixture();
        var service = host.CreateService();
        var route = CreateRoute(service, 1340);
        var destination = RoutePosition(route, "Wait", 0);
        host.Position = destination + new Vector3(0, 0, 9);
        Assert.False(Approach(route, destination));
        AgeMovement(route);
        host.Pathfinding = true;
        Assert.False(Approach(route, destination));
        Assert.True(Read<bool>(route, "movementStarted"));
        Assert.DoesNotContain("/vnav stop", host.Commands);

        host.Pathfinding = false;
        Assert.False(Approach(route, destination));
        Assert.False(Approach(route, destination));
        host.Position = destination + new Vector3(0, 2, 0);
        AgeMovement(route);
        Assert.False(Approach(route, destination));
        Assert.False(Approach(route, destination));
        host.Position = destination;
        AgeMovement(route);
        Assert.True(Approach(route, destination));
    }

    [Fact]
    public void ArenaTransitionTakesOverAnUnfinishedWaypoint()
    {
        using var host = new HostFixture();
        var service = host.CreateService();
        var route = CreateRoute(service, 1339);
        var destination = RoutePosition(route, "MoveTo", 0);
        host.Position = destination + new Vector3(0, 0, 8);
        Assert.False(Approach(route, destination));
        // The arena is separated from every board waypoint. ObserveArena must
        // replace the approach before a proximity check can hold the old tile.
        host.Position = new Vector3(1000, 0, 1000);
        Invoke(route, "ObserveArena");
        Assert.True(Read<bool>(route, "recoveringPosition"));
        Assert.True(Read<bool>(route, "recoveringArena"));
        Assert.False(Read<bool>(route, "movementStarted"));
        Assert.True(Read<bool>(route, "AllowsCombat"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ProviderLossStopsOwnedCrewcibleMovementWithoutAdoptingAnUnownedPrompt(bool deferUntilOwnerReturns)
    {
        using var host = new HostFixture();
        host.EnableNativeUi();
        host.EnableIdleDutyQueue();
        var service = host.CreateService();
        var route = CreateRoute(service, 1339);
        var destination = RoutePosition(route, "MoveTo", 0);
        host.Position = destination + new Vector3(0, 0, 8);
        Assert.False(Approach(route, destination));
        Assert.True(Read<bool>(service, "ownsNavigation"));
        Assert.Single(host.MovementCommands);

        host.Territory = 148;
        var prompt = host.AddYesNo();
        Set(service, "owner", host.Character);
        Set(service, "State", Enum.Parse(ServiceType.GetNestedType("RunState", BindingFlags.NonPublic)!, "OpeningBoard"));
        const string missingProvider = "Synthetic Crewcible provider is unavailable.";
        string? blocker = missingProvider;
        Set(service, "GetCombatProviderBlocker", (Func<string?>)(() => blocker));
        var promptReads = host.YesNoReads;

        if (deferUntilOwnerReturns)
        {
            var owningCharacter = host.Character;
            host.PlayerLoaded = false;
            Invoke(service, "Update");
            Assert.Equal("OpeningBoard", Field(service, "State")!.ToString());
            Assert.True(Read<bool>(service, "ownsNavigation"));
            Assert.DoesNotContain("/vnav stop", host.Commands);

            blocker = null;
            host.PlayerLoaded = true;
            host.Character++;
            Invoke(service, "Update");
            Assert.Equal(owningCharacter, Read<ulong>(service, "owner"));
            Assert.DoesNotContain("/vnav stop", host.Commands);
            Assert.Equal(promptReads, host.YesNoReads);

            host.Character = owningCharacter;
            Assert.False((bool)Invoke(service, "StartConfigured", new live::VERMAXION.Beastmaster.BeastmasterSettings(), false)!);
            Assert.DoesNotContain("/vnav stop", host.Commands);
            Assert.Equal(promptReads, host.YesNoReads);
        }

        Invoke(service, "Update");

        Assert.Equal("Idle", Field(service, "State")!.ToString());
        Assert.False(Read<bool>(service, "ownsNavigation"));
        Assert.Contains(missingProvider, Read<string>(service, "StatusText"));
        Assert.Null(Field(service, "entryAttempt"));
        Assert.Equal(promptReads, host.YesNoReads);
        Assert.True(host.IsAddonVisible(prompt));
        Assert.Single(host.Commands.Where(command => command == "/vnav stop"));

        blocker = null;
        Invoke(service, "Update");

        Assert.Equal("Idle", Field(service, "State")!.ToString());
        Assert.Null(Field(service, "entryAttempt"));
        Assert.Equal(0, host.ChallengeCallbacks);
        Assert.Single(host.MovementCommands);
        Assert.Single(host.Commands.Where(command => command == "/vnav stop"));
    }

    [Fact]
    public void PauseStopsOwnedMovementWithoutAdvancingThePendingWaypoint()
    {
        using var host = new HostFixture();
        var service = host.CreateService();
        var route = CreateRoute(service, 1339);
        Set(service, "route", route);
        Set(service, "State", Enum.Parse(ServiceType.GetNestedType("RunState", BindingFlags.NonPublic)!, "Running"));
        var destination = RoutePosition(route, "MoveTo", 0);
        host.Position = destination + new Vector3(0, 0, 8);
        Assert.False(Approach(route, destination));

        Invoke(service, "Pause");
        Assert.True(Read<bool>(service, "IsPaused"));
        Assert.False(Read<bool>(service, "ownsNavigation"));
        Assert.False(Read<bool>(route, "movementStarted"));
        Assert.Equal(0, Read<int>(route, "Step"));
        Assert.Contains("/vnav stop", host.Commands);
    }

    [Theory]
    [InlineData(live::VERMAXION.Beastmaster.CrucibleDegree.First)]
    [InlineData(live::VERMAXION.Beastmaster.CrucibleDegree.Second)]
    [InlineData(live::VERMAXION.Beastmaster.CrucibleDegree.Third)]
    public void ResumingWeeklyWorkUsesStandardWhileManualWorkRetainsItsDifficultyAndReceipts(
        live::VERMAXION.Beastmaster.CrucibleDegree savedDegree)
    {
        using var host = new HostFixture();
        host.NativePlayerAvailable = false;
        var saved = new live::VERMAXION.Beastmaster.BeastmasterSettings
            { Board = 3, Degree = savedDegree, RunCount = 12, WeeklyBoards = [1, 2, 3, 4, 5] };
        foreach (var weekly in new[] { false, true })
        {
            var service = host.CreateService();
            var run = saved.Clone();
            Set(service, "runSettings", run);
            Set(service, "owner", 17UL);
            Set(service, "weeklyActive", weekly);
            Set(service, "CurrentRun", 3);
            Set(service, "weeklyEnteredBoard", 3u);
            Set(service, "State", Enum.Parse(ServiceType.GetNestedType("RunState", BindingFlags.NonPublic)!, "Running"));
            var attempted = (HashSet<uint>)Field(service, "weeklyAttempted")!;
            attempted.UnionWith([1u, 2u, 3u]);
            // Stop at the existing native-player boundary after same-plan
            // initialization. No duty registration or client is involved.
            Invoke(service, "RestartFromCurrent", saved, true, weekly);
            Assert.Same(run, Field(service, "runSettings"));
            Assert.Equal(weekly ? live::VERMAXION.Beastmaster.CrucibleDegree.Standard : savedDegree, run.Degree);
            Assert.Equal(12, run.RunCount);
            Assert.Equal(3, Read<int>(service, "CurrentRun"));
            Assert.Equal(3u, Read<uint>(service, "weeklyEnteredBoard"));
            Assert.True(attempted.SetEquals([1u, 2u, 3u]));
            Assert.Equal(savedDegree, saved.Degree);
            Assert.Equal(12, saved.RunCount);
            Assert.True(saved.WeeklyBoards!.SetEquals([1u, 2u, 3u, 4u, 5u]));
        }
    }

    [Fact]
    public void CompletedBatchRestartsItsPlanAndReusesMenusAndNavigationLikeAFreshInstance()
    {
        using var host = new HostFixture();
        var reused = host.CreateService();
        var menus = Field(reused, "menus")!;
        var navigation = Field(reused, "navigation");
        Set(reused, "runSettings", new live::VERMAXION.Beastmaster.BeastmasterSettings { Board = 2, RunCount = 40 });
        Set(reused, "CurrentRun", 40);
        Set(reused, "State", Enum.Parse(ServiceType.GetNestedType("RunState", BindingFlags.NonPublic)!, "Complete"));
        Set(reused, "resultSeen", true);
        Set(reused, "ResultObserved", true);
        Set(reused, "BoardRunCompleted", true);
        Set(reused, "resultRanksObserved", true);
        Set(reused, "resultRanksUnavailable", true);
        Set(reused, "resultReadStarted", DateTime.UtcNow.AddMinutes(-1));
        Set(reused, "completionCommandPending", true);
        Set(reused, "StopAfterNextOutcome", true);
        Set(menus, "resultsRecorded", true);
        Set(menus, "resultExitPending", true);
        Set(menus, "confirmationWindow", "XBMResult");

        var next = new live::VERMAXION.Beastmaster.BeastmasterSettings { Board = 1, RunCount = 30 };
        // Deliberately stop at the native player boundary after real fresh-plan
        // initialization. This does not claim offline duty registration succeeds.
        host.NativePlayerAvailable = false;
        Invoke(reused, "RestartFromCurrent", next, true, false);
        AssertNewPlan(reused);
        Assert.Same(menus, Field(reused, "menus"));
        Assert.Same(navigation, Field(reused, "navigation"));

        var fresh = host.CreateService(separateNavigation: true);
        Invoke(fresh, "RestartFromCurrent", next, true, false);
        AssertNewPlan(fresh);
        Assert.NotSame(navigation, Field(fresh, "navigation"));

        // BeginRoute resets the existing menus before reaching combat-provider
        // validation. The offline host deliberately has no combat plugins loaded.
        host.Territory = 1339;
        Invoke(reused, "BeginRoute", false, false);
        Assert.False(Read<bool>(menus, "resultsRecorded"));
        Assert.False(Read<bool>(menus, "resultExitPending"));
        Assert.Null(Field(menus, "confirmationWindow"));
        Assert.Same(menus, Field(reused, "menus"));
        Assert.Same(navigation, Field(reused, "navigation"));

        host.NativePlayerAvailable = true;
        foreach (var service in new[] { reused, fresh })
        {
            var route = CreateRoute(service, 1339);
            var first = RoutePosition(route, "MoveTo", 0);
            host.Position = first + new Vector3(0, 0, 8);
            Assert.False(Approach(route, first));
            AgeMovement(route);
            Assert.False(Approach(route, first));
            Assert.False(Approach(route, first));
            host.Position = first;
            AgeMovement(route);
            Assert.True(Approach(route, first));
        }
    }

    [Fact]
    public void BothMovementProvidersRequireOneNativeBmrActionOwner()
    {
        using var host = new HostFixture();
        static host::Dalamud.Plugin.IExposedPlugin LoadedHost(string name)
        {
            var plugin = DispatchProxy.Create<host::Dalamud.Plugin.IExposedPlugin, HostProxy>();
            ((HostProxy)(object)plugin).Handler = (method, _) => method.Name switch
            {
                "get_IsLoaded" => true,
                "get_InternalName" or "get_Name" => name,
                _ => throw new InvalidOperationException("Unexpected plugin inventory read: " + method.Name),
            };
            return plugin;
        }
        host.InstalledPlugins = [LoadedHost("GodMod"), LoadedHost("BossMod")];
        var readiness = ServiceType.GetMethod("CanStartCombat", Static)!;
        object?[] minerva = [new live::VERMAXION.Beastmaster.BeastmasterSettings
            { CombatProvider = live::VERMAXION.Beastmaster.BeastmasterCombatProvider.Minerva }, null];

        // Both movement choices now use the native BMR action owner. A conflicting
        // BossMod provider must fail before any IPC or movement is dispatched.
        Assert.False((bool)readiness.Invoke(null, minerva)!);
        Assert.Contains("Multiple BossMod hosts", (string)minerva[1]!);

        object?[] bmr = [new live::VERMAXION.Beastmaster.BeastmasterSettings(), null];
        Assert.False((bool)readiness.Invoke(null, bmr)!);
        Assert.Contains("Multiple BossMod hosts", (string)bmr[1]!);
        Assert.Empty(host.Commands);
    }

    [Fact]
    public void SamePlanRestartRetainsCapturedMinervaWhenTheSavedProviderChanges()
    {
        using var host = new HostFixture();
        var service = host.CreateService();
        host.NativePlayerAvailable = false;
        var selected = new live::VERMAXION.Beastmaster.BeastmasterSettings
        {
            Board = 4, RunCount = 7,
            CombatProvider = live::VERMAXION.Beastmaster.BeastmasterCombatProvider.Minerva,
        };
        // Run the real fresh-plan initialization, stopping at the fixture's
        // existing native-player boundary before any offline duty registration.
        Assert.True((bool)Invoke(service, "RestartFromCurrent", selected, true, false)!);
        var captured = Field(service, "combat");
        var runSettings = Field(service, "runSettings");
        Assert.Equal("BeastmasterMinervaCombat", captured!.GetType().Name);
        Set(service, "State", Enum.Parse(ServiceType.GetNestedType("RunState", BindingFlags.NonPublic)!, "Running"));
        Set(service, "CurrentRun", 3);

        var changed = new live::VERMAXION.Beastmaster.BeastmasterSettings
        {
            Board = 1, RunCount = 1,
            CombatProvider = live::VERMAXION.Beastmaster.BeastmasterCombatProvider.BossModReborn,
        };
        Assert.True((bool)Invoke(service, "RestartFromCurrent", changed, true, false)!);

        Assert.Same(captured, Field(service, "combat"));
        Assert.Equal(live::VERMAXION.Beastmaster.BeastmasterCombatProvider.Minerva,
            Read<live::VERMAXION.Beastmaster.BeastmasterCombatProvider>(service, "combatProvider"));
        Assert.Same(runSettings, Field(service, "runSettings"));
        Assert.Equal(3, Read<int>(service, "CurrentRun"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FreshRestartCannotReplaceAnUnresolvedProviderOrItsRunOwnership(bool changedCharacter)
    {
        using var host = new HostFixture();
        var service = CreateStationaryRun(host);
        var captured = Field(service, "combat")!;
        var runSettings = Field(service, "runSettings");
        var originalType = captured.GetType().GetField("original", Instance)!.FieldType.GenericTypeArguments.Single();
        // Represent the existing lease after its provider was unloaded. The real
        // release path must fail against this fixture's empty plugin inventory.
        Set(captured, "original", Activator.CreateInstance(originalType));
        Set(captured, "controllerClaimed", true);
        Assert.True(Read<bool>(captured, "OwnsState"));
        Set(service, "CurrentRun", 7);
        Set(service, "resultSeen", true);
        if (changedCharacter) host.Character = 18;
        else Set(service, "State", Enum.Parse(ServiceType.GetNestedType("RunState", BindingFlags.NonPublic)!, "Complete"));
        var priorState = Field(service, "State");
        var selected = new live::VERMAXION.Beastmaster.BeastmasterSettings
            { CombatProvider = live::VERMAXION.Beastmaster.BeastmasterCombatProvider.Minerva };

        Assert.False((bool)Invoke(service, "RestartFromCurrent", selected, true, false)!);

        Assert.Same(captured, Field(service, "combat"));
        Assert.True(Read<bool>(captured, "OwnsState"));
        Assert.Equal(live::VERMAXION.Beastmaster.BeastmasterCombatProvider.BossModReborn,
            Read<live::VERMAXION.Beastmaster.BeastmasterCombatProvider>(service, "combatProvider"));
        Assert.Same(runSettings, Field(service, "runSettings"));
        Assert.Equal(17UL, Read<ulong>(service, "owner"));
        Assert.Equal(priorState, Field(service, "State"));
        Assert.Equal(7, Read<int>(service, "CurrentRun"));
        Assert.True(Read<bool>(service, "resultSeen"));
        Assert.StartsWith("Combat restoration pending: ", Read<string>(service, "status"));
        Assert.Empty(host.Commands);
    }

    [Fact]
    public void SecondMasterFirstFightReturnResumesThroughItsBranchAndDispatchesTheNextTile()
    {
        using var host = new HostFixture { Territory = 1343, Position = new(-700, 0, -8) };
        var service = host.CreateService();
        // Resume on the board after the native first-fight return. Combat and
        // native tile menus are outside this offline fixture's boundary.
        var route = CreateRoute(service, 1343, resume: true);
        Invoke(route, "Update");
        Assert.Equal(6, Read<int>(route, "Step"));
        Set(route, "stepSince", DateTime.UtcNow.AddSeconds(-1));
        Invoke(route, "Update");
        Assert.Equal(7, Read<int>(route, "Step"));
        Invoke(route, "Update"); // The post-fight distance check has settled.
        Assert.Equal(8, Read<int>(route, "Step"));
        Invoke(route, "Update");
        Assert.Equal(26, Read<int>(route, "Step"));
        Invoke(route, "Update");
        Assert.Equal(26, Read<int>(route, "Step"));
        Assert.Equal("/vnav moveto -692.00 0.00 -9.00", Assert.Single(host.MovementCommands));

        host.Position = new(-692, 0, -9);
        AgeMovement(route);
        Invoke(route, "Update");
        Assert.True(Read<bool>(route, "positioned"));
        Assert.Equal(26, Read<int>(route, "Step"));
        Set(route, "stepSince", DateTime.UtcNow.AddSeconds(-2));
        Invoke(route, "Update");
        Assert.Equal(27, Read<int>(route, "Step"));
        Invoke(route, "Update");
        Set(route, "stepSince", DateTime.UtcNow.AddSeconds(-1));
        Invoke(route, "Update");
        Assert.Equal(28, Read<int>(route, "Step"));
        Invoke(route, "Update");
        Assert.Equal(29, Read<int>(route, "Step"));
        Invoke(route, "Update");
        Assert.Equal(41, Read<int>(route, "Step"));
        Invoke(route, "Update");
        Assert.Equal("/vnav moveto -699.00 0.00 -17.00", host.MovementCommands.Last());
        Assert.Equal(2, host.MovementCommands.Count);
    }

    [Theory]
    [InlineData(8, 26, 26, -692f, -9f)]
    [InlineData(21, 25, 50, -700f, -35f)]
    [InlineData(25, 50, 50, -700f, -35f)]
    [InlineData(29, 41, 41, -699f, -17f)]
    [InlineData(33, 37, 37, -691f, -26f)]
    [InlineData(40, 50, 50, -700f, -35f)]
    public void SecondMasterForwardBranchesReachTheirActualPositionedDestination(
        int source, int destination, int positionedStep, float x, float z)
    {
        using var host = new HostFixture { Territory = 1343, Position = new(-700, 0, -8) };
        var route = CreateRoute(host.CreateService(), 1343);
        Set(route, "Step", source);
        // Leave started=false: the two conditional jumps must pass their real,
        // unchanged distance predicates before the production jump can execute.
        Invoke(route, "Update");
        Assert.Equal(destination, Read<int>(route, "Step"));
        if (destination == 25)
        {
            Invoke(route, "Update");
            Assert.Equal(50, Read<int>(route, "Step"));
        }
        Invoke(route, "Update");
        Assert.Equal(positionedStep, Read<int>(route, "Step"));
        var command = Assert.Single(host.MovementCommands).Split(' ');
        Assert.Equal("/vnav", command[0]);
        Assert.Equal("moveto", command[1]);
        Assert.Equal(new Vector3(x, 0, z), new Vector3(
            float.Parse(command[2], CultureInfo.InvariantCulture),
            float.Parse(command[3], CultureInfo.InvariantCulture),
            float.Parse(command[4], CultureInfo.InvariantCulture)));
    }

    [Theory]
    [InlineData(21)]
    [InlineData(33)]
    public void SecondMasterConditionalForwardBranchesRetainTheirDistancePredicates(int source)
    {
        using var host = new HostFixture { Territory = 1343, Position = new(-700, 0, -8) };
        var route = CreateRoute(host.CreateService(), 1343);
        var action = (JObject)((JArray)Field(route, "actions")!)[source]!;
        var condition = Assert.IsType<JObject>(Assert.Single((JArray)action["Conditions"]!));
        var evaluate = RouteType.GetMethod("Condition", Static)!;
        Assert.True((bool)evaluate.Invoke(null, [condition])!);

        host.Position = new(120, 0, -420);
        Assert.False((bool)evaluate.Invoke(null, [condition])!);
        // Full Update at this position intentionally belongs to ObserveArena,
        // which precedes route conditions and needs a native combat provider.
    }

    [Fact]
    public void SecondMasterBackwardLoadingLoopStaysPendingThenAdvancesWhenTheConditionClears()
    {
        using var host = new HostFixture { Territory = 1343, Position = new(-700, 0, -8) };
        var route = CreateRoute(host.CreateService(), 1343);
        Set(route, "Step", 1);
        host.Conditions.Add("SufferingStatusAffliction2");
        Invoke(route, "Update");
        Assert.Equal(1, Read<int>(route, "Step"));
        host.Conditions.Clear();
        Invoke(route, "Update");
        Assert.Equal(2, Read<int>(route, "Step"));
        Assert.Empty(host.MovementCommands);
    }

    [Fact]
    public void FirstMasterLeftFightWaitsForActualArenaEntryEvenWhenTheRightChestExists()
    {
        using var host = new HostFixture { Territory = 1342, Position = new(-705, 0, -16.5f) };
        host.AddBoardObject(2015483, new(-695, 0, -16.5f));
        var service = host.CreateService();
        Set(service, "runSettings", new live::VERMAXION.Beastmaster.BeastmasterSettings { Board = 4 });
        var route = CreateRoute(service, 1342);
        var actions = (JArray)Field(route, "actions")!;
        var entered = Assert.IsType<JObject>(Assert.Single((JArray)actions[8]!["Conditions"]!));
        var waiting = Assert.IsType<JObject>(Assert.Single((JArray)actions[9]!["Conditions"]!));
        var evaluate = RouteType.GetMethod("Condition", Static)!;
        Assert.False((bool)evaluate.Invoke(null, [entered])!);
        Assert.True((bool)evaluate.Invoke(null, [waiting])!);
        Set(route, "Step", 8);
        Invoke(route, "Update");
        Assert.Equal(9, Read<int>(route, "Step"));
        Invoke(route, "Update");
        Assert.Equal(9, Read<int>(route, "Step"));
        Assert.Empty(host.MovementCommands);

        host.Position = new(120, 0, -420);
        host.EnableBattle(service);
        host.Conditions.Add("InCombat");
        Assert.True((bool)evaluate.Invoke(null, [entered])!);
        Assert.False((bool)evaluate.Invoke(null, [waiting])!);
        Invoke(route, "Update");
        // Real entry is detected before index dispatch: the current arena owns
        // combat immediately rather than waiting to visit the Boss13 label.
        Assert.True(Read<bool>(route, "recoveringArena"));
        Assert.True(Read<bool>(route, "recoveringPosition"));
        Assert.True(Read<bool>(host.CombatState!, "Active"));
        Assert.True(Read<bool>(host.CombatState!, "AllowAttacks"));
        Assert.Equal("Boss", actions[13]!.Value<string>("Name"));
        Assert.Equal((1u, 1001UL), Assert.Single(host.AutoattackCalls));
        Assert.Empty(host.MovementCommands);
    }

    [Fact]
    public void FirstMasterPostFightForwardJumpKeepsItsExistingDestination()
    {
        using var host = new HostFixture { Territory = 1342, Position = new(-700, 0, -16) };
        host.AddBoardObject(2015483, new(-695, 0, -16.5f));
        var route = CreateRoute(host.CreateService(), 1342);
        Set(route, "Step", 12);
        Invoke(route, "Update");
        Assert.Equal(15, Read<int>(route, "Step"));
        Assert.Empty(host.MovementCommands);
    }

    [Theory]
    [InlineData(1339u)]
    [InlineData(1340u)]
    [InlineData(1341u)]
    [InlineData(1342u)]
    [InlineData(1343u)]
    public void ExistingBackwardJumpsAndOtherBoardsForwardDestinationsStayUnchanged(uint territory)
    {
        using var host = new HostFixture { Territory = territory, Position = new(-700, 0, -8) };
        var route = CreateRoute(host.CreateService(), territory);
        var actions = (JArray)Field(route, "actions")!;
        var checkedJumps = 0;
        for (var source = 0; source < actions.Count; source++)
        {
            if (actions[source]!.Value<string>("Name") != "ModifyIndex") continue;
            var argument = actions[source]!["Arguments"]!.First!.Value<string>();
            if (territory == 1343 && argument!.StartsWith('+')) continue;
            Set(route, "Step", source);
            // This tests an already-admitted jump. Its native encounter/distance
            // condition is deliberately outside this preservation assertion.
            Set(route, "started", true);
            Invoke(route, "Update");
            var expected = (territory, source) switch
            {
                (1342, 8) => 11,
                (1342, 12) => 15,
                _ => source,
            };
            if (territory != 1342 || source is not (8 or 12)) Assert.Equal("-1", argument);
            Assert.Equal(expected, Read<int>(route, "Step"));
            checkedJumps++;
        }
        Assert.True(checkedJumps > 0);
        Assert.Empty(host.MovementCommands);
    }

    [Theory]
    [InlineData(1339u)]
    [InlineData(1340u)]
    [InlineData(1341u)]
    [InlineData(1342u)]
    [InlineData(1343u)]
    public void AbsoluteJumpRetainsItsExistingDestinationOnEveryBoard(uint territory)
    {
        using var host = new HostFixture { Territory = territory, Position = new(-700, 0, -8) };
        var route = CreateRoute(host.CreateService(), territory);
        var actions = (JArray)Field(route, "actions")!;
        var source = actions.Select((action, index) => (action, index))
            .First(entry => entry.action!.Value<string>("Name") == "ModifyIndex").index;
        // No bundled route currently uses an absolute argument. Change only this
        // test instance's argument to exercise the preserved production branch.
        actions[source]!["Arguments"]![0] = "4";
        Set(route, "Step", source);
        Set(route, "started", true);
        Invoke(route, "Update");
        Assert.Equal(5, Read<int>(route, "Step"));
        Assert.Empty(host.MovementCommands);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ProductionSelectionRecoversExcludedTraineesWithoutInterruptedStartHistoryOrSavedChanges(bool existingTeam)
    {
        using var host = new HostFixture();
        var service = host.CreateService();
        var teamType = Production.GetType("VERMAXION.Beastmaster.CrucibleTeam", true)!;
        var catalog = (SortedDictionary<uint, live::VERMAXION.Beastmaster.CrucibleFamiliarSheetData>)
            teamType.GetProperty("FamiliarSheetDatas", Static)!.GetValue(null)!;
        (uint Number, int Rank, byte Kin, bool Owned, bool Blocked, bool Reserve)[] beasts =
        [
            (101, 20, 1, true, false, false),
            (102, 20, 1, true, false, true),
            (103, 20, 1, true, false, false),
            (104, 10, 1, true, true, true),
            (105, 12, 1, true, true, false),
            (106, 20, 1, true, true, false),
            (107, 3, 1, false, true, false),
            (108, 0, 1, true, true, false),
            (109, 5, 2, true, true, false),
        ];
        var data = new live::VERMAXION.Beastmaster.BeastmasterCharacterData();
        foreach (var beast in beasts)
        {
            catalog.Add(beast.Number, new()
            {
                Number = beast.Number, Name = $"Synthetic beast {beast.Number}", Element = "", Classification = beast.Kin,
            });
            data.Familiars.Add(beast.Number, new(beast.Number) { Rank = beast.Rank, Exp = "0" });
            if (beast.Owned) data.Owned.Add(beast.Number);
        }
        if (existingTeam) data.Team = [106, 102, 101];
        var savedList = new live::VERMAXION.Beastmaster.BeastTierList { Name = "Synthetic training order" };
        foreach (var number in new uint[] { 106, 104, 103, 109, 101, 105, 102, 107, 108 })
        {
            var beast = beasts.Single(entry => entry.Number == number);
            savedList.Add(new() { ID = number, PickBlock = beast.Blocked, BattleBlock = beast.Reserve });
        }
        savedList.Complete(catalog.Keys);
        var otherList = savedList.Clone("Synthetic inactive list");
        var saved = new live::VERMAXION.Beastmaster.BeastmasterSettings
        {
            Goal = live::VERMAXION.Beastmaster.BeastmasterRunGoal.TrainOwned,
            TeamMode = live::VERMAXION.Beastmaster.CrucibleTeamMode.Leveling,
            LevelingMode = live::VERMAXION.Beastmaster.CrucibleLevelingMode.Carry_Minus_2,
            Board = 2, TrainingTargetRank = 15, ClassificationLock = 1,
            BeastTierLists = [otherList, savedList], BeastTierListIndex = 1,
        };
        data.ManualSettings = saved;
        var run = saved.Clone();
        Set(service, "runSettings", run);
        Set(service, "runData", data);
        Set(service, "preparedOwned", data.Owned.ToHashSet());
        var originalOrder = savedList.Select(entry => entry.ID).ToArray();
        var originalFlags = savedList.Select(entry => (entry.ID, entry.PickBlock, entry.BattleBlock)).ToArray();
        Assert.Equal("Idle", Field(service, "State")!.ToString());
        Assert.Equal(0, Read<int>(service, "CurrentRun"));

        // Invoke the real production wrapper: no native team edits, failed Start,
        // recovery state, or prior attempt is needed to repair this planning error.
        var prepare = teamType.GetMethod("TryPrepareSelection", Static)!;
        object?[] first = [null, null];
        Assert.True((bool)prepare.Invoke(null, first)!);
        Assert.Equal(new uint[] { 103, 101, 102, 104, 105 }, (List<uint>)first[0]!);
        Assert.Equal(string.Empty, first[1]);
        Assert.Single(host.Warnings);
        var active = run.BeastTierLists[1];
        Assert.NotSame(savedList, active);
        Assert.Equal(originalOrder, active.Select(entry => entry.ID));
        Assert.Equal(originalFlags, savedList.Select(entry => (entry.ID, entry.PickBlock, entry.BattleBlock)));
        Assert.Equal(originalFlags, run.BeastTierLists[0].Select(entry => (entry.ID, entry.PickBlock, entry.BattleBlock)));
        Assert.Equal(originalFlags, otherList.Select(entry => (entry.ID, entry.PickBlock, entry.BattleBlock)));
        foreach (var before in originalFlags)
        {
            var after = active.Single(entry => entry.ID == before.ID);
            Assert.Equal(before.BattleBlock, after.BattleBlock);
            Assert.Equal(before.ID is 104 or 105 ? false : before.PickBlock, after.PickBlock);
        }
        Assert.Equal(existingTeam ? new uint[] { 106, 102, 101 } : Array.Empty<uint>(), data.Team);

        // A subsequent preparation consumes the recovered runtime eligibility;
        // the ordinary path succeeds without another recovery or preference edit.
        var recoveredFlags = active.Select(entry => (entry.ID, entry.PickBlock, entry.BattleBlock)).ToArray();
        object?[] second = [null, null];
        Assert.True((bool)prepare.Invoke(null, second)!);
        Assert.Equal((List<uint>)first[0]!, (List<uint>)second[0]!);
        Assert.Equal(string.Empty, second[1]);
        Assert.Single(host.Warnings);
        Assert.Same(active, run.BeastTierLists[1]);
        Assert.Equal(recoveredFlags, active.Select(entry => (entry.ID, entry.PickBlock, entry.BattleBlock)));
        Assert.Equal(originalFlags, savedList.Select(entry => (entry.ID, entry.PickBlock, entry.BattleBlock)));
    }

    private const string SyntheticLootReference = "Synthetic item capacity.\nSynthetic gear capacity.\nSynthetic token capacity.\nSynthetic finish.";
    private const string SyntheticGearNotice = "Synthetic gear capacity.\nSynthetic finish.";

    [Fact]
    public void LootCapacityConditionalSheetTextMatchesRenderedNoticeAndClosesTheOwnedLootVisit()
    {
        // Lumina's ExtractText omits the evaluated If branches. The previous
        // fixtures supplied their text directly and missed this production shape.
        var row = new host::Lumina.Text.SeStringBuilder();
        row.Append("Unable to take all.");
        row.AppendNewLine();
        row.BeginMacro(host::Lumina.Text.Payloads.MacroCode.If);
        row.AppendUIntExpression(1);
        row.AppendStringExpression("You will exceed the capacity of your beast gear inventory.");
        row.AppendStringExpression("");
        row.EndMacro();
        row.AppendNewLine();
        row.Append("Please select which rewards to take.");
        var expected = row.ToReadOnlySeString().ExtractText();
        Assert.DoesNotContain("beast gear", expected);
        Assert.Contains("Unable to take all.", expected);

        using var host = new HostFixture();
        host.EnableNativeUi();
        var menus = Field(host.CreateService(), "menus")!;
        var loot = host.AddLoot();
        host.AddOk("Additional information.\nUNABLE TO TAKE ALL.\nYou will exceed the capacity of your beast gear inventory.\nPlease select which rewards to take.\nAdditional details.");
        var now = DateTime.UtcNow;

        Assert.True(HandleLootRejection(menus, now, expected));
        Assert.Equal(1, host.OkClicks);
        Assert.Equal(0, host.TakeAllClicks);
        Assert.True(HandleLootRejection(menus, now.AddMilliseconds(1), expected));
        Assert.Equal(1, host.LootCloseCallbacks);
        Assert.Equal(0, host.TakeAllClicks);
        host.ShowAddon(loot, false);
        Assert.False(HandleLootRejection(menus, now.AddSeconds(6), expected));
        Assert.False(Read<bool>(menus, "LootRejectionPending"));
    }

    [Fact]
    public void LootCapacityStackAcknowledgesAllEighteenNoticesThenClosesWithoutRepeatingTakeAll()
    {
        using var host = new HostFixture();
        host.EnableNativeUi();
        var service = host.CreateService();
        var menus = Field(service, "menus")!;
        var loot = host.AddLoot();
        Assert.True(host.TakeAll(loot));
        Assert.Equal(1, host.TakeAllClicks);
        host.RecordLootSubmission(menus, loot);
        for (var index = 0; index < 18; index++) host.AddOk(SyntheticGearNotice);
        var now = DateTime.UtcNow;

        for (var index = 0; index < 18; index++)
        {
            Assert.True(HandleLootRejection(menus, now.AddMilliseconds(index), SyntheticLootReference));
            Assert.Equal(index + 1, host.OkClicks);
            Assert.Equal(1, host.TakeAllClicks);
            Assert.Equal(0, host.LootCloseCallbacks);
            Assert.True(Read<bool>(menus, "LootRejectionPending"));
        }
        Assert.Null(Field(menus, "confirmationWindow"));
        var unrelated = host.AddOk("Synthetic unrelated alert.");
        Assert.True(HandleLootRejection(menus, now.AddMilliseconds(30), SyntheticLootReference));
        Assert.Equal(18, host.OkClicks);
        Assert.Equal(0, host.LootCloseCallbacks);
        host.ShowAddon(unrelated, false);
        Assert.True(HandleLootRejection(menus, now.AddMilliseconds(50), SyntheticLootReference));
        Assert.Equal(1, host.LootCloseCallbacks);
        Assert.True(HandleLootRejection(menus, now.AddMilliseconds(100), SyntheticLootReference));
        Assert.Equal(1, host.LootCloseCallbacks);
        Assert.Equal(1, host.TakeAllClicks);

        // Even after the ordinary five-second submission protection expires,
        // a still-open rejected parent retries Close rather than Take All.
        var submissions = (System.Collections.IDictionary)Field(menus, "submittedWindows")!;
        var submissionType = submissions.GetType().GetGenericArguments()[1];
        submissions["XBMContentsBooty"] = Activator.CreateInstance(submissionType,
            loot, DateTime.UtcNow.AddSeconds(-6));
        Assert.True(HandleLootRejection(menus, now.AddSeconds(6), SyntheticLootReference));
        Assert.Equal(2, host.LootCloseCallbacks);
        Assert.Equal(1, host.TakeAllClicks);
        host.ShowAddon(loot, false);
        Invoke(menus, "ObserveWindowChanges");
        Assert.False(HandleLootRejection(menus, now.AddSeconds(12), SyntheticLootReference));
        Assert.False(Read<bool>(menus, "LootRejectionPending"));
        // The game can reuse an addon address on a later loot visit. A prior
        // rejection must not turn that fresh visit into another forced close.
        host.ShowAddon(loot, true);
        Assert.False(HandleLootRejection(menus, now.AddSeconds(13), SyntheticLootReference));
        Assert.True(host.TakeAll(loot));
        Assert.Equal(2, host.TakeAllClicks);
        Assert.Equal(2, host.LootCloseCallbacks);
    }

    [Fact]
    public void AlreadyOpenLootNoticeWaitsForNativeClosureAndDelayedAbandonmentBeforeRouteContinues()
    {
        using var host = new HostFixture { Territory = 1340 };
        host.EnableNativeUi();
        var service = host.CreateService();
        var menus = Field(service, "menus")!;
        var loot = host.AddLoot();
        var notice = host.AddOk(SyntheticGearNotice, hideOnClick: false);
        var now = DateTime.UtcNow;
        // No Take All submission history exists: this also covers Start/reload
        // while the native capacity popup is already open.
        Assert.True(HandleLootRejection(menus, now, SyntheticLootReference));
        Assert.True(HandleLootRejection(menus, now.AddMilliseconds(10), SyntheticLootReference));
        Assert.Equal(1, host.OkClicks);
        Assert.Equal(0, host.TakeAllClicks);
        Assert.Equal(0, host.LootCloseCallbacks);
        host.ShowAddon(notice, false);
        // The parent can also hide after OK, before Close has been submitted.
        host.ShowAddon(loot, false);
        Assert.True(HandleLootRejection(menus, now.AddMilliseconds(20), SyntheticLootReference));
        Assert.True(Read<bool>(menus, "LootRejectionPending"));
        Assert.Equal(0, host.LootCloseCallbacks);
        host.ShowAddon(loot, true);
        Assert.True(HandleLootRejection(menus, now.AddMilliseconds(25), SyntheticLootReference));
        Assert.Equal(1, host.LootCloseCallbacks);

        var route = CreateRoute(service, 1340);
        var actions = (JArray)Field(route, "actions")!;
        var move = actions.Select((action, index) => (action, index))
            .First(entry => entry.action!.Value<string>("Name") == "MoveTo").index;
        Set(route, "Step", move);
        var destination = RoutePosition(route, "MoveTo", 0);
        host.Position = destination + new Vector3(0, 0, 8);
        Set(service, "route", route);
        Set(service, "runSettings", new live::VERMAXION.Beastmaster.BeastmasterSettings { Board = 2 });
        Set(service, "owner", 17UL);
        Set(service, "operatorStopped", false);
        Set(service, "State", Enum.Parse(ServiceType.GetNestedType("RunState", BindingFlags.NonPublic)!, "Running"));
        Set(Field(service, "combat")!, "IsRunning", true);
        // Native close can hide the parent before its abandonment question is
        // ready. Pending ownership, rather than a visible-parent assumption,
        // keeps the route from walking away during that interval.
        host.ShowAddon(loot, false);
        Assert.True(HandleLootRejection(menus, now.AddMilliseconds(30), SyntheticLootReference));
        host.SuppressOrdinaryMenuTick();
        Invoke(service, "Update");
        Assert.Equal(move, Read<int>(route, "Step"));
        Assert.Empty(host.MovementCommands);
        host.AddYesNo();
        Assert.True(HandleLootRejection(menus, now.AddMilliseconds(40), SyntheticLootReference));
        Assert.Equal(1, host.YesClicks);
        Assert.Equal(0, host.TakeAllClicks);
        Assert.False(HandleLootRejection(menus, now.AddSeconds(6), SyntheticLootReference));
        Assert.False(Read<bool>(menus, "LootRejectionPending"));
        host.SuppressOrdinaryMenuTick();
        Invoke(service, "Update");
        Assert.Single(host.MovementCommands);
        Assert.Equal(move, Read<int>(route, "Step"));
    }

    [Theory]
    [InlineData("unrelated")]
    [InlineData("no parent")]
    [InlineData("outside Crucible")]
    [InlineData("not ready")]
    [InlineData("disabled OK")]
    public void LootCapacityHandlingLeavesUnrelatedOrUnownedNativeNoticesAlone(string scenario)
    {
        using var host = new HostFixture();
        host.EnableNativeUi();
        var menus = Field(host.CreateService(), "menus")!;
        if (scenario != "no parent") host.AddLoot();
        var notice = host.AddOk(scenario == "unrelated" ? "Synthetic unrelated alert." : SyntheticGearNotice);
        if (scenario == "outside Crucible") host.Territory = 148;
        if (scenario == "not ready") host.SetAddonReady(notice, false);
        if (scenario == "disabled OK") host.SetOkEnabled(notice, false);
        var handled = HandleLootRejection(menus, DateTime.UtcNow, SyntheticLootReference);
        Assert.Equal(scenario is not ("no parent" or "outside Crucible"), handled);
        Assert.False(Read<bool>(menus, "LootRejectionPending"));
        Assert.Equal(0, host.OkClicks);
        Assert.Equal(0, host.YesClicks);
        Assert.Equal(0, host.TakeAllClicks);
        Assert.Equal(0, host.LootCloseCallbacks);
    }

    [Theory]
    [InlineData("物品が満杯です。\n装備が満杯です。\n証が満杯です。\n報酬を選んでください。", "装備が満杯です。\n報酬を選んでください。", true)]
    [InlineData("Inventaire plein.\nÉquipement plein.\nJetons pleins.\nChoisissez les récompenses.", "  Équipement   plein.\r\nChoisissez les récompenses. ", true)]
    [InlineData(SyntheticLootReference, "Synthetic gear capacity.\nDifferent finish.", true)]
    [InlineData(SyntheticLootReference, "Synthetic token capacity.\nSynthetic gear capacity.\nSynthetic finish.", true)]
    [InlineData("Unable to take all.\nPlease select which rewards to take.", "Extra text: unable  to\ntake all. More details.", true)]
    [InlineData("Please select which rewards to take.", "Capacity warning.\nPlease select which rewards to take.\nAdditional details.", true)]
    [InlineData("Unable to take all.\nPlease select which rewards to take.", "An unrelated notice.", false)]
    [InlineData("", "An unrelated notice.", false)]
    public void LootRejectionMatchingFindsLocalizedPhrasesWithinRenderedNoticeText(string expected, string actual, bool matches)
    {
        var ui = Production.GetType("VERMAXION.Beastmaster.CrucibleUi", true)!;
        Assert.Equal(matches, (bool)ui.GetMethod("MatchesLootRejection", Static)!.Invoke(null, [actual, expected])!);
    }

    [Theory]
    [InlineData("en")]
    [InlineData("de")]
    [InlineData("es")]
    [InlineData("fr")]
    [InlineData("hi")]
    [InlineData("id")]
    [InlineData("it")]
    [InlineData("ja")]
    [InlineData("ko")]
    [InlineData("pl")]
    [InlineData("pt-BR")]
    [InlineData("ru")]
    [InlineData("tr")]
    [InlineData("vi")]
    [InlineData("zh-Hans")]
    public void ProductionBeastmasterNumericStatusesPreserveLocalizedTextSemantics(string language)
    {
        var type = Production.GetType("VERMAXION.UiText", true)!;
        var constructor = type.GetConstructors(Instance).Single();
        var fontDelegateType = constructor.GetParameters()[1].ParameterType;
        var font = typeof(ChocoboStablesBatchTests).GetMethod("NoFont", Static)!
            .MakeGenericMethod(fontDelegateType.GenericTypeArguments[0]).CreateDelegate(fontDelegateType);
        using var text = (IDisposable)constructor.Invoke([language, font]);
        using var frame = (IDisposable)type.GetMethod("Enter", Instance)!.Invoke(text, null)!;
        var beastmaster = type.GetMethod("Beastmaster", Static)!;
        var translate = type.GetMethod("T", Static)!;
        var culture = CultureInfo.GetCultureInfo(language);
        var manager = new ResourceManager("VERMAXION.Localization.Strings_" + language.Replace('-', '_'), Production);
        var resources = manager.GetResourceSet(CultureInfo.InvariantCulture, true, false)!;
        (string Key, int Fields)[] templates =
        [
            ("Equipped durability {0}%; repair starts below {1}%.", 2),
            ("Repair complete; equipped durability {0}%.", 1),
            ("Repair improved durability to {0}%, but it is still below {1}%; continuing.", 2),
            ("Requires level {0} and item level {1}; current level {2}, item level {3}.", 4),
        ];
        object[][] captures =
        [
            ["47", "50", "90", "500"],
            ["0047", "0050", "0090", "0500"],
            ["\u0664\u0667", "\u096b\u0966", "\uff19\uff10", "\u06f5\u06f0\u06f0"],
            ["2147483648", "999999999999999999999999999999", "0", "100000000000000000000"],
        ];
        foreach (var (key, fields) in templates)
        {
            foreach (var values in captures)
            {
                var status = string.Format(CultureInfo.InvariantCulture, key, values);
                var expected = string.Format(culture, resources.GetString(key, false)!, values);
                Assert.Equal(expected, beastmaster.Invoke(null, [status]));
                // The old regex $ anchor admits one final LF and drops it on translation.
                Assert.Equal(expected, beastmaster.Invoke(null, [status + "\n"]));
                var paused = string.Format(culture, resources.GetString("Paused: {0}", false)!, expected);
                Assert.Equal(paused, beastmaster.Invoke(null, ["Paused: " + status]));
                Assert.Equal(paused, beastmaster.Invoke(null, ["Paused: " + status + "\n"]));
            }

            var ordinary = string.Format(CultureInfo.InvariantCulture, key, captures[0]);
            var localized = string.Format(culture, resources.GetString(key, false)!, captures[0]);
            Assert.Equal(ordinary + "\r\n", beastmaster.Invoke(null, [ordinary + "\r\n"]));
            Assert.Equal(localized + "\n\n", beastmaster.Invoke(null, [ordinary + "\n\n"]));
            foreach (var opaque in new[]
            {
                "Synthetic prefix: " + ordinary,
                char.ToLowerInvariant(ordinary[0]) + ordinary[1..],
                ordinary.Replace(" ", "  ", StringComparison.Ordinal),
                ordinary + "!",
                ordinary[..^1] + "!",
            })
                Assert.Equal(opaque, beastmaster.Invoke(null, [opaque]));

            // Invalid numeric fields retain the existing T(original) fallback. Generic
            // localization templates can still translate their opaque field contents.
            foreach (var invalid in new[] { "", "+47", "-47", "4.7", "\u00b2", "\u2167", "\U0001D7CE" })
                for (var field = 0; field < fields; field++)
                {
                    var values = (object[])captures[0].Clone();
                    values[field] = invalid;
                    var status = string.Format(CultureInfo.InvariantCulture, key, values) + "\n";
                    Assert.Equal(translate.Invoke(null, [status]), beastmaster.Invoke(null, [status]));
                }
        }

        const string provider = "Synthetic provider: route #007; opaque {0}\r\nSynthetic detail.";
        Assert.Equal(provider, beastmaster.Invoke(null, [provider]));
        Assert.Equal(string.Format(culture, resources.GetString("Paused: {0}", false)!, provider),
            beastmaster.Invoke(null, ["Paused: " + provider]));
        foreach (var prefix in new[] { "Stopped; combat restoration pending: ", "Combat restoration pending: ",
            "RSR runtime state is incompatible: ", "Recovering in five seconds: " })
            foreach (var detail in new[] { provider, "Repair complete; equipped durability 0047%.\n" })
            {
                var expected = string.Format(culture, resources.GetString(prefix + "{0}", false)!,
                    translate.Invoke(null, [detail]));
                Assert.Equal(expected, beastmaster.Invoke(null, [prefix + detail]));
            }
        manager.ReleaseAllResources();
    }

    [Fact]
    public void ProductionBeastmasterLongNumericNearMatchRemainsOpaqueWithoutThrowing()
    {
        var type = Production.GetType("VERMAXION.UiText", true)!;
        var constructor = type.GetConstructors(Instance).Single();
        var fontDelegateType = constructor.GetParameters()[1].ParameterType;
        var font = typeof(ChocoboStablesBatchTests).GetMethod("NoFont", Static)!
            .MakeGenericMethod(fontDelegateType.GenericTypeArguments[0]).CreateDelegate(fontDelegateType);
        using var text = (IDisposable)constructor.Invoke(["de", font]);
        using var frame = (IDisposable)type.GetMethod("Enter", Instance)!.Invoke(text, null)!;
        // This bounded synthetic response cannot complete the third numeric template.
        // The wrong delimiter also prevents generic resource-template localization.
        var status = "Repair improved durability to " + new string('9', 2 * 1024 * 1024) + "!";
        var actual = (string)type.GetMethod("Beastmaster", Static)!.Invoke(null, [status])!;
        Assert.True(string.Equals(status, actual, StringComparison.Ordinal),
            "An unmatched provider response must remain opaque.");
    }

    private static bool HandleLootRejection(object menus, DateTime now, string expected)
        => (bool)Invoke(menus, "HandleLootRejection", now, expected)!;

    private static void AssertNewPlan(object service)
    {
        var settings = (live::VERMAXION.Beastmaster.BeastmasterSettings)Field(service, "runSettings")!;
        Assert.Equal(1u, settings.Board);
        Assert.Equal(30, settings.RunCount);
        Assert.Equal(1, Read<int>(service, "CurrentRun"));
        Assert.False(Read<bool>(service, "resultSeen"));
        Assert.False(Read<bool>(service, "ResultObserved"));
        Assert.False(Read<bool>(service, "BoardRunCompleted"));
        Assert.False(Read<bool>(service, "resultRanksObserved"));
        Assert.False(Read<bool>(service, "resultRanksUnavailable"));
        Assert.Equal(default, Read<DateTime>(service, "resultReadStarted"));
        Assert.False(Read<bool>(service, "completionCommandPending"));
        Assert.False(Read<bool>(service, "StopAfterNextOutcome"));
    }

    private static object CreateRoute(object service, uint territory, bool resume = false)
        => Activator.CreateInstance(RouteType, Instance, null, [service, territory, resume], null)!;
    private static bool Approach(object route, Vector3 destination) => (bool)Invoke(route, "Approach", destination)!;
    private static void AgeMovement(object route) => Set(route, "movementSince", DateTime.UtcNow.AddSeconds(-1));
    private static Vector3 RoutePosition(object route, string name, int ordinal)
    {
        var position = ((JArray)Field(route, "actions")!).OfType<JObject>()
            .Where(action => action.Value<string>("Name") == name)
            .Select(action => action["Position"]!)
            .Where(position => position.Value<float>("X") != 0 || position.Value<float>("Z") != 0).ElementAt(ordinal);
        return new(position.Value<float>("X"), position.Value<float>("Y"), position.Value<float>("Z"));
    }
    private static object? Invoke(object target, string name, params object?[] arguments)
        => target.GetType().GetMethod(name, Instance)!.Invoke(target, arguments);
    private static object? Field(object target, string name)
        => target.GetType().GetField(name, Instance)?.GetValue(target) ?? target.GetType().GetProperty(name, Instance)?.GetValue(target);
    private static T Read<T>(object target, string name) => (T)Field(target, name)!;
    private static void Set(object target, string name, object? value)
    {
        if (target.GetType().GetField(name, Instance) is { } field) field.SetValue(target, value);
        else target.GetType().GetProperty(name, Instance)!.SetValue(target, value);
    }

    public class HostProxy : DispatchProxy
    {
        public Func<MethodInfo, object?[]?, object?> Handler { get; set; } = null!;
        protected override object? Invoke(MethodInfo? method, object?[]? args) => Handler(method!, args);
    }

    private sealed unsafe class HostFixture : IDisposable
    {
        private readonly List<Action> restore = [];
        private readonly Type svc = Assembly.Load("ECommons").GetType("ECommons.DalamudServices.Svc", true)!;
        private readonly object player;
        private object? playerJob;
        private readonly object navigation;
        private readonly object pluginInterface;
        private readonly object log;
        private readonly List<host::Dalamud.Game.ClientState.Objects.Types.IGameObject> objects = [];
        private nint nativePlayerSlot;
        private nint nativeAtkModule;
        private nint nativeStage;
        private readonly Dictionary<string, nint> addons = [];
        private readonly List<Delegate> nativeCallbacks = [];
        private readonly Dictionary<nint, Action<int>> addonEvents = [];
        private readonly List<(string Name, int Param)> receivedEvents = [];
        private readonly List<(string Name, int Param)> firedCallbacks = [];
        private readonly Dictionary<nint, Gui.ComponentType> nativeComponentTypes = [];
        private nint rankingCheckbox;
        private nint battleUi, battleStatuses;
        private nint itemDirector, itemActions;
        public readonly List<(uint Slot, int Beast)> ItemRequests = [];
        public bool CrucibleDirectorValid
        {
            set => ((NativeInstance.InstanceContentCrucibleOfTheUnbroken*)itemDirector)->InstanceContentDirector.InstanceContentType =
                value ? NativeInstance.InstanceContentType.CrucibleOfTheUnbroken : default;
        }
        public void ItemSlot(int slot, ushort id) => ((NativeInstance.InstanceContentCrucibleOfTheUnbroken*)itemDirector)->Inventory[slot].ItemId = id;
        public void ItemActionState(uint cast, float animationLock, bool queued)
        {
            var actions = (NativeGame.ActionManager*)itemActions;
            actions->CastSpellId = cast; actions->AnimationLock = animationLock; actions->ActionQueued = queued;
        }
        public void EnableCrucibleItems()
        {
            var director = Allocate<NativeInstance.InstanceContentCrucibleOfTheUnbroken>(); itemDirector = (nint)director;
            CrucibleDirectorValid = true;
            var framework = Allocate<NativeEvent.EventFramework>();
            var frameworkSlot = AllocatePointers(1); frameworkSlot[0] = (nint)framework;
            ReplaceNativeAddress(typeof(NativeEvent.EventFramework), "Instance", (nint)frameworkSlot);
            ReplaceNativeAddress(typeof(NativeEvent.EventFramework), "GetInstanceContentDirector",
                CallbackPointer(new NativeGetter(_ => itemDirector)));
            ReplaceNativeAddress(typeof(NativeInstance.InstanceContentCrucibleOfTheUnbroken), "UseItem",
                CallbackPointer(new NativeUseCrucibleItem((_, slot, beast) => ItemRequests.Add((slot, beast)))));
            var actions = Allocate<NativeGame.ActionManager>(); itemActions = (nint)actions;
            ReplaceNativeAddress(typeof(NativeGame.ActionManager), "Instance", itemActions);
        }
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void NativeUseCrucibleItem(nint self, uint slot, int beast);
        private object? playerStatuses;
        public object? CombatState { get; private set; }
        public object? BattleTarget { get; private set; }
        public readonly List<(uint Action, ulong Target)> AutoattackCalls = [];
        public uint PlayerMaximumHp;
        public uint PlayerCurrentHp = 100;
        public uint EnemyHp = 100;
        public bool HoldOffense;
        public bool TargetCanAttack = true, EnemyHostile = true;
        public bool PreparationReady = true;
        public int PreparationCalls, CombatControls;
        public readonly List<(bool Attacks, bool Scripted)> CombatActivations = [];
        public int MainHudReads;
        public int YesNoReads;
        public bool AutoAttacking
        {
            get => ((NativeGameUi.UIState*)battleUi)->WeaponState.AutoAttackState.IsAutoAttacking;
            set => ((NativeGameUi.UIState*)battleUi)->WeaponState.AutoAttackState.IsAutoAttacking = value;
        }
        public ushort PlayerStatus
        {
            set
            {
                var statuses = (NativeGame.StatusManager*)battleStatuses;
                statuses->NumValidStatuses = (byte)(value == 0 ? 0 : 1);
                statuses->Status[0].StatusId = value;
            }
        }
        public float PlayerStatusRemaining
        {
            set => ((NativeGame.StatusManager*)battleStatuses)->Status[0].RemainingTime = value;
        }
        public readonly List<(Gui.AtkEventType Type, int Param)> RankingInputs = [];
        public bool RankingInputMetadataValid = true;
        public int RankingOwnerNotifications;
        public bool NativeEventDispatchEnabled
        {
            get => ((Gui.AtkStage*)nativeStage)->CanDispatchEvents;
            set => ((Gui.AtkStage*)nativeStage)->CanDispatchEvents = value;
        }
        private const int TakeAllParam = 7009;
        public Vector3 Position;
        public uint Territory = 1339;
        public bool LoggedIn = true, PlayerLoaded = true, PlayerDead;
        public ulong Character = 17;
        public bool Pathfinding;
        public bool PathRunning = false, NavigationUnavailable = false;
        public bool NavigationReady = true, StopAccepted = true;
        public readonly HashSet<string> Conditions = [];
        public readonly List<string> Commands = [];
        public readonly List<string> Warnings = [];
        public readonly List<string> Information = [];
        public host::Dalamud.Plugin.IExposedPlugin[] InstalledPlugins = [];
        public int OkClicks => receivedEvents.Count(entry => entry.Name == "SelectOk");
        public int YesClicks => receivedEvents.Count(entry => entry.Name == "SelectYesno");
        public int TakeAllClicks => receivedEvents.Count(entry => entry.Name == "XBMContentsBooty" && entry.Param == TakeAllParam);
        public int LootCloseCallbacks => firedCallbacks.Count(entry => entry.Name == "XBMContentsBooty" && entry.Param == 0);
        public int ChallengeCallbacks => firedCallbacks.Count(entry => entry.Name == "XBMStageDetailList" && entry.Param == 8);
        public int TeamPreparationCallbacks => firedCallbacks.Count(entry => entry.Name is "XBMPetParty" or "XBMMonsterNotebook");
        public readonly List<uint> OpenedBoards = [];
        public int ClosedRegistrationWindows;
        public bool IsAddonVisible(nint address) => ((Gui.AtkUnitBase*)address)->IsVisible;
        public void SubmitPrepared(object service, nint address, bool ready) => Invoke(service, "SubmitPreparedEntry",
            Pointer.Box((void*)address, typeof(Gui.AtkUnitBase*)), ready);
        public List<string> MovementCommands => Commands.Where(command => command.StartsWith("/vnav moveto ", StringComparison.Ordinal)).ToList();

        public HostFixture()
        {
            try
            {
                player = Proxy(typeof(host::Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter), (method, _) => method.Name switch
                {
                    "get_Position" => Position, "get_IsDead" => PlayerDead, "get_IsCasting" => false,
                    "get_CurrentHp" => PlayerCurrentHp, "get_MaxHp" => PlayerMaximumHp,
                    "get_StatusList" => playerStatuses,
                    "get_ClassJob" => playerJob ?? Default(method.ReturnType),
                    _ => Default(method.ReturnType),
                });
                var objects = Proxy(typeof(host::Dalamud.Plugin.Services.IObjectTable), (method, _) => method.Name switch
                {
                    "get_LocalPlayer" => player,
                    "GetEnumerator" => this.objects.GetEnumerator(),
                    _ => Default(method.ReturnType),
                });
                var conditions = Proxy(typeof(host::Dalamud.Plugin.Services.ICondition), (method, args) =>
                    method.Name == "get_Item" ? Conditions.Contains(args![0]!.ToString()!) : Default(method.ReturnType));
                log = Proxy(typeof(host::Dalamud.Plugin.Services.IPluginLog), (method, args) =>
                {
                    if (method.Name == "Warning" && args?.FirstOrDefault() is string message) Warnings.Add(message);
                    if (method.Name == "Info" && args?.FirstOrDefault() is string info) Information.Add(info);
                    return Default(method.ReturnType);
                });
                pluginInterface = Proxy(typeof(host::Dalamud.Plugin.IDalamudPluginInterface), (method, _) =>
                    method.Name == "get_InstalledPlugins" ? InstalledPlugins : Default(method.ReturnType));
                Replace(typeof(live::VERMAXION.Plugin), "PluginInterface", pluginInterface);
                Replace(typeof(live::VERMAXION.Plugin), "ObjectTable", objects);
                Replace(typeof(live::VERMAXION.Plugin), "Condition", conditions);
                Replace(svc, "Objects", objects);
                Replace(svc, "Condition", conditions);
                Replace(svc, "Log", log);
                var gameGui = Proxy(typeof(host::Dalamud.Plugin.Services.IGameGui), (method, args) =>
                {
                    if (method.Name != "GetAddonByName" || args?.FirstOrDefault() is not string name)
                        return Default(method.ReturnType);
                    if (name == "XBMContentsMainHUD") MainHudReads++;
                    if (name == "SelectYesno") YesNoReads++;
                    return new host::Dalamud.Game.NativeWrapper.AtkUnitBasePtr(addons.GetValueOrDefault(name));
                });
                Replace(svc, "GameGui", gameGui);
                Replace(typeof(live::VERMAXION.Plugin), "GameGui", gameGui);
                Replace(typeof(live::VERMAXION.Plugin), "Log", log);
                Replace(svc, "ClientState", Proxy(typeof(host::Dalamud.Plugin.Services.IClientState), (method, _) => method.Name switch
                {
                    "get_TerritoryType" => Territory, "get_IsLoggedIn" => LoggedIn, _ => Default(method.ReturnType),
                }));
                Replace(svc, "PlayerState", Proxy(typeof(host::Dalamud.Plugin.Services.IPlayerState), (method, _) => method.Name switch
                {
                    "get_IsLoaded" => PlayerLoaded, "get_ContentId" => Character, _ => Default(method.ReturnType),
                }));

                navigation = CreateNavigation();

                var catalogType = Production.GetType("VERMAXION.Beastmaster.CrucibleTeam", true)!;
                var catalog = catalogType.GetField("<FamiliarSheetDatas>k__BackingField", Static)!;
                var oldCatalog = catalog.GetValue(null);
                catalog.SetValue(null, Activator.CreateInstance(catalog.FieldType));
                restore.Add(() => catalog.SetValue(null, oldCatalog));
                var runtime = Production.GetType("VERMAXION.Beastmaster.BeastmasterRuntime", true)!;
                var runtimeService = runtime.GetProperty("Service", Static)!;
                var oldService = runtimeService.GetValue(null);
                restore.Add(() => runtimeService.SetValue(null, oldService));

                CreateNativePlayerAvailability();
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        // Implemented against the existing generated ClientStructs static-address
        // seam; the only synthetic native fact is whether a player slot exists.
        private void CreateNativePlayerAvailability()
        {
            var manager = typeof(host::FFXIVClientStructs.FFXIV.Client.Game.Object.GameObjectManager);
            var address = manager.GetNestedType("Addresses")!.GetField("Instance", Static)!.GetValue(null)!;
            var value = address.GetType().GetField("Value")!;
            var original = value.GetValue(address);
            var size = (int)manager.GetField("StructSize")!.GetRawConstantValue()!;
            var block = Marshal.AllocHGlobal(size);
            restore.Add(() =>
            {
                value.SetValue(address, original);
                Marshal.FreeHGlobal(block);
            });
            Marshal.Copy(new byte[size], 0, block, size);
            var objects = manager.GetField("Objects")!;
            var playerSlot = objects.FieldType.GetField("_indexSorted", Instance)!;
            nativePlayerSlot = block + objects.GetCustomAttribute<FieldOffsetAttribute>()!.Value
                + playerSlot.GetCustomAttribute<FieldOffsetAttribute>()!.Value;
            // Instance uses pInstance directly, with no pointer-to-pointer indirection.
            value.SetValue(address, block);
            NativePlayerAvailable = true;
        }
        public bool NativePlayerAvailable { set => Marshal.WriteIntPtr(nativePlayerSlot, value ? (nint)1 : 0); }

        public void EnableIdleDutyQueue()
        {
            var finder = Allocate<NativeGameUi.ContentsFinder>();
            finder->QueueInfo.QueueState = host::FFXIVClientStructs.FFXIV.Client.Enums.ContentsFinderQueueState.None;
            ReplaceNativeAddress(typeof(NativeGameUi.ContentsFinder), "Instance", (nint)finder);
        }

        public void EnableBeastmasterJob(bool beastmaster = true)
        {
            // Fabricate only one current-schema ClassJob row. Its abbreviation
            // lets the actual service reattach rather than exit at the BST check.
            var lumina = Assembly.Load("Lumina");
            var rawType = lumina.GetType("Lumina.Excel.RawExcelSheet", true)!;
            var pageType = lumina.GetType("Lumina.Excel.ExcelPage", true)!;
            var module = RuntimeHelpers.GetUninitializedObject(lumina.GetType("Lumina.Excel.ExcelModule", true)!);
            var raw = RuntimeHelpers.GetUninitializedObject(rawType);
            var bytes = new byte[112];
            System.Text.Encoding.UTF8.GetBytes(beastmaster ? "BST\0" : "WHM\0").CopyTo(bytes, 108);
            var page = Activator.CreateInstance(pageType, Instance, null, [raw, bytes, (ushort)108], null)!;
            var pages = Array.CreateInstance(pageType, 1); pages.SetValue(page, 0);
            Set(raw, "_pages", pages);
            var lookupType = rawType.GetNestedType("RowOffsetLookup", BindingFlags.Public | BindingFlags.NonPublic)!;
            var lookups = Array.CreateInstance(lookupType, 1);
            lookups.SetValue(Activator.CreateInstance(lookupType, [1u, 0u, (ushort)0, (ushort)1]), 0);
            Set(raw, "_rowOffsetLookupTable", lookups);
            Set(raw, "_rowIndexLookupArray", new[] { 0 });
            Set(raw, "_rowIndexLookupArrayOffset", 1u);
            var playerType = typeof(host::Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter);
            var referenceType = playerType.GetInterfaces().Prepend(playerType)
                .Select(type => type.GetProperty("ClassJob")).First(property => property != null)!.PropertyType;
            var sheetType = lumina.GetType("Lumina.Excel.ExcelSheet`1", true)!.MakeGenericType(referenceType.GenericTypeArguments);
            playerJob = Activator.CreateInstance(referenceType, [module, 1u, null])!;
            Set(playerJob, "_sheet", Activator.CreateInstance(sheetType, raw)!);
        }

        // Existing generated native-address seams point only at allocations and
        // callbacks owned by this fixture. No game process or client is involved.
        public void EnableNativeUi()
        {
            var stage = Allocate<Gui.AtkStage>();
            nativeStage = (nint)stage;
            var stageSlot = Allocate<nint>();
            *stageSlot = nativeStage;
            ReplaceNativeAddress(typeof(Gui.AtkStage), "Instance", (nint)stageSlot);
            var framework = Allocate<host::FFXIVClientStructs.FFXIV.Client.System.Framework.Framework>();
            var frameworkSlot = Allocate<nint>();
            *frameworkSlot = (nint)framework;
            ReplaceNativeAddress(typeof(host::FFXIVClientStructs.FFXIV.Client.System.Framework.Framework), "Instance", (nint)frameworkSlot);
            var ui = Allocate<NativeUi.UIModule>();
            var atk = Allocate<NativeUi.RaptureAtkModule>();
            var uiAddress = (nint)ui;
            nativeAtkModule = (nint)atk;
            ReplaceNativeAddress(typeof(host::FFXIVClientStructs.FFXIV.Client.System.Framework.Framework), "GetUIModule",
                CallbackPointer(new NativeGetter(_ => uiAddress)));
            var uiVtable = AllocatePointers(16);
            uiVtable[7] = CallbackPointer(new NativeGetter(_ => nativeAtkModule));
            *(nint*)ui = (nint)uiVtable;

            ReplaceNativeAddress(typeof(Gui.AtkUldManager), "SearchNodeById", CallbackPointer(new NativeFindNode((manager, id) =>
            {
                var uld = (Gui.AtkUldManager*)manager;
                for (var index = 0; index < uld->NodeListCount; index++)
                    if (uld->NodeList[index] != null && uld->NodeList[index]->NodeId == id) return (nint)uld->NodeList[index];
                return 0;
            })));
            ReplaceNativeAddress(typeof(Gui.AtkResNode), "IsVisible", CallbackPointer(new NativePredicate(node =>
                (byte)((((Gui.AtkResNode*)node)->NodeFlags & Gui.NodeFlags.Visible) != 0 ? 1 : 0))));
            ReplaceNativeAddress(typeof(Gui.AtkResNode), "GetAsAtkComponentNode", CallbackPointer(new NativeGetter(node => node)));
            ReplaceNativeAddress(typeof(Gui.AtkComponentBase), "GetComponentType", CallbackPointer(new NativeIntGetter(component =>
                (int)nativeComponentTypes.GetValueOrDefault(component, Gui.ComponentType.Button))));
            var fire = CallbackPointer(new NativeFireCallback(FireNativeCallback));
            ReplaceNativeAddress(typeof(Gui.AtkUnitBase), "FireCallback", fire);
            var callbackType = Assembly.Load("ECommons").GetType("ECommons.Automation.Callback", true)!;
            if (callbackType.GetField("FireCallback", Static) is { } callbackField)
            {
                var previous = callbackField.GetValue(null);
                callbackField.SetValue(null, Delegate.CreateDelegate(callbackField.FieldType, this,
                    GetType().GetMethod(nameof(FireNativeCallback), Instance)!));
                restore.Add(() => callbackField.SetValue(null, previous));
            }
            var throttlerType = Assembly.Load("ECommons").GetType("ECommons.Throttlers.EzThrottler", true)!;
            var throttler = throttlerType.GetField("Throttler", Static)!;
            var original = throttler.GetValue(null);
            throttler.SetValue(null, Activator.CreateInstance(throttler.FieldType));
            restore.Add(() => throttler.SetValue(null, original));
        }

        public nint AddRankingCheckbox(bool nativeAccepts, string defect = "")
        {
            if (defect == "dispatch full") ((Gui.AtkStage*)nativeStage)->NextEventDispatcherIndex = 32;
            var layout = Allocate<Gui.AtkUnitBase>();
            InitializeAddon(layout, "XBMStageDetailList");
            var checkbox = Allocate<Gui.AtkComponentCheckBox>();
            rankingCheckbox = (nint)checkbox;
            nativeComponentTypes[rankingCheckbox] = Gui.ComponentType.CheckBox;
            var owner = Allocate<Gui.AtkComponentNode>();
            owner->Component = (Gui.AtkComponentBase*)checkbox;
            owner->AtkResNode.Type = (Gui.NodeType)1000;
            owner->AtkResNode.NodeId = 30;
            owner->AtkResNode.ScreenX = 23;
            owner->AtkResNode.ScreenY = 41;
            owner->AtkResNode.NodeFlags = Gui.NodeFlags.Visible | (defect == "disabled" ? 0 : Gui.NodeFlags.Enabled);
            checkbox->OwnerNode = owner;
            checkbox->ButtonTextNode = Allocate<Gui.AtkTextNode>();
            var text = System.Text.Encoding.UTF8.GetBytes("Synthetic ranking label.\0");
            var buffer = AllocateBytes(text.Length);
            Marshal.Copy(text, 0, buffer, text.Length);
            checkbox->ButtonTextNode->NodeText.StringPtr = (byte*)buffer;
            checkbox->ButtonTextNode->NodeText.BufSize = text.Length;
            checkbox->ButtonTextNode->NodeText.BufUsed = text.Length;
            checkbox->ButtonTextNode->NodeText.StringLength = text.Length - 1;
            layout->UldManager.NodeList = (Gui.AtkResNode**)AllocatePointers(1);
            layout->UldManager.NodeList[0] = (Gui.AtkResNode*)owner;
            layout->UldManager.NodeListCount = 1;

            var collision = Allocate<Gui.AtkResNode>();
            checkbox->UldManager.NodeList = (Gui.AtkResNode**)AllocatePointers(1);
            checkbox->UldManager.NodeList[0] = collision;
            checkbox->UldManager.NodeListCount = 1;
            var down = Allocate<Gui.AtkEvent>();
            var click = Allocate<Gui.AtkEvent>();
            down->State.EventType = Gui.AtkEventType.MouseDown;
            down->Param = 351;
            down->Listener = (Gui.AtkEventListener*)checkbox;
            down->Node = collision;
            down->NextEvent = defect == "missing click" ? null : click;
            click->State.EventType = Gui.AtkEventType.MouseClick;
            click->Param = 517;
            click->Listener = defect == "foreign listener" ? (Gui.AtkEventListener*)layout : (Gui.AtkEventListener*)checkbox;
            click->Node = collision;
            if (defect == "global click") click->State.StateFlags = Gui.AtkEventStateFlags.IsGlobalEvent;
            if (defect == "duplicate click")
            {
                var duplicate = Allocate<Gui.AtkEvent>();
                *duplicate = *click;
                click->NextEvent = duplicate;
            }
            collision->AtkEventManager.Event = defect == "missing down" ? click : down;
            var vtable = AllocatePointers(16);
            var pressed = false;
            var collisionAddress = (nint)collision;
            vtable[2] = CallbackPointer(new NativeReceiveEvent((self, type, param, evt, data) =>
            {
                RankingInputs.Add((type, param));
                var binding = (Gui.AtkEvent*)evt;
                var mouse = (Gui.AtkEventData*)data;
                RankingInputMetadataValid &= self == rankingCheckbox && binding->Listener == (Gui.AtkEventListener*)self
                    && (nint)binding->Node == collisionAddress && binding->State.EventType == type
                    && mouse->MouseData.ButtonId == 0 && mouse->MouseData.PosX == 23 && mouse->MouseData.PosY == 41
                    && NativeEventDispatchEnabled;
                if (type == Gui.AtkEventType.MouseDown && param == 351) pressed = true;
                if (type == Gui.AtkEventType.MouseClick && param == 517 && pressed)
                {
                    if (nativeAccepts)
                    {
                        RankingChecked = !RankingChecked;
                        if (NativeEventDispatchEnabled) RankingOwnerNotifications++;
                    }
                    pressed = false;
                }
            }));
            *(nint*)checkbox = (nint)vtable;
            rankingLabelMatches = defect != "wrong label";
            return (nint)layout;
        }

        private bool rankingLabelMatches;
        public bool RankingChecked
        {
            get => ((Gui.AtkComponentCheckBox*)rankingCheckbox)->IsChecked;
            set
            {
                var checkbox = (Gui.AtkComponentCheckBox*)rankingCheckbox;
                checkbox->Flags = value ? checkbox->Flags | (1u << 18) : checkbox->Flags & ~(1u << 18);
            }
        }

        public bool EnsureRanking(nint layout, ref bool submitted)
        {
            var detail = Production.GetType("VERMAXION.Beastmaster.CrucibleUi+Screens+StageDetail", true)!;
            var method = detail.GetMethods(Static).Single(method => method.Name == "EnsureRankedEntry" && method.GetParameters().Length == 4);
            object?[] args = [Pointer.Box((void*)layout, typeof(Gui.AtkUnitBase*)),
                rankingLabelMatches ? "Synthetic ranking label." : "Other label.", submitted, null];
            var result = (bool)method.Invoke(null, args)!;
            submitted = (bool)args[2]!;
            return result;
        }

        public nint AddLoot()
        {
            var loot = Allocate<Gui.AtkUnitBase>();
            InitializeAddon(loot, "XBMContentsBooty");
            var button = AddButton(loot, TakeAllParam, 46);
            loot->UldManager.NodeList = (Gui.AtkResNode**)AllocatePointers(1);
            loot->UldManager.NodeList[0] = (Gui.AtkResNode*)button->AtkComponentBase.OwnerNode;
            loot->UldManager.NodeListCount = 1;
            return (nint)loot;
        }

        public nint AddOk(string text, bool hideOnClick = true)
        {
            var notice = Allocate<NativeUi.AddonSelectOk>();
            var addon = (Gui.AtkUnitBase*)notice;
            InitializeAddon(addon, "SelectOk");
            notice->OkButton = AddButton(addon, 1, 3);
            notice->PromptText = Allocate<Gui.AtkTextNode>();
            var bytes = System.Text.Encoding.UTF8.GetBytes(text + "\0");
            var buffer = AllocateBytes(bytes.Length);
            Marshal.Copy(bytes, 0, buffer, bytes.Length);
            notice->PromptText->NodeText.StringPtr = (byte*)buffer;
            notice->PromptText->NodeText.BufSize = bytes.Length;
            notice->PromptText->NodeText.BufUsed = bytes.Length;
            notice->PromptText->NodeText.StringLength = bytes.Length - 1;
            var address = (nint)notice;
            addonEvents[address] = _ => { if (hideOnClick) ShowAddon(address, false); };
            return address;
        }

        public nint AddYesNo()
        {
            var question = Allocate<NativeUi.AddonSelectYesno>();
            var addon = (Gui.AtkUnitBase*)question;
            InitializeAddon(addon, "SelectYesno");
            question->YesButton = AddButton(addon, 1, 3);
            var address = (nint)question;
            addonEvents[address] = _ => ShowAddon(address, false);
            return address;
        }

        public void ShowAddon(nint address, bool visible) => ((Gui.AtkUnitBase*)address)->IsVisible = visible;
        public nint AddRegistrationWindow(string name)
        {
            var addon = Allocate<Gui.AtkUnitBase>();
            InitializeAddon(addon, name);
            return (nint)addon;
        }
        public void AddItemHud(params ushort[] items)
        {
            // Match the existing native Supplies fixture's empty sheet; this
            // menu test supplies its item rows through the actual HUD instead.
            var data = Production.GetType("VERMAXION.Beastmaster.CrucibleItemData", true)!;
            var sheet = data.GetFields(Static).Single(field => field.FieldType.IsGenericType &&
                field.FieldType.GetGenericTypeDefinition().FullName == "Lumina.Excel.ExcelSheet`1");
            var previous = sheet.GetValue(null);
            var rawType = sheet.FieldType.Assembly.GetType("Lumina.Excel.RawExcelSheet", true)!;
            var raw = RuntimeHelpers.GetUninitializedObject(rawType);
            rawType.GetField("_rowIndexLookupArray", Instance)!.SetValue(raw, Array.Empty<int>());
            rawType.GetField("_rowIndexLookupDict", Instance)!.SetValue(raw, System.Collections.Frozen.FrozenDictionary<int, int>.Empty);
            sheet.SetValue(null, Activator.CreateInstance(sheet.FieldType, raw));
            restore.Add(() => sheet.SetValue(null, previous));
            var hud = Allocate<Gui.AtkUnitBase>(); InitializeAddon(hud, "XBMContentsMainHUD");
            var values = (Gui.AtkValue*)AllocateBytes(60 * sizeof(Gui.AtkValue));
            hud->AtkValues = values; hud->AtkValuesCount = 60;
            var bytes = System.Text.Encoding.UTF8.GetBytes("Synthetic item\0");
            var name = AllocateBytes(bytes.Length); Marshal.Copy(bytes, 0, name, bytes.Length);
            for (var index = 0; index < items.Length; ++index)
            {
                var row = values + 9 + 5 * index;
                row[0].Type = Gui.AtkValueType.Bool; row[0].Bool = true;
                row[1].Type = Gui.AtkValueType.Bool; row[1].Bool = true;
                row[2].Type = Gui.AtkValueType.UInt;
                row[3].Type = Gui.AtkValueType.UInt; row[3].UInt = items[index];
                row[4].Type = Gui.AtkValueType.String; row[4].String = (byte*)name;
            }
        }
        public void UseBoard(live::VERMAXION.Beastmaster.CrucibleBoard board)
        {
            Replace(svc, "DutyState", Proxy(typeof(host::Dalamud.Plugin.Services.IDutyState),
                (method, _) => Default(method.ReturnType)));
            var type = typeof(live::VERMAXION.Beastmaster.CrucibleBoard);
            var duty = type.GetField("cachedDuty", Static)!;
            var cached = type.GetField("cachedBoard", Static)!;
            var beforeDuty = duty.GetValue(null);
            var beforeBoard = cached.GetValue(null);
            restore.Add(() => { duty.SetValue(null, beforeDuty); cached.SetValue(null, beforeBoard); });
            duty.SetValue(null, 0u);
            cached.SetValue(null, board);
        }
        public void AllowOpenBoardUpdate()
        {
            var type = Assembly.Load("ECommons").GetType("ECommons.Throttlers.EzThrottler", true)!;
            type.GetMethod("Reset", Static, null, [typeof(string)], null)!
                .Invoke(null, ["CrucibleOpenBoard"]);
        }
        public void SetAddonReady(nint address, bool ready)
        {
            var addon = (Gui.AtkUnitBase*)address;
            addon->Flags1A1 = ready ? (byte)(addon->Flags1A1 | 1) : (byte)(addon->Flags1A1 & ~1);
        }
        public void SetOkEnabled(nint address, bool enabled)
        {
            var node = ((NativeUi.AddonSelectOk*)address)->OkButton->AtkComponentBase.OwnerNode;
            if (enabled) node->AtkResNode.NodeFlags |= Gui.NodeFlags.Enabled;
            else node->AtkResNode.NodeFlags &= ~Gui.NodeFlags.Enabled;
        }
        public bool TakeAll(nint address)
        {
            var booty = Production.GetType("VERMAXION.Beastmaster.CrucibleUi+Screens+Booty", true)!;
            return (bool)booty.GetMethod("TakeAll", Static)!.Invoke(null,
                [Pointer.Box((void*)address, typeof(Gui.AtkUnitBase*))])!;
        }
        public void RecordLootSubmission(object menus, nint address) => Invoke(menus, "Submitted", "XBMContentsBooty",
            Pointer.Box((void*)address, typeof(Gui.AtkUnitBase*)));
        public void SuppressOrdinaryMenuTick()
        {
            // The real service guard runs while the ordinary menu poll is
            // throttled; the tested helper already supplied its localized text.
            var type = Assembly.Load("ECommons").GetType("ECommons.Throttlers.EzThrottler", true)!;
            type.GetMethod("Throttle", Static, null, [typeof(string), typeof(TimeSpan), typeof(bool)], null)!
                .Invoke(null, ["CrucibleMenus", TimeSpan.FromMinutes(1), true]);
        }

        private void InitializeAddon(Gui.AtkUnitBase* addon, string name)
        {
            addon->NameString = name;
            addon->IsVisible = true;
            addon->Flags1A1 |= 1;
            addon->UldManager.LoadedState = Gui.AtkLoadState.Loaded;
            var vtable = AllocatePointers(80);
            vtable[2] = CallbackPointer(new NativeReceiveEvent((self, _, param, _, _) =>
            {
                receivedEvents.Add((((Gui.AtkUnitBase*)self)->NameString, param));
                if (addonEvents.TryGetValue(self, out var handle)) handle(param);
            }));
            vtable[4] = CallbackPointer(new NativeClose((self, _) =>
            {
                ((Gui.AtkUnitBase*)self)->IsVisible = false;
                ClosedRegistrationWindows++;
                return 1;
            }));
            *(nint*)addon = (nint)vtable;
            addons[name] = (nint)addon;
            ref var list = ref ((NativeUi.RaptureAtkModule*)nativeAtkModule)->RaptureAtkUnitManager.AllLoadedUnitsList;
            list.Entries[list.Count] = addon;
            list.Count++;
        }
        private Gui.AtkComponentButton* AddButton(Gui.AtkUnitBase* addon, int param, uint nodeId)
        {
            var button = Allocate<Gui.AtkComponentButton>();
            var node = Allocate<Gui.AtkComponentNode>();
            var evt = Allocate<Gui.AtkEvent>();
            node->AtkResNode.NodeId = nodeId;
            node->AtkResNode.Type = (Gui.NodeType)1000;
            node->AtkResNode.NodeFlags = Gui.NodeFlags.Enabled | Gui.NodeFlags.Visible;
            node->AtkResNode.AtkEventManager.Event = evt;
            node->Component = (Gui.AtkComponentBase*)button;
            button->AtkComponentBase.AtkResNode = (Gui.AtkResNode*)node;
            button->AtkComponentBase.OwnerNode = node;
            evt->State.EventType = Gui.AtkEventType.ButtonClick;
            evt->Param = (uint)param;
            evt->Listener = (Gui.AtkEventListener*)addon;
            return button;
        }
        private byte FireNativeCallback(Gui.AtkUnitBase* addon, int count, Gui.AtkValue* values, byte _)
        {
            firedCallbacks.Add((addon->NameString, count > 0 ? values[0].Int : -1));
            if (addon->NameString == "XBMStageList" && count >= 2 && values[0].Int == 1)
            {
                OpenedBoards.Add((uint)values[1].Int);
                addon->IsVisible = false;
                ShowAddon(addons["XBMStageDetailList"], true);
                ShowAddon(addons["XBMPetParty"], true);
                RankingChecked = false;
            }
            return 1;
        }
        private nint CallbackPointer(Delegate callback)
        {
            nativeCallbacks.Add(callback);
            return Marshal.GetFunctionPointerForDelegate(callback);
        }
        public void SetHigherDegreesUnlocked(bool unlocked)
            => ReplaceNativeAddress(typeof(NativeGame.QuestManager), "IsQuestComplete",
                CallbackPointer(new NativeGame.QuestManager.Delegates.IsQuestComplete(_ => unlocked)));

        private nint goalInventoryBags;
        public int CurrencyAmount, CurrencyReads, AchievementRequests;
        public uint LastCurrencyItemId, LastAchievementRequest, GoalRequestedIdOverride;
        public bool CurrencyReadFlagsValid = true, AchievementRequestEntersPending = true;
        public bool CurrencyLoaded
        {
            set
            {
                for (var index = 0; index < 4; index++)
                    ((NativeGame.InventoryContainer*)goalInventoryBags)[index].IsLoaded = value;
            }
        }
        public (int State, uint Id, uint Current, uint Maximum) GoalAchievement
        {
            get
            {
                ref var achievement = ref ((NativeGameUi.UIState*)battleUi)->Achievement;
                return ((int)achievement.ProgressRequestState, achievement.ProgressAchievementId,
                    achievement.ProgressCurrent, achievement.ProgressMax);
            }
        }
        public void SetGoalAchievement(int state, uint id, uint current, uint maximum)
        {
            ref var achievement = ref ((NativeGameUi.UIState*)battleUi)->Achievement;
            achievement.ProgressRequestState = (NativeGameUi.Achievement.AchievementState)state;
            achievement.ProgressAchievementId = id;
            achievement.ProgressCurrent = current;
            achievement.ProgressMax = maximum;
        }
        public void ReplaceGoalUi()
        {
            battleUi = (nint)Allocate<NativeGameUi.UIState>();
            ((NativeGameUi.UIState*)battleUi)->PlayerState.IsLoaded = true;
            ReplaceNativeAddress(typeof(NativeGameUi.UIState), "Instance", battleUi);
        }
        public void EnableGoalReaders()
        {
            ((NativeGameUi.UIState*)battleUi)->PlayerState.IsLoaded = true;
            // Existing generated-address seams invoke only these fixture-owned
            // callbacks and allocations. No game process or catalog is opened.
            var inventory = Allocate<NativeGame.InventoryManager>();
            goalInventoryBags = AllocateBytes(4 * sizeof(NativeGame.InventoryContainer));
            ReplaceNativeAddress(typeof(NativeGame.InventoryManager), "Instance", (nint)inventory);
            ReplaceNativeAddress(typeof(NativeGame.InventoryManager), "GetInventoryContainer",
                CallbackPointer(new NativeGoalContainer((_, kind) =>
                {
                    var index = kind switch
                    {
                        NativeGame.InventoryType.Inventory1 => 0, NativeGame.InventoryType.Inventory2 => 1,
                        NativeGame.InventoryType.Inventory3 => 2, NativeGame.InventoryType.Inventory4 => 3, _ => -1,
                    };
                    return index < 0 ? 0 : goalInventoryBags + index * sizeof(NativeGame.InventoryContainer);
                })));
            ReplaceNativeAddress(typeof(NativeGame.InventoryManager), "GetInventoryItemCount",
                CallbackPointer(new NativeGoalItemCount((_, id, hq, equipped, armory, collectability) =>
                {
                    CurrencyReads++;
                    LastCurrencyItemId = id;
                    CurrencyReadFlagsValid &= hq == 0 && equipped == 0 && armory == 0 && collectability == 0;
                    return CurrencyAmount;
                })));
            ReplaceNativeAddress(typeof(NativeGameUi.Achievement), "RequestAchievementProgress",
                CallbackPointer(new NativeGoalAchievementRequest((_, id) =>
                {
                    AchievementRequests++;
                    LastAchievementRequest = id;
                    if (AchievementRequestEntersPending) SetGoalAchievement(1, GoalRequestedIdOverride == 0 ? id : GoalRequestedIdOverride, 0, 0);
                })));
        }
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate nint NativeGoalContainer(nint self, NativeGame.InventoryType kind);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NativeGoalItemCount(nint self, uint id, byte hq, byte equipped, byte armory, short collectability);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void NativeGoalAchievementRequest(nint self, uint id);

        private void ReplaceNativeAddress(Type type, string name, nint pointer)
        {
            var address = type.GetNestedType("Addresses")!.GetField(name, Static)!.GetValue(null)!;
            var value = address.GetType().GetField("Value")!;
            var previous = value.GetValue(address);
            value.SetValue(address, pointer);
            restore.Add(() => value.SetValue(address, previous));
        }
        private T* Allocate<T>() where T : unmanaged => (T*)AllocateBytes(sizeof(T));
        private nint* AllocatePointers(int count) => (nint*)AllocateBytes(count * nint.Size);
        private nint AllocateBytes(int size)
        {
            var block = Marshal.AllocHGlobal(size);
            new Span<byte>((void*)block, size).Clear();
            restore.Add(() => Marshal.FreeHGlobal(block));
            return block;
        }
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate nint NativeGetter(nint self);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate nint NativeFindNode(nint self, uint id);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate byte NativePredicate(nint self);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int NativeIntGetter(nint self);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate byte NativeFireCallback(Gui.AtkUnitBase* self, int count, Gui.AtkValue* values, byte update);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate byte NativeClose(nint self, byte fireCloseCallback);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void NativeReceiveEvent(nint self, Gui.AtkEventType type, int param, nint evt, nint data);

        public void AddBoardObject(uint baseId, Vector3 position) => objects.Add(
            (host::Dalamud.Game.ClientState.Objects.Types.IGameObject)Proxy(
                typeof(host::Dalamud.Game.ClientState.Objects.Types.IGameObject), (method, _) => method.Name switch
                {
                    "get_BaseId" => baseId, "get_Position" => position, _ => Default(method.ReturnType),
                }));

        public void EnableBattle(object service)
        {
            // Native status reads and autoattack calls use only this fixture's
            // allocations/callbacks; the process has no game client attached.
            PlayerMaximumHp = 100;
            var threadFlag = typeof(host::Dalamud.Plugin.IDalamudPluginInterface).Assembly
                .GetType("Dalamud.Utility.ThreadSafety", true)!.GetField("threadStaticIsMainThread", Static)!;
            var oldThread = threadFlag.GetValue(null);
            threadFlag.SetValue(null, true);
            restore.Add(() => threadFlag.SetValue(null, oldThread));
            var statuses = Allocate<NativeGame.StatusManager>();
            battleStatuses = (nint)statuses;
            playerStatuses = Activator.CreateInstance(typeof(host::Dalamud.Game.ClientState.Statuses.StatusList),
                Instance, null, [(nint)statuses], null);
            var ui = Allocate<NativeGameUi.UIState>();
            battleUi = (nint)ui;
            ReplaceNativeAddress(typeof(NativeGameUi.UIState), "Instance", battleUi);
            var manager = Allocate<NativeGame.ActionManager>();
            ReplaceNativeAddress(typeof(NativeGame.ActionManager), "Instance", (nint)manager);
            ReplaceNativeAddress(typeof(NativeGame.ActionManager), "UseAction", CallbackPointer(new NativeUseAction(
                (_, _, id, target, _, _, _, _) =>
                {
                    AutoattackCalls.Add((id, target));
                    AutoAttacking = !AutoAttacking;
                    return 1;
                })));
            var hostile = Assembly.Load("ECommons").GetType("ECommons.GameFunctions.ObjectFunctions", true)!
                .GetField("GetNameplateColorNative", Static)!;
            var oldHostile = hostile.GetValue(null);
            hostile.SetValue(null, Delegate.CreateDelegate(hostile.FieldType, this,
                typeof(HostFixture).GetMethod(nameof(HostileNameplate), Instance)!));
            restore.Add(() => hostile.SetValue(null, oldHostile));
            var enemy = Proxy(typeof(host::Dalamud.Game.ClientState.Objects.Types.IBattleNpc), (method, _) => method.Name switch
            {
                "get_EntityId" => 1001u, "get_GameObjectId" => 1001UL, "get_Address" => (nint)1001,
                "get_Position" => Position + new Vector3(1, 0, 0), "get_CurrentHp" => EnemyHp,
                "get_IsTargetable" => true, _ => Default(method.ReturnType),
            });
            objects.Add((host::Dalamud.Game.ClientState.Objects.Types.IGameObject)enemy);
            BattleTarget = enemy;
            Replace(svc, "Targets", Proxy(typeof(host::Dalamud.Plugin.Services.ITargetManager), (method, args) =>
            {
                if (method.Name == "get_Target") return BattleTarget;
                if (method.Name == "set_Target") BattleTarget = args![0];
                return Default(method.ReturnType);
            }));

            var combatType = Production.GetType("VERMAXION.Beastmaster.BeastmasterCombat", true)!;
            var providerType = combatType.GetNestedType("IProvider", BindingFlags.NonPublic)!;
            var stateType = combatType.GetNestedType("State", BindingFlags.NonPublic)!;
            var targetType = combatType.GetNestedType("Target", BindingFlags.NonPublic)!;
            var rotationName = (string)combatType.GetField("RotationName", Static)!.GetRawConstantValue()!;
            CombatState = Activator.CreateInstance(stateType,
                [new object(), true, true, null, false, false, true, rotationName, "", true, false, false, 0u, 0u, true]);
            var provider = Proxy(providerType, (method, args) =>
            {
                switch (method.Name)
                {
                    case "CancelRotation": return true;
                    case "Read": return CombatState;
                    case "ReadTarget":
                        var hold = HoldOffense || !Conditions.Contains("InCombat") &&
                            Read<bool>(CombatState!, "UseScriptedFamiliars") && !PreparationReady;
                        return Activator.CreateInstance(targetType,
                            [hold ? 0UL : 1001UL, !hold && TargetCanAttack, 0u, 0u]);
                    case "Control":
                        CombatControls++;
                        Set(CombatState!, "Owner", args![0]);
                        Set(CombatState!, "Active", args[1]);
                        Set(CombatState!, "AllowAttacks", args[2]);
                        Set(CombatState!, "UseBmrMovement", args[3]);
                        Set(CombatState!, "UseScriptedFamiliars", args[4]);
                        if ((bool)args[1]!) CombatActivations.Add(((bool)args[2]!, (bool)args[4]!));
                        return "";
                    case "Prepare":
                        PreparationCalls++;
                        Set(CombatState!, "UseScriptedFamiliars", true);
                        return PreparationReady ? "{\"Ready\":true,\"Status\":\"Prepared\",\"Error\":\"\"}"
                            : "{\"Ready\":false,\"Status\":\"Preparing\",\"Error\":\"\"}";
                    case "Release":
                        Set(CombatState!, "Owner", null);
                        Set(CombatState!, "Active", false);
                        Set(CombatState!, "AllowAttacks", false);
                        return "";
                    default: throw new InvalidOperationException("Unexpected synthetic combat provider operation: " + method.Name);
                }
            });
            Set(Field(service, "combat")!, "provider", provider);
        }
        private byte HostileNameplate(nint _) => EnemyHostile ? (byte)4 : (byte)0;
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate byte NativeUseAction(NativeGame.ActionManager* self, NativeGame.ActionType type,
            uint action, ulong target, uint extra, NativeGame.ActionManager.UseActionMode mode, uint combo, bool* area);

        public object CreateService(bool separateNavigation = false)
        {
            var settings = new live::VERMAXION.Beastmaster.BeastmasterSettings();
            var data = new live::VERMAXION.Beastmaster.BeastmasterCharacterData();
            return Activator.CreateInstance(ServiceType, Instance, null,
                [new Func<live::VERMAXION.Beastmaster.BeastmasterSettings>(() => settings),
                 new Func<live::VERMAXION.Beastmaster.BeastmasterCharacterData>(() => data),
                 new Action(() => { }), separateNavigation ? CreateNavigation() : navigation, null, null], null)!;
        }

        private object CreateNavigation()
        {
            var navType = typeof(live::VERMAXION.IPC.VNavmeshIPC);
            var instance = RuntimeHelpers.GetUninitializedObject(navType);
            Set(instance, "log", log);
            Set(instance, "groundRecovery", new live::VERMAXION.Models.GroundNavigationRecoveryTracker());
            Set(instance, "commandManager", Proxy(typeof(host::Dalamud.Plugin.Services.ICommandManager), (method, args) =>
            {
                if (method.Name != "ProcessCommand") return Default(method.ReturnType);
                Commands.Add((string)args![0]!);
                return (string)args[0]! != "/vnav stop" || StopAccepted;
            }));
            foreach (var name in new[] { "pathIsRunningSubscriber", "pathfindInProgressSubscriber", "navIsReadySubscriber" })
            {
                var field = navType.GetField(name, Instance)!;
                field.SetValue(instance, Proxy(field.FieldType, (method, _) =>
                {
                    if (method.Name != "InvokeFunc") return Default(method.ReturnType);
                    if (NavigationUnavailable) throw new InvalidOperationException("Synthetic navigation status unavailable");
                    return name switch
                    {
                        "navIsReadySubscriber" => NavigationReady,
                        "pathIsRunningSubscriber" => PathRunning,
                        _ => Pathfinding,
                    };
                }));
            }
            return instance;
        }

        private void Replace(Type type, string name, object value)
        {
            var property = type.GetProperty(name, Static)!;
            var previous = property.GetValue(null);
            property.SetValue(null, value);
            restore.Add(() => property.SetValue(null, previous));
        }
        private static object Proxy(Type type, Func<MethodInfo, object?[]?, object?> handler)
        {
            var proxy = DispatchProxy.Create(type, typeof(HostProxy));
            ((HostProxy)proxy).Handler = handler;
            return proxy;
        }
        private static object? Default(Type type) => type == typeof(void) || !type.IsValueType ? null : Activator.CreateInstance(type);
        public void Dispose()
        {
            for (var index = restore.Count - 1; index >= 0; index--) restore[index]();
        }
    }
}
