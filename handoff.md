# Flick City handoff

Written 2026-10-29, updated 2026-12-16. Everything was done on the branch
`realism-update` (made from `main` at `c28dff5`) and was **merged into `main` on 2026-12-06** (a
fast-forward, no merge commit), so `main` now has all of it and is the branch to work on. On GitHub as
`mish907/ItsSkate` (remote `origin`, https://github.com/mish907/ItsSkate), **public since 2026-12-08**. Before it went
public, the whole history was rewritten so every commit and tag uses the GitHub no-reply address
`152082670+mish907@users.noreply.github.com` (all commit ids changed; the ones in these notes were updated), and this
repo's own `user.email` is set to that address so new commits keep it. The old private repo, with the old history and
the old email, was renamed `mish907/ItsSkate-old` (still private; it can be deleted once nothing is needed from it),
and the new public `ItsSkate` was made from scratch so no old commit can be reached from it. The releases v0.17-v0.19
were re-created there from the same APKs (same files, same notes; their dates are now 2026-12-08). The commits, oldest first: "Switch to URP and make the
skater look and ride more realistically", "Give the game a Skate 3 style look"
(`565b0e6`), **version 0.6** (`315b210`: real people, the World Spots map and
the menu), **version 0.7** (`66920ec`: a forgiving trick stick, the fakie
push, the trick list), **version 0.8** (`157f0f8`: tricks as shove-it +
flip, and a switch button), **version 0.9** (`47bd295`: the legs: pushing,
ollies and flips, and the same pushing foot in every stance), **version 0.10**
(`70fa3c3`: the arms and hands), **version 0.11** (`3890380`: real-life scale physics,
no crashes from small turns, the posture compared with Skate 3) and **version 0.12** (`efa531b`: a real-looking city,
challenges against the computer or a friend, spot goals), **version 0.13** (`c772381`: wall rides, grinds only
when you push the stick, tail and nose grinds, manual fixes, the switch button by the stick), **version 0.14**
(`1bfb5b0`: the trick board and tilt steering, the default phone controls), **version 0.15** (`43235c3`: Skate
It's whole trick list) and **versions 0.16 and 0.17** together (`9acd540`: Paris, Rio and Shanghai, the park editor,
the playtest checklist and Show FPS; one commit because they change the same files). **Version 0.18** (Hebrew and
Russian) is the commit "Version 0.18: Hebrew and Russian", tagged `v0.18`. **Version 0.19** (Learn to skate) is
`73df196` ("Learn to skate: ...") and then the commit "Version 0.19: Learn to skate" (the version bump and these
notes), tagged `v0.19`. Each version commit
includes the version bump in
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
- **The APK of version 0.41 is built**: `Builds/Skate v0.41.apk` (85.4 MB, built 2026-12-27 in 4.8 minutes with
  `-nographics`; the big quarter bail fixed; same debug key; its IL2CPP metadata has DeckBehindLip and SlipOffDeck and
  no test harness). Tag `v0.41`, and on the GitHub release v0.41.
  **The APK of version 0.40**: `Builds/Skate v0.40.apk` (85.4 MB, built 2026-12-27 in 5.9 minutes with
  `-nographics`; DROP, the balance lesson, kickers launching; same debug key; its IL2CPP metadata has DropPieces,
  RampLip and PopOffLip and no test harness). Tag `v0.40`, and on the GitHub release v0.40.
  **The APK of version 0.39**: `Builds/Skate v0.39.apk` (85.4 MB, built 2026-12-20 in 3.3 minutes with
  `-nographics`; Settings → Left-handed; same debug key; its IL2CPP metadata has LeftHanded and no test harness).
  Tag `v0.39`, and on the GitHub release v0.39.
  **The APK of version 0.38**: `Builds/Skate v0.38.apk` (85.4 MB, built 2026-12-20 in 5.8 minutes with
  `-nographics`; Settings → Balance; same debug key; its IL2CPP metadata has BalanceLevel and no test harness). Tag
  `v0.38`, and on the GitHub release v0.38.
  **The APK of version 0.37**: `Builds/Skate v0.37.apk` (85.4 MB, built 2026-12-16 in 5.1 minutes with
  `-nographics`, no GPU crash; the balance meter; same debug key; its IL2CPP metadata has BalanceMeter and no test
  harness). Tag `v0.37`, and on the GitHub release v0.37.
  **The APK of version 0.36**: `Builds/Skate v0.36.apk` (85.4 MB, built 2026-12-16 in 17.4 minutes, longer
  than usual because the project had been switched to Windows for screenshots and back; the menu by categories, the
  career, the extra pieces at the spots; signed with the same debug key). Another session was writing a balance meter
  in the same folder during the build; the APK's IL2CPP metadata has none of it (no BalanceMeter, no balanceOn). Tag
  `v0.36`, and on the GitHub release v0.36.
  **The APK of version 0.35**: `Builds/Skate v0.35.apk` (85.4 MB, built 2026-12-16 in 5.3 minutes; the
  no comply, the darkslide and the primo, and the trick board drawn darker; tag `v0.35`, and on the GitHub release
  v0.35. Unity's batch build ended with exit code 21, a d3d12 "device removed" crash in the performance-testing
  package's post-build refresh, after Gradle had finished and the APK was copied out; the APK verifies with
  apksigner, same debug certificate as 0.34). `Builds/Skate v0.34.apk` (85.4 MB, built 2026-12-16 in 4.5 minutes; the
  park editor in the help, the challenge clock on real time, Shanghai's tower only in Shanghai, 360s off flat ground
  with a charged pop; tag `v0.34`, and on the GitHub release v0.34). `Builds/Skate v0.33.apk` (85.4 MB, built 2026-12-15 in 5.0 minutes; motion
  capture for grinds and manuals, upright jumps, the feet in ollies and pushing; tag `v0.33`, and on the GitHub
  release v0.33). `Builds/Skate v0.32.apk` (85.3 MB, built 2026-12-15 in 6.8 minutes; trick motion
  capture tracked from a slow-motion video; tag `v0.32`, and on the GitHub release v0.32).
  `Builds/Skate v0.31.apk` (85.3 MB, built 2026-12-14 in 10.9 minutes; wear at the
  spots on the other four maps, parked cars and clutter in MACBA's and World Streets' streets; tag `v0.31`, and on the
  GitHub release v0.31).
  `Builds/Skate v0.30.apk` (85.3 MB, built 2026-12-14 in 7.7 minutes; rooms behind
  the windows, the new cars, street clutter and building detail; tag `v0.30`, and on the GitHub release v0.30).
  `Builds/Skate v0.29.apk` (85.0 MB, built 2026-12-14 in 8.2 minutes; motion capture,
  five more people, the greener and more worn city; tag `v0.29`, and on the GitHub release v0.29).
  `Builds/Skate v0.28.apk` (66.0 MB, built 2026-12-10 in 9.4 minutes; the replay; tag `v0.28`,
  and on the GitHub release v0.28). The first try crashed when the GPU reset mid-build (D3D12 "device removed", with
  the PC build of the game running); it built with `-nographics` added to the command below.
  `Builds/Skate v0.27.apk` (65.9 MB, built 2026-12-10 in 10 minutes; music, sound volumes, the new map page, BACK and
  Switch buttons; tag `v0.27`, and on the GitHub release v0.27). `Builds/Skate v0.26.apk` (65.2 MB, built 2026-12-09 in 3.5 minutes; World
  Streets' second row and the map fixes; tag `v0.26`, and on the GitHub release v0.26). `Builds/Skate v0.25.apk` (65.1 MB;
  World Streets and ambient sound; tag `v0.25`, release v0.25). Versions 0.22 to 0.24 are on their GitHub releases (see their sections).
  The APK of version 0.21: `Builds/Skate v0.21.apk` (59.9 MB, built 2026-12-08 in 4.4 minutes;
  World Parks and the quarter pipe fixes; tag `v0.21`, and on the GitHub release v0.21). `Builds/Skate v0.20.apk` (59.9 MB, built 2026-12-08 in 4.7 minutes; MACBA
  Barcelona; tag `v0.20`, and on the GitHub release v0.20). `Builds/Skate v0.19.apk` (59.9 MB, built 2026-12-08 in 9.7 minutes;
  Learn to skate; tag `v0.19`, and on the GitHub release v0.19). `Builds/Skate v0.18.apk` (59.8 MB, built
  2026-12-06 in 15.9 minutes; Hebrew and Russian; tag `v0.18`, and on the GitHub release v0.18). `Builds/Skate v0.17.apk` (the park editor, built 2026-11-18, rebuilt
  2026-12-06 with Settings → Show FPS for the playtest; commit `9acd540`, together with 0.16; on the GitHub release
  v0.17).
  `Builds/Skate v0.16.apk` (56.9 MB, built 2026-11-08 in 3.9 minutes; Paris, Rio and Shanghai in World Spots; in
  `9acd540`). `Skate v0.15.apk` (56.9 MB; Skate
  It's whole trick list: advanced grabs, body flips, backfoot late flips, salad / overwilly, Trick Mode, tilt forward /
  back, session markers; commit `43235c3`). `Skate v0.14.apk` (59.6 MB, the
  trick board and tilt steering, commit `1bfb5b0`), and `Skate v0.13.apk` (wall rides, grinds
  only when you push the stick, tail and nose grinds, manuals, the switch button by the stick), `Skate v0.12.apk`
  (the real-looking city, challenges and spot goals), `Skate v0.11.apk`
  (real-life scale physics and Skate 3's posture),
  `Skate v0.10.apk` (the arms and hands), `Skate v0.9.apk` (the legs: pushing,
  ollies and flips, the same pushing foot in every stance), `Skate v0.8.apk`
  (tricks as shove-it + flip, the switch button), `Skate v0.7.apk` and
  `Skate v0.6.apk` are still there. APKs are
  named after the version, so the older ones stay: `Skate3.apk` is the Skate 3 look, `Skate3 (before Skate 3 look).apk`
  the realism update; the user named the rest (`Skate 0.1.apk`,
  `Skate 0.2.apk`, `Skate v0.3.apk` = the skater update,
  `Skate3 (before skater update).apk`). `Builds/` is git-ignored. Burst comes
  in with URP, so a build also leaves a
  `Flick City_BurstDebugInformation_DoNotShip` folder there; it isn't needed.
- The 0.12 APK is 15 MB bigger than 0.11, almost all of it the photo surfaces.
- **None of the updates has run on a phone yet.** The "Not verified" lists are
  the work that's left to check. `PLAYTEST.md` (2026-12-06) gathers all of them into one phone session, in play
  order, with the 15-minute must-checks first; tick it off there and fix from its notes.

## Building and installing the APK

- In the editor: **Flick City → Build Android APK**, or **Build And Run On
  Phone (USB)**. From the command line (editor closed; about 4 minutes, but
  the first build after the URP switch took 15 while it compiled the shaders):

  ```bash
  "M:/Program Files/Unity/Editors/6000.3.27f1/Editor/Unity.exe" -batchmode -nographics -quit -projectPath "M:/Git/MyProjects/Skate3" -buildTarget Android -executeMethod FlickCity.EditorTools.BuildTools.BuildApkBatch -logFile build.log
  ```

- `BuildTools` runs `ProjectSetup` first, then writes
  `Builds/Skate v<version>.apk`. **For a new release, raise `Version` and
  `VersionCode` in `ProjectSetup.cs`** (they're applied on every setup run),
  or the build overwrites that version's APK.
- **Keep `-nographics`** in every batch build or test. Without it the batch editor opens a D3D12 device on this
  PC's GTX 1050, and the NVIDIA driver has reset mid-build several times (Windows logs "Display driver nvlddmkm
  stopped responding and has successfully recovered", event 4101): Unity crashes with "device removed", and a game
  window open at the time freezes for good (the Windows player can't carry on after a driver reset). It happened
  on 2026-12-08, 12-10, 12-14 and with the 0.35 build on 12-16, which froze the user's game window. Only the editor
  render harnesses need graphics, and they should not run while a game window is open.
- Look for `[Flick City] APK built:` in the log. The size printed there is
  Unity's uncompressed total (hundreds of MB), not the APK file size.
- The APK is ARM64 / IL2CPP, app id `com.misha.flickcity`, version `0.21`
  (version code 21; 0.20 was 20, 0.19 was 19, 0.18 was 18, 0.17 was 17, 0.16 was 16, 0.15 was 15, 0.14 was 14, 0.13 was 13, 0.12 was 12, 0.11 was 11, 0.10 was 10, 0.9 was 9, 0.8 was 8, 0.7 was 7, 0.6 was 6, before that 0.1.0 / 1). It's signed with this PC's Android debug
  key, so a new build installs over an older one built on the same PC. A build
  from another PC has to be uninstalled first.
- Install by copying the APK to the phone and opening it (allow installing
  unknown apps), or over USB with debugging on:

  ```bash
  "M:/Program Files/Unity/Editors/6000.3.27f1/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe" install -r "M:/Git/MyProjects/Skate3/Builds/Skate v0.21.apk"
  ```

## Version 0.41: the big quarter bail fixed (2026-12-27)

Asked for by the user ("can you show me what is the problem with the quarter bail?", then "Yes, fix it"). Version
raised to 0.41 (`ProjectSetup.cs`, version code 41) and released ("Release 0.41") before the user tried it on a phone.

| What | Where | How |
|---|---|---|
| The bug | `AirStep` / `TryLand`, `HandleContact` | Up the big quarter at 7 to 7.75 m/s, the vert air only just cleared the coping (6 cm). Coming back down beside it, the landing found the **deck** behind the coping with the board still tilted 54° (under the 55° limit), so it "landed" there: lifted onto the deck over the edge, upright and almost still (the wall took the speed), then crept back off and fell upright onto the 85° face: "Landed crooked". Slower, you don't reach the coping; faster, you come down lower on the face |
| The fix | `Skater.DeckBehindLip`, `SlipOffDeck` | During a vert air, ground facing 45° or more away from the take-off face, no lower than 0.5 m under the take-off, isn't landed on while the board is still in front of the coping (less than 0.15 m past the take-off point, away from the ramp). Touching it by the body (a contact), the board gets nudged 0.8 m/s back out over the ramp and comes down the face. A board that drifted on over the deck still lands on it |

### Verification that was done

- A Windows build (`-nographics`) with a temporary harness (deleted again), the big quarter built on Main Street,
  ridden straight up: before, 7, 7.5 bailed every time; now 6 to 10 m/s all ride back out (6 to 6.75 never reach
  the coping). The quarter pipe at 5 to 6.5 m/s the same as before. From the side and from the player camera: the
  air turns round at the coping ("AIR 152") and rides back down the face.
- QuarterAirTests: 60 ok (spine transfer, the round and corner quarters, coping grinds), BowlRideTests: 40 ok. Both
  still end "FAIL 64 errors logged while playing", the minimap's render texture with `-nographics`, as before.

## Version 0.40: DROP, the balance lesson, kickers launching (2026-12-27)

Asked for by the user together ("both?", after the ideas list offered a drop-a-kicker button and a balance lesson),
then "Yes, fix the launch" (rolling over a kicker gave no air). Version raised to 0.40 (`ProjectSetup.cs`, version code
40) and released ("Release 0.40") before the user tried any of it on a phone.

| What | Where | How |
|---|---|---|
| DROP | `DropPieces` (new), `Hud.Button.Drop` / `Hud.FreeRide`, `ControlFrame.Drop`, key `4` (`Key2.Digit4`) | Top right, only in free ride (no lesson or challenge). Puts a kicker ahead along `TravelDirection`: its near end `Clamp(4 + speed * 1.1, 4, 12)` m on, tried further (+2, +4, +6) or a bit nearer if it doesn't fit. A tap within 4 s turns the last piece into the next kind (kicker, flat rail, ledge, manual pad, big kicker), then removes it. Up to four: a fifth replaces the oldest. Cleared by `Game.SetSpot`, `StartTutorial`, `StartChallenge` |
| Where it fits | `DropPieces.Ground` / `Blocked` | Five rays under the footprint: flat (normal y ≥ 0.97), level within 0.12 m, within 1 m of the rider's height. A box check from 0.12 m above the ground, and a ray for a roof. Otherwise "No room here"; in the air "Land first" |
| The balance lesson | `Tutorial` lesson 10 **BALANCE** (on the end, so the saved bits don't move), `Check.Balance`, `Left.Lean` | Manual for 5 s (`manualBest ≥ 4.9`). The demo: the coach's manual with `balanceOn` turned on, leaning `-(1.6 * Balance + 0.9 * BalanceDrift)` (`Skater.BalanceDrift` is new), the level drawn beside them and the ghost thumb on the left pad showing the lean (doubled, so small corrections show). On your go, in a manual, the ghost shows the lean you need now |
| Words | `Hud.DropHelp` (both phone helps), the PC help line for 4, 14 new texts in `LangHebrew` / `LangRussian` | |

| The take-off | `Skater.RampLip` (in `GroundStep`, after `AtLip`), `FallsAway`, `RampFace`, `takeoffRise` 1.2, `takeoffSlack` 0.04 | Before, a 0.40 m kicker gave no air without an ollie: the ground probe reaches 0.45 m, so the board followed the edge down the back. Now, going up a ramp face (no steeper than `RampFaceY`, about 40°: kickers, banks, funboxes; quarter pipes stay `AtLip`'s) at 1.2 m/s upward or more, with the back wheels and halfway to the middle on the same face tilted at least 8° up (a bump that only tips the board doesn't count): probes down the face's normal, from the middle to a little past the front wheels, look for the ground falling below the board's flight (gravity, from here) by more than 4 cm. Found under the front half: the board rides the face on its back half (the front over the edge). At the middle: it takes off at the face's angle right at the edge (found by halving between probes; a curved ramp's last strip, 27.5° on the kicker), as fast as it was rolling. It can't land again for `0.5 / speed` s (its back half is still over the face) |
| The late pop | `TryTrick` (Air), `PopOffLip`, `latePop` 0.15 s | A pop or flip within 0.15 s of flying off a lip that way (not popped yet) pops as from the ground, along the lip's normal |

The kicker's rolled-over air is now what the speed and the lip's angle give. The big kicker's is a little lower than
before (1.27 m at 6 m/s, was 1.5): the old way, the ground probe gave the board a kick up as it left. Too slow to
crest a kicker, a rider can still stop balanced on its lip (as before).

### Verification that was done

- A Windows build (`-nographics`) with a temporary harness (deleted again), Main Street's flat stretch:
  - Each kind dropped 5–8 m ahead in line at 4.6 m/s, flat on the ground. The rail grinds (BS 50-50).
  - Ollie at the kicker's lip: 1.04–1.23 m up, 0.9 s in the air (a flat ollie: 0.53 m). The big kicker: 1.85 m.
  - Six quick taps: removed. Five drops along the street: four left, the first gone. A big block ahead: "No room
    here". In the air: "Land first". Another spot: cleared.
  - The lesson: the coach's manual 5.6 s with the level showing; your go with a leaner held 6.5 s and passed. The
    ghost thumb moves up and down with the lean.
- LocTests passed (905 texts). FlickStickTests: 123 pass, 0 fail.
- The take-off: a Windows build with a temporary harness (deleted again), each piece built in the rider's line on
  Main Street, ridden straight, the take-off off (as 0.39) and on:
  - The kicker rolled over: 3.5 m/s in, 0.51 m up; 6.8, 0.73 m; 9.5, 1.0 m (off: no air, or 0.3 m). One take-off
    each, at the lip (1.34 to 1.44 m up its 1.5 m), no hops before it. At 2 to 3 m/s it doesn't crest, as before.
  - The big kicker: 6 m/s 1.27 m, 8 m/s 1.73 m (off: 1.5, 2.06). Approached at 25° and 35°: it takes off.
  - Ollie at the kicker's lip, 5 m/s: 1.43 to 1.64 m, a kickflip lands (off: 1.1 m). A press 0.05 s after the
    take-off pops (the late pop).
  - The bank at 7 m/s and the funbox at 7 and 8 m/s: a hop off the top edge at its angle. At 5 m/s, no hop.
  - Quarter pipe, big quarter, the corner and round ones, spine: the take-off check engaged on 0 frames (counted).
    The bounce landing back into a quarter varies from run to run, the take-off off too. The big quarter at 7 m/s
    bails "Landed crooked" off as well as on (fixed in 0.41, see above).
  - The grab lesson's coach rolls off the big kicker, grabs and lands (0.8 s in the air, off and on).
  - From the player camera: up the kicker, off the lip, the shadow on the street below.

## Version 0.39: Settings → Left-handed (2026-12-20)

Version raised to 0.39 (`ProjectSetup.cs`, version code 39). Released before the user tried it on a phone ("release 0.39
for now, I will check it later"). Asked for by the user ("Left-handed layout", from the ideas list).

| What | Where | How |
|---|---|---|
| The setting | `SkateControls.LeftHanded` (static, PlayerPrefs `leftHanded`, default off, cached), Settings row **LEFT-HANDED ‹ ON / OFF ›** right after Controls | Swaps the sides for every scheme. The moves are the same (the board isn't mirrored: its right edge is still the kickflip side) |
| The touch split | `SkateControls.ReadTouches` | Steering takes a touch starting in the left 42% of the screen; left-handed, the right 42% (the rest is the trick side). `leftId` / `rightId` keep their names: the steering thumb and the trick thumb |
| The board | `SkateControls.LayoutBoard` | Bottom left, `safe.x + board.Width * 1.25` from the edge (mirroring bottom right); its "Tricks: swipe up from the tail" hint goes on its inner side |
| The resting spots | `SkateControls.SteerSpot`, `StickSpot` (GUI space) | Where the steering and trick-stick hints are drawn; `Tutorial.LeftCenter` / `StickCenter` (the ghost thumb) use them too |
| Switch | `Hud.Layout` | Board: beside the nose on the screen's middle side. Stick: on the trick side's edge, above the stick |
| Words | `Hud.LeftyHelp` (top of the phone help when on), `Tutorial.Lesson.Lefty` / `LeftyTilt` (Push and 180 say "right thumb" / "right side"), 5 new texts in `LangHebrew` / `LangRussian` | The rest of the help still says left / right side as for right-handed players; the note says to read them the other way round |

At a phone's size (the board 0.62 of the screen's height), its nose on the left stays under the two lesson buttons
(which end at 0.28 of the height) and the score.

### Verification that was done (0.39)

- A Windows build (`-nographics`) with a temporary harness (deleted again) that added a virtual touchscreen
  (`InputSystem.AddDevice<Touchscreen>`, touches queued as `TouchState` events), on Main Street's flat stretch, for
  right- and left-handed with the trick board and with the stick:
  - The steering thumb at its spot: dragged up it pushed (0 to about 4.2 m/s in 1.6 s), dragged right it steered
    right (0.70, turned 43°); it never touched the trick side.
  - A thumb held on the trick side: the board / stick, never steering or pushing.
  - A swipe up the board from the tail, or pull back and flick on the stick: in the air at once.
  - Tapping SWITCH switched stance (and back).
  - Screenshots: everything mirrored (board, SWITCH, hints, the steering ring), the help's note, the Push lesson
    saying "right thumb" with its ghost thumb bottom right, and Settings with tilt steering (13 rows) fitting above
    BACK.
- LocTests: all passed (892 texts). FlickStickTests: 123 pass, 0 fail.

### Not verified yet (0.39)

- On a phone (PLAYTEST section 27): comfort, real thumbs, and tilt steering's tap-to-push on the right.

## Version 0.38: Settings → Balance (2026-12-20)

Version raised to 0.38 (`ProjectSetup.cs`, version code 38). Asked for by the user ("Balance setting"), so the balance meter's difficulty can be chosen.

| What | Where | How |
|---|---|---|
| The setting | `Skater.BalanceLevel` (static, PlayerPrefs `balance`, default 2), `BalanceLevelName` | 0 off, 1 easy, 2 normal, 3 hard. Cached after the first read |
| Its effect | `Skater.BalanceScale`, `BeginBalance`, `UpdateBalance` | The tip and the wobble (`balanceHard`) are scaled by 0.55 easy, 1 normal, 1.45 hard; the lean isn't. Off: `balancing` never starts (no meter, a manual or grind holds as long as it's held), and turning it off mid-grind stops it at once |
| The menu | `GameMenu`, Settings, after Trick mode | **BALANCE ‹ OFF / EASY / NORMAL / HARD ›** (‹ › cycle both ways) |
| Texts | `Hud.BalanceHelp` gained "Settings → Balance makes it easier, harder or turns it off."; `LangHebrew` / `LangRussian` have the new help and BALANCE, EASY, NORMAL, HARD | |

Picked with the simulation (`balance*` numbers unchanged): easy, a hands-off 50-50 about 5 s and any leaning keeps
anything going; hard, a player leaning 0.2 s late keeps a 50-50 about 10 s and a bluntslide about 6.

### Verification that was done (0.38)

- A Windows build (`-nographics`) and the temporary balance harness (deleted again), Main Street's flat stretch and a
  40 m test rail, the harness restoring the PC's settings after:
  - Off: no meter; manuals held the whole 12 s, grinds ran to the end of the rail.
  - Hands off, 6 each: easy manuals 4.5-6.4 s, grinds 3.6-8.1 s; normal 2.8-5.9 / 2.6-5.0 s; hard 2.0-5.1 /
    2.3-4.7 s. Hard, leaning 0.2 s late: manuals 12 s, 12 s and 8.0 s; grinds 7.6-9.2 s.
  - Normal, turned off 0.6 s into a grind: the meter went at once and the grind ran to the end.
  - A screenshot of Settings: the BALANCE row reads NORMAL between Trick mode and Mini map.
- LocTests: all passed (888 texts).

### Not verified yet (0.38)

- On a phone, which level feels right (PLAYTEST section 26), and Settings with the tilt rows (12 rows; long lists
  squeeze their rows to fit above BACK).

## Version 0.37: the balance meter (2026-12-16)

Version raised to 0.37 (`ProjectSetup.cs`, version code 37). Asked for by the user ("Balance meter", from the ideas list). Manuals and grinds now have
to be balanced; a little level by the rider shows it. Built in parallel with the 0.36 session in the same folder, which
committed and released 0.36 without these changes.

### How it works

| What | Where | How |
|---|---|---|
| The balance | `Skater.UpdateBalance`, `BeginBalance` | `balance` runs -1 .. 1, 0 just right; `balanceVel` its speed. Each frame it tips further by itself (`balanceTip` 0.9 + `balanceTipGrow` 0.3 a second held, up to 8 s, times how far off it is), a smooth random wobble pushes it (`balanceWobble` 0.6 + `balanceWobbleGrow` 0.12; a new push as likely either way every 1.25 s, eased into: not Perlin noise, whose mean isn't quite 0), the rider's lean pushes it (`balanceLean` 3.2 at full), and `balanceDamp` 1.6 slows it. Both the tip and the wobble are scaled by `balanceHard`. It starts a little off (±0.1, ±0.12/s) |
| The lean | same | On a rail: `Steer.x` (the left thumb, tilting the phone, A/D, the pad's left stick). In a manual: `Steer.y + Pitch` (the left thumb up / down, tilting the phone forward / back with tilt-pitch on, W/S, the pad's left stick, now read from 0.15 instead of 0.5). In a manual the brake doesn't slow you and up doesn't queue a push (they're leaning) |
| How hard | `GrindBook.Balance` (`TrickBook.cs`) | 1 a 50-50 or boardslide, 1.1 lipslide / 5-0, 1.2 nosegrind / noseslide / tailslide, 1.3 willy / suski / smith / feeble / crooked, 1.4 overcrook / overwilly / salad, 1.5 the bluntslides and the darkslide. A manual 1, a nose manual 1.15. Switching grind keeps the balance where it is |
| Losing it | `UpdateBalance` | On a rail: off that side, a bail "Lost your balance on the rail" (pushed 1.6 m/s sideways). In a manual: over the back (a nose manual: the front) is a bail, "Went over the back" / "Went over the nose"; the other way just ends the manual (scored as usual) and `manualDropped` stops the still-held thumb or key starting it again until it lets go |
| Who balances | `balanceOn` | Off for the S.K.A.T.E. computer rival (`Challenges.MakeSecond`), the Learn-to-skate coach, and the bowl / quarter-air physics tests. On for a friend playing player 2 on the same phone (they're `Npc` too, so it isn't keyed on that) |
| The meter | `Game/BalanceMeter.cs`, called from `Hud.OnGUI` | A spirit level: a dark vial, red ends, two marks round the middle and a bubble that goes white, gold, red as it nears an end. On a rail it lies across 2.05 m up (above the head); in a manual it stands up beside the body, its fall end red and its wheels-down end pale. Placed by projecting the rider into `Camera.main`, kept on the screen; it holds and fades for 0.45 s when the balance ends |
| Help | `Hud.BalanceHelp` (both phone layouts), a PC line, 5 new texts in `LangHebrew` / `LangRussian` | |

Tuned with a simulation first (a hands-off 50-50 lasts about 3.4 s on average and almost never under 1.5 s; a player
leaning a fifth of a second late keeps an easy one going indefinitely, a bluntslide about 10 s).

### Verification that was done (0.37)

- A Windows build (built with `-nographics`) driven by a temporary harness on Main Street's flat stretch, lessons off:
  - Hands off, 12 manuals lasted 2.7-5.9 s (6 went over the back, 6 put the wheels down); 4 nose manuals 2.0-5.4 s;
    8 grinds on a 40 m test rail 2.1-4.7 s, falling off both sides.
  - Leaning against it 0.2 s late: manuals held the whole 12 s (at most 0.38 off), grinds the whole rail (9.5 s, at
    most 0.40 off).
  - Leaning forward hard: the wheels came down after 0.86 s, no bail; still holding the manual key it didn't start
    again; let go and held again, it did. Back hard: "Went over the back".
  - The brake held in a manual: 5.72 -> 5.55 m/s in 0.6 s (rolling only; braking would be about 1.8 m/s less).
  - Screenshots: the level across above the head on a rail, upright beside the rider in a manual, its bottom end red.
- LocTests: all passed (884 texts). FlickStickTests: 123 pass.

### Not verified yet (0.37)

- On a phone: how it feels with the left thumb and with tilting, and whether it's too easy or too hard (PLAYTEST
  section 26). The numbers are the `balance*` fields on `Skater`.
- The bowl ride and quarter-air tests weren't rerun (their only change is the balance turned off).
- The spot goals with long grinds or manuals (10 m) with the balance on; the Learn-to-skate manual (2 s) and grind
  lessons for a real player.

## Version 0.36: the menu by categories, more to skate at the spots, the career (2026-12-16)

Version raised to 0.36 (`ProjectSetup.cs`, version code 36). Asked for by the user. Committed on main as "Version
0.36: the menu by categories, the career, more to skate at the spots", tagged `v0.36`, and on the GitHub release v0.36.
The balance meter another session was writing at the same time (in Hud.cs, Challenges.cs, Tutorial.cs, the language
tables, README and PLAYTEST) was left out of this commit.

- **The menu by categories** (`GameMenu.cs`). Main: Skate / Resume, Replay, **Career**, **Free ride**, Skater, Music,
  Settings, Quit. Career: the career card (below), then Name, **Challenges** (the map's spot goals, the old Spot goals
  page), **Games** (S.K.A.T.E., 1-Up, Score Attack and the opponent, the old Challenges page) and **How to** (Learn to
  skate, the trick list, How to play). Free ride: Skate (out of a game or lesson, back to the spot), Map (‹ › still
  changes the map), Games, Park editor. BACK goes up one level (`Parent`); Games goes back to whichever of Career and
  Free ride it came from (`gamesFrom`). Coming back from the help, the Skater screen, the park editor or the replay
  opens the page they were left from (`Reopen`, `closedOn`; `Game.OpenGameMenu(true)`). Russian "CHALLENGES" is now
  ИСПЫТАНИЯ (it was СОСТЯЗАНИЯ, for the games).
- **The career** (`Career.cs`, a component on Game). The player's name (`PlayerPrefs "playerName"`, 16 characters:
  letters of any alphabet, digits, space, - _ . '), typed on Career → Name with the phone's keyboard
  (`TouchScreenKeyboard`) or keys on a computer (read in `OnGUI`; Enter keeps it, Esc cancels, a click elsewhere
  keeps it). XP is worked out from what's saved, so earlier progress counts: 150 a lesson, 100 a spot goal on any map,
  and 150 / 300 / 600 for a game won against the easy / medium / hard computer (`"wins0".."wins2"`, `"games"`, from
  `Challenges.GameOver` and `EndAttackRun`). Ranks: Rookie 0, Local 800, Am 2,400, Sponsored 5,000, Pro 9,000, Legend
  14,000. A new rank flashes "Rank up!" on the HUD after any goal message (`Hud.Flashing`); the first run of this
  version stores the current rank without a flash (`"careerRank"`). Bests: combo, grind (m), manual (s). The goal
  totals per map are kept as `"goalTotal<map>"` by `GoalTracker.SetMap` (maps not played yet count only what's done).
  With two players, player 1 goes by the career name.
- **More to skate at every spot** (`World/SpotExtras.cs`, called from `Game.BuildMap`, which is now public). After a
  map is built, up to three park editor pieces go round each spot: ledges, benches, rails, manual pads, kickers and
  funboxes on the street maps, ramps (quarter, bank, spine, funbox, kicker) on World Parks. Only on flat ground at the
  spot's level, 6.5-25 m behind or beside the start (never in the 12 m ahead of any start, in a goal's boxes or on the
  challenges' stretch), with 1 m clear round it and a clear, rideable 4 m run-in and roll-away, open sky above, and not
  in a street: Flick City's and World Spots' streets by their grid, MACBA's and World Streets' by the asphalt strips
  they draw (`SpotExtras.Street`, cleared with `ClearStreets`). Turned so riding away from the start goes along it.
  Seeded by the map and spot name, so the same every time. 119 pieces: Flick City 10, World Spots 58, MACBA 9, World
  Parks 24, World Streets 18; placing them takes under 0.1 s a map on this PC. Flick City's skatepark, ditch and
  hilltop have no clear flat ground near them and get none. The park editor only picks its own pieces now
  (`ParkEditor.PickAt`); a saved park could overlap a new piece.
- **A fix found by the map checks**: `Clutter.Bags()` kept trash bag meshes Unity had unloaded between maps, so
  building MACBA or World Streets after another map threw (in the editor checks; likely also on a map change in game).
- Map checks build the extras too and list each piece and what it stands on; SpotShots also renders `FLICK_SHOTS_MAP =
  flick`, a view round each start and each piece from its run-in.

### Verification that was done

- Map checks: 0 FAIL on all five maps (the 6 WARNs were there before). Language test passes.
- SpotShots pictures of every map's spots and pieces, looked at: on plazas, pavements, lots and park decks, none in a
  street after the street rules.
- A Windows build with a temporary screenshot harness (since deleted): Main, Career (the card, typing the name),
  How to, Free ride, Games, Challenges, Settings, and Main and Career in Hebrew and Russian. It saved nothing of its
  own (the language was put back).

### Not verified yet

- On a phone: typing the name with the phone's keyboard, the rank-up message, a game win counting, the extra pieces
  ridden (grinds, ramps), the time a map takes to load with them.

## Version 0.35: no comply, darkslide, primo, the trick board (2026-12-16)

Version raised to 0.35 (`ProjectSetup.cs`, version code 35). Three new moves, asked for by the user. The controls are our own
design, kept close to what the game already does.

- **No comply** (`TrickId.NoComply`, 200 points, a slightly lower pop). Brake while the tail is held (stick pulled
  back, or the thumb on the tail of the trick board): the front foot steps off onto the ground on the heel side
  (`Skater.footDown`, `RigState.NoComplySet`). The rider doesn't powerslide, and it brakes at half the usual rate. An
  ollie from there, or within 0.25 s of the foot coming up (`sinceFootDown`), or an ollie while braking slowly enough
  not to powerslide (`S` + `Space`), becomes a no comply in `TryTrick`. Once powersliding, it stays an ollie. It can't
  be upgraded into a flip (`UpgradeTrick`). The thumb coming up from the tail passes halfway back, which starts a
  manual for one frame; with the foot down a moment earlier that doesn't block it. The rig (`StartNoComply`,
  `NoComplyFoot`/`NoComplyYaw`): the front foot goes to the ground beside the board and the hips shift over the
  feet. At the pop the board pitches up against the front leg (a smaller pop pitch plus a lift bump), and the foot
  steps back on after about 0.3 s.
- **Darkslide** (`GrindId.Darkslide`, a slide). From a boardslide or lipslide, push the stick the same way again
  (after letting it come back), or press the board's middle again (`pressRearmed`). It becomes a darkslide; again
  turns it back (`GrindBook.Variant`, `Skater.VariantOf`, `SwitchGrind`). Coming onto a rail sideways while a pure
  kickflip or heelflip has the board about upside down (`SkaterRig.BoardUpsideDown`, `SidewaysOn`) lands straight
  in a darkslide instead of the "Landed on it mid-flip" bail. Shove-its and flips coming on straight still bail.
  The rig rolls the board 180° about the middle of the deck (`darkRoll`, `RollFromFlip` carries on from the flip's
  roll). It rolls over on its edge, raised by the half-width it stands up through, so it doesn't go through the
  rail, and the feet ride up with it. Upside down, the feet stand inboard of the trucks (`DarkFootZ`). The body
  plays the boardslide clip (`HoldClip`'s default).
- **Primo**. On the ground, hold the stick halfway left or right (magnitude under 0.78, 0.3 s), or tap then hold an
  edge of the trick board, or press `,` / `.` (`ControlFrame.PrimoKey`). The board tips onto that edge, as seen on
  the screen: fakie flips it (`RigState.Primo`). It's a scored hold, "Primo" (80 + 190/s; under 0.35 s it's dropped).
  It slows at `primoDecel` 2.6 m/s² with little steering and no pushing. It ends on letting go, under
  `primoKeepSpeed`, or on a pop, and the stick is reset so going on to an ollie isn't read as a 360 shove-it. The rig
  rolls the board 90° onto the edge with its wheels' outer face on the ground (`onEdge`), lifts the feet and hips
  onto the edge on top (`feetUp`), and spins the wheels down. The arms are the rig's own (`ArmsOut` 0.7).
- Help (`Hud.cs`, both layouts), the Trick list (`TrickList.cs`), README, PLAYTEST section 25, and 13 new texts at
  the end of `LangHebrew` and `LangRussian`. The rival doesn't do the new moves.
- **The trick board is drawn darker** (`SkateControls.BoardTexture`, `DrawBoard`). The user saw only its outline on a
  light street: the grip was a see-through dark fill (0.55 × 0.55 on screen), and the UI blends in linear colour, which
  washes a see-through dark layer out to almost nothing over bright ground (about 15% darker than the ground in their
  screenshot). The grip is now 0.9 opaque and the board is drawn at 0.8 (0.95 while touched). Checked in a Windows
  build with touch mode forced on, at all seven Flick City spots: a dark deck on light concrete, tiles and asphalt.

### Verification that was done (0.35)

- Compiles; `LocTests` passes (861 texts); `FlickStickTests` 123/123.
- Rig frame sequences (an editor harness, since deleted) from the low camera behind, the heel side, the toe side and
  at board height. The no comply's front foot is on the ground beside the board and steps back on; the primo stands
  on its edge, mirrored left and right; the boardslide rolls over on its edge into the darkslide, feet on the deck
  between the trucks. **Note for that kind of harness**: it renders many shots inside one editor frame, and the
  skinned body was drawn with stale bones until `SkinnedMeshRenderer.forceMatrixRecalculationPerRender` was set:
  feet seemed to float about 15 cm above the board on a rail.
- A Windows build driven by a harness (since deleted) on Main Street's flat stretch, with the lessons marked done.
  It took shots from the game camera.
  - Primo: the stick held halfway right and left for 2.2 s started a primo after 0.37-0.40 s and banked "Primo". A
    0.2 s nudge did nothing; the `,` key worked. From a primo, down then up gave "Primo + Ollie", not a shove-it.
  - No comply: stick back with the brake, then up, gave "No Comply" at 2.6 and 4.9 m/s. `S` + `Space` gave
    "No Comply". The stick without the brake, and `Space` alone, gave "Ollie". `S` + `Space` already powersliding gave
    "FS Powerslide + Ollie".
  - Darkslide (a test rail crossed at 55°): board press gave BS Boardslide → BS Darkslide → BS Boardslide. The stick
    toward the rail either way gave BS Boardslide → BS Darkslide. Kickflips onto the rail 1.0-1.4 m on, and a
    heelflip, landed in "BS Darkslide". Popped 1.6 m on, the flip was nearly round and it bailed (it was a darkslide
    in one of two runs). A pop shove-it bailed.

### Not verified yet (0.35)

- On a phone: the trick board's tap-then-hold on an edge for the primo, and the brake + tail swipe for the no comply.
- The Trick list's pictures of the three new moves weren't looked at.
- A darkslide on the real rails and ledges of the maps (the harness used its own rail), and riding fakie or switch
  into any of the three.

## Version 0.34: help, challenge clock, Shanghai's tower, 360s (2026-12-16)

Version raised to 0.34 (`ProjectSetup.cs`, version code 34). The four items under "Already known" at the end of
`PLAYTEST.md` are fixed. The temporary harness that checked them in a Windows build (`Scripts/FixHarness.cs`,
`Editor/FixBuild.cs`) was deleted before the commit.

- **Help** (`Hud.cs`, both `Lang` tables): a PARK EDITOR entry at the bottom of the third column, in the trick-stick
  and trick-board layouts. Its translations are at the end of `LangHebrew` and `LangRussian`. The two "Higher" lines
  also say how to do a 360 (below), so those keys changed in both tables.
- **The challenge clock** (`Challenges.Update`): the clock, and the Ready and Result countdowns, run on the real clock
  (`Time.unscaledDeltaTime`, capped at `Time.maximumDeltaTime`) while the game runs. They stop while the time scale is
  0 (the menu, the help and the replay pause the game that way).
- **Shanghai's tower** (`SeenFrom.cs`, `WorldSpots.FarBank`): the far bank (TV tower, towers and ground) shows only
  while the camera is in Shanghai's corner (`ShanghaiCorner`: x ≥ 120, z ≥ 0, the east column north of Trocadéro).
  So Rio, Paris, Tel Aviv and SF's waterfront don't see it. It switches only while it's out of the camera's view, or
  on a camera jump of 15 m or more in one frame (a new spot, a reset, a replay cut), so it never pops in or out in
  front of you. `FarBank` now flushes its own details under the far bank so they hide with it. **Trade-off**: riding
  into Shanghai facing the river (east along the waterfront, or north up the x = 120 street), it stays hidden until
  you look away. The far bank is 300 m wide, so it's in view most of the way. Choosing the Bund or Lujiazui from the
  map shows it at once. Fading it in instead would need a dithered fade in `FlickWorld.shader`; that wasn't done.
- **A 360 off flat ground** (`Skater.spinCharge`, `PopFromGround`, `AirStep`). Why it couldn't be done: at real-life
  scale a snappy ollie is 0.62 s in the air, and a spin builds up to `spinSpeed` (330°/s) over its first 0.22 s. Held
  the whole way that's about 165-195°, by design about a 180. Even a fully charged pop (0.87 s up) only got about
  260-290°, short of the 300° that counts as a 360 (within 60° of it). Now a charged pop also spins faster: the
  spin's top speed is `spinSpeed × (1 + spinCharge × charge)`, up to 429°/s at a full charge, the way a skater winds
  up harder for a 360. A quick ollie's spin is exactly as before, so the 180 isn't twitchier. `RivalBrain.Run` holds
  its tail down a second before a 360, so the computer can copy one in S.K.A.T.E.

### Verification that was done (0.34)

- Compiles in batch mode with no errors; `LocTests` passes (848 texts, every one in Russian and Hebrew).
- A Windows build drove the game (1600×720):
  - Help, trick-stick and trick-board layouts in all three languages: the PARK EDITOR entry is there and every
    column fits (font 13-15 of 15; the floor is 11). Hebrew reads right to left.
  - S.K.A.T.E. with Trick Mode on HIGH (time scale 0.45 for 4 real seconds): the clock went down 4.01 s, not 1.80.
    With the menu open it didn't move; resumed, it went down 1.00 s a second.
  - Spins on Main Street, rolling at 4.3-4.6 m/s:

    | Pop | Steering | Spun | Came out as |
    |---|---|---|---|
    | quick | into the pop, held | 196° | FS 180 |
    | quick | after take-off, held | 164° | FS 180 |
    | full charge | none | 0° | Ollie |
    | full charge | into the pop, held | 358° (−358° the other way) | Ollie + FS 360 (BS 360) |
    | full charge | after take-off, held | 307° | Ollie + FS 360 (sketchy) |
    | full charge, kickflip | into the pop, held | 372° | Kickflip + FS 360 |
    | full charge | after take-off, let go at 0.35 s | 150° | FS 180 |

    The rival copied an ollie BS 360 (−357°), a kickflip FS 360 (368°) and an ollie BS 180 (−187°), all landed. A frame
    sequence of the charged 360 from the game camera: all the way round, landed rolling straight.
  - World Spots, at each spot of Rio, Paris, Tel Aviv, SF's Pier 7 and Shanghai: the far bank is hidden everywhere
    but the Bund and Lujiazui. Looking from Copacabana and Rabin Square toward it, the hazy tower that was on the
    horizon before is gone; from the Bund it's there. Riding west out of Shanghai it hid as the camera crossed
    x = 120, out of view. Riding in facing it, it stayed hidden, and it came on when the rider turned round.

### Not verified yet (0.34)

- On a phone: the help's size on a small screen, and how the charged 360 feels with the trick board and tilt (rest the
  thumb on the tail until the POP meter is full, tilt and hold).
- Whether the tower staying hidden while you ride into Shanghai facing it bothers anyone.
- The rival copying a 360 inside a real S.K.A.T.E. game (it was run directly, not through `Challenges`), and a
  fakie or nollie 360.

## Version 0.33: grind and manual motion capture, upright jumps, feet (2026-12-15)

Version raised to 0.33 (`ProjectSetup.cs`, version code 33). The user asked for grinds and manuals from motion capture
like the tricks, then judged everything from the game's low camera behind the rider: the grinds looked "very off and
weird" from there, then the jumps, then the feet in the ollie and in pushing. Each was fixed and checked in frame
sequences from that camera, the way the user judges motion. The temporary harness
(`Editor/RiderShots.cs`, `Editor/ShotBuild.cs`) was deleted before the commit, as in 0.32.

### Held clips (outside the repo, then `Editor/MocapImport.cs`, `MocapClip.cs`)

- Four clips were tracked with MediaPipe from short videos the user downloaded: a 50-50, a 5-0, a boardslide and a
  manual. The tracking scripts are in `Assets/Game/Mocap/Tracking~/` (git-ignored with the videos and the tracked
  JSON; its `README.txt` says how, `tohold.py` cuts a held clip out of a tracked video). Only the bakes are committed:
  `Resources/Mocap/Tracked 50-50`, `Tracked 5-0`, `Tracked Boardslide` and `Tracked Manual`. They're not named after
  the skaters.
- A tracked JSON can give `hold` (touch, absorb, holdFrom, holdTo, in seconds) instead of `jump`: `MocapClip` has
  `Hold, HoldFrom, HoldTo` (and uses `Touch`, `Absorb`).
- `SettleHeld`: filmed with one camera, a grind's back came out bent 25-40° toward the toes (the riding clip's 8°), the
  hips out behind the heels and the body rocking through the loop: from behind, hunched over and falling off the rail.
  The back's lean is cut to `KeepLean` (0.4), the hips are put back over the feet, and the steady stretch is calmed to
  `Calm` (0.35) of its way from its average pose.

### Grinds and manuals (`SkaterRig.Mocap.cs`)

- `HoldClip` picks the clip: the 50-50 for a 50-50; the 5-0 for 5-0, smith, feeble, willy, salad and overwilly; the
  5-0 mirrored front to back for nosegrind, crooked, overcrook and suski; the boardslide for every slide; the manual
  for a manual and mirrored for a nose manual. `HoldClipTime` plays its landing and soak when you land on it from the
  air, then goes to and fro over its steady stretch. Wall rides, grabs, body flips and turning round stay the rig's.
- Like the tricks, it moves the hips, back and knees; the feet stay on the board and the arms and head are the rig's.
  Its hips are turned square with the rig's (`YawOf`, the clip's average yaw). `SetHoldMocap` swaps the clips, for tests.
- The knees bend the recording's way turned with the body, feet and all, in every trick clip (they were turned without
  the feet, which pointed a nearly straight leg's knee out over the heels).

### Upright jumps (`MocapImport.FlattenDepth`, `EaseTuck`)

- The ollie was filmed from in front, so its toe-to-heel lean was the camera's depth, which the tracker overdoes: the
  back bent 40-60° over the toes winding up and the hips sat a quarter of a leg out over the heels in the air. From
  behind that looked folded over and sitting off the board. Along whichever of the rider's ways pointed into the
  camera, the lean and the hips' way off the feet are cut to `KeepDepth` (0.4): the ollie's worst lean went from 60°
  to 24°. Every tracked trick clip gets this when it's baked.
- At the top the hips came down to a fifth of a leg over the feet (the tracker lost the feet behind the bar jumped
  onto); below `TuckFloor` (half a leg) they only go a quarter as far down again.

### Feet (`SkaterRig.cs`, `SkaterRig.Mocap.cs`, `MocapImport.FootTurn`)

- Ollie set-up: the front foot turned 50° toward the nose (`OllieFrontYaw`), which from the side looked like standing
  along the board; it's 20° now. Popping, the dragging foot turned 72° (`DragYaw`, now 42°). Nollies mirror it.
- Pushing, the foot in the air takes its turn from the push clip, baked from the ankle-to-toe line only, with the top
  of the foot facing as near the sky as it could. Once the heel kicked up behind, toes down and back, that turned the
  foot right round (heel forward). `FootTurn` now takes the top of the foot up the shin, rolling a flat-ish foot only
  a third as far as the shin leans. The clip's foot then hung nearly straight down on its toes after the push;
  `ToesDownAtMost` keeps it to `PushToesDown` (50°), about the rig's own heel kick. Rebaking changed only the feet in
  the other clips, which don't use them.

### Verification that was done (0.33)

- Bakes, renders and builds in batch mode with no compile errors. Frame sequences from the game's low camera (and
  close from the side for the feet), before and after: 50-50, 5-0, nosegrind, boardslide, manual and nose manual;
  ollie, kickflip, nollie and drop; slow and fast pushes. The user played Windows builds and said the grinds and the
  push looked better. The APK built with no errors.

### Not verified yet (0.33)

- On a phone. Goofy and switch, every real person and the replay in grinds and manuals. Changing grind mid-rail.
- The other grinds and slides borrow the 50-50, 5-0 and boardslide (there's no recording of a feeble, a crooked, a
  tailslide, etc.).

## Version 0.32: trick motion capture (2026-12-15)

Version raised to 0.32 (`ProjectSetup.cs`, version code 32). The user asked for motion capture for the tricks (ollie,
flips, landings, drops) as the push and riding got in 0.29. Mixamo's tricks weren't good enough for them, and a
stock video's rider was an amateur. They gave a slow-motion video of a good skater's ollie instead (240 fps played at
30, filmed low from the front), and it was tracked on this PC. The temporary harness that took the before/after
pictures (`Editor/RiderShots.cs`, and `Editor/ShotBuild.cs` for a Windows build) was deleted before the commit.

### Tracking the video (outside the repo)

- MediaPipe's Pose Landmarker (the heavy model, Tasks API 1.4.0, VIDEO mode) tracked 295 of 295 frames. Its 3-D
  landmarks (metres about the hips) agree with the picture's foreshortening: the torso's and thighs' lean within
  about 10°.
- A throwaway converter (Python, in the session's scratchpad, not kept) smoothed them, took the feet's heights from the
  image, found the jump's moments and resampled real time (8× slower than filmed: 0.525 s in the air, which fits the
  jump's height) to 60 fps: 75 frames, 1.23 s, the 18 joints the rig uses (spine and neck between hips, shoulders and
  ears).
- Its output, `Assets/Game/Mocap/Tracked Ollie.json`, is git-ignored like the FBX files: the video isn't ours to hand
  out, so only the baked joint motion is committed, and the clip isn't named after the skater.

### The bake (`Editor/MocapImport.cs`, `MocapClip.cs`)

- `MocapImport` also bakes `.json` files in `Assets/Game/Mocap/` (`BakeTracked`, the format is the `Tracked` class):
  the joints per frame in rider space (metres), the frame rate, the stance, the board's line (`along`) and the jump's
  moments (`jump`: crouch, low, takeOff, peak, touch, absorb, in seconds). The FBX and tracked paths share `Finish`
  (facing, leg lengths, goofy mirrored to regular). Rebaking only added the new fields to the two Mixamo clips.
- `MocapClip` has `Jump` and `Crouch, Low, TakeOff, Peak, Touch, Absorb`. A clip with a take-off is a jump; one that
  starts in the air (`TakeOff` 0) is a fall, for drops and hard landings (there's none yet).
- The result is `Resources/Mocap/Tracked Ollie.asset`.

### Tricks (`SkaterRig.Mocap.cs`, `TrickClip`)

- Winding up, the clip's crouch fades in as deep as the wind-up (this clip starts already crouched); popping, its
  spring off the ground is squeezed into 0.05-0.1 s; in the air, `AirClipTime` rises at the clip's pace to the knees'
  highest, holds there through a long air and reaches for the ground as `LandIn` runs out; landing, the clip's touch
  down and soak at its own pace, then it fades out. Nollies play it mirrored front to back.
- It moves the hips, back and knees only, anchored between the feet (the hips come down if the legs can't reach the
  board): the feet stay on the board and **the arms and head are the rig's own**. The chest leans and bends with the
  recording but faces the way the rig's does: the tracker sees the shoulders' twist worst from the front, and the
  recording's shrugged shoulder had tipped one hand up by the head.
- Landing harder than an ollie (2.5 m/s up to `HardLanding`, 4.6), the rig's own knee spring sinks the body further,
  so drops don't land on straight legs.
- Grinds, manuals, wall rides, grabs, body flips, powerslides and turns fade back to the rig's own pose, as before.
  `SetTrickMocap(jump, fall)` swaps the clips, for tests.

### A trap in the harness's pictures

- In `-batchmode -executeMethod`, the GPU skins a `SkinnedMeshRenderer` from stale bone matrices: only the pelvis
  follows. Earlier rider pictures showed the legs wrong because of it (0.29's too); the harness now renders a
  `BakeMesh` copy. The game itself was never affected.

### Verification that was done (0.32)

- Bakes and renders in batch mode with no compile errors or exceptions. The harness's before/after pictures of the
  ollie (front and back), a kickflip, a nollie and a drop: the feet on the board through each, a deep soak after the
  drop, the arms as in 0.31 relative to the body. A Windows build and the APK built with no errors.

### Not verified yet (0.32)

- On a phone, and how the tricks feel to play: goofy and switch, every person, the replay.
- Every flip uses the one ollie, and drops use it with the rig's spring (no recorded fall yet).

## Version 0.31: wear, parked cars and clutter on the other maps (2026-12-14)

Version raised to 0.31 (`ProjectSetup.cs`, version code 31). The user asked whether 0.28-0.30's changes reached every
map: the skater, mocap, replay and look did, but the hills, gardens, ground wear and clutter were only in Flick City,
and MACBA and World Streets had only the rooms and rain streaks. This brings the wear and the street life to the other
four maps. The layouts and spots are unchanged. The temporary harness that took the before/after pictures
(`LookHarness.cs`, `Editor/ShotBuild.cs`, with a `maps` script shooting every spot of maps 1-4 and the new things) was
deleted again before the commit.

### Wear at the spots (`CityBuilder.WearOnGround`)

- Scatters scuffs, cracks, gum and dirt (dust on asphalt) in a box, each card checked by nine rays down (middle,
  corners, edge middles) from `reach` above the box: the surface under it must be one plane, flat or a gentle slope
  (normals ≥ 0.96, the nine heights within 2-3 cm of the plane through the corners), with no rigidbody, and the
  collider must pass `accept`. The card is laid on that plane (`Grime.Batch.Add` now also takes four corners), so it
  follows Kulturforum's sloping plaza.
- `Skateable(c)`: a deny-list of collider names that aren't ground (grass, sand, water, roofs, buildings, cars,
  walls, benches, fountains ...). `skin(p)` lifts a card onto the painted layer that's drawn over the collider (a
  street strip at 0.012, a square at 0.006) or returns -1 to skip it (green, water, `OffPaint`'s big flat paint).
- Fainter and smaller than Flick City's own: scuffs 0.9-1.7 m at 0.25-0.5, cracks 0.9-1.7 m at 0.25-0.45 (big, their
  dusty band read as a tree's shadow on pale concrete), gum 1.2-2 m, dirt 2.5-6 m.
- **World Spots**: `RoadWear` now takes a range of columns and a seed (Flick City's call is unchanged), so the map's
  streets get oil, cracks, tracks and stop-line skids; each block gets `WearOnGround` (`Random(4323)`).
- **World Parks**: each park's decks and the promenade (`Worn`, `Random(9003)`), off the bike path.

### Street life in MACBA and World Streets (`Real/StreetLife.cs`)

- `StreetLife.Build(Place)` takes a place's root, half size, streets, buildings, squares, green and water (the
  `RealPlace` data), its spots, a seed, which side traffic keeps to and how many dumpsters (per 100 slots).
- **Road wear**: along every street, oil in the lanes, cracks, faint sand in the gutters, dust, patches and worn
  tracks, at the street strip's height and not under anything (`Covered`) or on green or water.
- **Parked cars**: along streets 6.4 m and wider (one side, both from 12 m), with gaps, never within 16 m of a spot,
  in a junction (4 m of another street), on a square, lawn, water or building, or where `Physics.CheckBox` finds
  something. Cars face the traffic (`DriveLeft` for London and Osaka). MACBA's dumpsters (Barcelona's street
  containers) stand in the parking lane. World Streets has 93 cars, MACBA 15.
- **Pavement clutter** every 22-45 m along each side: utility cabinets, sign posts, mailboxes, bike racks, wheelie
  bins, trash bags and boxes, kept 12 m from the spots; plus pavement wear (cracks, gum, puddles, dirt).
- **Spot wear**: `WearOnGround` round each spot (`WearRadius` 28 m, 40 at MACBA), looking down from 2.5 m above the
  spot so an undercroft's floor gets it and not its roof (Southbank).
- Called at the end of each place in `WorldStreets.Place` and after MACBA's spots in `Macba.Build`.

### Verification that was done (0.31)

- Windows builds with no errors after each step and the APK with no errors. The harness photographed every spot of
  maps 1-4 from the game camera and from above, before and after, and the parked cars and clutter from a free camera:
  no exceptions in the logs, and wear visible at the spots (Letná included, once cards could follow a slope). Southbank's
  wear was first laid on its undercroft's roof; the rays now start lower, but that wasn't photographed again.

### Not verified yet (0.31)

- **On a phone**: frame rate in World Streets (93 more cars at about 3,300 vertices each, in each place's batch)
  and round MACBA. If it's slow, lower the parking (`ParkedCars`' gap chance) or skip the cars on Low.
- A few cars may sit oddly where a street bends or ends against a wall.

## Version 0.30: real cars, street clutter and rooms behind the windows (2026-12-14)

Version raised to 0.30 (`ProjectSetup.cs`, version code 30). The user asked to keep making the city more realistic
after 0.29: first the parked cars and the clutter of a real street, then the buildings. The temporary harness that took
the before/after pictures (`LookHarness.cs`, `Editor/ShotBuild.cs`) was deleted again before the commit.

### Parked cars (`CarModels.cs`, `Props.Car`)

- Each kind (`Props.CarKind`: sedan, hatchback, SUV, van) is built once in code and shared by every car of that kind.
  The body is lofted along its length from cross-sections: rounded sides that bulge a little at the shoulder, a
  crowned hood and trunk, cut out over each wheel for the arch, and the cabin on top with the side glass leaning in.
  Each part goes in the mesh for its material: paint, glass, black trim (sills, bumpers, grille, B-pillars, door seams,
  handles, wheel wells), head and tail lamps, plates, tyres and alloy rims, so a car is a handful of draws in its
  block's batch. About 3,200-3,460 vertices a car.
- Paint is glossy; greys and silvers are metallic. The colours are what's parked in a real street (`Palette.Cars`:
  mostly white, black, silver and grey, then dark blues and reds, the odd bright one).
