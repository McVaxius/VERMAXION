extern alias host;
extern alias live;

using System.Reflection;
using Xunit;
using Race = live::VERMAXION.Services.ChocoboRaceService;
using ContentsId = host::FFXIVClientStructs.FFXIV.Client.UI.Agent.ContentsId;
using ContentsType = host::FFXIVClientStructs.FFXIV.Client.UI.Agent.ContentsType;

public sealed class ChocoboRaceAdmissionTests
{
    private const byte RewardRace = 21;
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

    private static T Resolve<T>(string method) where T : Delegate
        => typeof(Race).GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic)!.CreateDelegate<T>();
}
