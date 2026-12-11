# Beat Wizards

A local rhythm defense prototype in the existing **Unity 6000.3.13f1** project. Gimsgil is the town. All visuals are replaceable rectangles and TMP default text; the audio is a synthesized test click.

## Play

Open `Assets/BeatWizards/Scenes/BeatWizards.unity` and press Play. The scene starts at the main menu. Choose a mage and confirm a difficulty to enter wave 1 directly. The first shop visit is after completing wave 1. No setup command is required for the supplied scene or a built player.

The earlier tested Windows development build is available at `Builds/Windows/Beat Wizards.exe`. It does **not** contain the latest balance, audio and readability revisions: builds and tests for these revisions were left to you as requested. Play the current scene in Unity to use those changes. Keep the executable's adjacent data/DLL folders together.

- **Q / W / E / R:** Fire / Water / Wind / Earth.
- **A / S / D / F:** Single / Area / Utility / Ultimate.
- **Left click or tap the battlefield:** cast. Choose element/category in either order. An accepted cast clears both; a rejected cast preserves them.
- **Escape:** pause. Settings include keyboard rebinding, audio volume, visual feedback options and latency calibration.
- **Touch:** large side buttons select spells; a separate battlefield tap casts. Landscape safe-area layout is configured.

Perfect is within 60 ms and Good within 150 ms by default. Calibration stores a signed millisecond offset: **positive means input arrived late; that offset is subtracted before grading**. The beat marker uses the same correction. Tap Space during calibration; settings also offer manual adjustment.

## Project map

| Location | Responsibility |
|---|---|
| `Assets/BeatWizards/Scenes/BeatWizards.unity` | Menu, battlefield, wall, stationary mage, physical city, HUD and shop in one scene |
| `Assets/BeatWizards/Data/GameConfig.asset` | Shared tuning and direct links to all content |
| `Assets/BeatWizards/Data/{Spells,Mages,Enemies,Bosses,Waves,Upgrades}` | Individually selectable content definitions |
| `Scripts/GameFlow.cs` | Run transitions, checkpoints, simulation order, Endless |
| `Scripts/BeatClock.cs`, `Rhythm.cs`, `MusicController.cs`, `InputController.cs` | DSP clock, grading, scheduled audio and timestamped input |
| `Scripts/SpellCaster.cs`, `Combat.cs`, `Enemy.cs`, `Wall.cs`, `WaveManager.cs` | Sixteen spell cases, one damage resolver, twelve reactions, movement, bosses and spawning |
| `Scripts/PlayerStats.cs`, `Shop.cs` | Additive modifiers, caps, rarity, locks, purchases, repair and reward calculation |
| `Scripts/SaveGame.cs`, `Progress.cs`, `GameTypes.cs` | Atomic local JSON, profile/run records, achievements and plain state classes |
| `Scripts/GameUI.cs`, `Effects.cs`, `CityAmbient.cs` | TMP/uGUI, pooled placeholder feedback, ambient townsfolk |
| `Prefabs` | Enemy, boss projectile, effect and damage-number prefabs |
| `Editor/PrototypeSetup.cs`, `ContentSeeds.cs` | Optional creation of missing assets/references; existing values win |
| `Tests/EditMode`, `Tests/PlayMode` | Deterministic rules and integrated scene tests |

Runtime state lives in components and `RunData`, never in content assets. `GameFlow` advances movement between DSP beat/actions, then resolves the scheduled work in stable order. Each secondary chain retains a visited set, event budget and actor generation. Damage stores raw source values and a cast snapshot; actual HP removed determines charge and records.

## Replacing placeholders

Set **EnemyData → Sprite / Visual Size** to replace art. **Hitbox Radius** is separate and does not change when the sprite changes. Greater variants have their own editable definitions and reuse the enemy prefab. Replace the mage sprite through MageData or the scene's Mage renderer. Optional enemy animation/audio references and spell/reaction VFX/audio slots are available. Scene geometry, UI references and all prefabs can be edited directly.

On the `Beat Wizards` scene object, MusicController exposes four wave-tier stem AudioSources plus boss, Overdrive and calm-city sources. Assign same-length, same-base-tempo loop clips, and set Base BPM. All combat stems start at one DSP timestamp; tempo changes their pitch. Replace the click/accent clips or disable the metronome in settings. Final music and art are not included.

## Saving

Files live in `Application.persistentDataPath/BeatWizards/`: `profile.json` and `run.json`, with `.bak` recovery copies. Only one active run exists. Shop transactions save immediately. During combat the on-disk snapshot stays at wave start; Continue recreates that wave using its saved random state. Defeat writes an ended-run marker. Checkpoint event IDs make profile commits idempotent, including interrupted writes between the two files. Invalid files are preserved, and backup recovery is announced in the UI.

Debug runs and tests use isolated state and do not award real records. In a development player/editor, the `PrototypeDebug` component's context menus can start a debug run, spawn an enemy and advance simulated combat; select spell/mage and tune debug values in the Inspector.

## Setup and validation

The optional **Beat Wizards → Create Missing Prototype Content** menu fills missing assets and placeholder sprite references. It does not reseed existing balances or recreate an existing scene. There is no automatic reset. Keep version control as the rollback path for intentional content edits.

Use Unity Test Runner for `BeatWizards.EditModeTests` and `BeatWizards.PlayModeTests`. Batch commands and actual results are recorded in [IMPLEMENTATION_STATUS.md](IMPLEMENTATION_STATUS.md). **Beat Wizards → Build Windows Prototype** builds a development player into `Builds/Windows`.

This project started with the built-in renderer and no gameplay packages. It retains that renderer. Required additions are Unity Input System 1.19.0, uGUI/TMP 2.0.0 and Test Framework 1.6.0, using the installed editor's supplied versions. The existing Multiplayer Center package was left alone; the game has no networking.

Android requires installing **Android Build Support** for this exact editor, then switching target and building a landscape APK. That module and a mobile device were not available during implementation. iOS requires the iOS module plus macOS/Xcode/signing. No publishing is performed.

See [BALANCING.md](BALANCING.md) for the actual Inspector locations and [IMPLEMENTATION_STATUS.md](IMPLEMENTATION_STATUS.md) for verification and remaining limitations.
