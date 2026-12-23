#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using VERMAXION.Models;
using Xunit;

namespace VERMAXION.Tests;

public sealed class SixItemConfigurationTests
{
    [Fact]
    public void ExistingConfigurationAcknowledgesWizardWhileNewInstallOpensIt()
    {
        var existing = SetupWizardMigrationPolicy.Decide(true, false, false);
        var fresh = SetupWizardMigrationPolicy.Decide(false, false, false);

        Assert.True(existing.Completed);
        Assert.True(existing.Migrated);
        Assert.False(existing.ShouldAutoOpen);
        Assert.False(fresh.Completed);
        Assert.True(fresh.Migrated);
        Assert.True(fresh.ShouldAutoOpen);
    }

    [Fact]
    public void MigratedWizardStateIsNotReopenedOrOverwritten()
    {
        var decision = SetupWizardMigrationPolicy.Decide(false, true, true);

        Assert.True(decision.Completed);
        Assert.True(decision.Migrated);
        Assert.False(decision.ShouldAutoOpen);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(5, 5)]
    [InlineData(8, 10)]
    [InlineData(12, 12)]
    [InlineData(18, 14)]
    [InlineData(20, 15)]
    [InlineData(30, 15)]
    public void FcBuffInactiveActionCapacityFollowsFreeCompanyRank(int rank, int expectedCapacity)
    {
        Assert.Equal(expectedCapacity, FcBuffStockPolicy.InactiveActionCapacityForRank(rank));
    }

    [Theory]
    [InlineData(0, 4, 15, 11)]
    [InlineData(2, 5, 12, 7)]
    [InlineData(0, 10, 10, 0)]
    [InlineData(5, 6, 5, 0)]
    public void FcBuffFreeSlotsIncludeOtherActions(int sweeteners, int occupied, int capacity, int free)
        => Assert.Equal(free, FcActionInventoryReadResult.Succeeded(sweeteners, occupied).FreeSlots(capacity));

    [Fact]
    public void FcBuffInactiveActionCapacityRejectsUnknownRanks()
    {
        Assert.Null(FcBuffStockPolicy.InactiveActionCapacityForRank(null));
        Assert.Null(FcBuffStockPolicy.InactiveActionCapacityForRank(0));
        Assert.Null(FcBuffStockPolicy.InactiveActionCapacityForRank(31));
    }

    [Theory]
    [InlineData(0, 12)]
    [InlineData(4, 8)]
    public void FcBuffTwelveSlotCompanyBuysOnlyTheLiveShortfall(int liveCount, int expectedPurchaseQuantity)
    {
        var capacity = FcBuffStockPolicy.InactiveActionCapacityForRank(12);

        Assert.Equal(
            expectedPurchaseQuantity,
            FcBuffStockPolicy.RequiredPurchaseQuantity(
                maintainTarget: true,
                configuredQuantity: 15,
                inactiveActionCapacity: capacity!.Value,
                liveCount: liveCount,
                willActivate: false));
    }

    [Theory]
    [InlineData(0, false, FishingStockCatalogPolicy.DefaultVersatileLureTarget)]
    [InlineData(37, true, 37)]
    public void LegacyLureMigrationPreservesPositiveAndDisablesZero(
        int legacyTarget,
        bool expectedEnabled,
        int expectedTarget)
    {
        var values = new Dictionary<uint, FishingStockSetting>();

        Assert.True(FishingStockCatalogPolicy.MigrateLegacy(
            values,
            legacyTarget,
            FishingStockCatalogPolicy.CreateDefaultCatalog()));

        var lure = values[FishingStockItemIds.VersatileLure];
        Assert.Equal(expectedEnabled, lure.Enabled);
        Assert.Equal(expectedTarget, lure.Target);
        // 5 rows: lure + 3 optional baits + Lentils and Chestnuts (4674), the eat-on-boat food row.
        Assert.Equal(5, values.Count);
        // The food row is seeded from its catalog defaults: disabled, Target 10, reorder point Min 4.
        var food = values[FishingStockItemIds.LentilsAndChestnuts];
        Assert.False(food.Enabled);
        Assert.Equal(FishingStockCatalogPolicy.DefaultFoodTarget, food.Target);
        Assert.Equal(FishingStockCatalogPolicy.DefaultFoodMin, food.Min);
    }

