# TLS Development Log

## Current status
- Repository: `nubikandrej1-star/TLS_by_GPT`
- Development branch: `TLS/gpt`
- Stage: display-resolution/render-target synchronization and branch CI coverage.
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

## Integration checkpoint: all compatible branches merged into master (2026-12-19)

### Merge record
- Lighting geometry and blocker integration PR #3 merged as `83e5da93724fb83f2da29f5fac1aac42f0948ae6`.
- Playable station gameplay + lighting integration PR #2 merged as `6a649eebeb53e87faa118c2da89486ff0c2b15da`.
- Atmospheric presentation and pause-menu integration PR #4 merged as `06bdf1f73f2d667ac2f1fb7222be283080050f3e`.
- Station-only PR #1 was closed as superseded because its changes are already included in PR #2.
- The repository has no `matter` branch. `master` was used as the integration target.

### Verified integration
- Gameplay/save CI run 50485200969 passed: Release solution build succeeded, 36 tests passed, 0 failed, 0 skipped.
- Lighting/geometry CI run 50485200895 passed: game build succeeded, 40 tests passed, 0 failed, 0 skipped, 0 warnings, 0 errors.
- Atmospheric integration CI run 50485459311 passed: Release solution build succeeded, 36 tests passed, 0 failed, 0 skipped, 0 warnings, 0 errors.
- Atmospheric integration lighting CI run 50485459340 passed: game build succeeded, 40 tests passed, 0 failed, 0 skipped, 0 warnings, 0 errors.
- Master push CI run 50485584476 was queued immediately after PR #4 merged; inspect its final status before reporting the current master head as fully green.

### Atmospheric branch disposition
- Ported the compatible atmosphere overlay and progression-aware pause menu from `visual/atmospheric-pass`.
- The branch's older `LightingEngine` and legacy rectangle-only `Room.AddLightBlocker` system were not copied because the geometry-based `LightingRenderer` and `StationRoom.GetLightBlockers()` supersede them.
- Pause UI is rendered after the lighting and atmosphere passes. H toggles pause; Escape closes the menu when paused and retains quit behavior when unpaused.
- The atmospheric overlay uses low-opacity scanlines, edge shading, a subtle pulse, and sparse dust particles. It has not been visually inspected in a running desktop game.

### Current architecture
- `CollisionObject.BlocksLight` and `RoomObject.BlocksLight` are explicit opt-in metadata, independent of movement collision.
- Station walls, doors, generator, terminal, and radio are marked as light blockers. Floors and unmarked decorations remain non-blocking.
- `StationRoom.GetLightBlockers()` creates validated rectangle polygons from marked objects.
- `LightingRenderer` is the sole world-light composition path. It scales world geometry, light origin, radius, and blockers consistently with the existing 1.5x presentation.
- World rendering is composed first, atmosphere second, and HUD/pause UI last.
- The existing five-room chapter loop, radio tuning/audio, progression, and checkpoint format remain in place.

### Remaining limitations
- GPU output has not been visually inspected in a desktop MonoGame session. Alpha composition, blocker silhouettes, scanline strength, and pause-menu readability still need runtime review.
- Light blockers use axis-aligned rectangles; custom silhouettes are deferred until visual evidence justifies them.
- Lighting remains a hard-edged circular profile rather than the final directional flashlight cone with soft radial attenuation.
- The 320x180 internal resolution described in the concept remains a future decision; the current 640x360 logical world at 1.5x presentation is preserved.
- The old visual branch remains in the repository as historical source; its superseded lighting implementation is intentionally not merged.

### Next execution instructions
1. Inspect master CI run 50485584476 and confirm the merged master head builds and its gameplay/save tests pass.
2. Review `GameTLS.Update()`, `GameTLS.Draw()`, `LightingRenderer.cs`, `StationRoom.cs`, `RoomObject.cs`, and `PauseMenu.cs`.
3. If a supported desktop runtime is available, launch the game and visually inspect world/mask/darkness alpha composition, all room blockers, 1.5x scaling, atmosphere overlays, pause-menu input, and UI ordering.
4. Fix only verified runtime defects; preserve collision behavior, progression order, save compatibility, and radio tuning.
5. After visual validation, plan the next lighting milestone: directional flashlight cone and soft radial attenuation, with geometry and GPU tests.
6. Do not claim visual validation from CI alone.

## Stage: directional flashlight cone, radial attenuation, and integrated CI coverage (2026-12-19)

### Context and analysis
- Re-read `TLS rules.txt` and `TLS concept.txt`. The concept explicitly calls for a cone flashlight with adjustable angle and distance, dynamic shadows from light-blocking world objects, and a render sequence that keeps UI after lighting.
- Checked master CI run 50485612699 before changes: Release build passed, 36 gameplay/save tests passed, 0 failed, 0 skipped, 0 warnings, 0 errors.
- Compared the prior development log with the actual master source. The live renderer still built a full circular visibility polygon and assigned uniform alpha to all mask vertices. Player movement had no retained facing vector, and radio tuning was processed before pause-menu input, preventing the pause menu from opening while tuning.
- Inspected `LightingRenderer.cs`, `LightingGeometry.cs`, `GameTLS.cs`, `Player.cs`, `StationRoom.cs`, `RoomObject.cs`, `PauseMenu.cs`, `RadioAudioSystem.cs`, the two test projects, and both GitHub Actions workflows.
- Confirmed the container does not have the .NET SDK installed, so the MonoGame executable cannot be launched locally. CI is available, but it cannot replace interactive GPU inspection.

### Implemented
- Added `LightProfileMaskBuilder.BuildCone()` while retaining the existing circular `Build()` API for compatibility.
- Cone geometry accepts a direction in radians and a configurable half-angle, includes exact cone boundary rays, samples both sides of blocker vertices inside the cone, and still clips visibility against all polygon blockers.
- Added persistent `Player.FacingDirection`. It updates from normalized movement and remains stable while idle, so the flashlight keeps pointing in the last movement direction.
- Connected the player direction to `LightingRenderer.Render()` from `GameTLS.Draw()`. Current station flashlight settings use a 190-world-unit radius and a 60-degree half-angle, with the existing 1.5x world scale.
- Added `LightingRenderer.GetRadialFalloffAlpha()` using a clamped smoothstep falloff from 62% of the light radius to its outer edge.
- Replaced the single linear center-to-edge mask fan with six concentric radial rings. This samples the smoothstep curve instead of incorrectly linearly interpolating the entire radius.
- Kept the darkness target and alpha reveal blend architecture. The light mask still attenuates only darkness alpha, and world, atmosphere, HUD, and pause UI remain separate render passes.
- Added `Pause()` and `Resume()` to `RadioAudioSystem`. Opening the pause menu pauses the radio effect and background music; closing resumes them.
- Moved pause-menu handling ahead of radio-tuning input so H can pause during tuning and Escape/H closes the menu without cancelling the active tuning session. Mouse visibility now follows pause-menu state.
- Added explicit light-blocker count tests for all five station rooms. The expected counts are 5 (Entrance), 7 (Corridor), 6 (Generator), 7 (Control), and 6 (Radio).
- Added geometry tests for cone angular boundaries, no illumination behind the player, blocker clipping, and radial falloff values. Added composition tests for invalid radial-falloff inputs.
- Updated `.github/workflows/dotnet.yml` to restore and run both gameplay/save tests and the lighting geometry/integration test project.
- Updated `.github/workflows/lighting-tests.yml` to run on pushes to master as well as its original feature branch and pull requests.

### CI corrections during implementation
- Initial compile runs found an ambiguous MonoGame `Color` constructor call; corrected by explicitly converting the alpha argument to `int`.
- The first concentric-ring optimization left a few old local variable references; corrected all of them to the shared static ring-fraction array.
- These issues were caught and fixed before the final verified head.

### Verification
- Final .NET CI run 50486287940 passed on commit `872e367055bba790781c3ed588299514c12dbcdd`: game solution build succeeded with 0 warnings and 0 errors; gameplay/save suite 36/36 passed; lighting geometry/integration suite 56/56 passed.
- Final dedicated lighting CI run 50486287991 passed on the same commit: game project build succeeded with 0 warnings and 0 errors; lighting suite 56/56 passed.
- Geometry tests verified cone bounds, behind-player exclusion, blocker clipping, and radial attenuation values.
- Integration tests verified blocker coverage for all five station rooms and independence of light-blocking metadata from movement collision.
- The build and automated tests do not exercise actual GPU blending, visible cone orientation, menu readability, audio pausing, or the full gameplay loop in a running window. These remain unverified at runtime.

### Architecture decisions
- `LightingRenderer` remains the sole lighting composition system. The old `LightingEngine` is not used or reintroduced.
- `LightProfileMaskBuilder.Build()` remains available for circular light sources. The player flashlight uses `BuildCone()`.
- Player-facing state is stored in the player, not inferred from sprite effects at render time.
- Radial attenuation is encoded into vertex alpha in the light-mask target; the existing darkness-alpha reveal blend remains unchanged.
- Blockers continue to come only from explicit `BlocksLight` metadata. Movement collision remains independent.
- The UI and atmosphere remain outside the world-light render targets.

### Remaining limitations
- No local MonoGame desktop launch was possible because the current container has no `dotnet` executable/runtime. The desktop visual inspection remains outstanding.
- The flashlight cone half-angle is currently a fixed 60 degrees; the concept's adjustable angle control and battery-dependent brightness/distance/flicker are not implemented.
- The radial falloff is sampled with six concentric rings. GPU visual quality and any visible ring banding still need inspection on a supported desktop GPU.
- The light blocker silhouettes remain axis-aligned rectangles. No custom object polygons have been introduced.
- The existing room layouts and chapter progression remain a small vertical-slice prototype rather than the full multi-region game concept.

### Next execution instructions
1. Check the latest master CI run after this log update; require both test projects to pass.
2. On a machine with the .NET 9 SDK and a supported MonoGame DesktopGL environment, run `dotnet build Project1.sln -c Release` and `dotnet test Project1.Tests/TLS.Tests.csproj -c Release` plus `dotnet test Tests/TLS.Tests/TLS.Tests.csproj -c Release`.
3. Launch the game and inspect flashlight direction while moving in all eight directions and while standing still.
4. Inspect cone boundaries and shadow clipping in all five rooms, including door transitions and equipment blockers.
5. Inspect darkness alpha and radial falloff for visible banding, harsh transitions, or leaks at blocker edges. Compare the actual render against the alpha formula `A_remaining = A_darkness * (1 - A_mask)`.
6. Open the pause menu during normal movement and while radio tuning; verify that player movement, tuning, radio audio, and background music pause and resume correctly. Verify mouse navigation and HUD layering.
7. Test F5/F9 save/load and movement collision after the lighting changes. Confirm no collision bounds, progression flags, or checkpoint format changed.
8. If runtime inspection identifies a defect, fix it and repeat both CI workflows before claiming completion.
9. Only after visual validation, consider exposing flashlight angle/radius controls and implementing battery-dependent brightness, distance, and flicker from the concept.
10. Do not replace `LightingRenderer` with the legacy `LightingEngine`, and do not claim visual GPU verification from CI alone.

## Stage: runtime verification readiness assessment (2026-12-19)

### Repository and CI state
- Inspected repository `nubikandrej1-star/TLS_by_GPT`; default branch is `master`.
- Current master head at assessment time: `32f7cfc2de832862727133582e5e19ec4abc4eec` (`Document directional flashlight and radial lighting milestone`).
- Confirmed the latest .NET CI run `50486432533` completed successfully on that head. Its job explicitly set up .NET 9, restored both test projects, built `Project1.sln`, and ran the gameplay/save and lighting geometry/integration test suites.
- The dedicated lighting workflow `50486287991` also completed successfully on `872e367055bba790781c3ed588299514c12dbcdd`.
- CI success is build/test evidence only. Neither workflow launches the MonoGame window or captures actual GPU output.

### Source review
- Re-inspected `Project1/Graphics/LightingRenderer.cs`, `Project1/Graphics/Lighting/LightingGeometry.cs`, `Project1/GameTLS.cs`, `Project1/GameObjects/Player.cs`, `Project1/GameObjects/StationRoom.cs`, `Project1/Systems/RadioAudioSystem.cs`, `Tests/TLS.Tests/Lighting/LightingGeometryTests.cs`, `Tests/TLS.Tests/Lighting/LightBlockerIntegrationTests.cs`, and the .NET workflow.
- `LightingRenderer` remains the sole world-light composition path. Its reveal blend uses source mask alpha with inverse-source-alpha destination blending on the alpha channel, corresponding to `A_remaining = A_darkness * (1 - A_mask)`. This source-level configuration is consistent with the expected equation, but the actual GPU result has not been measured.
- Player facing is derived from normalized WASD movement and passed to the cone renderer using `atan2(Y, X)`. The geometry tests verify generic angular boundaries, behind-player exclusion, and blocker clipping; they do not exercise all eight player-input directions through the running game.
- Station integration tests verify expected blocker counts for all five rooms. They do not visually verify the rendered shadow silhouettes in each room.
- Radial attenuation is a smoothstep profile sampled into six concentric rings. The mathematical profile is tested, but visible banding can only be judged from rendered output.
- Pause handling is ordered before radio-tuning input. Both radio `SoundEffectInstance` and `MediaPlayer` have pause/resume calls in the menu transitions. Automated CI does not verify audible pause/resume behavior.

### Runtime execution limitation
- Attempted to inspect the available execution environment. It has no `dotnet` executable and no Mono runtime; the working directory is not a checkout of the TLS repository.
- The connected GitHub interface can inspect source and CI metadata but cannot launch an interactive MonoGame DesktopGL window or inspect its framebuffer/audio output.
- Therefore no runtime claim is made for eight-direction orientation, five-room GPU light blocking, visible radial banding, GPU alpha composition, pause-during-tuning audio, collision, room transitions, F5/F9 interaction, or save/load behavior.
- No confirmed runtime defect was available to fix. No gameplay or rendering source was changed in this assessment.

### Next execution instructions
1. Run the repository on a machine with the .NET 9 SDK, MonoGame DesktopGL runtime dependencies, an active display/OpenGL context, and audio output. Start from master head `32f7cfc2de832862727133582e5e19ec4abc4eec` or a newer verified head; inspect Git status before changes.
2. Capture the flashlight cone while moving independently in the eight WASD directions (W, S, A, D, WA, WD, SA, SD). Confirm the cone tracks the last movement direction while idle and is not mirrored or rotated incorrectly.
3. In each of the five station rooms, place the player on both sides of every marked blocker and verify that the blocker clips the cone as expected. Confirm unmarked decorations do not block light.
4. Inspect the radial gradient at native and scaled presentation sizes. Record visible banding, abrupt ring boundaries, clipping artifacts, and edge behavior.
5. Capture or read back the actual light-mask and darkness render-target alpha values on the GPU. Compare representative center, partial-mask, and unlit pixels against `A_remaining = A_darkness * (1 - A_mask)`; do not substitute CPU helper tests for this.
6. While tuning the radio, open the pause menu with H. Confirm radio audio and background music both stop, remain stopped while paused, and resume correctly after closing the menu. Confirm the tuning session and selected frequency are preserved.
7. Exercise collision against walls, decorations, doors, and interactables; traverse every connected room transition; save with F5; change room/progression; load with F9; and verify room, position, power, terminal, signal, and completion state.
8. Fix only defects reproduced during these checks. Keep `LightingRenderer` as the only lighting composition system; do not restore or introduce the legacy `LightingEngine`.
9. Re-run the .NET 9 Release solution build and both test projects after any fix. Update this log with actual runtime evidence, screenshots/captures where available, test results, Git commit, and unresolved limitations.
10. Do not add adjustable flashlight controls or battery mechanics until the runtime checklist above is completed and defects are resolved.

### Acceptance criteria
- Eight movement directions produce the correct cone orientation, including stable idle facing.
- All intended blockers occlude light correctly in all five rooms, while non-blocking objects remain transparent.
- Radial falloff has no unacceptable visible banding at the game's presentation scale.
- GPU alpha readback matches the expected remaining-darkness equation within the chosen 8-bit render-target tolerance.
- Pause/resume works for both music and radio during active tuning without losing tuning state.
- Collision and all room transitions work; F5/F9 preserve and restore the complete supported save state.
- Release build and both automated test suites pass after all fixes.
- `LightingRenderer` remains the sole lighting composition system.

## Stage: automated player-facing direction coverage (2026-12-19)

### Objective
Add deterministic automated coverage for the player's eight movement directions and idle-facing persistence, without claiming this replaces interactive DesktopGL verification.

### Source changes
- Refactored `Player.Update()` to use `Player.GetMovementDirection(KeyboardState)` for WASD input normalization.
- Added `Player.ResolveFacingDirection(Vector2, Vector2)`; non-zero movement updates facing to its normalized direction, while zero movement preserves the previous facing.
- Kept horizontal sprite flip behavior tied to horizontal movement. Vertical movement does not overwrite the prior horizontal sprite flip state.
- Added `Tests/TLS.Tests/Gameplay/PlayerFacingTests.cs` covering all four cardinal directions, all four diagonal directions, normalization, no-input output, idle facing persistence, and movement-driven facing updates.
- No lighting composition code was modified. `LightingRenderer` remains the only lighting composition system.

### Verification state
- GitHub Actions .NET CI run `50486938909` and dedicated lighting run `50486938908` were triggered by the gameplay/test commits on head `69e75d318270240792f4014a791206f37d0b2315`; both were queued at the time this entry was written.
- Local build/test execution remains unavailable: this execution environment has neither `dotnet` nor `mono`.
- Interactive GPU, audio, collision, room-transition, and F5/F9 runtime checks remain outstanding.
- Do not mark the eight-direction runtime acceptance criterion complete based on these pure logic tests.

### Commits
- `77e341eea88aaf46b71f910174decb2577bfb2a4`: extract player facing direction logic.
- `69e75d318270240792f4014a791206f37d0b2315`: add eight-direction player facing tests.

### Next task
- Confirm both CI runs on `69e75d318270240792f4014a791206f37d0b2315` complete successfully. If either fails, inspect the job log and fix the actual failure.
- On a machine with .NET 9 and a working MonoGame DesktopGL/OpenGL/audio environment, launch the game and perform the original runtime checklist: eight flashlight directions; blockers in all five rooms; visible radial falloff; GPU alpha readback against `A_remaining = A_darkness * (1 - A_mask)`; pause/resume both music and radio while tuning; collision; room transitions; F5/F9.
- Do not implement adjustable flashlight controls or battery mechanics until runtime verification and confirmed defect fixes are complete.
- Preserve `LightingRenderer` as the sole lighting composition system; never substitute the legacy `LightingEngine`.


## Stage: minimal gameplay HUD with persistent options access (2026-12-19)

### Analysis
- Inspected the current `master` branch, recent commits, `Project1/GameTLS.cs`, and `Project1/UI/PauseMenu.cs`.
- Confirmed the gameplay HUD was drawn as a separate post-lighting pass and contained the game title, room name, objective, progression status, transient message panel, and a full control legend.
- Confirmed H already opens the pause/options interface, and the radio receiver has a dedicated tuning overlay required to complete its frequency puzzle.

