using System;
using TLS.Systems;
using Xunit;

namespace TheLastSignal.Tests
{
    public sealed class PlayerSurvivalAndInventoryTests
    {
        [Fact]
        public void Inventory_HasFiveCarriedSlotsAndDedicatedFlashlight()
        {
            PlayerInventory inventory = new PlayerInventory();

            Assert.Equal(5, inventory.CarriedItems.Count);
            Assert.Equal(InventoryItemKind.Flashlight, inventory.Flashlight.Kind);
            Assert.Equal(1, inventory.Flashlight.Quantity);
        }

        [Fact]
        public void Inventory_AddsItemsAndStacksMatchingKinds()
        {
            PlayerInventory inventory = new PlayerInventory();

            Assert.True(inventory.TryAdd(InventoryItemKind.Food, 2));
            Assert.True(inventory.TryAdd(InventoryItemKind.Food, 3));

            Assert.Equal(InventoryItemKind.Food, inventory.CarriedItems[0].Kind);
            Assert.Equal(5, inventory.CarriedItems[0].Quantity);
        }

        [Fact]
        public void Inventory_RejectsDedicatedFlashlightButAllowsCarriedEquipment()
        {
            PlayerInventory inventory = new PlayerInventory();

            Assert.False(inventory.TryAdd(InventoryItemKind.Flashlight));
            Assert.False(inventory.TrySetCarried(0,
                new ItemStack(InventoryItemKind.Flashlight, 1)));

            // Equipment is carried until the player explicitly equips it.
            Assert.True(inventory.TryAdd(InventoryItemKind.Jacket));
            Assert.True(inventory.TrySetCarried(1,
                new ItemStack(InventoryItemKind.Boots, 1)));

            Assert.True(inventory.TryEquipFromCarried(0, EquipmentSlot.Body));
            Assert.True(inventory.TryEquipFromCarried(1, EquipmentSlot.Feet));
            Assert.Equal(InventoryItemKind.Jacket, inventory.Equipment[EquipmentSlot.Body]);
            Assert.Equal(InventoryItemKind.Boots, inventory.Equipment[EquipmentSlot.Feet]);
        }

        [Fact]
        public void Inventory_RejectsItemsWhenAllFiveSlotsAreOccupied()
        {
            PlayerInventory inventory = new PlayerInventory();
            InventoryItemKind[] items =
            {
                InventoryItemKind.Food, InventoryItemKind.MedicalKit,
                InventoryItemKind.Battery, InventoryItemKind.Fuse,
                InventoryItemKind.Key
            };

            foreach (InventoryItemKind item in items)
                Assert.True(inventory.TryAdd(item));

            Assert.False(inventory.TryAdd(InventoryItemKind.Tape));
        }

        [Theory]
        [InlineData(EquipmentSlot.Head, InventoryItemKind.Headwear)]
        [InlineData(EquipmentSlot.Body, InventoryItemKind.Jacket)]
        [InlineData(EquipmentSlot.Hands, InventoryItemKind.Gloves)]
        [InlineData(EquipmentSlot.Feet, InventoryItemKind.Boots)]
        [InlineData(EquipmentSlot.Accessory, InventoryItemKind.Accessory)]
        public void Inventory_EquipsMatchingEquipmentTypes(EquipmentSlot slot, InventoryItemKind item)
        {
            PlayerInventory inventory = new PlayerInventory();

            Assert.True(inventory.TryEquip(slot, item));
            Assert.Equal(item, inventory.Equipment[slot]);
            Assert.True(inventory.TryEquip(slot, InventoryItemKind.None));
            Assert.Equal(InventoryItemKind.None, inventory.Equipment[slot]);
        }

        [Fact]
        public void Inventory_RejectsEquipmentInWrongSlot()
        {
            PlayerInventory inventory = new PlayerInventory();

            Assert.False(inventory.TryEquip(EquipmentSlot.Head, InventoryItemKind.Boots));
            Assert.False(inventory.TryEquip(EquipmentSlot.Body, InventoryItemKind.Gloves));
        }

