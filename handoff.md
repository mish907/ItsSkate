# Flick City handoff

Written 2026-10-29. Last commit: `d88ec3a` "Add more tricks, late flips, grind
styles, realistic physics and graphics" (on `main`, no remote). The skater and
customisation update described first below is **not committed yet**.

## Where things stand

- Unity **6000.3.27f1**, built-in render pipeline, Android (ARM64, IL2CPP),
  **linear colour space** (switched in `d88ec3a`).
- Everything is built from code at runtime. `Game.cs` bootstraps itself, and
  the scene is empty. See `README.md` for the player-facing feature list and
  controls.
- The project compiles cleanly for Android in batch mode (no errors, no
  warnings in our code) with the skater update in place.
- **Neither update has run on a phone yet.** The "Not verified" lists are the
  work that's left to check.

## The skater and customisation update (uncommitted)

| Area | Files | Summary |
|---|---|---|
| Choices | `Skater/SkaterLook.cs` | `SkaterLook`: every option as an index, saved as JSON in PlayerPrefs (`look`), `Clamp` for old saves, `Randomize` (keeps the stance). `Wardrobe`: the option lists, names and colours |
| Body | `Skater/BodyBuilder.cs`, `Skater/MeshKit.cs` | One skinned mesh (~10k verts, 17 bones, one material, vertex colours): shaped torso, limbs that blend at the joints, hands, a face (eyes with iris/pupil/lids, brows, nose, lips, ears), 8 hair styles, beanie/pom/cap/backwards cap/helmet, 5 tops, 4 bottoms, socks, 3 shoe styles. Male/female, 3 heights, 3 builds |
| Board | `Skater/BoardBuilder.cs` | Deck mesh at the chosen width with UVs, procedural graphic (8 kinds, worn ends) and grip textures, trucks with hanger mesh/kingpin/bushings, lathe-turned wheels sized 52–60 mm |
| Shader | `Shaders/FlickCharacter.shader`, `Resources/FlickCity_Character.mat`, `Editor/ProjectSetup.cs` | Standard lighting × texture × vertex colour (A = smoothness). The setup creates the material so the shader ships |
| Rig | `Skater/SkaterRig.cs` | Rewritten around the skinned body: rider-space pose skeleton copied (mirrored for goofy) onto the bones; realistic push, idle (back foot on the ground), breathing, head looking into turns/around, spin twist, hair spring, showroom pose holding the board |
| Stance | `Skater/Skater.cs` | `IsFrontside` names spins, powerslides and grinds for goofy (and fakie spins) |
| Ragdoll | `Skater/Ragdoll.cs` | The skinned body rides on the ragdoll's parts (`SkinBody`) |
| Menu | `Game/CustomizeMenu.cs`, `Game/SkateCamera.cs`, `Game/Hud.cs`, `Game/Game.cs`, `Input/*.cs` | The Skater screen (IMGUI, Rider/Clothes/Board tabs), pauses the game, orbiting showroom camera framing the part being changed. **Skater** button, `Tab`, controller LB |
| Palette | `World/Palette.cs` | `Palette.Plain` for moving metal parts (no triplanar detail) |

### How the skater works

- **Rider space.** `Animate` works out every pose as if the rider were regular
  (facing rig +X, left foot toward the nose). The hidden `Pose*` transforms
  hold it, and `CopyPose` copies them onto the skinned `Bones`. For goofy,
  positions are mirrored (x → -x) and rotations become `Rx(180)·R·Rz(180)`;
  the mesh is built mirrored too (`BodyBuilder.Build(..., mirror)`), which
  makes the result an exact mirror image. The board's pose is mirrored as
  `M·R·M` (`SetBoard`). Physical inputs are converted on the way in: lean and
  yaws flip sign, `NearSide` flips.
- **Bind pose.** `PlaceBindPose` stands the pose skeleton on the ground with
  the same IK hints the game uses, `BodyBuilder` builds the mesh against those
  joints, and the bind poses are the bones' rig-local matrices. Change the arm
  or leg IK hints in both places, or the hands/knees twist.
- **Ragdoll.** Bones that aren't segments (chest, hands, hair) ride along on
  their segment's part (`SkaterRig.BoneSegment`).
