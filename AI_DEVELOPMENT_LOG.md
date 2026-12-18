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


## Stage: deterministic MonoGame HUD font asset

### Analysis
- Inspected the failed push and pull-request CI runs for PR #2 at head `a5773e12ebcd555afdc0f3d6868820b930904935`.
- Both runs restored dependencies successfully and failed in the MonoGame content build at `Project1/Content/Fonts/Hud.spritefont`: `FontDescriptionProcessor` could not find the `Arial` font file. The automated test step was skipped in both runs.
- Re-examined the earlier CI correction. Installing `fonts-liberation` and checking `fc-match Arial` did not make the font file discoverable by MonoGame's content pipeline. The earlier assumption that this package alone would satisfy the processor was incorrect.
- Verified the MonoGame spritefont content pipeline supports referencing a font file by filename when that TTF is placed beside the .spritefont file.
- Selected Liberation Sans Regular as an Arial-metric-compatible, openly licensed font asset so builds no longer depend on host-installed proprietary fonts.

### Implemented
- Added `Project1/Content/Fonts/LiberationSans-Regular.ttf` as a bundled source font.
- Changed `Hud.spritefont` to reference the bundled TTF by its exact filename.
- Added the font's SIL Open Font License as `Project1/Content/Fonts/OFL-LICENSE.txt`.
- Replaced the ineffective Ubuntu font-package installation with an explicit CI check that the bundled font file exists before restore/build.
- No gameplay code, progression logic, or radio mechanics were changed.

### Verification
- Source and workflow changes are prepared as one commit on `feature/playable-gameplay-loop`.
- The next GitHub Actions run must verify the MonoGame content pipeline can compile the font, then complete the solution build and execute the xUnit suite.
- No build or test pass is claimed until that run completes successfully.
- Interactive runtime verification remains outstanding.

### Outstanding issues
- Inspect the next push and pull-request CI runs, including the font content-build step and xUnit test results.
- If the bundled TTF is not found by MGCB, inspect its font path resolution and correct the asset reference without disabling content compilation.
- Only after CI is green, begin the planned radio frequency-tuning system and its unit tests.

### Next execution
1. Read the latest CI runs for the new branch head.
2. Confirm the font content asset builds, the full solution builds, and the automated tests execute and pass.
3. If any check fails, diagnose and fix only that failure; do not start radio feature work.
4. If all checks pass, inspect `GameTLS.cs`, `GameObjects/StationRoom.cs`, `GameObjects/RoomObject.cs`, and the radio assets before designing the frequency-tuning system.


## Stage: chapter-one radio frequency tuning

### Analysis
- Verified the latest CI runs after the deterministic font correction: the push and pull-request workflows both completed successfully.
- The build reported zero warnings and zero errors. The existing xUnit suite passed all 20 tests.
- Re-read the radio requirements in the game concept and inspected GameTLS.cs, GameObjects/StationRoom.cs, GameObjects/RoomObject.cs, GameObjects/Player.cs, Save/SaveManager.cs, Content/Content.mgcb, and the existing xUnit tests.
- The previous radio interaction immediately marked the signal as heard on the first E press. It had no frequency state, tuning limits, broadcast definitions, signal feedback, or confirmation gate.
- The terminal clue did not contain a frequency, so a concrete target carrier could not be derived from it.

### Implementation
- Added Project1/Systems/RadioSystem.cs as an isolated, testable radio domain system.
- Frequencies are stored as integer tenths of MHz to avoid floating-point drift. The dial spans 80.0–100.0 MHz in 0.1 MHz increments and stops at both limits without wrapping.
- Added five broadcast definitions: static, weather loop, distress call, carrier silence, and the unknown signal.
- Signal strength is calculated from the nearest broadcast and updates as the dial moves.
- The control-room terminal now explicitly identifies the emergency beacon at 97.3 MHz. RadioSystem extracts and validates that target from the actual terminal clue text; it does not independently hard-code the target as the progression source.
- The Radio Room interaction now opens a tuning state. Left/Right tune the receiver, Enter attempts a signal lock, and Escape closes the receiver without quitting the game.
- The signal is marked as heard only after the tuned frequency falls within the defined ±0.1 MHz lock tolerance. Chapter completion remains a separate interaction after the signal has been acquired.
- The tuning state blocks player movement and ordinary interaction input while active. Existing save schema remains unchanged; the receiver returns to its initial dial position after loading, while persisted chapter progression remains authoritative.
- Added Project1.Tests/RadioSystemTests.cs for target extraction, tuning access requirements, tuning step size, lower/upper limits, signal-strength feedback, lock tolerance, progression gating, and broadcast definitions.

