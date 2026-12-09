# Skate sounds pipeline

How the recorded skate sounds in `Assets/Game/Resources/Sounds` are made. Where they come from:
`CREDITS.md` (all CC0, public domain). Only the finished clips are in git; `raw/` and `wav/` are ignored.

1. **Download** the Freesound previews listed in `sources.txt` (high-quality OGG, no login needed) into `raw/`:

   ```
   mkdir -p raw && cd raw && while read u; do curl -sSfLO "$u"; done < ../sources.txt
   ```

2. **Decode** them to WAV with Unity (Python here has no OGG decoder). With the editor closed:

   ```
   Unity.exe -batchmode -projectPath . -executeMethod FlickCity.EditorTools.SoundDecode.RunBatch
   ```

   This writes 32-bit float WAVs to `wav/`.

3. **Cut** the clips: `python cut.py` (needs numpy). It resamples to 44.1 kHz mono, filters out rumble, and
   then:
   - **Loops**: evens out each section's loudness, splices the sections with short equal-power crossfades and
     closes the loop so it repeats without a seam.
   - **One-shots**: trims them, fades them out and normalises their peaks.

   The sections were chosen by measuring each recording: its loudness envelope, the steadiest stretches, and
   where the knocks are. The times are in `cut.py`.

   - **Ambience** (`amb_*`): long loops of a street, a plaza and a beach, each from the steadiest stretches of
     its recording, levelled as a whole (so waves and passing cars stay), joined with long crossfades.
     `python cut.py amb` cuts only these.

`Ambience.cs` plays the ambience for the map. `SoundImport.cs` sets the import settings: mono, decompress on load, ADPCM. `SkateAudio.cs` plays the clips.
A clip named `name_1`, `name_2` and so on is one sound with several takes. Any clip that's missing is made
in code instead.
