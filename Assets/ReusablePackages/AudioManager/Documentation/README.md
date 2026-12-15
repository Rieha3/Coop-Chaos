# Reusable AudioManager — 1.0.0

## Overview
A centralized Unity audio system with Music, Ambient, SFX and UI categories, dynamic source pooling, playback ownership IDs, scene-driven audio and optional integration modules. No audio clips are supplied. Developed and tested in Unity 6000.5.10f1 URP; other versions and pipelines have not been verified. StateSound uses Unity's EntityId/GetEntityId API. MenuButtonSounds requires Unity UI (uGUI) and an EventSystem.

## Installation and first sound
1. Import the .unitypackage using Assets > Import Package > Custom Package. Check for existing classes with the same names before importing.
2. Place AudioManager.prefab at the root of your initial scene. Keep its two AudioSources and MainAudioMixer references intact. The first manager persists across scene changes; duplicates are destroyed.
3. Ensure the scene has an active AudioListener (normally on the camera).
4. Add your own AudioClip assets. In the prefab Inspector, add an entry to Sound Effects, name it `Jump`, assign a clip and an SFX mixer group, and set Spatial Blend to 0 for a non-positional test.
5. From a script after the manager's Awake has executed, call `AudioManager.Instance.PlaySFX("Jump");`.
6. Configure the other lists as needed. Names are case-sensitive; use unique names within each category. Keep the prefab configuration consistent across scenes; duplicate managers do not replace the first manager's configuration.

## Package structure
- Core: AudioManager.cs, AudioEntry.cs (SceneMusicEntry and SceneAmbientEntry are in AudioManager.cs).
- Mixer: MainAudioMixer.mixer.
- Prefabs: AudioManager.prefab.
- OptionalModules: Audiotrigger.cs (class AudioTrigger), MenuButtonSounds.cs, StateSound.cs, TerrainSound.cs.
- Documentation: this guide and Presentation_FI.md.

## Architecture
Awake establishes the singleton, marks its root persistent, creates both pools, and subscribes to SceneManager.sceneLoaded. Music and UI each use a dedicated AudioSource. SFX and Ambient use separate expandable pools. A source must be neither playing nor reserved before reuse. Reservations cover delayed playback as well as active playback. Each reservation has an incrementing ulong playback ID; internal release, follow and SFX fade routines check ownership before changing or releasing a source. Ambient also tracks active names in a dictionary to prevent duplicate playback of the same name. Pools grow on demand and do not shrink automatically.

## Inspector reference
| Setting | Meaning |
|---|---|
| Main Audio Mixer | Shared mixer for volume control |
| Music Source / UI Source | Dedicated playback components, prewired in prefab |
| Music / UI Sound Effects / Sound Effects / Ambient | Named AudioEntry arrays |
| Scene Music / Scene Ambient | Scene-name mappings |
| Default Music Fade Duration | Prefab: 4 seconds; script initializer: 2 |
| Initial SFX Pool Size | Prefab: 24; script initializer: 12 |
| Initial Ambient Pool Size | Prefab and script: 6 |

### AudioEntry
| Field | Meaning / default |
|---|---|
| Audio Name | Case-sensitive lookup key |
| Mixer Group | Output routing; assign a suitable group |
| Clips | One or more non-null clips; one selected randomly per request |
| Volume | Linear gain 0–1, default 1 |
| Pitch | 0.1–3, default 1 |
| Use Random Pitch | Off by default; selects between Min Pitch 0.95 and Max Pitch 1.05 |
| Delay | 0–10 seconds, default 0 |
| Loop | Off by default |
| Spatial Blend | 0 = 2D, 1 = 3D; default 0 |
| Min Distance / Max Distance | 1 / 50 Unity units; attenuation depends on source rolloff |

Music uses clips, gain, pitch, loop, delay and mixer routing. UI uses clips, gain, pitch and routing only; new UI requests replace previous playback. SFX uses all entry fields. Ambient uses all entry fields but has no positional API; use 2D for general background ambience. OnValidate corrects reversed pitch and distance ranges.