- **Look changes** rebuild the body mesh and the board (`ApplyLook`): a few ms
  on PC, more on a phone, only while customising.

### Verification that was done

- Batch compile for Android: clean.
- A temporary screenshot harness (deleted again) in a Windows build: the
  Skater screen on all three tabs, the goofy stance preview, a lineup of 8
  different looks from the front, at an angle and from behind, face close-ups,
  board close-ups, shoes, and poses (regular and goofy standing, rolling, push,
  idle with the foot down, indy, manual, smith), riding in the park and a bail.
- Fixed from those: black blocks on faces (zero normals, see Gotchas), spiky
  crowns on hats and hair, stiff arms, oversized lips/nose/chin.

### Not verified yet

- **On a phone**: frame rate with the skinned body; the hitch when changing an
  option (mesh rebuild); IMGUI layout and touch targets of the Skater screen
  on small screens.
- **Goofy while actually skating**: trick and grind names were reasoned
  through, and goofy was only seen standing and in poses.
- The trick stick is the same for both stances (kickflip is still up-right).
  Real goofy players might expect it mirrored.

## What `d88ec3a` changed

| Area | Files | Summary |
|---|---|---|
| Trick list | `Skater/TrickBook.cs` | 18 flip tricks (`TrickId`), 15 grinds/slides (`GrindBook`), 8 grabs (`GrabBook`), names for flip + 180 combos (`TrickBook.SpinName`) |
| Trick stick | `Skater/FlickStick.cs` | Rewritten matcher: rim swings vs flicks through the middle, an upgrade window (kickflip → double → triple, shove-it → 360, ollie → impossible), late flicks in the air, flick speed → pop power, 8-way holds |
| Skater | `Skater/Skater.cs` | Late tricks, trick upgrades, grind selection with FS/BS and near side, per-grind/surface friction, powerslides, grip-limited carving with lean build-up, spin wind-up, sketchy landings |
| Rig | `Skater/SkaterRig.cs` | Procedural deck mesh (concave, kicks, ply edge), trucks that steer, spinning wheels, a pose per grind/slide/grab, powerslide and wobble |
| Score | `Skater/ScoreKeeper.cs` | `Add` returns a part index, `ReplacePart` (upgrades), `MergePart` (combo names, still counts as 2), `HoldSeconds` |
| Sound | `Skater/SkateAudio.cs` | Separate loops for metal grind, concrete grind, board slide, powerslide; a flick sound |
| Ragdoll | `Skater/Ragdoll.cs` | Copies the board's nested truck/wheel meshes |
| Graphics | `World/Palette.cs`, `Shaders/FlickWorld.shader`, `Game/PostFX.cs`, `Shaders/FlickPost.shader`, `Game/Game.cs` | Surface kinds with procedural detail textures drawn triplanar in world space; HDR + ACES tone mapping, bloom, grading, vignette, dither; realtime reflection probe; tuned sun/ambient/fog; High/Low graphics toggle |
| City | `World/CityBuilder.cs` | Crosswalks, granite plinths on buildings, leafier trees |
| Input/HUD | `Input/*.cs`, `Game/Hud.cs` | PC keys G V B Y P (new tricks), F2 / **Gfx** button, 4-column help screen |
| Setup | `Editor/ProjectSetup.cs`, `Resources/*.mat`, `ProjectSettings.asset` | Linear colour; `FlickCity_Base.mat` uses `FlickCity/World`; creates `FlickCity_Post.mat` so the post shader ships in the build |

## How the main pieces work

**Trick stick (`FlickStick.cs`).**
- The stick has 8 zones (0 = up, clockwise). A gesture is the list of zones
  visited on the rim (magnitude ≥ 0.6).
- A step of 3+ zones, or 2 zones while leaving the rim, is a *flick*.
  Anything smaller is a *swing*.
- `Read()` turns the zones into a `Shape`: start zone, how far it swung round
  from straight down, where it flicked to, any follow-up sweep, and any second
  flick back.
- `MatchShape()` is the trick table. Nollie gestures are matched by rotating
  the zones 180°.
- After a trick fires, the move is watched for 0.22 s. A new match worth more
  points is reported as `Upgraded`.
- In the air, a single-zone flick out and back within 0.24 s is a late trick
  (`LateFlick`).
- Holds report 8-way zones (`HoldZone`), which manuals, grabs and grinds use.

