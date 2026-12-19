# TLS Development Log

## Current status
- Repository: `nubikandrej1-star/TLS_by_GPT`
- Development branch: `feature/lighting-geometry-foundation`
- Stage: GPU lighting-composition integration; CI validation is in progress.
- The game project is a MonoGame application targeting .NET 9.0.

## Completed
- Added polygon blocker geometry and sampled visibility-profile generation in `Project1/Graphics/Lighting/LightingGeometry.cs`.
- Added xUnit coverage for polygon validity, occlusion boundaries, concave polygons, collinear rays, and numerical edge cases.
- GitHub Actions run 50483756196 (workflow run #14) passed on commit `47de32ca6e23d6cddd912719abecfe91ad58c354`.
- Inspected `GameTLS.Initialize()`, `GameTLS.LoadContent()`, `GameTLS.Draw()`, `Room.Draw()`, collision sprite rendering, and player rendering before integrating GPU work.
- Added `Project1/Graphics/LightingRenderer.cs` with world, light-mask, and darkness render targets.
- Visibility polygons are triangulated and rendered with MonoGame `BasicEffect` into the light-mask target.
- The light mask removes darkness alpha in illuminated regions. World composition completes before the caller's UI pass.
- Added a player world-space position accessor for the light origin.
- Added xUnit tests for darkness-mask alpha boundaries and invalid render-target dimensions.
- Updated CI to build the game project before running the lighting tests.

## Architecture decisions
- Render targets currently match the active backbuffer dimensions (640x360). The concept's 320x180 internal resolution remains unresolved and is intentionally not silently changed.
- Room sprites and the player are rendered together into the world target, preserving the existing SpriteBatch drawing order.
- Collision rectangles are not automatically converted to light blockers. Room geometry must explicitly provide light-blocking polygons.
- UI is kept outside lighting composition. The inspected project does not yet contain a dedicated UI draw implementation.
- `CollisionObject.BlocksLight` now explicitly opts world objects into light blocking; unmarked collision objects remain transparent to light.
- `Room.BuildLightBlockers()` converts only marked objects with positive-size hitboxes into polygon blockers, and `Room.GetLightBlockers()` supplies those polygons to the renderer.
- `GameTLS.Draw()` now passes the current room's explicit light blockers to `LightingRenderer.Render()`.

## Verification
- Workflow run 50484137832 (run #21) passed on commit `5890d02032625efeb8ae2362d3b73abec0a8f030`; both game build and lighting test steps completed successfully.
- Added light-blocker integration tests for explicit opt-in, non-blocking defaults, collision-type preservation, and empty hitboxes. The new tests require the next CI run for execution confirmation.
- Geometry CI run 50483756196 passed; its lighting-tests job completed successfully.
- Rendering integration commit `ddcbb263d8fe271e5c191b1d1b5e9614e28a811b` triggered workflow run 50484026919 (run #19). At the time of this update, the job was in progress; final result must be checked before claiming success.
- CI now builds `Project1/TLS.csproj` and runs `Tests/TLS.Tests/TLS.Tests.csproj`.
- Local build/test execution and GPU visual validation are unavailable in this environment. Do not claim visual validation unless MonoGame has actually been launched and inspected.
- New composition tests cover fully dark, fully lit, half-lit, and invalid-dimension cases.

## Known limitations
- Light blockers currently use each explicitly marked object's axis-aligned collision rectangle as coarse geometry; custom polygon silhouettes are not yet supported by room metadata.
- The light-mask polygon currently has a hard edge. Soft radial falloff is not implemented.
- Render targets use current backbuffer dimensions rather than the concept's 320x180 internal resolution.
- Actual MonoGame output has not been launched or inspected; the directional flashlight cone remains deferred.
- The pre-existing `Initialize()` content-loading lifecycle was observed but not refactored in this stage.

## Next development stage
1. Check the CI run triggered by explicit `BlocksLight` integration and fix any compile/test failures.
2. Launch the MonoGame application on a supported desktop environment and inspect world target, mask, darkness composition, sprite ordering, and alpha behavior.
3. Extend `BlocksLight` metadata with custom polygon geometry only if visual tests show rectangle blockers are insufficient.
4. Decide and implement the 320x180 internal render resolution and presentation scaling without breaking existing sprite coordinates.
5. Add soft radial attenuation after the hard-edged geometry mask is visually confirmed.
6. Only after visual validation, implement the directional flashlight cone and add angular-boundary tests.

## Next execution instructions
Read this file and compare it with the branch head. Inspect `LightingRenderer.cs`, `GameTLS.cs`, `Player.cs`, and the lighting composition tests. Run the full .NET 9 solution build and test suite. Do not claim visual validation unless the MonoGame application has actually been launched and inspected. Preserve existing collision behavior, do not infer light blockers from collision hitboxes, and keep UI rendering after world-light composition.

## Follow-up CI correction (2026-12-19)
- Run `50484583157` compiled the game successfully but failed while compiling `LightBlockerIntegrationTests` because `Vector2` was ambiguous between MonoGame and `System.Numerics`.
- Replaced the broad `System.Numerics` import in the integration test with the explicit `NumericsVector2` alias. This keeps the geometry API's `System.Numerics.Vector2` type unambiguous alongside MonoGame's `Vector2`.
- Commit `01bf5e2927e6e15f5a87ee8af921acc19e5829e2` contains the correction. CI run `50484707589` was queued at the time of this update; do not merge until it completes successfully.

## Stage: playable station loop integrated with geometry-based lighting

### Analysis
- Read `TLS rules.txt` and `TLS concept.txt` before integration.
- Compared the playable-gameplay branch against the lighting-enabled master branch. Both modify `GameTLS.cs`; the gameplay branch replaces the prototype `Room` model with `StationRoom` and `RoomObject`, so a direct merge would discard the lighting render path.
- Confirmed the gameplay branch adds five connected station rooms, generator/terminal/radio progression, a frequency-tuning system, radio audio, checkpoint save/load, and HUD.
- Confirmed the lighting branch provides separate world, mask, and darkness render targets and must keep UI rendering after composition.

### Implemented integration
- Added explicit `RoomObject.BlocksLight` metadata, defaulting to false independently of `BlocksMovement`.
- Marked station boundary walls, doors, generator, terminal, and radio as light blockers. Floors and unmarked decorations do not block light.
- Added `StationRoom.GetLightBlockers()` to convert only marked, positive-size world-object rectangles into validated polygon blockers.
- Integrated `LightingRenderer` into the playable `GameTLS.Draw()` path while preserving the station-room and player draw order.
- Added render-world scaling support to `LightingRenderer` so the 640x360 game coordinate system is composed at the existing 1.5x presentation scale into the 960x540 backbuffer. Light origin, radius, and blocker polygons use the same scale.
- Kept HUD, radio overlay, messages, and controls in a separate post-lighting SpriteBatch pass.
- Added station-room integration tests for explicit wall blockers and separation of light-blocking metadata from movement collision.

### Verification
- The playable-gameplay branch's previous .NET CI runs passed on its earlier head. This combined integration is a new merge candidate and requires fresh CI.
- The lighting branch's CI passed on commit `8d535e5`; no claim of visual GPU validation is made.
- Interactive runtime inspection is still unavailable through the connected GitHub interface.

### Outstanding issues
- Verify the merged gameplay + lighting build and all tests on the new branch head.
- Review actual GPU alpha composition and blocker silhouettes on a supported desktop runtime.
- Add custom polygon silhouettes only when visual inspection demonstrates that axis-aligned blocker rectangles are insufficient.
- The atmospheric pass still needs conflict-aware integration after the gameplay + lighting merge.

### Next execution instructions
1. Check the newest CI runs for `feature/playable-gameplay-loop`; require the game build and both test suites to pass.
2. Fix any compilation or test failures before merging.
3. Inspect the gameplay/lighting integration in `GameTLS.cs`, `LightingRenderer.cs`, `RoomObject.cs`, and `StationRoom.cs`.
4. Preserve the existing 1.5x world presentation, collision bounds, radio progression, checkpoint format, and post-composition HUD.
5. Once CI passes, merge PR #2 into `master`; close the superseded station-only PR #1 after confirming its branch is an ancestor of PR #2.
6. Then resolve the atmospheric branch's overlapping `GameTLS.cs`, `Player.cs`, `Room.cs`, and content changes against the new master.

## Stage: atmospheric presentation and pause-menu integration

### Analysis
- Reviewed the `visual/atmospheric-pass` branch after the lighting and playable gameplay branches were merged.
- The branch's `LightingEngine` duplicates the existing `LightingRenderer` and uses the older `Room` architecture. It was not copied because it would create two competing lighting systems and bypass the explicit `RoomObject.BlocksLight` integration.
- The branch's `PauseMenu` and atmospheric overlays were compatible in concept but referenced obsolete flashlight controls and static prototype status text.

### Implemented
- Ported a keyboard- and mouse-navigable pause menu into `Project1/UI/PauseMenu.cs`, adapted to current Chapter One progression and controls.
- Added H to open/close the pause menu; Escape closes it while open and retains the existing quit behavior otherwise.
- Pausing suppresses movement, interaction, save/load hotkeys, and radio tuning input.
- Added live location, power, terminal, signal, and objective information to the menu.
- Added a restrained blue-grey atmosphere pass with low-opacity scanlines, edge shading, a subtle top pulse, and sparse drifting dust.
- Kept the atmosphere pass between world lighting and the HUD. The menu is drawn in its own full-screen UI pass.
- Reused the existing HUD font and pixel texture, avoiding a second font asset and content-pipeline dependency.

### Verification
- The source changes are committed on `integration/atmospheric-pass`.
- Fresh .NET and lighting CI runs are required before merge.
- The atmospheric treatment has not been visually inspected in a running MonoGame window; its on-screen appearance remains unverified.

### Architecture decisions
- `LightingRenderer` remains the sole world-light composition system.
- `StationRoom.GetLightBlockers()` remains the sole station-world blocker source.
- The old branch's `LightingEngine`, legacy `Room.AddLightBlocker(Rectangle)`, and old `Player.CenterPosition` path are superseded and are not reintroduced.
- HUD and pause UI stay outside the lighting render targets.

### Next execution instructions
1. Run the .NET 9 solution build and gameplay/save tests on `integration/atmospheric-pass`.
2. Run the lighting/geometry test workflow and confirm all 40 tests pass.
3. Fix any build/test failures before merging.
4. Review `GameTLS.Update()`, `GameTLS.Draw()`, and `PauseMenu.cs` for pause-state input handling and UI ordering.
5. Merge the atmospheric integration PR into `master` only after both CI workflows pass.
6. Do not claim visual GPU verification until the desktop MonoGame application is launched and inspected.
