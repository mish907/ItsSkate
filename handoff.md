# Flick City handoff

Written 2026-10-29, updated 2026-11-03. Everything is on the branch
`realism-update` (made from `main` at `c28dff5`, no remote), not merged into
`main` yet. The commits on it, oldest first: "Switch to URP and make the
skater look and ride more realistically", "Give the game a Skate 3 style look"
(`565b0e6`), **version 0.6** (`315b210`: real people, the World Spots map and
the menu), **version 0.7** (`66920ec`: a forgiving trick stick, the fakie
push, the trick list) and **version 0.8** (`157f0f8`: tricks as shove-it +
flip, and a switch button). Each version commit includes the version bump in
`ProjectSettings/ProjectSettings.asset`. The editor's own URP changes to
`ProjectSettings/GraphicsSettings.asset` (linear light intensity and colour
temperature), `QualitySettings.asset` (4x MSAA, no LOD cross-fade) and the new
`URPProjectSettings.asset` sat uncommitted for a while and were committed
after 0.8, at the user's request.

## Where things stand

- Unity **6000.3.27f1**, **Universal Render Pipeline 17.3** (since the realism
  update; it was the built-in pipeline before), Android (ARM64, IL2CPP),
  **linear colour space** (switched in `d88ec3a`).
- Everything is built from code at runtime. `Game.cs` bootstraps itself, and
  the scene is empty. See `README.md` for the player-facing feature list and
  controls.
- **The APK of version 0.8 is built**: `Builds/Skate v0.8.apk` (44.5 MB,
  built 2026-11-03; tricks as shove-it + flip, and the switch button), and
  `Skate v0.7.apk` / `Skate v0.6.apk` are still there. APKs are
  named after the version, so the older ones stay: `Skate3.apk` is the Skate 3 look, `Skate3 (before Skate 3 look).apk`
  the realism update; the user named the rest (`Skate 0.1.apk`,
  `Skate 0.2.apk`, `Skate v0.3.apk` = the skater update,
  `Skate3 (before skater update).apk`). `Builds/` is git-ignored. Burst comes
  in with URP, so a build also leaves a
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

