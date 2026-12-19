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

## Geometry decisions
- Polygon boundaries are treated as blocked for source/target point checks.
- A segment that crosses polygon interior is occluded.
- A segment that only touches a single corner from outside remains visible.
- A segment travelling along a polygon boundary is treated as occluded.
- Overlapping blockers are evaluated independently; any blocker can occlude a segment.
- The geometry layer is independent of MonoGame types and uses `System.Numerics.Vector2`.

## Verification
- Added xUnit cases for source inside blocker, target inside blocker, a parallel ray outside an edge, travel along a boundary, corner-only tangency, overlapping blockers, profile mask bounds, collinear profile rays, concave polygon behavior, zero-length segments, and invalid polygon input.
- Local automated build/test execution is unavailable because the .NET SDK/CLI is not installed in this environment. No test pass is claimed.
- Queried GitHub Actions for the latest feature-branch commit; no workflow run was returned. CI execution is therefore still unverified.
- Rendering integration and visual validation in MonoGame remain outstanding.

## Known limitations
- Polygon validation currently checks vertex count and finite coordinates, but does not reject self-intersecting, degenerate, or repeated-edge polygons.
- The visibility profile is a sampled polygon, not a rasterized GPU light mask.
- No existing gameplay or render pipeline has been modified.

## Next development stage
1. Install/use a .NET 9 SDK environment and run `dotnet test Tests/TLS.Tests/TLS.Tests.csproj`.
2. Fix any compile/test failures before merging.
3. Add tests for concave polygons, degenerate polygons, zero-length segments, rays beginning on blocker boundaries, and near-collinear numerical cases.
4. Inspect the GitHub Actions workflow and obtain a successful test run; fix any build/test failures.
5. Add validation for self-intersecting and degenerate blocker polygons.
6. Inspect the current render path and integrate the visibility polygon into a RenderTarget2D lighting mask without changing gameplay behavior.
7. Resolve the design/runtime resolution discrepancy: the concept specifies 320x180 internal resolution, while GameTLS currently configures a 640x360 back buffer.
8. Validate performance at the intended internal resolution.

## Next execution instructions
Read this log and compare it with the current branch. Inspect `LightingGeometry.cs`, the test project, `TLS.csproj`, and the current rendering code. Run the tests in a .NET 9 environment first. Do not integrate the mask into rendering until the geometry tests pass. Preserve the existing collision system; it is currently sprite/rectangle hitbox logic and is not a polygon-lighting system.