    [Fact]
    public void CatalogAddRejectsDuplicatesAndRemovePurgesEveryMap()
    {
        var catalog = FishingStockCatalogPolicy.CreateDefaultCatalog();
        const uint addedItem = 12345;
        var accountDefault = FishingStockCatalogPolicy.CreateDefaultSettings();
        var character = FishingStockCatalogPolicy.CreateDefaultSettings();

        Assert.True(FishingStockCatalogPolicy.TryAdd(catalog, addedItem, 17, true));
        Assert.False(FishingStockCatalogPolicy.TryAdd(catalog, addedItem, 99, false));
        FishingStockCatalogPolicy.SyncRow(accountDefault, catalog[^1]);
        FishingStockCatalogPolicy.SyncRow(character, catalog[^1]);

        Assert.True(FishingStockCatalogPolicy.Remove(
            catalog,
            addedItem,
            new[] { accountDefault, character }));
        Assert.DoesNotContain(catalog, row => row.ItemId == addedItem);
        Assert.False(accountDefault.ContainsKey(addedItem));
        Assert.False(character.ContainsKey(addedItem));

        Assert.True(FishingStockCatalogPolicy.TryAdd(catalog, addedItem, 99, false));
        Assert.Equal(99, catalog[^1].DefaultTarget);
        Assert.False(catalog[^1].DefaultEnabled);
    }

    [Fact]
    public void CatalogNormalizationPreservesFirstOccurrenceAndOrder()
    {
        var catalog = new List<FishingStockCatalogEntry>
        {
            new() { ItemId = 9, DefaultTarget = 10, DefaultEnabled = true },
            new() { ItemId = 7, DefaultTarget = -2, DefaultEnabled = false },
            new() { ItemId = 9, DefaultTarget = 99, DefaultEnabled = false },
        };

        Assert.True(FishingStockCatalogPolicy.NormalizeCatalog(catalog));
        Assert.Equal([9u, 7u], catalog.Select(row => row.ItemId));
        Assert.Equal(10, catalog[0].DefaultTarget);
        Assert.Equal(0, catalog[1].DefaultTarget);
    }

    [Fact]
    public void ExplicitRowSyncCopiesDefaultsWithoutSharedReferences()
    {
        var row = new FishingStockCatalogEntry
        {
            ItemId = FishingStockItemIds.Krill,
            DefaultEnabled = true,
            DefaultTarget = 41,
        };
        var first = new Dictionary<uint, FishingStockSetting>();
        var second = new Dictionary<uint, FishingStockSetting>();

        FishingStockCatalogPolicy.SyncRow(first, row);
        FishingStockCatalogPolicy.SyncRow(second, row);
        first[row.ItemId].Target = 3;

        Assert.Equal(41, second[row.ItemId].Target);
        Assert.True(second[row.ItemId].Enabled);
    }

    [Fact]
    public void EnabledCatalogOrderProducesExactMissingQuantities()
    {
        var catalog = FishingStockCatalogPolicy.CreateDefaultCatalog();
        var values = FishingStockCatalogPolicy.CreateDefaultSettings();
        values[FishingStockItemIds.PlumpWorm].Enabled = true;
        values[FishingStockItemIds.PlumpWorm].Target = 10;
        var counts = new Dictionary<uint, int>
        {
            [FishingStockItemIds.VersatileLure] = 4,
            [FishingStockItemIds.PlumpWorm] = 7,
        };

        var requirements = FishingStockCatalogPolicy.BuildRequirements(
            catalog,
            values,
            itemId => counts.GetValueOrDefault(itemId));

        Assert.Equal(
            [FishingStockItemIds.VersatileLure, FishingStockItemIds.PlumpWorm],
            requirements.Select(requirement => requirement.ItemId));
        Assert.Equal([18, 3], requirements.Select(requirement => requirement.MissingQuantity));
    }

