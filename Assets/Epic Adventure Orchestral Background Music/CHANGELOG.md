# Changelog — Epic Adventure Orchestral Background Music (Free Sample)

## [2.0.0] — Unity 6 Edition & Adaptive Audio Studio
### Added
- **Adaptive Audio Studio (`Epic Orchestral Studio.unity`):** Render-pipeline-agnostic (Built-in / URP / HDRP) interactive audition console featuring live state switching, 24-bar spectrum visualizer, automated Full Journey showcase, 5-Ring interactive Proximity Arena Radar, live Musical Decision Trace, built-in `ℹ INFO` integration guide, and direct links to the full **Giga Interactive Music Pack** & **TEST IT ONLINE** WebGL demo.
- **Uncompressed 16-bit 44.1 kHz Stereo PCM `.wav` Library (`Resources/epic_battle_wav/`):** All 21 orchestral clips converted to lossless 16-bit PCM `.wav` alongside the original compact `.ogg` files (`Resources/epic_battle/`), with a live **WAV / OGG** format toggle in the Studio Console, Inspector, C# API, and generated prefabs.
- **Streamlined Orchestral Engine (`EpicOrchestralPlayer.cs`):**
  - Sample-accurate `AudioSource.PlayScheduled(nextBarDspTime)` bar scheduling (eliminates frame jitter).
  - Dual alternating `AudioSource` pairs on every channel — including the Battle 1 Melody overlay — so natural 1-bar reverb release tails never cut off.
  - Clean explicit state machine supporting bidirectional transitions between all 5 states (`Exploration Soft`, `Exploration Loud`, `Battle 1`, `Battle 2`, `Battle 3`), section endings, and the 6-bar `battle_final` Grand Finale.
  - Pure varispeed tempo control (`Slower` / `Normal` / `Faster`, ±2 semitones) and per-channel dB mixer trims.
  - Universal 1-line static C# API (`EpicOrchestralPlayer.TransitionTo(...)`, `TriggerFinale()`, `StopMusicWithEnding()`, `FadeOutMusic()`).
- **Zero-Setup Prefab Export Suite:** Generate ready-to-drop **3D Trigger**, **2D Trigger**, **5-Ring Proximity Rings** (with interactive Scene View radius drag handles), and **Auto-Start Player** prefabs directly from the Studio Console (`Assets/EpicOrchestralGenerated/Prefabs/`). Every generated prefab automatically finds or creates an `EpicOrchestralPlayer` at Play time and launches audio directly with zero scene wiring.
- **Unity 2022.3 LTS & Unity 6 Compatibility:** Supports both the Unity Input System and Legacy Input Manager with zero external package dependencies.

### Preserved (Backwards Compatibility)
- Original `audio.cs` script (GUID preserved) and `Resources/epic_battle/` `.ogg` clip paths remain completely intact so existing projects upgrade cleanly without breaking references. You can even compare `audio.cs` live via the Studio's `↔ Legacy A/B` button.
