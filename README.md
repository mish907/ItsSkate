# Flick City

An open-world skateboarding game for Android, made with **Unity 6**, that plays
and looks like the console skate games: tricks you **draw on a board on the
screen** from its tail or nose while you **tilt the phone to steer** (or a trick
stick you pull back and flick), physics-based riding, a low board cam with a wide, slightly fisheye
lens, a sunny city under a cloudy blue sky, a bare HUD with the trick line low
in the middle, and ragdoll bails. Skate as a real person, in Flick City or in
**World Spots**, a second map of famous street spots from San Francisco, LA,
Barcelona, London, the East Coast, Israel, Paris, Rio de Janeiro and Shanghai.
The streets look like real ones:
photo-scanned asphalt, paving, concrete and brick, buildings with window
facades over shopfronts, trees, street lamps, traffic lights and parked cars.
Play **challenges** against a computer rival or a friend on the same phone (a
game of S.K.A.T.E., 1-Up, score attack) and tick off **spot goals**. New to it?
**Learn to skate** shows you each of the basics, then has you do it. A menu
opens the game and pauses it.

Everything is our own (the code, the cities, the code-built skater and the name),
except the nine real people, who are
**Microsoft Rocketbox** avatars (MIT licence, see
`Assets/Game/Resources/Skaters/ROCKETBOX_LICENSE.txt`), the photo surfaces,
which are **ambientCG** materials (CC0, public domain, see
`Assets/Game/Resources/Surfaces/AMBIENTCG.txt`), and the skate sounds and each map's background sound, which are
cut from real recordings on **Freesound** (CC0, public domain, see
`Tools/sounds/CREDITS.md`). The MACBA Barcelona and World Streets maps' streets and buildings, and the
World Parks map's park outlines, are **OpenStreetMap** data, © OpenStreetMap contributors, under the Open Database License (ODbL,
https://www.openstreetmap.org/copyright); the game credits it in the menu while those maps are on. No content from EA's
*Skate* games or any other game is used. The real-world spots are built from
memory of their layout, without their artworks. "Flick City" is a working title,
so rename it if you like (see `ProjectSetup.cs`).

## What's in it

- **Learn to skate** (Menu → Career → How to → Learn to skate): ten lessons, from pushing to a
  50-50 grind and balancing: push, ollie, kickflip, heelflip, pop shove-it, manual, grab (off a
  big kicker), 180, 50-50 (on a long rail), and balance (a 5 second manual, keeping
  the level's bubble in the middle; the ghost thumb shows which way to lean). In each one a coach (one of the
  real people, riding your stance) first **shows** the move in slow motion while
  a ghost thumb draws it on **your own controls**: on the trick board where your
  thumb goes, on the trick stick, or on the left pad (a tilting phone for tilt
  steering). Then it's **your go**, with the ghost looping faintly, until you
  land it and roll away (the combo banks). Not it? It says what you did instead
  ("That was Kickflip"), and puts you back on the start line. **TRY IT** skips
  the demo, **WATCH AGAIN** shows it again, **SKIP** goes to the next lesson,
  **RESET** puts you back on the line. The text says how to do it on whichever
  controls you use (board, tilt, stick or PC keys). Lessons done are saved; the
  How to page shows how many (5 / 9) and the lessons page marks them DONE. Played on
  the flat stretch of Main Street where the challenges are.
- **Games** (Menu → Career → Games, or Free ride → Games), against the **computer** (a rival who is
  one of the real people, Easy, Medium or Hard) or **2 players** passing the
  phone:
  - **Game of S.K.A.T.E.**: one sets a flatground trick, the other has to land
    the same one (same stance, same spin, same grab, same manual) or take a
    letter. Miss your own set and the other one sets. No grinds, drops or
    powerslides, and no trick twice. Spell S.K.A.T.E. and you lose; on the last
    letter you get two tries. 20 seconds a go.
  - **1-Up**: one combo each, in turn; beat the last one or take a letter.
    O.U.T. and you're out. 30 seconds a go.
  - **Score attack**: two minutes at the spot you're at; beat the rival's
    score, or your friend's run.

  S.K.A.T.E. and 1-Up are played on a flat stretch of Main Street; whoever is
  waiting stands to the side and the camera follows whoever is skating. A panel
  at the top shows both names, the letters and what to do. The computer pushes,
  pops, spins, grabs and manuals with the same controls you have, copies what
  you set, and misses more often on Easy and on harder tricks.
