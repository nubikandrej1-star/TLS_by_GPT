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
