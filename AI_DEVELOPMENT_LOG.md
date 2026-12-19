# TLS Development Log

## Current project status
- MonoGame DesktopGL project targets .NET 9 and uses a 640x360 preferred backbuffer.
- Current development branch: `visual/atmospheric-pass`.
- The project is still an early prototype: one room, a controllable player, and a radio sprite are present. Full region, camera, lighting, radio gameplay, and save systems are not yet implemented.

## Implemented visual work
- Added a reusable 1x1 white texture for primitive overlays.
- Added a restrained blue-grey grade, scanlines, edge darkening, drifting dust pixels, and a subtle top-edge pulse.
- Added a compact decorative radio tuning panel and REC indicator.
- Added a half-resolution (320x180) directional flashlight darkness mask. It is generated from a soft cone and radial falloff, follows the mouse cursor, and is toggled with F.
- Added a player center-position accessor for screen-space lighting.
- Kept the render pipeline pixel-crisp with `SamplerState.PointClamp` and deferred draw order.

## Stability fix
- Removed the runtime dependency on an external `TestAtlas` JSON file. The old code attempted to load this file before checking whether it existed, so a clean checkout without that untracked file could fail during content loading.
- Radio frame regions and the 250 ms animation are now registered directly from the committed `RadioAtlas` texture, using the four 32x15 frame coordinates that were already documented in the original source comments.
- Added a dimension guard that reports a clear error if the atlas is smaller than 64x31 pixels.

## Files changed in this stage
- `Project1/GameTLS.cs`: flashlight mask, F toggle, flashlight status indicator, and in-code radio atlas setup.
- `Project1/GameObjects/Player.cs`: `CenterPosition` accessor.
- `AI_DEVELOPMENT_LOG.md`: updated development record.
- `.github/workflows/dotnet-build.yml`: added a Linux .NET 9 build workflow.

## Verification
- Re-read the branch source for `GameTLS.cs`, `Player.cs`, `Room.cs`, `Collision.cs`, `TextureAtlas.cs`, and `Content.mgcb`.
- Reviewed the GitHub commit history and compared the stage diff; the branch is ahead by the three new commits for this stage.
- Added `.github/workflows/dotnet-build.yml` to restore and build the .NET 9 project on pushes and pull requests. The workflow installs only `dotnet-mgcb` rather than restoring every platform-specific editor tool from the existing manifest.
- The first CI build exposed five ambiguous `Color` constructor overloads where a `byte` alpha value was mixed with integer channels. Those calls were corrected with explicit integer alpha arguments.
- Latest GitHub Actions run for commit `e300d413306a3567d041d0f051584d58e3fbc269` completed successfully: `dotnet restore` passed, content processing passed, and `dotnet build` succeeded with 0 warnings and 0 errors. Earlier failed runs belong to pre-fix commits.
- The local execution environment does not have the .NET SDK installed, but the remote GitHub Actions build now provides a successful .NET 9 compile and content-build check. No runtime launch or screenshot verification was possible.
- The radio atlas's pixel dimensions and the actual in-game flashlight appearance still require runtime verification.

## Known limitations and risks
- The flashlight is currently a visual-only prototype: no battery drain, flicker at low charge, or light-blocking shadows.
- The beam is aimed by the mouse; there is no camera transform yet.
- The light mask is CPU-generated and uploaded each frame. It is bounded to 320x180, but profiling is still needed.
- The radio HUD is decorative and is not connected to radio-frequency gameplay.
- The radio frame coordinates are based on the original code comments and guarded at runtime; verify the committed PNG dimensions and frame alignment in-game.
- No automated gameplay test suite is configured. The GitHub Actions .NET 9 restore/content/build workflow is configured and has passed on the latest code commit.
- The game currently has no real room background/tile map; visual polish is constrained by the available scene content.

## Next development stage
1. Launch the game on a machine with the .NET 9 SDK and verify the radio atlas frame alignment, flashlight aim, F toggle, and mask performance. The CI build already confirms restore, content processing, and compilation.
2. If runtime verification passes, extract the mask into a reusable `LightingEngine` class without changing the current behavior.
3. Add a basic camera transform before introducing camera-relative world rendering.
4. Extend the light mask with optional static light sources and simple light-blocking geometry only after the player light and camera are verified.


## Menu and interface pass
- Replaced the persistent radio tuning decoration and flashlight icon with one compact menu glyph and an H key label in the upper-right corner.
- Added a pause menu opened/closed with H. Escape closes the menu; Escape exits the game only while the menu is closed.
- The menu pauses player movement and the radio animation while open.
- Added STATUS, CONTROLS, and TRAINING tabs. The controls tab centralizes current keyboard bindings; the training tab gives short, non-blocking instructions.
- Added a DejaVu Sans SpriteFont content asset and registered it in Content.mgcb.
- Kept the existing flashlight implementation unchanged. No LightingEngine extraction or light-blocking geometry was performed in this stage.

