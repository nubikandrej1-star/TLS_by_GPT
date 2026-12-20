using System;
using System.Collections.Generic;

namespace TLS.Systems
{
    public enum InventoryItemKind
    {
        None,
        Flashlight,
        Food,
        MedicalKit,
        Battery,
        Fuse,
        Key,
        Tape,
        Headwear,
        Jacket,
        Gloves,
        Boots,
        Accessory
    }

    public enum EquipmentSlot
    {
        Head,
        Body,
        Hands,
        Feet,
        Accessory
    }

    public readonly record struct ItemStack(InventoryItemKind Kind, int Quantity)
    {
        public bool IsEmpty => Kind == InventoryItemKind.None || Quantity <= 0;

        public bool IsValid => Kind == InventoryItemKind.None
            ? Quantity == 0
            : Quantity > 0 && Enum.IsDefined(Kind);

        public static ItemStack Empty => new(InventoryItemKind.None, 0);
    }

    /// <summary>
    /// Five carried-item slots, one dedicated flashlight slot, and independent
    /// equipment slots. Equipment can be carried before it is equipped and does
    /// not consume an equipment slot until transferred with TryEquipFromCarried.
    /// </summary>
    public sealed class PlayerInventory
    {
        public const int CarriedSlotCount = 5;
        private readonly ItemStack[] _carried = new ItemStack[CarriedSlotCount];
        private readonly Dictionary<EquipmentSlot, InventoryItemKind> _equipment = new()
        {
            [EquipmentSlot.Head] = InventoryItemKind.None,
            [EquipmentSlot.Body] = InventoryItemKind.None,
            [EquipmentSlot.Hands] = InventoryItemKind.None,
            [EquipmentSlot.Feet] = InventoryItemKind.None,
            [EquipmentSlot.Accessory] = InventoryItemKind.None
        };

        public ItemStack Flashlight { get; private set; } =
            new ItemStack(InventoryItemKind.Flashlight, 1);

        public IReadOnlyList<ItemStack> CarriedItems => Array.AsReadOnly(_carried);
        public IReadOnlyDictionary<EquipmentSlot, InventoryItemKind> Equipment => _equipment;

        public bool TrySetCarried(int slot, ItemStack item)
        {
            if ((uint)slot >= CarriedSlotCount || !item.IsValid ||
                item.Kind == InventoryItemKind.Flashlight)
                return false;

            _carried[slot] = item;
            return true;
        }

        public bool TrySetFlashlight(ItemStack item)
        {
            if (!item.IsValid || (!item.IsEmpty && item.Kind != InventoryItemKind.Flashlight) ||
                (!item.IsEmpty && item.Quantity != 1))
                return false;

            Flashlight = item;
            return true;
        }

        /// <summary>
        /// Moves a single equipment item from a carried slot into its compatible
        /// equipment slot. If that slot is occupied, the previous item is swapped
        /// into the carried slot so the operation never destroys an item.
        /// </summary>
        public bool TryEquipFromCarried(int carriedSlot, EquipmentSlot equipmentSlot)
        {
            if ((uint)carriedSlot >= CarriedSlotCount || !_equipment.ContainsKey(equipmentSlot))
                return false;

            ItemStack carried = _carried[carriedSlot];
            if (carried.IsEmpty || carried.Quantity != 1 || !IsCompatible(equipmentSlot, carried.Kind))
                return false;

            InventoryItemKind previous = _equipment[equipmentSlot];
            _equipment[equipmentSlot] = carried.Kind;
            _carried[carriedSlot] = previous == InventoryItemKind.None
                ? ItemStack.Empty
                : new ItemStack(previous, 1);
            return true;
        }

        /// <summary>Moves equipped gear into the first free carried slot.</summary>
        public bool TryUnequipToCarried(EquipmentSlot equipmentSlot)
        {
            if (!_equipment.TryGetValue(equipmentSlot, out InventoryItemKind equipped) ||
                equipped == InventoryItemKind.None)
                return false;

            for (int i = 0; i < _carried.Length; i++)
            {
                if (!_carried[i].IsEmpty)
                    continue;

                _carried[i] = new ItemStack(equipped, 1);
                _equipment[equipmentSlot] = InventoryItemKind.None;
                return true;
            }

            return false;
        }

        private static bool IsCompatible(EquipmentSlot slot, InventoryItemKind item) => slot switch
        {
            EquipmentSlot.Head => item == InventoryItemKind.Headwear,
            EquipmentSlot.Body => item == InventoryItemKind.Jacket,
            EquipmentSlot.Hands => item == InventoryItemKind.Gloves,
            EquipmentSlot.Feet => item == InventoryItemKind.Boots,
            EquipmentSlot.Accessory => item == InventoryItemKind.Accessory,
            _ => false
        };