### Verification
- Implementation commit has been pushed to feature/playable-gameplay-loop.
- GitHub Actions build and tests are pending for this radio implementation commit. Do not report the radio stage as verified until both push and pull-request CI runs finish successfully.
- Interactive runtime testing is not available through the connected GitHub interface and remains outstanding.

### Next development instructions
1. Inspect the new push and pull-request CI runs and verify the solution build plus all existing and new radio tests.
2. If CI fails, fix the specific failure and rerun the checks before extending gameplay.
3. If CI passes, perform a source-level review of the radio interaction and chapter progression flow. Confirm the tuning overlay is only active in the Radio Room and Escape closes the overlay rather than exiting the game.
4. Record the final test count and commit hash in this log.
5. Do not begin another major gameplay system until the radio feature has passed verification.


## Stage: radio CI verification and concept alignment

### Verification completed
- GitHub Actions push run 50369343102 completed successfully for commit 79e1700f4d4c23ac6a9205c9e30bc329a8aae24e.
- GitHub Actions pull-request run 50369354516 completed successfully for the same commit.
- Both workflows completed the bundled-font check, dependency restore, Release solution build, and automated tests.
- Both builds reported 0 warnings and 0 errors.
- Both test runs reported 33 passed, 0 failed, 0 skipped (33 total). The test count is 33, not the earlier estimate of 30, because parameterized test cases are counted individually.
- Source-level review confirmed the tuning overlay is entered only through the Radio Room interaction. While tuning is active, movement, room interaction, save/load hotkeys, and global Escape-to-quit are suppressed; Escape closes the tuning overlay.
- Source-level review confirmed successful tuning sets the existing signal progression flag, and chapter completion remains a separate interaction.
- The project file uses the SDK default compile item inclusion, so the new Systems and test source files are compiled without manually editing project include lists.
- Interactive MonoGame runtime verification is still outstanding because the connected GitHub interface cannot launch the desktop game.

### Concept alignment correction
- Compared the five broadcast definitions against the frequency list in TLS concept.txt.
- The intended frequencies are 80.4 MHz Static, 81.7 MHz Music, 84.2 MHz Voice, 90.8 MHz Silence, and 97.3 MHz Unknown Signal.
- Corrected the 81.7, 84.2, and 90.8 broadcast labels/messages to match the concept rather than the earlier provisional Weather Loop, Distress Call, and Carrier Silence labels.
- Updated broadcast-definition assertions to check Music, Voice, and Silence explicitly.
- This is a focused content correction; frequency values, tuning behavior, signal strength, lock tolerance, and chapter progression are unchanged.

### Next verification
- The concept-alignment correction is committed separately after the previously green radio implementation.
- Run both push and pull-request CI for the new head. Confirm the Release build has 0 warnings/errors and all 33 tests pass.
- If both workflows pass, the radio frequency-tuning milestone is CI-verified. Do not claim interactive runtime verification.
- Next development stage: implement meaningful broadcast playback/presentation behavior for the five radio stations, starting with a review of existing audio assets and MonoGame audio handling. Preserve the current tuning model and avoid adding another major gameplay system. Add tests for broadcast selection and any stateful one-time broadcast behavior before integration.


## Stage: station-specific radio audio and one-time broadcasts

### Analysis
- Re-read this development log and reviewed the current branch state after the radio tuning milestone.
- Re-checked the radio and audio requirements in TLS concept.txt and the mandatory workflow in TLS rules.txt.
- The concept defines five stations: 80.4 MHz Static, 81.7 MHz Music, 84.2 MHz Voice, 90.8 MHz Silence, and 97.3 MHz Unknown Signal. It also states that some broadcasts should only be heard once.
- Inspected GameTLS.cs, RadioSystem.cs, Content/Content.mgcb, TLS.csproj, and the existing radio tests.
- The only existing audio asset is Songs/Alone.mp3. GameTLS uses MediaPlayer for the looping background track; no radio recordings or dedicated audio manager exist.
- The previous radio implementation presented station descriptions as text only. Adding external audio recordings would introduce assets that are not present in the repository, so this stage uses original generated PCM audio textures rather than pretending recordings exist.

