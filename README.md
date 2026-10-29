# Flick City

An open-world skateboarding game for Android, made with **Unity 6**, that plays
like the console skate games: a trick stick you **pull back and flick**,
physics-based riding, a low wide camera, a whole city to skate, and ragdoll
bails.

Everything is our own: the code, the city, the skater, the sounds (generated in
code), and the name. No content from EA's *Skate* games or any other game is
used. "Flick City" is a working title, so rename it if you like (see
`ProjectSetup.cs`).

## What's in it

- **Open city**: a 4 × 4 grid of blocks with streets, curbs and benches
  everywhere. Plus a **skatepark** (vert ramp, quarter pipes, funbox, rails,
  kickers), a **plaza** (7-stair set, handrails, hubba ledge, drop ledges), a
  **school** (stairs with a centre rail, planter gap, picnic tables), a
  **ditch**, a **parking lot** with a loading dock, a **warehouse** dock, a
  **park**, and a long **hill** up to a hilltop deck.
- **Trick stick**: ollie, nollie, kickflip, heelflip, shove-its, varial flips,
  360 flip, laser flip, and fakie/switch versions.
- **Spins** (180, 360 ...), **grabs** (indy, melon, tail, nose), **manuals**,
  and **grinds** (50-50, 5-0, nosegrind, boardslide, tailslide, noseslide) on
  rails, ledges and curbs.
- **Quarter pipes**: ride straight up and you launch, turn around on the way,
  and land back down the ramp.
- **Ragdoll bails** with a slam score.
- **Combos**: trick points × number of tricks. Roll away to bank them.
- **Spots**: jump to the skatepark, plaza, school, ditch, parking lot,
  warehouse or hilltop.

## Opening the project

1. Open **Unity Hub** (installed in `M:\Program Files\Unity Hub`). Sign in and
   make sure you have a (free) **Personal** licence.
2. **Projects → Add → Add project from disk**, and pick
   `M:\Git\MyProjects\Skate3`. It uses Unity **6000.3.27f1** (installed in
   `M:\Program Files\Unity\Editors`).
3. The first time it opens, the project sets itself up: it creates the scene,
   the materials and the Android settings. If Unity asks to enable the new
   Input System backends and restart, say **Yes**.
4. Press **Play** (▶) at the top. The game starts with the mouse and keyboard.

You don't need to edit anything in the Unity editor. The whole city, the
skater and the HUD are built from code when the game starts. To change
something, change the scripts in `Assets/Game/Scripts` (or ask Claude to).

## Building the APK

In Unity: **Flick City → Build Android APK**. The file is written to
`Builds/Skate3.apk`. Copy it to the phone and open it (Android asks you to
allow installing apps from that source the first time).

With the phone plugged in by USB and **USB debugging** on, use
**Flick City → Build And Run On Phone (USB)** to install and start it in one go.

From the command line:

```bash
"M:/Program Files/Unity/Editors/6000.3.27f1/Editor/Unity.exe" -batchmode -quit -projectPath "M:/Git/MyProjects/Skate3" -buildTarget Android -executeMethod FlickCity.EditorTools.BuildTools.BuildApkBatch -logFile build.log
```

## Controls

### Phone

| | |
|---|---|
| **Left side of the screen** | Steering pad: drag left/right to steer (and spin in the air), drag up to push, drag down to brake. A quick tap also pushes. |
| **Right side of the screen** | Trick stick: put your thumb down, **pull back, then flick**. |
| Hold the stick halfway back / halfway up on the ground | Manual / nose manual |
| Hold the stick in the air | Grab (down = tail, up = nose, left = melon, right = indy) |
| Hold the stick down / up while grinding | 5-0 or tailslide / nosegrind or noseslide |
| Top-right buttons | **Spot** (next spot), **Cam** (low or high camera), **Reset**, **?** (help) |

### PC (for testing)

| Key | Action |
|---|---|
| `W` / right mouse | Push |
| `A` / `D` | Steer, spin in the air |
| `S` | Brake |
| Hold **left mouse** and move | Trick stick |
| Arrow keys | Trick stick (down, then up = ollie) |
| `Space` `J` `L` `K` `I` `U` `O` `N` `M` | Ollie, kickflip, heelflip, BS/FS shove-it, varial kick/heel, 360 flip, laser flip |
| hold `Ctrl` + trick key | Nollie version |
| `Z` / `X` | Manual / nose manual |
| `E` `Q` `Shift` `F` | Indy, melon, tail grab, nose grab |
| `R` `T` `C` `H` | Reset, next spot, camera, help |

A game controller works too: left stick steers, right stick is the trick
stick, A pushes, B brakes, triggers grab, Y switches camera.

### Trick stick moves

| Move | Trick |
|---|---|
| Down, then up (or pull down and let go) | Ollie |
| Down, then up-right | Kickflip |
| Down, then up-left | Heelflip |
| Down, round the left side | FS Pop Shove-it |
| Down, round the right side | BS Pop Shove-it |
| Down-left, then up-right | Varial Kickflip |
| Down-right, then up-left | Varial Heelflip |
| Left, round the bottom to the right | 360 Flip |
| Right, round the bottom to the left | Laser Flip |
| Any move upside-down (push up first) | Nollie version |

Land a flip before it's finished, land sideways, crash into a wall too fast,
or drop from too high, and you bail.

## Project layout

```
Assets/Game/Scripts/Game     Game.cs (starts everything), Hud.cs, SkateCamera.cs
Assets/Game/Scripts/Skater   Skater.cs (physics and tricks), SkaterRig.cs (body and board),
                             FlickStick.cs (trick stick), TrickBook.cs, ScoreKeeper.cs,
                             Ragdoll.cs, SkateAudio.cs
Assets/Game/Scripts/Input    RawInput.cs (touch/mouse/keyboard/controller), SkateControls.cs
Assets/Game/Scripts/World    CityBuilder.cs (the city), Shapes.cs (ramps, boxes, rails),
                             GrindRail.cs, Palette.cs (colours)
Assets/Game/Editor           ProjectSetup.cs (first-time setup), BuildTools.cs (APK build)
```

Tuning values (push speed, gravity, pop height, spin speed ...) are at the top
of `Skater.cs`.
