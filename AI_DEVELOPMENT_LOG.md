# The Last Signal — AI Development Log

## Repository state
- Repository: `nubikandrej1-star/TLS_by_GPT`
- Active development branch: `feature/playable-gameplay-loop`
- Base commit before this stage: `1a77344a652e0bf10ac197b4e4a29d41e8915cc4`
- The `master` branch contains the earlier MonoGame foundation. The playable station prototype is maintained on the feature branch and must not be silently merged into master.

## Existing implementation verified
- MonoGame DesktopGL project targeting .NET 9.
- Five connected station rooms represented by `StationRoom`.
- Player movement and room collision in `GameObjects/Player.cs`.
- Generator power restoration, terminal log interaction, radio signal progression, and door transitions in `GameTLS.cs`.
- HUD, keyboard interaction, and local save/load flow in `GameTLS.cs`.
- HUD font is registered in `Content/Content.mgcb`.

## Stage: doorway spawn correction
### Analysis
- Inspected `GameTLS.cs`, `GameObjects/Player.cs`, `GameObjects/StationRoom.cs`, `GameObjects/RoomObject.cs`, `TLS.csproj`, and `Content/Content.mgcb`.
- The player collision bounds are 22×64 pixels.
- Station rooms are 640×360 pixels; the bottom wall begins at y=348.
- Two door transitions placed the player at y=310 or y=315. A 64-pixel-tall player at those coordinates extends through the bottom boundary and overlaps the blocking wall, potentially trapping horizontal movement.

### Implemented
- Changed the Main Corridor -> Generator Room spawn from (335, 315) to (335, 270).
- Changed the Control Room -> Main Corridor spawn from (505, 310) to (505, 270).
- Both positions leave the player bounds within the 360-pixel room and clear of the bottom wall (player bottom = 334; wall top = 348).
- No gameplay systems or room connections were otherwise changed.

### Verification
- Source-level geometry check: both adjusted spawn rectangles are within room bounds and do not overlap the bottom wall.
- Automated .NET build, test suite, and interactive runtime verification were not available through the connected GitHub interface in this stage. Do not report these as passed.

## Known limitations / outstanding issues
- The project still uses placeholder geometric room art rather than the intended pixel-art environments.
- The flashlight, radio frequency tuning, dynamic lighting, weather, psychological director, and enemy systems from the design are not yet implemented in this playable branch.
- Save/load currently uses a simple line-based format and catches malformed-file errors; atomic writes and full pre-validation are potential follow-up improvements.
- No automated test project or CI workflow was found in the inspected branch tree.

## Stage: save system hardening

### Analysis
- Re-read the complete `TLS concept.txt` and `TLS rules.txt`.
- Inspected the current `GameTLS.cs`, `GameObjects/Player.cs`, `GameObjects/Collision.cs`, `GameObjects/StationRoom.cs`, and project configuration.
- Confirmed the legacy save schema is exactly eight lines beginning with `TLS_SAVE_1`.
- Confirmed player collision dimensions are 22×64 and player position is the top-left of the collision rectangle.
- Identified partial state mutation during load, missing finite-coordinate and boundary validation, and direct truncating writes to the active checkpoint.
- The local execution environment does not have the .NET SDK installed (`dotnet: command not found`), so a MonoGame build and runtime test cannot be performed here.

### Implemented
- Added `Project1/Save/SaveManager.cs` with immutable `SaveData`.
- Preserved the exact `TLS_SAVE_1` eight-line format and invariant-culture numeric representation.
- Save now validates room index, chapter progression invariants, finite coordinates, and player collision bounds before writing.
- Save writes a uniquely named temporary file in the destination directory, flushes it to disk, then replaces the active checkpoint. Failed writes clean up the temporary file and do not intentionally truncate the old checkpoint.
- Load parses all fields into a temporary snapshot, validates the complete snapshot, and only then returns it to `GameTLS`.
- `GameTLS.LoadGame` applies state only after successful validation and synchronizes room power and music volume.
- Centralized station dimensions and boundary thickness as constants in `StationRoom`.

### Verification
- Source-level checks confirm the legacy header, field order, and eight-field layout are preserved.
- Source-level checks confirm validation occurs before assigning loaded state.
- Source-level checks confirm NaN and infinity are rejected, chapter progression flags cannot skip prerequisites, and room/player bounds are validated.
- Source-level checks confirm temporary-file writing and cleanup are present.
- The .NET SDK is absent in the execution environment. Build, automated C# tests, and interactive MonoGame tests remain unperformed and are not reported as passing.

### Known limitations
- `File.Move(temp, destination, overwrite: true)` uses same-directory replacement; atomicity ultimately depends on the host filesystem and operating system.
- Added a dedicated xUnit test project and GitHub Actions .NET 9 build/test workflow in the follow-up CI stage.
- Existing game architecture still lacks the concept's flashlight, full radio frequency tuning, dynamic lighting, reality system, psychological director, and region progression.

## Next development stage
1. Inspect the latest GitHub Actions run for the `.NET CI` workflow and resolve any restore, build, or test failures before adding gameplay features.
2. If CI is green, extend the radio room with the concept's signature frequency-scanning mechanic. Inspect `GameTLS.cs`, `GameObjects/StationRoom.cs`, `GameObjects/RoomObject.cs`, and radio assets first.
3. Introduce a small RadioSystem with a tunable frequency value, a defined scan range/step, station broadcast definitions, and clear signal-strength feedback. Keep the chapter-one terminal clue as the source for the target frequency.
4. Make the existing E interaction confirm a tuned signal rather than immediately completing the radio puzzle on the first interaction. Preserve the chapter progression order: restore power, read terminal, acquire the correct signal, then complete chapter one.
5. Add unit tests for frequency stepping, clamping/wrapping, signal detection tolerance, and locked progression. Run the full .NET CI workflow and verify existing save tests remain green.
6. Commit verified changes on `feature/playable-gameplay-loop`; never force-push or rewrite history.