### Implemented
- Added RadioAudioProfile to define the distinct audio behavior for each station.
- RadioSystem now exposes CurrentBroadcast so the audio layer can react to the nearest station within the existing signal display range.
- Added RadioAudioSystem. It generates short, looping 16-bit mono PCM textures at 22.05 kHz for static, melody, voice-like carrier modulation, and the unknown signal's pulsed tones.
- The 90.8 MHz Silence station deliberately produces no radio effect. The existing background music remains separate and continues playing.
- The radio effects use MonoGame SoundEffect instances and mix with the existing MediaPlayer soundtrack. No new package or content-pipeline asset was added.
- Added RadioPlaybackTracker. The 84.2 MHz Voice transmission is marked as one-time and will not replay after it has been heard during the current game session. Other profiles remain repeatable.
- Integrated radio audio selection with receiver opening and frequency changes. Closing the receiver, locking the signal, loading a checkpoint, and disposing the game stop the active radio effect.
- Kept the tuning range, step size, lock tolerance, terminal clue, save schema, and chapter progression order unchanged.
- Added tests for all five station frequencies and profiles, nearest-station selection, static gaps, one-time playback, and repeatable playback.
- Avoided per-sample melody-array allocation by keeping the note sequence in a static array.

### Verification
- Implementation commit 38bdbc1c9e9d11056befbe8f5bc71f1c4db15f62 was pushed to feature/playable-gameplay-loop.
- Push workflow 50370400376 completed successfully. Release build: 0 warnings, 0 errors. Tests: 36 passed, 0 failed, 0 skipped.
- Pull-request workflow 50370409525 completed successfully for the same commit. Release build: 0 warnings, 0 errors. Tests: 36 passed, 0 failed, 0 skipped.
- Source review confirms radio audio is stopped on receiver close, successful signal lock, checkpoint load, and game disposal.
- Interactive MonoGame runtime testing remains outstanding. CI verifies compilation and automated domain tests, not the actual output of a desktop audio device.

### Outstanding issues
- The Voice profile is a synthetic voice-like carrier texture, not recorded or synthesized speech. Its transmission meaning is currently communicated through the receiver text.
- One-time playback is tracked for the current game session only; the existing save schema is intentionally unchanged and does not persist broadcast-heard history.
- Actual audio balance, device compatibility, transition quality, and audible behavior still require a desktop runtime test.
- The project still has no licensed/recorded dialogue clips for the radio stations.

### Next development instructions
1. Launch the desktop game on a supported audio device and test the radio receiver at 80.4, 81.7, 84.2, 90.8, and 97.3 MHz.
2. Verify that static, melody, voice-like modulation, intentional radio silence, and the unknown signal are distinguishable and remain comfortably mixed under Alone.mp3.
3. Verify that tuning between stations changes audio without restarting the same station on every 0.1 MHz dial step.
4. Verify that the 84.2 MHz voice-like transmission plays only once per game session and that closing the receiver, locking the signal, loading a checkpoint, and disposing the game stop radio playback.
5. If runtime checks pass, decide whether to add original/licensed spoken recordings or retain the generated carrier texture. Do not use unlicensed audio.
6. Do not begin another major gameplay system until the audio behavior has been tested in the actual desktop game.


### Final verification after audio polish
- Follow-up commit 46c846e5b208bcdf813e1369d4dc7e4ba622456e includes the static melody-note array optimization and clarifies that the 84.2 MHz station carries a voice-like modulation rather than recorded speech.
- Push workflow 50370750091 completed successfully for that commit: Release build with 0 warnings and 0 errors; 36 tests passed, 0 failed, 0 skipped.
- Pull-request workflow 50370759295 completed successfully for the same commit: Release build with 0 warnings and 0 errors; 36 tests passed, 0 failed, 0 skipped.
- The final documentation-only follow-up will be checked by CI as well. The desktop runtime audio test remains outstanding.
