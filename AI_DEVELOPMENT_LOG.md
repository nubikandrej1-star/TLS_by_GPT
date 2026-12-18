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

## Stage: CI Linux font dependency correction

### Analysis
- Re-checked the active branch head at `d94cbc85ed3378ab1fb51ba2a1ea5fa78411f683` and re-read this development log before changing files.
- Inspected the CI workflow, `Hud.spritefont`, `Content.mgcb`, `TLS.csproj`, `SaveManager.cs`, the xUnit tests, `GameTLS.cs`, `StationRoom.cs`, and `RoomObject.cs`.
- GitHub Actions run `50367586778` completed with failure. Package restore succeeded, but the solution build failed in MonoGame's `FontDescriptionProcessor`: the Ubuntu runner could not resolve the `Arial` font family used by `Content/Fonts/Hud.spritefont`.
- The build failure caused the automated test step to be skipped. No test result was produced, so the save-system tests are not yet verified by CI.
- This is a runner dependency issue; changing the game's intended HUD font asset is unnecessary if a metrically compatible Arial substitute is installed for the Linux build.

### Implemented
- Added a CI setup step that installs Ubuntu's `fonts-liberation` package before content compilation.
- The package provides Liberation Sans, an Arial-metric-compatible font family and fontconfig aliases used to resolve Arial on Linux.
- Added `fc-match Arial` to the workflow log so the resolved font family is visible when diagnosing future runner issues.
- Kept `Hud.spritefont` unchanged so the game asset and developer-facing font choice are not altered just to accommodate the CI host.

### Verification
- Source-level inspection confirms the new dependency step runs before restore/build and leaves the game content configuration unchanged.
- The previous CI failure is confirmed from the job log: restore succeeded; build failed solely on missing Arial; tests were skipped.
- The corrected workflow has not run yet. Do not claim the build or tests pass until a new GitHub Actions run completes successfully.
- Interactive MonoGame runtime verification remains unavailable in this environment.

### Outstanding issues
- Verify the new CI run and inspect its build/test logs.
- If the font alias still does not resolve, use a bundled font asset or a different explicit font strategy rather than suppressing content compilation.
- Once CI is green, implement the signature radio frequency-tuning mechanic as the next gameplay milestone.
- The concept's flashlight, dynamic lighting, weather, psychological director, enemy systems, and region progression remain unimplemented.

### Precise next-development instructions
1. Inspect the newest GitHub Actions run for this commit. Confirm the font resolution step, solution build, and xUnit test results.
2. If CI fails, inspect the exact job log and fix only the demonstrated failure before adding gameplay.
3. If CI is green, inspect the radio-room interactions and relevant design requirements, then implement a testable `RadioSystem` with bounded frequency tuning, station definitions, signal-strength feedback, and target-frequency confirmation.
4. Preserve the chapter progression order: restore power -> read terminal clue -> acquire the correct signal -> complete chapter one.
5. Add unit tests for frequency stepping, bounds behavior, signal tolerance, and progression gating; run the full CI workflow.
6. Update this log, commit on `feature/playable-gameplay-loop`, and advance the branch with a non-force update guarded by the expected old SHA. Never rewrite history.