- `BuildTools` runs `ProjectSetup` first, then writes
  `Builds/Skate v<version>.apk`. **For a new release, raise `Version` and
  `VersionCode` in `ProjectSetup.cs`** (they're applied on every setup run),
  or the build overwrites that version's APK.
- Look for `[Flick City] APK built:` in the log. The size printed there is
  Unity's uncompressed total (hundreds of MB), not the APK file size.
- The APK is ARM64 / IL2CPP, app id `com.misha.flickcity`, version `0.8`
  (version code 8; 0.7 was 7, 0.6 was 6, before that 0.1.0 / 1). It's signed with this PC's Android debug
  key, so a new build installs over an older one built on the same PC. A build
  from another PC has to be uninstalled first.
- Install by copying the APK to the phone and opening it (allow installing
  unknown apps), or over USB with debugging on:

  ```bash
  "M:/Program Files/Unity/Editors/6000.3.27f1/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe" install -r "M:/Git/MyProjects/Skate3/Builds/Skate v0.8.apk"
  ```

## Version 0.8: tricks as shove-it + flip, and a switch button

Commit `157f0f8`, APK `Builds/Skate v0.8.apk`. The user drew how combined tricks should go on the stick (three pictures):
**360 flip** = left, round the bottom to straight back, flick up-right (a 360
BS shove-it + a kickflip); **"Backside 180 heelflip"** = back, a little round
to the right, flick up-left (a 180 BS shove-it + a heelflip; the game calls it
the **Inward Heelflip**, its usual name); **varial kickflip** = back, a little
round to the right, then on up to up-right. "This logic must apply to all the
tricks." They also asked for a button to ride switch.

| Area | Files | Summary |
|---|---|---|
| Matcher | `Skater/FlickStick.cs` | Rebuilt round the user's rule. The swing round the rim before any flick is the **shove-it**: direction from the swing (round the right = BS, left = FS); **360** when it started on the far side (≥ 50° round the other way from straight back) and swept ≥ 35° (and ≥ 100° together), else **180** when it swept ≥ 30° and ended ≥ 25° past straight back. Measured in degrees (`startAngle`, `angles[]`, unwrapped), so drift isn't a shove-it. The **flip** is where it goes next: NE/E kickflip, NW/W heelflip, N none (`Combine`). Pure swings (no flick) still use zones: reaching the side (E/W) fires the shove-it, carrying on to the corner above (NE/NW) upgrades it to the varial/360 flip. Moves may start on a side only to swing down round the bottom (`Starts`). Letting go mid-swing gives the shove-it (360 once ≥ 20° past straight back, 180 once ≥ 45° past). `quickSwing` is gone. **Straight flicks**: a ring of the last 48 samples; on each new zone, `StraightFrom` finds where the straight line the stick came along began (bowing ≤ `straightness` 0.12); if it crossed ≥ 3 zones (or 2 through the middle), the zones it clipped come out and it's a flick, and either way a flick's swing ends where its line began (`StraightenFlick`). Without this a kickflip flicked to 65°, or from a pull a little to one side, stayed on the rim and read as a varial (0.7 read it as a shove-it) |
| New tricks | `Skater/TrickBook.cs` | `Hardflip360` "360 Hardflip" (FS 360 + kickflip) and `InwardHeelflip360` "360 Inward Heelflip" (BS 360 + heelflip), 900 points, appended to the enum |
| Old gestures now mean | | S → round the right to E = BS shove-it (was round to NE); W → round the bottom to E = **BS 360 shove-it** (was the 360 flip); S → round to NE = varial kickflip; SW → flick NE is a kickflip now (was the varial) |
| Tests | `Editor/FlickStickTests.cs` | Rewritten for the new moves: **60/60 pass**, including the three drawings and five rim-clipping kickflips/heelflips (with `StraightenFlick` switched off, exactly those five fail as varials) |
| Switch | `Skater/Skater.cs`, `Skater/SkaterRig.cs`, `Input/*`, `Game/Hud.cs` | `Skater.ToggleSwitch` (on the ground, not in a manual or powerslide): `switchStance` flips and the rig is mirrored like the other stance (`SkaterRig.SetSwitch`, `Goofy = look.Goofy != switched`), so everything rider-relative (stick, grabs, grinds, FS/BS names, pushing foot) follows. Rolling forward the rider **hops and spins round** (`turnTimer`, 0.32 s, 0.13 m hop, chest first past the nose; done in `CopyPose(turn, hop)` on the bones, the board stays). **Rolling fakie** the feet are already the switch way round, so the board's direction is flipped (`forward`, `speed`) and only the posture changes. `look_` is negated so the head stays put. The code-built body needs a mirrored mesh: `bodyMeshes[2]`, built the first time (`UseBodyMesh`). Respawn goes back to the natural stance. **Names** by which foot pops which end (`StartTrick`): switch + normal flick = "Switch", switch + nollie flick = "Fakie" (it is, physically), switch rolling backward + normal = "Nollie"; manuals and grinds get "Switch". HUD: a **SWITCH** pill left of CAM, gold while switch; the speed line says SWITCH. Keys: `Alt`; pad: X/West |
| Trick list | `Game/TrickList.cs` | New tab **SHOVE-IT + FLIP** (8 cards: 180s on top, 360s below); Flip tricks now has the four shove-its and loses the combos. Help screen (`Hud.DrawHelp`) and README rewritten to match |

### Verification that was done

- The trick stick tests (above), in the editor.
- The screenshot harness again (copied from an earlier session's scratch folder
  into the project for a Windows build, deleted again), with a `switch` script,
  side on from a fixed side, for a real person and the built body: rolling
  regular, five frames of the hop-turn (feet leave the board, the chest swings
  past the nose, done in ~0.2 s, landing the other way round), riding switch, a
  "SWITCH KICKFLIP 450", a switch push, back to regular, and rolling fakie →
  switch (same feet, same facing, only the label and head change). The built
  body's mirrored mesh skins correctly. Also the trick list's first two tabs
  and the help screen; the 360 cards' text was cut off and was shortened (not
  re-shot).
- The APK build (`Version` "0.8" / `VersionCode` 8 in `ProjectSetup.cs`): no
  compile or shader errors.

### Not verified yet

- **On the phone.** Whether the new 360 flip and varials feel right with a
  thumb; whether `straightness` 0.12 is right for a real thumb's flick (a flick
  that bows more than that past three zones reads as a swing).
- A BS shove-it fires as soon as the swing reaches the side. When a kickflip's
  flick clips E on its way to NE, a BS shove-it fires for a frame or two and is
  then upgraded to the kickflip (the board barely starts turning).
- Fakie → switch swaps which foot is the front one in the rig, so the feet's
  angles (front -32°, back 4°) jump on that frame. The shots couldn't show it
  (a ledge hid the feet); there's no hop to cover it, unlike the forward turn.