- The collider is still one box the size of the body. `Props.CarSize` gives a kind's footprint.
- The soft dark under each car is a decal (`Grime.Kind.CarShadow`; the decal texture is now 512 x 768, six rows).

### Street clutter (`Clutter.cs`, `CityBuilder`)

- Dumpsters (green or blue) with trash bags, cardboard and now and then pallets in the alleys between buildings;
  wheelie bins by the house driveways; utility cabinets, bike racks, sign posts at the corners and now and then a
  mailbox along the sidewalks (`SidewalkClutter`); at shops, trash bags and boxes at the curb and sidewalk A-frame
  signs. The parking lot's dumpster is the new model.
- Road works: now and then a lane has a filled-in patch ringed with six traffic cones (`works`, its own
  `System.Random(8765)`).
- Solid things (dumpsters, bins, cabinets, racks, mailboxes) have box colliders; bags, cardboard, cones and signs have
  none. Everything new uses `deco` or its own random numbers, so the city's layout is unchanged.

### Buildings (`Buildings.cs`, `FlickInterior.hlsl`, `FlickWorld.shader`, `Palette`)

- **Rooms behind the windows (interior mapping).** No geometry: for each pixel of glass the shader traces the view
  ray into a box behind the pane (`FlickRoom` in `FlickInterior.hlsl`) and draws what it hits: back and side walls,
  floor (planks, tiles or carpet), ceiling with lights, a furniture layer, curtains or blinds. The room moves with
  the parallax as you ride past. Kinds (`Palette.RoomKind`): **shops** (shelves of goods, a cafe with tables, or a
  clothes shop with rails; mostly white walls, a quarter pastel), **homes** (furniture, a lamp, curtains or nets,
  some with the light off), **offices** (partitions, ceiling panels, blinds), **lobbies** (reception desk, lifts).
  Each pane picks its room from a hash of its centre, on an odd grid (x 1.7317 + 0.3141) so panes on a grid line
  don't flicker between two rooms.
  - Photo facades (`_Room` 2): the cell comes from the facade UVs (`_RoomCell`, `_RoomGrid`); the glass inside a cell
    was measured from the photos (u 0.22-0.84; v 0.225-0.845 brick, 0.13-0.75 concrete). Brick is homes, concrete
    and glass towers are offices. Towers keep 0.8 of the glass colour and show the rooms faintly (`_RoomLight` 0.16).
  - Modelled panes (`_Room` 1, `Palette.Pane(kind, side, below, above, depth)`): shop windows and doors, lobbies, the
    window grids of plaster and stone buildings, and houses. The pane's size and axes come from its UV derivatives.
  - **High graphics only**: the global `_FlickRooms` (set in `Game.ApplyGraphics`) is 0 on Low, where the glass is
    plain as before.
