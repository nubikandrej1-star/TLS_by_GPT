using System.Collections.Generic;
using TLS.Systems;
using Xunit;

namespace TheLastSignal.Tests
{
    public sealed class WorldPickupStateTests
    {
        [Fact]
        public void TryCollect_AddsItemAndMarksStableWorldIdentity()
        {
            var inventory = new InventoryComponent();
            var state = new WorldPickupState();

            bool collected = state.TryCollect("Station-Entrance/flashlight-pickup-01", "battery", inventory);

            Assert.True(collected);
            Assert.Equal("battery", inventory.GetItem(0));
            Assert.True(state.IsCollected("Station-Entrance/flashlight-pickup-01"));
        }

        [Fact]
        public void TryCollect_DoesNotMarkPickupWhenInventoryIsFull()
        {
            var inventory = new InventoryComponent();
            var state = new WorldPickupState();
            for (int i = 0; i < InventoryComponent.Capacity; i++)
                Assert.True(inventory.TryAdd("food"));

            bool collected = state.TryCollect("Station-Entrance/food-pickup-01", "battery", inventory);

            Assert.False(collected);
            Assert.False(state.IsCollected("Station-Entrance/food-pickup-01"));
            Assert.Equal(InventoryComponent.Capacity, inventory.Count);
        }

        [Fact]
        public void TryRestoreSnapshot_RestoresCollectedItemsAndAllowsUncollectedItems()
        {
            var state = new WorldPickupState();
            string[] known =
            {
                "Station-Entrance/flashlight-pickup-01",
                "Main-Corridor/food-pickup-01"
            };

            bool restored = state.TryRestoreSnapshot(
                new[] { "Station-Entrance/flashlight-pickup-01" }, known);

            Assert.True(restored);
            Assert.True(state.IsCollected("Station-Entrance/flashlight-pickup-01"));
            Assert.False(state.IsCollected("Main-Corridor/food-pickup-01"));
        }

        [Fact]
        public void TryRestoreSnapshot_RejectsUnknownOrDuplicateIdsWithoutChangingState()
        {
            var state = new WorldPickupState();
            string[] known = { "Station-Entrance/flashlight-pickup-01" };
            Assert.True(state.TryRestoreSnapshot(known, known));

            Assert.False(state.TryRestoreSnapshot(
                new[] { "Station-Entrance/flashlight-pickup-01", "Radio-Room/ghost-pickup" }, known));
            Assert.True(state.IsCollected("Station-Entrance/flashlight-pickup-01"));

            Assert.False(state.TryRestoreSnapshot(
                new[] { "Station-Entrance/flashlight-pickup-01", "Station-Entrance/flashlight-pickup-01" }, known));
            Assert.True(state.IsCollected("Station-Entrance/flashlight-pickup-01"));
        }

        [Theory]
        [InlineData("")]
        [InlineData("missing-separator")]
        [InlineData("/object")]
        [InlineData("room/")]
        [InlineData("room/object/extra")]
        [InlineData("room/unsafe object")]
        public void IsValidId_RejectsMalformedIdentity(string id)
        {
            Assert.False(WorldPickupState.IsValidId(id));
        }
    }
}