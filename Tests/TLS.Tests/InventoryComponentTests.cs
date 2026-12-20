using TLS.Systems;
using Xunit;

namespace TheLastSignal.Tests;

public sealed class InventoryComponentTests
{
    [Fact]
    public void Inventory_HoldsExactlyEightItems_AndRejectsOverflow()
    {
        var inventory = new InventoryComponent();
        string[] items = { "food", "medkit", "battery", "fuse", "key", "tape", "food", "battery" };

        foreach (string item in items)
            Assert.True(inventory.TryAdd(item));

        Assert.Equal(8, inventory.Count);
        Assert.False(inventory.TryAdd("food"));
        Assert.Equal(8, inventory.Count);
    }

    [Fact]
    public void Inventory_RejectsUnknownItemIdentifiers()
    {
        var inventory = new InventoryComponent();

        Assert.False(inventory.TryAdd("legendary_crystal"));
        Assert.False(inventory.TryAdd(null));
        Assert.Equal(0, inventory.Count);
    }

    [Fact]
    public void Equip_RejectsItemsForIncompatibleSlots()
    {
        var inventory = new InventoryComponent();
        Assert.True(inventory.TryAdd("medkit"));
        Assert.False(inventory.TryEquip(0, EquipmentSlot.Flashlight));
        Assert.False(inventory.TryEquip(0, EquipmentSlot.Radio));
        Assert.Equal("medkit", inventory.GetItem(0));
    }

    [Fact]
    public void Equip_MovesCompatibleItemAndSwapsPreviousEquipmentBackIntoInventory()
    {
        var inventory = new InventoryComponent();
        Assert.True(inventory.TryAdd("flashlight"));
        Assert.True(inventory.TryAdd("radio"));
        Assert.True(inventory.TryAdd("flashlight"));
        Assert.True(inventory.TryEquip(0, EquipmentSlot.Flashlight));
        Assert.True(inventory.TryEquip(1, EquipmentSlot.Radio));
        Assert.True(inventory.TryEquip(2, EquipmentSlot.Flashlight));

        Assert.Equal("radio", inventory.GetEquipped(EquipmentSlot.Radio));
        Assert.Equal("flashlight", inventory.GetEquipped(EquipmentSlot.Flashlight));
        Assert.Equal("flashlight", inventory.GetItem(2));
    }

    [Fact]
    public void Unequip_RequiresAnEmptyInventorySlot()
    {
        var inventory = new InventoryComponent();
        Assert.True(inventory.TryAdd("flashlight"));
        Assert.True(inventory.TryEquip(0, EquipmentSlot.Flashlight));
        for (int i = 0; i < InventoryComponent.Capacity; i++)
            Assert.True(inventory.TryAdd("food"));

        Assert.False(inventory.TryUnequip(EquipmentSlot.Flashlight));
        Assert.Equal("flashlight", inventory.GetEquipped(EquipmentSlot.Flashlight));
    }


    [Fact]
    public void RestoreSnapshot_RestoresInventoryAndEquipmentAtomically()
    {
        var inventory = new InventoryComponent();
        Assert.True(inventory.TryAdd("food"));

        Assert.True(inventory.TryRestoreSnapshot(
            new string?[] { "battery", null, "medkit", null, null, null, null, null },
            "flashlight",
            "radio"));

        Assert.Equal("battery", inventory.GetItem(0));
        Assert.Equal("medkit", inventory.GetItem(2));
        Assert.Equal("flashlight", inventory.GetEquipped(EquipmentSlot.Flashlight));
        Assert.Equal("radio", inventory.GetEquipped(EquipmentSlot.Radio));
    }

    [Fact]
    public void RestoreSnapshot_RejectsInvalidDataWithoutChangingCurrentInventory()
    {
        var inventory = new InventoryComponent();
        Assert.True(inventory.TryAdd("food"));

        Assert.False(inventory.TryRestoreSnapshot(
            new string?[] { "unknown_item", null, null, null, null, null, null, null },
            "medkit",
            "radio"));

        Assert.Equal("food", inventory.GetItem(0));
        Assert.Null(inventory.GetEquipped(EquipmentSlot.Flashlight));
        Assert.Null(inventory.GetEquipped(EquipmentSlot.Radio));
    }

    [Fact]
    public void RemoveAt_RejectsInvalidAndEmptySlots()
    {
        var inventory = new InventoryComponent();
        Assert.False(inventory.TryRemoveAt(-1, out _));
        Assert.False(inventory.TryRemoveAt(InventoryComponent.Capacity, out _));
        Assert.False(inventory.TryRemoveAt(0, out _));
        Assert.True(inventory.TryAdd("battery"));
        Assert.True(inventory.TryRemoveAt(0, out string? removed));
        Assert.Equal("battery", removed);
        Assert.Equal(0, inventory.Count);
    }
}
