================================================================================
EPIC ADVENTURE ORCHESTRAL BACKGROUND MUSIC (FREE EDITION) — DEVELOPER GUIDE
================================================================================
100% Human-Composed Adaptive Orchestral Soundtrack by Marma
150 BPM • 4/4 Time • 21 Seamless Clips (WAV 16-bit PCM + OGG) • Unity 2022.3 LTS & Unity 6

- Full Giga Interactive Music Pack (Unity Asset Store — 16 Interactive Packs / 25+ Hours):
  https://assetstore.unity.com/packages/package/77992
- TEST IT ONLINE (Live Interactive Browser Showcase of All 16 Packs):
  https://giga-interactive-music-pack.pages.dev
- Contact & Support: marma.developer@gmail.com | www.marmamusic.com


--------------------------------------------------------------------------------
1. QUICK START (2 MINUTES — ADAPTIVE AUDIO STUDIO)
--------------------------------------------------------------------------------
1. Open `Assets/Epic Adventure Orchestral Background Music/Epic Orchestral Studio.unity`
   (or click `Tools -> Epic Orchestral -> Open Adaptive Audio Studio`) and press PLAY.
2. Click `Play` to audition the score live, switch between the 5 adaptive states
   (Exploration Soft, Exploration Loud, Battle 1, Battle 2, Battle 3), choose
   between `WAV (16-bit PCM)` and `OGG (Compact)` audio format, toggle the
   Battle 1 Melody layer, test Tempo (Slower / Normal / Faster), trigger the
   6-bar Grand Finale, or drag the dot inside the 5-Ring Proximity Arena Radar.
3. Click the `INFO` tab on the right panel at any time for built-in documentation.
4. Once you like your soundscape, export it straight into your game using any of
   the 4 zero-friction methods in the `DEVELOPER INTEGRATION • EXPORT` bar below!


--------------------------------------------------------------------------------
2. FOUR WAYS TO INTEGRATE INTO YOUR GAME
--------------------------------------------------------------------------------
Every export option below is SELF-CONTAINED and launches the audio directly —
you do NOT need to manually add or wire an EpicOrchestralPlayer to your scene
first (it automatically locates or creates one at Play time and loads all 21
orchestral clips seamlessly).


### OPTION A — COPY C# SNIPPET (1-LINE UNIVERSAL API)
Click `Copy C# Snippet` in the Studio console and paste directly inside any
`if (...)` condition, trigger, boss AI phase, or UI button:

    using Marma.EpicOrchestral;

    // Starts playback if stopped, or smoothly transitions on the next bar boundary:
    EpicOrchestralPlayer.TransitionTo(EpicMusicState.ExplorationSoft);
    EpicOrchestralPlayer.TransitionTo(EpicMusicState.ExplorationLoud);
    EpicOrchestralPlayer.TransitionTo(EpicMusicState.Battle1, melody: true);
    EpicOrchestralPlayer.TransitionTo(EpicMusicState.Battle2);
    EpicOrchestralPlayer.TransitionTo(EpicMusicState.Battle3);

    // Optional tempo (0 = Slower, 1 = Normal, 2 = Faster), intro & format override:
    EpicOrchestralPlayer.TransitionTo(
        EpicMusicState.Battle1,
        melody: true,
        tempo: 2,
        withIntro: true,
        format: EpicAudioFormat.Wav // or EpicAudioFormat.Ogg
    );

    // Endings & Finale:
    EpicOrchestralPlayer.TriggerFinale();         // Plays 6-bar battle_final Grand Finale
    EpicOrchestralPlayer.StopMusicWithEnding();   // Finishes with section ending cadence
    EpicOrchestralPlayer.FadeOutMusic(1.5f);      // Smooth fade out

How it works:
- If no `EpicOrchestralPlayer` exists in the scene yet, `TransitionTo` creates
  one automatically at Play time and starts the music immediately.
- If the score is already playing, it queues a bar-quantized transition on the
  next natural musical boundary without restarting or cutting off reverb tails.


### OPTION B — 3D & 2D TRIGGER PREFABS (ZERO-CODE ZONE TRIGGERS)
Click `3D Trigger Prefab` or `2D Trigger Prefab` in the Studio console.
A self-contained, color-coded prefab is generated under:
    `Assets/EpicOrchestralGenerated/Prefabs/`

What is included inside the generated prefab:
- `BoxCollider` (3D) or `BoxCollider2D` (2D) configured with `Is Trigger = true`.
- Kinematic `Rigidbody` (3D) or `Rigidbody2D` (2D) so trigger collisions fire
  reliably even when your Player only has a CharacterController / Collider.
- `EpicOrchestralTrigger` pre-populated with your exact Studio State, Battle 1
  Melody setting, Tempo, Intro setting, and dB Mix Trims.
- Automatic player launch: Automatically finds or creates an
  `EpicOrchestralPlayer` at Play time so dropping the prefab into ANY scene
  launches the music directly with zero extra setup!

