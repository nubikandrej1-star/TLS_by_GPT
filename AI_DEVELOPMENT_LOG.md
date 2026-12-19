# TLS Development Log

## Current status
- Repository: `nubikandrej1-star/TLS_by_GPT`
- Development branch: `feature/lighting-geometry-foundation`
- Stage: first standalone lighting-geometry foundation.
- The existing game project is a MonoGame application targeting .NET 9.0.

## Implemented in this stage
- Added `Project1/Graphics/Lighting/LightingGeometry.cs`.
- Added a polygon blocker representation using `System.Numerics.Vector2`.
- Added point-in-polygon classification and segment occlusion checks.
- Added visibility-profile polygon sampling with base angular samples and samples adjacent to blocker vertices.
- Handled rays collinear with blocker edges so profile rays stop at the first boundary contact instead of leaking along walls.
- Added `Tests/TLS.Tests/TLS.Tests.csproj` and `Tests/TLS.Tests/Lighting/LightingGeometryTests.cs`.
- Added `.github/workflows/lighting-tests.yml` to run the test project on pushes to this feature branch and pull requests targeting master.
- Added concave-polygon and zero-length-segment tests.
- Added polygon-construction tests for repeated adjacent vertices, zero-area polygons, bow-tie self-intersections, non-adjacent touching edges, and valid concave polygons.
- Added regression tests for light origins and targets on blocker boundaries, plus nearly parallel segments that cross or remain outside a blocker.
- Added the missing polygon-local point-on-segment helper used by edge-touch validation; this resolves a compile-time member-scope defect in the prior validation change.

## Geometry decisions
- Polygon boundaries are treated as blocked for source/target point checks.
- A segment that crosses polygon interior is occluded.
- A segment that only touches a single corner from outside remains visible.
- A segment travelling along a polygon boundary is treated as occluded.
- Overlapping blockers are evaluated independently; any blocker can occlude a segment.
- The geometry layer is independent of MonoGame types and uses `System.Numerics.Vector2`.

## Verification
- Added xUnit cases for source inside blocker, target inside blocker, a parallel ray outside an edge, travel along a boundary, corner-only tangency, overlapping blockers, profile mask bounds, collinear profile rays, concave polygon behavior, zero-length segments, and invalid polygon input.
- Local automated build/test execution is unavailable because the .NET SDK/CLI is not installed in this environment. No local test pass is claimed.
- GitHub Actions run 50483491422 failed on older commit `560f22f91d626c4cf778af15eac7946c7eeed589` due to compiler errors. The subsequent run 50483635454 built successfully and executed 22 tests: 21 passed, 1 failed. The failing case used a segment only 1e-6 units beyond the polygon edge, inside the geometry's documented 1e-5 boundary tolerance, so the expected-visible assertion contradicted the current tolerance contract. The test was corrected to use a near-parallel segment 2e-4 units outside the edge, beyond that tolerance. The correction was committed as `e222ebfd50d9072c5559edb76a6ae133d00f7b04`; a new CI run has not yet been returned, so the corrected suite is still pending verification.
- Rendering integration and visual validation in MonoGame remain outstanding.

## Known limitations
- Polygon validation now rejects repeated adjacent vertices/zero-length edges, near-zero signed area, self-intersections, and non-adjacent edge touching. Validation uses double-precision signed-area/orientation calculations while retaining the existing float geometry predicates.
- The visibility profile is a sampled polygon, not a rasterized GPU light mask.
- No existing gameplay or render pipeline has been modified.

## Next development stage
1. Obtain a GitHub Actions run for the latest source commit `3d34ccbdfcdc98d9acb7d6a8485cb083ab147c43` (or the newer documentation commit). Run 50483491422 failed on older commit `560f22f91d626c4cf778af15eac7946c7eeed589` due to the now-corrected polygon validation compile errors. Resolve any remaining failures and do not claim success until current code passes.
2. Add boundary-origin and near-collinear numerical regression tests, then rerun the complete .NET 9 test suite.
3. Inspect `GameTLS.cs`, the room/hitbox drawing path, and asset/content setup before designing integration.
4. Integrate visibility polygons into a `RenderTarget2D` lighting mask without changing gameplay behavior; retain the current rendering path as a fallback if required.
5. Resolve the design/runtime resolution discrepancy: the concept specifies 320x180 internal resolution, while `GameTLS` currently configures a 640x360 back buffer.
6. Validate performance at the intended internal resolution and add a directional flashlight cone after the circular light-mask path is verified.

## Next execution instructions
Read this log and compare it with the current branch. Inspect `LightingGeometry.cs`, the test project, `TLS.csproj`, and the current rendering code. Run the tests in a .NET 9 environment first. Do not integrate the mask into rendering until the geometry tests pass. Preserve the existing collision system; it is currently sprite/rectangle hitbox logic and is not a polygon-lighting system.