        [Fact]
        public void Inventory_EquipFromCarriedTransfersItemWithoutLosingPreviousGear()
        {
            PlayerInventory inventory = new PlayerInventory();
            Assert.True(inventory.TryEquip(EquipmentSlot.Body, InventoryItemKind.Jacket));
            Assert.True(inventory.TryAdd(InventoryItemKind.Jacket));

            Assert.True(inventory.TryEquipFromCarried(0, EquipmentSlot.Body));

            Assert.Equal(InventoryItemKind.Jacket, inventory.Equipment[EquipmentSlot.Body]);
            Assert.Equal(InventoryItemKind.Jacket, inventory.CarriedItems[0].Kind);
            Assert.Equal(1, inventory.CarriedItems[0].Quantity);
        }

        [Fact]
        public void Inventory_EquipFromCarriedRejectsIncompatibleOrStackedItemsAtomically()
        {
            PlayerInventory inventory = new PlayerInventory();
            Assert.True(inventory.TryAdd(InventoryItemKind.Boots, 2));

            Assert.False(inventory.TryEquipFromCarried(0, EquipmentSlot.Head));
            Assert.False(inventory.TryEquipFromCarried(0, EquipmentSlot.Feet));
            Assert.Equal(InventoryItemKind.Boots, inventory.CarriedItems[0].Kind);
            Assert.Equal(2, inventory.CarriedItems[0].Quantity);
            Assert.Equal(InventoryItemKind.None, inventory.Equipment[EquipmentSlot.Feet]);
        }

        [Fact]
        public void Inventory_UnequipRequiresFreeCarriedSlotAndPreservesGearWhenFull()
        {
            PlayerInventory inventory = new PlayerInventory();
            Assert.True(inventory.TryEquip(EquipmentSlot.Feet, InventoryItemKind.Boots));
            InventoryItemKind[] carried =
            {
                InventoryItemKind.Food, InventoryItemKind.MedicalKit,
                InventoryItemKind.Battery, InventoryItemKind.Fuse, InventoryItemKind.Key
            };
            for (int i = 0; i < carried.Length; i++)
                Assert.True(inventory.TryAdd(carried[i]));

            Assert.False(inventory.TryUnequipToCarried(EquipmentSlot.Feet));
            Assert.Equal(InventoryItemKind.Boots, inventory.Equipment[EquipmentSlot.Feet]);

            Assert.True(inventory.TryRemove(2));
            Assert.True(inventory.TryUnequipToCarried(EquipmentSlot.Feet));
            Assert.Equal(InventoryItemKind.None, inventory.Equipment[EquipmentSlot.Feet]);
            Assert.Equal(InventoryItemKind.Boots, inventory.CarriedItems[2].Kind);
        }

        [Fact]
        public void Inventory_RemoveDecrementsStackAndClearsAtZero()
        {
            PlayerInventory inventory = new PlayerInventory();
            Assert.True(inventory.TryAdd(InventoryItemKind.Battery, 3));

            Assert.True(inventory.TryRemove(0, 2));
            Assert.Equal(1, inventory.CarriedItems[0].Quantity);
            Assert.True(inventory.TryRemove(0));
            Assert.True(inventory.CarriedItems[0].IsEmpty);
            Assert.False(inventory.TryRemove(0));
        }

        [Fact]
        public void SurvivalState_DrainsHungerAtConfiguredRate()
        {
            PlayerSurvivalState state = new PlayerSurvivalState();

            state.Update(60f);

            Assert.Equal(98.5f, state.Hunger, 3);
            Assert.Equal(100f, state.Health);
        }

        [Fact]
        public void SurvivalState_StarvationDamagesHealthAfterHungerReachesZero()
        {
            PlayerSurvivalState state = new PlayerSurvivalState(50f, 0f);

            state.Update(3f);

            Assert.Equal(44f, state.Health, 3);
            Assert.Equal(0f, state.Hunger);
        }

        [Fact]
        public void SurvivalState_OnlyDamagesForTimeAfterHungerDepletes()
        {
            PlayerSurvivalState state = new PlayerSurvivalState(100f, 0.75f);

            state.Update(40f);

            // Hunger drains at 0.025 per second, so it lasts 30 seconds.
            // Only the final 10 seconds cause starvation damage.
            Assert.Equal(0f, state.Hunger);
            Assert.Equal(80f, state.Health, 3);
        }

