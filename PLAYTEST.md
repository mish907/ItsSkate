# Phone playtest checklist

Versions 0.6 to 0.19 have never been played on a phone. This list collects every "Not verified yet" item from
`handoff.md` into one session, in the order you'd play. Tick what works. Under anything that doesn't, write a line
about what happened.

Phone: ______________________  Android version: ______  Date: __________

## Before you start

- Install the newest APK, `Builds/Skate v0.41.apk` (85.4 MB, built 2026-12-27; also on GitHub as release v0.41).
  Copy it to the phone and open it, or plug in with USB debugging on:

  ```powershell
  & "M:/Program Files/Unity/Editors/6000.3.27f1/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe" install -r "M:/Git/MyProjects/Skate3/Builds/Skate v0.41.apk"
  ```

- Turn on Android's screen recorder (in quick settings) when something looks wrong. A 10-second clip shows more than
  a description.
- Turn on **Menu → Settings → Show FPS**. The top-left corner then shows something like `58 FPS · WORST 41`
  under the speed: the frames per second over the last half second, and the slowest single frame in that time (a
  hitch shows there even when the average is fine). White is smooth (50 or more), gold is dropping (30 to 49), red
  is slow (under 30). The game is capped at 60, so 60 is the best it shows. The park editor shows it too.
- For a trick that won't come out, write down how you moved your thumb (where it started, which way it went, fast or
  slow). That goes into the trick tests (`FlickStickTests`) before anything is tuned.

## If you only have 15 minutes

These are the ones that could make the game unplayable. Check them first.