- **Spot goals**: 59 goals at the spots of both maps ("Kickflip down the
  7-stair", "Boardslide the Hubba", "Ollie the Carlsbad gap", "Bomb the hill at
  40 km/h", "Manual the whole manual pad", "Bank a 10,000 point combo here").
  Menu → Career → Challenges lists them by spot (with **Skate here**), the
  spot's banner says how many you've done, and they're saved on the phone.
- **Career** (Menu → Career): your **name** (typed with the phone's keyboard), your **rank** and XP with a bar to
  the next one, and your bests (combo, longest grind, longest manual). XP comes from lessons (150 each), spot goals
  on every map (100 each) and games won against the computer (150 / 300 / 600 for Easy / Medium / Hard); what you
  did before 0.36 counts. Ranks: Rookie, Local, Am, Sponsored, Pro, Legend, with a "Rank up!" when you reach one.
  With 2 players, player 1 goes by your name.
- **More to skate at every spot**: two or three extra pieces round each spot of every map (119 in all): ledges,
  benches, rails, manual pads, kickers and funboxes on the street maps, quarter pipes, banks and spines in World
  Parks. They stand on clear, flat paving behind or beside where you start, out of the streets, the spot's own line
  and its goals, with room to ride in and out.
- **Park editor** (Menu → Free ride → Park editor): build your own spot anywhere on the map
  and skate it. 18 pieces at real sizes: kicker, big kicker, quarter pipe, big
  quarter, spine, bank, funbox, ledge, tall ledge, bench, manual pad, flat
  rail, long rail, stairs with a handrail, stairs with a hubba, a wall for
  wall rides, and the quarter pipe bent round a 90° corner or a 180° round
  end. Rails, ledges and copings are grindable (round a curved coping too). A free camera looks down
  on a gold cursor where new pieces go; pick a piece and drag it, turn it,
  raise or sink it, copy it, delete it, and UNDO any of it. **SNAP** keeps
  pieces on a 25 cm grid and 15° turns. Pieces sit on whatever is under them,
  so you can drag a ledge onto a platform. **SKATE** drops you at the cursor.
  Each map keeps its own park (up to 150 pieces), saved on the phone.
- **Menu**: the title screen when the game starts and the pause menu after
  (**MENU** button, `Esc`, controller Start), by categories: Skate / Resume, Replay, **Career** (your name, rank
  and bests; **Challenges**: the spot goals; **Games**; **How to**: Learn to skate, the trick list, How to play),
  **Free ride** (Skate, **Map**: a tab per map along the top, and every spot of the map below in cards grouped by
  city or park, tap one to start there; **Games**; **Park editor**), **Skater**, **Music**, **Settings** (graphics,
  camera, **Sound**: a volume each for all sound, the skateboard, the city and the music, controls, **Left-handed**: the tricks on
  the left and steering on the right, **Balance**: off, easy, normal or hard for manuals and grinds, **Show FPS**: a
  frame-rate readout under the speed for testing, white / gold / red for smooth / dropping / slow, and
  **Language**), Quit. The camera circles the skater behind it. Every page but the main one has a gold **BACK**
  button at the bottom left, one level up.
- **Music** (Menu → Music): **My music** plays your own songs (MP3, OGG, WAV) from a folder with songs in it under
  the phone's Music or Download folder (a computer's Music or Downloads), or all of them, in order or shuffled, with
  play / pause, next, previous and its own volume; the song's name shows under the score when it starts, and it's
  heard in recordings. **Spotify** or **YouTube Music**: the menu opens the app (the web player on a computer) to
  pick a playlist, and it keeps playing alongside the game; play / pause, next and previous send the media keys.
- **Languages**: English, Hebrew and Russian (Settings → Language; until you pick one, the game follows the
  phone's language). Everything you read is translated: the menu, the help, the trick list, the Skater screen,
  the park editor, challenges, goals and bails. Trick, grind and grab names, spots and people's names stay in
  English, the way skaters say them. Hebrew reads right to left, with the English trick names inside it the right
  way round.
- **Trick list** (Menu → Career → How to): every move with a picture of how to do it on
  the trick stick, like a game guide: a ring, a dot where your thumb starts and
  a gold arrow where it goes (or a big dot to hold the stick at). Tabs for flip
  tricks, shove-it + flip, nollie and late tricks, grabs, grinds and wall rides,
  and slides and manuals.
- **World Spots**: a second map, one famous spot per block on a 6 × 4 grid,
  with the waterfront along the north edge:
  - San Francisco: **EMB** (the brick plaza, its steps and the fountain of
    concrete tubes), **Pier 7** ledges, **Hubba Hideout** (its two six-stair
    sets with a concrete hubba down each side), **Wallenberg 4** (the four
    tiers, about 1.34 m down over 5 m, the stairway beside them and the parking
    lot).
  - Los Angeles: **Hollywood High 16** with its rail, **El Toro 20**, the
    **Carlsbad gap**.
  - **MACBA** (Barcelona: the long granite ledge, the five stair, the big
    three, slanted banks, a bump to bar) and the **Southbank undercroft**
    (London: the mushroom-headed columns, the little banks, the wooden ledge,
    flat ground, graffiti).
  - **Love Park** (Philadelphia) and the **Brooklyn Banks** (NYC).
  - Israel: the **Tel Aviv Museum of Art** plaza, **Rabin Square**, the **Tel
    Aviv Port** boardwalk's wooden dunes, **Safra Square** (Jerusalem stone and
    palms) and the **Hayarkon** skatepark.
  - Paris: **Place de la République** (the open square, the monument's steps,
    long low wooden benches, lamps, the café pavilion), the **Trocadéro**
    esplanade (smooth stone slabs, the wide steps down to the fountain basin)
    and **Le Dôme** at the Palais de Tokyo (the sixteen stair with its hubbas,
    the double set of three, manual pads, the big statue, the basin, between
    the colonnades).
  - Rio de Janeiro: **Praça XV** (the old imperial square, a three-stair
    terrace, benches, palms), **Praça Mauá** (reflecting pools with grindable
    rims, the white museum under its roof of fins) and the **Copacabana**
    promenade in its black and white wave mosaic, with the beach wall.
  - Shanghai: **the Bund** (the raised riverside promenade, its stairs with
    handrails, the river wall, the old customs house; the far bank's towers
    across the water) and the **Lujiazui** ring footbridge high over the
    crossroads among the towers, with stairs down from it.
- **MACBA Barcelona** (Menu → Free ride → Map): a third map, one real place at its real size: the Museu d'Art Contemporani
  and the Plaça dels Àngels in Barcelona's Raval, with about 250 × 280 m of the real streets around them. Every
  street, square, tree and building outline and height comes from **OpenStreetMap**, so the Convent dels Àngels,
  the CCCB, Carrer de Montalegre and the rest stand where they really are. The skate spot is built on OpenStreetMap's
  outline of the museum's forecourt: the **long ledge** along its front (52 m, rising from 0.6 m at the south-west
  end to 1 m at the north-east end, as the square falls away), the **big three** off the south-west end, the glass
  front with its white fins and the curved white tower. Heights were read off photos of the plaza, so they are
  close, not measured. The square is the one skaters know, before the 2025 extension works fenced off its east side.
- **World Parks** (Menu → Free ride → Map): three famous concrete parks by the sea, each at real size and with north up, on one
  promenade: **Venice Beach** (Los Angeles: the 9-foot clover bowl, the snake run from its 3-foot basin to the 7-foot
  kidney, the street section's ledges and rail), **Bondi** (Sydney: the tiled pool, 3 m at the deep end and 1.5 m at
  the shallow end, and the street bowl beside it) and the **Bowl du Prado** (Marseille: the clover of three bowls,
  the two half pipes either side of a spine, the east bowls, all painted pool blue). The paving is each park's
  OpenStreetMap outline. The bowls aren't in OpenStreetMap: their coping lines were traced off aerial photos and
  their depths come from what the parks and skaters publish, so the shapes are close; the curves inside are made by
  the game from the coping line (pool coping and a band of tile where the real ones have them), and every coping is
  one long grind round the bowl.
