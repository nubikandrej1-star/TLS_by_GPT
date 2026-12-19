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