- **Window flicker fixed**: glass and frame fronts were both 0.06 m out, so they fought (white and black triangles in
  the windows). The glass is now in front (`Buildings.Pane`), the mullions moved out to match.
- **Facade detail** (`FacadeExtras`, `extra` = a Random seeded from the building's position and height, so the layout
  is unchanged): iron fire escapes on 60% of brick buildings of 2+ floors with 4+ columns on a street wall (landings,
  rails, zigzag stairs, drop ladder, lined up with the windows); window air conditioners (7% of brick, 3.5% of
  concrete cells); blade signs over the pavement on 35% of shops; a drainpipe down a corner; vents, a satellite dish
  and aerials on roofs (`RoofClutter`); faint rain streaks under the sills on photo facades.

### Verification that was done (0.30)

- Windows builds with no errors and no shader errors after each step (eight in the buildings work alone), and the
  APK with no errors. The harness's pictures before and after: every car kind from four sides, each clutter type,
  and 10 buildings across the city from across the street, at ground level and from a corner, on High and Low. No
  exceptions in the logs.

### Not verified yet (0.30)

- **On a phone**: frame rate on High with the rooms (a ray-box per glass pixel, faded out 45-135 m away) and the
  heavier cars. If it's slow, the rooms can go to Low's plain glass by setting `_FlickRooms` 0.
- Whether the rain streaks show at all (they're subtle), and the rooms through the tinted glass of towers at noon.

## Version 0.29: mocap push, new people, a greener and more worn city (2026-12-14)

Version raised to 0.29 (`ProjectSetup.cs`, version code 29). It gathers four pieces of work, all asked for as "more
realistic graphics, and a more realistic push and stance, compared with the Skate games": the photographic look and
the push and standing below (2026-12-10), then motion capture for the push and riding, the skater's model and five
more real people, and the city's detail (2026-12-13/14). The temporary harness that took the before/after pictures
(`LookHarness.cs`, and `Editor/ShotBuild.cs` for a Windows build with it) was deleted before the commit.

### Motion capture (`SkaterRig.Mocap.cs`, `MocapClip.cs`, `Editor/MocapImport.cs`)

- The user chose motion capture over hand-tuning the procedural pose (see the summary at the top of
  `SkaterRig.Mocap.cs`). Two Mixamo clips the user downloaded with their own Adobe login, "Skateboard Kick Push" and
  "Skateboarding Idle", are in `Assets/Game/Mocap/` as FBX. **That folder is git-ignored**: Mixamo's terms let you
  use the motion in a game, not hand the files out, and the repo is public. Only the bakes in
  `Resources/Mocap/*.asset` are committed and built in.
- `MocapImport` (an `AssetPostprocessor`) bakes each FBX in that folder: the joints the rig needs (`MocapJoint`: hips,
  knees, ankles, toes, spine, neck, shoulders, elbows, wrists, head) every frame at 30 fps in rider space, in leg
  lengths from the front ankle, mirrored to regular if needed; for a push it finds when the back foot leaves the
  board, touches down, lifts and gets back on.
- `SkaterRig.ApplyMocap`: rolling, the ride clip loops; pushing, the push clip is stretched to the rig's own push
  timing; the board, the foot on it, the planted foot on the ground and where the rider looks stay the rig's. Popping,
  in the air, grinds, manuals, grabs, mongo pushes and standing with a foot down fade back to the rig's own pose.
  `SkaterRig.UseMocap` turns it off; `MocapTurn` (1) squares the recording's body angle to the rig's.
- The push stroke is a little longer (`PushStroke` 0.72, was 0.62). The arms were tried in several ways and the user
  wanted them back exactly as they were: **don't change the arms unless asked.**

### The skater's model and five more people

- `FlickHuman.shader` / `FlickHumanLit.hlsl` (new): more fill light in the shadows (`_Fill` 2.6), a softer rim
  (0.5), gentler ambient occlusion on skin and cloth, soft hair edges (the hair's solid part cut at 0.55 and the rest
  blended in a second pass after the sky, `HumanBody` sets `_HeadPos` for it).
- Five more Microsoft Rocketbox people (MIT, like the first four) in `Resources/Skaters`: `Male_Adult_16` (blue tee
  and jeans), `Male_Adult_18` (grey hoodie), `Male_Adult_17` (track jacket and cap), `Male_Adult_12` (denim jacket),
  `Female_Adult_17` (green tee and jeans). `HumanImport` (version 3) keeps their faces at 2048 (`head_color`,
  `head_normal`), everything else at 1024. Their names are in `Wardrobe.People` and in Hebrew and Russian.
- **New players start as the track jacket** (`SkaterLook.Person = 7`, was 1). Saved skaters keep their choice.
- The APK is 85.0 MB (0.28 was 66.0), mostly the new people's textures.

### The city's detail (`CityBuilder`, `Grime.cs`, `Landscape.cs`, `Trees.cs`, `FlickDecal.shader`)

Compared with Skate 3's frames: greenery everywhere, worn ground, hills round the city.

- **Wooded hills** (`Landscape.Hills`): a terrain mesh in 15 m cells out to 620 m beyond the ground, flat for 30 m and
  then rising to 18-94 m (fractal noise plus ridges), `Palette.Hillside` (Grass004). A forest on a jittered 11 m grid
  behind the wall and over the hills (`Trees.Forest`: pine and broadleaf crowns, one mesh per eighth of the circle, no
  shadows), cleared round the hill road. They fade into the haze, so the city no longer ends at bare walls.
- **Gardens and greenery**: each house gets a front lawn, a concrete driveway, a path to its door and a hedge with gaps
  for both (`FrontGarden`; `Trees.Hedge` is a solid core with a collider and leaf clumps over it), and corner bushes;
  the back gardens a lawn, three trees and bushes. Street trees in soil pits along the sidewalks (`StreetTree`),
  shrubs in planters that had no tree, bushes in the park, the plaza, the school and along the ditch (`Trees.Bush`).
- **Wear on the ground** (`Grime.cs`, `FlickDecal.shader`, `Resources/FlickCity_Decal.mat`): flat cards just above
  the ground, cut from a 512 × 640 texture drawn in code (oil, drips, cracks, skid marks, gum, old patches, board
  scuffs, dirt, dried puddles, dust, sand, fallen leaves, worn wheel tracks). The shader lights each with the ground's
  sun, shadow and sky light and blends it over by its alpha, so pale dust shows on asphalt and dark oil on concrete;
  it fades out 50-90 m away. `CityBuilder.RoadWear` lays them on every street (oil mid-lane, cracks, sand in the
  gutters, dust, patches, skid marks before each stop line, wheel tracks down each lane), `SpotWear` over every spot,
  `SidewalkWear` along sidewalks. Decor uses its own random numbers (`deco`), so the existing layout is unchanged.
  `CityBuilder.Wear` is flushed with the detail meshes per block; `Ledge()` adds none (the park editor uses it).

### Verification that was done (mocap, model, city)

- Windows builds with no errors after each step, and pictures from the harness: the push from the side and behind,
  standing, all nine people from the front and back, the default new player, and the city from 5 places plus every
  spot, before and after. The wear shows at the skatepark, plaza, parking lot and ditch; on the main roads it stays
  faint (the asphalt photo is busy already). No exceptions in the logs.

### Not verified yet (mocap, model, city)

- **On a phone**: frame rate with the hills, the forest (thousands of leaf cards behind the wall), the decals and the
  2048 faces. If it's slow, `Landscape` (forest spacing 11 m, reach 330 m) is the first thing to thin.
- Mocap with every person, goofy and switch; the fallen leaves in the ditch look a little orange.

### The photographic look, the push and standing still (2026-12-10)

The user asked for more realistic graphics and a more realistic push and stance when stopped.

- **Haze in the air** (`Shaders/FlickAtmosphere.hlsl`, new): exponential height fog worked out per pixel along the
  ray from the camera, so the far city fades into haze, more at street level than up high (half as dense 58 m up).
  Its colour is the sky's horizon colour, warmer and brighter looking toward the sun. `FlickWorld`, `FlickFoliage`,
  `FlickHuman` and `FlickCharacter` call `FlickAtmosphere(color, positionWS)` where they had URP's `MixFog` (their
  `fogFactor` varyings are still there, unused). It only runs in the `FOG_*` variants, so the scene fog still has to
  be on (`Game.SetupLighting` keeps Linear 50-420 just for the keyword; `MiniMap` turns it off for its picture, so the
  map has no haze). Everything in the haze is set by `Sky.SetAtmosphere` as globals (`_FlickAtmoSun`, `_FlickAtmoHaze`,
  `_FlickAtmoGlow`, `_FlickAtmoFog`): `Sky.HazeDensity` 0.002/m, `HazeFalloff` 0.012/m, `HazeClear` 20 m (no haze
  nearer), `SunGlow` 0.55, and everything is fully haze by the far clip less 10 m (`Game.FarClip` 450), so nothing
  pops at the far plane.
- **Sky** (`FlickSky.shader`, `Sky.cs`): a paler zenith (0.44, 0.63, 0.90; was 0.25, 0.50, 0.86) that fades to the
  same haze colour at the horizon (so the city and the sky meet in one haze), a quadratic gradient, a softer sun
  glow. The clouds are lit: two samples toward the sun give each point how much cloud the light passes through, so
  they're bright on the sun side, grey-blue in their own shade, with a bright edge against the sun, and fade into the
  haze far off.
- **Light and grade** (`Game.SetupLighting`, `PostFX`): sun 2.3 (was 1.5), slightly warm (1, 0.94, 0.85), full
  shadow strength (was 0.88); a brighter, cooler sky-lit ambient (sky 0.60/0.68/0.82, equator 0.56/0.58/0.60, ground
  0.50/0.46/0.40) so shadows are dark and blue but the backlit skater still reads. Exposure -0.3 (was +0.3), contrast
  8 (14), saturation 0 (14), temperature 3, bloom threshold 1.1 / intensity 0.3 / scatter 0.65, vignette 0.18. The
  concrete is no longer near-white and the colours look like a photo rather than a poster. Reflection probe 256 (was
  128; it renders only when a map loads).
- **Surfaces** (`Palette`): water dark and glossy (0.93) so it shows the sky like a real fountain, not flat blue;
  granite tiles 1.5 m (were 2.6, which looked blotchy at this scale).
- **The push** (`Skater.cs`): the shove now builds, peaks mid-stroke and eases off (half a cosine over
  `pushContact`; `pushTotal` replaces `pushRate`, the total is the same), so the board surges instead of speeding up
  evenly. From a standstill the speed goes 0.02, 0.33, 0.89, 1.58, 1.83 m/s at 0.20, 0.26, 0.33, 0.41, 0.47 s.
- **The body during it** (`SkaterRig.Animate`): `inertia`, a spring (ω 8, ζ 0.6, at most 8 cm) for the body's
  momentum against the board: while the foot shoves, the hips lead (the push goes through the leg into the body);
  any other change of speed (braking, a powerslide, a landing) moves the board first and the body lags or carries
  on, tipping the pelvis with it (110°/m). The board rolls 3.5° onto the side the foot pushes from while it's down;
  the push leans the rider further forward (crouch 0.46, bend ×16); the heel kicks 0.2 m up at a slow push to
  0.4 m at 6.5 m/s (was always 0.45).
- **Standing still** (`SkaterRig.Animate`): the foot comes down after 0.7 s stopped (was 1.2). With it down the
  weight goes onto it: the hips move 0.75 of the way to a point 60% toward the ground foot and drop until that leg
  is nearly straight (0.97 of its length; the ground is lower than the board), so the knee on the board bends; the
  pelvis drops 5° on the ground side and the spine takes 80% of that back out, so the shoulders stay level. The foot
  on the board idly rolls it a few centimetres to and fro (`fidget`, the wheels turn with it), and the breathing is
  deeper.

#### Verification that was done (look, push, standing)

- Compiles with no new warnings (Roslyn, game and editor). Four Windows builds with no errors and no shader
  errors, and a temporary harness (since deleted) that took the same pictures before and after: three maps from
  street level and up high, the skater from the front, a push from standing in slow motion from the side, a rolling
  push from behind and from three-quarters, braking and stopping, standing. The look went through three rounds (the
  first two had too deep a blue sky). After: a soft blue sky, shaded clouds, dark blue-tinted shadows, dark asphalt,
  dark mirror-like water, finer granite, haze only in the distance. The push and stand frames look right (the foot
  plants and kicks back, the body leans into it, the board doesn't slide under the feet; standing, the weight is on
  the ground foot and the board knee is bent); the speed log shows the curve above. No errors in the logs.

#### Not verified yet (look, push, standing)

- **On a phone**: frame rate with the haze (a few more instructions per pixel in every world shader) and the
  256 probe; how the grade looks on a phone screen (it's darker than before: if it looks dull, saturation 0 → +4,
  or exposure -0.3 → -0.15); the Gfx low setting with the haze.
- The replay plays the new motion (it records the transforms and `WheelTurn`, so it should), the real people's
  standing pose (checked only on the default person), riding goofy and mongo stands, the coach and rivals standing.
- Night or other lighting doesn't exist; if it's added, `Sky.SetAtmosphere` has to be called again with the new sun.

## Version 0.28: the replay (2026-12-10)

The user picked the replay editor from a list of ideas: keep the last half minute, then scrub it, slow it down, film
it from other cameras, trim it and save it as a video, so a trick can be saved after it's landed.

- **Recording** (`ReplayRecorder.cs`, on the Game object, `DefaultExecutionOrder(10000)` so it samples after
  everything has moved and the camera has followed). Every 1/60 s of game time: the camera (position, rotation, FOV,
  low / fisheye, a cut flag), what it followed (`FocusPoint`, flat travel direction), and for every `Skater.All`
  (you, a challenge rival, the coach) its rig's root in the world plus each part against its parent. A part takes
  memory only once it has moved from where it was when recording started (about 53 of the rig's 152 transforms do:
  ~2.8 MB for 30 s). The wheels' angle is stored as a number (`SkaterRig.WheelTurn`, unwrapped) because they spin too
  fast to blend between samples. The built body swaps its mesh for the other stance, so each skinned mesh's mesh is
  stored per sample too. A bail's ragdoll gets its own track from the frame it appears. Sound: `SkateAudio.Now` (the
  loops' state) each sample and the one-shots as they play (`SkateAudio.Played`).
