using System;
using System.Collections.Generic;
using System.Linq;

namespace TLS.Systems
{
    /// <summary>Tracks collected world pickups by stable room/object identity.</summary>
    public sealed class WorldPickupState
    {
        private readonly HashSet<string> _collected = new(StringComparer.Ordinal);

        public IReadOnlyCollection<string> CollectedIds => _collected;

        public bool IsCollected(string worldItemId) =>
            !string.IsNullOrWhiteSpace(worldItemId) && _collected.Contains(worldItemId);

        public bool TryCollect(string worldItemId, InventoryComponent inventory)
        {
            if (inventory == null || !IsValidId(worldItemId) || _collected.Contains(worldItemId))
                return false;

            int separator = worldItemId.IndexOf('/');
            string itemId = worldItemId.Substring(separator + 1);
            if (!inventory.TryAdd(itemId))
                return false;

            _collected.Add(worldItemId);
            return true;
        }

        public bool TryMarkCollected(string worldItemId)
        {
            if (!IsValidId(worldItemId))
                return false;

            return _collected.Add(worldItemId);
        }

        /// <summary>
        /// Validates the entire snapshot against the current map before replacing live state.
        /// No partial state changes occur when a snapshot contains an unknown or duplicate ID.
        /// </summary>
        public bool TryRestoreSnapshot(
            IEnumerable<string> snapshot,
            IEnumerable<string> knownWorldItemIds)
        {
            if (snapshot == null || knownWorldItemIds == null)
                return false;

            var known = new HashSet<string>(knownWorldItemIds, StringComparer.Ordinal);
            var candidate = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in snapshot)
            {
                if (!IsValidId(id) || !known.Contains(id) || !candidate.Add(id))
                    return false;
            }

            _collected.Clear();
            _collected.UnionWith(candidate);
            return true;
        }

        public static bool IsValidId(string? id)
        {
            if (string.IsNullOrWhiteSpace(id) || id.Length > 128)
                return false;

            int separator = id.IndexOf('/');
            if (separator <= 0 || separator != id.LastIndexOf('/') ||
                separator == id.Length - 1)
                return false;

            return IsSafeSegment(id.AsSpan(0, separator)) &&
                   IsSafeSegment(id.AsSpan(separator + 1));
        }

        private static bool IsSafeSegment(ReadOnlySpan<char> segment)
        {
            foreach (char character in segment)
            {
                if (!(character >= 'a' && character <= 'z') &&
                    !(character >= 'A' && character <= 'Z') &&
                    !(character >= '0' && character <= '9') &&
                    character != '_' && character != '-')
                    return false;
            }

            return segment.Length > 0;
        }
    }
}