## Scene-driven audio
Scene Music maps exact scene names to Music entry names. First matching mapping wins. Unlisted scenes leave music unchanged. PlayMusic does not restart the exact clip already playing (random selection can choose another clip). Scene changes do not automatically crossfade.
Scene Ambient maps exact scene names to arrays of Ambient entry names. Unwanted active names stop, new names start, shared active names continue. An empty mapped array stops all ambient; an unlisted scene leaves ambient unchanged. Additive scene loads also invoke this logic; no special additive-scene policy is implemented.

## Public API
All methods below are instance methods on AudioManager.Instance. Ensure the manager exists before calling them.

| Method | Behavior |
|---|---|
| PlayMusic(string audioName) | Play selected music clip; cancel prior fade when switching/restarting |
| StopMusic() | Cancel fade, stop music, reset source gain to 1 |
| FadeInMusic(string audioName) | Start music from zero gain using default fade duration |
| FadeInMusic(string audioName, float duration) | Explicit duration in seconds |
| FadeOutMusic() | Fade to silence and stop using default duration |
| FadeOutMusic(float duration) | Explicit duration; nonpositive duration stops immediately |
| PlayUI(string audioName) | Play UI clip on dedicated source |
| PlaySFX(string audioName) | Play at manager position; use 2D entry for non-positional sound |
| PlaySFXAtPosition(string audioName, Vector3 position) | Play at fixed world position |
| PlaySFXAttached(string audioName, Transform target) | Return AudioSource (or null); follow target until playback ends or target is destroyed |
| StopAllSFX() | Stop all pooled SFX, including pending delayed playback |
| StopSFXSource(AudioSource source, AudioClip expectedClip, float fadeTime = 0f) | Stop a currently reserved source matching the clip; optional unscaled fade |
| PlayAmbient(string audioName) | Start named ambient unless already active or reserved |
| StopAmbient(string audioName) | Stop named ambient |
| StopAllAmbient() | Stop all pooled ambient and clear tracking |
| SetMusicVolume(float volume) | Set music mixer gain |
| SetAmbientVolume(float volume) | Set ambient mixer gain |
| SetSFXVolume(float volume) | Set SFX mixer gain |
| SetUIVolume(float volume) | Set UI mixer gain |

Volume setters expect linear values 0–1 and convert with 20 log10(max(volume, 0.0001)). Zero maps to -80 dB. There is no SetMasterVolume method in this release.

```csharp
var audio = AudioManager.Instance;
if (audio != null)
{
    audio.FadeInMusic("Theme", 2f);
    audio.PlayAmbient("Wind");
    audio.PlaySFXAtPosition("Impact", transform.position);
    AudioSource source = audio.PlaySFXAttached("Engine", transform);
    if (source != null)
        audio.StopSFXSource(source, source.clip, 0.5f);
    audio.SetMusicVolume(0.5f);
}
```
Define all example names in their corresponding lists before use.

## Mixer
The supplied mixer separates Master, Music, Ambient, SFX and UI. Ambient has Nature and Crowd subgroups; SFX includes Player (Movement, Actions), NPC and Environment (Interactive, Wildlife) subgroups. Route entries to the appropriate group. The old Bazaar group is excluded.

| Exposed parameter | Purpose |
|---|---|
| masterVolume | Master attenuation, dB |
| musicVolume | Music attenuation, dB |
| ambientVolume | Ambient attenuation, dB |
| sfxVolume | SFX attenuation, dB |
| uiVolume | UI attenuation, dB |
| musicPauseCutoff | Music low-pass cutoff, Hz |
| ambientPauseCutoff | Ambient low-pass cutoff, Hz |

The development mixer was reset to 0 dB attenuation and 22000 Hz low-pass cutoffs. Master can be controlled directly via `mainAudioMixer.SetFloat("masterVolume", -6f)` after initialization. The pause controller, settings UI, saved preferences and slider integration are not included.

## Optional modules
### AudioTrigger
Attach to a GameObject. Choose Sound Type (SFX, Ambient, UI, Music), Sound Name and Play When (Manually, On Start, On Collision, On Trigger Enter). Optional Only For Tag filters collision/trigger objects; use an existing Unity tag. Play Only Once limits dispatch to one request per component lifetime. Call public `Play()` from code, a button or Animation Event. SFX plays at the component's world position. Collision and trigger modes require suitable 3D physics setup; no 2D callbacks are implemented.

