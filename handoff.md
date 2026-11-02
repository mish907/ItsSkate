# Flick City handoff

Written 2026-10-29, updated 2026-11-02. Last feature commit: "Switch to URP and
make the skater look and ride more realistically", on the branch
`realism-update` (made from `main` at `c28dff5`, no remote). It isn't merged
into `main` yet. The Skate 3 look (below) is on top of it, **not committed
yet**. The changes to `ProjectSettings/GraphicsSettings.asset`,
`QualitySettings.asset` and the new `URPProjectSettings.asset` were already
there before it (the editor wrote them) and aren't part of it.

## Where things stand

- Unity **6000.3.27f1**, **Universal Render Pipeline 17.3** (since the realism
  update; it was the built-in pipeline before), Android (ARM64, IL2CPP),
  **linear colour space** (switched in `d88ec3a`).
- Everything is built from code at runtime. `Game.cs` bootstraps itself, and
  the scene is empty. See `README.md` for the player-facing feature list and
  controls.
- **An APK of the Skate 3 look is built**: `Builds/Skate3.apk` (34.2 MB,
  built 2026-11-02, from the uncommitted working tree). The realism update's
  APK was copied to `Skate3 (before Skate 3 look).apk` first. (The build log's
  total this time said 691 MB, not ~204, but the APK's size didn't change.)
  Older builds were renamed by the user: `Skate 0.1.apk`, `Skate 0.2.apk`,
  `Skate v0.3.apk` (the skater update) and
  `Skate3 (before skater update).apk`. `Builds/` is git-ignored. Burst now comes in with URP, so a build also leaves a
  `Flick City_BurstDebugInformation_DoNotShip` folder there; it isn't needed.
- **None of the updates has run on a phone yet.** The "Not verified" lists are
  the work that's left to check.

## Building and installing the APK

- In the editor: **Flick City → Build Android APK**, or **Build And Run On
  Phone (USB)**. From the command line (editor closed; about 4 minutes, but
  the first build after the URP switch took 15 while it compiled the shaders):

  ```bash
  "M:/Program Files/Unity/Editors/6000.3.27f1/Editor/Unity.exe" -batchmode -quit -projectPath "M:/Git/MyProjects/Skate3" -buildTarget Android -executeMethod FlickCity.EditorTools.BuildTools.BuildApkBatch -logFile build.log
  ```

- `BuildTools` runs `ProjectSetup` first, then writes `Builds/Skate3.apk`,
  **overwriting the last one**. Copy it to a new name first if you want to
  keep it.
- Look for `[Flick City] APK built:` in the log. The size printed there is
  Unity's uncompressed total (about 204 MB), not the APK file size.
- The APK is ARM64 / IL2CPP, app id `com.misha.flickcity`, version `0.1.0`
  (code 1, fixed by `ProjectSetup`). It's signed with this PC's Android debug
  key, so a new build installs over an older one built on the same PC. A build
  from another PC has to be uninstalled first.
- Install by copying the APK to the phone and opening it (allow installing
  unknown apps), or over USB with debugging on:

  ```bash
  "M:/Program Files/Unity/Editors/6000.3.27f1/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe" install -r "M:/Git/MyProjects/Skate3/Builds/Skate3.apk"
  ```

## The Skate 3 look (uncommitted, on `realism-update`)

The user asked for it to look like EA's *Skate 3*. It's inspired by it, not
copied: no logos, fonts, names or assets from the game. The changes are the
camera, the HUD, the grade, the sky and a little of the city.