- **World Streets** (Menu → Free ride → Map): nine famous street spots, each at real size among its own real streets and
  buildings, north up, side by side in two rows: the **Place de la République** (Paris: the monument's stone rim round its ring
  of water, the seven steps down from the trees at the south-east end, the open square), **Dizengoff Square** (Tel
  Aviv: Agam's Fire and Water fountain and its round rim), **Sankaku Koen**, Triangle Park (Osaka's Amerikamura: the
  low stage four steps up all round, the trees in round planters, the police box) and **Freedom Plaza**, "Pulaski"
  (Washington DC: the raised plaza with L'Enfant's plan inlaid in it, its ledges, the fountain block, the planters),
  the **Southbank Undercroft** (London: the covered space under the Queen Elizabeth Hall, its pillars, banks up to
  the walls, blocks and the raised level at the back, open to the river walk) and the **Brooklyn Banks** (New York:
  the red brick big banks under the bridge ramp, and the stair set with its handrail between two banks inside the
  loop ramp, with the bridge's decks and columns overhead); behind them the **Kulturforum** (Berlin: the Piazzetta,
  the granite plaza sloping down from the museums' forecourt, a bank off its low side onto a terrace, steps with a
  handrail down to the street), **"Stalin"** at Letná (Prague: the granite plaza where Stalin's monument stood, its
  low granite benches and planters, the old plinth and the Metronome) and the **Plaza de la República** (Mexico City:
  the Monumento a la Revolución, its piers, arches and dome as OpenStreetMap maps them, so you can ride under it, on a
  granite base with ledges, and the plaza's raised gardens and planters).
  Streets, squares, lawns, water, trees and every building come from **OpenStreetMap** (`Tools/osm2streets.py`); the
  obstacles stand on OpenStreetMap's outlines of them, and their heights were read off photos, so they are close, not
  measured. The Undercroft and the Brooklyn Banks are under a building and a bridge, out of sight of aerial photos:
  OpenStreetMap gives their outlines, and where the banks, steps and blocks stand inside them was read off photos.
- **Open city**: a 4 × 4 grid of blocks with streets, curbs and benches
  everywhere. Plus a **skatepark** (vert ramp, quarter pipes, funbox, rails,
  kickers), a **plaza** (7-stair set, handrails, hubba ledge, drop ledges), a
  **school** (stairs with a centre rail, planter gap, picnic tables), a
  **ditch**, a **parking lot** with a loading dock, a **warehouse** dock, a
  **park**, and a long **hill** up to a hilltop deck.
- **Trick board and tilt steering** (the phone's default; Settings → Controls):
  a skateboard drawn bottom right, nose up. Put your thumb where your foot
  would go (the tail to pop, the nose for a nollie, an edge for a 360) and
  swipe the move from there; tap then hold the tail for a manual, hold part of
  it in the air to grab, press it at a rail to grind. Tilt the phone like a
  wheel to steer, and tip it forward to crouch (pumps ramps) or back to brake;
  the left thumb pushes and brakes too. The moves are the trick stick's, drawn
  on the board.
- **Trick Mode** (Settings → Trick mode: off, low, high): time slows down
  while your thumb is on the board in the air, or drawing a move on it, so
  there's time to draw it.
- **Session markers**: **MARK** drops a spot where you're rolling, **BACK**
  takes you straight back to it (keys 1 and 2).
- **DROP** (top right, free ride; key 4): a kicker a few metres ahead of you,
  along the way you're rolling. Tap it again within a few seconds and it
  becomes a flat rail, a ledge, a manual pad, a big kicker, and then it's gone.
  Up to four stay out (a fifth takes the oldest's place) until you change spot
  or map, or start a lesson or challenge. It needs flat open ground: "No room
  here" otherwise.
- **Higher ollies**: hold the tail down a moment before you flick (a thumb
  resting on the board's tail, or the stick held pulled back; the nose for a
  nollie). A **POP** meter fills over the trick line; held about a second it's
  full and the board pops about 1 m instead of 0.55 m. A quick ollie is as
  before.
- **Faster pushing**: keep holding push (the left thumb up, `W`). After a second
  the pushes come quicker and harder, carrying you on past the usual 23 km/h up
  to about 32 km/h over the next three seconds. Let go and it's ordinary
  pushing again.
- **Ambient sound**: under the skate sounds, each map has the sound of its place: city traffic in Flick City and
  World Spots, a busy pedestrian street on MACBA and World Streets, waves and a beach crowd in World Parks (long loops
  cut from CC0 recordings; crossfades when you change map; Settings → Sound → City sets how loud it is).
- **Video recording**: **REC** (top right) records the game, with its sound, on
  the phone. Android asks each time whether the game may record the screen;
  press REC again (it shows the time) to stop, and the video goes into the
  gallery under **Movies / Flick City**. Leaving the game stops it, so only the
  game is recorded. On a PC it only says it's a phone feature.
- **Replay**: **REPLAY** (top right, next to REC; key 3; or Menu → Replay) shows
  the last 30 seconds again, with the game paused behind it. Drag the time bar
  to move through it (white ticks are pops, red ones bails), play and pause, step
  a frame at a time (hold to creep), and play it at 1×, ½×, ¼× or 2×. Four
  cameras: **Game cam** (what you saw), **Filmer** (a low fisheye riding
  alongside), **Orbit** (drag to turn round the skater, pinch to zoom) and
  **Tripod** (stays put and turns to follow; drag to move it, pinch to zoom the
  lens). The board's sounds play along, slowed in slow motion. **Set start** /
  **Set end** (or drag the white handles) trim the clip, and **Save video** plays
  it through with nothing on screen while the video recorder saves it to the
  gallery, so a trick can be saved after it's landed. Tap the picture to hide the
  controls. Rivals and the coach are in it too, also after they've gone; a menu
  in between is a cut, and a new map, look or park edit starts it afresh.
- **Mini map**: a round map under the top right buttons, turned so where the
  camera looks is up: you're the gold arrow in the middle, the map's spots are
  gold dots, N marks north. It's a picture of the whole map from above, taken
  when the map loads (and when the park editor closes). Settings → Mini map
  turns it off.
- **Trick stick**: ollie, kickflip, heelflip, double, triple and quad flips,
  shove-its and 360 shove-its, varial flips, hardflip, inward heelflip,
  impossible, 360 flip, laser flip, 360 hardflip, 360 inward heelflip, and
  nollie/fakie/switch versions. Tricks are built the way skaters name them, a
  shove-it plus a flip: swing round the edge for the shove-it part, then flick
  the flip (a 360 flip is a 360 backside shove-it, then a kickflip's flick). A
  snappy flick pops higher than a lazy one. It's forgiving with a thumb: flicks
  can land a little wide (a kickflip up-right or right) or clip the edge on the
  way across, curved swings stay swings, a pull-back that drifts a little isn't
  a shove-it, and lifting your thumb off at the end of a flick still counts.
- **Switch**: the round **Switch** button (a board inside two turning arrows) turns you round to ride with the other foot
  forward (tricks become Switch Kickflip and so on). Rolling fakie, it turns you
  to face the way you're going.
- **Late tricks**: once the board is caught, flick again in the air for a late
  kickflip, heelflip or impossible (toward the nose's side), a late **backfoot**
  kickflip or heelflip (toward the tail's corners), a late shove-it (swing
  round the tail), or any full trick.
- **Spins** (180, 360 ...), with proper names when combined with a flip
  (BS Flip, FS Heelflip, Bigspin, Bigspin Flip), and rolling fakie the
  **Half-Cab**, **Cab** and **Half-Cab Flip**. Held through a quick ollie a
  spin goes about 180°; charge the pop first (the POP meter) and it spins
  faster too: fully charged, with the turn held the whole way, it's a 360 off
  flat ground.
- **Body flips**: with a big air (a ramp, a drop), push forward for a
  **frontflip** or pull back for a **backflip** (left thumb up / down, W / S,
  the left stick, or tipping the phone); keep holding for a double or triple.
  Land anywhere but right way up and you slam.
- **Grinds and slides** on rails, ledges and curbs, only when you mean them:
  jump at it and **push the trick stick** in the air. No push, no grind (you
  land on a ledge, and coming down on a rail without one you hang up on it);
  jump off a grind and leave the stick and you're off it. Which way you push,
  read against the side the rail is on, picks the grind: down and toward the
  rail is the **5-0 (tail grind)**, up and toward it the **nosegrind**, toward it
  a 50-50, and feeble, crooked, smith, overcrook and willy the other ways;
  with the board turned sideways, boardslide, lipslide, tailslide, noseslide,
  bluntslide, nosebluntslide. Frontside/backside comes from the side you
  approached from. Hold another way mid-rail to change grind for extra combo
  points, or push the same way again for that grind's other version: smith
  becomes a **salad grind**, willy an **overwilly**, feeble a **suski**.
  The body follows **recorded grinds** (real skaters' 50-50, 5-0 and boardslide,
  tracked from video): it lands on the rail, soaks it up and holds steady, the
  back upright and the hips over the board; nose grinds play the 5-0 the other
  way round, and the slides the boardslide.
- **Wall rides**: going along a wall, jump and push the stick toward it, and
  the board goes up onto it. Real gravity: nothing holds you up but your speed,
  so you ride a curve up the wall and back down, and come off when it's too
  slow, pointing down or near the ground. Flick to pop off it with a trick.
- **29 grabs**: 8 plain ones by where you hold the stick (indy, melon, tail,
  nose, mute, method, crail, stalefish), and 21 tweaks of them: holding one,
  slide toward the nose, the tail or across. Nosebone, tailbone and tuck knee
  (and the mute and stale versions), BS tweak, stiffy, double grab, christ
  air, coffin, cross bone, rocket air, no-foot air and the FS/BS shifty nose
  and tail grabs. The **Trick list** shows each one.
- **Manuals** and nose manuals (hold the stick half way, or land with it held
  back or up, however far; flick from there for a trick out of it), the body
  following a **recorded manual** (a nose manual plays it the other way round), and
  **powerslides** (brake at speed).
- **Physics**, at real-life scale: real gravity, an ollie gets the wheels
  about half a metre up (0.6–0.7 s in the air; about 1 m with the tail held
  first), pushing tops out about 23 km/h (held push about 32 km/h; hills take
  you faster), and flip tricks turn over in a third of a
  second or so. Carving builds up: at full lean the trucks turn the board
  round a circle of about 2 m, wider the faster you go, as far as the wheels
  can grip; at walking pace the rider pivots it round instead. Pump a ramp's
  curve for speed. Spins wind up (a charged pop's up to 30% faster); a gentle
  steer in the air doesn't spin you, and when you're not spinning the rider
  lines the board up for the landing.
  A board a little off straightens as it lands, a bit more is sketchy (you
  wobble and lose speed), and only coming down well sideways is a slam. Grind
  friction depends on the grind and the surface (metal rails are fast).
- **A real-looking city**: every surface is a photo-scanned material at its real
  size (sun-bleached cracked asphalt with the road paint on its grain, square
  sidewalk slabs, smooth skatepark concrete, red brick, granite, marble, Jerusalem
  stone, weathered planks, bark, brushed metal, corrugated steel, grass, roof
  tiles), with normal maps and ambient occlusion, and the ground hides its
  repeats. Office buildings have photo facades (brick and concrete window grids,
  glass curtain walls) that line up with their floors and corners, over a ground
  floor of shopfronts (windows, doors, signs, awnings) or a glass lobby, with a
  cornice, rooftop machinery and old water tanks; plaster and stone buildings
  have framed windows with sills; houses have windows, shutters, front doors and
  chimneys. Behind every window there's a room that shifts as you ride past
  (shops with shelves, cafes and clothes rails, homes with furniture and
  curtains, offices with desks and blinds, lobbies), drawn by the shader on
  High graphics. Brick buildings have iron fire escapes, window air conditioners
  and drainpipes, shops hang signs over the pavement, and roofs have vents,
  satellite dishes and aerials. Trees and palms have bark trunks and branches and leaves that let the
  sun through and sway. The streets have lamp posts with arms over the road,
  traffic signals and street signs at every corner, stop lines, manhole covers,
  drains, hydrants, bins, parking meters, newspaper boxes, bus shelters, and
  parked sedans, hatchbacks, SUVs and vans with rounded bodies, glass, lamps,
  plates and alloy wheels. Alleys have dumpsters, trash bags, cardboard and
  pallets; houses put out wheelie bins; the sidewalks have utility cabinets,
  bike racks, mailboxes and sign posts; shops put out sidewalk signs; and now
  and then a lane is dug up for road works, ringed with cones.
- **Graphics**: Unity's **Universal Render Pipeline (URP)** with physically
  based lighting: soft sun shadows in four cascades (sharp right round the
  skater), screen-space ambient occlusion (soft contact shadows in corners,
  under benches and round your feet), a sky-lit ambient, reflections, and a
  look graded like a photo of a sunny day: strong warm sunlight with dark,
  blue-tinted shadows, a soft blue sky that pales toward the horizon, drifting
  clouds lit by the sun (bright on its side, grey-blue in their own shade, with
  a bright edge against it), and haze in the air that thickens with distance and
  near the ground and glows toward the sun, so the far city and the sky meet in
  it. Natural colour, filmic (ACES) tone mapping, a little bloom round the sun
  and a light vignette. Downtown towers are glass; fountains are dark water
  that mirrors the sky.
  Flick City sits among wooded hills that fade into the haze, its houses have
  front lawns, hedges and driveways, trees line the sidewalks, and the ground is
  worn: oil stains, cracks, skid marks before the stop lines, board scuffs and
  gum at the spots, sand in the gutters and fallen leaves. The other maps are
  worn too: grime, scuffs and gum round every spot in World Spots, MACBA, World
  Parks and World Streets, and MACBA's and World Streets' own streets have oil,
  cracks and tyre tracks, cars parked along the curbs and the clutter of a real
  pavement (cabinets, bins, bike racks, mailboxes, sign posts).
  City surfaces have procedural detail and matching bumps (concrete grain,
  sidewalk joints, asphalt, bricks, wood, brushed metal, window frames). The skater's skin
  scatters light (soft, warm shadow edges; ears glow against the sun), hair has
  highlights running across the strands, and clothes have their own weave
  (cotton, denim twill, knitted ribs), creases and a soft sheen. A real
  skateboard with concave, kicks, trucks that steer and spinning wheels.
  **Gfx** switches to a lighter setting for older phones (hard shadows, no
  ambient occlusion, cheaper bloom, FXAA instead of MSAA).
- **Camera**: the low board cam sits down by the board, close behind it,
  looking up at the rider through a wide lens that bends a little at the edges,
  and dips when you land. **Cam** switches to a higher chase camera.
- **HUD**: nothing on screen while you ride but the trick line, low in the
  middle (the tricks in your combo in capitals, with the points and multiplier
  under them; it punches as each trick joins), a banner with the spot's name
  when you arrive, and the score and speed small in the top-left corner. A
  banked combo rises in gold, a lost one is struck through in red.
- **Quarter pipes**: ride straight up and you launch at the lip, turn around on
  the way, and land back down the ramp; carve up at an angle and you come down
  at the same angle the other way, round a curved ramp following its coping.
  Too slow to clear the coping, you stall there and roll back in. Over a spine
  you carry on down the other side.
- **Kickers, banks and funboxes**: roll up one fast enough and you fly off its
  top edge at its angle, no ollie needed (the kicker from about 3.5 m/s: 0.5 m
  up, 0.75 m at 7 m/s; the big kicker at 6 m/s: 1.3 m). Ollie or flip at the lip
  for much more (about 1.5 m off the kicker at 5 m/s); pressed a moment after the
  board has left the lip it still counts. Slower, you roll over the top.
- **Ragdoll bails** with a slam score.
- **Real people**: by default you skate as one of nine real people (photo
  textured skin, hair and clothes, normal-mapped, with sharper faces): a track
  jacket and cap (a new player starts as him), jacket and cargos, black tee and
  jeans, hoodie and shorts, grey tee and jeans, blue tee and jeans, a grey hoodie,
  a denim jacket, or a green tee and jeans. They follow the same
  riding animation as the built skater below, sized to their own proportions
  (hands and feet reach for the same spots with IK), fingers relaxed, and they
  ragdoll in bails. Pick one under **Skater → Rider → Person**, with your height
  and stance; "Build your own" brings back the built skater and all its options.
- **Your own skater**: a modelled person (one smooth skinned body with a face,
  eyes, hair and clothes) who rides like a real skater (the posture was
  compared frame by frame with EA's *Skate 3*; riding along, pushing, in
  ollies and flips, grinds, slides and manuals, the body follows **motion capture** of real skaters): knees bent with the hips back
  over the heels, front foot angled over the front bolts, hips and shoulders
  open toward the nose, looking ahead, arms loose. Pushes properly: the body
  turns to face straight ahead, the foot on the board points along it and the
  knee bends to let the other reach the ground; that foot plants and stays
  where it touched down while the board rolls away (a long shove from a
  standstill, a quick dab at speed), comes up onto the ball of the foot, and
  the heel kicks up behind (higher the faster you go) before it swings back onto the board, or
  straight into the next push if you keep pushing, the arms swinging wide. The board
  speeds up while the foot is on the ground: the shove builds, peaks and eases
  off, so it surges rather than speeding up evenly. The rider leans into it and the
  hips lead, the board rolls a little onto the edge on the pushing side, and when
  the board slows under you (braking, a powerslide) the body carries on a little.
  **Stopped**, the pushing foot steps down onto the ground and takes the weight:
  that leg straight, the hips over it, the pelvis dropping on that side and the
  knee on the board bent, the board rolling idly to and fro under the other foot. **You always push with the same
  foot** (the left one for a goofy rider), riding switch and rolling fakie too:
  when that's the foot at the front of the way you're going, you push mongo,
  standing on the back bolts and pushing from the heel side. Sits back into heel-side carves and
  drives the knees into toe-side ones with the shoulders leading, sets the
  back foot on the tail and the front foot mid-board when you wind up an
  ollie (the other way round for a nollie), sways to keep balance and soaks up the road buzz through the legs.
  **Ollies and flips** move the legs the way a real one does: the back foot
  snaps the tail down, the front foot slides up the board on the side of the
  shoe and levels it, the board comes up under the feet and the knees tuck,
  then the legs reach down for the ground and bend to soak up the landing
  (deeper the bigger the drop). Flipping, the feet come off the board: a
  kickflip is flicked off the heel-side corner of the nose (the board's toe
  edge comes up first), a heelflip with the heel off the toe side, a shove-it
  scooped round with the back foot, an impossible wrapped round it; the feet
  come back down to catch the board. The body follows a **recorded ollie** (a
  real skater's, tracked from slow-motion video): it crouches and leans out over
  the board winding up, springs up tall off the tail, tucks the knees at the top,
  reaches down and soaks the landing up, deep after a big drop; a nollie plays it
  the other way round. Seen from behind, it stays upright over the board. The
  front foot squares up across the board setting up and drags up it at an angle.
  **Arms and hands** move like a skater's too: setting up an ollie the rider
  folds deep over the knees with the arms hanging in front of them, and when
  you jump they open out wide (the pop throws the front one up toward the
  nose and the back one out behind) and stay open in the air until you land. They come out for balance on
  landings and in manuals and grinds (see-sawing to hold it), lead the
  way round a spin and wheel round to save a sketchy landing. They also hang
  like weights on springs: the body's own motion swings them, so they trail
  as a push takes off, dip as you pop, float as you fall and fling down as
  you land, and the hands flop at the wrists.
  Steps off the board to wait when you stop, breathes, looks around and into
  turns, and a ponytail or long hair swings. Open **Menu → Skater** to change it (the
  Skater screen has a shallow depth of field, like a portrait lens):
  - **Rider**: male or female, height, build, skin tone, eye colour, 8 hair
    styles, hair colour, facial hair, **stance: regular or goofy** (goofy
    rides right foot forward; tricks, spins and grinds are named for it), and
    **push with**: your back foot, or your front foot (mongo). It's named by
    the foot (left or right), since that foot pushes in every stance.
  - **Clothes**: beanie, pom beanie, cap, cap backwards or helmet; hoodie,
    T-shirt, striped tee, long sleeve or tank top; jeans, baggy jeans, slim
    pants or shorts (with socks); low vulc, puffy or high-top shoes; soles; all
    in your colours.
  - **Board**: deck graphic and colours, deck width, grip tape, truck finish,
    bushings, wheel colour and wheel size.
  The choices are saved on the phone.
- **Combos**: trick points × number of tricks. Roll away to bank them.
- **Spots**: jump to any spot from the menu: in Flick City the skatepark, plaza, school, ditch, parking lot,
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

In Unity: **Flick City → Build Android APK**. The file is named after the
version (`Builds/Skate v0.6.apk` for 0.6, set in `ProjectSetup.cs`), so older
builds are kept. Copy it to the phone and open it (Android asks you to allow
installing apps from that source the first time).

With the phone plugged in by USB and **USB debugging** on, use
**Flick City → Build And Run On Phone (USB)** to install and start it in one go.

From the command line:

```bash
"M:/Program Files/Unity/Editors/6000.3.27f1/Editor/Unity.exe" -batchmode -nographics -quit -projectPath "M:/Git/MyProjects/Skate3" -buildTarget Android -executeMethod FlickCity.EditorTools.BuildTools.BuildApkBatch -logFile build.log
```

## Controls

Left-handed? **Settings → Left-handed** swaps the sides: the trick board (or
stick) and the Switch button go on the left, and steering on the right. The
moves are the same; read left side as right side in the tables below.

### Phone: tilt + trick board (the default)

**Menu → Settings → Controls** picks how the phone is played: **Tilt + board**
(the default), **Thumb + board** (the left thumb steers instead of tilting), or
**Trick stick** (the stick below). The trick board is a skateboard drawn bottom
right, seen from above with its nose up. You do tricks on it from where your
foot would go: where your thumb first lands picks where the move starts (tail,
nose, an edge, a corner or the middle), and from there it's the same moves as
the trick stick ("back" is the tail, "up" the nose, the stick's sides the
board's edges). Sideways movement counts for more than up and down, because the
board is narrow.

| | |
|---|---|
| **Tilt the phone** like a steering wheel | Steer (and spin in the air). **Settings → Tilt steering** low / medium / high, **Center tilt** sets "straight" to how you're holding it |
| **Left side of the screen** | Tap to push, hold it up to keep pushing, hold it down to brake (fast = powerslide). With Thumb + board it steers too |
| Thumb on the **tail**, swipe up the board | Ollie (resting on the tail first is fine: it crouches ready to pop, and lifting off isn't a trick) |
| Tail, then up and out past the nose's right / left corner (an angled flick; straight up with a little drift is still an ollie) | Kickflip / heelflip |
| Tail, round the right / left edge | BS / FS shove-it |
| Left edge, round the tail, out past the nose's right corner | 360 flip (all the shove-it + flip moves work the same way as on the stick) |
| Start on the **nose** instead | Nollie anything |
| **Tap** the tail, **then hold** it (nose: nose manual) | Manual, or land with your thumb on the tail / nose; swipe from there for a trick out of it |
| In a manual, left thumb **up / down** (or tilt the phone forward / back); on a rail, **steer** | Balance: keep the bubble in the middle of the level beside you (see below) |
| **Tap** an edge, **then hold** it, on the ground | Primo: the board tips up onto that edge and slides |
| Brake with your thumb on the tail, then swipe straight up | No comply (the front foot steps off onto the ground) |
| In the air, **hold** part of the board | Grab: right edge indy, left edge melon, tail / nose grabs, the corners mute, method, crail, stalefish |
| In the air, **tap** the board | Late trick: right edge kickflip, left edge heelflip, a tail corner shove-it, nose impossible |
| In the air at a rail, **press** the board | Grind: the middle 50-50 (boardslide sideways), the tail's corner on the rail's side 5-0, the nose's corner nosegrind, tail feeble, nose crooked, and so on. Press the edge on a wall's side for a wall ride |
| Boardsliding, press the middle **again** | Darkslide (the board upside down); again to turn it back |
| **Switch** button (beside the board's nose) | Ride with the other foot forward |

### Phone: trick stick

| | |
|---|---|
| **Left side of the screen** | Steering pad: drag left/right to steer, drag up to push, drag down to brake. A quick tap also pushes. In the air, drag hard left/right to spin (a gentle steer doesn't). |
| Hold push through a ramp's curve | Pump it for speed (how you get up a big ramp) |
| **Right side of the screen** | Trick stick: put your thumb down, **pull back, then flick**. |
| Drag down on the steering pad at speed | Powerslide |
| Hold the stick halfway back / halfway up on the ground | Manual / nose manual (or land with it held back / up); flick from there for a trick |
| In a manual, steering pad **up / down**; on a rail, **steer** | Balance: keep the bubble in the middle of the level beside you (see below) |
| Hold the stick halfway left / right on the ground | Primo: the board tips up onto that edge and slides (let go to drop back down) |
| Brake while you hold the stick back, then flick up | No comply (the front foot steps off onto the ground) |
| Push the stick in the air at a rail, ledge or curb | Grind or slide (see below) |
| Push the stick toward a wall in the air | Wall ride |
| Hold the stick in the air | Grab (see below) |
| Quick flick out and back in the air | Late trick (see below) |
| Hold the stick another way while grinding | Change grind (see below) |
| **Switch** button (right edge, just above the trick stick) | Ride with the other foot forward; gold while you are |
| Top-right buttons | **Menu** (challenges, maps, spots, skater, settings, help), **Reset**, **Cam** (low or high camera), **REC** (record a video; again to stop and save), **Replay** (the last 30 seconds again). In a challenge, Reset puts you back at the start if you haven't done anything yet |
| In the menu | Tap what you want. Settings: tap to switch. |
| In the Skater screen | Tap the arrows (or the value) to change something, drag the right side to turn the skater, **Random**, **Done** |

### PC (for testing)

| Key | Action |
|---|---|
| `W` / right mouse | Push |
| `A` / `D` | Steer, spin in the air |
| `S` | Brake (powerslide at speed; `S` + `Space` is a no comply) |
| Hold **left mouse** and move | Trick stick |
| Arrow keys | Trick stick (down, then up = ollie) |
| `Space` `J` `L` `K` `I` `U` `O` `N` `M` | Ollie, kickflip, heelflip, BS/FS shove-it, varial kick/heel, 360 flip, laser flip |
| `G` `V` `B` `Y` `P` | Hardflip, inward heelflip, impossible, double kickflip, 360 shove-it |
| hold `Ctrl` + trick key | Nollie version |
| `Z` / `X` | Manual / nose manual |
| `W` / `S` in a manual, `A` / `D` on a rail | Balance (keep the bubble in the middle) |
| `,` / `.` | Primo onto the left / right edge |
| `Alt` | Switch stance |
| `E` `Q` `Shift` `F` | Indy, melon, tail grab, nose grab |
| `Esc` | Menu (in it: arrows choose, `Enter` selects, left/right change a setting, `Esc` back) |
| `R` `T` `C` `F2` `H` | Reset, next spot, camera, graphics, help |
| `4` | Drop a park piece ahead (again within a few seconds: the next kind) |
| `1` / `2` / `3` | Mark a spot / back to it / replay (in it: `Space` play, `←` `→` a frame, `↑` `↓` speed, `I` / `O` start / end, `C` camera, `H` hide, `Esc` back) |
| `Tab` | Skater screen (in it: arrows choose and change, `Q`/`E` tabs, `R` random, `A`/`D` turn, `Esc` done) |

A game controller works too: left stick steers, right stick is the trick
stick, A pushes, B brakes, X rides switch, triggers grab, Y switches camera, Start opens the
menu (d-pad chooses, A selects, B back), LB opens the Skater screen (d-pad
chooses and changes, bumpers switch tabs, B is done). In the replay: A plays,
B goes back, the d-pad steps and changes speed, the bumpers change camera, the
left stick moves through it, the right stick turns the camera, the triggers zoom.

### Park editor

| Phone | PC | |
|---|---|---|
| Drag the ground | `W` `A` `S` `D` | Move round |
| Pinch | Mouse wheel, `↑` `↓` | Zoom (further out looks more straight down) |
| Twist two fingers | Right mouse drag, `←` `→` | Turn the view (right drag also tips it) |
| **ADD** | `Tab` | Pick a piece; it goes at the cursor, or the nearest free ground |
| Press a piece and drag | Click and drag | Pick it and move it |
| Tap the ground | Click the ground | Let go of it |
| **‹ TURN**, **TURN ›** | `Q` / `E` | Turn it 15° (5° with snap off) |
| **UP**, **DOWN** | `R` / `F` | Raise or sink it 10 cm |
| **COPY**, **DELETE** | `C` / `X` or `Delete` | Copy it beside itself, or take it away |
| **UNDO** | `Z` | Step back |
| **SNAP** | `G` | Grid on or off |
| **SKATE** | `Enter` | Skate from the cursor, facing the way you're looking |
| **MENU** | `Esc` | Back to the menu |

**ADD → CLEAR PARK** (tap it twice) takes everything away; UNDO brings it
back.

### Trick stick moves

**Menu → Trick list** shows all of these as pictures.

A trick is a shove-it plus a flip, done in that order. The **shove-it part**
is a swing round the edge: round the right side is backside (BS), round the
left frontside (FS); starting from straight back it's a 180, starting from the
other side and coming round the bottom it's a 360. The **flip part** is where
you go next: flick up-right for a kickflip, up-left for a heelflip, up for no
flip. You can flick across the middle or keep swinging round the edge into it.

| Move | Trick |
|---|---|
| Down, then up (or pull down and let go) | Ollie |
| Down, then up-right | Kickflip |
| Down, then up-left | Heelflip |
| Kickflip / heelflip, and keep sweeping round the edge | Double, then triple |
| Down, round to the right | BS Pop Shove-it |
| Down, round to the left | FS Pop Shove-it |
| Left, round the bottom to the right | BS 360 Shove-it |
| Right, round the bottom to the left | FS 360 Shove-it |
| Down, a little round to the right, then up-right | Varial Kickflip (BS shove-it + kickflip) |
| Down, a little round to the right, then flick up-left | Inward Heelflip (BS shove-it + heelflip) |
| Down, a little round to the left, then flick up-right | Hardflip (FS shove-it + kickflip) |
| Down, a little round to the left, then up-left | Varial Heelflip (FS shove-it + heelflip) |
| Left, round to the bottom, then flick up-right | 360 Flip (BS 360 shove-it + kickflip) |
| Left, round to the bottom, then flick up-left | 360 Inward Heelflip |
| Right, round to the bottom, then flick up-right | 360 Hardflip |
| Right, round to the bottom, then flick up-left | Laser Flip (FS 360 shove-it + heelflip) |
| Down, up, then straight back down | Impossible |
| Brake, hold it down, then up | No Comply (the front foot steps off, the tail pops the board up against the front leg) |
| Any move upside-down (push up first) | Nollie version |

Riding **switch** (the Switch button), the same moves give switch tricks.

**Late tricks** (in the air, once the board is caught): a quick flick out and
back with no pull-back. Right = kickflip, left = heelflip, down-right /
down-left = shove-its, up = impossible. A full move works too.

**Grabs** (hold the stick in the air): right indy, left melon, down tail,
up nose, up-right mute, up-left method, down-right crail, down-left stalefish.

**Grinds** (board straight along it; push the stick in the air as you come
onto it). "Toward" means toward the rail's side: with the rail on your right,
down then right is the tail grind.

| Push | Grind | Slide (board sideways) |
|---|---|---|
| Down, then toward the rail | 5-0 (tail grind) | Tailslide |
| Up, then toward the rail | Nosegrind | Noseslide |
| Toward the rail | 50-50 | Boardslide (Lipslide if the tail went over) |
| Down | Feeble | Bluntslide |
| Up | Crooked | Nosebluntslide |
| Down, then away | Smith | Bluntslide |
| Up, then away | Overcrook | Nosebluntslide |
| Away | Willy | Boardslide |

Boardsliding (or lipsliding), push toward the rail **again** for a
**Darkslide**: the board rolls over and slides upside down. Again turns it
back. Coming onto a rail sideways half way through a kickflip or heelflip,
with the board upside down, lands you in a darkslide instead of bailing.

**Primo**: on the ground, hold the stick halfway left or right (about a third
of a second). The board tips up onto that edge and you slide on it, slowing
down; let go, or slow right down, and it drops back onto its wheels.

**Balance**: manuals and grinds wobble. A small level by the rider shows it,
upright beside you in a manual, across above your head on a rail: keep its
bubble in the middle. On a rail lean the way you steer; in a manual lean with
the left thumb up / down (tilting the phone forward / back works too, and on a
PC it's `W` / `S`). A second or two holds by itself, longer takes leaning, and
harder grinds (one truck, bluntslides, the darkslide) wobble more. Off the side
of a rail, or a manual over the back (a nose manual over the front), and you
slam; a manual tipped the other way just puts its wheels down.
**Settings → Balance**: Easy wobbles about half as much (a hands-off 50-50
lasts about 5 s, and any leaning keeps it going), Hard about half as much again
as Normal, and Off takes the level away: manuals and grinds hold as long as you
hold them.

Without a push you don't grind: you land on a ledge, and on a rail you hang up
and fall. Pop off a grind and leave the stick, and you come down beside it.

**Wall ride**: going along a wall (at least 9 km/h), jump and push the stick
toward it.

Land a flip before it's finished, land sideways, crash into a wall too fast,
or drop from too high, and you bail. Land a little crooked and it's sketchy:
you wobble and lose speed.

## Project layout

```
Assets/Game/Scripts/Game     Game.cs (starts everything, maps, lighting, graphics settings), Hud.cs, SkateCamera.cs,
                             Challenges.cs (S.K.A.T.E., 1-Up, score attack: turns, letters, the second skater),
                             Tutorial.cs (Learn to skate: the lessons, the coach's demos, the ghost thumb),
                             RivalBrain.cs (the computer rival), GoalTracker.cs (spot goals),
                             PostFX.cs (the URP post-processing volume), CustomizeMenu.cs (Skater screen),
                             ParkEditor.cs (the park editor: camera, input, buttons, undo, saving),
                             GameMenu.cs (title and pause menu), Ui.cs (the HUD's and menu's text and boxes),
                             VideoRecorder.cs (REC), ReplayRecorder.cs (the last 30 seconds: poses, camera, sound),
                             ReplayEditor.cs (the replay screen: playing, cameras, trimming, saving)
Assets/Game/Scripts/Skater   Skater.cs (physics and tricks), SkaterRig.cs (posing body and board),
                             SkaterLook.cs (the player's choices and the wardrobe lists),
                             BodyBuilder.cs (the skinned body, face, hair, hats, clothes, shoes),
                             HumanBody.cs (a real person, posed from the rig's skeleton),
                             SkaterRig.Mocap.cs and MocapClip.cs (motion capture over the rig's pose),
                             BoardBuilder.cs (deck, graphics, grip, trucks, wheels), MeshKit.cs,
                             FlickStick.cs (trick stick), TrickBook.cs (tricks, grinds, grabs),
                             ScoreKeeper.cs,
                             Ragdoll.cs, SkateAudio.cs
Assets/Game/Scripts/Input    RawInput.cs (touch/mouse/keyboard/controller), SkateControls.cs
Assets/Game/Scripts/World    CityBuilder.cs (Flick City), WorldSpots.cs (the real-world spots), Shapes.cs (ramps, boxes, rails,
                             merged detail meshes, facade meshes), Buildings.cs (facades, shopfronts, roofs, houses),
                             Props.cs (lamps, signals, hydrants, cars ...), CarModels.cs (the cars' bodies),
                             Clutter.cs (dumpsters, bins, cones, racks ...), Trees.cs (trees, palms, the leaf texture),
                             Goals.cs (spot goals), ParkKit.cs (the park editor's pieces),
                             GrindRail.cs, Palette.cs (colours → photo surfaces, facades),
                             Sky.cs (the sky material, its cloud noise, the haze),
                             Landscape.cs (the hills and woods round Flick City), Grime.cs (wear on the ground),
                             Real/StreetLife.cs (parked cars, clutter and wear in MACBA's and World Streets' streets)
Assets/Game/Shaders          FlickWorld.shader (city surfaces), FlickFoliage.shader (leaves), FlickCharacter.shader (skin, hair,
                             cloth and the board's graphics), FlickHuman.shader (the real people),
                             FlickSky.shader (sky and clouds), FlickDecal.shader (wear on the ground),
                             FlickAtmosphere.hlsl (the haze), FlickInterior.hlsl (rooms behind windows); all URP shaders
Assets/Game/Resources/Skaters the nine real people (Rocketbox: model, 1024² textures, 2048² faces, MIT licence)
Assets/Game/Resources/Mocap  the baked motion capture (the FBX files and tracked clips it comes from stay in
                             Assets/Game/Mocap, git-ignored)
Assets/Game/Resources/Surfaces the photo surfaces (ambientCG, CC0): <id>_c colour + smoothness, <id>_n normal, AO, height
Assets/Game/Settings         the URP pipeline asset and its High/Low renderers (made by ProjectSetup)
Assets/Game/Editor           ProjectSetup.cs (first-time setup, URP settings, version), BuildTools.cs (APK build),
                             ParkShots.cs (renders every park piece), ParkEditorTests.cs (plays the park editor),
                             HumanImport.cs (import settings for the real people), SurfaceImport.cs (the photo surfaces),
                             MocapImport.cs (bakes motion capture: FBX files and clips tracked from video)
```

Tuning values (push speed, gravity, pop height, spin speed ...) are at the top
of `Skater.cs`.
