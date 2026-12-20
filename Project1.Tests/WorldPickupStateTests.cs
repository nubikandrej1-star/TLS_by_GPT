using TLS.Systems;
using Xunit;

namespace TheLastSignal.Tests;

public sealed class WorldPickupStateTests
{
    [Fact]
    public void TryCollect_AddsItemAndRejectsDuplicateWorldIdentifier()
    {
        var inventory = new PlayerInventory();
        var pickups = new WorldPickupState();

        Assert.True(pickups.TryCollect("Control-Room/fuse_01", InventoryItemKind.Fuse, inventory));
        Assert.False(pickups.TryCollect("Control-Room/fuse_01", InventoryItemKind.Fuse, inventory));
        Assert.Equal(new ItemStack(InventoryItemKind.Fuse, 1), inventory.CarriedItems[0]);
        Assert.Single(pickups.CollectedIds);
    }

    [Fact]
    public void TryCollect_WhenInventoryIsFullLeavesPickupUncollected()
    {
        var inventory = new PlayerInventory();
        InventoryItemKind[] carriedKinds =
        {
            InventoryItemKind.Food,
            InventoryItemKind.Battery,
            InventoryItemKind.Fuse,
            InventoryItemKind.Key,
            InventoryItemKind.Tape
        };
        foreach (InventoryItemKind kind in carriedKinds)
            Assert.True(inventory.TryAdd(kind));
        var pickups = new WorldPickupState();

        Assert.False(pickups.TryCollect("Main-Corridor/food_01", InventoryItemKind.MedicalKit, inventory));
        Assert.Empty(pickups.CollectedIds);
    }

    [Fact]
    public void TryRestoreSnapshot_RejectsUnknownOrDuplicateIdsWithoutChangingState()
    {
        var pickups = new WorldPickupState();
        Assert.True(pickups.TryRestoreSnapshot(
            new[] { "Control-Room/fuse_01" },
            new[] { "Control-Room/fuse_01", "Radio-Room/tape_01" }));

        Assert.False(pickups.TryRestoreSnapshot(
            new[] { "Control-Room/fuse_01", "Unknown/ghost" },
            new[] { "Control-Room/fuse_01", "Radio-Room/tape_01" }));
        Assert.Single(pickups.CollectedIds);
        Assert.Contains("Control-Room/fuse_01", pickups.CollectedIds);
    }
}