### MenuButtonSounds
Attach one component to the parent panel containing uGUI Buttons. Set Select Sound Name and Click Sound Name to UI entries. Overrides allow per-Selectable names and mute flags; click registration applies to Buttons. Empty override names inherit panel defaults. Ignore Selection After Enable defaults to 0.15 seconds (unscaled). Debug Log enables diagnostics. Registers child buttons including inactive ones on enable and removes listeners on disable. Re-enable the panel after adding buttons dynamically. Avoid overlapping nested handlers. Selection follows EventSystem selection, not arbitrary mouse hover.

### StateSound
Add as a behaviour to an Animator state. One Shot mode calls PlaySFXAttached with the SFX entry name. Optionally enable Stop On State Exit and set Stop Fade Time (default 0.1 s). Configure the SFX entry with Loop off for a genuine one-shot. Loop While In State mode uses its own AudioSource on the Animator object, independent of AudioManager. Assign Loop Clips, Mixer Group, Volume, Pitch, Spatial Blend, Min/Max Distance, Rolloff Mode, Doppler Level, Spread and optional Custom Rolloff Curve. A random clip starts on entry and stops on exit. Sources are tracked by Animator and behaviour EntityId pairs. These independent loops are not stopped by StopAllSFX.

### TerrainSound
Attach to a tracked object or assign Target. Check Interval defaults to 0.2 seconds (minimum 0.02, unscaled time). Debug Logging reports changes. The component samples the dominant painted Unity Terrain layer and emits On Terrain Layer Changed (UnityEvent<TerrainLayer>) and C# event TerrainChanged (Terrain, TerrainLayer, int). It does not play audio itself. Connect a listener to select appropriate music or ambience. Each component tracks its own state; no PlayerController dependency.
Public properties: CurrentTerrain, CurrentLayer, CurrentLayerIndex. Public RefreshTerrain() samples immediately. Static TryGetDominantLayer(Vector3 position, out Terrain terrain, out TerrainLayer layer, out int index) returns success and the dominant layer. Outside valid layers the layer is null and index -1. Uses horizontal terrain bounds, not actual physics contact; overlapping terrains prefer the nearest surface below the position, otherwise the nearest above. Reads one alphamap texel per sample.

## Known limitations and verification
- Internal playback IDs protect internal coroutines, not stale external AudioSource/AudioClip handles if the same source is reused with the same clip. StopSFXSource is not a public playback-ID handle API.
- Music fades and pool delay timers use scaled time; pause/timeScale changes require integration testing. SFX stop fades and terrain checks use unscaled time.
- No automatic pool shrinking, voice limit, crossfade, network synchronization or pause controller.
- Keep lists initialized, entries non-null, clips assigned and mixer/source references valid. FindEntry does not guard null arrays or null entries; HasClips checks array length, not individual clip references.
- StateSound static dictionaries do not explicitly remove all destroyed Animator records; lifecycle-heavy scenarios need further testing. Independent loops are not managed by the core pool.
- Runtime development tests covered category playback, overlap, delayed reservations, pool expansion, random pitch/clip selection, mixer attenuation, positional and attached SFX, target destruction, music fades and cancellation, scene changes, rapid source reuse, terrain layer changes, AudioTrigger OnStart, menu button sounds and both StateSound modes. Exact music playback-position continuity was not measured. Collision/trigger modes, individual UI overrides, terrain event wiring and overlapping terrains, StateSound stop-on-exit option and exhaustive pause cases were not separately verified.
- Prefab and Unity export dependency list were inspected; no external game/test assets were listed. A clean-project import test is still pending at documentation preparation.

## Changelog
### 1.0.0 — initial reusable release candidate (2026-12-15)
- Extracted reusable audio core and four optional modules from DESERT RAT development work.
- Removed game-specific player/guard dependencies and old audio assets.
- Added playback ownership IDs and fixed pool initialization, music fade cancellation and attached-target destruction handling.
- Decoupled terrain detection from audio playback and player controllers.
- Exposed Master attenuation; organized production assets separately from tests.