| Area | Files | Summary |
|---|---|---|
| HUD | `Game/Hud.cs` (largely rewritten), `Game/Game.cs` | Laid out like the console skate games. The **trick line** is low in the middle: the combo in capitals, with the points and `X n` multiplier under it in the accent gold. It punches (scales up) when a trick joins. When a combo ends, `ComboEnded` keeps it on screen: banked rises as `+points` in gold, lost (bail) is red and struck through. A **location banner** (`ShowLocation`, from `Game.RespawnAtSpot`) slides in top left under a gold bar. It replaced the old spot-name flash. The score and speed are small in the top-left corner. Buttons are dark rounded pills (`GUI.DrawTexture` with a border radius). All HUD text goes through `Text()`: **condensed** to 0.8 width with `GUI.matrix` about its anchor (no font asset needed), with an outline and a drop shadow. `Accent`/`BailRed` are public statics. The help screen has gold headings |
| Camera | `Game/SkateCamera.cs` | Low view: height 0.6 (was 0.85), distance 2.3 (2.7), look height 0.85, look ahead 1.4 (2.5), FOV 72. On aspects wider than ~16:9 the vertical FOV is capped so the horizontal stays ≤ 112° (`MaxHorizontalFov`). Before, 76° vertical on a 20:9 phone was ~120° across. **Landing dip**: a spring (`dip`) kicked by the fall speed when Air → Ground. When a wall pushes the camera in, it now also rises (up to 1.2 m) to look over the rider's shoulder |
| Post | `Game/PostFX.cs` | Exposure 0.3, contrast 14, saturation 14, temperature 2 (was 7: the concrete looked beige), a cool-shadows / warm-highlights `ShadowsMidtonesHighlights`, bloom 0.5 at threshold 0.95, vignette 0.2. **Film grain removed.** **Lens distortion** −0.2 (barrel, a slight fisheye) only on the low camera, off on the Skater screen |
| Sky | `Shaders/FlickSky.shader` (new), `World/Sky.cs` (new), `Editor/ProjectSetup.cs`, `Resources/FlickCity_Sky.mat`, `Game/Game.cs` | A URP skybox: a gradient from the zenith blue to the horizon haze, the sun's disc and glow (HDR, so it blooms), and a cloud sheet in perspective from a 256² tileable FBM noise texture made at startup (`Sky.CloudNoise`, R shapes, G detail, contrast-stretched). The clouds drift slowly and thin out at the horizon. `Sky.Setup` instantiates the Resources material (so the shader ships), points `_SunDir` at the sun, and sets the **fog colour to the horizon colour**. Fog is now 50–420 m (was 80–320), so the far city fades into the sky. `ProjectSetup` switches the sky material's shader to `FlickCity/Sky` (it was `Skybox/Procedural`). `Game.OnDestroy` destroys the material and its texture. Sun a little whiter (1, 0.95, 0.86) at 1.5; ambient sky a little bluer |
| City | `World/CityBuilder.cs`, `World/Palette.cs` | Buildings over 24 m are **glass towers**: 2.5 m window bands every 3.5 m (thin wall between) and a glass lobby. Lower ones keep the 1.3 m bands. The window texture's mullions are crisp now (they were soft ramps). The School spot moved 1.5 m away from the building, so the low camera fits behind the rider |

### Verification that was done