**Skater (`Skater.cs`).**
- `TryTrick` routes a trick by state. In the air it becomes a "Late" trick,
  ×1.3 points.
- `UpgradeTrick` swaps the trick in place, within 0.35 s of it starting.
- `AddSpin` merges a single flip + 180 into a named trick ("BS Flip").
- `StartGrind` works out:
  - sideways or straight;
  - fakie;
  - `cameFrom` (from lateral velocity, falling back to the offset from the rail);
  - `grindFS`, the rail being on the toe side before locking on;
  - `nearSide`, in the rig's +X;
  - `tailOver`, whether the nose points back where we came from, which makes
    it a lipslide.
- `GrindBook.Pick` maps the hold zone to a grind.
- The body sits `SkaterRig.GrindSink` / `SlideSink` below the rail top.

**Rig (`SkaterRig.cs`).**
- Rig space: the origin is at wheel contact, the nose points +Z, the rider
  faces +X (toe side).
- The board pose is a rigid move `x → poseR·x + poseT`, rotating about a pivot
  (the truck on the rail, the back wheels for manuals, and so on). It is
  smoothed every frame.
- `GrindPose` holds the per-grind rotations. `EndOnRail` shifts the whole rig
  so the nose or tail sits on the rail.
- Slides and powerslides move or yaw the rig root (`transform.localPosition` /
  `localRotation`).

**Surfaces (`Palette.cs` + `FlickWorld.shader`).**
- Each world colour is mapped (`Define`) to a pattern plus strengths. The
  detail texture (256², linear, mipmapped) is generated on first use.
  - The channels: R = tone, G = big blotches (sampled every ~25 m), B = gloss
    variation, A = joints (top faces only).
- Colours that aren't defined stay plain. The skater and cars rely on this,
  because triplanar mapping would swim on moving objects.
- **When you add a new world colour, `Define` it**, or it stays flat.

**Post (`PostFX.cs`).**
- The bloom chain starts at half resolution and goes 4 levels down.
- The final pass does the Narkowicz ACES fit, saturation, contrast, tint,
  vignette and dither.
- Keep `exposure` around 0.7–0.9: at 1.25 everything blew out.
- Bloom threshold is 1.8, so the HDR sky doesn't put halos around everything.

## Verification that was done

- Batch compile for Android: no errors, no warnings in our code.
- A temporary harness, since deleted, ran inside a Windows build:
  - **30/30 trick-stick gesture tests passed.** They covered every trick, the
    upgrades, late flicks, and holds that must *not* fire.
  - **Screenshots** of the help screen, gameplay (rolling, kickflip mid-flip,
    powerslide), all spots, street/aerial views, a lineup of all 15
    grind/slide poses, 8 grabs, manuals, and board close-ups.
  - They led to these fixes: lower exposure, a higher bloom threshold,
    dithering, weaker wall stains, darker concrete, and rounded shoe soles.

### Redoing that kind of check

1. Close the Unity editor; batch mode needs the project unlocked.
2. Add a component that starts when the command line has `-shots <folder>`. It
   overrides `SkateControls.Current` from `[DefaultExecutionOrder(-40)]` (after
   input, before the skater), drives the game and saves screenshots.
   - The project has no ScreenCapture or ImageConversion module, so use
     `Texture2D.ReadPixels` plus a small PNG writer. The old harness had an
     uncompressed one of about 50 lines.
   - For pose checks, call `SkaterRig.Build(t)` and `rig.Animate(0f, state)`
     on standalone transforms. No skater is needed.
   - For stick tests, feed synthetic stick paths into `new FlickStick()`.
3. Add an editor method that runs `ProjectSetup.Run(false)`, then
   `BuildPipeline.BuildPlayer(... StandaloneWindows64 ...)` to a folder outside
   the repo.
4. Build and run:

   ```bash
   "M:/Program Files/Unity/Editors/6000.3.27f1/Editor/Unity.exe" -batchmode -projectPath "M:/Git/MyProjects/Skate3" -buildTarget Win64 -executeMethod <YourBuildMethod> -logFile build.log
   ```

   ```bash
   <out>/FlickCity.exe -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -shots <folder>
   ```

