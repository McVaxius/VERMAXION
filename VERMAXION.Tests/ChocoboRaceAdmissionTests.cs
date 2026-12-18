extern alias host;
extern alias live;

using System.Reflection;
using Xunit;
using Race = live::VERMAXION.Services.ChocoboRaceService;
using ContentsId = host::FFXIVClientStructs.FFXIV.Client.UI.Agent.ContentsId;
using ContentsType = host::FFXIVClientStructs.FFXIV.Client.UI.Agent.ContentsType;
using QueueState = host::FFXIVClientStructs.FFXIV.Client.Enums.ContentsFinderQueueState;

public sealed class ChocoboRaceAdmissionTests
{
    private const byte RewardRace = 21;
    private const byte RewardRaceConfirmation = 26;
    private const byte NoRewardsRandom = 25;
    private const byte NoRewardsRandomConfirmation = 27;
    private const byte NoRewardsTranquilPaths = 24;
    private delegate bool QueueConfirmation(int previousTimestamp, int timestamp, byte roulette, ReadOnlySpan<ContentsId> entries);
    private static readonly QueueConfirmation ConfirmsQueue = Resolve<QueueConfirmation>("ConfirmsOrdinaryRaceQueue");

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(49, true)]
    [InlineData(50, true)]
    [InlineData(51, false)]
    public void RankMustBeAnInitializedRacingRank(int rank, bool valid)
        => Assert.Equal(valid, Resolve<Func<int, bool>>("IsValidRaceChocoboRank")(rank));

    [Fact]
    public void MatchingNewQueueCanBeConfirmedByEitherNativeRepresentation()
    {
        Assert.True(ConfirmsQueue(100, 101, RewardRace, []));
        Assert.True(ConfirmsQueue(100, 101, 0, [Roulette(RewardRace)]));
        Assert.False(ConfirmsQueue(100, 100, RewardRace, [Roulette(RewardRace)]));
        Assert.False(ConfirmsQueue(100, 0, RewardRace, [Roulette(RewardRace)]));
    }

    [Fact]
    public void MixedStaleAndNoRewardsSelectionsCannotProveOurQueue()
    {
        Assert.False(ConfirmsQueue(100, 101, NoRewardsTranquilPaths, [Roulette(RewardRace)]));
        Assert.False(ConfirmsQueue(100, 101, RewardRace, [Roulette(NoRewardsTranquilPaths)]));
        Assert.False(ConfirmsQueue(100, 101, RewardRace, [Roulette(RewardRace), Roulette(NoRewardsTranquilPaths)]));
        Assert.False(ConfirmsQueue(100, 101, 0, []));
        Assert.False(ConfirmsQueue(100, 101, 0, [new ContentsId { ContentType = ContentsType.Regular, Id = RewardRace }]));
        Assert.False(ConfirmsQueue(100, 101, RewardRaceConfirmation, [Roulette(RewardRaceConfirmation)]));
        Assert.False(ConfirmsQueue(100, 101, 0, [Roulette(RewardRaceConfirmation)]));
    }

    [Theory]
    [InlineData(481u, false)]
    [InlineData(496u, false)]
    [InlineData(497u, true)]
    [InlineData(535u, true)]
    [InlineData(536u, false)]
    [InlineData(576u, false)]
    public void CourseValidationExcludesTutorialChallengeAndVerminion(uint cfc, bool valid)
        => Assert.Equal(valid, Resolve<Func<uint, bool>>("IsRegularRacingCourse")(cfc));

    private static ContentsId Roulette(uint id) => new() { ContentType = ContentsType.Roulette, Id = id };

    [Fact]
    public void RacingPopRetainsQueueOwnershipAfterRouletteFieldsClear()
    {
        var matches = Resolve<Func<int, int, byte, bool>>("MatchesOrdinaryRaceQueueStamp");
        Assert.True(matches(101, 101, 0));
        Assert.True(matches(101, 101, RewardRace));
        Assert.False(matches(0, 0, RewardRace));
        Assert.False(matches(101, 102, RewardRace));
        Assert.False(matches(101, 101, NoRewardsTranquilPaths));
    }

    [Fact]
    public void ReadyPopCanUseTheRacingTitleOnlyWhenTheNativeIdIsMissing()
    {
        var matches = Resolve<Func<ContentsId, bool, bool>>("MatchesOrdinaryRacePop");
        Assert.True(matches(default, true));
        Assert.False(matches(default, false));
        Assert.True(matches(Roulette(RewardRace), false));
        Assert.False(matches(Roulette(NoRewardsTranquilPaths), true));
        Assert.True(matches(new ContentsId { ContentType = ContentsType.Regular, Id = 497 }, false));
        Assert.False(matches(new ContentsId { ContentType = ContentsType.Regular, Id = 576 }, true));
    }

    [Fact]
    public void OwnedRewardQueueAcceptsItsInternalConfirmationRoulette()
    {
        var matchesStamp = Resolve<Func<int, int, byte, bool>>("MatchesOrdinaryRaceQueueStamp");
        var matchesPop = Resolve<Func<ContentsId, bool, bool>>("MatchesOrdinaryRacePop");

        Assert.True(ConfirmsQueue(100, 101, RewardRace, [Roulette(RewardRace)]));
        Assert.True(matchesStamp(101, 101, RewardRaceConfirmation));
        Assert.True(matchesPop(Roulette(RewardRaceConfirmation), false));
        Assert.False(matchesStamp(101, 102, RewardRaceConfirmation));
        Assert.False(matchesPop(new ContentsId { ContentType = ContentsType.Regular, Id = RewardRaceConfirmation }, true));

        foreach (var noRewards in new[] { NoRewardsRandom, NoRewardsRandomConfirmation })
        {
            Assert.False(matchesStamp(101, 101, noRewards));
            Assert.False(matchesPop(Roulette(noRewards), true));
        }
    }

    [Fact]
    public void KnownRaceCanCommenceBeforeQueueStateCatchesUp()
    {
        var ready = Resolve<Func<QueueState, ContentsId, bool, bool>>("IsOrdinaryRaceConfirmationReady");
        Assert.True(ready(QueueState.Queued, Roulette(RewardRaceConfirmation), false));
        Assert.True(ready(QueueState.Ready, default, true));
        Assert.False(ready(QueueState.Queued, default, true));
        Assert.False(ready(QueueState.Queued, Roulette(NoRewardsRandomConfirmation), true));
        Assert.False(ready(QueueState.Pending, Roulette(RewardRaceConfirmation), true));
        Assert.False(ready(QueueState.Accepted, Roulette(RewardRaceConfirmation), true));
    }

    private static T Resolve<T>(string method) where T : Delegate
        => typeof(Race).GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic)!.CreateDelegate<T>();
}