- The temporary screenshot harness again (Windows build, 1600×900, deleted
  afterwards; a copy is in the session's scratch folder only). It ran the same
  script before and twice after: idle, push, roll, carve, kickflip pop/air/
  landing/bank, a kickflip + manual combo and its bank, a bail (an ollie with
  a ~60° spin → "Landed sideways"), the high camera, all 7 spots, the help
  screen and the Skater screen.
- Fixed from those: the help screen's gold bar touched the title; the School
  spawn put the camera in the rider's back.
- Batch builds: Windows (no errors) and the Android APK (see "Where things
  stand").

### Not verified yet

- **On a phone**: the HUD's text sizes and the condensed text's sharpness
  (IMGUI scales the glyphs sideways); the 112° cap on a 20:9 screen; the cost
  of the sky (two texture reads per sky pixel) and the startup time of the
  noise texture (256², ~1.4 M hash calls on the main thread).
- The landing dip and the over-the-shoulder rise in real play (seen in stills
  only).
- The fisheye on Low graphics (it's part of URP's uber post pass, so it should
  cost almost nothing).

## The realism update (URP, skater shading, riding posture; branch `realism-update`)

The user asked for it to look and ride like real life. They chose to stay in
Unity and move to URP (not rewrite in Unreal), and to keep the code-built,
customisable skater and make it more lifelike (not import a scanned model).

| Area | Files | Summary |
|---|---|---|
| Pipeline | `Packages/manifest.json`, `Editor/ProjectSetup.cs`, `Game/Settings/*.asset`, `Assets/UniversalRenderPipelineGlobalSettings.asset`, `Assets/DefaultVolumeProfile.asset`, `ProjectSettings/GraphicsSettings.asset` | URP 17.3 (it ships inside the editor, so no download). `ProjectSetup.EnsurePipeline` creates and **re-applies on every run** the pipeline asset: HDR, 4x MSAA, sun shadows 2048 in 4 cascades (splits 0.04/0.13/0.38 of 70 m, so the first covers ~3 m round the skater), soft shadows (medium), no additional lights, no probe atlas/blending, HDR colour grading. Renderer 0 (`_High`) has SSAO (depth+normals, radius 0.3, intensity 1.4, half res); renderer 1 (`_Low`) has none. URP made the global settings and default volume profile at `Assets/` root itself |
| Graphics toggle | `Game/Game.cs` | High/Low now set the pipeline asset (MSAA, cascades, shadow res and distance), the camera's renderer index and anti-aliasing (none with MSAA / FXAA), the sun's soft/hard shadows and the post. The asset's values are restored in `OnDestroy`, so play mode in the editor doesn't leave it changed |
| Post | `Game/PostFX.cs` (rewritten); `FlickPost.shader` and `FlickCity_Post.mat` deleted | A global URP `Volume` built in code: ACES, post exposure +0.25, contrast 8, saturation 4, white balance +9 (warm), bloom (threshold 1.1, 0.35), vignette 0.24, film grain (High). On the Skater screen a depth of field focused on the rider (bokeh on High, gaussian on Low). Camera dithering is on (`camData.dithering`) |
| World shader | `Shaders/FlickWorld.shader`, `World/Palette.cs` | Rewritten for URP (`UniversalFragmentPBR`, so it gets cascaded soft shadows, SSAO, SH ambient, the reflection probe and fog). Same triplanar detail, plus a **bump** from a second generated texture per pattern (`_DetailBump`, the slope of tone minus joints) blended "whiteout" style, strength `_Bump` per pattern (`Palette.BumpStrength`). Joints and wall grime also count as occlusion |
| Character shader | `Shaders/FlickCharacter.shader`, `Skater/MeshKit.cs`, `Skater/BodyBuilder.cs`, `Skater/BoardBuilder.cs` (`LookMaterials`) | Rewritten for URP with its own lighting per material. `MeshKit.Kind` (Plain, Skin, Hair, Cloth, Denim, Eye, Rubber, Knit) is looked up from each vertex colour (`MeshKit.SetKind`, registered in `BodyBuilder.Build`/`Face`/`Headwear`, default Cloth for the body) and written to **uv2.x**. Only the body material has `_Body = 1`; the board's parts ignore kinds. **Skin**: wrap lighting per channel (red wraps furthest), warm shadow edges, red glow when backlit. **Hair**: strand noise across `uv.x`, two Kajiya-Kay highlights along the strands (the strand direction is the mesh's v direction from screen derivatives). **Cloth/Denim/Knit**: `LookMaterials.Fabric` is now a 128² height atlas (R jersey, G 3/1 twill with warp slubs, B ribs, A creases) used as tone + bump (finite differences), creases as a little occlusion, and a grazing-angle sheen. Tangent frames come from `ddx`/`ddy` because the meshes have no tangents |
| Shoulders | `Skater/BodyBuilder.cs` (`Arm`, `Limb`) | The upper arm starts lower (t = -0.16, was -0.25) with a flatter cap (0.25), so the top of the arm no longer bulges over the shoulder like a ball |
| Riding | `Skater/SkaterRig.cs`, `Skater/Skater.cs` | Front foot angled -32° (was -18°). Hips go back over the heels as the knees bend (`-c*0.085`), weight a touch over the back foot, shoulders open 5° toward the nose. Rolling crouch is deeper (0.16 + up to 0.22 with speed). Carving: board rolls 9°/unit (was 6), hips shift and roll more, chest and spine lead into the turn, heel-side sits back (extra crouch), toe-side less so. **Ollie setup** (`RigState.Windup`, set while the trick stick is pulled back): back foot onto the tail kick, front foot back to mid-board (`OllieFront`/`OllieBack`). **Chained pushes**: a push that comes while the foot is still off the board (`pushTimer ≥ 0.75·PushTime`) swings it forward from where it is instead of from the board, so holding push looks like continuous pushing (before, every other push wasn't animated). Road **buzz** (board and body jitter with speed), a slow balance **sway**, drifting hands, elbows a little bent |

### Decisions and why

- **No motion blur.** URP's camera motion blur also blurs the rider the camera
  follows (it treats everything as static), which looked wrong in tests. Object
  motion vectors would fix that but cost a pass on phones.
- Additional lights are disabled in the pipeline and the shaders don't compile
  `_ADDITIONAL_LIGHTS` (the city has none). Adding street lights would need both.
- Our shaders declare a small keyword set (main light shadows/cascades, soft
  shadow qualities, SSAO, fog) to keep variants and build time down. A URP
  feature that needs another keyword (shadowmask, light layers, forward+) won't
  show on our materials until it's added.
- `ProjectSetup` forces the pipeline settings each time it runs, like the
  colour space. Change them in code, not in the inspector.

### Verification that was done

- Windows builds through a temporary screenshot harness (deleted again), before
  and after, same scripted run: Skater screen (body, face, legs, board), side-on
  riding (idle, push phases, roll, toe/heel carves, wind-up, pop, air, landing),
  the game camera (push, roll, carve, kickflip) and every spot.
- Fixed from those: crease lines far too strong (hoodie looked striped, jeans
  plaid), camera motion blur smearing the rider, asphalt too blue (ambient sky
  colour and white balance), shoulders bulging.
- Batch builds: Windows and the Android APK, no compile or shader errors (the
  only shader messages are URP's own terrain shaders missing optional
  dependencies, which the game doesn't use).

### Not verified yet

- **On a phone**: frame rate with URP High (SSAO, 4 cascades, 4x MSAA, bloom,
  grain, the character shader's 6 texture reads on cloth). If it's slow, first
  try SSAO off (renderer 1) or `renderScale` 0.8 in `ApplyGraphics`.
- Chained pushes and the ollie setup in real play (they were seen in stills only).
- Goofy with the new posture (the rig mirrors the same rider-space pose, so it
  should follow).

## The skater and customisation update (`c28dff5`)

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

- Batch compile for Android: clean. The APK build succeeded, with the
  `FlickCity/Character` shader compiled into it.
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
- Since the realism update it's a URP `Volume` made in code (see the table at
  the top). The old bloom chain and `FlickPost.shader` are gone.
- `exposure` is now URP's post exposure in stops (0.25), not a multiplier.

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
     `Texture2D.ReadPixels`. The realism update's harness wrote raw PPM (P6)
     files and turned them into PNGs and contact sheets with Python and PIL,
     which is simpler than a PNG writer.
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
  texture), taller on the glass towers. Cars are plain boxes. Trees are
  clumps of spheres.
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
- `PostFX` fields: exposure (stops), bloom, contrast and saturation (−100..100),
  temperature, vignette, fisheye. `Game.SetupLighting`: sun, ambient, fog
  distances. `Sky`: zenith and horizon colours (the horizon is also the fog
  colour); `FlickSky.shader`: cloud cover, scale and drift.
- `SkateCamera.Low`: height, distance, look height and ahead, FOV;
  `MaxHorizontalFov`; the landing dip's kick (0.3 × fall speed) and spring.
- `Hud`: `Condense` (0.8), `Accent`, the text sizes in `EnsureStyles`.
- `ProjectSetup.EnsurePipeline`/`EnsureRenderer`: shadows, cascades, MSAA, SSAO.
- `FlickCharacter.shader`: skin wrap (`wrap`), hair highlight powers, cloth
  bump and crease strengths, sheen. `LookMaterials.Fabric`: the weaves.
- `SkaterRig` constants: foot spots and angles (`FrontFoot`, `FrontYaw`,
  `OllieFront`/`OllieBack`), and in `Animate` the hip offsets, carve crouch,
  buzz and sway amounts.
- `Palette.DefineSurfaces`: per-surface tile size, tone, blotches, gloss
  variation, joints, grime, metallic.

## Gotchas

- URP made `Assets/UniversalRenderPipelineGlobalSettings.asset` and
  `Assets/DefaultVolumeProfile.asset` itself. Keep them: builds need the global
  settings.
- The character shader reads each part's material from **uv2**. A new body part
  painted a colour nobody registered with `MeshKit.SetKind` is cloth.

- Once, editing C# through a Python heredoc turned `\n` escapes inside strings
  into real newlines. Write edit scripts to a file, or use the editor tools.
- Batch mode fails if the editor has the project open.
- `-buildTarget Win64` changes the project's active target. Switch back to
  Android afterwards (building the APK does it too).
- During a build URP's performance-test package writes
  `Assets/Resources/PerformanceTestRunInfo.json` and removes it again. If a
  build is killed half way, delete the folder by hand.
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

1. Install `Builds/Skate3.apk` on a phone, play it, and work through the "Not
   verified" lists: frame rate, the Skater screen on a small screen, touch
   thresholds, timing windows and graphics defaults.
2. An option to mirror the trick stick for goofy riders.
3. More moves: darkslide, primo, no comply, body varials, reverts on
   quarter-pipe landings, pumping transitions.
4. A manual and grind balance meter.
5. Visuals:
   - Normal maps, or derivative bump, in `FlickWorld.shader`.
   - Window grids on facades.
   - Better cars and trees.
   - Bake the detail textures (and the cloud noise) in the editor to cut
     startup time.
6. More of the Skate 3 feel: a bone-break readout for slams, a
   replay/clip button, droppable kickers and rails, a mega ramp, a restyled
   Skater screen in the HUD's condensed capitals.