5. Afterwards, delete the harness and switch back to Android:

   ```bash
   "M:/Program Files/Unity/Editors/6000.3.27f1/Editor/Unity.exe" -batchmode -quit -projectPath "M:/Git/MyProjects/Skate3" -buildTarget Android -executeMethod FlickCity.EditorTools.ProjectSetup.RunBatch -logFile android.log
   ```

## Not verified yet

- **On a phone at all.** Things to check there:
  - Touch feel. Grind and grab holds are now 45° slices, which may be too
    fiddly with a thumb. If so, widen them or require less precision.
  - Frame rate with High graphics (triplanar shader, HDR, 4× MSAA, 2 shadow
    cascades, bloom). Low graphics drops bloom, MSAA and cascades.
  - Startup time. About 11 detail textures are generated on the main thread at
    load.
- **Grinds while actually riding.** FS/BS, near side and boardslide-vs-lipslide
  are worked out from the approach. They were only reasoned through and
  pose-tested in isolation, not ridden onto rails.
- **Timing in real play:** the upgrade windows (0.22 s stick, 0.35 s skater),
  late flicks, and the sketchy-landing angles (18° / 50°).
- **Spin wind-up.** Popping while carving hard starts a spin (`spinWindup`
  0.5, decays at `spinAccel` when you let go). Watch for unwanted rotation on
  plain ollies out of carves.
- **Gamepad.** Right-stick spring-back after a flick could, in theory, trigger
  upgrades or late flicks.

## Known limits and conventions

- Frontside = counter-clockwise from above for a regular rider rolling forward;
  goofy and fakie each flip it (`Skater.IsFrontside`). Lipslides are
  named opposite to the approach side, the way skaters name them.
- Append to `TrickId` only. Keyboard shortcuts pass it as an int.
- Building windows are still horizontal glass bands (with frames in the
  texture). Cars are plain boxes. There are no normal maps or ambient
  occlusion.
- The help screen font is `u * 0.42`. Check it's readable on small phones.

## Tuning knobs

- `Skater` fields:
  - push speed and boost;
  - `maxCarveAccel`, `leanSpeed`;
  - powerslide speed and decel;
  - `airGravity`, `popSpeed`, `weakPop`;
  - `spinSpeed`, `spinAccel`, `spinWindup`;
  - bail thresholds.
- `FlickStick` fields: `outer`, `center`, `upgradeWindow`, `lateFlickTime`.
- `GrindBook` table: points, rate and friction per grind; `SurfaceFriction`
  per rail kind.
- `PostFX` fields: exposure, bloom, contrast, saturation, vignette, tint.
  `Game.SetupLighting`: sun, ambient, fog.
- `Palette.DefineSurfaces`: per-surface tile size, tone, blotches, gloss
  variation, joints, grime, metallic.

## Gotchas

- Once, editing C# through a Python heredoc turned `\n` escapes inside strings
  into real newlines. Write edit scripts to a file, or use the editor tools.
- Batch mode fails if the editor has the project open.
- `-buildTarget Win64` changes the project's active target. Switch back to
  Android afterwards.
- Statics (`Palette` caches, `GrindRail.All`, `LookMaterials`) reset in
  `SubsystemRegistration`, so play mode with domain reload off still works.
  Keep it that way for any new static cache.
- **Black squares on the skater** mean NaN pixels spread by the bloom. Two
  causes were found: `Vector3.normalized` returns zero below a length of 1e-5,
  so tiny parts (pupils, poles) got zero normals (`MeshKit` now normalises by
  hand); and near-mirror smoothness overflows half precision in HDR, so vertex
  gloss is capped at 0.68 (`MeshKit.Lin`).
- The screenshot harness needs `Application.runInBackground = true`, and even
  then the player crawled when its window wasn't in front. If a run stalls,
  run it again or split it into parts.

## Ideas for next steps

1. Build the APK, play on a phone, and tune the touch thresholds, timing
   windows and graphics defaults.
2. An option to mirror the trick stick for goofy riders.
3. More moves: darkslide, primo, no comply, body varials, reverts on
   quarter-pipe landings, pumping transitions.
4. A manual and grind balance meter.
5. Visuals:
   - Normal maps, or derivative bump, in `FlickWorld.shader`.
   - Window grids on facades.
   - Better cars.
   - Bake the detail textures in the editor to cut startup time.