        public bool TryEquip(EquipmentSlot slot, InventoryItemKind item)
        {
            if (!_equipment.ContainsKey(slot))
                return false;

            bool compatible = item == InventoryItemKind.None || IsCompatible(slot, item);

            if (item != InventoryItemKind.None && !compatible)
                return false;

            _equipment[slot] = item;
            return true;
        }

        public bool TryAdd(InventoryItemKind kind, int quantity = 1)
        {
            if (kind == InventoryItemKind.None || kind == InventoryItemKind.Flashlight ||
                !Enum.IsDefined(kind) || quantity <= 0)
                return false;

            for (int i = 0; i < _carried.Length; i++)
            {
                if (_carried[i].Kind == kind && _carried[i].Quantity <= int.MaxValue - quantity)
                {
                    _carried[i] = new ItemStack(kind, _carried[i].Quantity + quantity);
                    return true;
                }
            }

            for (int i = 0; i < _carried.Length; i++)
            {
                if (_carried[i].IsEmpty)
                {
                    _carried[i] = new ItemStack(kind, quantity);
                    return true;
                }
            }

            return false;
        }

        public bool TryRemove(int slot, int quantity = 1)
        {
            if ((uint)slot >= CarriedSlotCount || quantity <= 0)
                return false;

            ItemStack stack = _carried[slot];
            if (stack.IsEmpty || stack.Quantity < quantity)
                return false;

            _carried[slot] = stack.Quantity == quantity
                ? ItemStack.Empty
                : new ItemStack(stack.Kind, stack.Quantity - quantity);
            return true;
        }
    }


    /// <summary>Applies usable inventory items and consumes them only after a successful effect.</summary>
    public static class InventoryItemUseSystem
    {
        public static bool TryUse(PlayerInventory inventory, PlayerSurvivalState survival, int slot)
        {
            if (inventory == null || survival == null || (uint)slot >= PlayerInventory.CarriedSlotCount)
                return false;

            ItemStack item = inventory.CarriedItems[slot];
            if (item.IsEmpty || item.Quantity <= 0 || survival.IsDead)
                return false;

            if (item.Kind == InventoryItemKind.Food)
            {
                if (survival.Hunger >= PlayerSurvivalState.MaximumHunger)
                    return false;
                survival.RestoreHunger(25f);
            }
            else if (item.Kind == InventoryItemKind.MedicalKit)
            {
                if (survival.Health >= PlayerSurvivalState.MaximumHealth)
                    return false;
                survival.Heal(35f);
            }
            else
            {
                return false;
            }

            return inventory.TryRemove(slot);
        }
    }

    /// <summary>Bounded survival values and deterministic elapsed-time simulation.</summary>
    public sealed class PlayerSurvivalState
    {
        public const float MaximumHealth = 100f;
        public const float MaximumHunger = 100f;
        public const float HungerLossPerMinute = 1.5f;
        public const float StarvationDamagePerSecond = 2f;

        public float Health { get; private set; }
        public float Hunger { get; private set; }
        public bool IsDead => Health <= 0f;

        public PlayerSurvivalState(float health = MaximumHealth, float hunger = MaximumHunger)
        {
            if (!float.IsFinite(health) || health < 0f || health > MaximumHealth)
                throw new ArgumentOutOfRangeException(nameof(health));
            if (!float.IsFinite(hunger) || hunger < 0f || hunger > MaximumHunger)
                throw new ArgumentOutOfRangeException(nameof(hunger));

            Health = health;
            Hunger = hunger;
        }

        public void Update(float elapsedSeconds)
        {
            if (!float.IsFinite(elapsedSeconds) || elapsedSeconds < 0f)
                throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
            if (IsDead || elapsedSeconds == 0f)
                return;

            float hungerDrainPerSecond = HungerLossPerMinute / 60f;
            float secondsUntilStarvation = Hunger <= 0f ? 0f : Hunger / hungerDrainPerSecond;
            Hunger = Math.Max(0f, Hunger - hungerDrainPerSecond * elapsedSeconds);

            // Only the portion of this update after hunger reaches zero causes damage.
            float starvationSeconds = Math.Max(0f, elapsedSeconds - secondsUntilStarvation);
            if (starvationSeconds > 0f)
                Health = Math.Max(0f, Health - StarvationDamagePerSecond * starvationSeconds);
        }

        public void RestoreHunger(float amount)
        {
            if (!float.IsFinite(amount) || amount < 0f)
                throw new ArgumentOutOfRangeException(nameof(amount));
            Hunger = Math.Min(MaximumHunger, Hunger + amount);
        }

        public void Heal(float amount)
        {
            if (!float.IsFinite(amount) || amount < 0f)
                throw new ArgumentOutOfRangeException(nameof(amount));
            if (!IsDead)
                Health = Math.Min(MaximumHealth, Health + amount);
        }

        public void ApplyDamage(float amount)
        {
            if (!float.IsFinite(amount) || amount < 0f)
                throw new ArgumentOutOfRangeException(nameof(amount));
            Health = Math.Max(0f, Health - amount);
        }
    }
}