How to integrate (2 steps):
1. Drag the generated `_Trigger3D.prefab` or `_Trigger2D.prefab` into your scene
   and position/resize its collider over your dungeon, town, or boss arena.
2. Make sure your Player GameObject is tagged `"Player"` (or drag your Player
   Transform into the trigger's `Accepted Player` field in the Inspector).

Advanced Trigger features (in the Inspector):
- Priority Stacking: Overlapping zones compare `Priority` (higher wins — e.g.
  Battle 3 Boss Room = 10 inside an Exploration Dungeon = 1). Exiting the Boss
  Room automatically restores the lower-priority Exploration zone!
- Doorway Debounce (`exitDebounceSeconds = 0.25`): Prevents accidental music
  flicker if the player straddles a doorway.
- Exit Behavior: Choose `Restore On Exit`, `Use Exit Fallback State`, or
  `Stop With Ending On Exit`.
- Trigger Actions: Switch `Action` to `PlayOrTransition`, `PlayFinale`,
  `StopWithEnding`, or `FadeOut`, or invoke `Activate()` / `Deactivate()` from
  UnityEvents, Timeline Signals, or dialogue hooks.


### OPTION C — PROXIMITY RINGS PREFAB (5 CONCENTRIC ORCHESTRAL RINGS)
Click `Proximity Rings Prefab` in the Studio console.
A self-contained 5-ring prefab is generated under:
    `Assets/EpicOrchestralGenerated/Prefabs/EpicOrchestral_ProximityRings.prefab`

Default concentric rings (innermost peak -> outermost calm):
  1. Battle 3         (10 m) — Peak combat climax
  2. Battle 2         (22 m) — High-energy battle
  3. Battle 1         (34 m) — Battle engagement (+ optional Melody layer)
  4. Exploration Loud (46 m) — Rising tension
  5. Exploration Soft (58 m) — Calm exploration
  Outside all rings   (> 58 m) — Calm default (`Exploration Soft`)

How to integrate:
- Launches audio directly: Automatically finds or creates an
  `EpicOrchestralPlayer` at Play time — zero manual wiring needed.
- Mode 1 — Enemy / Boss / Landmark (`PointOfInterestToPlayer`, default):
  Drag the prefab directly onto an Enemy, Boss, or World Location. Make sure
  your Player is tagged `"Player"` (or assign `Listener Transform`). You can
  place multiple Proximity Rings prefabs across a level — they coordinate
  automatically so the closest active ring always wins!
- Mode 2 — Global Player-to-Threats (`PlayerToThreats`):
  Drop once onto your Player or Music Manager, switch `Mode` to
  `PlayerToThreats`, and tag enemies `"Enemy"` (or add them to `Extra Targets`).
- Visual Scene View Drag Handles: Select the Proximity Rings object in the Scene
  View and drag the colored sphere handles to resize each ring visually!
- Inspector Tuning: Adjust per-ring `Volume Db`, `Hysteresis` (1.5 m),
  `Min Hold Seconds` (2.0 s), and `Ignore Y Axis` (great for 2D / top-down games).
- Boss Finale Hook: Call `TriggerGrandFinale()` on the component from your Boss
  death event to play the 6-bar `battle_final` cadence!


### OPTION D — AUTO-START PLAYER PREFAB (LEVEL / SCENE MUSIC)
Click `Auto-Start Player` in the Studio console.
Generates a ready-to-drop `_AutoPlayer.prefab` under
    `Assets/EpicOrchestralGenerated/Prefabs/`
containing an `EpicOrchestralPlayer` + `OnEnable` trigger pre-configured with
your exact state, Battle 1 Melody, tempo, intro, and dB mix trims.

How to integrate:
- Drag the `_AutoPlayer.prefab` into any level's Hierarchy and press Play —
  your configured soundtrack starts automatically the instant the scene loads.


--------------------------------------------------------------------------------
3. OPTIONAL WAV (UNCOMPRESSED) vs OGG (COMPACT) FORMAT SELECTION
--------------------------------------------------------------------------------
All 21 clips are supplied in BOTH formats:
  - Uncompressed 16-bit 44.1 kHz Stereo PCM WAV:
    `Resources/epic_battle_wav/` (default in EpicOrchestralPlayer — lossless)
  - Compact Vorbis OGG (legacy-compatible with `audio.cs`):
    `Resources/epic_battle/`

How to choose:
- In the Adaptive Audio Studio Console: Click `WAV (16-bit PCM)` or `OGG (Compact)`
  in the Format row — switches live on the next scheduled bar and carries over
  into your C# Snippet and every generated Trigger / Proximity Rings / Auto-Start
  prefab!
- In the Inspector: Set `Audio Format` on `EpicOrchestralPlayer`,
  `EpicOrchestralTrigger`, or `EpicOrchestralProximityRings`.
- In C#: `player.SetAudioFormat(EpicAudioFormat.Wav);` (or `EpicAudioFormat.Ogg`).
- Build Size Tip: Before building your final game, you may safely delete
  whichever `Resources/` subfolder you don't need — `EpicOrchestralPlayer`
  automatically falls back to the remaining folder!


--------------------------------------------------------------------------------
4. BUILT-IN INSPECTOR PROXIMITY TARGETS & KEYBOARD SHORTCUTS
--------------------------------------------------------------------------------
If you prefer attaching `EpicOrchestralPlayer` directly to a GameObject (or
migrating from the original `audio.cs` workflow):
- Click `Tools -> Epic Orchestral -> Add Streamlined Player to Current Scene`.
- Assign your `Player Transform` and any target Transforms (`Soft Exploration
  Target`, `Loud Exploration Target`, `Battle 1/2/3 Target`, `Battle Final
  Target`) and set `Trigger Sensitivity` in the Inspector.
- Optional Keyboard Shortcuts (off by default so players never trigger them
  accidentally in a live game; enable `Enable Keyboard Shortcuts` for testing):
    Z = Exploration Soft     |   E = Exploration Loud
    R = Battle Start         |   T = Battle 1   |   Y = Battle 2   |   U = Battle 3
    F = Grand Finale         |   M = Melody ON  |   L = Melody OFF


--------------------------------------------------------------------------------
5. HOW THE OVERLAPPING REVERB-TAIL STRUCTURE WORKS (150 BPM, 4/4)
--------------------------------------------------------------------------------
These 21 clips are composed with a natural 1-bar reverb release tail built into
the end of every phrase so instruments never cut off abruptly:

  Example (2-bar battle clip = 3 bars total: 2 bars music + 1 bar reverb tail):
    Channel A:  Bar 1  Bar 2  [Reverb Tail]
    Channel B:                Bar 1  Bar 2  [Reverb Tail]

`EpicOrchestralPlayer` handles all of this automatically using sample-accurate
`AudioSource.PlayScheduled(nextBarDspTime)` across dual alternating AudioSource
pairs for EVERY channel (Exploration, Battle, Battle 1 Melody, Transitions, and
Intros/Endings):

  - Exploration Intro : `intro_exploration` (4 bars + 1-bar tail)
  - Exploration Soft  : 16-bar cycle (8 bars `exploration_1A` + 8 bars `exploration_1B`)
                        Transitions at bar 8 or bar 16 with `trans_soft` 1-bar pickup
  - Exploration Loud  : 16-bar cycle (8 bars `exploration_2A` + 8 bars `exploration_2B`)
                        Transitions at bar 8 or bar 16 with `trans_soft` 1-bar pickup
  - Battle Start      : `battle_start` (1-bar pickup + 1-bar tail)
  - Battle 1          : 8-bar cycle (`1A, 1A, 1B, 1B`) + optional `melody` overlay
                        Switches Battle at bar 8 (`trans_loud`); exits to Exploration
                        via `battle1_end` (2 bars) at bar 4 or bar 8
  - Battle 2          : 8-bar cycle (`2A, 2A, 2B, 2B`)
                        Switches Battle at bar 8 (`trans_loud`); exits to Exploration
                        via `battle2_end` (4 bars) at bar 4 or bar 8
  - Battle 3          : 16-bar cycle (`3A, 3A, 3B, 3C, 3A, 3A, 3A, 3D`)
                        Exits cleanly via `battle3_end` (4 bars) at bar 2, 10, or 16
                        Launches `battle_final` (6-bar Grand Finale) at bar 8 or 16

Tip — Anticipation:
Because transitions quantize to natural musical phrase boundaries so the score
always sounds like a seamless live orchestra, trigger combat or boss finale
transitions slightly in advance (for example via Proximity Rings or Trigger Zones
placed just ahead of an encounter).


--------------------------------------------------------------------------------
6. LEGACY COMPATIBILITY (`audio.cs`)
--------------------------------------------------------------------------------
Upgrading an existing project? The original `audio.cs` script and `Resources/`
folder structure remain completely intact (you can even compare `audio.cs` live
against the modernized engine using the `Legacy A/B` button in the Studio!).


--------------------------------------------------------------------------------
7. WANT MORE ADAPTIVE MUSIC? — GIGA INTERACTIVE MUSIC PACK
--------------------------------------------------------------------------------
If you enjoy this free adaptive orchestral pack, explore the complete flagship
suite by Marma:
- 16 complete interactive music packs (85 adaptive cues) across Fantasy,
  Medieval, Battle, Sacred Church, Orchestral, Rock, Electro, Synthwave, Horror,
  Desolation, Infinite Drums, Endless Battle March, Infinite Happiness, Angels &
  Demons, Layered, and Basic Adaptive
- 467 standalone music tracks & stems + 314 uncompressed WAV SFX (25+ hours /
  3,074 original audio files)
- Full Unity 6 Adaptive Audio Studio, Universal Modular Music Composer, Presets,
  and Zero-Code Triggers & Proximity Rings

- Get it on Unity Asset Store: https://assetstore.unity.com/packages/package/77992
- TEST IT ONLINE (all 16 packs live in your browser):
  https://giga-interactive-music-pack.pages.dev

Thank you for downloading and leaving a review!
Marma — marma.developer@gmail.com