- Gamepads: a pad sends no release, so a shove-it swing that springs back to
  the middle before reaching the side fires nothing (on touch, letting go
  finishes it). A full swing to the side fires either way.
- The 360 cards' shortened text on the SHOVE-IT + FLIP tab, and the switch
  pill's tap target on a real phone.

## Version 0.7: the trick stick, the fakie push and the trick list

The user played 0.6 on their phone: tricks were hard to do with a thumb (360
flips sometimes didn't happen at all), pushing while rolling fakie used the
wrong leg, and they asked for a trick list with a picture of each move, like a
Skate guide's chart (they sent one).

| Area | Files | Summary |
|---|---|---|
| Trick stick | `Skater/FlickStick.cs`, `Editor/FlickStickTests.cs` (new, kept) | Found with the tests: flicks landing a zone wide did nothing or turned into shove-its, a thumb lifting off mid-flick lost the flick (**the release position was ignored**), curved 360 flips that cut inside the rim fell apart, and 360/laser flips only counted from exactly left/right. Now: the release position is tracked like any other (carried on two frames if the thumb was still moving fast), the rim starts at 0.5 (was 0.6), kickflip-family flicks may land up-right **or right** (heelflips up-left or left; varials and hardflips too), a quick half swing from straight back to one side let go within `quickSwing` (0.16 s) is a kickflip/heelflip instead of a shove-it, and 360 flips may start down-left (laser flips down-right), on the swing and on release. The stick's code was split into `Update` and `Track` |
| Tests | `Editor/FlickStickTests.cs` | 40 thumb paths at 60 fps (clean moves, sloppy ones, and holds that must not fire): **27/35 passed before, 40/40 after**. Menu **Flick City → Test Trick Stick**, or `-executeMethod FlickCity.EditorTools.FlickStickTests.RunBatch` (exit code 1 on a failure; `FLICK_TEST_OUT` env var = report file). Runs in the editor in a minute, no build. Add a case for any gesture that feels wrong on the phone |
| Fakie push | `Skater/SkaterRig.cs` | `Push()` remembers whether the rider was rolling fakie (`pushFakie`, from the last `RigState.Fakie`). Fakie, the **front foot** steps off, plants and sweeps toward the nose (the push mirrored in Z), the back foot stays and turns to point at the tail (`backYaw` → 64), the hips, spine and chest turn toward the tail and the weight goes back (the `turn` terms × `zs`), and the arms swing the other way. The front foot now has a ground blend like the back foot's (`frontGround`). Chained pushes only chain with the same foot (`lastPusher`) |
| Trick list | `Game/TrickList.cs` (new), `Game/GameMenu.cs` (`Page.Tricks`), `Game/Ui.cs` | Menu → **TRICK LIST**: tabs Flip tricks (14), Nollie & late (8), Grabs (8), Grinds (9), Slides & manuals (7), four cards across, each a picture plus the name and how. Pictures are 96² textures drawn in code the first time: the stick's ring, the move as gold strokes (lines and arcs in stick angles, 0 = up, clockwise), a dot at the start, arrowheads, or a big dot to hold at. They're written from `FlickStick`'s, `GrabBook`'s and `GrindBook`'s rules, so **change them together**. Long names shrink to fit (`CalcSize`); `Ui.Text` can leave the outline off (dark text on the gold tab) |

### Verification that was done

- The trick stick tests (above), in the editor.
- The screenshot harness (Windows; deleted again): every trick list tab, the
  main menu with the new item, a push rolling forward, and six frames of a
  push rolling fakie (the speed set negative by reflection), side on.
- The long-name shrink and the tab outline were changed after those shots and
  only checked by compiling (in the APK build).
- The APK build: no compile or shader errors.

### Not verified yet

- **On the phone**: whether the stick now feels right with a thumb. The tests
  model a thumb, they aren't one. If a move still fails, write it down as a
  path (`To`, `Arc`, `LiftAt`) in `FlickStickTests` and tune against it.
- Gamepad sticks with the lower rim (0.5): a stick that springs back and
  overshoots past half way could be read as part of a move. (Pads never send a
  release, so the release handling doesn't touch them.)
- The fakie push in real play (only stills, with the speed forced).

## Version 0.6: real people, World Spots and the menu

The user asked for the player to look and move like a real human, for a second
city of real-world skate spots (San Francisco, LA, Barcelona and London, the
East Coast, and Israel), and for a menu. For the skater they chose a real 3D
person over pushing the code-built body further (asked in this session), and
approved downloading four Microsoft Rocketbox avatars (MIT licence).

| Area | Files | Summary |
|---|---|---|
| People | `Resources/Skaters/<Folder>/` (fbx + 7 PNGs each, `ROCKETBOX_LICENSE.txt`), `Editor/HumanImport.cs` | `Male_Adult_04` (jacket, cargos), `Male_Adult_09` (black tee, jeans), `Female_Adult_12` (hoodie, shorts), `Female_Adult_08` (grey tee, jeans) from github.com/microsoft/Microsoft-Rocketbox. Each file holds one skinned mesh (~8-9k triangles, 80 bones, 3 submeshes: 0 body, 1 head, 2 hair/lash cards with alpha). The 2048² TGAs were shrunk to 1024² PNGs and renamed (`body_color`, `body_normal`, `body_specular`, `head_*`, `opacity_color`), about 7 MB a person. `HumanImport` (an `AssetPostprocessor`, `GetVersion` 2): Generic rig, no animation/materials/cameras/blendshapes, imported normals + Mikk tangents, textures ≤1024, normal maps marked, specular linear |
| Driving them | `Skater/HumanBody.cs` (new), `Skater/SkaterRig.cs`, `Skater/Ragdoll.cs` | No animation of their own: `HumanBody.Pose` (called at the end of `SkaterRig.CopyPose`) follows the rig's skinned bones, already mirrored for goofy. **Torso**: pelvis, spine, spine1 (half way), spine2, neck (40 %), head take the rig's rotations times offsets measured in the bind pose (the rig's torso and feet stand square to the rig there). The pelvis is moved so the middle of its hip joints sits on the rig's. **Limbs**: two-bone IK from the person's own shoulder/hip to the rig's wrist/ankle, bending toward the rig's elbow/knee (`LookRotation(dir, bend) * offset`, offsets from the bind pose with knees bending forward, elbows back). Feet copy the rig's foot rotation, hands keep their bind wrist. Regular rides the left side in front, goofy the right. At setup the thighs move to the pelvis and the clavicles to Spine2 (the library hangs them off the spine and neck), the fingers are curled a little, and **the rig's `BodyDims` are measured from the person** (`HumanBody.Dims`): so the animation's targets are reachable and the feet stay on the board. Bails: `SkinOnto` re-skins the person's meshes to new bones riding on the ragdoll parts (bone → `RigBone` by name, nearest mapped ancestor for fingers and face) |
| Look choice | `Skater/SkaterLook.cs`, `Game/CustomizeMenu.cs` | `SkaterLook.Person` (default 1, so old saves get a real person): 0 = build your own, 1-4 = `HumanBody.People`. A **Person** row heads the Rider tab; the body, face, hair and clothes rows only show for "Build your own" (the Clothes tab shows a note otherwise; up/down guard against an empty tab). Height and stance work for both. Random keeps a real person real |
| Shader | `Shaders/FlickHuman.shader` (new), `Resources/FlickCity_Human.mat` (made by `ProjectSetup`) | URP PBR: colour, normal map, specular read as smoothness (0.12 + spec·0.5). Skin wrap like the character shader on the head (1) and a little on the body (0.25), with a weak backlight glow. `_ALPHATEST_ON` (multi_compile_local, set by `HumanBody`) for the hair/lash cards: cut out, both sides (`_Cull` 0). Own shadow/depth/depth-normals passes. **Hair casts no shadow and no SSAO**: its strand alpha speckled the skin under it |
| World Spots | `World/WorldSpots.cs` (new), `World/CityBuilder.cs` (helpers now `internal`, `Seed`), `World/Palette.cs` | The same 4×4 grid and streets as Flick City, walls on three sides, a quay wall (grindable) and the sea along the north. One spot per block, built from memory of the layouts, no artworks (no LOVE sculpture). South row: Hollywood High 16 (2.64 m, centre rail), El Toro 20 (3.2 m, rail on one side), Carlsbad gap (4 m over a path onto a bank), Hayarkon skatepark. Then MACBA (white museum, the long marble front ledge, 3 stairs, bump to bar), Southbank (roof slab on pillars, banks, graffiti panels), Love Park (upper plaza, fountain, steps, granite ledges), Brooklyn Banks (brick banks, wall on top, bridge deck). Then Hubba Hideout, Wallenberg 4 (four 0.5 m steps off a 2 m yard), Tel Aviv Museum of Art, Safra Square (Jerusalem stone, palms, stairs with a centre rail). North: Pier 7 (rows of ledges), EMB (brick, platform and steps, fountain of tubes), Tel Aviv Port (wooden deck with rollers, big wooden steps), Rabin Square (city hall on columns, terrace steps, pool). The spot list runs SF, LA, Barcelona, London, East Coast, Israel. New palette surfaces: brick paving, marble, Jerusalem stone, museum white, palm leaves |
| Menu | `Game/GameMenu.cs` (new), `Game/Ui.cs` (new), `Game/Hud.cs`, `Game/Game.cs`, `Game/SkateCamera.cs`, `Game/PostFX.cs`, `Input/SkateControls.cs` | The game opens on it (title) and `Esc` / Start / the **MENU** button bring it back (pause). Pages: Main (Skate or Resume, Map, Spots, Skater, Settings, How to play, Quit), Map, Spots (two columns), Settings (graphics, camera, sound). Reads taps, clicks, keys and the pad itself; `SkateControls` gives the game an empty frame while it's up. Behind it the camera circles the rider (`SkateCamera.attract`) with the Skater screen's depth of field; the game runs while the rider just stands there, otherwise it's paused. Skater and How to play come back to the menu when closed. `Ui` holds the HUD's condensed outlined text, fills, pills and a gradient fade, shared by both. The HUD's buttons are now MENU, RESET and CAM. `Game` keeps the map and spot (and sound) in PlayerPrefs (`map`, `spot`, `sound`); `LoadMap` switches the old map off, builds the new one, re-renders the reflection probe and unloads unused assets |
| Version | `Editor/ProjectSetup.cs`, `Editor/BuildTools.cs` | `Version` "0.6" / `VersionCode` 6, applied on every setup run; the APK is `Builds/Skate v0.6.apk` |

### Verification that was done

- The screenshot harness again (Windows, 1600×900; deleted again, a copy is in
  the session's scratch folder only), now with a side-on and a face camera
  (set in `RenderPipelineManager.beginCameraRendering`) and `-person`,
  `-goofy`, `-script tour|body|world` switches:
  - Two people side on (regular and goofy): standing, three push phases,
    rolling, heel and toe carves, ollie pop and air, landing, manual, stopped,
    a bail on the ragdoll, the Skater screen. Feet stay on the board, knees and
    elbows bend the right way.
  - The menu's pages, both maps' titles, the pause menu, and every World Spots
    spot at its start and after a push; Hollywood High 16 ridden off.
  - Fixed from those: speckled skin (hair-card shadows and SSAO), too strong a
    backlight glow, long spot names cut off in the banner, Hollywood High's and
    Safra Square's start points lined up with the centre handrail (the push
    slammed into it), banding in the menu's fade.
- Batch builds: Windows and the Android APK, no compile or shader errors.

### Not verified yet

- **On a phone**: frame rate with a real person (8-9k triangles, 3 materials
  with 3 textures each), memory with four people's textures in Resources,
  touch on the menu, how long switching maps takes (both maps build in code).
- The movement is still the rig's procedural animation, now on a real body.
  There are no motion-capture clips for skating in the Rocketbox library, so
  truly natural motion would need mocap (for example from Mixamo, which needs
  the user's Adobe login).
- Stance and grind/grab poses on the real people were checked in stills only;
  arms can stretch where the person's arms are shorter than the rig asks for.
- The World Spots spots are not ridden end to end: gaps, stair heights and
  run-up lengths are worked out, not tested. The 16 and 20 stairs may need a
  longer run-up to clear.

## The Skate 3 look (commit `565b0e6`)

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

**Trick stick (`FlickStick.cs`, as of 0.8).**
- The stick has 8 zones (0 = up, clockwise). A gesture is the list of zones
  visited on the rim (magnitude ≥ `outer`, 0.5), each with the stick's
  unwrapped angle last seen there and the sample it was reached at. The last
  48 samples are kept in a ring (`path`).
- A step of 3+ zones, or 2 zones while leaving the rim, is a *flick*.
  Anything smaller is a *swing*. On each new zone `StraightenFlick` looks back
  for the straight line the stick came along: one that crossed 3+ zones (or 2
  through the middle) is a flick even if it clipped the rim, and the zones it
  clipped are removed.
- `Read()` turns the zones into a `Shape`: start zone and angle, the swing
  before any flick (in zones and in degrees), where it flicked to, any
  follow-up sweep, and any second flick back.
- A trick is a shove-it plus a flip. `ShoveOf` reads the shove-it from the
  swing (BS round the right, FS round the left; 360 from the far side round
  the bottom, else 180); the flick target is the flip (NE/E kickflip, NW/W
  heelflip, N none); `Combine` names the pair. Without a shove-it, a flick
  from the back is a plain flip (double/triple from the follow-up sweep, an
  impossible from a flick back down). A pure swing fires the shove-it at the
  side and the varial / 360 flip at the corner above. `Starts` only lets a
  move start on a side if it swings down round the bottom.
- Nollie gestures are matched by rotating the zones (and angles) 180°.
- After a trick fires, the move is watched for 0.22 s. A new match worth more
  points is reported as `Upgraded`.
- Letting go mid-swing finishes a shove-it (`ReleaseShape`); still pulled back
  is an ollie.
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
- `ToggleSwitch` flips `switchStance` and has the rig stand the other stance's
  way round. Rolling fakie it also turns `forward` and `speed` round, so the
  rider ends up rolling forward with the same feet.
- `StartTrick` names a trick by which foot pops which end: the usual back foot
  on the trailing end is plain, the front foot on the leading end "Nollie",
  the back foot on the leading end "Fakie", the front foot on the trailing end
  "Switch". Riding switch swaps the feet.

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
- `Goofy` is `look.Goofy != switched`: riding switch mirrors the rig exactly
  like the other stance. The real people just pick the other limbs; the
  code-built body needs a mirrored mesh, cached per way round in
  `bodyMeshes` (built on the first switch, cleared by `ApplyLook`).
- `CopyPose(turn, hop)` can spin and lift the whole body over the board (the
  switch hop-turn, `TurnTime` 0.32 s) without touching the board.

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
  goofy, switch and fakie each flip it (`Skater.IsFrontside`, through
  `rig.Goofy`). Lipslides are named opposite to the approach side, the way
  skaters name them.
- The trick stick is rider-relative in every stance: kickflip is up-right for
  goofy and for switch too.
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
- `FlickStick` fields: `outer`, `center`, `fullPull`, `gestureTimeout`,
  `upgradeWindow`, `lateFlickTime`, `straightness` (how far a flick may bow).
  In `ShoveOf`: a 360 needs ≥ 50° start on the far side, ≥ 35° swept and
  ≥ 100° together; a 180 ≥ 30° swept and ≥ 25° past straight back. In
  `ReleaseShape`: letting go finishes a 360 at ≥ 20° past, a 180 at ≥ 45°.
  Re-run `FlickStickTests` after any change.
- `SkaterRig.TurnTime` and the 0.13 m hop in `Animate` (the switch turn).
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
- The latest copy of the harness (with `-script switch|tricks|body|world|tour`)
  is outside the repo, in Claude's temp folder:
  `C:\Users\Misha\AppData\Local\Temp\claude\M--Git-MyProjects-Skate3\d1d62142-2b5a-4f66-9881-9f70b2c03c06\scratchpad\harness\`
  (`ShotHarness.cs` goes in `Assets/Game/Scripts/`, `ShotBuild.cs` in
  `Assets/Game/Editor/`, build with `-executeMethod
  FlickCity.EditorTools.ShotBuild.Build -shotsOut <folder>`; `sheet.py`
  makes contact sheets). Temp folders can be cleared, so don't count on it.
  Delete both files and their `.meta`s before committing.
- A `Unity` process with no window is Unity Hub's own `unity.exe`, not the
  editor. Whether the project is open shows in `Temp/UnityLockfile`.

## Ideas for next steps

1. Install `Builds/Skate v0.8.apk` on a phone, play it, and work through the "Not
   verified" lists: the new shove-it + flip moves with a thumb, the switch
   button, frame rate, the Skater screen on a small screen, touch thresholds,
   timing windows and graphics defaults. Any move that comes out wrong goes
   into `FlickStickTests` as a path first.
2. An option to mirror the trick stick for goofy riders (and for switch).
3. More moves: darkslide, primo, no comply, body varials, reverts on
   quarter-pipe landings, pumping transitions.
4. A manual and grind balance meter.
5. Motion capture for the real people (push, ollie, landing, idle) blended
   with the IK, and more people.
6. Visuals:
   - Normal maps, or derivative bump, in `FlickWorld.shader`.
   - Window grids on facades.
   - Better cars and trees.
   - Bake the detail textures (and the cloud noise) in the editor to cut
     startup time.
7. More of the Skate 3 feel: a bone-break readout for slams, a
   replay/clip button, droppable kickers and rails, a mega ramp, a restyled
   Skater screen in the HUD's condensed capitals.