### Verification and limitations
- Source-level review completed for GameTLS.cs, Player.cs, Room.cs, the project file, Content.mgcb, and the game concept.
- The previous CI build passed for the pre-menu source. A new CI build is required for this change, especially to validate SpriteFont content processing.
- Runtime menu layout, mouse tab hit targets, and font availability still require launch verification. The UI is designed for the current 640x360 viewport; mouse tab hit positions are centered using that same viewport assumption.
- Next task: run the new build, fix any content-pipeline or compile issues, then verify H/Escape behavior and menu layout in-game. After that, extract flashlight masking into LightingEngine.cs, test it in runtime, and add simple light-blocking obstacles.

## Stage: LightingEngine extraction and first light blockers

### Analysis
- Re-read the development log and inspected the current `visual/atmospheric-pass` branch before modifying it.
- Confirmed the H-key menu remains isolated in `Project1/UI/PauseMenu.cs`; menu input and rendering stay in that class.
- Confirmed the flashlight mask was still generated directly in `GameTLS.DrawFlashlightMask()` at 320x180 resolution, with mouse aiming, F-key toggle, a 225-pixel range, and a soft cone/radial falloff.
- Confirmed `Room` already owns movement collision objects but had no light-blocking geometry.

### Implemented
- Added `Project1/Graphics/LightingEngine.cs`. It owns the 320x180 mask texture and reusable pixel buffer, generates the existing cone/radial flashlight mask, and draws it through the existing SpriteBatch pipeline.
- Added segment-versus-rectangle visibility checks. Rectangular blockers now prevent the flashlight beam from illuminating pixels behind them while their own visible surfaces remain lit.
- Added `Room.LightBlockers` and `Room.AddLightBlocker`. The same rectangles are rendered as simple crates and participate in player movement collision.
- Added two visible crates to the prototype room as initial light blockers.
- Integrated `LightingEngine` into `GameTLS`; the previous mask-generation loop and texture fields were removed from the main game class.
- The lighting mask is regenerated during gameplay and reused while the pause menu is open, avoiding unnecessary per-frame CPU work while the menu is displayed.
- Added lightweight generation timing and processed-pixel counters to support profiling.

### Verification
- Source-level checks confirmed the old inline mask-generation method and buffer fields were removed from `GameTLS`.
- Source-level checks confirmed the engine retains the original mask resolution, range, cone threshold, and radial falloff.
- Source-level checks confirmed both obstacles are rendered, block player movement, and are passed to the lighting engine as occluders.
- A .NET build, automated tests, and interactive gameplay/performance verification have not yet been run in this execution environment. Do not treat this stage as runtime-verified until CI and an actual game launch are completed.

### Outstanding issues
- Confirm the new `LightingEngine.cs` compiles in GitHub Actions.
- Visually verify flashlight aiming, toggle behavior, crate illumination, and shadows during gameplay.
- Profile `LastGenerationMilliseconds` on target hardware. The current CPU path checks each mask pixel against the small blocker list; expand the blocker count only after profiling.
- Confirm the menu still opens/closes with H/Escape and that the cached light mask does not flicker or reset while the menu is open.

### NEXT DEVELOPMENT INSTRUCTIONS
1. Inspect the GitHub Actions run for the latest `visual/atmospheric-pass` commit. Fix any build/content-pipeline errors before adding more features.
2. Launch the desktop game and verify F toggles the flashlight, the mouse controls its direction, and the 320x180 mask remains pixel-crisp.
3. Aim the flashlight across each crate from multiple sides. Confirm the crate face remains visible and the region behind it is darkened; also verify player collision prevents walking through crates.
4. Open the H menu while the flashlight is active. Confirm the menu renders above the lighting overlay, gameplay remains paused, and closing the menu resumes lighting updates without a stale mask.
5. Record measured `LightingEngine.LastGenerationMilliseconds` values at the target 640x360 window size and assess whether further optimization is needed.
6. If CI and runtime checks pass, add focused tests for segment/rectangle occlusion edge cases (parallel rays, source/target inside a blocker, and blockers outside the ray path).
7. Preserve the separate `PauseMenu` class. Do not move menu drawing or input handling back into `GameTLS`.

### CI build correction
- The first build for the LightingEngine stage failed in `Room.cs`: the file imports both `System.Drawing` and `Microsoft.Xna.Framework`, making the new obstacle-rendering `Color` constructors ambiguous.
- Fixed the three new obstacle colors by fully qualifying `Microsoft.Xna.Framework.Color`. Existing unrelated imports and rectangle aliasing were left unchanged.
- A new GitHub Actions build was triggered by this fix. The correction is not considered verified until that run completes successfully.