        [Fact]
        public void SurvivalState_DoesNotDamageAtExactHungerDepletionBoundary()
        {
            PlayerSurvivalState state = new PlayerSurvivalState(100f, 0.75f);

            state.Update(30f);

            Assert.Equal(0f, state.Hunger, 3);
            Assert.Equal(100f, state.Health);
        }

        [Fact]
        public void SurvivalState_HealingAndFoodRestorationAreClamped()
        {
            PlayerSurvivalState state = new PlayerSurvivalState(90f, 80f);

            state.Heal(50f);
            state.RestoreHunger(50f);

            Assert.Equal(100f, state.Health);
            Assert.Equal(100f, state.Hunger);
        }

        [Fact]
        public void SurvivalState_DeadPlayerDoesNotHealOrTakeStarvationTicks()
        {
            PlayerSurvivalState state = new PlayerSurvivalState(2f, 0f);
            state.ApplyDamage(2f);
            state.Heal(20f);
            state.Update(10f);

            Assert.True(state.IsDead);
            Assert.Equal(0f, state.Health);
        }

        [Theory]
        [InlineData(-1f)]
        [InlineData(float.NaN)]
        [InlineData(float.PositiveInfinity)]
        public void SurvivalState_RejectsInvalidElapsedTime(float seconds)
        {
            PlayerSurvivalState state = new PlayerSurvivalState();
            Assert.Throws<ArgumentOutOfRangeException>(() => state.Update(seconds));
        }

        [Fact]
        public void InventoryUse_FoodRestoresHungerAndConsumesOneItem()
        {
            PlayerInventory inventory = new PlayerInventory();
            PlayerSurvivalState survival = new PlayerSurvivalState(100f, 60f);
            Assert.True(inventory.TryAdd(InventoryItemKind.Food, 2));

            Assert.True(InventoryItemUseSystem.TryUse(inventory, survival, 0));

            Assert.Equal(85f, survival.Hunger);
            Assert.Equal(1, inventory.CarriedItems[0].Quantity);
        }

        [Fact]
        public void InventoryUse_MedicalKitHealsAndConsumesOneItem()
        {
            PlayerInventory inventory = new PlayerInventory();
            PlayerSurvivalState survival = new PlayerSurvivalState(40f, 100f);
            Assert.True(inventory.TryAdd(InventoryItemKind.MedicalKit, 1));

            Assert.True(InventoryItemUseSystem.TryUse(inventory, survival, 0));

            Assert.Equal(75f, survival.Health);
            Assert.True(inventory.CarriedItems[0].IsEmpty);
        }

        [Fact]
        public void InventoryUse_DoesNotConsumeItemWhenEffectCannotApply()
        {
            PlayerInventory inventory = new PlayerInventory();
            PlayerSurvivalState survival = new PlayerSurvivalState(100f, 100f);
            Assert.True(inventory.TryAdd(InventoryItemKind.Food));
            Assert.True(inventory.TryAdd(InventoryItemKind.MedicalKit));

            Assert.False(InventoryItemUseSystem.TryUse(inventory, survival, 0));
            Assert.False(InventoryItemUseSystem.TryUse(inventory, survival, 1));

            Assert.Equal(1, inventory.CarriedItems[0].Quantity);
            Assert.Equal(1, inventory.CarriedItems[1].Quantity);
        }

        [Fact]
        public void InventoryUse_RejectsEmptySlotsUnsupportedItemsAndDeadPlayer()
        {
            PlayerInventory inventory = new PlayerInventory();
            PlayerSurvivalState survival = new PlayerSurvivalState(0f, 0f);
            Assert.True(inventory.TryAdd(InventoryItemKind.Battery));

            Assert.False(InventoryItemUseSystem.TryUse(inventory, survival, 0));
            Assert.False(InventoryItemUseSystem.TryUse(inventory, survival, 1));
            Assert.False(InventoryItemUseSystem.TryUse(inventory, survival, -1));
            Assert.False(InventoryItemUseSystem.TryUse(inventory, survival, 5));
            Assert.Equal(1, inventory.CarriedItems[0].Quantity);
        }
    }
}