- **Its own clock** stops while a menu, the attract camera, the Skater screen, the park editor or the replay is up
  (`Paused`, `cam.attract / showroom / editing / replaying`), so there are no gaps, only a cut. 30 s and at most 1900
  samples are kept. A new map, a park edit or a new look of the player clears it (old copies would ride through moved
  pieces or show destroyed meshes); another skater's new look drops only its old copy.
- **Copies to show**: when a skater's (or ragdoll's) recording starts it's `Instantiate`d into an inactive holder and
  stripped to meshes and bones (joints, scripts, animators, colliders, bodies and audio sources destroyed before
  anything wakes up), with **its own copies of the materials**: a person's materials are made for them and destroyed
  with them (`HumanBody.Destroy`), and a rival's replay outlives the rival (it showed magenta before this).
  `Show(true)` hides every live skater's renderers and mutes their sound; the copies are posed by `Pose(t)`, blending
  the samples either side of t (a cut or a 5 m jump doesn't blend). Sound plays through a `SkateAudio` per skater
  (`Replay(State)`, `Replay(Shot)`), its pitch lowered for slow motion (`Pitch`).
- **The screen** (`ReplayEditor.cs`): opens with `Time.timeScale = 0`, playing the last 8 s. Time bar with the
  clip's handles and pop (white) / bail (red) ticks, BACK, to start, frame back / forward (held: ¼ speed), play,
  speed (1×, ½×, ¼×, 2×), SET START, SET END, SAVE VIDEO; camera tabs GAME CAM (the recorded view, with its
  fisheye), FILMER (low fisheye riding behind-right; smooths its offset from the skater, not its world position,
  which lagged metres behind at speed), ORBIT and TRIPOD (drag, pinch / scroll / triggers). Its smoothing runs on
  replay time, so slow motion is slow for the camera too; a jump in time or a cut snaps it. Input is read directly
  like the menu (touch, mouse, keys, controller); `SkateControls` is blocked while it's up. `SkateCamera.replaying`
  makes the game camera and `PostFX` stand aside.
- **Saving**: SAVE VIDEO asks `VideoRecorder` to start (Android's screen-capture prompt), waits for Recording,
  holds the first frame 0.4 s, plays start → end at the chosen speed and camera with nothing on screen, stops, and
  waits for the save. A tap stops it early. If REC is already running it says so. `VideoRecorder.Spoke` sends its
  messages ("Video saved") to the replay instead of the HUD while the replay listens.
- **Opening it**: REPLAY on the HUD (left of REC), key 3, Menu → Replay (only once you've skated). Under a second
  recorded: "Nothing to replay yet". BACK returns to where it was opened from.

### Verification that was done

- Compiles with no warnings; language test passes (all new texts in Russian and Hebrew).
- A Windows build with a temporary harness (since deleted) that skated, ollied, kickflipped, rode switch,
  heelflipped and bailed, took pictures of the live game, then opened the replay at the same moments: the replay
  frames (skater, flipping board, ragdoll, camera) match the live ones. Also checked: every camera, orbit and filmer
  during the bail, ¼ speed (0.21 s of replay in 0.8 s), trimming and looping round the clip, SAVE VIDEO on a PC
  (says it's a phone feature, once), hiding the controls, closing back to the game and riding on, Menu → Replay and
  back to the menu, a S.K.A.T.E. game against the computer (both skaters in the replay, and the rival still there,
  with its own materials, after the challenge ended and it was destroyed). A sample takes about 0.01 ms on the PC.
  English, Russian with the code-built body (its frames match too, riding switch included), and Hebrew at 20:9.

### Not verified yet

- On a phone: SAVE VIDEO end to end (the capture prompt, the clip's length, the sound in it, the "Video saved"
  message after), touch on the time bar and handles, pinch zoom, how it runs on a phone (the copies are a second
  skinned skater), and memory over a long session.

## Version 0.27: music, sound volumes, a tidier menu (2026-12-10)

The user asked for five things: music from a folder, YouTube Music or Spotify; a volume for each kind of sound; a
tidier map and spot selection; a more visible BACK; a round Switch button with an icon.

- **Music** (`MusicPlayer.cs`, main menu → Music). My music: the folders with songs (MP3, OGG, WAV) under Music,
  Download(s), Audio, Podcasts and the app's own `persistentDataPath/Music`, three levels down, found on a worker
  thread; streamed with `UnityWebRequestMultimedia` (`streamAudio`), in order or shuffled. This needed the built-in
  modules **unitywebrequest** and **unitywebrequestaudio** in `Packages/manifest.json` (they were off). Android asks
  for READ_MEDIA_AUDIO (13+) or READ_EXTERNAL_STORAGE; `RecorderManifest` adds both permissions and a `<queries>`
  entry for Spotify and YouTube Music (Android 11's package visibility). There's no way to play Spotify or YouTube
  Music inside the game without their SDKs and keys, so the menu launches the app (web player on Windows) and the
  game plays alongside it (Mute Other Audio Sources is off); play / pause / next / previous are media key events
  (`AudioManager.dispatchMediaKeyEvent` on Android, `keybd_event` on Windows).
- **Volumes** (`Volumes.cs`, Settings → Sound): All sound (`AudioListener.volume`), Skateboard (`SkateAudio`
  multiplies its loops and one-shots), City (`Ambience`), Music; 0-10 steps on a square curve, PlayerPrefs
  `vol0`..`vol3`. The old on / off pref `sound` = 0 carries over as All sound 0.
- **Map page** (`GameMenu`): Map and Spots are one full-screen page: map tabs on top, spot cards below grouped by
  whichever side of "A · B" repeats on that map (cities on World Spots, parks and places elsewhere), groups kept whole
  and flowed into 2-4 columns; arrows move to the nearest card that way.
- **BACK** is a gold pill at the bottom left of every page (`AddBack`, drawn apart from the list); **Switch** is a
  round button with a procedural icon (a board inside two turning arrows, `Hud.SwitchIcon`) and SWITCH under it.

### Verification that was done

- Language test: all new texts in Russian and Hebrew (`{0} spot` joins the one-form exemption: Hebrew says "one spot").
- A Windows build with a temporary screenshot harness (since deleted): main menu, every map's page, Settings,
  Sound, Music (off, My music, Spotify), the trick list, the HUD. With an OGG and a WAV in the app's Music folder,
  the scan found them, the first played and Next went to the second.

### Not verified yet

- On a phone: the permission prompt, opening Spotify / YouTube Music, the media keys reaching them, MP3s (only OGG
  and WAV were tried), and the Switch button's place beside the trick board (the PC build has no trick board).

## Version 0.26: map checks and fixes (2026-12-09)

The user said "some of the maps have bugs". They didn't say which, so a checker was written to look at every map:
`Editor/MapChecks.cs` (Flick City menu → Check Maps, or `-executeMethod FlickCity.EditorTools.MapChecks.RunBatch`,
with `FLICK_CHECK_MAP=<part of a map's name>` to check one; run each map in its own editor session, building several
in one session trips over editor-only leftovers). For each map: every start point (ground under it, room to stand,
nothing just ahead, no sudden drop), every goal (ground in its boxes, enough grind line, a big enough drop, a grind
name some grind has, its spot exists, translated), the grind lines (nothing holding them up, something solid on top),
meshes (empty, NaN, upside down, nothing on top). FAIL can't work; WARN is worth a look.

| Found | Fix |
|---|---|
| **Freedom Plaza had no plaza.** The OSM way used as the platform is a 1 m band round three sides of it, so the game built a U-shaped ledge and the middle (the inlaid plan, the lawns, two goals) was at street level | The platform is the band's convex hull (`Hull`): 86 x 28.6 m at 0.6 m |
| The Kulturforum handrail goal asked for a grind named "Rail", which no grind is | Any grind |
| Flick City's School and Plaza starts were lined up with the stairs' centre handrail: rolling straight on went into its post | Moved beside it (x -2 and 3.8) |
| Grind lines under things: kerbs under buildings, raised yards and the loading dock (Flick City, World Spots), planter ledges under the walls between World Streets places | `GrindRail.TrimBuried`, run at the end of every map's build, cuts a line where something solid sits on it and keeps what's in the open |

Left as they are (on purpose): the bowl starts at Venice and Marseille stand at a drop-in edge; Triangle Park's and
Pulaski's starts face the stage and the ledge they're for; the République and Dizengoff rims and Lujiazui's glass walls
are open in the middle. The checks don't ride the map: whether a goal is easy enough, and how things feel, still needs
playing.

## Version 0.26: World Streets' second row (2026-12-09)

Version raised to 0.26 (`ProjectSetup.cs`); `Builds/Skate v0.26.apk` built 2026-12-09 in 3.5 minutes (65.2 MB), with
the map fixes below it. Released as 0.26.

The user asked to "add more street spots from other cities". Three places in a second row north of the first six
(`KulturforumAt` / `LetnaAt` / `RevolucionAt`, z = 205), each a new city and country. Praça Roosevelt (São Paulo) was
looked at and left out: it is a 300 m long plaza on several levels and neither OSM nor the aerials say where its skate
area is. Photos from Wikimedia Commons weren't used this time (its API answered 429, too many requests); the layouts are
OSM's outlines and heights.

| What | Where | How |
|---|---|---|
| The converter | `Tools/osm2streets.py` | New: `drop` (way ids left out of the buildings, for things the builder makes itself), a place's `origin` can be a relation (`('r', id)`), and a shape can be a relation (`'r<id>'`): its outline, and its holes as `Name_1`, `Name_2` ... |
| Kulturforum, Berlin | `Kulturforum`, `Slope`, `NearestEdge` (frame origin 52.50902 N, 13.36708 E, the Piazzetta, way 305204106) | OSM maps the Piazzetta as a skillion roof (6 m, falling toward 109 degrees) over a car park, a 2 m terrace beside it and a 6 m forecourt at its top. Built as a granite slope from 4.3 m (west) to 2.3 m (east), the forecourt at 4.3 m, the terrace at 1.2 m with a 2.2 m bank down to it off the slope's east side (a grind line along its top) and OSM's four steps from the terrace to the street, a handrail on one. The car park, the foyer outline and two untagged parts on the plaza are dropped. The heights are OSM's brought down (they count from the car park's floor): approximate |
| Letná, Prague | `Letna`, `ScatterTrees` (frame origin 50.09492 N, 14.41568 E, the plaza, relation 12273886) | The plaza's holes: long ones are granite benches (0.45 m, grind lines), square ones planters with a tree, two big ones planting beds in a 0.4 m kerb; the one next to the Metronome is the plinth (1 m, steps up its north side). The Metronome: a dark base and a 21 m arm leaning 14 degrees. The park has no trees mapped: they're scattered over its lawns |
| Plaza de la República, Mexico City | `Revolucion` (frame origin 19.43617 N, 99.15462 W, the monument, way 158032450) | OSM maps the monument in parts: four piers to 41 m, the block over the arches from 27 m, the drum and the dome. Only the outline is dropped, so the arches are open; `Buildings` gives those parts stone and bronze and no windows. A 0.45 m granite base 2.5 m round it with grind lines. The plaza's holes are its gardens (raised 0.45 m) and the rows of tree planters (0.5 m) |
| Goals | `LangHebrew.cs`, `LangRussian.cs` | Nine new goals, translated. LocTests pass |
| Pictures | `Editor/SpotShots.cs` | Each from above, the slope, the bank, the steps, the plaza, the Metronome, under the monument |

## Version 0.25: ambient sound (2026-12-09)

The user asked to add "the ambient city sounds too from our previous conversation" and release. No earlier talk of
ambience was found (not in the transcripts here, the repo or the 0.23/0.24 notes), so it was made the way the skate
sounds were: CC0 recordings from Freesound, through `Tools/sounds`.

| What | Where | How |
|---|---|---|
| The loops | `Resources/Sounds/amb_street`, `amb_plaza`, `amb_beach` (`Tools/sounds/cut.py`, `ambience()`; `python cut.py amb` cuts only these) | Street: traffic from a third-floor balcony (Freesound 110310); plaza: a busy pedestrian street in Liuzhou (716384); beach: Ipanema (410432). Each is 53-55 s from the recording's steadiest 15-20 s stretches (measured: 0.25 s loudness, no event more than a few dB over the median), each stretch brought to the same overall level (waves and passing cars kept), joined with 1.5 s crossfades, closed with 2 s. -22 dBFS RMS |
| Import | `Editor/SoundImport.cs` (version 2) | `amb_*` are Compressed In Memory (ADPCM), not decoded on load (about 4.7 MB each decoded) |
| Playing | `Game/Ambience.cs`, `Game.cs` (start and `LoadMap`) | 2D loop at 0.32, priority 200 (below the skate sounds), from a random point; changing map crossfades over 1.5 s. Flick City and World Spots: street; MACBA and World Streets: plaza; World Parks: beach. The sound switch mutes it with the rest |

**Not checked yet**: how loud it sits under the skate sounds on the phone's speaker.

## Version 0.25: World Streets, real street spots (2026-12-09)

The user asked for real street spots "also from israel, japan, paris, etc", built like MACBA (real size, as precise
as the data allows). A fifth map, `Game.MapNames[4]`. Version raised to 0.25 (`ProjectSetup.cs`);
`Builds/Skate v0.25.apk` built 2026-12-09 in 2.7 minutes (65.1 MB, with the ambient sound). Released as 0.25.

| What | Where | How |
|---|---|---|
| The places | `World/Real/WorldStreets.cs`, map 4 in `Game.MapNames` / `BuildMap` | Place de la République (frame origin 48.86750 N, 2.36382 E, the monument), Dizengoff Square (32.07800 N, 34.77420 E, the fountain), Sankaku Koen / Triangle Park (34.67208 N, 135.49796 E), Freedom Plaza (38.89585 N, 77.03067 W, the raised platform). Each in its own walled block (x east, z north, metres) at `RepubliqueAt` / `DizengoffAt` / `TriangleAt` / `PulaskiAt`, west to east, touching |
| The data | `Tools/osm2streets.py` → `World/Real/StreetsData.cs` (generated; extracts in `Tools/osm/*.osm`) | One `RealPlace` per place: buildings (kind, height, min height, outline clipped to the block), squares, lawns, water, street centre lines and widths (clipped to the block in C#), trees, and named OSM shapes the builder stands obstacles on (`PLACES` in the script lists the way ids). Drops anything underground or indoors; building parts replace their building when they cover it. Run `python -I Tools/osm2streets.py Assets/Game/Scripts/World/Real/StreetsData.cs` |
| République | `Republique`, `Monument`, `StepsAlong` | The monument fitted to OSM's ring of water: a 0.34 m stone rim you can grind (56 chained rails), the base, drum, pedestal and a simple Marianne. The terrace at the south-east end is OSM's steps outline: full seven steps (1.05 m) along the north-east side, dying away at both ends where the square slopes up to it (read off Panoramax street photos). The steps' start is in a lane the trees leave clear, 30% along them; benches keep out of it |
| Dizengoff | `Dizengoff` | Pool rim 0.45 m round OSM's fountain outline (17.5 m across), the Fire and Water column and rings in the middle, a bench inside each lawn |
| Triangle Park | `Triangle` | OSM's park outline raised 0.6 m in four 15 cm steps all round, grindable edges, trees in round planters (positions eyeballed off aerials, so approximate), the clock post; the koban is the brick building in the south-east corner |
| Freedom Plaza | `Pulaski` | OSM's platform raised 0.6 m with grind lines on every edge, the city plan inlay (OSM paths inside its `Plan` area, drawn 1 m wide), lawns in the plan, the fountain block 0.9 m, Pulaski's plinth and a blocky horse and rider, planters 0.45 m along both sides, the flagpoles |
| Southbank | `Southbank`, `GroundWalls` (frame origin 51.50666 N, 0.11657 W, the Undercroft, OSM way 246278864) | The Queen Elizabeth Hall (the building over the Undercroft) starts at the 3.6 m ceiling, walled in round the skate space at ground level. Inside OSM's outline: the north-west side open to the river walk, walls with paint panels elsewhere, 1.3 m banks along the three back walls, the raised level (0.9 m) at the east end with a bank and three steps, square pillars on the hall's 7.5 m grid with strip lights, five painted blocks. The Thames beyond a wall 12 m out from the Queen's Walk (OSM way 4338129; the river's own polygon isn't in the extract). Layout read off Commons photos (2011-2026): approximate |
| Brooklyn Banks | `Brooklyn` (frame origin 40.71147 N, 74.00295 W, the centre of OSM relation 15902634) | The big banks: 2.2 m of brick up to a wall along the north-east side of the strip under the ramp (way 890862757). Inside the loop (the eastern lobe of way 410301163): an upper level 1.6 m up, OSM's steps there as a 6 m stair set with a centre handrail and a bank either side, two benches. Open again since 2023 (stairs) and June 2025 (big banks); the flat ground's bricks were taken up in 2020 and the little banks are gone. Layout read off Commons photos (2009-2023): approximate |
| Raised roads | `Decks`, `Decks` in `StreetsData` (bridges with layer >= 1, from the converter) | A deck at 2 + 3.5 x layer metres, the mean where decks meet, down to the ground (8%) where one meets a street; drawn only above 1.5 m and only to look at. Steel columns every 16 m where the deck is over 4.5 m, solid, on the ground or a bank but not on the flat skate areas (`keepClear`) |
| Pictures | `Editor/SpotShots.cs` with `FLICK_SHOTS_MAP=streets` | Each spot, each place from above, and views of the monument, the steps, the fountain, the stage, the ledge, the Undercroft, its platform, the big banks and the Brooklyn stairs |

Spots: République monument, seven steps, the square (the challenges' battle start); Dizengoff fountain and square;
Triangle Park and its stage; the Pulaski ledges and L'Enfant's plan. Goals (all translated, LocTests ALL PASSED): grind 8 m
round the monument's rim, ollie down the seven steps, a 4,000 point combo on the square; grind 6 m of Dizengoff's rim,
carve round it at 18 km/h; ollie off the stage, grind round a tree planter; grind 6 m of the Pulaski ledge, manual 10
m across the plan, kickflip off the plaza; grind a block under the Southbank, ollie off its platform, a 3,000 point
combo in the Undercroft; air a metre off the big banks, bomb them at 22 km/h, ollie down the Brooklyn Banks stairs, grind
their handrail. The user added Southbank and the Brooklyn Banks after seeing the first four (findskatespots.com was
suggested as a source, but its terms forbid scraping and reuse, so only open data and Commons photos were used).

**Not checked yet**: riding it (no ride test was run for this map), whether every goal can be done, the frame rate on
the phone (about 200 buildings and the Brooklyn decks), and the version number (still 0.24's).

## Version 0.23: real skateboard sounds (2026-12-09)

The user asked for more realistic sound, chose real recordings over better synthesis, and said everything sounded
off. Version raised to 0.23 (`ProjectSetup.cs`); `Builds/Skate v0.23.apk` built 2026-12-09 (60.9 MB). Committed as
`919560c` and released as `v0.23` on GitHub.

- **The recordings**: 20 CC0 (public domain) recordings from Freesound, listed with links in `Tools/sounds/CREDITS.md`.
  No ready-made free skate pack exists (the good ones are paid), so they were picked one by one. Back Pocket Sound
  (`bspiller5`) gave the rolling, the concrete grind and the ledge slides; Sheyvan gave the pops and seven landing
  impacts. With the user's OK, the previews (HQ OGG, 6.4 MB, no login) were downloaded to `Tools/sounds/raw`, which
  git ignores.
- **The pipeline** (`Tools/sounds/README.md`): `SoundDecode.RunBatch` (editor) decodes the OGGs to WAV with Unity,
  because Python here has no OGG decoder. `Tools/sounds/cut.py` (numpy only) then cuts the 26 clips in
  `Assets/Game/Resources/Sounds` (3 MB of 16-bit mono WAV). It resamples by FFT to 44.1 kHz and high-passes at 45 Hz.
  - **Loops** are levelled (a 0.15-0.3 s envelope divided out, so they don't pulse), spliced from 2-3 sections with
    60 ms equal-power crossfades and closed with a 150 ms one.
  - **One-shots** are trimmed, faded and peak-normalised.
  - The sections were chosen by measurement: loudness envelopes, the steadiest windows, and where the knocks are.
    Nobody listened, so they need a listen on the phone. The loops measured 1.8-3.5 dB of 20 ms level spread, and
    each loop's wrap-around step was smaller than a normal sample step.
  - `SoundImport.cs` (an AssetPostprocessor) imports the folder as mono, DecompressOnLoad and ADPCM. ADPCM keeps the
    loops sample-exact.
- **SkateAudio**:
  - **Rolling** is two loops. `roll_slow` (smooth skatepark concrete) fades into `roll_fast` (a fast city street,
    with sidewalk joints about every 0.42 s) by equal power from 2.5 to 8.5 m/s. Volume follows `(speed/7)^0.7`,
    pitch rises by about 25%, and the rolling cuts quickly in the air.
  - **Takes**: one-shots load `name_1`, `name_2` and so on, and play a random take, never the same twice in a row,
    with ±4-5% pitch.
    - 5 pops.
    - 7 landings: harder landings are louder and up to 7% deeper.
    - 7 metal **clanks**, which play when a grind or slide starts on a rail. Ledges use a landing pitched up.
    - 1 bail.
  - **Shot sources**: one-shots take turns on 4 AudioSources, so a new take's pitch doesn't bend one still ringing.
  - **Loop starts**: loops start at a random point, so the rival's sounds don't line up with yours.
  - **Fallback**: anything missing is made in code as before. That includes the push and the flick, which have no
    recording; the pushing recording's strokes are buried under the wheels.
- README's "everything is our own" line now credits the Freesound recordings.
- **Version 0.24: the push and the flick** (`Builds/Skate v0.24.apk`, 61.0 MB, released as `v0.24`). The user asked for recordings of these too, and okayed
  the download. There is no CC0 recording of a skate push or a griptape flick as such, so:
  - **The push**: `push_1`-`push_7` are a sneaker scraping concrete (LPA134, 329514: separate scrapes, clean
    silence between). `push_8` is a real push stroke from a skateboard on a road (765875). That recording's
    strokes sit only 12-15 dB above the wheels, except the one at 14.62 s (20 dB), which is kept and gated:
    `cut.py`'s `gate` holds 60 ms, then decays with a 70 ms time constant.
  - **The flick**: `flick_1`-`flick_7` are back-and-forth strokes of sandpaper on wood (542509), the closest
    thing to a shoe on griptape.
  - Strokes were found from their onsets: the first 5 ms frame within 20 dB of the peak, ending where the level
    stays 30 dB under it.
  - A pavement scuff (488079) was cut and dropped: too quiet and thuddy, more a footstep than a push. A street
    ride (540777) and hands on sandpaper (839126) were downloaded but not used.
  - `SkateAudio`: push volume 0.35 (was 0.45) and flick 0.28 (was 0.35), since the recordings are denser than the
    sounds made in code were.

## Version 0.22: higher ollies, faster pushing, video recording, mini map (2026-12-09)

The user asked for four things: jump higher by holding the right control longer, ride faster by holding the left one
up, an option to record video, and a mini map. Version raised to 0.22 (`ProjectSetup.cs`); `Builds/Skate v0.22.apk`
built 2026-12-09 (60.0 MB, 6.2 minutes). Committed as `b8c9901` and released as `v0.22` on GitHub.

- **Charged pop** (`Skater.cs`): `windupHeld` counts real time (unscaled, so Trick Mode doesn't stretch it) while the
  tail is held down on the ground (`IsWindup`: the stick pulled back past 0.6, or a thumb resting on the board's
  tail; up / the nose for a nollie; not in a manual). It survives 0.4 s after the thumb leaves the tail (the flick is
  on its way). `PopCharge` = 0 until `chargeStart` (0.15 s, a quick ollie's own pull-back), full after `chargeTime`
  (0.85 s) more. `PopFromGround` multiplies the pop speed by `1 + chargeBoost * charge` (0.35: about 1 m instead of
  0.55 m) and uses the charge up. The rider crouches deeper as it charges; the HUD shows a **POP** meter over the
  trick line (`Hud.DrawPopCharge`). Grind and wall pops aren't charged.
- **Sprint pushing** (`Skater.cs`): `pushHeldTime` counts while push is held. `Sprint` goes 0 → 1 from `sprintDelay`
  (1 s) over `sprintBuild` (3 s); the push cap goes from `maxPushSpeed` (6.5 m/s, 23 km/h) to `sprintPushSpeed`
  (9 m/s, 32 km/h) and the push interval from 0.7 to `sprintInterval` (0.5 s). The rival and the coach push to 4.7 /
  5.4 m/s, under the old cap, so they're unchanged.
- **Video recording**: `VideoRecorder.cs` (C#) and an Android plugin in `Assets/Game/Plugins/Android` (Java, compiled
  by Unity's Gradle build). **REC** in the top right row (`Hud.Button.Record`, `ControlFrame.Record`) starts it:
  `ScreenRecorder.start` opens `ProjectionActivity` (invisible) for Android's "start recording?" dialog; on yes it
  starts `RecorderService`, a foreground service of type mediaProjection (required since Android 10/14), which makes
  a `RecorderSession`: a VirtualDisplay into an H.264 encoder's surface (the screen's shape, at most 1920 × 1080,
  fallback 720p), and an AAC encoder fed with the game's own sound (`AudioTap` on the audio listener copies the mix
  in `OnAudioFilterRead`; `VideoRecorder` sends it each frame through `writeAudio`), both into a `MediaMuxer` MP4.
  The muxer starts once both tracks are known (video alone after 1.5 s without sound), then waits for a key frame.
  Sound time is kept with the picture (a stall or a dropped chunk skips its clock ahead). REC again (it shows
  REC m:ss in red) stops: the encoders finish, the file goes into the gallery via MediaStore under
  **Movies/Flick City** (Android 10+; before that the app's own Movies folder, scanned). Leaving the game while
  recording stops it (`OnApplicationPause`). Messages: Video saved / Not recording (said no) / Too short to save /
  Couldn't record. On PC, REC says it's a phone feature. `Editor/RecorderManifest.cs` (an
  `IPostGenerateGradleAndroidProject`) adds the activity, the service and the FOREGROUND_SERVICE(_MEDIA_PROJECTION)
  permissions to Unity's generated manifest; no custom manifest. The built-in **Android JNI** module had to be
  turned on in `Packages/manifest.json` (it was off, and `AndroidJavaClass` lives there).
- **Mini map** (`MiniMap.cs`, `Shaders/FlickMiniMap.shader`, material `Resources/FlickCity_MiniMap.mat` made by
  `ProjectSetup` so the shader ships): a round, heading-up map under the top-right buttons, 4.4 HUD units across, 60 m
  to the rim. The picture is taken once per map (and when the park editor closes) by an orthographic camera over
  the map's bounds (renderers under 700 m across, and the spots, plus 30 m) into a 1024 or 2048 render texture, with
  fog off; the shader turns it to the camera's heading, darkens the rim and draws the skater's gold arrow; the
  spots are gold dots and N marks north (IMGUI). Settings → **Mini map** (PlayerPrefs `minimap`, on by default).
  `Editor/MiniMapShots.cs` (Flick City → Render Mini Maps; `FLICK_SHOTS_MAP` 0-3, one map a run) saves the picture
  and the round view as PNGs: both Flick City (about 880 m across) and World Spots (565 m) get 2048 px.
- Help, README and PLAYTEST (section 15) say how; 14 new texts in Russian and Hebrew.

Tests: LocTests ALL PASSED; QuarterAirTests ALL OK; the APK builds, its manifest has the activity, service and
permissions, and its dex has the four recorder classes (no minify). The mini map renders right in the editor (Flick
City and World Spots looked at). **Not checked yet**: all of it on a phone. In particular the recorder (the
permission dialog, a recording with sound in step, the gallery entry, Android 14's single-app choice), how high a
full charge feels and whether 32 km/h is the right sprint, and whether the mini map clears the trick board on a
short phone (its bottom is at about 0.32 of the screen height, the board's top at 0.35 at the largest board).

## Version 0.21: quarter pipe airs fixed, 90° and 180° quarters (2026-12-08)

The user said "the air on quarter is not working correctly" and asked for 90 and 180 degree quarters. Released
in 0.21. `Editor/QuarterAirTests.cs` (Flick City → Test Quarter Airs; `-batchmode -nographics`) rolls the
player into each ramp piece on a floor 400 m up, at a few speeds and angles, and logged what was wrong first:

| Was | Why | Now (`Skater.cs`) |
|---|---|---|
| The park's quarter pipe (72°, with a deck) never launched: the rider rolled over the lip, across the deck and off its back | `SampleGround`'s front ray landed on the deck while the averaged, smoothed ground normal was still under the 63° vert test, so the board followed it onto the deck | `AtLip`: going up a ramp, four probes up to `lipLook` (0.35 m) ahead look for the surface turning > 30° away (a deck, a spine's far side) or ending; if the face just below that is steeper than `VertFace` (normal y 0.45), launch there with that face's normal |
| The big quarter launched from past the coping and came down onto the deck's edge ("Landed crooked") | the same: the launch came late | launches in front of the coping |
| Too slow to clear a vert face: fell off it and bailed | the "too slow on a steep wall" rule | slower than `lipStallSpeed` (1.5 m/s) at the lip: stops there and rolls back in; the fall-off rule only applies going across a wall (`|forward.y| < 0.7`) |
| Stick grabs and late flips didn't work for most of a quarter air | `RailNear` counted the coping as a rail about to be ground (the direction filter is skipped when moving straight up) | `RailNear` needs ≥ 1.5 m/s along the line (as `TryStartGrind` does) and is off while rising in a vert air; holding a grab is never meaning to grind |
| Carving up at an angle came down sideways | the automatic turn was always 180° | the turn is from the way you went up the face to the mirror of it (180° straight up, less at an angle); steering the other way goes the long way round |
| The spine sent you back down the side you came up | every vert air came back | `SpineBeyond`: a face going down the other way just past the top: carry on over at `spineCarry` (0.9 m/s), the board pitching over to the far face |

New pieces (`ParkKit`, on the end of `PieceKind`: `QuarterCorner`, `QuarterRound`): the quarter pipe's own profile
(2 m radius, 72°, 1.5 m deck) swept round a centre, facing the middle, by `Shapes.QuarterArcMesh` (90° from 1.2 m out,
180° from 2.2 m out), a `RingMesh` deck and copings of 15° grind lines. `GrindStep` now carries a grind onto a line
that starts where the last ended (within 5 cm, < 35° turn): `NextRail`. A vert air on a curved ramp follows the
coping round (`CopingCurve`: the face's normal ±0.5 m along it, degrees per metre; `AirStep` turns the velocity and
board by it). The 90° piece only has about 5 m of coping: a steep carve along it can still fly off its end.

Tests: QuarterAirTests ALL OK (21 runs: straight, 15°, grabs by key and by stick, turned 90°, too slow, the spine
transfer, both new pieces at angles and grinding round their copings); ParkEditorTests ALL OK; LocTests ALL PASSED;
FlickStickTests 99/99 and 24/24; BowlRideTests (World Parks) ALL OK with these changes. **Not checked yet**: on the phone, and the park editor's catalogue now has 5 rows of
cards instead of 4 (each a fifth shorter).

## Version 0.21: World Parks, real skateparks and pools (2026-12-08)

The user asked for full skateparks from around the world, pools included, after MACBA ("real spots, precise, not a big
map"). Released in 0.21.

| What | Where | How |
|---|---|---|
| The parks | `World/Real/WorldParks.cs`, map 3 in `Game.MapNames` / `BuildMap` | Venice Beach (frame origin 33.98708 N, 118.47527 W), Bondi (33.89218 S, 151.27421 E), Bowl du Prado (43.25188 N, 5.37462 E), each in its own frame (x east, z north, metres) at `VeniceAt` / `BondiAt` / `PradoAt` on one promenade by the sea. Paving: each park's OSM outline (Venice relation 10311632, Bondi way 448038499, Prado way 127298335), smoothed and grown 2.5 m |
| The bowls | `World/Real/Bowls.cs` | A `Bowl` is a coping line (control points, Catmull-Rom, resampled every 0.4 m), depth anchors blended by inverse distance (so one outline holds a shallow and a deep end, lobes of different depths, and humps), and a transition radius. Each coping point gets a column: vertical where the bowl is deeper than its radius, then round the curve to the floor; where the bowl is narrower than its curve the radius tightens to fit. A floor sheet under it, pool coping or a steel pipe, an optional tile band, and the coping as chained grind lines (the skater's `NextRail` carries a grind round) |
| Decks with holes | `Footprints.FlatWithHoles` | Holes joined to the outline by cuts, then the ear clipper (which now skips the cut's doubled corners and looks on from its last ear). Logs a warning if the triangles don't cover the outline less its holes |
| Where the shapes came from | Traced by eye off Esri World Imagery (Prado, Bondi) and Bing aerials (Venice), zoom 19-20 (about 0.1 m a pixel), checked by drawing the traced lines back over the photos | Depths: Venice clover 9 ft, snake run 3 ft basin to 7 ft kidney (park descriptions); Bondi 3 m deep end, 1.5 m shallow (skater guides, they vary 3-4 m); Prado 1.7-2.7 m (Made in Marseille). Not modelled: Venice's street section beyond three ledges, a rail and a bench; Bondi's blue bank; the shapes inside Prado's east bowl other than its hump |
| Tests | `Editor/BowlRideTests.cs` (Flick City → Test Bowl Rides; `-batchmode -nographics`) | Plays map 3: airs out of the deep walls, rides over hips and humps, drops in off the deck, runs the snake, grinds round two copings. ALL OK, with one known case logged: a 7 m/s run straight into the snake run's end wall airs and lands sideways (angled vert airs off curved walls; the skater's air code, which the quarter-air session is changing). At low speed a vert air can also end balanced on the lip |
| Pictures | `Editor/SpotShots.cs` with `FLICK_SHOTS_MAP=parks` | Each spot, the parks from above, and views in the clover, snake, Bondi pool, Prado clover and double bowl |

Spots: Venice clover bowl, snake run, street (the challenges' stretch); Bondi bowl, street bowl; Marseille clover,
double bowl, east bowl. Goals (all translated): air a metre out of the clover bowl, grind 5 m of its coping, pump the
snake run to 20 km/h; grind 4 m of the pool coping, air out of the deep end, bank a 5,000 point combo in the street
bowl; air out of the clover, grind 3 m of the spine, pump the east bowl to 18 km/h.

Batch play mode with graphics crashed once with a D3D12 "device removed" error (the GPU driver), the same day the PC
crashed: run play-mode tests with `-nographics`. **Not checked yet**: riding it on the phone, and the frame rate.

## Version 0.20: MACBA Barcelona, a real place at real size (2026-12-08)

The user asked for real spots, precisely, on a small map, "based on Google Earth", and left the place to Claude. Google
Earth's 3D data can't legally go into a game, so the layout is **OpenStreetMap** (ODbL: credited in the menu and the
README). Researched picks: MACBA was the most praised street spot in every list (with Sofia's NDK, EMB, Pulaski), and
its forecourt is compact, so it came first.

| What | Where | How |
|---|---|---|
| The data | `Tools/osm/macba.osm` (the OSM API's `map?bbox=2.1648,41.3818,2.1690,41.3848`, 1.4 MB) | Downloaded 2026-12-08. Overpass was over capacity; the main API's `/api/0.6/map` worked |
| The converter | `Tools/osm2map.py` (Python 3, standard library only) | `python -I Tools/osm2map.py Tools/osm/macba.osm Assets/Game/Scripts/World/Real/MacbaData.cs [preview.json]`. Origin: the middle of MACBA's forecourt; x east, z north, metres. Building parts stand in for their outline when they cover 85% of it, else the outline stays and only taller parts go on top. Height: OSM's height, else storeys × 3.3 + 1.2; no storeys: 1 for kiosks, toilets, sheds and anything under 60 m², else 5. The fenced MACBA extension site counts as square |
| The data file | `World/Real/MacbaData.cs` (generated, don't edit) | 158 buildings, the museum footprint and its tower, 19 squares, 25 streets, 30 trees |
| Meshes | `World/Real/Footprints.cs` | Ear-clipping triangulation, prisms (walls, roof, underside), flat areas, street strips, polygon facades with the photo-window UVs of `Shapes.FacadeMesh` |
| The map | `World/Real/Macba.cs`, map 2 in `Game.MapNames` / `BuildMap` | Buildings from the data (plaster colours with photo windows; old stone ones plain), the museum white (tower 19.5 m). The forecourt in its own frame (yaw 53.2°, i.e. the front runs 36.8° north of east) on OSM's outline of it: the long ledge 52 m, 0.6 m high at the south-west end to 1.0 m at the north-east end (heights read off Wikimedia Commons photos with people in them, so close, not measured), the big three (3 × 0.2 m, 0.9 m treads) off the south-west end, the glass front with white fins. Spots: long ledge, big three, Plaça dels Àngels. Goals: grind 6 m of the ledge, kickflip off it, manual 8 m along the forecourt, ollie the big three. The challenges' stretch runs 40 m along the square, 20 m out from the ledge |
| Pictures | `Editor/SpotShots.cs` with `FLICK_SHOTS_MAP=macba` | Each spot plus views from the air, of the square, the big three, the ledge and the challenges' stretch |

Checked: it compiles; the pictures were looked at (the front, the ledge, the big three and the square look like the
photos; the challenges' stretch is clear); Test Languages passes (742 texts). **Not checked yet**: riding it in play
mode or on the phone (grinding the sloped ledge, the goals ticking, the lessons on this map's stretch), and the frame
rate with 158 buildings with mesh colliders. Not modelled: the 5-stair some guides mention (where it is couldn't be
confirmed), the banners, the sculpture (no artworks, as in World Spots), bike racks, benches. The ground is flat; the
real square falls a little toward the north-east, which is why the ledge gets taller there.

To make another real place: download its OSM extract, copy `osm2map.py`'s ORIGIN/STONE/MUSEUM settings for it (the
special building and the frame are MACBA's today), and write its builder like `Macba.cs`.

## Version 0.19: Learn to skate (2026-12-07)

Asked for: "add option to teach the new player how to play: first to show him, then the player must do that, for
example how to ollie, grind, kickflip". Menu → **LEARN TO SKATE** (second row, value `3 / 9`, `DONE` or `PLAYING`)
opens a page of the nine lessons. In version 0.19 (`Builds/Skate v0.19.apk`, built 2026-12-08).

| What | Where | How |
|---|---|---|
| The lessons | `Game/Tutorial.cs` (`Lessons`) | PUSH (15 km/h), OLLIE, KICKFLIP, HEELFLIP, POP SHOVE-IT (either way), MANUAL (2 s; 1.9 counts), GRAB (any grab off a big kicker), 180 (`SpinDeg` ≥ 180), 50-50 GRIND (any grind over 0.8 m on a long rail). Each has a goal line and how-to texts for the board, tilt (if different), stick and PC, and the moves the ghost draws (`TrickList.Gesture`, as in the trick list), one set for the board and one for the stick. Nollies don't count for the pop lessons |
| Steps | `Tutorial.Update` | **Intro** (1.6 s card: "LESSON 2 OF 9", the name, WATCH; the coach on the start line, you to the side) → **Show** (the coach's demo; TRY IT skips it) → **Try** (you on the line, the coach to the side; WATCH AGAIN, SKIP; RESET = back to the line) → **Passed** (2.6 s "NAILED IT!", "Next: KICKFLIP") → the next lesson; after the last, **Done** ("THAT'S THE BASICS!", tap to go back to skating at the spot). You're locked (`SkateLocked`) except on your go and while passing. Paused while the menu or help is up. If the coach bails, the demo starts again once they're up |
| The coach | `Tutorial.MakeCoach`, `Demo`, `Pop` | A second skater like a challenge's (another real person, your stance, `Npc`, external controls, 3D sound, no collision with you). Its demos are scripts of `ControlFrame`s, like `RivalBrain`: push to a speed, then the move with `DirectTrick` (flips), `ManualKey`, `GrabKey` (Indy), `BoardPress` (the 50-50), `Steer.x` held until it's round (the 180). The world goes into slow motion (`TimeScale` 0.25 while the thumb draws, 0.35-0.6 in the air; `Game.Update` uses it in place of Trick Mode's pace) |
| The ghost thumb | `Tutorial.ThumbAt`, `DrawMove`, `ToGui`, `DrawLeft` | A thumb (dot and gold ring) that comes down, draws the move leaving a gold trail over a faint one of the whole move, holds and lifts. On the board it comes down where the move starts (`BoardPad.ScreenOf` of that zone, the middle for a press) and moves by `BoardPad.Scale` (× `Sideways` across), the way `BoardPad.StickAt` reads a finger, so copying it does the move. On the stick, round the trick stick hint's spot (on PC, the same spot for the mouse). Left side: a push (a drag up, or a tap with tilt steering) and the held steer for the 180 (a tilted phone with tilt steering). In the demo the coach's script starts each move in step with the coach; on your go it loops (3.6 units/s, 1.2 s holds, 0.9 s rest), fainter, and hides while your thumb is on the trick board or stick |
| Judging | `Tutorial.Judge`, `Missed` | On your go, what you land (`AirLanded`), your longest manual and any grind are kept until the combo banks (`ScoreKeeper.Banked`), then checked. Not it: "NOT QUITE" with "That was {combo}" (or "Hold it for 2 seconds", "No grab that time", "Not all the way round", "No grind that time"), and back to the line after 1.6 s if the lesson has a kicker or rail or you're 12 m away. A bail: the game's own Bail! message, back after 3.5 s. Rolled 6 m past the kicker or rail without trying, or 70 m off: back to the line. PUSH passes on speed alone |
| Props | `Tutorial.BuildProp` | Park editor pieces (`ParkKit.Build`) for the lesson only: a **BigKicker** centred on the line 20 m out, a **LongRail** 14-22 m out, 0.4 m to the right of the line so you roll beside it. Both on Main Street's flatground (`City.Battle`), on both maps |
| Grind reach | `Skater.grindReach` | New field (0.5 m, as before) for how far to the side of a rail the board locks on; `RailNear` uses it + 0.3. The grind lesson gives the player 0.8 so an ollie from beside the rail catches it |
| Saved | PlayerPrefs `lessons` | A bit per lesson done. `Tutorial.DoneCount`, `IsDone`, `FirstToDo` (the lessons page starts there) |
| Buttons | `Hud.Lessons`, `LessonButtons`, `Button.LessonA/B`, `ControlFrame.LessonA/B` | Top left under the score: TRY IT (gold) during the demo; WATCH AGAIN and SKIP on your go. While lessons are on, the MARK / BACK buttons and the spot banner are hidden (the marker keys do nothing). `Hud.DrawButton` now shrinks a label to fit (Russian) |
| Panel | `Tutorial.DrawPanel` | Top middle (kept clear of the buttons top right, `Hud.TopButtonsX`): "LESSON 2 OF 9", the name, how to do it on the controls you use (`TouchMode`, `BoardMode`, `TiltSteering`), then WATCH or "YOUR TURN · LAND AN OLLIE" |
| Stopping | `Game` | Starting a challenge, going to a spot, another map or the park editor stops the lessons (the coach and props go); QUIT LESSONS on the lessons page goes back to the spot. Customize, Next spot and the marker are off during lessons. `StartTutorial` counts as starting the game, so the first-time help doesn't cover lesson 1 |
| Languages | `LangHebrew.cs`, `LangRussian.cs`, `LocTests` | 57 new texts in both. The lessons' texts are shown through variables, so `LocTests` reads them from `Tutorial.Texts()`. Lesson names stay English (trick names) except PUSH (דחיפה, ТОЛЧОК) and GRAB (גראב, ГРЭБ) |

### Verification that was done

- Compiles with no errors or warnings in our code: Roslyn, then Unity itself (the Windows build, and switching back
  to Android afterwards).
- The APK: `Builds/Skate v0.19.apk`, 59.9 MB, 9.7 minutes, exit 0. `aapt2 dump badging`: `com.misha.flickcity`
  0.19 / 19; `unzip -t` clean. `Skate v0.18.apk` is untouched.
- `LocTests` in batch mode: all pass (785 Hebrew and 803 Russian entries; 739 texts found, all in both).
- A temporary Windows build with a harness (deleted afterwards; it fed the player's `ControlFrame` from
  `[DefaultExecutionOrder(-47)]`, between the input and the lessons), 1600×900:
  - English with the phone's board controls, all nine lessons: **the coach landed every demo** (Ollie, Kickflip,
    Heelflip, a 2.41 s manual, an Indy off the kicker, a BS 180, a 7.6 m BS 50-50) and **the player passed every
    lesson** (a kickflip in the ollie lesson got "NOT QUITE / That was Kickflip"; WATCH AGAIN, TRY IT, the finish
    screen, tapping back to the spot, the menu's "DONE" and the lessons page all worked).
  - Hebrew (board) lessons 6-9, Russian with the stick scheme lessons 5-9, and PC lessons 8-9: all passed, the
    coach's demos too. Seen: the ghost on the board (each flip's diagonal, the tail tap and hold, the edge hold,
    the middle press), on the stick, and on PC; the left pad's push and the held steer; the Hebrew panel right to
    left; Russian buttons fitting. No errors in the players' logs.
  - The harness (`ShotHarness.cs` with `-from N -to N -touch -lang N -controls N`, and `ShotBuild.cs`) and the Roslyn
    script (`compile.sh`) are in Claude's temp folder,
    `C:\Users\Misha\AppData\Local\Temp\claude\s\766942605234\scratchpad\harness\`, which can be cleared.

### Not verified yet

- **A phone**: whether a real thumb copying the ghost does the move (the ghost follows `BoardPad`'s maths, but nobody
  has tried it), and the tilt version (the push tap, the tilted phone for the 180) never ran (the PC has no tilt
  sensor). The panel's how-to text in tilt mode wasn't seen.
- Whether 15 km/h, 2 s of manual and the rail's placement feel right for a beginner.
- The PC stick ghost sits low, partly over the PC key hint line at the bottom.

## Version 0.18: Hebrew and Russian (2026-12-06)

Asked for while the user playtests 0.17: "add 2 more languages, Hebrew and Russian". Settings → **Language** cycles
English / עברית / РУССКИЙ; until it's set, the game follows the phone's language (`Application.systemLanguage`).

| What | Where | How |
|---|---|---|
| Lookup | `Game/Loc.cs` | The English text in the code is the key: `Loc.T("SKATE")`, `Loc.F("{0} OF {1} GOALS DONE", d, n)`, `Loc.Count(n, "{0} piece", "{0} pieces")` (Russian's 2-4 form is the key `"few|{0} pieces"`). `Loc.T(text, "context")` looks up `"context|text"` first, for one English word with two translations (`"camera|HIGH"`, `"Eyes|Brown"`: the Skater screen passes the row's label, so adjectives agree with it). A missing text stays English and is logged once (`[Loc] missing ...`) in the editor and development builds. PlayerPrefs `lang` (0 English, 1 Hebrew, 2 Russian); `Loc.Version` goes up on a change |
| Tables | `Game/LangRussian.cs`, `Game/LangHebrew.cs` | `Pairs`: English, translation, sorted. **New text in the game needs a line in both** (`LocTests` lists what's missing). Kept in English on purpose: trick, grind and grab names, SWITCH / FAKIE, the S.K.A.T.E. letters, spot, city and street names, real people, "FLICK CITY". Translated: the rivals' names, "You" / "Player 1", map names. Russian uses "ты". Hebrew avoids gendered forms: infinitives for instructions, nouns for bails ("נחיתה עקומה"), "התור של {0}" for turns, "אני" for "You" |
| Right to left | `Game/Bidi.cs`, `Ui.Text`, `Ui.Label`, `Ui.BeginRtl` / `EndRtl` | IMGUI draws characters left to right, so a line with Hebrew in it is put in visual order first: a cut-down Unicode bidi algorithm for a right-to-left line (W4-W7, N1-N2; English words and numbers like `8,000`, `50-50`, `5°` stay left to right inside it; brackets mirrored; `<b>` / `<color>` tags kept round the same letters). Wrapping styles are wrapped in reading order first (greedy, `CalcSize`), then drawn right-aligned with wrapping off. Results are cached. Only lines with Hebrew letters change, so English and Russian go through untouched. The help screen's four columns go right to left in Hebrew (PHONE on the right); otherwise the layout isn't mirrored (menus stay on the left). A Hebrew text can't end in a lone period after English ("משחק S.K.A.T.E" has none): the period would land on the far left |
| Every text | `GameMenu`, `Hud` (help as `Column` / `Head`), `Challenges` (`Say(player, "You ...", "{0} ...")`: whole sentences, so each language can phrase "you" and "Tal" its own way), `CustomizeMenu`, `ParkEditor`, `GoalTracker`, `Game`, `Skater` / `RivalBrain` (bail and miss reasons), `SkateControls`, `TrickList` (the SPINS & FLIPS note is now two whole sentences, not glued pieces) | Goal ids and saved data stay English |
| Long text | `Hud.DrawColumns`, `Ui.Fit`, `CustomizeMenu.Text` | The help screen's text shrinks (to 70% at most) until all four columns fit: Russian ran off the bottom. One-line labels shrink to fit their box (to 60%): trick list tabs, park editor buttons, the Skater screen's values |
| Fix on the way | `CustomizeMenu.noteRect` | The Clothes tab for a real person was empty in every language: the "This skater wears their own clothes" note took its place from the first row, and there are no rows then |
| Test | `Editor/LocTests.cs` (Flick City → Test Languages, `-executeMethod FlickCity.EditorTools.LocTests.RunBatch`) | Bidi cases; both tables have the same texts, with the same `{0}` placeholders, tags and line breaks; and every text the game shows (read from the scripts' `Loc` calls, the help, the challenges, the trick list, the goals, and the data tables by reflection) is in both |

### Verification that was done

- Compiles with no errors (Roslyn, then Unity's own build).
- The APK: `Builds/Skate v0.18.apk`, 59.8 MB, 15.9 minutes, exit 0. `aapt2 dump badging`: `com.misha.flickcity`
  0.18 / 18; `unzip -t` clean. `Skate v0.17.apk` is untouched.
- `LocTests` in batch mode: all pass (13 Bidi cases; 746 Russian and 728 Hebrew entries; 682 texts found, all in both).
- A temporary Windows build with a screenshot harness (deleted afterwards), 1560×720, in all three languages:
  - Seen: the start screen, the menu, Settings (with the LANGUAGE row), maps, spots, challenges, goals, a spot's
    goals, the trick list's tabs, the help, riding and a bail, the Skater screen's three tabs, the park editor and its
    catalogue, a game of S.K.A.T.E. against Tal, score attack with two players, the phone's pads, and the board and
    tilt help. No `[Loc] missing` lines and no errors in the players' logs.
  - Right in Hebrew: lines read right to left with English trick names and numbers inside them in the right order
    (`8,000`, `1 / 150`, `2:00`, "Player 1: 0"); the park editor's "‹ TURN" / "TURN ›" point the same way as in English.
  - Found and fixed: the Russian help ran off the bottom; Russian trick list tabs, Skater values and park editor
    buttons were cut off; the Clothes tab was empty for a real person (every language); the Hebrew help's columns
    read left to right (now PHONE is on the right); the final period of "משחק S.K.A.T.E." landed on the far left
    (the Hebrew text has none now). The last two were shot again after the fix.

### Not verified yet

- **A phone.** The menus use Unity's built-in font; on Windows the Hebrew and Cyrillic letters came from the system's
  fallback fonts. Android should do the same, but it hasn't been seen. If Hebrew shows as boxes, the fix is a font
  asset with Hebrew in it.
- The translations haven't been read by a native speaker. Hebrew skate slang varies (קרש, גריינד, פליפ, אף / זנב for
  nose / tail); it's worth a look by the user.
- Starting in the phone's language (`Application.systemLanguage`) on a phone set to Hebrew or Russian.

## After 0.17: the playtest checklist and Show FPS (2026-12-06)

For the first phone session. Still version 0.17: `Builds/Skate v0.17.apk` was **rebuilt with it on 2026-12-06**
(59.7 MB, 5.6 minutes), over the 18 November build of the same name.

| What | Where | How |
|---|---|---|
| Playtest checklist | `PLAYTEST.md` | Every "Not verified yet" item from 0.6 to 0.17 as tick boxes in play order, the 15-minute must-checks first, blanks for FPS figures, "already known" items not to report |
| Show FPS | `Game/FrameRate.cs`, `Hud.Update` / `DrawCorner`, `ParkEditor.OnGUI`, `GameMenu` (Settings) | Settings → **SHOW FPS** (PlayerPrefs `fps`, off by default). `FrameRate.Tick()` (from `Hud.Update`, once a frame by `Time.frameCount`) counts `unscaledDeltaTime`, so it keeps counting while paused; every 0.5 s it makes the text "58 FPS · WORST 41" (the average, and the slowest frame as a rate), so drawing allocates nothing. Drawn under the speed (`y + 1.65u`, ending above the spot banner at `2.25u`) and under the park editor's piece count. White ≥ 50, gold ≥ 30, red below. 60 is the cap (`Application.targetFrameRate`) |
| Settings in one column | `GameMenu.Columns` | Settings now has 10 rows with tilt steering; it's kept to one column like the main menu (it would have switched to two at more than 9) |

### Verification that was done

- Unity batch mode couldn't start: **"No valid Unity Editor license found"** (exit 198; the Hub's sign-in had
  lapsed). Instead all 40 scripts in `Assets/Game/Scripts` were compiled with the editor's own Roslyn
  (`Editor/Data/DotNetSdkRoslyn/csc.dll` run by `Editor/Data/NetCoreRuntime/dotnet.exe`) against netstandard 2.1,
  `Managed/UnityEngine/UnityEngine*.dll` and the package assemblies in `Library/ScriptAssemblies`, with
  `ENABLE_INPUT_SYSTEM` defined: no errors.
- After the user signed in to Unity Hub, the APK build ran: no compile errors or warnings from our scripts,
  `[Flick City] APK built`, exit 0. `aapt2 dump badging`: `com.misha.flickcity` 0.17 / 17; `unzip -t` clean;
  "SHOW FPS" is in the IL2CPP `global-metadata.dat`. The build made `FrameRate.cs.meta`.
- If batch mode stops with "No valid Unity Editor license found" (exit 198), the Hub is signed out: the user signs
  in to Unity Hub, then build again.

### Not verified yet

- Not seen on screen (IMGUI) or on a phone. The checklist's section 1 asks to check the line and the one-column
  Settings page.

### Backed up to GitHub

The user published the repo from GitHub Desktop as the private `mish907/ItsSkate` (remote `origin`). `main`
(`c28dff5`) and `realism-update` (`49e3743`) were both on it, checked with `git ls-remote origin`; signed out, the
page is a 404, so it's private. Push from the command line with `git push` (Git Credential Manager has the sign-in).
`SkateControllers.png` (a fan-made guide to EA's *skate.* controls) stays untracked and off GitHub: the README says
nothing from EA's games is in the repo.

## Version 0.17: the park editor

APK `Builds/Skate v0.17.apk` (59.7 MB, built 2026-11-18, rebuilt 2026-12-06 with Show FPS), commit `9acd540`. The user first asked to turn ReSkate
(github.com/Dingo-Shenanigans/ReSkate) into an APK, then to take its "logic, graphics, tricks and input" into this
game. Neither was possible or done: ReSkate is a GPL-3.0 Windows mod loader for EA's PC *skate.*. Its "skater",
"physics" and "trick" files are memory addresses and byte patterns into EA's `Skate.exe`. The game's logic and art are
EA's and aren't in the repo. **Nothing from it is in Flick City.** Of the features ReSkate adds that could be written
fresh here, the user picked its idea of a park editor, and this is our own version of it.

| What | Where | How |
|---|---|---|
| Pieces | `World/ParkKit.cs` (`PieceKind`, `ParkKit.Catalogue`, `ParkKit.Build`, `ParkPiece`) | 16 kinds, built from `Shapes` and the `CityBuilder` helpers (`Ledge`, `Bench`, `FlatRail`, `Handrail`, `Stairs`) at real sizes, base at y = 0, ramps rising toward local +Z. Quarter pipe and wedge meshes are cached per size (re-made if `UnloadUnusedAssets` took them). Copings, ledges, the funbox and manual pad edges and both stair sets' rail / hubba have `GrindRail`s. **Saved parks store the enum's numbers, so new kinds go on the end.** `ParkPiece` keeps its grind lines' ends in its own space and `SyncRails()` puts them back after it moves (`GrindRail` stores world points) |
| Editor | `Game/ParkEditor.cs` | Menu → **PARK EDITOR** (the main menu is now always one column, `GameMenu.Columns`). `Game.OpenParkEditor` stops a challenge, hides the HUD (`MenuVisible`), sets `SkateCamera.editing` (it stops moving the camera; `PostFX` drops the fisheye) and pauses (`timeScale` 0). The editor orbits a cursor on the ground: pitch from the zoom (30° close to 68° far, plus a right-drag tilt), 55° FOV. Pointers: a press on a piece picks it and drags it on the plane of its base, through `Place`, which sets y from a ray down that skips the piece (it's put on layer 2, "Ignore Raycast", while it's moved) plus its `Lift`, so pieces sit on curbs, steps or other pieces. A press on the ground pans; a tap there deselects. Two fingers pinch, twist and pan. Buttons are hit-tested on the press (`HitUi`) and own that finger. `PlaceFree`: ADD and COPY try the cursor (or beside the original), then rings round it, until the piece's bounds clear every other piece's |
| Undo and saving | `ParkEditor.PushUndo`, `Serialize`, `Restore`, `Save` | Every change pushes the whole park as JSON (60 deep) and writes PlayerPrefs `park0` / `park1` (one per map); `PlayerPrefs.Save()` on closing. `Restore` rebuilds every piece. `Game` calls `SetMap` at startup and in `LoadMap`. At most 150 pieces |
| Closing | `Game.CloseParkEditor` | **SKATE** respawns the skater at the cursor's ground + 0.08 m facing the view's yaw, then `Resume()` and a "Your park" banner. **MENU** / Esc goes back to the game menu |
| Input | `Input/RawInput.cs`, `Input/SkateControls.cs` | `Key2.Delete` / `Backspace`, `RawInput.Scroll` (notches); `SkateControls` gives the skater an empty frame while the editor is up |
| Tools | `Editor/ParkShots.cs` (Flick City → Render Park Pieces), `Editor/ParkEditorTests.cs` (Flick City → Test Park Editor, `-executeMethod FlickCity.EditorTools.ParkEditorTests.RunBatch`) | ParkShots builds every piece on a floor, checks its grind line count and that the lines lie on it after a move and turn, and renders each. ParkEditorTests enters play mode and works the editor through its private methods (reflection): add, add beside, copy, turn (the grind line turns too), up / down and their limits, undo, delete, solid colliders, live grind lines, saving, SKATE, the other map's own park and coming back to this one, MENU. It saves and restores the prefs it touches. It ignores Unity's own `SUCCEEDED(hr)` asserts on entering play mode in batch mode (they have no script stack) |

### Verification that was done

- Compiles with no errors or warnings.
- `ParkShots`: all 16 pieces built with the right number of grind lines, on the piece after a move and a 30° turn.
  Looked at the renders of the stairs + rail, stairs + hubba, spine, funbox and big quarter. They read right (the
  handrail follows the nosings, the hubba runs flat beside the platform and then down beside the set).
- `ParkEditorTests` in batch play mode: **all checks pass, no errors logged**.
- The APK build: no errors, `Builds/Skate v0.17.apk` 59.7 MB, 8.3 minutes.

### Not verified yet

- **Nothing has been seen or ridden in the game.** IMGUI isn't drawn in batch mode, so the editor's screen
  (buttons, catalogue, cursor, gold frame round the picked piece, hint line) was laid out from the HUD's sizes but not
  looked at. It wasn't tried on a phone at all: the gestures (pinch, twist, a press on a piece starting a drag), button
  sizes under a thumb, frame rate with many pieces.
- Riding the pieces: kicker and quarter launch heights, coping grinds (a `Ledge` grind line along each coping, which
  the skater only locks onto with the stick pushed), the spine's transfer, the stairs' handrail and hubba (each is
  two grind lines meeting at the kink), and wall rides on the wall piece.
- Pieces dropped onto the city's own obstacles: they sit on whatever the ray down from their middle hits, so a big
  piece half on a curb tilts nothing and can float or poke through at the edges.
- The in-game help screen doesn't mention the park editor (only the menu item and the README do).

## Version 0.16: Paris, Rio and Shanghai in World Spots

APK `Builds/Skate v0.16.apk` (56.9 MB, built 2026-11-08), in commit `9acd540` with 0.17. The user asked to copy Skate It's maps, spots and challenges into the game. That was declined (they're EA's level
design and writing); instead, at the user's choice, World Spots got spots in three real cities Skate It also went to,
built the way the other World Spots were: from memory of how the real places are laid out, not measured, nothing
taken from the IPA.

| What | Where | Notes |
|---|---|---|
| A wider map | `WorldSpots.Build` | 6 × 4 blocks: a new column west (x = -150) and east (x = 150). Walls at x = ±193, ground 390 m wide, the quay and its ledge across the full width. The new spots go **on the end** of the spot list, so saved spot numbers still mean the same spots |
| Street markings for a wider grid | `CityBuilder.RoadMarkings(root, xFrom, xTo)` | The north-south streets run k = xFrom..xTo (Flick City still 0..4, unchanged output; World Spots -1..5). Extra manholes and drains for the new streets |
| Paris | `Republique`, `Trocadero`, `PalaisDeTokyo` | République: the open square, the monument on a base three steps up all round, the water mirror, long low benches, plane trees, the café pavilion. Trocadéro: the raised esplanade (ramp up from the south), gilded statues on plinths, wide steps down to the fountain basin, the two wings. Palais de Tokyo: two terraces with stairs and edge ledges, a hubba beside the top stairs, the basin, colonnades along the wings, a ramp up the west side |
| Rio | `PracaXV`, `PracaMaua`, `Copacabana` | Praça XV: the white palace, the fountain pavilion, a three-stair terrace, benches, palms. Praça Mauá: two reflecting pools with grindable rims, the museum under a roof of white fins, the art museum's wavy canopy. Copacabana: the black and white wave mosaic (one batched mesh of ~860 short pieces), the bike path, the beach wall (grindable, 46 m), sand, kiosks, a lifeguard post |
| Shanghai | `TheBund`, `Lujiazui`, `FarBank` | The Bund: the promenade 2.2 m up with a grindable river wall, two stair sets with handrails, a ramp, the customs house and clock tower. Lujiazui: a ring footbridge 5 m up (`Shapes.RingMesh`, a new curved deck / wall mesh with a mesh collider), glass walls both sides, four stair sets toward the corners, towers. You start up on the ring (there's no way up but the stairs' other end). The far bank across the water: a TV tower of pink balls on a column and legs, and glass towers |
| New surfaces | `Palette` | `ParisStone` (limestone blocks, Bricks106A; buildings in it get the windowed stone style), `MosaicWhite` / `MosaicBlack` (small paving), `Sand`; plain `Bronze`, `KioskGreen`, `BikeRed`, `PearlPink` |
| 17 spot goals | in each spot | Grind a République bench 6 m, kickflip off the monument's steps, manual 8 m; ollie the Trocadéro steps, a 5,000 combo on the esplanade; kickflip the Tokyo stairs, grind the Tokyo hubba; kickflip the Praça XV three, grind a bench 4 m; grind a pool rim 6 m, manual 10 m between the pools; grind the beach wall 8 m, cruise at 22 km/h; ollie the Bund steps, grind the river wall 8 m; ollie a ring stair set, a 4,000 combo on the ring. 57 goals in all |
| Spot list | `GameMenu.RowHeight` | Rows shrink to fit 24 spots in two columns on a short safe area |
| Spot pictures | `Editor/SpotShots.cs` (Flick City → Render World Spots, or `-executeMethod FlickCity.EditorTools.SpotShots.RunBatch`) | Builds World Spots in an empty scene and renders each spot's block from above and the view from its start to PNGs (`FLICK_SHOTS_OUT` folder, `FLICK_SHOTS_ONLY` = words to filter by). The first frame rendered comes out with wrong colours, so it renders one and throws it away |

### Accuracy pass from real-world sources

The user then asked for the maps "as is" from Skate It (again declined: copying or tracing EA's levels, even of real
places, copies their level design) and chose having the real places built as accurately as public sources allow.
Searched (skate media, Wikipedia, architects' project pages), then changed:

| Spot | What the sources say | Change |
|---|---|---|
| Hubba Hideout | Two oversized sets of six stairs, tall concrete ledges (hubbas) on both sides; demolished 2011 | Was one set: now two 4 m wide sets of six (0.17 m rise), four concrete hubbas |
| Wallenberg 4 | Four tiers of pavement and curbing, about 1.34 m high and 5.03 m long (Wikipedia; other sources say 6 ft / 22 ft 6 in), beside a stairway and a parking area | Was 2 m over 4 m: now 1.34 m over 5.03 m, a stairway with a handrail beside it, a parking lot below. Goal's drop 1 m |
| MACBA | A long granite ledge, a five stair, "the big 3" (once "the big 4"), slanted surfaces, flat ground | Ledges in granite; the terrace now has a five stair (east) and the big three (south); two granite banks. Goals "Kickflip the MACBA 5", "Ollie the big three" (the old "three" goal is gone) |
| Southbank | Under the Queen Elizabeth Hall; mushroom-shaped concrete columns; the Little Banks, the wooden ledge, large flat ground | Columns get flared heads; a row of four little banks replaces the ridge; the ledge is wood; one of the three big back-wall banks removed for flat |
| République | About 280 × 120 m, plane trees, 24 wooden benches, 19 candelabra lamps, a 162 m² café pavilion, water features | Benches wood, four lamps, a bigger café (still squeezed onto a block) |
| Palais de Tokyo ("Le Dôme") | The esplanade between the Palais de Tokyo and the Musée d'Art Moderne: a sixteen stair with hubbas, a double set of three (three, flat, three), ledges, manual pads, a big flat area, Bourdelle's statue | Rebuilt: upper esplanade 2.6 m up, the sixteen (0.1625 m rise) with a hubba each side, a side terrace with the double set of three, two manual pads, the statue on a plinth. Goals "Ollie the Dôme sixteen", "Grind a Dôme hubba", "Kickflip the double set". With MACBA's extra goal, 59 goals in all |
| Lujiazui ring | About 5.5 m above the road; wide enough for about fifteen people abreast; diameter not found | 5.5 m up, deck 5.5 m wide, 20-riser stairs |
| The Bund | Promenade about 3 m above street level on the flood embankment | 3 m up, stairs 15 risers |
| Praça Mauá | 25,000 m²; the museum surrounded by reflecting pools and gardens; a bike path | Pools along the museum's front and both ends, a bike path |

EMB, Pier 7, Trocadéro, Praça XV and Copacabana were left as they were: the sources found added nothing that
changes them (EMB's stairs and the "Gonz gap" weren't described anywhere found; Trocadéro and the others matched).
Nothing was measured on site: where sources disagree, the Wikipedia figure was used.

### Verification that was done

- The accuracy pass compiles, and the nine changed spots were rendered and looked at (Hubba's two sets and four
  hubbas, Wallenberg's tiers and stairway, MACBA's five and big three, Southbank's mushroom columns and wooden ledge,
  the Dôme's sixteen and double set, the wider ring).
- Compiles. All eight new spots were rendered with `SpotShots` and looked at: overviews and start views. Two fixes came
  from that: the Palais de Tokyo terraces were in the building stone (they read as one rough block; now marble and pale
  granite with darker stairs), and Praça XV's low terrace didn't show against the same-colour paving (now darker).

### Not verified yet

- Not skated: whether each goal's boxes catch the trick (they were placed from the layout, the way the others were),
  the ring's ride (a 13 m radius with glass walls both sides), and the beach wall and river wall grinds.
- The far bank's TV tower can be seen from the Rio spots too (the map mixes cities, as before).

## Version 0.15: Skate It's whole trick list

APK `Builds/Skate v0.15.apk` (56.9 MB, built 2026-11-08), commit `43235c3`. The user asked for "all the tricks and style from the Skate
It game, how to do all tricks and everything", with the same IPA as 0.14. Its text database (`Data\Text\Sourcedata\LANGDB.TXT` inside `SDATA.PKR`, a `PKR2` archive: a
16-byte header, 136-byte folder records, 144-byte file records of name + type + offset + size + packed size, type 2 =
zlib) lists every trick it has and its tutorials say how its controls work. **Nothing from it is in the game**: only
the trick names (ordinary skateboarding words) and how its moves are done were read; the moves were mapped onto our
own stick / board grammar and all the text is our own. No art, sound, animation or code from it. What it had that we
didn't, and what was added:

| What | Where | How it's done |
|---|---|---|
| Quad kickflip / heelflip | `TrickBook` (`TrickId.QuadKickflip`...), `FlickStick.MatchShape` | Kickflip, keep sweeping round to straight back (`Follow >= 3`) |
| Late backfoot kickflip / heelflip | `TrickId.BackfootKickflip/Heelflip`, `FlickStick.LateFlick` | In the air, a quick flick to the tail's corners (SE / SW). **Changed:** those used to be late shove-its; late shove-its are now the shove-it's swing round the tail, read as a whole move (that always worked) |
| Half-Cab, Cab, Half-Cab Flip / Heelflip | `TrickBook.CabName`, `Skater.AddSpin` | Rolling fakie, a natural-foot ollie (kickflip, heelflip) with a 180 (360): merged into one name like the BS Flip |
| 21 advanced grabs (29 in all) | `GrabBook` (ints 9–29, `Tweak`, `Home`, `Plain`), `Skater.UpdateHolds` | Hold a plain grab, then slide: toward the nose (bones / BS tweak / christ air), toward the tail (tailbones / stiffy / coffin), across (tuck knees / double grab / cross bone). From the nose grab: down = rocket air, sideways = FS (right) / BS (left) shifty; from the tail grab: up = no-foot air, sideways = shifties. Back to where it started = the plain grab. Keys: E/Q/Shift/F + arrows; controller: trigger + right stick. While grabbing, the stick doesn't fire late flips |
| Salad grind, overwilly (and suski, which nothing picked before) | `GrindId.Salad/Overwilly`, `GrindBook.Variant`, `Skater` (`grindZone`, `grindRearmed`) | Mid-grind, push the **same way again** after letting the stick come back: smith ↔ salad, willy ↔ overwilly, feeble ↔ suski |
| Backflip / frontflip (double, triple) | `Skater.UpdateBodyFlip`, `FlipInput`, `BodyFlipLanded`; `RigState.BodyFlip`, rig roll in `SkaterRig.Animate` | In the air: forward / back on the left thumb, W / S, the left stick, or tipping the phone, pressed **fresh** in the air (held from take-off doesn't count) and only with `bodyFlipLead` (0.6 s) or more before landing, so a flat ollie can't do one. 540°/s; still held as it comes round = another turn. Land within 50° of right way up or slam ("Under-rotated the backflip"); no grinds or wall rides mid-flip. The rig turns the whole rider round the board's long axis about 0.75 m up, holding an indy. 1500 / 3500 / 6000 points |
| Tilt forward / back | `SkateControls.ReadTilt` (`tiltPitch`, `PitchOf`, `LevelPitch`), `ControlFrame.Pitch/Crouch` | Tilt + board only, Settings → Tilt fwd / back (on by default). Pitch = atan2(-g.z, -g.y) from screen-space gravity; level is taken every time you start skating (`Game.Resume`) and with Center tilt. 12° dead zone, full at 30°. Forward > half = crouch (pumps ramps, like holding push), back > half = brake (a powerslide when fast) |
| Trick Mode | `Skater.TrickModeWanted`, `Game.Update`, `SkateControls.TrickMode` | Settings → Trick mode off / low (0.7×) / high (0.45×), default low, board schemes only. Time eases down while a finger is on the board in the air, or moving through a move on the ground (not resting on the tail, not in a manual) |
| Session markers | `Game.SetMarker/GoToMarker`, `Hud.Button.MarkSet/MarkGo`, keys 1 / 2 | **MARK** (top row) drops one where you're rolling (on the ground, not in a challenge); **BACK** shows once there is one and respawns you there. Cleared when the map changes |
| Trick list | `TrickList.Build` | New tabs **TWEAKED GRABS**, **BIG GRABS**, **SPINS & FLIPS**; new cards for quad flips, backfoot late flips, salad / overwilly / suski; the late shove-it card is now the swing |
| Help | `Hud.DrawHelp`, `DrawBoardHelp` | Tweaks, backfoot flips, body flips, Trick Mode, markers, tilt forward / back, the new keys |

Skipped: Skate It's "jerk the phone sideways to switch stance" (needs a raw accelerometer high-pass that would fight
tilt steering; the Switch button does it), and its separate FS / BS Grab names (they're our indy and melon).

### Verification that was done

- Compiles (Unity batch mode, no errors or warnings from our scripts). `FlickStickTests` (Flick City → Test Trick
  Stick, or `-executeMethod FlickCity.EditorTools.FlickStickTests.RunBatch`): **99/99** paths pass, including the new
  late backfoot kickflip / heelflip (stick and a tap on the board's tail corner), a late BS shove-it swing, triple and
  quad kickflips and a quad heelflip. A new table checks `GrabBook.Tweak` (**24/24**) and that every advanced grab can be
  reached from its plain grab.
- The work was interrupted by a PC crash part way through; the two files edited before it (`TrickBook.cs`,
  `FlickStick.cs`) were intact, and a leftover `FlickStick.cs.tmp.*` (identical but for one duplicated comment line)
  was removed.

### Not verified yet

- **Nothing has run on a phone** (as before). Above all: the pitch sign (tip the top edge away from you = forward =
  crouch / frontflip; if it's backwards, swap the sign in `PitchOf`), whether 12° / 30° suit, Trick Mode's feel, and
  that MARK / BACK on the top row don't crowd the other buttons.
- The new grab poses and the body flip were not seen (IMGUI and the rig aren't drawn in batch mode). They're built
  from board tweaks, hand points, a tucked or dangling foot and, for the coffin, the rider laid back 70° round the
  board: expect some to need tuning by eye (`SkaterRig.GrabPoseOf`).
- Trick Mode and challenges: slow motion also stretches a challenge's real time (the timers run on game time).

## Version 0.14: the trick board and tilt steering

APK `Builds/Skate v0.14.apk` (59.6 MB, built 2026-11-05), commit `1bfb5b0`. The user said the controls weren't right and asked for "the controller logic from
Skate It" (EA, iPhone 2010), giving the IPA (`C:\Users\Misha\Downloads\Skate_It_1.1.73_ios_3.0.ipa`). Nothing was
copied from it: the game logic there is compiled ARM code and EA's, and the useful part was only *how* it plays,
read from the app's file and symbol names (accelerometer steering with calibration and a sensitivity setting; tricks
drawn as gestures on an on-screen board with tail / middle / nose touch zones; tap-and-hold; a push side). The scheme
was written fresh on top of our own trick reader:

| What | Where | How |
|---|---|---|
| Control schemes | `Input/SkateControls.cs` (`ControlScheme`, `Scheme`, PlayerPrefs `controls`) | **Tilt + board** (default), **Thumb + board**, **Trick stick** (the old way). Settings → Controls. The board only shows on a touch screen (`BoardMode`); PC and controllers are unchanged |
| The trick board | `Input/BoardPad.cs` | A board drawn bottom right, nose up (`Place`: 1.75 in long, 42–62 % of the screen height, width 0.34 of that). Where the finger lands picks the start zone (`ZoneAt`: the outer 32 % at each end is tail / nose, the outer half of each side an edge, the outer 20 % of an end its corner, else the middle) and snaps the stick there at `StartMag` 0.66 (the middle: near 0). After that it's relative: `Scale` = 0.24 × length px per stick unit up the board, `Sideways` 1.3 × that across. The stick values go to `FlickStick` as before, so every move is the stick's move drawn from the tail / nose / edges |
| Why those numbers | `BoardPad` comments, `FlickStickTests` board cases | A move starts on the rim, so sideways drift is magnified ~2.6× as an angle by the time a swipe up the board reaches the nose's side: with sideways *boosted* (0.6) an 8° wobble was a kickflip (test run 1). 1.3 keeps a ≤ ~13° wobble an ollie. `StartMag` 0.82 made a slide along the tail need ~90 px before it counted as a shove-it part; 0.66 needs ~65 |
| No let-go ollie on the board | `FlickStick.ReleaseOllie` (false when `ControlFrame.Board`) | A thumb resting on the tail crouches ready (the windup) but lifting it off isn't a trick |
| Manuals | `SkateControls` (`tapHold`, `EndBoard`), `Skater.UpdateHolds` (`halfway` off on the board) | Tap the tail (nose) then touch and hold it within 0.4 s: `ManualKey` 1 (2) after 0.08 s, until the finger moves 0.35 × Scale. Landing with the thumb on the tail / nose still goes into one |
| Grinds | `ControlFrame.BoardPress`, `Skater.UpdateRideIntent`, `PickGrind` (zero dir) | A finger held on the board's middle in the air is grind intent with no direction: 50-50 (boardslide sideways). Edges and corners work like the stick's directions |
| Tilt steering | `RawInput.Tilt` (gravity sensor, else accelerometer, screen-compensated), `SkateControls.ReadTilt` | Steer = sideways share of gravity minus `TiltZero`, as an angle, 2.5° dead zone, full at 32 / 24 / 16° (Settings → Tilt steering low / medium / high), smoothed 0.06 s. Settings → Center tilt stores the current tilt as straight. Keys / controller override it. Android sensor values are converted to g and gravity-down by the Input System (checked in its `AndroidSensors.cs`), and orientation-compensated by default, so +x = the screen's right side lowered = steer right |
| HUD | `Hud.Layout` (Switch beside the board's nose), `Hud.DrawBoardHelp`, `SkateControls.DrawBoard` / `BoardTexture` | The board drawn with see-through grip, kick lines, bolts and a nose chevron; gold dots where the move started and under the finger; "Tilt to steer / tap, up = push" on the left |
| Trick list | `Game/TrickList.cs` (`OnBoard`, `Say`, `Rebuild`, `Gesture.TapAt` / `TapThenHold`) | On a phone with a board scheme the pictures are the board from above (the stick's x squeezed ×0.6), holds a dot on the part to press, taps a ring; the words say tail / nose / edges. Rebuilt when Controls changes |

### Verification that was done

- Compiles (Unity batch mode). `FlickStickTests` now plays finger paths in pixels through a 600 × 204 px `BoardPad`
  into `FlickStick` as well as the old stick paths (see the board cases: ollies with drift, short swipes, flips,
  shove-its, a varial, a hardflip, a 360 flip, a nollie, late flips, and taps / holds that must not fire).
- The board texture and the board-style trick list pictures were rendered to PNG in batch mode and looked at.

### Not verified yet

- **Nothing has run on a phone.** Above all: the tilt direction and feel (if it steers backwards, the sign in
  `ReadTilt` is the place), the board's size and position for a thumb, whether 0.66 / 1.3 / 0.24 feel right, the
  tap-then-hold manual timing, and that the Switch button beside the board doesn't get hit by 360-flip starts.
- The HUD with the board was not seen on screen (IMGUI isn't drawn in batch mode), only the textures.

## Version 0.13: wall rides, grinds you mean, manuals

APK `Builds/Skate v0.13.apk` (built 2026-11-05, 12.6 minutes: the first Android build after the Windows harness
builds re-imports for the platform switch). The user asked for: **wall rides** ("near walls, in the air, push the right controller to the wall side ... real
physics and gravity"); **tail and nose grinds** (three drawings: down then left = BS tail grind, down then right = FS,
up then right = nose grind) with grinds only when the stick is moved in the air, and leaving the grind when you jump
off without moving it; **manuals** ("almost impossible to jump to tricks from manuals, or land to manual", "the nose
manual shows like a regular manual"); and the **switch button** nearer the trick stick. The drawings were read as
"push toward the rail's side": for this regular rider a rail on the left is backside, on the right frontside.

| Area | Files | Summary |
|---|---|---|
| Ride intent | `Skater/Skater.cs` (`UpdateRideIntent`, `Disarm`, `RideIntent`, `rideNear`) | The trick stick pushed out (≥ 0.5) counts as meaning to grind or wall ride, for 0.2 s after too (`rideDir` keeps the direction). After any pop (`PopFromGround/Grind/Wall`) it's disarmed until the stick is let go or back under 0.3, so the pop's own flick never counts. In the air near a rail (`RailNear`: within 0.8 m sideways, −0.6..1.2 m up, running the way you go) or near a wall the stick points at (`WallNear`, 1.2 m), the stick's flicks don't fire late tricks and holds don't grab |
| Grinds | `Skater/Skater.cs` (`TryStartGrind`, `StartGrind`, `PickGrind`, `UpdateHolds`), `Skater/TrickBook.cs` (`GrindBook.Pick(sideways, stick, railSide)`) | `TryStartGrind` locks on only with `RideIntent`. Without it a ledge or curb is just landed on; a **Rail** the board comes down onto (≤ 0.22 m sideways, at its top, falling) is a bail, "Hung up on the rail" (also when the body capsule lands on a thin bar, `HandleContact`). `railSide` (+1 right, −1 left of the way you go) comes from `cameFrom`; the pick reads the stick against it in eighths: toward 50-50, down+toward **5-0** (the trick list calls it "5-0 (Tail Grind)"), up+toward Nosegrind, down Feeble, up Crooked, down+away Smith (the School goal still works), up+away Overcrook, away Willy. **Suski has no direction now.** Slides: toward Boardslide/Lipslide, down+toward Tailslide, up+toward Noseslide, down / down+away Bluntslide, up / up+away Nosebluntslide. While grinding, a held zone (0.15 s) changes it; letting go keeps it. **Popping off** a grind adds 1.3 m/s toward the side you came from, so you come down beside it, not back on it. Ground rays skip thin bars (`GroundRay`, `IsBar`: capsule radius < 8 cm), so you can't roll along a rail top |
| Wall rides | `Skater/Skater.cs` (`SkaterState.WallRide`, `TryStartWallRide`, `StartWallRide`, `WallRideStep`, `LeaveWall`, `PopFromWall`), `Skater/SkaterRig.cs` (`RigState.WallRide`, `wallBend`) | In the air at ≥ `wallMinSpeed` 2.5 m/s with the stick toward a wall face (`FindWall`: |normal.y| < 0.3, not a bar) within `wallReach` 0.75 m, and wall above it too. The part of the speed into the wall is lost; the rider turns the board `wallKick` 22° up the wall (speed kept). On it: real gravity in the wall's plane, rolling resistance and drag, the board pointing where it rolls, tilted `wallTilt` 70° onto the wall, only the into/out-of-wall distance corrected (an earlier version pulled up toward the ray's hit point and held the rider up). Off when slower than `wallOffSpeed` 1.6, pointing more than ~53° down, 0.3 m above the ground, the wall ends, or after 3 s: a 0.6 m/s push off, the board 70 % levelled. A flick pops off (`PopFromWall`: 0.45 × pop away, 0.7 × up, with the trick). Named "FS/BS Wallride" (facing the wall = FS), "Switch"/"Fakie" before it; 150 points + 260/s. The rig bends the body back upright (0.85 of the tilt, over hips, spine and chest) so the legs push out against the wall and the upper body stays up |
| Manuals | `Skater/FlickStick.cs` (`HeldPull`, `restPull`, `startedInAir`), `Skater/Skater.cs` (`landedHolding`, `StickZone`, air grabs), `Skater/SkaterRig.cs` (`manualW`) | In a manual the thumb resting on the tail (or nose) at 0.3–0.5, short of the rim, starts the gesture as the pull-back (`HeldPull`, set from `manual`), so a flick from there pops a trick (the snap counted from when it leaves the tail). **Landing with the stick held back (up)** at any amount goes straight into a manual (nose manual), and once in one any amount keeps it. A pull-back held from the air into the landing never becomes a let-go ollie (`startedInAir`). In the air, back/up holds don't grab within 0.35 s of landing. **Nose manual pose**: the board was already nose-down, but the body was the same as a manual, so from behind they looked alike; now the hips go 8 cm over the down truck and the spine/chest tip 9°/7° toward it, and the nose manual tilts 16° (manual 14°) |
| Switch button | `Game/Hud.cs` (`Layout`) | On the right edge just above the trick stick's resting ring (`StickRadius` × 2.45 up from the bottom), 3.1 × 1.45 units |
| Docs in game | `Game/TrickList.cs`, `Game/Hud.cs` (help) | Tab "GRINDS & WALLS": the grinds drawn like the user's drawings (center, down, then toward the rail, the rail on your right) plus Wallride; slides likewise; manuals' note. Help screen: grinds, wall rides, manuals, where the switch button is |
| Tests | `Editor/FlickStickTests.cs` | 67/67: seven new for manuals (`manual:` → `HeldPull`, `Landed()` frames switch to the ground): kickflip, ollie, nollie and BS shove-it out of a manual, held back from the air then flick, and two that must not fire |

### Verification that was done

- Compiles; stick tests 67/67.
- The screenshot harness (`ride` and `wall` scripts; Windows build; test walls, a ledge and a rail made by the
  script beside Main Street's flatground, the goofy real person), with the log of state, height and combo:
  - Wall ride on a wall to the right (BS for this goofy rider) and to the left (FS): on at 0.40 m and 5.5 m/s, up
    to 1.01 m, back down, off at about 0.3 m and landed clean about 0.75 s later; a kickflip popped off it landed;
    an ollie past the wall without the stick stayed an ollie. The first run found the wall ride ending on its first
    step (the ray that keeps it on the wall was too short to reach it from 0.6 m) and launching the rider up.
  - The body on the wall: at first it stuck straight out like a flag. With the bend back up (0.85 of the tilt) the
    head sits about 0.55 m above the hips on the wall; a run with the bend flipped (a temporary switch, removed) put
    the head level with or below the hips, a dive, which confirmed the direction. Side on it reads as a wall ride;
    from the low camera straight behind, the rider leans out from the wall.
  - Ledge: no stick, landed on top; down+toward "BS 5-0 Grind"; up+toward "BS Nosegrind"; popped off mid-ledge
    with no stick, came down beside it ("Ollie + BS 5-0 Grind + Ollie").
  - Rail: no stick "Hung up on the rail"; stick down "BS Feeble Grind".
  - Manuals: held back from the air into "Ollie + Manual", then an ollie flicked out; half back "Manual", then a
    kickflip out; half up "Nose Manual", then back to "Manual". Side on and from behind the two now differ (weight
    and tilt).
  - The switch pill on the right edge above the trick stick, in touch layout.
- The APK build (`Version` "0.13" / `VersionCode` 13): no compile or shader errors. (Its log has Unity failing
  to read the PC's model and BIOS serial through WMI, "Invalid class": the PC's WMI, not the game.)

### Not verified yet

- **On the phone**: whether pushing the stick in the air for grinds feels natural; the 0.2 s grace; whether
  `rideNear` (no late tricks and grabs by rails and walls) gets in the way; the switch button's place under a thumb.
- Wall rides on the city's own walls (buildings, cars, the skatepark) and on curved or short walls; switch and
  fakie wall rides; spins into them.
- Slides with the new picks, lipslides, grinds on handrails down stairs.

## Version 0.12: a real-looking city, challenges and spot goals

APK `Builds/Skate v0.12.apk` (built 2026-11-05). The user asked: "make the world look like real world" and
"add challenges against other player like S.K.A.T.E game etc". Asked to choose, they took: a **computer rival
and pass-the-phone 2 players** (online play was offered as a much bigger job, not chosen); **downloading CC0
photo textures** from ambientCG (approved); and **1-Up, Score attack and Spot goals** besides S.K.A.T.E.

| Area | Files | Summary |
|---|---|---|
| Photo surfaces | `Resources/Surfaces/*` (42 PNGs + `AMBIENTCG.txt`), `Editor/SurfaceImport.cs` | 20 ambientCG CC0 sets at 1K (see `AMBIENTCG.txt` for which is which). Packed with Python/PIL: `<id>_c` = sRGB albedo + smoothness (1 − roughness) in A; `<id>_n` = linear OpenGL normal xy, AO in B, height in A. 2:1 sets (Concrete034, PavingStones122, CorrugatedSteel009) were tiled to squares; the corrugated steel turned 90° (normal xy swizzled) so its ribs run up the wall. `SurfaceImport` (AssetPostprocessor, `GetVersion` 1): default texture type, sRGB off for `_n`, mipmaps (Kaiser), repeat, trilinear, aniso 4, max 1024, Android override ASTC 6×6. The packing script isn't in the repo; to add a set, pack it the same way and add its mean linear colour to `Palette.Means` |
| World shader | `Shaders/FlickWorld.shader` | Rewritten round the photos: triplanar `_MainTex`/`_NormTex` at `_Scale` tiles per metre, each plane sampled with explicit gradients inside a `[branch]` (axis-aligned faces read one plane). The ground plane (`_AntiTile`) blends in a second copy turned 37° and scaled 0.61, where the global `_FlickMacro` noise (G, every ~9 m) says, to hide repeats. `_Tint` (linear) multiplies the photo; `_Photo` 0 draws a plain `_Color` (paint, glass, cars, skater parts). `_Facade` 1 uses the mesh's UVs and tangents instead (building facades). Normals: the photo's xy added to the face normal per plane (as before, UDN-style). Smoothness capped at 0.9. The old procedural detail textures are gone |
| Palette | `World/Palette.cs` | Each world colour `Define`s a photo, its real tile size in metres, how far it's tinted toward the palette colour (`Tint`, from the photo's measured mean), smoothness and normal scale, AO, blotches, anti-tiling, wall grime, metallic. Facade materials (`Palette.Facade(kind, tint)`, `FacadeLayout`: floors and window columns per tile, the U/V offsets where a pier and a floor line start, measured from the photos by folding their brightness by the window period). The macro noise texture (128², R blotches, G anti-tile mix) is made at startup and set global. New plain colours for street details (glass, frames, rubber, chrome, lights, hydrant red, sign green ...), `RoofEdge`, more car colours, `ShopColours` |
| Buildings | `World/Buildings.cs`, `World/Shapes.cs` (`MeshBatch`, `FacadeMesh`), `World/CityBuilder.cs` | `CityBuilder.Building` now calls `Buildings.Building`: a solid core box, a low granite plinth, a ground floor of **shopfronts** on walls facing away from the block's middle (shop window with mullions and a sill panel, a glass door with a handle, a sign with a pale lettering strip, an awning on some, a door light), service doors and vents on the inner walls, a **glass lobby** for towers, a stone band over the ground floor, then either a **photo facade** (brick grid, brick piers, concrete grid, glass curtain wall; `FacadeMesh` gives each wall whole window columns and starts at a floor line) or **framed windows** (plaster and Jerusalem stone: frame, glass, mullion, sill, lintel, some blinds), a cornice and parapet, rooftop units, a stair bulkhead and on some an old **wooden water tank on legs**. Warehouses: corrugated steel, high strip windows, roller doors. Houses get windows with sills, some shutters, a front door with a step and a light, and a chimney (`HouseDetails`). All the small parts go into a per-block `Shapes.MeshBatch` (`CityBuilder.Detail`, flushed per block by `FlushDetail`): one mesh per material per block, no colliders |
| Trees | `World/Trees.cs`, `Shaders/FlickFoliage.shader`, `Resources/FlickCity_Foliage.mat` (made by `ProjectSetup`) | Trees: a tapered bark trunk (Bark014 photo, capsule collider) and 4–5 branches, and a crown of 16–21 clumps of three crossed leaf cards with normals bent out from the crown's middle (it shades as a round mass). Palms: a curved six-segment trunk and 10–13 drooping fronds. The leaf atlas (512×256: a leaf clump, a palm frond) is drawn in code; its mipmaps get their alpha boosted so far trees don't thin out, and the see-through background is leaf green so edges don't darken. `FlickCity/Foliage`: alpha-tested, two-sided, light through the leaves when looking toward the sun, wind sway by vertex colour alpha (also in the shadow and depth passes) |
| Street props | `World/Props.cs`, `World/CityBuilder.cs` (`StreetFurniture`, `RoadMarkings`, `LightPole`, `Car`) | Street lamps with an arm over the road (toward the nearest block edge), a traffic signal on every corner of ordinary blocks (mast arm, heads facing the traffic coming in, a pedestrian button, green street-name signs), hydrants, bins beside benches, parking meters, newspaper boxes, bus shelters (glass, invisible box colliders), manhole covers in the lanes, drains in the gutters, stop lines before the crossings. **Cars**: sedan, hatchback, SUV, van, lofted from side-profile stations into a smooth body with glass where the cabin is (sides and the sloping windscreen/rear window), tyres, chrome rims, dark wheel arches, lights, grille, plates, mirrors; one box collider. Cars are parked along the curbs of office and house blocks (40 % of the slots, nose the way traffic goes, keeping right) |
| Spot goals | `World/Goals.cs`, `Game/GoalTracker.cs`, both map builders | 40 goals, made next to the spots they belong to with boxes in block space: Trick (took off in A, landed in B, at least a drop, a given trick or any), Gap (A to B either way), Grind (on a rail in A, metres, name contains), Manual (start and end in A, metres), Air (peak above the take-off), Combo (banked in A), Speed (m/s in A). `GoalTracker` listens to the player's skater (`AirLanded`, `GrindEnded`, `ManualEnded`, `score.Banked`, speed each frame), flashes "Goal! … n / 40" and saves done goals in PlayerPrefs (`goals0`, `goals1`). The spot banner says how many are done there |
| Challenges | `Game/Challenges.cs`, `Game/RivalBrain.cs`, `Skater/Skater.cs`, `Skater/ScoreKeeper.cs`, `Input/SkateControls.cs`, `Skater/SkateAudio.cs` | **S.K.A.T.E.** (flatground: a grind, a drop of more than 0.35 m, a powerslide or a repeat doesn't count as a set; 20 s a go; two tries on the last letter), **1-Up** (beat the last combo or take a letter, O.U.T.; 30 s a go; a letter resets the bar), **Score attack** (2 minutes at the current spot; vs the computer a target of about 12k / 30k / 60k by level, or player 2's run). Played on `City.Battle` (Main Street, x = −1.5, heading north from z = −104, both maps), the waiting skater 3 m to the side. A second `Skater` (`Npc = true`: its bails don't flash or respawn the game) with its own `ScoreKeeper` and an `External` `SkateControls`; `Challenges` (execution order −45, after input, before the skaters) gives the frame to whoever's go it is: the player's own (`SkateLocked` keeps the menu, camera, help and reset), player 2 (`SkatingOnly(main.Raw)`), or `RivalBrain.Tick()`. The camera and the HUD's trick line follow the one skating (`Hud.Watch`). Pass the phone: a "Player 2's go · tap to start" screen when the human changes. Matching is by the banked combo's full text (`ScoreKeeper.LastFullText`), so stance prefixes, spin names, grabs and manuals must all match. **The rival** (`RivalBrain`): a `Recipe` of `Move`s (pops with trick/nollie/spin/grab/late trick, manuals), skated frame by frame with the real controls (push to speed, `DirectTrick` + `NollieKey`, steer through the spin until `AirSpin` is within 25° of it, hold the grab, flick the late trick, hold `ManualKey` into the landing for manual chains, roll away), or `Launch`ed in fakie. When copying, it skates the recipe recorded from your go (`AirRecord`s and manuals). It lands with chance `base − difficulty × penalty` (Easy 0.82/0.55, Medium 0.92/0.38, Hard 0.985/0.2) and misses by bailing as it comes down. It sets tricks from a pool per level (Hard: 360 flips, lasers, doubles, impossibles ...) with nollie, switch, 180s and manuals, not repeating its own; in 1-Up it chains pops and manuals until its estimate beats the bar. Skater: `AirRecord` (trick, nollie, stance, spin, grab, take-off, landing, peak, name), events, `Npc`, `Launch`, `AirSpin`; rival sounds are 3D (`SoundIn3D`) |
| Menu | `Game/GameMenu.cs`, `Game/Game.cs`, `Game/Hud.cs` | Main menu: **CHALLENGES** (second). Its page: S.K.A.T.E., 1-Up, Score attack (at the current spot), **Opponent** ‹ Computer Easy / Medium / Hard / 2 players › (saved, `opponent`), **Spot goals** (n / 40) → a page of spots with goals (done / total) → that spot's goals (DONE) and **Skate here**; Quit challenge while one is on. During a challenge: the menu pauses it, Reset only restarts a go nothing has happened in yet, T (next spot) and the Skater screen are off, the "Bail!"/slam flashes are left to the challenge's own messages. Changing map or going to a spot ends it |

### Verification that was done

- Compiles with no errors or warnings in our code (batch compile, then the Windows and Android builds).
- A new temporary screenshot harness (Windows build, 1600×900; `ShotHarness.cs` and `ShotBuild.cs`, deleted
  again; a copy is in this session's scratchpad `harness/` folder), scripts:
  - `look`: street views at eye height in both maps (Main Street, a junction, offices, towers, houses, the park,
    the parking lot, the skatepark, the plaza, close up on a car and a shopfront, an aerial) and the spots from
    the game camera. Fixed from those: polished granite shimmered like snow and mirrored the sky (plazas, the
    School, Hubba Hideout) → honed (2.6 m tiles, smoothness × 0.3); MACBA's marble washed out to white → darker.
  - `skate`: a game of S.K.A.T.E. against Medium, the harness setting kickflips, heelflips and shove-its (and
    missing every third go on purpose). The rival copied every kickflip and heelflip, missed an FS 360 shove-it
    match and some sets by bailing ("Over-flipped it", ragdoll), set its own tricks ("FS 360 Shove-it",
    "Varial Kickflip + Manual", "Switch Hardflip"), letters lit up, the "already done" rule fired. Fixed from
    it: "You sets again" wording, the rival setting a trick that was already done (it now predicts the name),
    the panel line naming the wrong skater during a result, long lines cut off (they shrink to fit now).
  - `oneup`: 1-Up against Hard: "You put up 2,445", the rival's letters O, U, the rival putting up 4,332 with a
    manual line, "2,436 didn't beat 4,332". Fixed: the rival opened with needlessly hard lines (it now picks the
    likeliest to land of a dozen that beat the bar).
  - `attack`: score attack with 2 players: the pass-the-phone screen, the clock, "Time!", player 2's go.
  - `menu`: the main menu with CHALLENGES, its page (opponent ‹ 2 players ›, spot goals 0 / 21), the spot goals
    list by spot and the Plaza's goals with Skate here.
  - `goals`: from the Hilltop down the hill: "Bomb the hill at 40 km/h" ticked at 11.3 m/s.
  - A second round after the fixes (rebuilt): S.K.A.T.E. again: the rival no longer set a repeat, set
    "Nollie Hardflip", "BS Pop Shove-it", "Varial Heelflip + Manual", "Varial Kickflip", "Hardflip", the wording
    read right ("You set again", "You have to land it"), and with four letters the last go said "two tries".
    The granite and marble views again (honed granite reads as paving, no mirror). The marble was toned down
    once more after that and not shot again.
- Not shown by the harness: player 2's go in score attack. The harness's "tap" is written after the challenge
  has read the input that frame, so the pass-the-phone screen never saw it (a real tap is read first, by
  `SkateControls` at order −50). The screen itself, the first run's clock and "Time!" were shot.

### Not verified yet

- **On the phone**, all of it, and especially: frame rate and memory with the photo textures (40 at up to 1K,
  ASTC 6×6), the facades, the leaf cards (alpha test overdraw) and the merged detail meshes; startup time
  (the per-block mesh merging and the leaf atlas are made at load); the APK size; the challenge panel's text
  sizes and the pass-the-phone screen with a thumb.
- **Spot goals** were only checked by riding the hill (the Speed goal) and by reading the boxes against the
  builders' geometry. The trick, gap, grind, manual, air and combo goals haven't been completed in a run: a box
  can be off by a step or a rail's height. If one doesn't tick, check its boxes in `CityBuilder`/`WorldSpots`
  (they're in the block's local space, next to the spot that builds the obstacle).
- **The rival copying harder sets**: the runs only had it copy kickflips, heelflips, shove-its and its own lines.
  A set with a 180 depends on the rival's spin landing the same FS/BS (the steer sign is worked out from the
  rival's own stance and fakie); a late trick, a grab or a nose manual in a set haven't been copied in a run.
  Flatground 360 spins can't be done in a flat ollie's air, by the player or the rival.
- 2 players in S.K.A.T.E. and 1-Up (only score attack was run with 2 players); a gamepad for player 2.
- Score attack's computer targets (12k / 30k / 60k) are guesses at what a player scores in two minutes.
- Cars, trees and props were seen from the street, not close up from every side; the parked cars along curbs
  may get in the way of lines in the street that were clear before.

## Version 0.11: real-life scale physics and Skate 3's posture

APK `Builds/Skate v0.11.apk` (built 2026-11-04). The user: "it still not
look or fill like in real life, all the player movment", and "the crashes even
under little angel of a turn". Asked to choose, they took **real-life physics
now** over motion capture (the paid Unity Asset Store mocap pack is
deprecated; the options left are ActorCore's paid 26-move Skateboard pack in
FBX, or Mixamo's free clips with their own Adobe login: see "Ideas").

| Area | Files | Summary |
|---|---|---|
| The crashes | `Skater/Skater.cs` (`SpinInput`, `spinDeadzone`, `lineUpRate`, `cleanLanding`, `sideLanding`) | **Why a small turn crashed you**: any steer over 0.15 in the air spun the rider (a 0.3 carve held into an ollie wound up to 132°/s, about 75° by the landing, and over 50° was "Landed sideways"). Now a spin is **all or nothing** (`SpinInput`): steering past `spinDeadzone` 0.55 spins you at the full `spinSpeed`, **330°/s** (was 440, and partial steers gave partial spins that landed sideways), so held through a flat ollie's air it comes round about 180°; longer airs, more. Less than that doesn't spin you at all, the take-off wind-up too. Not spinning, the rider **lines the board up** with the way they're going (or fakie) at `lineUpRate` 140°/s, as a skater straightens up for the landing; a spin let go near a 180 comes round to it. Landings: under `cleanLanding` 25° off the board straightens clean (was 18°), up to `sideLanding` 60° it's sketchy (was 50°) |
| Real scale | `Skater/Skater.cs`, `Skater/TrickBook.cs` | Gravity **9.81** (was 19 in the air, 15 on vert, 11 on slopes). `popSpeed` 3.3: a snappy ollie gets the wheels **0.55 m** up (was 1 m), 0.67 s in the air; the board comes up another 0.17 under the tucked knees. Flip tricks turn over in **80 %** of the time (kickflip 0.34 s, was 0.42) so they fit a real ollie. `maxLandingImpact` 11 m/s (about a 6 m fall, was 17). **Pushing**: `pushBoost` 1.9 m/s, falling off with speed, `maxPushSpeed` 6.5 (23 km/h, was 8.5), `pushInterval` 0.7; braking 3 m/s². **Turning**: at full lean the trucks turn round `turnRadius` 1.9 m, so the turn rate is speed / radius until the wheels' grip (`maxCarveAccel` 6 m/s², was 9) limits it; below 2 m/s the rider pivots it round (`pivotRate` 70°/s). Before, it turned at 140°/s at any slow speed and nearly 1 g at speed |
| Pumping | `Skater/Skater.cs` (`pumpAccel`, `pumping`, `lastGroundNormal`) | Real speeds don't get you up the 3.1 m vert ramp by pushing (about 2 m), as in real life, so **holding push through a ramp's curve pumps it**: +1.5 m/s² while the ground curves more than 0.1 rad/m, the rider crouched (`Crouch` 0.5). The help screen and README say so |
| Posture from Skate 3 | `Skater/SkaterRig.cs`, `Skater/Skater.cs`, `Game/SkateCamera.cs` | The user then said it still didn't look right and suggested looking at Skate 3. Frames were grabbed from YouTube footage in the built-in browser (a canvas over the page drawing the video at set times, cropped round the rider; the full-game video `z3a-jw-jHQ4` around 15:00 and 18:20, a 360 flip tutorial `KGNv8TZ0Dto`) and compared with the harness's `compare` script, which shoots the same moments from our game camera and side on. Changed from that: **cruising** with the hips and shoulders open about 30° toward the nose (`open`: hips 12, spine 8, chest 10; toward the tail fakie), they were square to the side; **pushing** facing straight ahead (hips 62, spine 14, chest 12 × `turn`; the standing foot along the board, −86°, mongo −72°; the pushing foot −88°), leaning into it (`pushCrouch` × 10° of bend), the **heel kicking up high behind** after toe-off (a cubic Bézier through 0.45 m up, toes pointing down −48°), the arms swinging **wide like running**; **standing still** facing forward (`turn` 0.85, was 0.45); the **ollie set-up** a deep crouch (`Crouch` 0.92, was 0.75) folded over the knees (+14° bend) with the arms hanging in front of them (they were behind the hips); the **pop** throwing the front arm up and forward toward the nose, the back one out behind and lower (`thrown`, peak 0.08 s, gone by 0.28; the first try threw both straight up in a V for 0.2 s); a longer **flick** toward the nose (0.22, was 0.12); more **tuck** (0.2) and a **deeper landing squat** (3.4 × impact). The **camera** follows the rider up in the air almost at once (`ySmooth` 0.08, was 0.25): the low camera lost the upper body out of the top of the frame on every ollie |
| Scaled to match | `Skater/SkaterRig.cs`, `Skater/SkateAudio.cs`, `Game/SkateCamera.cs` | Landings are about half as hard now (3.3 m/s from a flat ollie, was 6), so the knees' give is 2.8 × impact (was 1.6), the landing sound `impact / 7` (was 12), the camera's landing dip 0.45 × fall speed (was 0.3). Speed-scaled bits re-scaled for 6.5 m/s: the riding crouch (`/ 8`, was 12), rolling and powerslide sound (`/ 7`, `/ 6`), the camera widening from 4.5 m/s (was 6) |

### Verification that was done

- Compiles; stick tests 60/60.
- The harness's new `physics` script measures into `log.txt` (Windows build,
  goofy real person; `AirTest` tracks the wheels' height, the air time and how
  the board turned; `FreshRun` resets to the spot and pushes first). Measured:
  pushing from a standstill to 6.4 m/s in 3.5 s (a push started just under
  the cap reaches 7.2); an ollie 0.53 m, 0.63 s; a kickflip 0.56 m and a
  triple kickflip 0.62 m, both landed; at full lean 48°/s at 1.8 m/s and
  93°/s at 3.2 m/s (a circle about 1.9 m across the radius), 39°/s at 6.5 m/s.
- **The crash cases.** First run (deadzone 0.45, partial spins): a 0.3 carve
  held into an ollie landed clean (it used to slam), but a 0.6 carve turned
  73° and a full steer about 260°, both "Landed sideways". After the
  all-or-nothing spin: 0.3 lands straight, 0.6 and full steer each land a
  clean 180 (rolling away fakie), a full carve let go 0.15 s after the pop
  lines up and lands straight. No bails in the run.
- The `compare` script after the Skate 3 changes (goofy real person), from
  our game camera and side on: standing (facing forward, the pushing foot
  down), a push from standing and one rolling (facing straight ahead, arms
  swinging out, the foot behind on its toes at 0.32 s), cruising, the set-up
  (deep, folded forward), the ollie (front arm up toward the nose and the back
  one out behind at the pop, open at shoulder height in the air, knees tucked,
  squat on landing) and a kickflip. First run: the camera lost the upper body
  out of the top of the frame in every jump, and the arms went up in a V for
  0.2 s; both fixed and shot again.

### Not verified yet

- On the phone, all of it, especially the feel of the new turning, the
  lower, quicker jumps and where the spin deadzone sits on the steering pad.
- Pumping (no ramp in the measuring run).
- The World Spots gaps and stairs were laid out for the old 1 m pop and 8.5 m/s;
  long gaps (Carlsbad) and the big stair sets may need a run-up from a hill or
  a longer push. The vert ramp needs pumping now.

## Version 0.10: the arms and hands

APK `Builds/Skate v0.10.apk` (built 2026-11-03). After 0.9 the user asked
for "the physics to apply to the hands of a player, like a real skater from
real life".

| Area | Files | Summary |
|---|---|---|
| Hands on springs | `Skater/SkaterRig.cs` (`ShoulderAccel`, `Swing`, `swingF/B`, `swingSettle`, `StillHands`) | Each hand hangs off its pose target like a weight on a spring (ω 11, ζ 0.5, at most 0.25 m), thrown about by **its shoulder's acceleration** (× 0.35, the acceleration capped at 150 m/s² so a pop or a landing doesn't snap the arms about). The acceleration is taken where the real, mirrored shoulder is in world space (two finite differences) and brought back into rider space, so sideways pulls go the right way for goofy. Only the body's motion drives it, not the arm's own animation, so posed moves stay crisp. The hands trail as a push takes off, dip on a pop, float while falling (about 5 cm), fling down on landing and swing out in spins. A grab holds the hand still. `swingSettle` skips two frames after a reset, a switch (the mirror flips), the Skater screen or a hitch over 0.1 s |
| Skater arm poses | `Skater/SkaterRig.cs` (arms block of `Animate`) | Balance arms are out along the board a little below the shoulders, a touch forward, elbows soft (they were straight, a T pose). **Ollie set-up** drops the hands behind the hips (`load`). **In the air the arms open wide** (`openArms`, up at 8/s, down at 2.5/s after the landing), one toward the nose and one toward the tail at about shoulder height, thrown 0.1–0.12 higher by the pop (peak 0.1 s). The user asked for that ("when the player jump usually he will open his arms"): the first version threw the hands up in front of the chest and only half opened them in the air. Flips and landings bring them out (0.62; 0.55 fading by 0.55 s, `landTimer` is back). **Spins**: the arms lead the way round (0.9 × `spinTwist` about the chest). A **sketchy landing** wheels them round (`wobble`, 15 rad/s, 0.17 m). **Manuals and grinds**: the arms see-saw and sway (Perlin) |
| Wrists | `Skater/SkaterRig.cs` (`PoseArms` velF/velB), `Skater/HumanBody.cs` (`Limb.LocalC`) | A loose hand lags at the wrist the other way from how fast it moves on the board (18°/(m/s), ±25°). **The real people's hands now bend at the wrist like the rig's** (they kept their bind angle before): the rig hand's turn off its forearm (identity in the rig's bind pose) is applied on top of the person's own bind wrist |

### Verification that was done

- Compiles; stick tests 60/60.
- The harness's new `arms` script (slow motion, side on, `ReleaseSteer` for
  the spins) on a goofy real person. Checked: the push's arm swing; the ollie
  (hands down by the hips set up, opening wide from 0.08 s, thrown highest
  about 0.14–0.22 s, open at shoulder height through the air); the landing
  (still open at touch-down, coming down as the knees give, relaxed by
  0.9 s); a manual (out wide, see-sawing); a FS 180 and a fakie kickflip (arms
  open wide); a sketchy landing (out wide). The first run's 180 had 0.25 s of steering, spun
  about 94° and bailed; 0.38 s lands a 180.

### Not verified yet

- On the phone; the code-built body's hands (only the real person was shot);
  the wheeling arms are hard to see side on (the circle is toward the camera).
- Grinds, grabs and powerslides with the new arms (a powerslide needs more
  speed than the script had).

## Version 0.9: the legs (pushing, ollies, flips) and the pushing foot

APK `Builds/Skate v0.9.apk` (built 2026-11-03). The user asked for "more
realistic physics" for the legs: how the rider pushes, jumps and flips. They also asked: "if user is goofy and push with left feet that logic
should apply also when he is switch or fakie". That was read as **the same
physical foot pushes in every stance**.

| Area | Files | Summary |
|---|---|---|
| Pushing foot | `Skater/SkaterRig.cs` (`PushesWithFront`), `Skater/SkaterLook.cs` (`Push`, `Mongo`, `PushesLeft`, `Wardrobe.PushFeet`), `Game/CustomizeMenu.cs` | In rider space the pushing foot is the back one riding your natural way and the front one riding switch (the rig is mirrored then), XOR the new **Push with** option (back foot / front foot "mongo", shown as "Left foot" / "Right foot · mongo" for the rider's stance; `Row.Tip` toasts "You push with your left foot, riding switch and fakie too."). When that foot is the **leading** one (switch rolling forward, natural rolling fakie) the push is **mongo**: standing on the trailing bolts, the foot goes down on the **heel side**, ahead of the standing foot (under the hips, `stZ + 0.3`), and pushes back past it. Otherwise it's the ordinary push from the toe side beside the standing foot. Standing still, the same foot steps down (heel side for mongo). The body, hips and the arm on the pushing side turn the way you're rolling in all four cases. 0.7's fakie push (front foot from the toe side) is now what you get riding **switch fakie** |
| Push physics | `Skater/Skater.cs` (`pushClock`, `pushLeft`, `pushRate`, `pushContact`), `Skater/SkaterRig.cs` (`Push(contact)`) | The boost is no longer instant: the foot touches down `SkaterRig.PushReach` (0.16 s) after the push and the board gains the boost **while it's down**, over `pushContact` = `PushStroke·0.95 / (speed + boost/2)` clamped 0.09–0.32 s (a long shove from a standstill, a quick dab at speed). The push sound plays at touch-down. Popping mid-push gives the rest at once if the foot was already down; leaving the ground otherwise, switching, a manual or a powerslide drops it. The push interval is at least reach + contact + 0.1 |
| Push legs | `Skater/SkaterRig.cs` | Reach (toes first, the standing knee bending, `pushCrouch` 0.42), **contact**: the foot stays where it touched down in world space while the board rolls on (`pushTravel` from the wheel speed, capped at `PushStroke` 0.62 m), rising onto the ball of the foot (pitch −36°) in the second half; **recovery** (`PushRecover` 0.3 s): a Bézier up (0.26 control) and forward onto the board, toes down, or straight into the next push (`pushChained`). The standing foot pivots on its ball (`BallX`) to point the way you're rolling. A push cut short fades back (`pushW`). Knee directions now turn with the feet (`PoseLegs(..., turnF, turnB)`, 0.8 × the foot's yaw away from its riding angle) |
| Feet | `Skater/SkaterRig.cs` (`Ankle`) | Each foot can tip onto its ball (pitch < 0), heel (pitch > 0) or an edge (roll), pivoting there rather than at the ankle; the foot bones carry the tilt, and the real people's feet copy it |
| Ollie | `Skater/SkaterRig.cs`, `Skater/Skater.cs` (`WindupNollie`) | The tail snap: board pitch 24° by 0.06 s, levelled by 0.28 s; the popping foot's ankle snaps (−14°); the other foot **slides up** to just short of the kick (`SlideZ` 0.25) rolled 28° onto the side of the shoe and turned along the board (−72°). The nollie set-up is now its own (front foot on the nose, back foot mid-board, `setupNollie`), from pushing the stick up |
| Legs as springs | `Skater/SkaterRig.cs` (`Spring`, `tuck`, `squash`), `Skater/Skater.cs` (`landIn`) | In the air the **board comes up under the feet** (`tuck`, 0.17 m after a pop, 0.05 rolling off a drop) instead of the hips sinking (the Skater's air crouch is 0.22 now, was 0.25–0.85), and the legs **reach down for the ground** as it comes: the Skater works out `landIn` (a ray straight down and the sweep along the velocity) and the tuck goes with `Smooth(0.06, 0.26, landIn)`. **Landing**: `squash` is a damped spring (ω 13, ζ 0.7) kicked by 1.6 × the impact speed (3–16), so the knees give deeper for bigger drops and spring back; popping kicks it the other way (legs snapping straight), catching a flip stamps it a little. Replaces `landSquash`/`landTimer` |
| Flips | `Skater/SkaterRig.cs`, `Skater/TrickBook.cs` | **The flip direction was backwards** (kickflips brought the toe edge down first, like a real heelflip): every `Flip` in `TrickBook` is negated, + now brings the toe edge up first (a regular kickflip turns counter-clockwise seen from the tail). The feet lift clear (`FlipClear` 0.1 m) while the board turns under them: the front foot flicks off the heel-side corner of the nose (kickflips, rolled onto the side of the shoe) or off the toe side with the heel (heelflips); the back foot for nollies; the popping foot scoops a shove-it toward the side the tail goes. They come down to catch it from 80 % to 97 % of the trick. The board starts turning 0.05 s after a pop (`flickDelay`), fast at once and slowing into the catch (`1.5q − 0.5q³`, was smoothstep). **Impossibles** wrap round the popping foot, end over end the way the pop tipped it (they turned nose-down about the middle before); the other foot lifts well clear |

### Verification that was done

- Compiles with no errors or warnings in our code; the trick stick tests still
  pass, 60/60 (the stick wasn't changed).
- The screenshot harness with a new `legs` script (slow motion at
  `Time.timeScale` 0.2, shots at set game times, speed and state written to
  `log.txt`; a close side-on camera and one behind the tail), on a Windows
  build. Three runs: a real person goofy (twice, before and after the fixes
  below) and the built body regular. Checked: a push from standing (the foot
  stays put, the speed rises only between 0.17 and 0.48 s), one rolling at
  6.6 m/s (a 0.1 s dab, toe-off behind the tail), the ollie from the stick's
  set-up (tail snap, front foot slide, board level under bent knees, legs
  reaching down at 0.6 s, knees giving on landing), kickflip (the graphic
  shows to the toe side first), heelflip (the grip does), BS shove-it,
  impossible (wraps round the back foot), nollie kickflip, standing still
  (the pushing foot down), and pushes rolling fakie, riding switch and switch
  fakie: in all of them the goofy rider pushes with the left foot and faces
  the way they're rolling, mongo from the heel side where it should be.
- Fixed from those: mongo pushes planted beside the standing foot and
  over-reached at the end of the stroke (now ahead of it); the front knee came
  up too high in flips (clearance 0.12 → 0.1).
- Not seen in shots: the view from behind the tail (the run had rolled into
  the skatepark and that camera was inside a ramp), the built body's ollie
  set-up (a ledge was in the way).

### Not verified yet

- **On the phone**, all of it. In particular the push now takes effect 0.16 s
  after the tap (the foot has to reach the ground). If that feels laggy, lower
  `PushReach` (the rig and the Skater both use it).
- A tap on push during the push interval is still dropped, as before (the
  harness ran into it). On the phone, dragging up holds push, so it may not
  matter.
- Gamepad: the nollie set-up comes from the stick being pushed up, which a pad
  does when it springs back past the middle. Watch for the feet jumping to
  the nollie spots.
- Grinds, grabs and manuals weren't re-checked; their poses weren't changed,
  but the board's air height (`tuck`) and the landing spring now feed into
  them on the way in and out.
- The flip direction change is from how real kickflips turn. The trick stick
  and the trick list pictures didn't depend on it.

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
| Sound | `Skater/SkateAudio.cs` | Separate loops for metal grind, concrete grind, board slide, powerslide; a flick sound. Since 0.23: real CC0 recordings from `Resources/Sounds` (see the Version 0.23 section) |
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
- Pushing is the rider's own foot in every stance (`PushesWithFront`); with
  the foot at the front of the way you're rolling it's a mongo push from the
  heel side. The planted foot stays put in world space during the contact, and
  the Skater speeds the board up only then (`SkaterRig.PushReach`,
  `PushStroke`).
- The legs have two springs: `tuck` (the board up toward the hips in the air,
  let out as `RigState.LandIn` runs down) and `squash` (extra crouch from a
  landing, negative for a pop). Feet tip about their ball, heel or edge
  (`Ankle`).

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
   "M:/Program Files/Unity/Editors/6000.3.27f1/Editor/Unity.exe" -batchmode -nographics -projectPath "M:/Git/MyProjects/Skate3" -buildTarget Win64 -executeMethod <YourBuildMethod> -logFile build.log
   ```

   ```bash
   <out>/FlickCity.exe -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -shots <folder>
   ```

5. Afterwards, delete the harness and switch back to Android:

   ```bash
   "M:/Program Files/Unity/Editors/6000.3.27f1/Editor/Unity.exe" -batchmode -nographics -quit -projectPath "M:/Git/MyProjects/Skate3" -buildTarget Android -executeMethod FlickCity.EditorTools.ProjectSetup.RunBatch -logFile android.log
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
- A kickflip brings the board's toe edge up first (`TrickDef.Flip` > 0), a
  heelflip the heel edge; shove-its: + is backside (the tail goes behind the
  rider); impossibles wrap the way the pop tipped the board.
- The pushing foot is a physical foot (the left one for goofy, unless mongo):
  it pushes riding switch and fakie too.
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
  - `spinSpeed`, `spinAccel`, `spinWindup`, `spinCharge` (a charged pop's extra spin speed);
  - bail thresholds.
- `FlickStick` fields: `outer`, `center`, `fullPull`, `gestureTimeout`,
  `upgradeWindow`, `lateFlickTime`, `straightness` (how far a flick may bow).
  In `ShoveOf`: a 360 needs ≥ 50° start on the far side, ≥ 35° swept and
  ≥ 100° together; a 180 ≥ 30° swept and ≥ 25° past straight back. In
  `ReleaseShape`: letting go finishes a 360 at ≥ 20° past, a 180 at ≥ 45°.
  Re-run `FlickStickTests` after any change.
- `SkaterRig.TurnTime` and the 0.13 m hop in `Animate` (the switch turn).
- Wall rides: `Skater.wallReach`, `wallMinSpeed`, `wallOffSpeed`, `wallTilt`, `wallKick`; the rig's `wallWant` share
  (0.85). Grinds and wall rides: the 0.5 push and 0.2 s grace in `UpdateRideIntent`, `RailNear`'s window, the
  hang-up window in `TryStartGrind`, the 1.3 m/s sideways pop off a grind. Manuals: `manualW`'s 8 cm and 9°/7°.
- `GrindBook` table: points, rate and friction per grind; `SurfaceFriction`
  per rail kind.
- `PostFX` fields: exposure (stops), bloom, contrast and saturation (−100..100),
  temperature, vignette, fisheye. `Game.SetupLighting`: sun (2.3), ambient, `FarClip`.
  `Sky`: zenith and horizon colours (the horizon is also the haze colour), the haze
  (`HazeDensity`, `HazeFalloff`, `HazeClear`, `SunGlow`); `FlickSky.shader`: cloud cover,
  scale and drift, and the cloud light (the 2.4 in `exp(-towardSun * 2.4)`, the silver lining's 1.4).
- `SkateCamera.Low`: height, distance, look height and ahead, FOV;
  `MaxHorizontalFov`; the landing dip's kick (0.3 × fall speed) and spring.
- `Hud`: `Condense` (0.8), `Accent`, the text sizes in `EnsureStyles`.
- `ProjectSetup.EnsurePipeline`/`EnsureRenderer`: shadows, cascades, MSAA, SSAO.
- `FlickCharacter.shader`: skin wrap (`wrap`), hair highlight powers, cloth
  bump and crease strengths, sheen. `LookMaterials.Fabric`: the weaves.
- `SkaterRig` constants: foot spots and angles (`FrontFoot`, `FrontYaw`,
  `OllieFront`/`OllieBack`, `SlideZ`), and in `Animate` the hip offsets, carve crouch,
  buzz and sway amounts.
- The legs: `PushReach` (tap to touch-down, also the Skater's), `PushStroke`,
  `PushRecover`; the push's heel kick (0.2-0.4 m), crouch (0.46) and board roll (3.5°); the body's
  momentum spring (`inertia`: 0.007 / 0.005 per m/s², ω 8, ζ 0.6, ±8 cm, 110°/m of pelvis tip); standing
  (`idleTime` 0.7 s, the hips' 0.75 / 0.6 toward the ground foot, 0.97 leg reach, 5° pelvis drop, `fidget` 0.14 m); `OllieTuck`, `FlipClear`; the landing spring's kick
  (1.6 × impact in `Land`) and its ω/ζ (13, 0.7) in `Animate`; the pop's
  pitch curve (24°, 0.06/0.11/0.28 s) and slide timings; the flick and scoop
  offsets in the flip block.
- The arms: `Swing`'s ω 11, ζ 0.5, give 0.35 and 0.25 m reach, the 150 m/s²
  cap in `ShoulderAccel`; the balance targets (`balF`/`balB`), the set-up
  target (0.75), the open arms in the air (`openF`/`openB`, the pop's 0.12/0.1 lift),
  the spin lead (0.9), the windmill (15 rad/s, 0.17 m), the see-saw (0.22) and
  the wrist flop (18°/(m/s)).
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
- The 0.12 APK build ended with `d3d12: Unrecoverable GPU device error` (exit code 21) in URP's
  performance-test cleanup **after** the APK was written: the APK was whole (zip test), signed with the debug
  key and version 0.12 / 12 (`apksigner verify`, `aapt2 dump badging` from the SDK's build-tools 36). If a
  build ends like that, check the APK the same way before building again.
- The 0.9 APK build once crashed with `D3D12Fence::Wait ... Device removal`
  (the graphics driver dropped the GPU; exit code 21, no APK). It wasn't our
  code: deleting `Assets/Resources` (above) and building again worked.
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
- **0.12's harness** (`-script look|skate|oneup|attack|menu|goals`, `-map N`; it drives the challenges by
  writing `SkateControls.Raw`/`Current` and logs `Challenges`' private state by reflection into `log.txt`) is in
  `C:\Users\Misha\AppData\Local\Temp\claude\ccaba83ea13bc6f7\995871de-dccc-4b48-9cb9-374d9d81e43c\scratchpad\harness\`
  with the same `ShotBuild.cs` and `sheet.py` as below. Temp folders can be cleared.
- The 0.11 harness (with `-script physics|arms|legs|switch|tricks|body|world|tour`;
  `legs` adds views 4, close side on, and 5, behind the tail, and slow-motion
  `Marks`; `physics` measures into `log.txt` instead of taking pictures;
  `compare` shoots the Skate 3 comparison moments from the game camera and
  side on) is
  outside the repo, in Claude's temp folder:
  `C:\Users\Misha\AppData\Local\Temp\claude\bd83f02e3b93f209\e7acb196-43b0-4347-8337-4977a3b70b68\scratchpad\harness\`
  (`ShotHarness.cs` goes in `Assets/Game/Scripts/`, `ShotBuild.cs` in
  `Assets/Game/Editor/`, build with `-executeMethod
  FlickCity.EditorTools.ShotBuild.Build -shotsOut <folder>`; `sheet.py`
  makes contact sheets). Temp folders can be cleared, so don't count on it.
  Delete both files and their `.meta`s before committing.
- **The wall-ride harness** (`-script ride|wall`, plus everything 0.12's had) is in
  `C:\Users\Misha\AppData\Local\Temp\claude\bd83f02e3b93f209\d1d62142-2b5a-4f66-9881-9f70b2c03c06\scratchpad\harness\`.
  Its test walls are plain cubes, which show pink in the URP build (no material); that's only the harness.
- A `Unity` process with no window is Unity Hub's own `unity.exe`, not the
  editor. Whether the project is open shows in `Temp/UnityLockfile`.

## Ideas for next steps

0. From 0.12: **online challenges** (real players over the internet; it was offered and set aside as a much
   bigger job: an online service such as Unity Gaming Services on the user's account, matchmaking, relays);
   a rival that skates obstacles too (S.K.A.T.E. is flatground only because it can't yet); people walking and
   cars driving; closer-up car models; more spot goals and a goal list on the HUD at a spot; night time with
   the street lamps on (the pipeline has additional lights off).
1. Install `Builds/Skate v0.12.apk` on a phone, play it, and work through the "Not
   verified" lists: the push's feel now that it takes effect when the foot
   touches down, the new legs and arms, the real-scale jumps and turning, the shove-it + flip moves with a thumb, the switch
   button, frame rate, the Skater screen on a small screen, touch thresholds,
   timing windows and graphics defaults. Any move that comes out wrong goes
   into `FlickStickTests` as a path first.
2. An option to mirror the trick stick for goofy riders (and for switch).
3. More moves: darkslide, primo, no comply, body varials, reverts on
   quarter-pipe landings, pumping transitions.
4. A manual and grind balance meter.
5. Motion capture for the real people (push, ollie, landing, idle) blended
   with the IK, and more people. Looked into on 2026-11-04: the Unity Asset
   Store "Skateboard Mocap Animation Vol 1" is deprecated (not for sale);
   ActorCore (Reallusion) sells a 26-move flatground Skateboard pack (push,
   ollie, kickflips) exportable as FBX; Mixamo has free clips but needs the
   user's Adobe login and has few skate moves. The user would buy or download
   them; the code-written animation is what's left otherwise.
6. Visuals:
   - Normal maps, or derivative bump, in `FlickWorld.shader`.
   - Window grids on facades.
   - Better cars and trees.
   - Bake the detail textures (and the cloud noise) in the editor to cut
     startup time.
7. More of the Skate 3 feel: a bone-break readout for slams, a
   replay/clip button, droppable kickers and rails, a mega ramp, a restyled
   Skater screen in the HUD's condensed capitals.
