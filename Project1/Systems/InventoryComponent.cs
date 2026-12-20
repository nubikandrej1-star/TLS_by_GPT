using System;
using System.Collections.Generic;
using System.Linq;

namespace TLS.Systems
{
    public enum EquipmentSlot
    {
        Flashlight,
        Radio
    }

    public sealed record ItemDefinition(
        string Id,
        string DisplayName,
        string Description,
        EquipmentSlot? EquipmentSlot = null);

    public static class ItemCatalog
    {
        private static readonly IReadOnlyDictionary<string, ItemDefinition> Items =
            new Dictionary<string, ItemDefinition>(StringComparer.OrdinalIgnoreCase)
            {
                ["flashlight"] = new("flashlight", "Flashlight", "A handheld light.", EquipmentSlot.Flashlight),
                ["radio"] = new("radio", "Shortwave radio", "A receiver for distant signals.", EquipmentSlot.Radio),
                ["medkit"] = new("medkit", "Medical kit", "Basic medical supplies."),
                ["battery"] = new("battery", "Battery", "A replacement power cell."),
                ["food"] = new("food", "Food ration", "A sealed ration pack."),
                ["fuse"] = new("fuse", "Fuse", "A station electrical fuse."),
                ["key"] = new("key", "Key", "A worn station key."),
                ["tape"] = new("tape", "Cassette tape", "A blank recording cassette.")
            };

        public static bool TryGet(string? id, out ItemDefinition definition)
        {
            if (id != null && Items.TryGetValue(id, out ItemDefinition? found))
            {
                definition = found;
                return true;
            }

            definition = null!;
            return false;
        }

        public static IReadOnlyCollection<ItemDefinition> All => Items.Values.ToArray();
    }

    /// <summary>Eight-slot carried inventory plus two explicit equipment slots.</summary>
    public sealed class InventoryComponent
    {
        public const int Capacity = 8;
        private readonly string?[] _items = new string?[Capacity];
        private readonly Dictionary<EquipmentSlot, string?> _equipment = new()
        {
            [EquipmentSlot.Flashlight] = null,
            [EquipmentSlot.Radio] = null
        };

        public IReadOnlyList<string?> Items => Array.AsReadOnly(_items);
        public string? GetItem(int index) => index >= 0 && index < Capacity ? _items[index] : null;
        public string? GetEquipped(EquipmentSlot slot) => _equipment.TryGetValue(slot, out string? id) ? id : null;
        public int Count => _items.Count(item => item != null);

        public bool TryAdd(string? itemId)
        {
            if (!ItemCatalog.TryGet(itemId, out ItemDefinition definition))
                return false;

            int empty = Array.FindIndex(_items, item => item == null);
            if (empty < 0) return false;
            _items[empty] = definition.Id;
            return true;
        }

        public bool TryRemoveAt(int index, out string? itemId)
        {
            itemId = null;
            if (index < 0 || index >= Capacity || _items[index] == null) return false;
            itemId = _items[index];
            _items[index] = null;
            return true;
        }

        /// <summary>Moves a compatible item into its equipment slot, swapping the previous item into the selected inventory slot.</summary>
        public bool TryEquip(int inventoryIndex, EquipmentSlot slot)
        {
            if (inventoryIndex < 0 || inventoryIndex >= Capacity ||
                !ItemCatalog.TryGet(_items[inventoryIndex], out ItemDefinition definition) ||
                definition.EquipmentSlot != slot || !_equipment.ContainsKey(slot))
                return false;

            string? previous = _equipment[slot];
            _equipment[slot] = definition.Id;
            _items[inventoryIndex] = previous;
            return true;
        }

        public bool TryRestoreSnapshot(
            IReadOnlyList<string?> items,
            string? flashlight,
            string? radio)
        {
            if (items == null || items.Count != Capacity ||
                !IsValidEquipment(flashlight, EquipmentSlot.Flashlight) ||
                !IsValidEquipment(radio, EquipmentSlot.Radio))
                return false;

            var candidate = new string?[Capacity];
            for (int i = 0; i < Capacity; i++)
            {
                string? itemId = items[i];
                if (itemId == null)
                {
                    candidate[i] = null;
                    continue;
                }

                if (!ItemCatalog.TryGet(itemId, out ItemDefinition definition))
                    return false;

                candidate[i] = definition.Id;
            }

            Array.Copy(candidate, _items, Capacity);
            _equipment[EquipmentSlot.Flashlight] = flashlight;
            _equipment[EquipmentSlot.Radio] = radio;
            return true;
        }

        private static bool IsValidEquipment(string? itemId, EquipmentSlot slot) =>
            itemId == null ||
            (ItemCatalog.TryGet(itemId, out ItemDefinition definition) && definition.EquipmentSlot == slot);

        public bool TryUnequip(EquipmentSlot slot)
        {
            if (!_equipment.TryGetValue(slot, out string? itemId) || itemId == null) return false;
            int empty = Array.FindIndex(_items, item => item == null);
            if (empty < 0) return false;
            _items[empty] = itemId;
            _equipment[slot] = null;
            return true;
        }
    }
}