### Implemented
- Removed the title/room header, objective and status readouts, transient message panel, and bottom control legend from normal gameplay.
- Kept a compact `H OPTIONS` shortcut visible in the upper-right corner.
- Preserved the radio tuning interface while the receiver puzzle is active.
- Preserved the pause/options menu and its objective data; the objective is now computed only for the menu instead of being drawn permanently during gameplay.
- Kept world lighting and atmospheric rendering unchanged.

### Verification
- Changes were committed directly to `master`.
- The .NET CI and lighting-test workflows were triggered for the HUD change; their results must be checked before claiming automated verification.
- Runtime visual inspection is not available through the connected GitHub interface. The in-game layout and mouse/keyboard behavior have not been visually verified in a running MonoGame window.

### Outstanding issues
- Confirm both CI workflows pass on the latest commit.
- Verify the options shortcut placement and radio overlay visually in the desktop game.
- Consider fading the `H OPTIONS` indicator after a short period only if a clear way to rediscover the menu remains.

### Next execution instructions
1. Check CI runs for the latest `master` commit and resolve any build/test failures.
2. Inspect the latest `GameTLS.Draw()` to ensure only the options shortcut remains during ordinary gameplay and the radio overlay appears only while tuning.
3. Confirm H still opens the pause/options menu and Escape/H close behavior remains intact.
4. Run the full .NET build and tests; do not claim visual validation without launching the game.
5. Continue with the next highest-priority gameplay or presentation task only after this UI change is verified.


## Stage: branch consolidation audit (2026-12-19)

### Objective
Consolidate development around `master` without reintroducing superseded implementations or rewriting Git history.

### Branch audit
- `feature/lighting-geometry-foundation`, `feature/playable-gameplay-loop`, `feature/station-rooms`, and `integration/atmospheric-pass` are already ancestors of `master`; no unique commits remain to merge from those refs.
- `visual/atmospheric-pass` contains 29 commits not in the current master ancestry, but its implementation is based on the older `Room` / `LightingEngine` architecture and conflicts with the current `StationRoom` / `LightingRenderer` gameplay and geometry systems.
- Compared the visual branch's changed files with current master. The atmospheric scanline, vignette, dust, and pulse treatment already exists in the current `GameTLS.DrawAtmosphere()`. The H options menu also exists in the current UI, with current gameplay/progression integration.
- The visual branch's `LightingEngine` is a legacy alternative and must not be restored. Current master explicitly keeps `LightingRenderer` as the sole lighting composition path.
- The old visual branch also contains a standalone build workflow and stale development log describing a prototype that no longer matches master.

### Consolidation decision
- Keep `master` as the single canonical development branch.
- Do not merge the stale visual branch wholesale; doing so would risk replacing current gameplay, room, save, radio, and geometry-lighting implementations with an older prototype.
- Close PR #5 as superseded after confirming that its useful atmospheric and menu work is already present in master.
- No source-code feature changes were required for this consolidation audit. No force-push or history rewrite was performed.
- Branch deletion was not available through the connected GitHub actions in this session. The non-canonical remote refs remain and should be deleted separately only after confirming no collaborator depends on them.

### Verification
- Current master commit audited: `bb1d4928b8bad01c5c9c8d852d78e41faa6edf1d`.
- GitHub Actions .NET CI run `50487947456` completed successfully.
- GitHub Actions lighting geometry/rendering tests run `50487947477` completed successfully.
- Runtime MonoGame rendering/audio validation remains unavailable through this environment.

### Next execution instructions
1. Keep all future development commits on `master` unless a short-lived feature branch is explicitly needed.
2. Before creating any branch, check whether the task can be implemented directly on master and keep the branch lifetime short.
3. Preserve `LightingRenderer` and the current `StationRoom` architecture; do not restore legacy `LightingEngine` or `Room` implementations from `visual/atmospheric-pass`.
4. On a machine with .NET 9 and a working MonoGame DesktopGL environment, complete the runtime checklist already recorded above, especially directional lighting, blocker silhouettes, pause/resume audio, room transitions, and save/load.
5. Confirm the PR is closed and retain the current master CI results as the latest automated verification baseline.


## Stage: restore clear gameplay guidance and fix UI interaction issues (2026-12-19)

### Analysis
- Inspected `GameTLS.cs`, `PauseMenu.cs`, `Player.cs`, `StationRoom.cs`, and `RoomObject.cs`.
- The latest master intentionally hid all gameplay guidance except the H/options shortcut. This made the next objective and nearby interactions undiscoverable without opening the menu.
- `StationRoom.GetInteractable()` filtered out powered doors while power was offline, preventing the player from receiving an explanation for the locked door.
- Message lifetime was decremented before the pause-menu early return, so messages could expire while gameplay was paused.
- Existing message rendering had no normal-gameplay presentation after the HUD was hidden.

### Implemented
- Restored a compact objective panel at the upper-left and current room label at the upper-right.
- Added contextual E prompts for nearby generators, terminals, radios, and doors.
- Locked doors are now discoverable by the interaction prompt; attempting one still follows the existing power-lock logic and displays its explanation.
- Restored transient narrative/status messages in a dark panel with word wrapping and a three-line cap.
- Positioned the message panel above the interaction prompt to prevent overlap.
- Moved message countdown after the pause-menu early return so pausing no longer consumes message display time.
- Kept the radio tuning overlay and H/options shortcut intact; HUD remains rendered after lighting composition.

### Verification
- Changes are on branch `feature/clear-gameplay-ui`.
- Commits: `05920f6cb0e9839f55ca40f3b01ecad06d5acb79` (HUD), `b2b7b232c974751ee071b1918031d96df87a0844` (locked-door prompt), `b9c45046068ef628d9229196170771b91c35c162` (panel spacing).
- Existing master CI baseline at `d5ca3b37460be12ee0e64121a9500b824bf91d04`: .NET CI run `50488179913` and lighting tests run `50488179953` both passed.
- A CI run for this feature branch was not returned by the available Actions query. Therefore the new commits have not yet been confirmed by CI.
- Runtime visual validation and local `dotnet test` execution were unavailable in this connected GitHub environment.

### Outstanding issues
- Run .NET CI and lighting tests against the feature branch head before merging.
- Visually inspect the HUD at the target 960x540 presentation size, especially long message wrapping and prompt/message separation.
- Verify that all room-door prompts are reachable and do not mask other interactables.

### Next execution instructions
1. Fetch the current feature branch head and inspect the diff against master.
2. Trigger or otherwise obtain .NET 9 build and test results for the branch.
3. Launch the MonoGame application and verify objective, contextual interaction, message timing during pause, radio overlay, and locked-door messaging.
4. Fix any layout or behavior regressions before merging.
5. Merge the verified feature branch into master without force-pushing.


## Stage: dedicated gameplay viewport, radio guidance, lighting cone fix and presentation polish (2026-12-19)

### Pre-development analysis
- Read `TLS rules.txt`, `TLS concept.txt`, and the technical requirements document supplied with the project.
- Inspected the current feature branch, game loop, `LightingRenderer`, `LightingGeometry`, `StationRoom`, `RadioSystem`, `RadioAudioSystem`, pause menu, content pipeline, and existing lighting/radio tests.
- Identified a lighting composition defect: flashlight visibility is an open angular arc, but `DrawVisibilityPolygon` connected the last ray back to the first. This generated an unintended triangle behind the player and illuminated areas outside the flashlight cone.
- Identified a radio audio selection defect: audio selection was keyed only by the nearest named broadcast. Frequencies with no named broadcast all mapped to null, so audio from a previous station could continue after the dial moved away.
- The existing radio overlay covered the center of the room and did not show the target frequency, a clear lock threshold, or enough explicit controls.
- The prior HUD used the same screen area as room geometry. The generator-room exit at the bottom edge was obscured by the bottom HUD panel.

### Implemented
- Added an explicit world offset to `LightingRenderer.Render`, applying the same scale/offset transform to the world, light origin, and blocker polygons.
- Separated flashlight cones from full-circle visibility meshes. Cone meshes now use an open arc and do not connect the last ray to the first; full-circle lights retain a closed boundary.
- Added `GetVisibilitySegmentCount` and unit coverage for open cone vs closed circular mesh topology.
- Reworked `GameTLS.Draw` around a centered, aspect-preserving gameplay viewport. Objective/room/power information is in a dedicated top bar; messages and contextual interaction prompts are in a dedicated bottom bar. Neither HUD bar is drawn over the game world.
- Moved the radio UI to the bottom interface band. It now explicitly shows the target carrier from the terminal log, current dial frequency, target accuracy, lock-ready state, tuning controls (A/D or arrow keys), Enter to lock, and Escape to exit.
- Added `RadioSystem.TargetAccuracyPercent`, with 100% accuracy at any frequency accepted by the existing lock tolerance. Added a unit test for the boundary case at 97.2 MHz.
- Changed radio audio selection to use the actual dial frequency, even when no named broadcast is nearby, preventing stale broadcast audio while scanning.
- Added generated short sound cues for tuning, generator startup, door transitions, and successful signal lock. Existing radio profile loops and background theme remain in place.
- Added procedural pixel-art detailing to doors, generator, terminal, radio receiver, walls, and room trim using the existing 1x1 texture; no new external assets or runtime dependencies are required.
- Disabled window resizing because the current renderer allocates fixed-size render targets at initialization. This prevents a resized backbuffer from silently desynchronizing the lighting targets and world viewport.

### Files changed in this stage
- `Project1/GameTLS.cs`
- `Project1/Graphics/LightingRenderer.cs`
- `Project1/Systems/RadioSystem.cs`
- `Project1/Systems/RadioAudioSystem.cs`
- `Project1/GameObjects/StationRoom.cs`
- `Project1.Tests/RadioSystemTests.cs`
- `Tests/TLS.Tests/Lighting/LightingCompositionTests.cs`

### Verification
- Confirmed by source inspection that the world, light origin, and blockers all use the same viewport transform.
- Confirmed that cone segment count is one less than its boundary-point count, while closed circular visibility retains one segment per point.
- Added unit tests for the cone topology and radio lock-accuracy boundary.
- Confirmed that radio controls and instructions are authored in the bottom interface band, outside the world viewport.
- Automated CI has not yet run for this branch. The existing workflows only run push checks on `master` and selected legacy feature branches; a pull request targeting `master` is required to trigger CI.
- Runtime MonoGame rendering/audio validation has not been performed in this environment. In particular, final visual alignment, perceived audio balance, and lighting behavior on a live GPU still require runtime verification.

### Outstanding issues
- Run both .NET CI and lighting tests against this branch via a pull request to master; fix all build/test failures before merge.
- Launch the game and inspect the viewport at 960x540, including the generator-room bottom exit, top/bottom HUD separation, and all room transitions.
- Verify the flashlight cone no longer reveals the region behind the player and that blockers cast stable silhouettes when the player moves near corners and walls.
- Tune procedural cue volume and the radio/static mix by ear on the target platform.
- Confirm the generated prop details read clearly at the game's native pixel scale and do not obscure interaction silhouettes.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Fetch the latest head of `feature/radio-hud-lighting-polish` and its pull-request CI results.
2. Do not merge until .NET build, gameplay/save tests, and lighting tests pass.
3. Perform runtime checks at 960x540: walk through every room, interact with generator/terminal/radio/doors, verify the generator exit is never covered, and verify radio A/D + arrow tuning, Enter lock, Escape exit, and pause/resume audio.
4. Specifically test flashlight cone geometry with the player facing all four cardinal directions and near each room wall; check for any remaining back-facing wedge or light leaks.
5. Preserve the dedicated top/bottom interface bands and the shared world/light/blocker transform. Do not reintroduce screen-space HUD overlays over the playable world.
6. Continue with environment sound zones and improved room tile/texture assets only after current rendering and audio behavior has been verified.


### Follow-up verification and fixes
- The first pull-request CI attempt exposed six compile errors: the actual-dial audio overload had not yet been committed, the radio progression refresh method had been removed during the HUD rewrite, and the procedural room renderer needed the `System` namespace for `Math`.
- Fixed all six errors by adding the frequency-aware audio overload, restoring `RefreshRadioState`, and importing `System` in `StationRoom.cs`.
- Re-ran pull-request CI on head commit `54446361dbe71cc3aceaa0c41b4b967ebe4c4b77`: .NET CI run `50489936805` passed, including solution build, gameplay/save tests, and lighting integration tests. Lighting workflow run `50489936799` also passed, including game build and lighting tests.
- Automated build/test verification is now green. Runtime graphical and audio inspection remains outstanding.



## Stage: JSON-driven station room data (2026-12-19)

### Analysis
- Inspected the current master branch, Project1/GameTLS.cs, StationRoom.cs, RoomObject.cs, the project file, test projects, recent commits, and the existing development log.
- Confirmed the five station room layouts and all object coordinates/configuration were embedded in StationRoom.Build*() methods.
- Preserved the existing room/object rendering, collision, interaction, lighting-blocker, progression, and save semantics while moving layout definitions out of C#.

### Implemented
- Added Project1/GameData/RoomDefinition.cs and RoomDataLoader.cs with case-insensitive JSON parsing, comment/trailing-comma support, bounds/type validation, warning callbacks, and safe handling of missing/malformed files.
- Added five room JSON files under Project1/GameData/Rooms/ and explicit Order values to preserve the original room indices used by door links and checkpoint saves.
- Refactored StationRoom to instantiate its RoomObject collection from a definition; removed the hardcoded room-building methods.
- Updated GameTLS.LoadContent() to load room definitions from the deployed GameData/Rooms directory.
- Configured the project to copy JSON data files to the output directory.

### Verification and limitations
- Changes are on refactor/json-room-data.
- GitHub Actions did not report a workflow run for the new branch at the time of inspection. The GitHub connector does not provide a local .NET runtime, so a local build/test has not been performed.
- Runtime rendering, room transitions, and save compatibility have not yet been visually or interactively verified. They must be checked in CI and on a supported MonoGame desktop runtime before merge.
- A follow-up review caught and corrected a loader control-flow issue before the stage was reported complete.