    [Fact]
    public void PartialAdsPurchasesOnlyBlockWhenVersatileLureIsZero()
    {
        var optional = new FishingStockPurchaseOutcome(
            FishingStockItemIds.Krill, 10, 0, 0, 10, false, "ADS failed");
        var lureRemaining = new FishingStockPurchaseOutcome(
            FishingStockItemIds.VersatileLure, 10, 1, 1, 10, false, "partial");
        var lureEmpty = lureRemaining with { AcquiredQuantity = 0, InventoryAfter = 0 };

        Assert.True(optional.IsPartialFailure);
        Assert.True(optional.CanContinueFishing);
        Assert.True(lureRemaining.CanContinueFishing);
        Assert.False(lureEmpty.CanContinueFishing);
    }

    [Fact]
    public void FcBuffActivationDefaultsOffPropagatesAndKeepsRefillActive()
    {
        var fresh = CharacterConfig.CreateNew();
        Assert.False(fresh.AllowFCBuffActivation);
        Assert.False(fresh.MaintainFCBuffStockTarget);

        var legacy = JsonSerializer.Deserialize<CharacterConfig>("{\"EnableFCBuffRefill\":true}")!;
        Assert.True(legacy.EnableFCBuffRefill);
        Assert.False(legacy.AllowFCBuffActivation);
        Assert.False(legacy.MaintainFCBuffStockTarget);

        var configured = fresh;
        configured.EnableFCBuffRefill = true;
        configured.AllowFCBuffActivation = true;
        configured.MaintainFCBuffStockTarget = true;
        Assert.True(configured.Clone().AllowFCBuffActivation);
        Assert.True(configured.Clone().MaintainFCBuffStockTarget);

        var wizardTarget = CharacterConfig.CreateNew();
        var wizardImpact = SetupWizardPolicy.GetImpact(SetupWizardKind.FcBuff, wizardTarget, configured);
        SetupWizardPolicy.Apply(SetupWizardKind.FcBuff, configured, wizardTarget);
        Assert.Contains(wizardImpact, change => change.Key == nameof(CharacterConfig.AllowFCBuffActivation));
        Assert.Contains(wizardImpact, change => change.Key == nameof(CharacterConfig.MaintainFCBuffStockTarget));
        Assert.True(wizardTarget.AllowFCBuffActivation);
        Assert.True(wizardTarget.MaintainFCBuffStockTarget);

        var liveStock = new FcActionStockEntry { KnownSealSweetenerTwoCount = 3 };
        Assert.Equal(
            FcBuffStockAction.Reconcile,
            FcBuffStockPolicy.Decide(
                allowActivation: false,
                sealSweetenerTwoAlreadyActive: true,
                liveStock,
                reconciliationRequired: true));

        liveStock.KnownSealSweetenerTwoCount = 0;
        Assert.Equal(
            FcBuffStockAction.Purchase,
            FcBuffStockPolicy.Decide(false, false, liveStock, reconciliationRequired: false));

        liveStock.KnownSealSweetenerTwoCount = 3;
        Assert.Equal(
            FcBuffStockAction.Satisfied,
            FcBuffStockPolicy.Decide(false, false, liveStock, reconciliationRequired: false));
        Assert.Equal(3, liveStock.KnownSealSweetenerTwoCount);

        Assert.Equal(
            FcBuffStockAction.ActivateCached,
            FcBuffStockPolicy.Decide(true, false, liveStock, reconciliationRequired: false));
        const ulong fcId = 88;
        var ledger = new Dictionary<ulong, FcActionStockEntry> { [fcId] = liveStock };
        Assert.True(FcBuffStockPolicy.ApplyConfirmedActivation(ledger, fcId, DateTime.UtcNow));
        Assert.Equal(2, liveStock.KnownSealSweetenerTwoCount);
    }

    [Theory]
    [InlineData(false, 0, false, 15)]
    [InlineData(false, 4, false, 0)]
    [InlineData(true, 0, false, 15)]
    [InlineData(true, 4, false, 11)]
    [InlineData(true, 15, false, 0)]
    [InlineData(true, 18, false, 0)]
    [InlineData(true, 15, true, 1)]
    [InlineData(true, 0, true, 16)]
    public void FcBuffStockTargetBuysOnlyTheRequiredQuantity(
        bool maintainTarget,
        int liveCount,
        bool willActivate,
        int expectedPurchaseQuantity)
    {
        Assert.Equal(
            expectedPurchaseQuantity,
            FcBuffStockPolicy.RequiredPurchaseQuantity(
                maintainTarget,
                configuredQuantity: 15,
                inactiveActionCapacity: 15,
                liveCount: liveCount,
                willActivate: willActivate));
    }