- [ ] Tilting the phone right steers right (if it's backwards: the sign in `SkateControls.ReadTilt`)
- [ ] Tipping the top edge away from you crouches, toward you brakes (if backwards: the sign in `SkateControls.PitchOf`)
- [ ] The game runs smoothly on High graphics in Flick City: ______ FPS, worst ______
- [ ] The trick board (bottom right) is a good size and in a good place for your thumb
- [ ] A swipe up from the tail is an ollie, even when your thumb drifts a little sideways
- [ ] An angled flick past the nose's right corner is a kickflip, past the left corner a heelflip
- [ ] A push doesn't feel laggy (the foot has to reach the ground first, 0.16 s; to change: `SkaterRig.PushReach`)
- [ ] The menu and HUD text is readable
- [ ] Startup doesn't feel too long. Time it: ______ s

## 1. Starting up and the menu

- [ ] Startup time (from tapping the icon to the title screen): ______ s
- [ ] Tapping menu items works first time, nothing hard to hit
- [ ] Text is sharp, not blurry or squashed (the HUD squeezes letters sideways)
- [ ] Settings fits on one screen with the new SHOW FPS row, and the FPS line under the speed is readable and
      doesn't run into a spot's name when it slides in
- [ ] The How to play screen is readable on your screen
- [ ] Trick list: the pictures and the short text on the SHOVE-IT + FLIP tab are readable
- [ ] Skater screen: everything fits on screen, the arrows are easy to tap
- [ ] Skater screen: changing an option doesn't freeze the game for long
- [ ] On a long, thin screen (20:9 and similar), the edges of the view don't look too stretched
- [ ] Menu → Map: switching between Flick City and World Spots takes ______ s
- [ ] Leave the app mid-ride (home button), come back. What happens? ______________________

## 2. Speed and heat

Write the FPS, and the worst, from the corner of the screen.

- [ ] Flick City on High graphics: ______ FPS, worst ______
- [ ] World Spots on High graphics: ______ FPS, worst ______
- [ ] Looking down a long street with lots of trees and buildings: ______ FPS, worst ______
- [ ] Settings → Graphics → Low: ______ FPS, worst ______. The fisheye is still there
- [ ] After 10 minutes: is the phone hot? FPS now: ______
- [ ] Skating as a real person vs your own built skater (Skater → Rider): ______ vs ______ FPS
- [ ] The worst number drops a lot at certain moments (a landing, a new spot coming into view)? When: ______

If High is slow, the first things to try are SSAO off or `renderScale` 0.8 in `Game.ApplyGraphics`.

## 3. Steering and riding (Tilt + board, the default)

- [ ] Settings → Center tilt: after it, holding the phone the way you held it rolls straight
- [ ] Settings → Tilt steering: low, medium, high. Which feels best? ______
- [ ] Tilt forward / back: the 12° before it does anything and full at 30° feel right
- [ ] Turning at walking pace pivots the board round, at speed it carves wider
- [ ] Carving hard into an ollie doesn't spin you by accident
- [ ] A small steer in the air doesn't spin you, a big one does
- [ ] Tapping push quickly several times: no taps ignored
- [ ] Holding the left side up keeps pushing, down brakes, down at speed powerslides
- [ ] Pushing while rolling backwards (fakie) works and looks right
- [ ] Pumping: hold push (or tip forward) through the curve of a ramp. You gain speed
- [ ] The vert ramp in the skatepark: you can get to the top by pumping
- [ ] Landings: a little crooked straightens out, more crooked is a wobble, only very sideways is a slam
- [ ] The camera follows you up on a jump and dips a little when you land

## 4. Tricks on the trick board

- [ ] Ollie from the tail, also when your thumb rests on the tail first
- [ ] Kickflip and heelflip
- [ ] BS and FS shove-it (round the right / left edge)
- [ ] 360 flip (left edge, round the tail, out past the nose's right corner)
- [ ] Varial flips and hardflip
- [ ] Nollie anything (start on the nose)
- [ ] Manual: tap the tail, then hold it. The timing (hold within 0.4 s) feels natural
- [ ] Nose manual the same way on the nose
- [ ] A trick out of a manual (swipe from where your thumb is)
- [ ] Landing with your thumb on the tail goes into a manual
- [ ] Grabs: hold an edge, the tail or the nose in the air
- [ ] Tweaked grabs: hold a grab, then slide toward the nose, the tail or across
- [ ] Late tricks: tap the board in the air after the trick
- [ ] Late backfoot kickflip / heelflip: a quick flick to the tail's corners in the air
- [ ] The Switch button (beside the board's nose) doesn't get hit when you start a 360 flip from the edge
- [ ] Spins with a flip get the right name (BS Flip, FS Heelflip, Bigspin)
- [ ] Rolling backwards, a flip with a spin is a Half-Cab / Cab
- [ ] Settings → Trick mode: low and high. Is slowing down helpful or annoying? ______
- [ ] MARK and BACK (top row) don't crowd the other buttons
- [ ] Try Settings → Controls → Thumb + board for a few minutes. Better or worse than tilt? ______

## 5. Grinds, slides and wall rides

- [ ] Pressing the board in the air at a rail feels natural (you have 0.2 s of grace after letting go)
- [ ] No press: you land on top of a ledge, and on a rail you hang up on it
- [ ] Middle of the board = 50-50; tail corner on the rail's side = 5-0; nose corner = nosegrind
- [ ] Feeble, crooked, smith, overcrook, willy
- [ ] Board sideways: boardslide, lipslide, tailslide, noseslide, bluntslide
- [ ] Changing grind mid-rail by holding a different part
- [ ] Press the same way again mid-grind: smith becomes salad, willy becomes overwilly
- [ ] Handrails down stairs (the plaza's 7-stair)
- [ ] Jumping off a grind without pressing: you come down beside the rail, not back on it
- [ ] Near a rail or wall, late tricks and grabs don't fire. Does that get in the way? ______
- [ ] Wall ride on a building wall
- [ ] Wall ride on a parked car, a skatepark wall, a short or curved wall
- [ ] Wall ride riding switch and rolling fakie
- [ ] Spinning into a wall ride
- [ ] A trick to pop off the wall

## 6. Big air

Use a quarter pipe, the vert ramp or a drop.

- [ ] Frontflip: thumb up on the left side or tip the phone forward, in the air
- [ ] Backflip: thumb down or tip it back
- [ ] Holding it longer: double, triple
- [ ] Landing anything but right way up slams you
- [ ] A flat ollie can't do a body flip by accident
- [ ] Quarter pipes: you launch, turn round and land back down the ramp

## 7. How the skater looks

Watch the rider while you skate. Write down anything that looks broken (arms through the body, a foot in the wrong
place, a pose that pops).

- [ ] The tweaked grabs, above all coffin (laid back), christ air, rocket air, no-foot air (to fix: `SkaterRig.GrabPoseOf`)
- [ ] Body flips
- [ ] Manual and nose manual look different from behind
- [ ] Arms in grinds, grabs and powerslides
- [ ] Turning from fakie to switch: do the feet jump on the board?
- [ ] Pushing several times in a row, and the crouch before an ollie
- [ ] A real person's arms don't stretch to reach where the hands should be
- [ ] Your own built skater's hands (Skater → Rider → Build your own)
- [ ] Goofy (Skater → Rider → Stance): posture looks right
- [ ] Goofy: trick names and grind names (FS / BS) come out right while skating

## 8. Spots and goals

Menu → Challenges → Spot goals → a spot → Skate here.

- [ ] Each kind of goal ticks when you do it: a trick, a gap, a grind, a manual, an air, a combo, a speed. If one
      doesn't, write the spot and the goal: ______________________
- [ ] The big gaps and stairs can be cleared with a normal run-up: Carlsbad gap, Hollywood High 16, El Toro 20,
      Le Dôme's sixteen. Which can't? ______
- [ ] Lujiazui ring bridge: riding round it, and the stairs down
- [ ] Copacabana beach wall and the Bund's river wall: grinds
- [ ] Parked cars along the curbs don't block lines that should be clear

## 9. Challenges

- [ ] S.K.A.T.E. against the computer on Easy, Medium and Hard. Does each feel fair?
- [ ] The computer copies a set with a 180 spin
- [ ] The computer copies a late trick, a grab and a nose manual
- [ ] 1-Up against the computer
- [ ] Score attack: your score in two minutes ______ (the computer's targets are 12k / 30k / 60k, guessed)
- [ ] 2 players: S.K.A.T.E., 1-Up and score attack. The "pass the phone" screen works with a tap
- [ ] The panel at the top is readable

## 10. Park editor

Menu → Park editor.

- [ ] The screen looks right: buttons, the piece list, the gold cursor, the gold frame round a picked piece
- [ ] Drag the ground to move, pinch to zoom, twist two fingers to turn
- [ ] Pressing a piece and dragging moves it
- [ ] The buttons are easy to hit with a thumb
- [ ] Ride each piece: kicker and big kicker, quarter and big quarter launch to a good height
- [ ] Coping grinds on the quarters (press the board, like any grind)
- [ ] Spine: transfer over it
- [ ] Stairs: the handrail and the hubba grind all the way down
- [ ] The wall piece: wall rides
- [ ] Drop a big piece half on a curb: does it float or poke through?
- [ ] 100 or more pieces: ______ FPS in the editor, ______ FPS skating the park
- [ ] Leave the editor (SKATE), close the app fully, open it again: your park is still there

## 11. The trick stick scheme

Settings → Controls → Trick stick.

- [ ] The stick feels right: pull back, then flick
- [ ] 360 flips and varials
- [ ] A flick that curves a little is still a flick
- [ ] Drag hard left / right on the steering pad in the air to spin. The spin starts at the right point
- [ ] Grinds and grabs by direction aren't too fiddly
- [ ] The Switch button above the stick is easy to tap

## 12. With a game controller (if you have one)

- [ ] After a flick the right stick springs back. That shouldn't start another trick or a late flick
- [ ] Pushing the stick up: the feet don't jump to the nollie spots
- [ ] A shove-it swing that springs back before reaching the side: does it do nothing? (expected)
- [ ] A controller for player 2 in a 2-player challenge

## 13. Languages (version 0.18 and later)

Settings → Language: English, עברית (Hebrew), РУССКИЙ (Russian). Not in 0.17.

- [ ] A phone set to Hebrew or Russian starts the game in that language (before you pick one in Settings)
- [ ] Hebrew and Russian letters show up at all (not as empty boxes)
- [ ] Hebrew reads right to left, and the English trick names and numbers inside it read the right way round
- [ ] The help screen, the trick list and the Skater screen fit in both languages (Russian words are long)
- [ ] The challenge messages read naturally (Hebrew: nothing should sound like it's only for boys or only for girls)
- [ ] Anything that's still in English and shouldn't be: ______________________

## 14. Learn to skate (version 0.19 and later)

Menu → Learn to skate. Not in 0.18.

- [ ] Lesson 1 starts straight away, with the coach on the line and you beside it
- [ ] The ghost thumb on the trick board: copying it does the move (ollie, kickflip, heelflip, shove-it, manual, grab, 50-50)
- [ ] With tilt steering: the push tap on the left, and the tilted phone for the 180
- [ ] WATCH AGAIN, TRY IT and SKIP are easy to tap and don't get in the way
- [ ] The grab lesson's kicker and the grind lesson's rail: easy enough to reach and hit
- [ ] After the last lesson, a tap takes you back to skating; the menu then says DONE
- [ ] Lessons that felt too hard or too easy: ______________________

## 15. Higher ollies, faster pushing, video, mini map (version 0.22 and later)

- [ ] Resting a thumb on the board's tail (or holding the stick back) fills the POP meter over the trick line
- [ ] A full POP meter ollies clearly higher (about knee height, 1 m); a quick ollie is the same as before
- [ ] Holding the tail to charge doesn't start a manual or a trick by itself
- [ ] Holding push up: after a second the skater pushes quicker and gets past 23 km/h, to about 32 km/h
- [ ] REC: Android asks to record; after yes the button turns red with a running time
- [ ] REC again: SAVING, then "Video saved"; the video is in the gallery under Movies / Flick City, with the game's sound in step
- [ ] Saying no to Android's question: "Not recording", and nothing else happens
- [ ] Going home while recording stops and saves it (nothing outside the game in the video)
- [ ] The mini map: the arrow points the way you're going, the map turns with the camera, spots show as dots
- [ ] The mini map on each map (Flick City, World Spots, MACBA, World Parks) shows the streets and ramps you're near
- [ ] The mini map doesn't cover the trick board or slow the game (Show FPS)

## 16. Real skate sounds (version 0.23 and later)

- [ ] Rolling sounds like wheels on concrete: soft and smooth when slow, rougher and louder when fast, with no clicks or pulsing as it loops
- [ ] Each ollie's pop sounds a little different; none sounds like it's in a room
- [ ] Landings thump, and big drops land louder and deeper than flat ollies
- [ ] Landing a grind on a rail clanks, then grinds with a metal scrape; a ledge or curb scrapes like concrete
- [ ] Board slides sound smoother than grinds
- [ ] Powerslides scrape and the rolling drops out while sliding
- [ ] Bails sound like a crash with the board clattering
- [ ] Each push makes a short sneaker scrape on the ground, different each time (0.24)
- [ ] A flick makes a quick scratch of the shoe on the griptape, not louder than the pop (0.24)
- [ ] The rival in a challenge sounds the same, quieter with distance
- [ ] Note any sound that's too loud, too quiet, or cuts off

## 17. Replay (version 0.28 and later)

- [ ] Skate for a while, land a trick, press REPLAY (top right, next to REC): the last seconds play again, the game is paused behind it
- [ ] The board's sounds play along in step (pops, landings, rolling); at ½× and ¼× they're lower and slower
- [ ] Drag along the time bar: the skater moves with your finger; the white ticks are pops, the red ones bails
- [ ] The frame buttons step one frame; holding one creeps along slowly
- [ ] Each camera: GAME CAM looks like what you saw, FILMER rides low beside you with the fisheye, ORBIT turns when you drag and zooms when you pinch, TRIPOD stays put, turns to follow, moves when you drag and zooms when you pinch
- [ ] A bail in the replay: the ragdoll falls as it did
- [ ] Tap the picture: the controls hide; tap again: they're back
- [ ] SET START and SET END (or drag the white handles) trim the clip; playing loops round it
- [ ] SAVE VIDEO: Android asks to record, then the clip plays with nothing on screen and stops by itself; "Video saved", and the video in Movies / Flick City is just the clip, with sound
- [ ] SAVE VIDEO while REC is already on says to stop REC first
- [ ] BACK goes back to skating (or to the menu if you came from Menu → Replay), and riding on works
- [ ] After a S.K.A.T.E. game against the computer, the rival is still in the replay and looks right
- [ ] The game doesn't slow down while skating for a long time (Show FPS) and doesn't get slower to open the replay

## 18. The photographic look, the push and standing (after 0.28)

- [ ] FPS on High in Flick City compared with 0.28 on the same street: ______ vs ______ (the haze adds a little to every pixel)
- [ ] Settings → Graphics → Low still runs well: ______ FPS, and the haze is still there
- [ ] The picture isn't too dark or dull on the phone's screen (if it is: `PostFX` exposure -0.3 → -0.15, or saturation 0 → +4)
- [ ] The far city fades into a soft haze, and nothing pops in or out at the edge of the view
- [ ] Clouds look lit (bright toward the sun, grey in their shade), not painted on
- [ ] A push from a standstill surges forward (slow, then quick, then easing off), not a steady slide
- [ ] Pushing at speed: the body leans into it and the heel kicks up behind; slow pushes hardly lift the heel
- [ ] Braking or a powerslide: the body carries on a little over the board, and it doesn't look wobbly
- [ ] Stopped: after about a second the foot comes down, the weight goes onto it and the board rolls a little under
      the other foot. Check as a real person, as your own skater, goofy and when the stop is mongo
- [ ] The replay shows the new push and standing the same as the game

## 19. Motion capture, the new people and the city (0.29)

- [ ] FPS in Flick City on High and Low compared with 0.28, looking toward the hills: ______ vs ______
- [ ] The APK installs over 0.28 and its size is reasonable: ______ MB
- [ ] Pushing and riding along look like a real skater (the recorded motion), for a real person and your own skater,
      regular and goofy, and fade smoothly into ollies, grinds and manuals and back
- [ ] A new player starts in the track jacket and cap; an old save keeps its skater
- [ ] The five new people (blue tee, grey hoodie, track jacket, denim jacket, green tee) look right in the menu, riding
      and in a bail; their faces are sharp up close
- [ ] The hills and woods behind the city fade into the haze, with no seam or flicker at the wall
- [ ] Gardens, hedges and street trees: you can't get stuck in a hedge, and riding into one stops you like a wall
- [ ] Wear on the ground (oil, cracks, skid marks, scuffs, sand, leaves) doesn't flicker or shimmer as you ride over it
- [ ] The park editor still works and its pieces have no stray marks

## 20. Cars, street clutter and rooms behind the windows (0.30)

- [ ] FPS in Flick City on High compared with 0.29 on the same street, looking along a row of shops: ______ vs ______
- [ ] Settings → Graphics → Low: windows are plain glass again and FPS is fine: ______
- [ ] Rooms behind the windows shift as you ride past, don't flicker or swim, and fade out with distance
- [ ] No white or black triangles in house and stone-building windows any more
- [ ] Parked cars look right from every side (wheels on the ground, lamps in place), and riding into one stops you
- [ ] Dumpsters, bins, cabinets, racks and mailboxes are solid; bags, boxes, cones and signs don't snag the board
- [ ] Fire escapes, air conditioners and hanging shop signs don't block a line you used to skate
- [ ] The park editor still works and its pieces have no stray clutter

## 21. Wear, parked cars and clutter on the other maps (0.31)

- [ ] FPS on World Streets on High compared with 0.30, at Place de la République and at Brooklyn Banks: ______ vs ______
- [ ] FPS round MACBA compared with 0.30: ______ vs ______
- [ ] Wear at the spots in World Spots, MACBA, World Parks and World Streets doesn't flicker as you ride over it
- [ ] No marks float in the air, hang off a ledge or lie on a roof (look at Southbank's undercroft and Kulturforum's slope)
- [ ] No parked car or clutter sits in a line you used to skate at any spot
- [ ] Parked cars face the right way (left-hand traffic in London and Osaka) and none sits in a junction or a wall
- [ ] Cars, cabinets, bins, racks and mailboxes are solid; bags and boxes don't snag the board

## 22. Trick motion capture (0.32)

- [ ] FPS compared with 0.31 while doing tricks: ______ vs ______
- [ ] Ollies and flips: the rider crouches and leans out over the board winding up, springs up, tucks the knees at
      the top, reaches down and soaks the landing up
- [ ] The feet stay on the board (or come back to it, flipping) through every trick
- [ ] Nollies and nollie flips look right, popped off the nose
- [ ] Drops and big landings: the knees bend deep, no landing on straight legs
- [ ] The arms and head look as they did in 0.31; no hand comes up by the head
- [ ] Goofy and switch, your own skater and every real person, in tricks
- [ ] Grinds, manuals, grabs and body flips look as they did in 0.31, and tricks fade into and out of them smoothly
- [ ] The replay shows the same trick motion

## 23. Grind and manual motion capture, upright jumps, feet (0.33)

- [ ] FPS compared with 0.32 while grinding and manualling: ______ vs ______
- [ ] 50-50, 5-0 and boardslide from the low camera: the rider lands on the rail, soaks it up and holds steady, the back
      upright and the hips over the board, no rocking or bending far over
- [ ] Nosegrind, crooked, smith, feeble, willy and the slides look right too, and changing grind mid-rail is smooth
- [ ] Manuals and nose manuals: balanced over the back (front) wheels, not leaning way back
- [ ] The knees bend over the toes in grinds, manuals and tricks, never out over the heels
- [ ] Ollies and flips from the low camera: upright over the board, not folded over the toes or sitting off the heels
- [ ] Setting up an ollie the front foot is across the board, and it drags up it at an angle, not along it
- [ ] Pushing: the pushing foot lifts heel first and swings back toes down a little; it never twists round in the air
- [ ] The arms and head look as they did in 0.32
- [ ] Goofy and switch, your own skater and every real person, in grinds, manuals and tricks; the replay

## 24. Help, challenge clock, Shanghai's tower, 360s (0.34)

- [ ] The help screen (Menu → How to play) has a PARK EDITOR entry, in English, Hebrew and Russian, and every column
      still fits on the screen
- [ ] In a challenge, with Trick Mode on, the clock counts down at its normal pace while time is slowed (20 seconds a
      go in S.K.A.T.E. feels like 20 seconds), and it stops while the menu is open
- [ ] World Spots: from the Rio spots (and Paris, Tel Aviv, SF's waterfront) Shanghai's TV tower isn't in the sky;
      from the Bund and the Lujiazui ring it is
- [ ] Riding between Shanghai and the next city along, the tower never appears or vanishes while you're looking at it
- [ ] Rest your thumb on the tail until the POP meter is full, pop, and hold the turn the whole way: a 360 off flat
      ground (BS and FS), landed clean or a little sketchy
- [ ] A quick ollie with the turn held is still about a 180, as before, and spins don't feel twitchier
- [ ] In S.K.A.T.E., set a 360: the computer can copy it (it charges its pop first)

## 25. No comply, darkslide, primo (0.35)

- [ ] **No comply**: rolling slowly, hold the brake (left thumb down) and pull the stick back: the front foot steps
      off onto the ground beside the board instead of powersliding. Flick up: the tail pops the board up against the
      front leg, the foot steps back on, and it's called "No Comply"
- [ ] The same with the trick board: brake with your thumb on the tail, then swipe straight up
- [ ] An ollie without the brake is still an ollie; braking hard at speed without the stick back still powerslides
- [ ] **Darkslide**: boardslide a rail (or a lipslide), let the stick go, then push toward the rail again: the board
      rolls over onto its edge and slides upside down, called "Darkslide". Again turns it back into a boardslide.
      With the trick board: press the middle again
- [ ] Come onto a rail sideways half way through a kickflip or heelflip: you land in a darkslide instead of bailing
      (a shove-it, or a flip coming on straight, still bails)
- [ ] **Primo**: rolling along, hold the stick halfway left or right (not all the way): after a moment the board tips
      up onto that edge and slides with a scraping sound, slowing down. Let go and it drops back onto its wheels and
      scores "Primo". A quick nudge to the side does nothing
- [ ] With the trick board: tap an edge, then hold it
- [ ] Out of a primo, pull back and flick up: an ollie, not a 360 shove-it
- [ ] Riding fakie or switch, the primo tips toward the side you held (as you see it on the screen)
- [ ] The trick board (bottom right) is a dark board you can see clearly on light ground (Venice, the skatepark), not
      just an outline
- [ ] The Trick list (Menu → Trick list) shows No Comply under the flip tricks, and Darkslide and Primo under slides
      and manuals; the help screen mentions all three, in English, Hebrew and Russian

## 26. The balance meter (0.37) and its setting (0.38)

- [ ] Start a manual: a small upright level appears to the right of the rider, a white bubble in it drifting up and
      down. Its bottom end is red (a nose manual: its top end)
- [ ] Push the left thumb up and down (or tilt the phone forward and back, with tilt steering): the bubble follows,
      and you can keep it in the middle for a long manual. The bubble turns gold, then red, as it nears an end
- [ ] Let it drift down to the red end: you slam ("Went over the back"). Let it drift up to the other end: the front
      wheels just come down and you roll on, and holding your thumb on the tail doesn't start the manual again until
      you lift it and hold again
- [ ] On a rail, a level lies across above the rider's head. Steer left and right (tilt the phone, or the left thumb)
      to keep the bubble in the middle; at either end you fall off that side ("Lost your balance on the rail")
- [ ] A short grind or manual (a second or two) holds with no help; a 50-50 lasts about 3 seconds on its own, a
      bluntslide or darkslide less
- [ ] In a manual, pulling the left thumb down leans back and doesn't brake
- [ ] Is it fun, too easy or too hard? Say which, for manuals and for grinds
- [ ] The rival in S.K.A.T.E. and the coach in Learn to skate never wobble off; a friend playing on your phone does
      have to balance
- [ ] Settings → Balance (0.38): Easy, Normal and Hard feel different, and the one you'd keep is ______.
      Off: no level, and manuals and grinds last as long as you hold them. The setting is still there after
      closing and reopening the game

## 27. Left-handed (0.39)

- [ ] Settings → Left-handed → ON. With the trick board: the board is bottom left, nose up, with SWITCH beside its
      nose on the right; the steering hint is bottom right
- [ ] Steer, push and brake with your right thumb; ollie, flip, manual, primo and grind with your left on the board.
      Nothing on the right side does a trick, nothing on the left side steers
- [ ] With tilt steering: tapping the right side pushes
- [ ] Controls → trick stick: the stick is bottom left with SWITCH just above it, the steering pad bottom right
- [ ] The board on the left doesn't cover the score, the speed or the lesson buttons (Learn to skate), and SWITCH
      doesn't get pressed by accident
- [ ] Learn to skate, Push and 180: the words say your right thumb and the ghost thumb shows on the right
- [ ] Help: a note at the top says the sides are swapped
- [ ] Settings still fits on the screen with tilt steering (13 rows now)
- [ ] Turn it OFF again: everything is back where it was
- [ ] Is it comfortable? Anything you'd still want moved? ______

## 28. DROP, the balance lesson, kickers launching (0.40)

- [ ] Free ride: a DROP button top right. Tap it while rolling: a kicker appears a few metres ahead, in line with
      you, and "KICKER · DROP AGAIN TO CHANGE IT"
- [ ] Tap again quickly: flat rail, ledge, manual pad, big kicker, then "Removed". Each one is skateable (kickers
      launch you, the rail and ledge grind, the pad manuals)
- [ ] Drop a few along the street: the fifth takes the first one's place. A new spot clears them
- [ ] Near a wall, a car or on a slope: "No room here" (or it goes a little further on)
- [ ] In a lesson or a challenge there's no DROP button
- [ ] Learn to skate, lesson 10 Balance: the coach manuals with the level beside them and the ghost thumb leaning up
      and down. On your go, in a manual, the ghost thumb shows which way to lean; hold 5 seconds and it's passed
- [ ] Roll up a kicker fast without an ollie: you fly off the lip (before, you rolled down the back). Slowly, you
      still roll over it
- [ ] Ollie or kickflip as you reach the lip, and a moment late: it still pops, high
- [ ] Fast up a bank or a funbox: a small hop off the top edge. Quarter pipes and spines the same as before
- [ ] Is DROP useful? Other pieces you'd want in it? ______

## 29. The big quarter bail fixed (0.41)

- [ ] The big quarter pipe, up it at medium speed so you only just get air over the coping: you turn round and ride
      back down (before: you stood up on the deck's edge, then fell back in, "Landed crooked")

## Already known (no need to report)

- Nothing at the moment.

## Notes

