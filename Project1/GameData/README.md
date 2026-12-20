# Game data layout

The game world is configured entirely through JSON files.

- `Maps/`: map definitions. The `rooms` array is the authoritative room order.
- `Rooms/`: room metadata. Each room names the JSON file containing its objects.
- `Objects/`: the room's object instances, including position, size, color, collision, lighting, power, and interaction settings.

## Adding a room

1. Create an object JSON file in `Objects/` containing an array of objects. Each object needs a valid `type`, `x`, `y`, `width`, and `height`. Optional fields default to their C# model defaults.
2. Create a room JSON file in `Rooms/` with a unique `name` and the matching `objectsFile` name.
3. Append the room JSON filename to the appropriate map's `rooms` array in `Maps/`.
4. Update door `targetRoom` indices and target coordinates in object JSON files when changing room order or connections.

Room indices are significant: existing door links and checkpoint saves refer to rooms by their position in the map's `rooms` array. Append new rooms where possible to preserve existing indices.

The loader rejects malformed files, unknown object types, out-of-bounds objects, unsafe file references, duplicate room references/names, and doors pointing outside the map. It logs a warning and refuses to load an incomplete map rather than shifting room indices and silently breaking door destinations or saved checkpoints.

No C# changes are required to add rooms or place existing object types. New object behaviors still belong in C#.