    [Fact]
    public void FcBuffStockTargetKeepsTheExistingBoundAndAddsAtMostOneReplacement()
    {
        Assert.Equal(
            FCBuffRecoveryPolicy.MaxPurchaseAttempts + 1,
            FcBuffStockPolicy.RequiredPurchaseQuantity(
                maintainTarget: true,
                configuredQuantity: int.MaxValue,
                inactiveActionCapacity: 15,
                liveCount: 0,
                willActivate: true));
    }

    [Fact]
    public void FcActiveActionTopsOffWithoutReplacementButConfirmedActivationDecrements()
    {
        const ulong fcId = 88;
        var ledger = new Dictionary<ulong, FcActionStockEntry>
        {
            [fcId] = new() { KnownSealSweetenerTwoCount = 3 },
        };

        Assert.Equal(
            FcBuffStockAction.Satisfied,
            FcBuffStockPolicy.Decide(true, true, ledger[fcId], reconciliationRequired: false));
        Assert.Equal(
            12,
            FcBuffStockPolicy.RequiredPurchaseQuantity(
                maintainTarget: true,
                configuredQuantity: 15,
                inactiveActionCapacity: 15,
                liveCount: ledger[fcId].KnownSealSweetenerTwoCount,
                willActivate: false));
        Assert.Equal(3, ledger[fcId].KnownSealSweetenerTwoCount);
        Assert.True(FcBuffStockPolicy.ApplyConfirmedActivation(ledger, fcId, DateTime.UtcNow));
        Assert.Equal(2, ledger[fcId].KnownSealSweetenerTwoCount);
    }

    [Fact]
    public void FcReadFailurePreservesCacheAndForcesReconciliation()
    {
        const ulong fcId = 99;
        var originalTimestamp = new DateTime(2026, 7, 23, 12, 0, 0, DateTimeKind.Utc);
        var ledger = new Dictionary<ulong, FcActionStockEntry>
        {
            [fcId] = new()
            {
                KnownSealSweetenerTwoCount = 4,
                LastVerifiedAtUtc = originalTimestamp,
            },
        };

        Assert.Equal(
            FcBuffStockAction.Reconcile,
            FcBuffStockPolicy.Decide(true, false, ledger[fcId], reconciliationRequired: true));
        Assert.False(FcBuffStockPolicy.ApplyReconciliation(
            ledger,
            fcId,
            FcActionInventoryReadResult.Failed("unreadable"),
            originalTimestamp.AddHours(1)));
        Assert.Equal(4, ledger[fcId].KnownSealSweetenerTwoCount);
        Assert.Equal(originalTimestamp, ledger[fcId].LastVerifiedAtUtc);
    }

    [Fact]
    public void FcSuccessfulZeroReconciliationPersistsByFreeCompanyIdAcrossReload()
    {
        const ulong fcId = 123456;
        var verified = new DateTime(2026, 7, 23, 15, 30, 0, DateTimeKind.Utc);
        var ledger = new Dictionary<ulong, FcActionStockEntry>();

        Assert.True(FcBuffStockPolicy.ApplyReconciliation(
            ledger,
            fcId,
            FcActionInventoryReadResult.Succeeded(0, 0),
            verified));
        var json = JsonSerializer.Serialize(ledger);
        var reloaded = JsonSerializer.Deserialize<Dictionary<ulong, FcActionStockEntry>>(json)!;

        Assert.Equal(0, reloaded[fcId].KnownSealSweetenerTwoCount);
        Assert.Equal(verified, reloaded[fcId].LastVerifiedAtUtc);
        Assert.Equal(
            FcBuffStockAction.Reconcile,
            FcBuffStockPolicy.Decide(true, false, reloaded[fcId], reconciliationRequired: true));
    }
}