### Next execution instructions
1. Inspect RoomDataLoader.cs, RoomDefinition.cs, all five JSON files, StationRoom.cs, and GameTLS.cs on this branch.
2. Run dotnet build Project1.sln and dotnet test Project1.sln (or the repository's CI-equivalent test projects).
3. Add loader tests covering missing directory, malformed JSON, invalid object type/bounds, deterministic order, and preservation of all five room object sets.
4. Launch the game and verify every doorway transition, generator/terminal/radio progression, collision, lighting blockers, and F5/F9 checkpoint compatibility.
5. Only after verification, update the log with actual results and open/merge a PR into master.


## Stage: data-driven maps and gameplay responsibility split (2026-12-19)

### Analysis
- Re-read the TLS rules, concept, technical requirements, and current development log before this stage.
- Reviewed the map loader, room/object model, gameplay interaction flow, radio progression, save/load integration, HUD rendering, and the two repository CI workflows.
- The initial JSON layout had room objects embedded in room files and did not yet provide explicit map/object directories. It was replaced with a three-level data model so room order and door indices are controlled by a map definition.

### Implemented
- Added GameData/Maps/Station.json as the authoritative ordered room list.
- Split room metadata into GameData/Rooms/*.json and object instances/configuration into GameData/Objects/*.json.
- Added MapDefinition and updated RoomDataLoader.LoadMap to load the map, room metadata, and object arrays in explicit map order.
- Added safe JSON validation for missing/malformed files, invalid object types and bounds, unsafe file references, duplicate room references/names, and door targets outside the map. Invalid map data is rejected as a whole to avoid silently shifting room indices used by doors and saved checkpoints.
- Added GameData/README.md describing the data schema and the steps for adding rooms without changing C#.
- Extracted HUD and atmosphere drawing into GameHud.
- Extracted station progression state and object interaction logic into StationProgressionState and StationInteractionSystem. The game class now coordinates these systems rather than owning their detailed logic.
- Reduced GameTLS.cs from roughly 660 lines at the start of the refactor to approximately 400 lines, while keeping rendering, input, save orchestration, and lifecycle coordination there.
- Added loader and interaction regression tests. Door target ordering, room object counts, and lighting blocker counts are covered.

### Verification
- GitHub Actions passed on commit 3db06ccce38f42d23b3e0b0d65fb54eca1b6a474.
- .NET CI run 50494009831: solution build succeeded with 0 warnings and 0 errors; gameplay/save tests passed (42/42); lighting and JSON data tests passed (78/78).
- Lighting workflow run 50494009833: game build and lighting integration tests passed (78/78).
- Earlier intermediate commits exposed a test-project reference path, a test fixture that accidentally created the supposedly missing object file, and invalid field declarations during extraction. These were fixed before the successful CI run.
- A native interactive MonoGame session has not been run in this environment. Visual room transitions, lighting, audio balance, and checkpoint behavior still require runtime inspection.

### Outstanding issues
- The loader now rejects undefined numeric enum values as well as unknown names.
- Runtime visual/audio verification remains outstanding.
- The draft pull request must remain unmerged until a supported desktop runtime check is performed.

### Next development instructions
1. Verify the latest branch head and both CI workflows after the enum validation hardening.
2. Inspect GameTLS.cs, StationInteractionSystem.cs, StationProgressionState, GameHud.cs, and SaveManager for any remaining duplicated state or orchestration.
3. Keep save data compatible with map room ordering and test F5/F9 after changing the map configuration.
4. If further reducing GameTLS.cs, extract only cohesive responsibilities with regression tests; do not introduce a generic framework.
5. Launch the MonoGame game on a supported desktop environment and verify all five rooms, every door, generator/terminal/radio progression, light blockers, pause/resume, and save/load.
6. Update this log with the actual new CI results and runtime findings before merging PR #7.


### Final automated verification after loader hardening
- Latest verified source commit: 7d1bd85b2779efec29c73c5f78c29dd4d6b7ef38.
- .NET CI run 50494169408 passed: solution build had 0 warnings and 0 errors; gameplay/save suite passed 42/42; lighting and data suite passed 79/79.
- Lighting workflow run 50494169410 passed, including game build and lighting/data tests.
- Added a regression test ensuring numeric values that are not defined RoomObjectType enum members are rejected.
- Runtime inspection is still not available through the current remote CI environment and remains the only significant verification gap.



## Stage: post-refactor branch consolidation audit (2026-12-20)

### Objective
Finish consolidating the radio/HUD/lighting work without reverting the JSON-driven station architecture.

### Analysis
- Confirmed master is at merge commit bdb5d45515a84a38bba4e21f9865f919bcda3fde, with the JSON-driven station refactor as its second parent.
- Compared the radio/lighting branch head 1b1eab39f588ebdd41aa42b8e98225d5bafd814b against current master.
- Confirmed the following files are byte-identical on master and the feature branch: Project1/Graphics/LightingRenderer.cs, Project1/Systems/RadioAudioSystem.cs, Project1/Systems/RadioSystem.cs, Project1.Tests/RadioSystemTests.cs, and Tests/TLS.Tests/Lighting/LightingCompositionTests.cs.
- Inspected current master GameTLS.cs, StationRoom.cs, GameHud.cs, and StationInteractionSystem.cs. Master already contains the branch's useful radio controls and target accuracy display, actual-dial audio selection and sound cues, dedicated viewport/HUD bands, flashlight cone open-arc handling, procedural room detailing, contextual prompts, locked-door discoverability, and pause-safe message lifetime.
- The feature branch is based on the older pre-JSON architecture and has a divergent history. A wholesale merge would replace the current data-driven room loading and extracted progression/interaction/HUD responsibilities with older implementations.

### Consolidation decision
- Closed PR #8 as superseded, not merged. Its useful functionality is already present on master; no unique source changes remain to cherry-pick.
- Kept master as the canonical branch. No source files were changed in this audit.
- PR #7 remains merged into master as commit bdb5d45515a84a38bba4e21f9865f919bcda3fde.
- Remote branch refs still visible after the audit: master, refactor/json-room-data, and gpt/feature/radio-hud-lighting-polish. The available GitHub actions do not expose a safe branch-delete operation. Do not force-reset or rewrite either feature ref merely to make the branch list look tidy. Delete the two non-canonical refs only after confirming they are no longer needed, using an authorized branch-delete operation.

### Verification
- Source comparison and inspection completed for the files listed above.
- No code changes were made, so no new build or test run was triggered by this audit.
- The master commit remains bdb5d45515a84a38bba4e21f9865f919bcda3fde.
- Native MonoGame visual/audio runtime verification remains outstanding as recorded in the previous stages.

### Next development instructions
1. Keep master as the only canonical development branch.
2. Confirm current CI status for master commit bdb5d45515a84a38bba4e21f9865f919bcda3fde; do not claim a new test pass unless Actions reports it.
3. Retain the JSON map/room/object data model and extracted GameHud, StationProgressionState, and StationInteractionSystem architecture.
4. Do not merge the old radio/lighting branch wholesale; its useful work is already represented in master.
5. Remove stale remote refs only through an authorized delete-ref operation after confirming they are safe to remove; never force-update them to master as a substitute for deletion.
6. On a supported desktop runtime, verify all five room transitions, locked-door prompts, generator/terminal/radio progression, radio tuning and lock behavior, pause/resume audio, flashlight cone boundaries, and F5/F9 save/load.


## Stage: cinematic startup, atmospheric prologue, and original menu score (2026-12-20)

### Pre-development analysis
- Confirmed the repository default branch is `master`; the working feature branch was created from the current master head.
- Inspected `Project1/GameTLS.cs`, `TLS.csproj`, `Player.cs`, `StationRoom.cs`, `GameHud.cs`, `PauseMenu.cs`, `RadioAudioSystem.cs`, `StationInteractionSystem.cs`, `RoomDataLoader.cs`, the content manifest, and both CI workflow definitions.
- Confirmed the game currently starts directly in gameplay and starts the existing `Songs/Alone` track in `LoadContent`. The existing track is therefore not suitable as the new menu score.
- Preserved the five-room JSON-driven station, player movement/collision, radio progression, save/load, lighting renderer, and pause/gameplay UI.

### Implemented
- Added `Project1/UI/IntroCutscene.cs`: a 42-second multi-scene prologue with animated station exterior, control-room displays, blackout imagery, signal visualization, silhouette reveal, camera drift, rain/dust, interference, and narrative captions. The story uses only established station context, the 97.3 MHz carrier clue, evacuation cancellation, and the signal's connection to the protagonist's future voice; it does not explain the signal's origin.
- Added `Project1/Systems/CinematicAudioSystem.cs`: runtime-generated radio/static sweeps, low mechanical impact, and signal pulses. No music or continuous musical accompaniment is played during the prologue. All active cue instances are stopped on skip or completion.
- Added `Project1/UI/MainMenuScreen.cs`: animated station/tower title screen with signal rings, atmospheric particles, and Enter/Escape controls.
- Added `Project1/Systems/MainMenuMusic.cs`: a newly synthesized 32-second dark-ambient composition using a D-minor/add9 harmonic palette, evolving pads, low pulses, a recurring four-note signal motif, and a fade-to-silence loop boundary. It is generated as PCM at runtime and does not reuse or download the prior soundtrack.
- Updated `Project1/GameTLS.cs` with explicit Intro, MainMenu, and Gameplay startup states. Enter skips the prologue immediately and opens the menu; natural completion opens the same menu; menu music starts in either path; Enter from the menu starts gameplay and stops the menu score. Escape exits from the title screen. Existing gameplay input and systems remain in the gameplay state.
- Added disposal for the new audio and cinematic systems.

### Verification
- Source changes were committed sequentially to `feature/cinematic-intro-menu-audio`; the latest commit after the initial implementation is recorded in GitHub.
- Automated CI has not yet run for this feature branch. A pull request to master is required to trigger the repository's configured workflows.
- Local .NET build, automated test execution, and native MonoGame runtime inspection are not available through the connected GitHub editing environment at this stage.
- Runtime checks still required: Enter skip at multiple points, natural completion, absence of music during the prologue, no residual cue playback after skip, seamless menu loop, menu-to-gameplay audio transition, and regression checks for station interactions and save/load.

### Outstanding issues
- Confirm both GitHub Actions workflows pass for the pull request head.
- Verify the generated score and sound effects by listening on a supported desktop runtime; synthesis parameters have not been perceptually validated.
- Visually inspect the cinematic and title composition at the 960x540 window size.
- Add automated tests for startup state transitions if the current game architecture is refactored to expose those transitions independently of MonoGame input polling.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Fetch the latest PR head and inspect the complete diff against master, especially `Project1/GameTLS.cs` and the four new files.
2. Run .NET CI and lighting workflows; fix every compile/test failure and rerun them.
3. On a supported desktop runtime, test intro skip using Enter at startup, mid-scene, and near completion; confirm no cue remains audible and the menu score starts once.
4. Allow the 42-second intro to finish and confirm it transitions to the identical menu state.
5. Listen to the 32-second score across at least two loop boundaries; check for clicks, clipping, or abrupt transitions. Confirm no music plays during the intro.
6. Start gameplay and verify the existing theme/audio behavior, radio tuning, generator, terminal, doors, pause/resume, F5 save, and F9 load.
7. Do not merge until CI passes and desktop visual/audio behavior has been inspected. Record any environment limitations honestly.


### Follow-up: CI compile failure and correction (2026-12-20)
- Inspected both failed GitHub Actions runs for PR #9 (head before fix: `7fd3afcab0cc063413e0582c3645847afb53ec77`).
- Both workflows failed at the game build with the same two compiler errors: ambiguous MonoGame `Color(int,int,int,int)` vs `Color(byte,byte,byte,byte)` overload resolution in `MainMenuScreen.cs:73` and `IntroCutscene.cs:231`.
- Corrected the alpha variables to explicit `int` values so the four-argument Color constructor resolves unambiguously. No visual behavior or alpha range was changed.
- Fix commits: `4a1dac516097b1d8df94bb4f893d83e3127314ed` and `7c65f6380f8ba4236348ec6b032a3b672b7d8577`.
- The failed CI attempts are not treated as successful verification. GitHub Actions should rerun against the updated PR head; check both .NET CI and lighting workflow before considering this stage build-verified.
- Native runtime inspection remains outstanding.


## Stage: flashlight battery, critical-charge flicker, and checkpoint persistence (2026-12-20)

### Pre-development analysis
- Re-read the TLS concept flashlight section: flashlight is a cone light; battery controls brightness, distance, and flicker; random shutdowns begin at 5%.
- Inspected current `GameTLS.cs`, `Player.cs`, `LightingRenderer.cs`, `GameHud.cs`, `SaveManager.cs`, `SaveManagerTests.cs`, and the .NET test project configuration.
- Confirmed player facing already drives the flashlight cone direction, and the renderer already accepts configurable light radius and cone angle. No separate flashlight/battery gameplay system existed.
- Kept the existing JSON station architecture, renderer, player movement, and progression systems intact.

### Implemented
- Added `Project1/Systems/FlashlightSystem.cs`: independent charge state, T-key toggle API, charge drain while enabled, automatic shutdown at empty charge, charge-scaled light radius, and deterministic irregular flicker below or at 5%.
- Integrated the system into `GameTLS.cs`: T toggles the flashlight; battery drains only during active gameplay; rendering radius follows charge/flicker; existing facing direction continues to drive the cone.
- Added flashlight status to `GameHud.cs`: percentage, charge bar, and ON/OFF state. Adjusted top-row positions to make room for the indicator.
- Upgraded checkpoint format from `TLS_SAVE_1` to `TLS_SAVE_2`, storing flashlight battery and on/off state. The loader remains backward-compatible with eight-line TLS_SAVE_1 saves, which load with a full, switched-off flashlight.
- Added `FlashlightSystemTests.cs` and extended save tests for charge round-trip, legacy compatibility, invalid charge rejection, drain, toggling, empty battery, critical flicker, and radius scaling.

### Verification
- The preceding cinematic/menu stage is now verified by both GitHub Actions workflows on commit `536df3726e46a9c03de5fc3512f28e5b44cbe16a`: .NET CI passed and Lighting geometry/rendering tests passed.
- This flashlight stage has been pushed through sequential GitHub file commits. Its CI runs must be checked after the final source/log commit; no results are claimed yet.
- Native MonoGame visual/runtime testing remains unavailable in the connected GitHub environment. The HUD layout, flicker appearance, and actual flashlight feel still need desktop runtime inspection.

### Outstanding issues
- Verify new CI build and all test suites after the final commit.
- Inspect the HUD at 960x540 and confirm the battery indicator does not overlap room/power/menu labels.
- Confirm the flashlight-off state produces no visible gameplay illumination and critical charge produces irregular but readable flicker.
- Battery recharge items or stations are not implemented yet; do not invent a recharge interaction until the inventory/world design supports one.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Check both GitHub Actions workflows for the latest feature branch head and inspect any failing job logs.
2. If CI passes, inspect the complete diff against master and preserve the PR as unmerged until native runtime checks are possible.
3. On desktop, verify T toggling, drain only while enabled, automatic shutoff at zero, critical flicker at 5%, radius reduction, HUD placement, and pause behavior.
4. Verify F5/F9 round-trip for flashlight battery and on/off state; confirm TLS_SAVE_1 compatibility.
5. Do not add recharge mechanics without first inspecting the inventory/item system and identifying a concept-consistent recharge source.
6. Next gameplay task: inspect the existing station/world item data model and implement the smallest concept-consistent battery pickup/recharge interaction only if a suitable item architecture exists; add tests and preserve old saves.


## Audit: world-item and inventory architecture (2026-12-20)

- Confirmed latest flashlight-stage CI on `979380f24849cbd9dd058af572d8929ed697a5bb`: .NET CI passed and Lighting geometry/rendering tests passed.
- Inspected `RoomObject`, `RoomObjectType`, `RoomObjectDefinition`, `StationRoom`, `RoomDataLoader`, `StationInteractionSystem`, station JSON object files, and interaction tests.
- Existing world data is JSON-driven and supports static room objects, collision, light blocking, doors, generator, terminal, and radio. The interaction system currently dispatches only those fixed object types.
- There is no implemented inventory, item component, pickup lifecycle, stable object identifier, collected-item persistence, or inventory HUD. The concept describes a very small inventory containing flashlight and radio, and separately lists battery as a resource. Do not pretend that a battery pickup can be added safely by only adding an enum value.
- A battery pickup requires a small but coherent item lifecycle: stable IDs in room JSON, a collectable object state, interaction routing, battery recharge rules, HUD feedback, and checkpoint persistence so collected batteries do not respawn after loading.
- Decision: defer battery pickup implementation until that lifecycle is designed. Prefer a minimal item/pickup model over introducing a generic, oversized inventory framework. Do not add an infinitely reusable charger as a shortcut; it would undermine battery scarcity.
- Next implementation proposal: add stable pickup IDs and a small persistent collected-ID set to SaveData (new save format with TLS_SAVE_1/TLS_SAVE_2 backward compatibility), then add a battery pickup type with a fixed recharge amount and tests. Preserve the current room JSON loader validation and ensure malformed/duplicate IDs fail safely.
- Desktop runtime testing is still required for flashlight feel, HUD overlap, and pause behavior.


## Stage: prologue pacing and player movement tuning (2026-12-20)

### Pre-development analysis
- Confirmed the active branch is `feature/cinematic-intro-menu-audio` in `nubikandrej1-star/TLS_by_GPT`.
- Read the existing development log and inspected `GameTLS.cs`, `IntroCutscene.cs`, `MainMenuScreen.cs`, `MainMenuMusic.cs`, `Player.cs`, `FlashlightSystem.cs`, `LightingRenderer.cs`, `StationRoom.cs`, `StationInteractionSystem.cs`, `SaveManager.cs`, and the project file.
- Confirmed the opening prologue lasted 42 seconds and the player movement constants were 120 units/s walking and 250 units/s running.
- Confirmed the main menu currently supports Enter to start and Escape to exit, but has no keyboard selection/settings screen. Inventory, health, hunger, generator fuel, and persistent language settings are not implemented in this branch's current code.
- Confirmed the generator currently stores only a boolean power-restored progression flag; no fuel resource or bunker-wide powered light lifecycle exists.
- Confirmed the existing player uses an animated sprite wrapper, but movement animation and sprite atlas layout require a separate inspection before safe texture/animation changes.

### Implemented
- Reduced the intro duration from 42 to 26 seconds.
- Retimed the five cinematic audio cues and scene boundaries to preserve the complete sequence within the shorter runtime.
- Rewrote the narrative captions to add uncertainty around the evacuation record, stopped clocks, a carrier signal, and a future recording that appears to use the protagonist's handwriting.
- Increased movement speed from 120 to 165 units/s while walking and from 250 to 330 units/s while running. Diagonal movement remains normalized and collision handling is unchanged.

### Verification
- Changes were committed directly to the requested feature branch:
  - `1fea9f7cd3ebb0f021f0acdd200c10fe6201e9da` — shorten prologue and revise narrative.
  - `1558f546c5efd75f1787e9d9a6c39c72ec6aad31` — increase walk/run speeds.
- Previous CI runs on the pre-change branch head `5061f6587ff8768929b8595d821ed51b8e2b8eb3` passed both .NET CI and lighting tests. These results do not verify the new commits.
- Native MonoGame runtime, visual, and audio checks have not been performed in this environment.

### Outstanding issues
- Re-run .NET CI and lighting tests against the new branch head.
- Verify intro timing, caption readability, cue timing, and skip behavior in the desktop game.
- Verify the new movement speeds in all rooms and ensure collision remains stable at the higher speeds.
- Main menu keyboard navigation, settings, persistent localization, and extra settings remain outstanding.
- Player texture/animation polish remains outstanding.
- Generator fuel and bunker-wide powered lighting remain outstanding.
- Five-slot inventory with a dedicated flashlight slot, equipment slots, health, and hunger remain outstanding.
- The existing `Songs/Alone.mp3` gameplay music has not been modified; the main-menu score is a separate runtime-generated composition.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Check GitHub Actions for the latest head of `feature/cinematic-intro-menu-audio`; do not treat older successful runs as validation for these commits.
2. Inspect the full player sprite atlas and `AnimatedCollisionObject` implementation before changing texture regions or adding animation states.
3. Implement a small keyboard-driven title menu state machine: Start, Settings, Exit; Up/Down selection; Enter confirm; Escape back. Preserve the existing cinematic-to-menu transition.
4. Add a persistent settings file under LocalApplicationData/TheLastSignal for Ukrainian/English language and audio volume. Validate malformed/missing settings and default safely. Add tests for persistence and fallback behavior.
5. Design inventory, equipment, health, hunger, and generator fuel as cohesive data/state systems before modifying HUD or save format. Preserve TLS_SAVE_1 and TLS_SAVE_2 backward compatibility.
6. Implement generator fuel and powered-room illumination together: generator state, fuel drain, room lighting independent of flashlight, and deterministic shutdown at empty fuel. Keep flashlight as a separate emergency light source.
7. Add focused automated tests for each state system and save migration, then run the complete CI suite.
8. Perform desktop runtime verification for menu input, localization persistence, movement/collision, lighting, audio, and cutscene pacing before claiming visual/audio completion.


## Stage: interactive title menu and persistent preferences (2026-12-20)

### Pre-development analysis
- Re-read the complete TLS concept and the development rules.
- Verified the branch head and reviewed the existing title screen, game startup state machine, menu music, gameplay HUD, pause menu, save system, test project, and CI workflows.
- The title screen previously displayed static Enter/ESC prompts. GameTLS accepted Enter to start and Escape to exit, with no selection state or settings screen.
- The game had no persistent preference store. The existing save file is gameplay checkpoint data, so preferences are stored separately to avoid coupling menu settings to checkpoint migrations.
- Confirmed the existing audio levels are intentionally mixed by progression; master volume must multiply those levels rather than replace them.
- The existing language-dependent UI is not yet globally localized. This stage applies language selection to the title/settings menu; gameplay HUD and pause-menu localization remain outstanding.

### Implemented
- Added `Project1/Systems/GameSettings.cs`:
  - English/Ukrainian language selection.
  - Master volume from 0 to 100 percent.
  - Windowed/fullscreen display preference.
  - JSON persistence in LocalApplicationData/TheLastSignal/settings.json.
  - Safe defaults for missing, malformed, unsupported, or out-of-range settings.
  - Atomic replacement through a same-directory temporary file.
  - Explicit JSON string enum serialization for readable, stable language values.
- Rebuilt `Project1/UI/MainMenuScreen.cs` as a keyboard-driven menu:
  - Up/Down navigation and Enter confirmation for Start, Settings, and Exit.
  - Settings navigation for language, master volume, display mode, and Back.
  - Left/Right adjustments and Escape return behavior.
  - English and Ukrainian title/settings labels.
- Integrated menu actions and settings persistence in `Project1/GameTLS.cs`.
- Applied master volume to menu music and progression-adjusted gameplay music without changing the existing relative mix.
- Updated `Project1/Systems/MainMenuMusic.cs` to support live volume changes.
- Added `Project1.Tests/GameSettingsStoreTests.cs` covering defaults, persistence round-trip, malformed JSON, invalid language/volume, and invalid save rejection.

### Verification
- GitHub Actions was triggered during sequential commits. Earlier source revisions were still queued or in progress when checked; those runs are not treated as validation of the final source state.
- No native MonoGame desktop runtime is available through the GitHub integration. Fullscreen switching, visual menu layout, and audio feel require a desktop runtime check.
- The settings round-trip test specifically covers language, volume, and fullscreen persistence. CI for the final stage commit must be checked before claiming test success.

### Outstanding issues
- Gameplay HUD, pause menu, objective text, radio prompts, and narrative messages still use English strings even when Ukrainian is selected.
- Fullscreen and audio changes have automated settings-store coverage but still need desktop verification.
- Main menu keyboard navigation needs runtime verification with key repeat and simultaneous key presses.
- Inventory/equipment, health, hunger, generator fuel, bunker-wide generator lighting, and player sprite/animation improvements remain outstanding.
- The game concept describes an eight-slot inventory; the user's requested five general slots plus equipment slots is the active implementation requirement. Equipment slots should remain separate from the five carried-item slots.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Check both GitHub Actions workflows for the latest feature branch head and inspect failing job logs if any.
2. Verify the menu state machine in desktop runtime: Up/Down selection, Enter start/settings/exit, Escape back, Left/Right changes, and settings persistence across restart.
3. Apply the selected language consistently to gameplay HUD, pause menu, objective labels, interaction prompts, cutscene captions, and player-facing messages using a small localization service; do not scatter duplicated ternaries through GameTLS.
4. Inspect the full player atlas and AnimatedCollisionObject before changing sprite regions or animation timing.
5. Design a cohesive player state model for health, hunger, five carried slots, a dedicated flashlight slot, and separate equipment slots; preserve TLS_SAVE_1 and TLS_SAVE_2 compatibility by adding a validated new save version.
6. Implement generator fuel and room lighting as one stateful system; all rooms must receive powered illumination while fuel remains, independent of flashlight state, and illumination must shut down deterministically at zero fuel.
7. Add focused tests for all state transitions and save migrations, then run the complete CI suite.
8. Do not claim visual/audio polish or full localization complete until desktop runtime verification is possible.


### Final review addendum
- Applied a final audio-mix correction so starting gameplay restores the original 0.25 base music level multiplied by the saved master volume; progression-driven music changes are also multiplied by master volume.
- Final implementation commit before this log update: `80b3782b5841ad53a36d68bfd211a3daa6fb28b5`.
- GitHub Actions for the final source commit were queued at the time of review. No build or test pass is claimed for this exact commit yet.

- Extended `Project1/Content/Fonts/Hud.spritefont` with the Unicode Cyrillic block (U+0400–U+04FF), because the original font regions covered Latin characters only and would have rendered Ukrainian menu labels as fallback glyphs.


## Stage: survival state and inventory foundation (2026-12-20)

### Pre-development analysis
- Re-read the complete TLS development rules and game concept.
- Confirmed the requested five carried-item slots supersede the concept document's older eight-slot inventory count; the flashlight is separate and equipment slots do not consume carried capacity.
- Inspected `Player.cs`, `SaveManager.cs`, `StationRoom.cs`, `FlashlightSystem.cs`, `GameHud.cs`, and existing save tests.
- Existing `SaveData`/TLS_SAVE_2 persists room, position, progression flags, and flashlight state only. No health, hunger, carried inventory, or equipment state exists.
- Kept this stage independent of checkpoint serialization and HUD wiring so the new domain rules can be tested before changing the save format or gameplay update loop.

### Implemented
- Added `Project1/Systems/PlayerSurvivalAndInventory.cs`.
- Added `PlayerSurvivalState`:
  - Health and hunger are bounded from 0 to 100.
  - Hunger drains at 1.5 points per minute.
  - Health drains at 2 points per second only after hunger reaches zero.
  - Food restoration and healing are clamped; invalid negative/non-finite inputs are rejected.
  - Dead state is terminal for this model; healing does not revive a dead player.
- Added `PlayerInventory`:
  - Exactly five carried-item slots.
  - Dedicated flashlight slot, initialized with one flashlight.
  - Five separate equipment slots: head, body, hands, feet, and accessory.
  - Equipment items and flashlight cannot be inserted into ordinary carried slots.
  - Compatible equipment types are validated per slot.
  - Matching carried items stack; add/remove operations validate capacity and quantities.
- Added `Project1.Tests/PlayerSurvivalAndInventoryTests.cs` for slot count, stacking, capacity, equipment compatibility, item removal, hunger drain, starvation damage, clamping, dead state, and invalid time values.

### Verification
- Source and tests were committed to `feature/cinematic-intro-menu-audio`.
- CI for the final source commit must be checked before claiming a build or test pass.
- This stage does not yet integrate survival state into `GameTLS.Update`, render inventory/HP/hunger in the HUD, or persist these values in checkpoints.
- Desktop gameplay balancing is not yet performed.

### Outstanding issues
- Wire `PlayerSurvivalState` into the gameplay lifecycle and decide the exact pause/menu behavior for hunger simulation.
- Add item use rules (food, medical kit, batteries, fuses, keys, tapes) and interactions with world objects.
- Add validated TLS_SAVE_3 persistence for survival, carried items, flashlight slot, and equipment while retaining TLS_SAVE_1/TLS_SAVE_2 loading.
- Add HUD and inventory overlay, including equipment presentation and input navigation.
- Generator fuel and bunker-wide lighting remain unimplemented.
- Player atlas still needs an actual multi-frame art pass and animation integration.
- Ukrainian localization is currently limited to title/settings.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Check .NET CI and lighting tests for the latest branch head; inspect any failed job logs and fix regressions before continuing.
2. Inspect the full `GameTLS.cs` update/save/load flow, `GameHud.cs`, pause menu, interaction system, and checkpoint call sites.
3. Integrate a single `PlayerSurvivalState` and `PlayerInventory` instance into the gameplay session. Pause hunger drain while menus, radio tuning, cutscenes, or other non-gameplay states are active unless design explicitly requires otherwise.
4. Implement item consumption/use semantics with clear effects and tests. Avoid granting effects for items that are absent.
5. Extend checkpoint format to TLS_SAVE_3 with strict validation and backward-compatible defaults for TLS_SAVE_1/TLS_SAVE_2. Add round-trip and malformed-file tests before wiring load application.
6. Add a compact inventory/health/hunger HUD and keyboard inventory overlay; ensure UI language comes from persistent settings.
7. After these foundations are stable, implement generator fuel and bunker-wide powered light state together, with tests proving the powered room light works without the flashlight and shuts off at zero fuel.
8. Do not claim gameplay integration, visual verification, or feature completion until those behaviors have tests and desktop runtime validation where possible.


## Stage: finite generator fuel and bunker ambient power (2026-12-20)

### Pre-development analysis
- Re-read `TLS rules.txt` and the complete `TLS concept.txt`. The concept identifies generators as a world-light source, separate from the player flashlight, and specifies that lighting is a central rendering system.
- Inspected the current gameplay update/draw loop in `GameTLS.cs`, `StationInteractionSystem.cs`, `StationRoom.cs`, `GameHud.cs`, and `LightingRenderer.cs`.
- Found that generator interaction previously set a permanent boolean power flag; no fuel simulation existed.
- Found that the lighting renderer used a fixed darkness opacity and only received the flashlight cone, so generator state could not affect bunker illumination independently.

### Implemented
- Added `Project1/Systems/GeneratorPowerSystem.cs`:
  - 900-second initial fuel reserve.
  - Explicit start/stop and powered state.
  - Fuel drains only while running.
  - Generator shuts down at zero fuel and cannot restart when empty.
  - Input validation for invalid time/fuel values.
- Integrated the generator into `StationInteractionSystem`:
  - Generator interaction starts/restarts the generator only if fuel remains.
  - Radio progression is restored when the generator restarts.
  - Empty fuel reports a clear in-game message.
- Integrated generator update into the active gameplay loop in `GameTLS.cs`:
  - Menus and radio tuning return before the gameplay simulation, so generator fuel pauses in those states.
  - When fuel reaches zero, room power is disabled, radio progression power is updated, and the gameplay music mix returns to the offline level.
  - Loading a checkpoint with power restored currently starts the generator with a fresh 900-second reserve. Remaining fuel is not yet part of checkpoint data; this is a known persistence limitation.
- Extended `LightingRenderer.Render` with validated per-frame darkness opacity.
  - Powered bunker ambient illumination reduces darkness opacity from 0.86 to 0.48.
  - The powered ambient state is global across station rooms and does not depend on flashlight charge or toggle state.
  - Flashlight cone rendering remains separate and unchanged.
- Added generator powered/fuel percentage to the gameplay HUD.
- Added `Project1.Tests/GeneratorPowerSystemTests.cs` covering start, idle fuel preservation, drain, shutdown, restart, and invalid values.

### Verification
- Previous survival/inventory foundation CI completed successfully:
  - .NET CI run 50632534002: success.
  - Lighting tests run 50632534136: success.
- The current generator/lighting integration commit requires its own CI run before a pass can be claimed.
- Desktop runtime verification of the actual ambient-light appearance is not available in this environment.

### Known limitations
- Fuel remaining is not yet serialized. A checkpoint that records restored power reloads with a full 900-second generator reserve. The next save-format stage must add fuel seconds to TLS_SAVE_3 and preserve TLS_SAVE_1/TLS_SAVE_2 compatibility.
- Current generator illumination is a global ambient brightness change, not individual spatial lamp pools or fixtures. It satisfies independent bunker-wide powered illumination as a first implementation; per-fixture light sources can follow when room lamp definitions are available.
- The survival model and inventory remain independent of GameTLS and are not yet shown/used in gameplay.
- Player animation and new sprite art remain outstanding.
- Gameplay localization remains English outside title/settings.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Check .NET CI and lighting tests for the latest branch head. Inspect logs and fix any failures.
2. Inspect `SaveManager.cs`, all save tests, and `GameTLS.SaveGame/LoadGame` call sites.
3. Add TLS_SAVE_3 with generator fuel seconds, HP, hunger, five carried slots, dedicated flashlight slot, and equipment slots. Keep TLS_SAVE_1 and TLS_SAVE_2 loading compatible with safe defaults.
4. Validate every enum, quantity, slot compatibility, finite numeric value, room coordinate, and generator fuel bound before applying a snapshot. Invalid files must not partially mutate live state.
5. Wire `PlayerSurvivalState` and `PlayerInventory` into the active gameplay session. Pause hunger drain during title/pause/radio/cutscene states; ensure the state is not duplicated.
6. Add tests for TLS_SAVE_3 round-trip, legacy migration, malformed enums, slot incompatibility, invalid quantities, and fuel boundaries.
7. After persistence is stable, add inventory overlay and HP/hunger HUD with keyboard navigation and localization.
8. Do not claim per-fixture lamp pools, remaining-fuel persistence, or desktop visual verification until implemented and verified.


## Stage: TLS_SAVE_3 persistence and gameplay state integration (2026-12-20)

### Pre-development analysis
- Re-read TLS development rules and the game concept.
- Verified branch head `81fabcdf8eb80c3b2e65c310245a50c0f081fd2a`.
- Confirmed both workflows passed on that exact head: .NET CI run 50632825960 and lighting tests run 50632825903.
- Inspected `SaveManager.cs`, `GameTLS.cs`, `PlayerSurvivalAndInventory.cs`, `GeneratorPowerSystem.cs`, and existing save, inventory, and generator tests.
- Existing TLS_SAVE_2 persisted position, chapter progression, and flashlight state only. Health, hunger, inventory/equipment, and remaining generator fuel were not checkpointed.

### Implemented
- Introduced TLS_SAVE_3 with validated persistence for health, hunger, remaining generator fuel, the dedicated flashlight inventory slot, five carried-item slots, and five equipment slots.
- Kept TLS_SAVE_1 and TLS_SAVE_2 loading compatible. Legacy saves receive safe defaults: full health/hunger, a default flashlight item, empty carried/equipment slots, and the standard generator fuel reserve.
- Validates enum values, item quantities, slot compatibility, numeric bounds, progression ordering, and player coordinates before returning a snapshot.
- Retained atomic same-directory temporary-file replacement so a failed save does not truncate the previous checkpoint.
- Integrated survival simulation into the active gameplay update loop. The existing early returns for title menu, pause menu, and radio tuning mean hunger does not drain in those states.
- Save/load now captures and restores survival state, inventory/equipment, flashlight state, and exact remaining generator fuel.

### Verification
- Added save tests for TLS_SAVE_3 round-trip, TLS_SAVE_2 migration defaults, inventory/equipment/fuel preservation, and invalid field rejection.
- Committed as `7a79d307b80a931916153ecfefca7dc9e7d66f9b` on `feature/cinematic-intro-menu-audio`.
- .NET CI run 50633077042 and lighting tests run 50633077086 were queued/in progress at the time of this log update; no pass is claimed for this revision yet.
- Native MonoGame runtime and visual UI checks remain unavailable in this environment.

### Known limitations
- Health and hunger are persisted and simulated but are not yet displayed in the HUD.
- Inventory/equipment are persisted but no in-game inventory overlay or item-use interactions are wired yet.
- Player death is represented by the survival state but does not yet transition to a game-over screen.
- The generator ambient illumination remains global bunker brightness rather than individual fixture light pools.
- Gameplay UI localization and player sprite animation/art remain outstanding.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Check both GitHub Actions workflows for the TLS_SAVE_3 commit and inspect any failed job logs.
2. Add a compact HP/hunger display to GameHud and a keyboard-driven inventory/equipment overlay with five carried slots, a dedicated flashlight slot, and five equipment slots.
3. Implement item-use actions for food and medical kits; consume inventory quantities only after the corresponding state operation succeeds. Add tests for absent-item and empty-stack behavior.
4. Add a game-over state for zero health without allowing invalid save/load transitions.
5. Add full gameplay localization for HUD, pause menu, interaction messages, and inventory labels.
6. Continue player animation work only after inspecting the complete atlas layout and animation update pipeline.
7. Verify all gameplay systems in a desktop MonoGame runtime when available; do not claim visual behavior from compile/test results alone.


## Stage: Survival HUD and inventory interaction (2026-12-20)

### Implemented
- Added compact health and hunger meters to the gameplay HUD, including low-value warning colors.
- Added a keyboard-driven inventory overlay opened with I and closed with I/Escape.
- Up/Down selects the dedicated flashlight slot or one of five carried slots. Enter on the flashlight slot explains its T-key toggle; carried food and medical kits can be used from the overlay.
- The overlay displays all five equipment slots independently from carried capacity.
- Added `InventoryItemUseSystem`: food restores 25 hunger and a medical kit restores 35 health. Items are consumed only after the effect can be applied; full meters, dead player, empty slots, unsupported items, and invalid slot indices do not consume anything.
- Added tests for successful item use, exact item consumption, full-meter refusal, unsupported/empty slot refusal, and dead-player refusal.

### Verification
- Changes pushed to `feature/cinematic-intro-menu-audio` in commit `fb86e09f0eab38d0ade39dc94b27c4656e456fa1`.
- CI status for the new commit is pending. Previous TLS_SAVE_3 revision had a successful lighting workflow; .NET CI was still running at last check.
- Native desktop MonoGame visual verification remains unavailable.

### Known limitations
- Equipment slots are displayed but equip/unequip interactions and equipment stat effects are not yet implemented.
- Inventory item pickup/spawn is not yet integrated with room interactions.
- The survival HUD and inventory labels are currently English.
- Zero HP still needs a dedicated game-over flow.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Check the latest .NET and lighting workflow results and fix any regressions.
2. Implement a deliberate game-over state at zero HP, with input disabled and a clear restart/menu path.
3. Add item pickup interactions and equipment equip/unequip actions with tests for slot compatibility and item transfer.
4. Add equipment effects only when their gameplay meaning is defined in the concept/rules.
5. Localize HUD, inventory, pause menu, and interaction messages using the saved language setting.
6. Inspect the full player atlas and animation pipeline before changing sprite animation.
7. Keep runtime visual verification separate from CI compile/test claims.


## Stage: Game Over and restart flow (2026-12-20)

### Implemented
- Added a terminal game-over state when player health reaches zero.
- Stops radio and background music when the player dies and prevents normal gameplay/menu/inventory controls from running behind the game-over screen.
- Added a dark "SIGNAL LOST / LIFE SUPPORT FAILURE" screen.
- Enter or R restarts a fresh chapter-one run: resets progression flags, survival state, inventory, flashlight, generator fuel/power, radio progression, room power, and player spawn.
- Escape returns to the title menu and resumes menu music.
- Game-over state is transient and not saved as a checkpoint; a loaded valid checkpoint restores its saved survival state normally.

### Verification
- Implemented in source and pushed as the next branch revision. CI must complete before compile/test success is claimed.
- The preceding HUD/inventory revision's .NET CI and lighting tests were still running at last check. The earlier TLS_SAVE_3 revision passed both workflows.
- No native MonoGame runtime is available for visual verification.

### Known limitations
- No dedicated death animation or fade transition.
- Restart currently restarts chapter one rather than returning to a checkpoint.
- Item pickup and equip/unequip interactions remain outstanding.
- Gameplay HUD, inventory and pause text are not yet fully localized.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Check CI for the latest branch head and inspect failed job logs.
2. Add world item pickup interaction and equipment transfer actions with compatibility/atomicity tests.
3. Localize HUD, inventory, pause and interaction messages using saved language settings.
4. Inspect player atlas layout and animation pipeline before changing sprite animation.
5. Validate the complete experience in a desktop MonoGame runtime when available.


## Stage: render-target resolution synchronization and CI coverage (2026-12-20)

### Analysis
- Confirmed the active development branch is `TLS/gpt`; no project files were changed on other branches.
- Inspected `GameTLS.LoadContent()`, the runtime fullscreen-settings path, `GameTLS.Draw()`, `LightingRenderer`, `GameHud`, `PauseMenu`, the .NET workflow, and the lighting workflow.
- Found that `LightingRenderer` allocated three full-backbuffer render targets before saved fullscreen settings were applied. Applying fullscreen settings can change the active viewport after those targets have been created, leaving world, light-mask, and darkness textures at stale dimensions. Since the renderer composites those textures at the backbuffer origin, the mismatch can clip or leave a large portion of the screen incorrectly composed.
- Found that neither GitHub Actions workflow included `TLS/gpt` in its branch filters, so pushes to the active development branch did not trigger the relevant build/test pipelines.

### Implemented
- Moved initial `LightingRenderer` creation until after saved display settings are applied.
- Added `RecreateLightingRenderer()`, which creates replacement targets from the current GraphicsDevice viewport before disposing the previous renderer.
- Recreated lighting targets whenever the player changes fullscreen mode from the main-menu settings.
- Added `TLS/gpt` to push and pull-request branch filters for both .NET/gameplay and lighting test workflows.
- Preserved the existing world rendering, light geometry, HUD layering, save data, and gameplay systems.

### Verification
- Source-level review confirms both renderer creation paths now use the active viewport after `ApplyChanges()`.
- Source-level review confirms both workflows include `TLS/gpt`.
- Automated CI and runtime GPU inspection are pending after this commit. Do not claim the display fix visually verified until the game is launched and inspected on a supported desktop runtime.
- This environment does not provide a local MonoGame desktop session; use GitHub Actions for build/test verification.

### Outstanding issues
- Inspect the actual game window after fullscreen and windowed mode changes; verify the world, light mask, darkness layer, HUD, and pause menu all cover the intended regions.
- Review the HUD's survival indicators, which intentionally sit just below the top bar and overlap the top edge of the world viewport; adjust only if runtime inspection confirms they obscure important play space.
- Profile the lighting visibility builder before changing its allocation strategy; avoid speculative caching that could return stale blocker geometry.

### Next execution instructions
1. Read this stage and verify the branch head is still `TLS/gpt`.
2. Check the two GitHub Actions workflows triggered by this commit; require the Release solution build, gameplay/save tests, and lighting geometry/integration tests to pass.
3. Launch the game in windowed mode and fullscreen mode. Toggle fullscreen from the main menu at least twice and verify that no stale-sized render target clips the scene.
4. Verify that the player flashlight, occlusion blockers, atmosphere pass, inventory overlay, radio panel, game-over screen, and pause menu render in the correct order.
5. If visual inspection finds another overlay defect, trace its exact draw call and viewport bounds before changing it.
6. Profile CPU allocations and frame time in `LightingRenderer.Render()` and `LightProfileMaskBuilder.BuildCone()` before implementing further optimization.


## Stage: gameplay viewport clearance and static lighting-geometry reuse (2026-12-20)

### Pre-development analysis
- Re-read the project rules and checked the active `TLS/gpt` branch, current source, and latest Actions status.
- The lighting geometry workflow passed on commit `bd9e60ba0e14b037f449d55a79cdf17dcd85c8ab`; the .NET workflow was still executing its gameplay/save tests after a successful Release build.
- Inspected `GameTLS.GetGameViewport()`, `GameHud.DrawTopHud()`, `GameHud.DrawSurvivalBars()`, `GameHud.DrawInventoryOverlay()`, `GameTLS.Draw()`, `StationRoom.GetLightBlockers()`, `LightingRenderer.Render()`, and `LightProfileMaskBuilder.BuildCone()`.
- Confirmed a layout mismatch: the top HUD reserved 44 pixels, while survival meters were drawn from y=49 through y=71. The meters therefore occupied the upper part of the world viewport, which could make the game scene appear covered/cropped by UI.
- Confirmed the inventory panel was a centered, opaque 510x360 rectangle, covering more than half of the 960x540 screen area while open.
- Confirmed `StationRoom.GetLightBlockers()` rebuilt and validated the same immutable room polygons on every draw, causing avoidable per-frame allocations before the lighting renderer's own scaling work.

### Implemented
- Expanded the top HUD backing band to 78 pixels and moved its separator to y=77.
- Updated `GetGameViewport()` to reserve an 80-pixel top safe area and a 48-pixel bottom band, vertically centering the world inside the remaining usable region. The survival bars no longer cover the world viewport.
- Reworked the inventory overlay into a right-aligned side drawer, clamped for smaller windows, and reduced its content columns so the center of the game remains visible.
- Cached each station room's light-blocker polygons once during construction. `GetLightBlockers()` now returns the immutable cached collection instead of allocating a new list and revalidating polygons every frame.
- Kept explicit `BlocksLight` metadata and collision behavior unchanged.

### Verification
- Source-level checks confirm the viewport safe area is larger than the complete survival-meter draw range and that inventory is no longer centered.
- Source-level checks confirm light blocker construction occurs once in the StationRoom constructor and the draw path reuses the cached collection.
- CI for this revision must pass before compile/test success is claimed.
- Desktop MonoGame visual inspection is still unavailable; the new layout is source-verified but not visually confirmed in a running game.

### Known limitations
- `LightingRenderer.Render()` still allocates scaled blocker polygons, ray-angle sets, visibility points, and a mesh each frame. Further optimization requires profiling and careful cache invalidation around player position, blocker geometry, radius, cone direction, and display scale.
- The inventory drawer remains an overlay by design, but now leaves the central play area visible.
- Fullscreen runtime behavior and UI readability on very small windows still need desktop verification.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Check both CI workflows for this commit and inspect failed job logs. Require Release build, gameplay/save tests, and lighting tests to pass.
2. Review the new HUD safe-area math at 960x540, 1280x720, and small supported window sizes. Add pure layout tests if a reusable layout helper is introduced.
3. Inspect `StationRoom` construction and all room-object mutation paths. If room objects can later change their light-blocking bounds at runtime, add explicit invalidation/rebuild rather than silently returning stale polygons.
4. Profile `LightingRenderer.Render()` and `LightProfileMaskBuilder.BuildCone()` before optimizing further. Prefer reusable buffers or a scale-aware geometry API over caching visibility results that depend on player position.
5. Launch the desktop game when available and visually inspect the HUD, inventory drawer, world bounds, atmosphere pass, lighting, and pause/game-over layering.
6. Preserve the concept's atmosphere, room interactions, save compatibility, and UI-after-lighting render order.


## Stage: lighting renderer allocation reduction (2026-12-20)

### Pre-development analysis
- Re-read `TLS rules.txt` and the complete `TLS concept.txt`; the work preserves the atmospheric 2D lighting approach and avoids changing the game's internal coordinate system.
- Read the existing development log and compared it with the current `TLS/gpt` source and GitHub Actions runs.
- Confirmed the previous HUD/viewport and static room-blocker changes passed both .NET CI run #175 and lighting workflow run #170 on commit `4511ada6be6398cea0480544c1dc872cd31d94fc`.
- Inspected `LightingRenderer.Render()`, `DrawVisibilityPolygon()`, `LightProfileMaskBuilder.BuildCone()`, `PolygonBlocker`, and `StationRoom.GetLightBlockers()`.
- Identified recurring allocations in the render loop: every frame recreated transformed blocker polygons and their vertex arrays even though StationRoom returns stable read-only blocker collections; every visibility pass also created a new mesh list and a new vertex array with `ToArray()`.
- The visibility builder still creates angle and point collections per frame. This stage deliberately avoids changing its geometry algorithm until allocation profiling and test coverage justify a larger change.

### Implemented
- Added transformed-blocker caching in `LightingRenderer` for stable `ReadOnlyCollection<PolygonBlocker>` inputs. Cache keys include source collection identity, world scale, and world offset.
- Arbitrary caller-owned mutable collections are still transformed on each call, avoiding stale geometry if a caller mutates a collection in place.
- Added a reusable vertex list and retained mesh array for visibility polygon drawing. The list is cleared and reused; the array grows only when the required mesh size exceeds its current capacity.
- Preserved ray casting, visibility polygon generation, radial falloff, render-target composition, and UI draw order.

### Verification
- Source review confirms the cache is only reused for the stable read-only collection returned by StationRoom, and transform changes invalidate the cached result.
- Source review confirms the mesh array is passed with the active vertex count, not its full retained capacity.
- Previous revision CI passed: .NET run #175 and lighting run #170, both successful on commit `4511ada6be6398cea0480544c1dc872cd31d94fc`.
- The new renderer optimization commit `57d535bd92c433387fa0bc3a517a9c9535d52c12` requires fresh CI; do not claim it passes until its own .NET and lighting runs complete.
- Native desktop MonoGame runtime and GPU profiling are unavailable here; no FPS or allocation-rate improvement is claimed as measured.

### Outstanding issues
- `LightProfileMaskBuilder.BuildCone()` still allocates sorted angle sets and visibility point lists each frame.
- The renderer's retained mesh buffer is instance-owned and assumes the existing single-threaded MonoGame draw loop.
- Actual flashlight cone, shadow silhouettes, and fullscreen composition still require visual inspection in a desktop runtime.
- Inventory, equipment interaction, item pickup, and localization remain incomplete according to earlier development notes.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Check .NET and lighting CI runs triggered by `57d535bd92c433387fa0bc3a517a9c9535d52c12`; inspect job logs and fix all failures before further optimization.
2. Inspect `LightingGeometry.cs` and `LightingGeometryTests.cs` before optimizing `BuildCone()`. Preserve deterministic angular ordering, endpoint inclusion, blocker-vertex epsilon samples, and empty output when the light origin is inside a blocker.
3. Add tests for cone boundary rays, blocker vertex visibility, and invalid blocker inputs before altering the visibility builder.
4. Only then consider replacing per-frame `SortedSet<float>` allocation with a reusable scratch buffer and deterministic sort/deduplication. Ensure scratch storage is not shared across concurrent renderers.
5. Profile the desktop build before and after any geometry-builder optimization; report measured allocations/frame and frame time rather than guessed performance.
6. Keep all changes on `TLS/gpt`; do not alter other branches.


## Stage: pooled visibility-angle buffers (2026-12-20)

### Pre-development analysis
- Re-read `TLS rules.txt` and the complete `TLS concept.txt`. The concept identifies the flashlight cone and dynamic 2D shadows as central systems, so the optimization preserves ray sampling and polygon occlusion behavior.
- Re-read the development log and inspected the active `TLS/gpt` branch, `LightingGeometry.cs`, `LightingGeometryTests.cs`, and the lighting test workflow.
- Confirmed that the previous renderer-buffer optimization was committed, but its dedicated CI runs were still executing when this stage began.
- Identified that `Build()` and `BuildCone()` allocated a tree-based `SortedSet<float>` every call to sort and deduplicate ray angles. Each inserted angle also required a tree node. Both methods also allocated a fresh point list, which remains necessary for their current public return type.

### Implemented
- Replaced per-call `SortedSet<float>` instances with temporary float arrays rented from `ArrayPool<float>.Shared`.
- Precomputed safe upper bounds from base-ray count and blocker vertex count, filled the rented arrays, sorted the populated range, and compacted exact duplicate angles in place.
- Returned pooled arrays in `finally` blocks so they are returned even if ray processing throws.
- Added a shared blocker validation/counting pass that rejects null entries and computes buffer capacity with checked arithmetic.
- Preserved normalized circular angles, signed cone-relative angles, base ray sampling, blocker vertex epsilon samples, blocker ray intersections, and the existing `IReadOnlyList<Vector2>` return contract.
- Added tests for cone endpoints across the -PI/PI angle wrap and for an origin inside a blocker.

### Verification
- Existing lighting tests cover base rays, blocker-vertex samples, cone boundaries, behind-player exclusion, blocker occlusion, and light origins inside blockers.
- Added two targeted regression tests for angle-wrap endpoints and blocked light origins.
- Source-level review confirms pooled arrays are returned in `finally` and only the populated array range is sorted.
- CI for this stage must complete before the implementation can be called build/test verified. Desktop MonoGame runtime profiling is not available here; no measured FPS or allocation-rate improvement is claimed.

### Known limitations
- The builder still allocates the returned point list because callers consume an independent `IReadOnlyList<Vector2>`; changing this requires a carefully designed ownership or destination-buffer API.
- The visibility ray loop still checks every blocker for every sample. Spatial acceleration should be considered only after representative profiling.
- Exact float equality is used for deduplication, matching the prior `SortedSet<float>` behavior; no tolerance-based merging was introduced.
- Runtime shadow silhouettes and flashlight behavior remain unverified in a desktop MonoGame session.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Check .NET CI and Lighting Tests for the current `TLS/gpt` head. Inspect logs and resolve any build/test failures before further changes.
2. Compare output equivalence for the old sorted-set and new pooled-array implementations using deterministic fixtures, especially coincident vertex angles and vertices near the circular 0/TAU seam.
3. Review `LightingRenderer.Render()` call patterns to determine whether an explicit reusable output-buffer API would remove the remaining point-list allocations without exposing mutable shared state.
4. Add allocation benchmarks for representative station-room blocker counts before considering spatial indexing or ray-loop changes.
5. Keep all changes on `TLS/gpt`; preserve the concept's cone flashlight and dynamic shadow behavior.


## Stage: transactional equipment transfers (2026-12-20)

### Analysis
- Confirmed the active branch is `TLS/gpt` and read `TLS rules.txt`, `TLS concept.txt`, and the existing development log.
- Inspected `PlayerSurvivalAndInventory.cs`, `PlayerSurvivalAndInventoryTests.cs`, `RoomObject.cs`, `RoomDefinition.cs`, `RoomDataLoader.cs`, `StationRoom.cs`, `StationInteractionSystem.cs`, and the relevant `GameTLS.Update()` / `Draw()` paths.
- The inventory already supports five carried slots, a dedicated flashlight, and five typed equipment slots. Existing equip logic only assigned an enum to a slot and did not move the corresponding item from the carried inventory.
- A direct unequip operation could otherwise lose gear when the carried inventory is full. Equipment effects are not defined yet, so this stage limits itself to safe item transfer and compatibility.

### Implemented
- Added `PlayerInventory.TryEquipFromCarried`: validates the carried index, requires a single equipment item, checks slot compatibility, and atomically swaps currently equipped gear back into the same carried slot.
- Added `PlayerInventory.TryUnequipToCarried`: moves equipped gear to the first empty carried slot and leaves equipment unchanged if inventory capacity is exhausted.
- Centralized equipment-slot compatibility in one helper used by both direct equipment assignment and transfer validation.
- Added tests for successful gear swap, incompatible gear, stacked gear rejection, and full-inventory unequip refusal followed by successful transfer when a slot becomes free.

### Verification
- Source-level review completed for the modified methods and test cases.
- Automated .NET build and tests have not yet run. GitHub Actions must verify the new commit before this stage is considered build/test passed.
- Desktop MonoGame runtime inspection remains unavailable.

### Outstanding issues
- Room item definitions, rendering, pickup, and inventory-capacity feedback are not yet integrated.
- The inventory currently has five carried slots plus the dedicated flashlight. The concept's eight-slot capacity still needs a deliberate migration that preserves save-file compatibility.
- Equipment stat effects remain undefined in the concept and are intentionally not invented.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Check .NET and lighting workflow results for this commit and inspect failed job logs.
2. Add an explicit item identifier to room-object JSON definitions and validate it against supported inventory item kinds.
3. Add non-blocking, visible world-item objects to `StationRoom`, with safe removal after successful pickup.
4. Extend `StationInteractionSystem` to pick up items into `PlayerInventory`; on full inventory, preserve the world item and show a clear message.
5. Add tests for valid/invalid item definitions, pickup success, repeated pickup prevention, and inventory overflow.
6. Integrate equipment transfer controls into the inventory overlay only after its layout and selection model are inspected; preserve save serialization and compatibility.
7. Keep every change on `TLS/gpt` and update this log after verified work.


## World item interaction port (2026-12-20)

- Ported the world-item pickup mechanics from `feature/world-item-interactions` into the existing `TLS/gpt` survival and inventory architecture; the branch was not merged wholesale because its inventory model is incompatible.
- Added typed room item definitions with stable room/object identifiers, loader validation, in-world rendering, and E-key pickup interactions.
- Pickups now use the existing `PlayerInventory`. A pickup is removed from the room only after the inventory accepts it; full inventory and duplicate pickup identifiers leave the world state unchanged.
- Added five sample pickups across the station rooms: Battery, Food, MedicalKit, Fuse, and Tape.
- Added persistent collected-pickup identifiers to save format `TLS_SAVE_4`; loading remains compatible with `TLS_SAVE_1`, `TLS_SAVE_2`, and `TLS_SAVE_3`. Loaded pickup IDs are checked against the current map before applying the snapshot.
- Equipment items are now permitted in carried inventory so the existing transactional equip/unequip operations can actually be used. Flashlight remains in its dedicated slot.
- Added pickup state tests and updated lighting integration object counts for the five new room objects.
- CI observations during this port: the game Release build succeeded with 0 warnings and 0 errors. The first test run exposed outdated room object-count assertions and two pre-existing inventory test/implementation inconsistencies; these were corrected in subsequent commits. A fresh CI run is still required to confirm the final head.


## Stage: complete player sprite replacement and original TLS soundtrack (2026-12-20)

### Pre-development analysis
- Confirmed the active branch is `TLS/gpt` and inspected the current branch source, content manifest, player factory, game startup/audio flow, settings volume handling, and development log.
- Confirmed `GameTLS` loaded `Textures/PlayerAtlas` and `Songs/Alone` through the content pipeline.
- Confirmed the existing `MainMenuMusic` was a separate mono procedural menu cue, while gameplay used the imported MP3. Replacing only the menu cue would have left the requested track in gameplay.
- Confirmed the player renderer expects a source rectangle at (1,0) sized 22x64. The replacement keeps that frame contract while generating a new 24x64 survivor sprite.
- Preserved the JSON-driven station, movement/collision API, flashlight-facing vector, lighting pipeline, save format, and room interactions.

### Implemented
- Replaced all gameplay and menu playback of the imported `Songs/Alone` asset with the original procedural TLS ambient score. The new 40-second stereo PCM composition uses a slow D-minor progression, sparse signal motif, subtle deterministic radio static, low-frequency ambience, and a soft loop-boundary fade.
- Added pause/resume and disposal-safe state handling to the procedural music system. Master volume and progression-driven mix levels continue to scale the score.
- Removed the `Songs/Alone.mp3` and `Textures/PlayerAtlas.png` content-pipeline entries and replaced the player texture load with a runtime-generated original pixel-art survivor.
- Added `PlayerTextureFactory` with a new hooded field-survivor silhouette, weatherproof coat, mask, radio pack, gloves, boots, and restrained amber details. The existing 22x64 source-frame contract is preserved.
- Deleted the retired MP3 and player atlas binary assets from the repository after removing their content manifest entries.
- Removed a duplicated master-volume assignment found during post-change review.
- Added `PlayerTextureFactoryTests` for generated dimensions, transparent margins, source-frame bounds, and palette variety.

### Verification
- Source-level review confirms the game no longer loads or references `Songs/Alone` or `Textures/PlayerAtlas`; both retired binary files have been deleted from `TLS/gpt`.
- GitHub Actions was triggered for the feature commits. At the time of this log update, the .NET CI and lighting workflow runs for the player/soundtrack stage were in progress; their final conclusions must be checked before claiming build/test success.
- The new sprite tests have been added but are not considered passed until the .NET workflow completes successfully.
- Native MonoGame runtime and audio playback inspection are unavailable in the connected GitHub environment. Do not claim visual or perceptual audio validation until the game is launched and inspected on a supported desktop runtime.

### Outstanding issues
- Check both CI workflows after the final source/test/log commit and fix any failures.
- Listen to the score across multiple loop boundaries and check for audible clicks, level jumps, and mix balance.
- Inspect the new player sprite at native pixel scale and during movement; the current art is a single static frame, not a multi-frame walk animation.
- Confirm the existing horizontal flip and collision frame remain visually aligned in all station rooms.
- The title music class is still named `MainMenuMusic` although it now supplies the shared ambient game score; consider a neutral rename only if all call sites and tests are updated together.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Verify the active branch remains `TLS/gpt`; do not modify other branches.
2. Check .NET CI and lighting workflow results for the latest branch head. Inspect failed job logs and fix regressions before proceeding.
3. Review `PlayerTextureFactory.cs`, `Player.cs`, and `AnimatedCollisionObject` rendering/animation behavior. Add multi-frame movement animation only after the actual source-rectangle and timing contract is confirmed.
4. Run the desktop game and inspect the new survivor sprite at native scale, horizontal flipping, room occlusion, flashlight illumination, and HUD overlap.
5. Listen to the new stereo score through at least three loop boundaries, then adjust fade and mix only from actual listening evidence.
6. Preserve the original game progression, radio audio cues, save compatibility, and post-lighting UI render order.


## Stage: reconcile inventory CI regression (2026-12-20)

### Pre-development analysis
- Read the project rules and confirmed that all work must remain on `TLS/gpt`.
- Inspected `Project1/Systems/PlayerSurvivalAndInventory.cs`, `Project1.Tests/PlayerSurvivalAndInventoryTests.cs`, relevant game save/load call sites, and the latest development log.
- The failing assertion was `Assert.False(inventory.TryAdd(InventoryItemKind.Jacket))`.
- Confirmed this expectation contradicted the documented and implemented gameplay contract: equipment is first carried in the five general slots, then moved transactionally into an equipment slot using `TryEquipFromCarried`. The same test suite already relies on `TryAdd(Jacket)` for this flow.
- Confirmed that `TrySetCarried` is also used by save restoration, so equipment must remain valid in carried slots for save compatibility.

### Implemented
- Corrected the contradictory test rather than blocking a valid gameplay mechanic.
- Renamed the test to `Inventory_RejectsDedicatedFlashlightButAllowsCarriedEquipment`.
- The test now verifies that Flashlight remains restricted to its dedicated slot, while Jacket and Boots can be carried and explicitly equipped into compatible slots.
- Updated the inventory XML documentation to describe the actual carried-then-equipped lifecycle.
- Removed the unused private `IsEquipmentItem` helper, which was not part of the active validation path and incorrectly suggested that carried equipment should be rejected.

### Testing
- Source-level verification confirms the revised test matches the existing `TryEquipFromCarried` implementation and save/load use of `TrySetCarried`.
- The supplied CI output identified the contradiction; a fresh Release test run is required to verify the revised suite.
- No test pass is claimed until the new GitHub Actions run completes.

### Outstanding issues
- Verify the Release .NET workflow and lighting workflow after this commit.
- Inspect any further failures rather than weakening assertions without checking the intended gameplay contract.
- Desktop gameplay verification remains separate from automated inventory tests.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Confirm the current branch remains `TLS/gpt`; do not modify any other branch.
2. Check the .NET CI workflow triggered by this inventory test correction.
3. If CI fails, inspect the exact failing assertion and compare it with the inventory contract before changing code.
4. Verify all inventory cases: dedicated flashlight restriction, carried equipment, compatible/incompatible equip, occupied-slot swap, unequip with full inventory, save/load restoration, stack overflow, and invalid enum values.
5. Run `dotnet test Project1.Tests/TLS.Tests.csproj --configuration Release --no-restore` in CI and require a successful exit code.
6. Preserve the rule that equipment may be carried before equipping, while the flashlight remains dedicated.


## Stage: starvation timing correction (2026-12-20)

### Analysis
- Re-read the project rules and inspected the survival/inventory system and its tests on `TLS/gpt`.
- Found a frame-duration edge case in `PlayerSurvivalState.Update()`: if hunger reached zero partway through a long update, the previous implementation applied starvation damage for the entire frame instead of only the time spent at zero hunger.
- This made starvation damage depend on update-frame size and could cause excessive damage during a frame that merely crossed the depletion boundary.

### Implemented
- Calculate the exact time remaining until hunger depletion using the configured hunger drain rate.
- Apply starvation damage only to the portion of elapsed time after depletion.
- Preserve existing behavior when hunger is already zero, and preserve input validation and health clamping.
- Added regression tests for a frame that crosses the depletion boundary and for the exact depletion boundary, where no starvation damage should yet occur.

### Verification
- Source and regression tests committed on `TLS/gpt`:
  - `9a21ca0f128a83c24123ce0b82cde510e3bb2950` — survival timing correction.
  - `81dd7184196ed0b20d81142ad0485591873f1348` — starvation boundary regression tests.
- GitHub Actions must complete on the latest branch head before this change is considered build/test verified.
- Native MonoGame runtime is not available through the connected GitHub environment; this state-system fix is covered by deterministic unit tests rather than visual runtime checks.

### Next instructions
1. Confirm both .NET CI and lighting workflows complete successfully for the latest `TLS/gpt` head.
2. If either workflow fails, inspect the exact job output and fix the root cause.
3. Continue reviewing save/load and inventory edge cases, preserving TLS_SAVE_1 through TLS_SAVE_4 compatibility.
4. Keep all changes on `TLS/gpt`; do not modify other branches.


## Stage: unobstructed gameplay HUD and equipment hotbar (2026-12-20)

### Pre-development analysis
- Confirmed the active branch is `TLS/gpt`; all changes in this stage were committed directly to that branch.
- Inspected `GameTLS.Update()`, `GameTLS.Draw()`, `GetGameViewport()`, `GameHud.cs`, `PlayerSurvivalAndInventory.cs`, `PauseMenu.cs`, and the existing save/load integration.
- The prior HUD drew a 48-pixel full-width opaque bottom strip and a large inventory panel covering a substantial part of the playable scene. The inventory panel also duplicated equipment information.
- The inventory model already had a dedicated flashlight item and five carried slots, but the HUD exposed the flashlight in a separate panel rather than a consistent numbered quick-access bar.
- The existing H key opened the pause menu, conflicting with the requested equipment shortcut.

### Implemented
- Replaced the full-width bottom inventory/message panel with a compact six-slot hotbar positioned at the bottom center.
- Reserved the hotbar region in the gameplay viewport so the persistent quickbar does not cover the world play area.
- Added numeric selection for slots 1-6, including both the top number row and numeric keypad.
- Kept the flashlight as the first dedicated inventory slot and gave it its own item icon. Existing T toggle behavior remains available; Enter uses a selected carried consumable where applicable.
- Added `InventoryIconFactory.cs`, which creates a separate pixel texture for every supported inventory item kind. Each item uses a distinct silhouette and palette.
- Moved the equipment summary to a compact overlay opened with H. The equipment overlay shows the five equipment categories and their equipped item icons.
- Moved pause-menu access to Escape and updated the pause-menu control hints.
- Kept radio tuning information in a separate shallow strip above the hotbar rather than replacing or expanding the bottom gameplay interface.
- Disposed the generated item textures with the HUD to avoid retaining GPU resources after game shutdown.

### Verification
- Changes were pushed as sequential commits on `TLS/gpt`, including:
  - `a565c57cd6a186e2725f68e9bd7221e3872f44d6` — unique inventory item textures.
  - `872a94b77a18fd55a75c3706ca3b7718d3112af` — compact hotbar HUD.
  - `ea7b1e23cd651451494dda136629b650339ba06f` — numeric selection and equipment hotkey integration.
  - `706f3a5e174783543cd1f7f670f0df7d15852797` — corrected Escape pause handling and HUD resource disposal.
  - `37289084d3b3c057e20038793650efc583fed919` — equipment overlay state wiring.
  - `bd856d7bfda12ea5495b79b13e793b7289c7854b` — final Escape pause and selected-slot item-use handling.
- GitHub Actions runs `50641508594` (.NET CI) and `50641508498` (lighting geometry/rendering tests) were still in progress at the time of this log update. Do not claim successful build or test completion until both finish.
- The desktop MonoGame window has not been launched in this environment. Actual visual layout, readability at different resolutions, and runtime keyboard behavior remain unverified.

### Known limitations
- Inventory icon textures are generated procedurally at runtime rather than loaded from authored sprite assets. Each item has an individual texture and silhouette, but the art can be replaced with hand-authored pixel sprites later.
- The equipment panel is informational in this stage; existing inventory equipment APIs remain available, but the overlay does not yet implement drag/drop or equip/unequip controls.
- The game has not undergone visual runtime inspection. Verify that the quickbar and equipment overlay do not collide with messages or radio tuning content at supported window sizes.
- The legacy `_inventoryOpen` field remains in `GameTLS` as unused compatibility state and can be removed in a later cleanup after checking all references.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Re-read this log and confirm the branch head remains `TLS/gpt`.
2. Inspect GitHub Actions runs `50641508594` and `50641508498`; fix any build or test failure using the actual job output.
3. Inspect `GameTLS.cs`, `GameHud.cs`, `InventoryIconFactory.cs`, and `PauseMenu.cs` against the current branch head.
4. Verify hotbar indices 1-6 map to flashlight plus the five carried inventory slots; verify both number row and numpad selection.
5. Verify Enter uses only valid selected consumables, T toggles the flashlight, H opens/closes equipment, and Escape opens/closes pause.
6. Run Release solution build and both test suites in CI. Do not infer visual correctness from CI.
7. If a desktop runtime becomes available, inspect the scene at 960x540 and other supported viewport sizes. Check that no persistent HUD panel obscures the lower half of the game world and that equipment UI is only visible on H.
8. Preserve the existing save schema and dedicated flashlight inventory semantics. Do not change other branches.


### CI correction after the first HUD integration attempt
- Inspected the failed GitHub Actions build logs rather than treating the initial failure as a test-only issue.
- The compiler identified literal escaped newline sequences accidentally written into `GameTLS.cs` and `PauseMenu.cs`. These produced CS1056 and follow-on syntax errors.
- Replaced the literal sequences with real source line breaks and removed a duplicated HUD disposal call.
- Correction commits:
  - `7ed9c95a3a60bbd8523b30b75e41f040694f034c`
  - `ee5fd6387e50fca36f2035470195cb3c19e2f142`
  - `6cd54a6c6a43fb1b9a2b572eeb964fff2a680e41`
- New CI runs were queued for the corrected branch head. Build and test success remains pending.


### Final cleanup
- Updated the pause-menu controls layout so all key-binding rows remain inside the panel.
- Removed the obsolete `_inventoryOpen` state and an unreachable duplicate Escape-pause branch from `GameTLS.Update()`.
- Added commits `5ea18df48ac7ccc9e33eb5d31b40dda39e6b8b17` and `a0b355d13d9b6062b8184040124c8f8b33348aea`.
- The current branch head at this update is `a0b355d13d9b6062b8184040124c8f8b33348aea`. CI runs for earlier corrected heads are still running; the newest head's .NET and lighting workflows are queued. No successful build/test claim is made yet.
- The obsolete inventory state noted above has now been removed. The equipment overlay remains a read-only status panel; interaction for equipping and unequipping items is a separate future task.


## Stage: original ambient soundtrack replacement (2026-12-20)

### Pre-development analysis
- Re-read `TLS rules.txt`, the supplied technical requirements document, and `TLS concept.txt`.
- Confirmed the game is a MonoGame 2D atmospheric survival/puzzle experience. Its audio direction calls for environmental atmosphere and radio texture rather than a conventional action-game song.
- Checked branch `TLS/gpt`, recent development history, `GameTLS.cs`, `Systems/MainMenuMusic.cs`, `Content/Content.mgcb`, and the complete content tree.
- Found that the old tracker asset was stored as `Project1/Content/Songs/Alone.mmpz` (not `.mpz`) with a matching backup. Neither file was referenced by the content build configuration or runtime code.
- Confirmed the game already routes menu/gameplay music through `MainMenuMusic`, which synthesizes PCM at runtime and wraps it in a MonoGame `SoundEffect`. This avoids adding an external audio library or shipping a large binary audio file.

### Implemented
- Replaced the previous procedural composition in `Project1/Systems/MainMenuMusic.cs` with a newly composed 48-second ambient loop.
- New score uses a distinct E-minor harmonic palette, suspended chord movement, a sparse high-register signal motif, soft low pulse, filtered shortwave-like texture, subtle stereo drift, and gentle loop fades.
- Kept the existing `MainMenuMusic` public API unchanged (`Play`, `Pause`, `Resume`, `Stop`, `SetVolume`, `Dispose`) so menu, pause, progression, and settings integration remain compatible.
- Deleted the obsolete `Project1/Content/Songs/Alone.mmpz` asset and its `.bak` copy. No remaining runtime or content-pipeline reference to the removed tracker asset was found during inspection.

### Verification
- Source inspection confirms the replacement uses only MonoGame's existing `SoundEffect` API and existing project dependencies.
- GitHub Actions builds and tests are triggered by the commits. Their completion must be checked before claiming build/test success.
- Audio has not been listened to in a running desktop build in this environment. Musical balance, perceived loudness, and seamless loop transition remain subject to runtime listening checks.

### Known limitations
- The new music is generated procedurally when `MainMenuMusic` is constructed; it is not supplied as a standalone WAV/MP3 file.
- The current system uses the same soundtrack instance for menu and gameplay contexts. This stage replaces the theme globally but does not introduce separate region-specific tracks or adaptive music layers.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Confirm the branch remains `TLS/gpt` and inspect the latest Actions runs for the current head.
2. Build the Release solution and run both gameplay/save tests and lighting integration tests.
3. Inspect `MainMenuMusic.cs` for allocation/performance issues; preserve the existing lifecycle and volume API.
4. If desktop audio output is available, listen to multiple loop cycles and check the 48-second boundary for clicks, abrupt level changes, or obvious harmonic discontinuity.
5. Verify pause/resume, settings volume changes, new-game flow, continue flow, and disposal still behave correctly.
6. Do not restore the removed `Alone.mmpz` or its backup. Keep all work on `TLS/gpt`.


### Composition refinement
- Extended the new five-note signal motif across all three 16-second phrases of the 48-second arrangement, rather than leaving the latter half as pads only.
- Latest soundtrack refinement commit: `4f33a3d3871fd9acfdc92916e7a4a177a4d2f3f1`.
- Verify the newest CI runs for this head before marking the stage build-verified.


## Stage: separate original menu and prologue soundtracks plus title-screen visual polish (2026-12-20)

### Pre-development analysis
- Re-read the complete project rules and game concept; checked the current development log and the actual TLS/gpt repository head.
- Inspected MainMenuMusic.cs, CinematicAudioSystem.cs, IntroCutscene.cs, MainMenuScreen.cs, GameTLS.cs, MonoGame project configuration, and lighting renderer.
- Existing title music was a single 48-second procedural ambient loop shared by menu and gameplay. The 26-second intro had short sound-design cues but no composed music.
- The title screen used a pixel-art skyline and radio tower, but had limited depth and minimal framing around menu text. Existing controls and localization must remain intact.

### Implemented
- Replaced the title score with an original 60-second D-minor ambient composition: restrained low pulse, evolving suspended harmony, sparse high-register signal phrase, filtered radio texture, stereo drift, and loop fades. MainMenuMusic lifecycle and public API remain unchanged.
- Added Systems/CutsceneMusic.cs with a distinct original 26-second one-shot score. Its arrangement rises through sustained tones and dissonant signal intervals, then falls into a quiet final carrier tone.
- Integrated the cutscene score into IntroCutscene. It starts with the prologue and stops on completion or skip; existing timed cinematic sound effects remain separate and are disposed correctly.
- Improved the title screen with layered horizon haze, a beacon focal point, subtle scanlines, a framed translucent text area, and a title shadow. Preserved menu navigation and localization.
- Corrected the displayed menu-loop duration from 32 seconds to 60 seconds.

### Verification
- Source changes were reviewed for API compatibility and lifecycle behavior. New audio uses only MonoGame SoundEffect and existing dependencies.
- Build, automated tests, and listening checks have not yet been run. Desktop audio balance and visual presentation still require runtime verification.

### Known limitations
- Both scores are generated procedurally at startup; they are not standalone WAV files.
- Gameplay continues to use the existing shared MainMenuMusic instance. This stage adds a dedicated intro score, not a complete adaptive gameplay soundtrack system.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Confirm the branch remains TLS/gpt and inspect CI for this exact head.
2. Run dotnet build Project1/TLS.csproj --configuration Release and the existing test projects.
3. Launch the desktop game where possible. Listen to the 60-second menu loop across its boundary; verify volume, pause, and resume. Listen to the full 26-second prologue score with all timed cues.
4. Inspect the title screen at 960x540 and a wide viewport; check panel bounds, localization, option visibility, and beacon layering.
5. Fix any automated or runtime failure before considering this stage verified.
6. Preserve all changes on TLS/gpt only.


## Stage: inventory interaction key and expanded pause interface (2026-12-20)

### Pre-development analysis
- Confirmed work is restricted to branch `TLS/gpt`; inspected the current branch head and recent commits.
- Reviewed `GameTLS.cs`, `PauseMenu.cs`, `GameHud.cs`, `PlayerSurvivalAndInventory.cs`, `FlashlightSystem.cs`, the main menu, and existing flashlight/inventory tests.
- The old pause menu used a 500x310 panel with overlapping status/control rows and no content scrolling. It had no route back to the title screen.
- The hotbar maps slot 1 to the dedicated flashlight and slots 2-6 to the five carried inventory slots. The previous T handler always toggled the flashlight, regardless of selection.
- Existing consumable logic supports food and medical kits; batteries were inventory items but had no recharge operation.

### Implemented
- Replaced the compact pause panel with a larger responsive 800x470 panel (bounded by the viewport), five sections (Status, Controls, Inventory, Field Notes, Settings), a consistent row layout, and mouse-wheel scrolling.
- Added pause-menu Save, Load, Main Menu, and Resume buttons. Save and Load route through the existing checkpoint system; Main Menu returns to the title screen and resumes title music.
- Rebound T to the selected hotbar item:
  - Slot 1 toggles the flashlight.
  - Food and medical kits use the existing validated consumable system.
  - Batteries recharge the flashlight by 35 percentage points, clamp at 100%, and consume one battery only when recharge is possible.
  - Unsupported items report that they need a nearby world interaction with E.
- Updated the hotbar hint and added automated tests for flashlight recharge and invalid recharge amounts.
- Updated files: `Project1/UI/PauseMenu.cs`, `Project1/GameTLS.cs`, `Project1/UI/GameHud.cs`, `Project1/Systems/FlashlightSystem.cs`, and `Tests/TLS.Tests/Gameplay/FlashlightSystemTests.cs`.

### Verification
- Source-level integration and call-site inspection completed.
- GitHub Actions was triggered by the commits. The latest .NET and lighting workflows were still running at the time of this log update; no passing build/test claim is made.
- Interactive desktop rendering and mouse-wheel behavior have not been visually verified in a running game.

### Known limitations
- Key, fuse, tape, and equipment items do not yet have item-specific contextual T actions; they display a message directing the player to use E on nearby world objects.
- Pause Settings currently reports display/audio values; changing those settings remains in the main-menu settings screen.
- Runtime visual verification is still required for layout at non-default viewport sizes and wheel scrolling.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Confirm the active branch is still `TLS/gpt` and inspect the latest .NET and lighting Actions runs for the current branch head.
2. Fix any build/test failures using the actual CI logs, then rerun affected workflows.
3. Inspect `PauseMenu.cs` at 960x540 and a smaller supported viewport. Verify all five tabs, footer buttons, text bounds, and mouse-wheel scrolling.
4. Verify Save and Load buttons use the existing checkpoint flow and that returning to Main Menu restores title music and hides the gameplay cursor state correctly.
5. Verify T behavior for flashlight, food, medical kit, battery, empty slots, and unsupported items. Confirm a failed use never consumes an item.
6. Consider adding contextual interactions for fuse/key/tape only after inspecting the existing station interaction API and preserving E's world-interaction behavior.
7. Keep all changes on `TLS/gpt`; do not modify other branches.


### CI follow-up
- The .NET workflow for an intermediate commit reported a missing argument in the pause-menu draw call; this was corrected in the subsequent `GameTLS.cs` integration commit.
- The same workflow exposed a pre-existing ambiguous MonoGame `Color` overload in `MainMenuScreen.cs`. Replaced the mixed integer/byte alpha arguments with an all-integer overload call.
- Latest branch commit after the correction: `33c2a64f561e8fce97ec4938a09eabe6011aac4f`.
- Fresh .NET and lighting workflows for that exact commit are queued. Their results must be checked before reporting a verified build.


## Stage: fullscreen back-buffer sizing fix (2026-12-20)

### Pre-development analysis
- Confirmed the active development branch is `TLS/gpt`; no other branch was modified.
- Inspected `Project1/GameTLS.cs`, `Project1/Graphics/LightingRenderer.cs`, `Project1/UI/PauseMenu.cs`, `Project1/UI/GameHud.cs`, and `Project1/Systems/GameSettings.cs`.
- The game initialized a fixed 960x540 back buffer and only toggled `IsFullScreen`. The fullscreen transition did not select the monitor's current display resolution, so the game could retain a smaller back buffer in fullscreen and leave a large unused/incorrectly scaled screen region.
- The lighting render targets are recreated after display changes, so the fix must preserve that lifecycle.

### Implemented
- Added `ApplyDisplaySettings(bool fullscreen)` in `Project1/GameTLS.cs`.
- Fullscreen now uses `GraphicsAdapter.DefaultAdapter.CurrentDisplayMode` dimensions.
- Windowed mode explicitly restores the existing 960x540 dimensions.
- Both startup settings application and runtime display-mode changes use the same method.
- `GraphicsDeviceManager.ApplyChanges()` is followed by `RecreateLightingRenderer()`, ensuring render targets match the active back buffer.
- No gameplay, HUD, pause-menu, or lighting composition behavior was otherwise changed.

### Verification
- Reviewed the updated call sites and confirmed the fullscreen startup path and settings-toggle path both use the shared display-settings method.
- The prior branch head had passing .NET and lighting CI runs, but those runs predate this fix and do not verify this commit.
- A local build, desktop runtime visual check, and post-change CI result have not yet been observed in this environment. Do not mark the fix runtime-verified until CI and a fullscreen/windowed launch check pass.

### Git status
- Branch: `TLS/gpt`.
- Fix commit: `3543a93b9721d5100ef84847c5cf5714bc586680`.
- The code change was written directly to the permitted branch. This log update is being committed separately.

### Outstanding issues
- Actual fullscreen presentation still needs a desktop runtime check on the target platform.
- The current implementation selects the primary adapter's current display mode; multi-monitor selection is not exposed by the existing settings UI.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Confirm the branch is still `TLS/gpt` and inspect CI runs for the latest branch head.
2. Run the Release build and all automated tests.
3. Launch the game in windowed mode and confirm the client area remains 960x540.
4. Toggle fullscreen from the title-screen Display setting and verify the back buffer fills the display without a blank strip, clipped scene, or half-screen overlay.
5. Toggle back to windowed mode and verify the original dimensions and lighting target alignment are restored.
6. If the desktop backend reports a different viewport after `ApplyChanges()`, inspect the actual viewport dimensions and adjust only the display-settings method.
7. Keep all work on `TLS/gpt`.


## Stage: audio balance, radio starting point, and bunker room expansion (2026-12-20)

### Implemented
- Increased the title-theme output scaling in `MainMenuMusic.SetVolume` and raised the radio music profile level from 0.07 to 0.28.
- Changed the radio receiver's initial frequency from 80.0 MHz to 90.0 MHz. Updated radio unit tests to reflect the new starting point and the shortened path to the 97.3 MHz signal.
- Added three data-driven bunker rooms: Storage, Computer, and Growroom. Their room metadata explicitly marks them NOT IMPLEMENTED; they contain only basic room boundaries and door placeholders, with no storage, computing, or food-growing mechanics.
- Added corridor doors and reciprocal return doors for the new rooms.
- Removed the existing generic decorative blocks from the station object data to reduce scattered, arbitrary clutter while preserving functional interactables and doors.

### Verification
- GitHub Actions .NET CI run 50645297674 was queued after the implementation commit. Its result must be checked before claiming build/test success.
- Corrected two radio test expectations after reviewing the changed 90.0 MHz starting point. The full CI result is still pending.
- No local MonoGame launch or visual/audio listening test was available. Increased volume values are code-level changes, not a subjective loudness validation.

### Outstanding issues
- User-facing gameplay strings are still primarily English. The menu has language selection, but the in-game HUD, pause interface, interaction prompts, and many messages are not yet fully localized. This remains unfinished and must not be described as complete.
- Visual polish is limited to removing the generic decorative blocks and adding room placeholders; no comprehensive visual redesign has been performed.
- The three new rooms intentionally have no gameplay mechanics and remain placeholders.

### Next execution instructions
1. Check CI run 50645297674 and fix any failures before proceeding.
2. Inspect `GameSettings.cs`, `GameHud.cs`, `PauseMenu.cs`, `StationInteractionSystem.cs`, `RoomObject.cs`, and `MainMenuScreen.cs` to design one consistent Ukrainian/English localization path.
3. Localize all player-facing HUD labels, pause tabs and controls, interaction prompts, room names, radio descriptions, and gameplay messages using the selected language setting; preserve English as the alternate language.
4. Improve station room art with deliberate, room-specific environment dressing rather than randomly placed generic rectangles. Preserve collision and light-blocker metadata.
5. Add tests for room-map references, door targets, localization selection, and radio starting frequency.
6. Run the full .NET build and test suite; launch the game for visual and audio checks when a supported runtime is available.

## Stage: investigation journal and CI regression repair (2026-12-20)

### Pre-development analysis
- Re-read the project rules, game concept, and technical requirements document.
- Confirmed the permitted branch is TLS/gpt and inspected the current branch head, MonoGame project, GameTLS input/render flow, GameHud, station progression, radio, save system, room data, and test projects.
- Existing gameplay already includes flashlight, radio tuning, generator power, survival, inventory, data-driven rooms, checkpoint saves, and a pause/equipment interface. Those systems were not duplicated.
- Inspected the latest .NET and lighting CI failures. The game compiled and all 104 gameplay/save tests passed, but the lighting integration suite had seven stale assertions after intentional removal of generic decorations and addition of three room placeholders/door links. The failures were test expectations, not lighting renderer failures.

### Implemented
- Added Systems/InvestigationJournal.cs, an append-only field-notes system with stable entry IDs, validation, a 128-entry cap, JSON persistence, atomic temp-file replacement, and safe handling of malformed or unsupported journal data.
- Integrated the journal into GameTLS: the opening mystery, generator restoration, terminal discovery, radio signal lock, and newly visited rooms are recorded automatically.
- Added the J key journal overlay. It pauses gameplay while open and shows the latest five discoveries without obscuring normal play when closed.
- Added journal tests for trimming, duplicate rejection, required fields, persistence round-trip, corrupt-file recovery, and invalid paths.
- Updated the lighting integration tests to reflect the current station object counts and door graph. Replaced a stale dependency on removed decorative geometry with a focused test that verifies movement collision remains independent from light blocking.

### Verification
- Source-level review completed for the new journal and its GameTLS/GameHud integration.
- GitHub Actions will be used for the Release build and both test suites after the commit. No successful build or test claim should be made until those workflows complete.
- Desktop runtime inspection of the journal panel and persistence across relaunch remains unavailable in this environment.

### Known limitations
- Journal entries are stored independently from checkpoint saves so loading an older checkpoint does not erase discoveries. The journal is shared across save slots because the game currently has one checkpoint file.
- The panel displays the five most recent entries; older entries remain stored but do not yet have paging or filtering controls.
- Journal copy is currently English, consistent with the current in-game interaction text. Localization should be integrated through the existing language setting in a separate stage.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Confirm the branch remains TLS/gpt and inspect the newest .NET and lighting workflow runs for this exact commit.
2. Fix any compiler/test failures using the actual CI logs, then rerun both workflows.
3. Verify journal persistence by adding entries, restarting the game, and checking that IDs prevent duplicates.
4. Inspect the journal overlay at 960x540 and fullscreen. Confirm panel bounds, readable text, key handling, and that movement/time stop while the journal is open.
5. Verify generator, terminal, radio, and room-transition entries are each recorded once and that journal save failures do not interrupt gameplay.
6. Keep all work on TLS/gpt; do not modify any other branch.


## Stage: character readability, room identity, and interface contrast (2026-12-20)

### Analysis
- Read the full TLS rules and game concept, plus the technical requirements document.
- Confirmed the game uses a 640x360 world presented at 1.5x, a runtime-generated 24x64 player texture, JSON room object data, and separate title/cutscene UI rendering.
- The player already tracks normalized facing and the flashlight cone follows it. The sprite itself did not communicate vertical facing, so a directional visor marker is added independently of movement and lighting.
- Latest CI logs show the Release build and Project1.Tests passed (112 tests), but the second test project failed because the corridor object count assertion expected 10 while the actual data contained 12.

### Implemented
- Added a directional visor marker to the player, positioned according to the current facing direction, and added cardinal-direction placement tests.
- Reworked the title menu text plate into a nearly opaque dark panel to improve foreground/background contrast.
- Added dark upper and lower-third plates to the intro cutscene and increased header/skip prompt contrast.
- Rebuilt the starting Station Entrance as a dormitory/bedroom using bed, nightstand, locker, and desk-shaped decoration objects. Furniture blocks movement but does not automatically block light.
- Removed the misplaced food pickup from Main Corridor. Other progression-relevant resources remain.
- Updated stale room-object count expectations; the Main Corridor now has 11 objects after its misplaced pickup was removed.

### Verification and next stage
- CI must confirm the build and both test projects after this commit.
- Desktop visual inspection remains required for player marker, bedroom composition, title menu, and cutscene. No runtime visual verification is claimed.
- The player still needs full four-direction sprite animation.
- Day/date progression is not implemented yet. Next inspect save schema and gameplay timing, then add a persisted in-game calendar driven by game time rather than real-world clock.
- Continue dressing radio, generator, and control rooms; review remaining pickups for intentional placement; redesign remaining room compositions.


## Stage: character readability, room identity, and interface contrast (2026-12-20)

### Analysis
- Read the full TLS rules and game concept, plus the technical requirements document.
- Confirmed the game uses a 640x360 world presented at 1.5x, a runtime-generated 24x64 player texture, JSON room object data, and separate title/cutscene UI rendering.
- The player already tracks normalized facing and the flashlight cone follows it. The sprite itself did not communicate vertical facing, so a directional visor marker is added independently of movement and lighting.
- Latest CI logs showed the Release build and Project1.Tests passed (112 tests), but the second test project failed because the corridor object count assertion expected 10 while the actual data contained 12.

### Implemented
- Added a directional visor marker to the player, positioned according to the current facing direction, and added cardinal-direction placement tests.
- Reworked the title menu text plate into a nearly opaque dark panel to improve foreground/background contrast.
- Added dark upper and lower-third plates to the intro cutscene and increased header/skip prompt contrast.
- Rebuilt the starting Station Entrance as a dormitory/bedroom using bed, nightstand, locker, and desk-shaped decoration objects. Furniture blocks movement but does not automatically block light.
- Removed the misplaced food pickup from Main Corridor. Other progression-relevant resources remain.
- The corridor object count is now 11 after removing the misplaced pickup.

### Verification and next stage
- CI must confirm the build and both test projects after this commit.
- Desktop visual inspection remains required for player marker, bedroom composition, title menu, and cutscene. No runtime visual verification is claimed.
- The player still needs full four-direction sprite animation.
- Day/date progression is not implemented yet. Next inspect save schema and gameplay timing, then add a persisted in-game calendar driven by game time rather than real-world clock.
- Continue dressing radio, generator, and control rooms; review remaining pickups for intentional placement; redesign remaining room compositions.


## Stage: persistent in-game calendar (2026-12-20)

### Implemented
- Added InGameCalendar with a fictional opening date of 04 October 1998 at 02:17.
- One real second advances twelve in-game seconds, making a complete in-game day two hours of active gameplay.
- The calendar advances only in the active gameplay update path, not while the intro, title menu, or pause menu is open.
- Added versioned, atomic persistence in calendar.dat, independent from checkpoint files.
- Added a compact date/day/time label to the gameplay HUD.
- Added tests for the opening timestamp, minute progression, midnight rollover, persistence, corrupt-save recovery, and invalid elapsed time.

### Verification
- The previous visual/room stage CI results must be checked before treating that stage as green.
- The calendar implementation requires fresh .NET CI. No desktop runtime verification is claimed.

### Next development instructions
- Inspect the latest CI for the visual/room stage and the calendar stage.
- Confirm the new calendar tests and both test projects pass.
- Give room props dedicated visual treatments rather than generic decoration rectangles.
- Replace the single player sprite with directional artwork or directional frame variants, keeping flashlight direction synchronized.
- Dress each station room with a small number of location-specific props and place any remaining pickups in believable containers or remove them if not required.
- Continue with the metro/hospital/forest chapter-specific environment art only after the station vertical slice has a coherent visual identity.


## Stage: dedicated station furniture and prop dressing (2026-12-20)

### Implemented
- Added dedicated data-driven object types and pixel-art rendering for beds, nightstands, lockers, desks, workbenches, server racks, shelves, cabinets, and pipes.
- Replaced generic starting-bedroom rectangles with dedicated bed, nightstand, locker, and desk objects.
- Added industrial workbench, pipework, and storage cabinet to the generator room.
- Added a server rack, equipment shelf, and operator desk to the radio room.
- Added an operator desk, document shelf, and storage cabinet to the control room.
- Reordered pickups so the battery, medical kit, tape, and fuse are drawn above their supporting furniture surfaces.
- Kept furniture collision separate from light blocking.

### Verification
- Updated room object-count integration expectations.
- Run the Release build and both test projects. Inspect room metadata, collision obstruction, and overlaps with doors/player spawn points.
- Runtime visual inspection remains necessary; no screenshot or desktop launch is available through the repository interface.

- CI found that the first dedicated-bedroom prop pass had left four earlier generic Decoration objects in the same room. Removed those duplicates so the bedroom now contains exactly one dedicated set of four furniture objects.

## Stage: station utility-room composition and environmental inspection (2026-12-20)

### Analysis
- Confirmed the branch head was `74410357e0d9b893d2d8f4d194a7efd325e1932b` on `TLS/gpt`; the latest .NET and lighting workflows both passed on that head.
- Inspected `RoomObject`, `StationRoom`, `StationInteractionSystem`, room definitions, map ordering, the three utility-room JSON files, and the existing interaction tests.
- Storage Room and Computer Room shared the exact same placeholder object file; Growroom contained only boundary geometry and a door.
- Found that floor seam details were drawn after room props, allowing floor decoration to overlay furniture.

### Implemented
- Replaced the placeholder Storage Room with storage shelving, a locked spares cabinet, coolant pipework, a workbench, and inspection notes.
- Replaced the placeholder Computer Room with two server racks, an operator desk, network cabling, manuals, and an equipment cabinet.
- Rebuilt Growroom with four planters, two grow lamps, irrigation pipework, and manual control cabinet.
- Added dedicated pixel-art rendering for `Planter` and `GrowLamp` objects. Grow lamps respond visually to the station power state.
- Renamed the three room display names to remove the temporary `NOT IMPLEMENTED` labels.
- Made data-authored inspection text available on ordinary room props. Existing progression-critical interactions retain their dedicated behavior.
- Added tests for successful inspection of a story prop and for props without inspection text remaining non-interactable.
- Moved floor seam rendering behind the room objects so furniture and pickups are not overdrawn by floor details.

### Verification
- JSON object coordinates and dimensions are within the 640x360 room bounds; door target indices and spawn coordinates remain consistent with the existing map.
- Automated build and test verification must be confirmed by CI after this commit.
- Runtime visual inspection remains unavailable through the GitHub repository interface. No running-game visual validation is claimed.

### Known limitations
- Grow lamps communicate power state visually but do not yet add light sources to the lighting renderer.
- Environmental inspection text is repeatable and displayed through the existing message channel; it is not yet recorded in the investigation journal.
- The player still uses a single static sprite with a directional marker. Four-direction walk cycles remain outstanding.
- Title menu and intro cutscene still require visual inspection at multiple resolutions.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Confirm both GitHub Actions workflows pass on the new `TLS/gpt` head.
2. Inspect `Player.cs` and `PlayerTextureFactory.cs`; replace the static player frame with four cardinal directional frame variants and a short idle/walk cycle while preserving the existing 22x64 collision bounds and flashlight-facing vector.
3. Add deterministic animation tests for frame selection, direction changes, idle-frame reset, and diagonal input resolving to the dominant cardinal direction.
4. Inspect title menu and intro cutscene layout code. Add viewport-aware scaling/anchoring tests for 16:9 and 4:3 presentation without changing the 640x360 world coordinate system.
5. Integrate selected environmental discoveries with `InvestigationJournal` using stable IDs so repeated inspections do not duplicate entries.
6. Launch the game on a supported desktop environment and visually inspect the three utility rooms, player animation, title menu, and cutscene. Record screenshots/resolutions only when actually captured.


## Stage: four-direction player sprite atlas and deterministic walking animation (2026-12-20)

### Pre-development analysis
- Confirmed branch `TLS/gpt` at `6fe2c6ef65e48e36db7215d0509e15f9099896de`; both .NET CI and lighting integration workflows completed successfully on that exact head.
- Re-read `TLS rules.txt`, the full game concept, and the technical requirements document.
- Inspected `Player.cs`, `PlayerTextureFactory.cs`, `Collision.cs`, `TextureAtlas.cs`, existing player-facing tests, both test project files, and the GameTLS update/draw flow.
- The existing player texture was one 22x64 static frame in a 24x64 texture. The player had normalized facing and the flashlight followed it, but the character artwork itself did not change for vertical movement.
- `AnimatedCollisionObject` can change its draw region without changing its independently stored hitbox. The player uses a fixed 22x64 collision rectangle, so the new atlas can retain that exact collision footprint.
- The movement vector is normalized for diagonal movement. The flashlight should keep that full vector; only the sprite animation should resolve to the dominant cardinal direction.

### Implemented
- Added `PlayerAnimationController` with four cardinal facing states, one idle frame and three looping walk frames per direction.
- Added deterministic 120 ms frame timing, idle reset, direction-change reset, and stable vertical resolution for exact diagonal ties.
- Expanded `PlayerTextureFactory` into a 4-direction x 4-frame pixel-art atlas. North, south, east, and west views have distinct silhouette details; walking frames animate the limbs and body.
- Preserved 22x64 source frames and the existing 24-pixel cell gutters. The resulting texture atlas is 96x256.
- Updated `Player` to select atlas frames from the controller while leaving movement collision, normalized flashlight-facing vector, speed, and room collision checks intact.
- Teleporting the player now resets the walk cycle to its idle frame.
- Added tests for atlas bounds/gutters, direction-to-frame mapping, frame progression, direction-change reset, idle reset, invalid elapsed time, and dominant-axis diagonal selection.

### Verification
- Previous head's .NET and lighting workflows were both green before this stage.
- Fresh Release build and both test projects must pass on the new commit before this stage is marked CI-verified.
- Runtime visual inspection is still required to judge the sprite's silhouette and animation readability at game scale. No desktop capture is claimed.

### Known limitations
- The atlas is generated procedurally in code rather than authored as an external Aseprite sprite sheet.
- Walk animation is a short three-frame loop; there is no separate sprint animation or footstep audio synchronization.
- The player's flashlight continues to aim along the full movement vector while the body art chooses one cardinal direction. This is intentional to preserve smooth diagonal aiming.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Check the newest .NET and lighting workflow runs for the exact `TLS/gpt` branch head; inspect actual failed job logs if either workflow fails.
2. If CI passes, launch the desktop game and inspect all four directions, idle poses, walking cycle timing, diagonal movement, flashlight alignment, and collision at 960x540 and fullscreen.
3. If the profile sprites appear too wide or the back-facing radio pack overlaps the coat, adjust only the corresponding atlas drawing helpers and add pixel-level tests where useful.
4. Implement stable-ID journal discovery for environmental props with non-empty inspection text, ensuring repeated inspection never duplicates an entry.
5. Add lighting contributions for grow lamps through the existing lighting renderer without coupling room JSON parsing to GPU resources.
6. Continue to keep all work on `TLS/gpt`.


## Stage: environmental discoveries integrated with the investigation journal (2026-12-20)

### Pre-development analysis
- Confirmed player animation commit `cb5191a2676f674571e0cc0045bcecd6a154fbe5` is the current `TLS/gpt` head and both CI workflows passed on that commit.
- Inspected `RoomDefinition`, `RoomDataLoader`, `RoomObject`, `StationRoom`, `StationInteractionSystem`, `InvestigationJournal`, `GameTLS`, room JSON data, and existing room-loader/interaction/journal tests.
- The journal already deduplicates by stable entry ID and persists discoveries independently from checkpoint saves. Ordinary inspectable props only displayed a temporary message and were not connected to the journal.
- Room objects had no authored journal metadata. Reusing `ObjectId` would conflict with its existing world-pickup validation, so separate journal fields are used.

### Implemented
- Added optional `JournalEntryId`, `JournalTitle`, and `JournalBody` fields to room-object JSON definitions and runtime room objects.
- Added map-loader validation: journal metadata must be complete, attached to an inspectable prop, within journal field length limits, and globally unique across all rooms in the loaded map.
- Added an optional discovery callback to `StationInteractionSystem`. The system reports authored discoveries only when the player inspects a prop with a stable journal ID; progression-critical interactions retain their existing dedicated behavior.
- Connected the callback in `GameTLS` to the existing append-only `InvestigationJournal`. Entries use the authored ID/title/body and containing room name as location. Repeated inspections are harmless because journal IDs are deduplicated before saving.
- Authored six persistent discoveries across Storage Room, Computer Room, and Growroom: missing crates, lower-relay warning, repeating server timestamp, future-dated manual, Batch 04 label, and unexplained footprints.
- Added interaction tests for stable-ID deduplication and room-loader tests for metadata preservation, incomplete metadata rejection, and duplicate IDs across rooms.

### Verification
- Fresh Release build, gameplay/save tests, and lighting integration tests must pass on this commit.
- The loader tests validate the JSON metadata path; interaction tests validate that repeat inspection produces one journal entry.
- Desktop runtime verification of the journal overlay and actual room-prop inspection remains outstanding. No runtime capture is claimed.

### Known limitations
- Only six selected environmental props are journal discoveries; other inspectable props continue to show contextual messages without adding permanent notes.
- Journal entries remain English, consistent with current station interaction text. Full in-game localization is a separate task.
- The journal overlay currently shows the latest five entries; paging/filtering remains unimplemented.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Confirm both GitHub Actions workflows pass on the latest `TLS/gpt` head.
2. Inspect the title menu and intro cutscene at multiple aspect ratios; add deterministic viewport-layout tests for 16:9 and 4:3 while retaining the established world coordinate system.
3. Add actual grow-lamp light sources to the existing lighting renderer, with room data providing light metadata and no GPU objects stored in JSON definitions.
4. Launch the desktop game and visually inspect the four-direction character, station rooms, journal overlay, menu, and cutscene. Do not claim visual validation without a real runtime capture.
5. Keep all changes on `TLS/gpt`.



## Stage: resolution-independent title menu and intro cutscene layout (2026-12-20)

### Pre-development analysis
- Read TLS rules.txt, the full TLS concept.txt, the technical requirements document, and the current development log before modifying the repository.
- Confirmed the only authorized working branch is TLS/gpt, at 13e22cb2f7796c10207461d74ff4459e5c2a78ee. The latest .NET CI and lighting workflows both passed on that exact commit.
- Inspected MainMenuScreen.cs, IntroCutscene.cs, GameTLS.Draw(), ApplyDisplaySettings(), both test project configurations, and the MonoGame SpriteBatch rendering path.
- The menu typography/options use fixed 960x540 design coordinates while parts of its background use physical viewport dimensions. The cutscene similarly mixes fixed pixel offsets with viewport-sized scene geometry. This causes inconsistent composition and can clip the menu settings/footer at 4:3 aspect ratios.
- The game switches between 960x540 windowed mode and the display native fullscreen resolution. The 640x360 world rendering and gameplay coordinate system must remain unchanged.
- No dedicated UI layout test suite existed. The game is not launchable from this connected GitHub-only environment, so visual runtime verification is unavailable here.

### Implemented
- Added UiViewportLayout, a pure layout helper with a 960x540 design canvas, uniform fit scaling, and centered offsets.
- Both the main menu and intro cutscene now clear the physical viewport, then draw their complete composition in the same 960x540 logical canvas using a scale/translation matrix.
- Letterbox regions retain the scene dark background color. The authored pixel-art composition is never stretched and its aspect ratio remains 16:9.
- The menu and cutscene now use the same layout policy, so typography, background geometry, narrative plates, and animated effects remain aligned through windowed/fullscreen changes.
- The existing 960x540 presentation remains pixel-identical in coordinate placement; gameplay rendering, world scale, lighting render targets, and room coordinates were not modified.
- Added deterministic tests for native 16:9, 1920x1080, 1024x768 4:3, 800x600 4:3, transform corner mapping, viewport bounds, and invalid dimensions.

### Verification
- Existing .NET CI and lighting CI passed on the parent commit 13e22cb2f7796c10207461d74ff4459e5c2a78ee.
- The new viewport-layout tests are committed with this stage and require fresh CI confirmation.
- Source-level inspection confirms both UI draw methods use the shared transform and logical design dimensions. Actual GPU rendering, text readability, and visual balance at multiple physical resolutions remain unverified because no desktop MonoGame runtime is available.
- Local .NET build/test execution is unavailable in the current environment; do not claim local build or runtime success.

### Known limitations
- The UI canvas intentionally remains 960x540, matching the existing design and windowed mode. It is not yet converted to the technical document proposed 320x180 internal resolution.
- On aspect ratios wider or taller than 16:9, the unused area is letterboxed rather than filled by cropping. This preserves all narrative text and menu controls.
- The menu/cutscene visual treatment still requires screenshot review on a desktop runtime at 16:9 and 4:3.
- The player animation and journal integration have CI coverage but have not been inspected in live gameplay.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Check both GitHub Actions workflows for this exact TLS/gpt head and inspect failure logs if either is red.
2. Inspect RoomObjectDefinition, RoomObject, RoomDataLoader, StationRoom, LightingRenderer, LightProfileMaskBuilder, and GameTLS.Draw() before adding grow-lamp illumination.
3. Add optional data-driven light-source metadata to room objects (stable ID/type, local position, radius, intensity, and color only if supported by the existing color pipeline); validate finite values, positive radius, and sensible intensity bounds during map loading.
4. Keep GPU resources out of JSON and room-definition classes. Convert validated room metadata into runtime light descriptors and feed them into the existing renderer.
5. Preserve the player flashlight cone, blocker geometry, radial falloff, darkness alpha composition, post-lighting atmosphere, and UI ordering. Grow lamps must add local illumination without making their decorative sprite itself block light unless explicitly configured.
6. Add pure tests for metadata validation, world-position conversion, power-state activation, and multiple light sources. Add renderer-level tests only where the existing GPU test harness can exercise them reliably.
7. Confirm both .NET and lighting workflows pass. Desktop visual inspection of menu, cutscene, grow lamps, player, and journal remains a separate required verification; do not claim it from CI.
8. Keep all work on TLS/gpt; never modify another branch.



## Stage: powered grow-lamp lighting (2026-12-20)

### Pre-development analysis
- Re-read TLS rules.txt and TLS concept.txt and inspected the current branch before changes. Working branch remains TLS/gpt at 7c620a8e203bb6b872b9b97fe756b6218d80cf6d.
- Inspected room JSON loading/validation, RoomObject construction, StationRoom power state, the existing geometry-derived light-mask renderer, GameTLS render ordering, and current map-loader/lighting tests.
- The lighting renderer previously supported one player flashlight cone. Its visibility polygon already respects room blocker geometry and radial attenuation. The renderer composites the resulting mask into the darkness layer before UI rendering.
- GrowLamp objects existed in Growroom.json but had no power metadata or actual contribution to the lighting mask. Existing world-space coordinates are 640x360 and should remain unchanged.

### Implemented
- Added optional LightRadius and LightIntensity properties to room-object definitions and runtime room objects.
- Added strict loader validation: light metadata is permitted only on GrowLamp objects that require power; radius must be finite and between 16 and 240 world units; intensity must be finite and in (0, 0.75].
- Added immutable RoomLightSource descriptors with room-local center position, radius and intensity. StationRoom builds the descriptors once and exposes them only while PowerRestored is true.
- Connected active room lights to LightingRenderer through an optional additionalLights argument. Each lamp receives its own full-circle visibility polygon against the same scaled blocker set used by the flashlight.
- Changed visibility-mask drawing to additive alpha composition so overlapping sources accumulate illumination instead of overwriting one another. The player's flashlight remains a full-intensity directional cone; equipment lights are attenuated by their configured intensity.
- Configured the Growroom's functioning emergency grow lamp as a powered source (radius 124, intensity 0.42). Updated its inspect text to match its powered emergency ballast. The second fixture remains off at its breaker and does not emit light.
- GPU resources remain owned by LightingRenderer; room JSON contains only data. Existing room geometry, blockers, flashlight direction/cone, radial falloff, darkness opacity, and UI draw order are preserved.

### Verification
- Added map-loader tests for valid metadata and rejection of unpowered sources, wrong object types, oversized radius, excessive intensity, and zero intensity.
- Added StationRoom tests for power-off/power-on transitions, source center calculation, and multiple simultaneous lights.
- CI on the parent commit 7c620a8e203bb6b872b9b97fe756b6218d80cf6d was green (151 gameplay/save tests and 104 lighting tests). The new tests and renderer changes require fresh CI.
- Local .NET SDK is unavailable in this environment. Actual GPU rendering and growroom visual balance have not been runtime-tested.

### Known limitations
- Light sources are currently white because the existing renderer uses a monochrome alpha mask. Colored light requires a deliberate renderer/compositing extension and is not implied by the JSON.
- Only the first grow lamp is configured as functional; the second remains intentionally switched off in the room narrative.
- Equipment lights are rebuilt into visibility polygons each frame. If the station adds many more sources, profile caching or a combined mesh may be warranted.
- Desktop visual inspection is still required to tune the lamp radius/intensity and verify that blockers cast the intended shadows.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Check both GitHub Actions workflows for the new TLS/gpt commit and inspect full failure logs if either fails.
2. Review the growroom with the generator off and on in a desktop runtime. Confirm the powered lamp reveals nearby planters, shadows respect blockers, and the flashlight still behaves directionally.
3. If runtime visuals are correct, add similarly authored data-driven sources only where the room story supports them. Do not make every decorative fixture emit light.
4. Consider a reusable editor/debug overlay for visualizing light radii and blocker polygons; keep it disabled in normal gameplay.
5. Continue the remaining environment pass: floor/wall variation, prop silhouettes, menu/cutscene screenshots at 16:9 and 4:3, and journal pagination.
6. Keep all work on TLS/gpt; never modify another branch.


## Stage: lighting debug overlay (2026-12-20)

### Pre-development analysis
- Re-read TLS rules.txt and TLS concept.txt before starting this stage.
- Confirmed the authorized branch is TLS/gpt at 69ee06fae7be7b2ccc3204e18cf983b62681c0eb; both .NET CI and lighting CI completed successfully on that exact commit.
- Inspected GameTLS input and draw flow, StationRoom light-source and blocker accessors, LightingRenderer composition order, PolygonBlocker vertex representation, and the existing test project.
- The powered grow-lamp implementation exposed active room lights and blocker polygons, but there was no in-game way to inspect their world-space radii or rendered placement. Desktop GPU inspection remains unavailable in this environment.
- The debug visualization must be drawn after lighting composition so its guides remain visible, and before the HUD so the normal UI remains on top. It must not alter the lighting mask or normal gameplay when disabled.

### Implemented
- Added F10 toggle for a developer-only lighting debug overlay during active gameplay.
- The overlay draws the flashlight radius when illuminating, each currently powered room-light radius and center, and outlines every room light-blocker polygon.
- The overlay labels the active powered-source and blocker counts. It is rendered after LightingRenderer and before the HUD, and is hidden automatically outside active gameplay.
- Added pure LightingDebugGeometry helpers for world-to-viewport transforms and closed circle polylines. The renderer/GPU code remains unchanged and no new GPU resources are allocated.
- Added unit tests for transform ordering, circle closure/radius, and invalid inputs.

### Verification
- Source-level checks confirm the debug overlay is gated by a false-by-default toggle and is drawn outside the darkness composition.
- New pure geometry tests are included in the .NET test project and require GitHub Actions execution after this commit.
- Local .NET SDK and desktop MonoGame runtime are unavailable; no local build, GPU capture, or live visual validation is claimed.

### Known limitations
- F10 visualization currently displays only active powered room lights; configured but unpowered sources remain hidden, matching the runtime active-source API.
- The overlay uses simple line outlines and does not show the actual visibility polygon or intensity gradient. It is a diagnostic aid, not a lighting editor.
- Desktop verification is still required to confirm line thickness and label placement at windowed and fullscreen resolutions.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Confirm both .NET CI and lighting CI pass on this commit.
2. Run the desktop game, enter the Growroom, compare F10 off/on with generator power disabled/enabled, and verify the circle, center marker, blocker outlines, and HUD layering.
3. Inspect the menu/cutscene at 16:9 and 4:3 and the player/journal visuals in live gameplay when a desktop runtime is available.
4. If debug overlay behavior is correct, continue environmental art and room-composition improvements without adding decorative lights that contradict room storytelling.
5. Keep all changes on TLS/gpt; never modify another branch.


## Stage: grow-lamp visual power-state consistency (2026-12-20)

### Pre-development analysis
- Confirmed TLS/gpt was clean at 4cb11282c6d72188dd9ddcb06193650b2300b5e5 and both workflows from that commit passed.
- Re-read TLS rules.txt and TLS concept.txt and inspected RoomObject, StationRoom rendering, Growroom.json, and RoomLightSourceTests.
- Found a concrete visual inconsistency: the Growroom JSON intentionally configures only the first GrowLamp as requiring station power. The second fixture's interaction text says it was switched off at the breaker, and it contributes no RoomLightSource. However, the renderer used only the room-wide PowerRestored flag for both fixtures' emissive strips, making the unpowered fixture appear lit after generator restoration.

### Implemented
- Added RoomObject.IsPoweredByStation(bool) as a small reusable power-state predicate that requires both the object's RequiresPower flag and restored station power.
- Updated GrowLamp rendering to use the object's own power requirement plus station power instead of the global power flag alone.
- Added four theory cases covering powered/unpowered configuration crossed with station power off/on.
- The first emergency lamp still illuminates when station power is restored; the second fixture remains visibly off, consistent with its story text and light-source metadata.

### Verification
- Added focused unit coverage for the power-state predicate. GitHub Actions must verify compilation and tests on this commit.
- Source inspection confirms only the GrowLamp emissive-state decision changed; lighting source generation and other room object rendering are untouched.
- Local .NET SDK and desktop runtime remain unavailable, so no local build or screenshot-based visual confirmation is claimed.

### Known limitations
- Visual confirmation in the actual Growroom remains outstanding.
- Other power-dependent prop rendering still uses existing room-level state where appropriate; this stage intentionally limits the correction to GrowLamp fixtures.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Verify both GitHub Actions workflows for this commit.
2. In a desktop runtime, inspect Growroom before and after generator restoration: only the first grow lamp should appear emissive, and only it should contribute a room light.
3. Continue the environment pass by reviewing room prop silhouettes and the consistency between interaction text, power state, and rendered appearance.
4. Keep all changes on TLS/gpt and do not alter other branches.


## Stage: powered equipment visual-state audit (2026-12-20)

### Pre-development analysis
- Rechecked the previous commit CI: lighting geometry/rendering workflow passed; .NET CI was still in progress at the latest status check.
- Audited all eight room object JSON files and the StationRoom render branches against RequiresPower metadata.
- Found the same class of visual-state bug beyond grow lamps: Terminal and Radio rendering used room-wide PowerRestored directly. Both objects in the current map explicitly require power, but future unpowered/non-power-dependent instances of those types would incorrectly appear active whenever station power was restored.

### Implemented
- Updated Terminal and Radio appearance to use RoomObject.IsPoweredByStation(PowerRestored), aligning their emissive/active color with each object's explicit RequiresPower setting.
- Added tests confirming Terminal and Radio equipment remains inactive without station power and activates when station power is restored.
- No room JSON values or story text were changed; current map behavior remains the same while object-level power semantics are now consistent.

### Verification
- Source inspection confirms GrowLamp, Terminal, and Radio rendering now share the object-level power predicate.
- Focused unit tests cover both Terminal and Radio power transitions. GitHub Actions will verify the updated project after push.
- Local .NET SDK and desktop runtime remain unavailable; no local build or live visual validation is claimed.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Verify both CI workflows for this commit.
2. Inspect Terminal, Radio, and GrowLamp visuals with station power off/on in a desktop runtime.
3. Continue auditing power-dependent prop rendering against RequiresPower in room data.
4. Avoid broad visual changes until a live screenshot pass is possible.
5. Keep all repository changes on TLS/gpt only.


## Stage: safe player spawning for Growroom, Computer Room, and Storage Room (2026-12-20)

### Pre-development analysis
- Confirmed the active branch is TLS/gpt at 11a9df180b9690a551714b2a12882feec0abd71c; no other branch was modified.
- Inspected GameTLS room loading and update flow, Player collision dimensions, StationInteractionSystem door handling, StationRoom collision queries, and the three affected room object definitions.
- The player sprite/collision frame is 22x64 world units. MainCorridor door definitions placed Storage Room and Computer Room arrivals at Y=320, so the player's bounds extended to Y=384 and overlapped the bottom boundary wall beginning at Y=348.
- Growroom arrival was placed at (225,45), directly over the overhead irrigation pipe. The Growroom return door also sent the player to Y=310 in MainCorridor, again overlapping the lower boundary wall.
- Existing door handling trusted authored target coordinates and changed the current room before checking whether the destination was physically enterable.

### Implemented
- Added PlayerSpawnResolver, which validates the player's complete 22x64 bounds against room boundaries and movement-blocking geometry. If the preferred point is obstructed or outside the safe interior, it searches for the nearest collision-free position. It fails safely when no valid position exists.
- Updated StationInteractionSystem to resolve a safe destination before playing transition audio, changing CurrentRoomIndex, or teleporting. A fully blocked destination now leaves the player in the original room and displays a clear message.
- Repositioned MainCorridor arrivals: Storage Room to (270,120), Computer Room to (490,110), and Growroom to (320,70), clear of their authored furniture and overhead pipe.
- Repositioned the Growroom return-door destination in MainCorridor from Y=310 to Y=270 so the player's full height clears the bottom wall.
- Added resolver tests for preserving valid points, bottom-wall overlap, furniture collisions, fully blocked rooms, and invalid input, plus a door-transition integration test.

### Verification
- Source and JSON edits were reviewed for consistency with the 640x360 room coordinate system and the player's 22x64 collision frame.
- GitHub Actions must compile the new resolver and execute the added tests on this commit. Local .NET SDK and interactive MonoGame runtime are unavailable in this environment; no local build or visual gameplay verification is claimed.
- Desktop verification should enter each of the three affected rooms from MainCorridor, confirm the character appears fully inside the room without overlapping props, and verify the Growroom exit returns to the corridor above its bottom wall.

### Known limitations
- The fallback resolver considers authored movement-blocking collision geometry. Decorative objects that intentionally do not block movement are handled by explicit door spawn placement rather than automatically treated as solid.
- GPU rendering and player sprite overlap have not been visually inspected in a running desktop game.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Check both .NET and lighting GitHub Actions workflows for this TLS/gpt commit and fix any failures.
2. In a desktop runtime, enter Growroom, Computer Room, and Storage Room from MainCorridor; verify spawn placement and return-door transitions in both directions.
3. Check that normal movement, object interactions, room progression, flashlight lighting, and save/load remain unchanged.
4. If visual inspection finds additional authored spawn points overlapping non-blocking decorations, adjust those specific door target coordinates without globally converting decorations into collision.
5. Keep all work on TLS/gpt only.
