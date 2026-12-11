# Beat Wizards implementation status

## Latest balance/readability revision — user testing pending

Wind area (Chain Lightning) now waits at least one beat from the input timestamp, then resolves all chain damage, lightning lines and any assigned impact sound together on a whole beat. The delay is editable as Chain Delay Beats on its spell asset. Target selection happens at impact; cooldown and rhythm grading still happen on cast. Pending hits use the existing beat scheduler, so they pause with combat and are cleared at wave end.

New runs enter wave 1 directly after selection, with no opening shop or upgrade step. The first shop visit follows wave 1. Starting a new run does not depend on the city camera having finished its transition; existing saved runs still resume their saved state.

Enemy and boss HP remains 6× the original prototype HP, and movement remains half the original speed. Ordinary enemy counts have been halved from the previous revision across all 20 waves, rounding odd wave totals up; wave 1 is 72 → 36 enemies. Boss reinforcements are 6 → 3. Endless starts at 150 ordinary enemies with a 1200 spawn safeguard; boss encounters still contain one boss. Fireball travel remains 0.225 s. Ice Bolt travel is 0.175 → 0.21875 s, reducing travel speed by 20%; an early arrival still waits for the beat-aligned hit.

Wind Blast is now a sustained 3-second gust with 12 units of total push before upgrades, boss resistance, enemy movement and the battlefield boundary. It pushes continuously with no distance falloff and catches enemies that enter while active. Knockback damage bonuses settle each beat and on expiry rather than generating damage numbers every frame. Gusts pause with combat and clear when combat ends.

Status effects now tint the enemy body in the corresponding elemental color and restore its normal tint when removed. Overhead status markers are disabled. Optional looping VFX can be assigned in GameConfig → Presentation → Status Visual Prefabs, in Burn / Freeze / Shock / Stun order. Effects follow the enemy visual and deactivate on removal, death or pooled reuse. No new VFX assets are supplied.

Cooldown labels show remaining seconds rounded up to whole numbers; underlying beat-based cooldowns are unchanged. Damage numbers select separate vertical slots, with adjacent columns as a fallback for crowds, accounting for the positions of already-rising numbers. Spacing and height slots are editable in Presentation.

Blizzard damage is 45 → 36 HP/s (−20%). Flame Channel is 120 → 600 HP/s with width 1.4 → 3. Thunderstorm boss damage is 140 → 700 per strike, radius 1.2 → 2.4, and strikes per beat 1 → 3; ordinary-enemy execution is retained. Pillar Eruption is 95 → 475 per hit, radius 0.9 → 1.8, and pillars per beat 2 → 4. Thunderstorm and Pillar Eruption always aim near living enemies when available. All four durations remain 5 seconds.

Ultimate Charge Per Hp is 0.05 → 0.005: a full 100-point charge requires 20,000 actual non-ultimate damage before charge bonuses, instead of 2,000. Existing saved charge is retained, and ultimate damage still cannot recharge itself.

Rerolls now cost `max(Minimum Reroll Price, ceil((Reroll Base + Reroll Increment × previous rerolls) × remaining items / total slots))`, with the optional reroll discount applied before the floor. Purchases no longer add a surcharge. Defaults for the first reroll with 4/3/2/1/0 items: **20/15/10/5/5 G**.

Metronome clicks are longer and louder, imported as preloaded PCM, explicitly loaded before scheduling, and played in 2D with a larger scheduling lookahead. Existing player volume/mute preferences remain respected. Audio output has not been auditioned for this revision.

**File review only. No builds, compilation runs or tests were performed for these revisions, at the user's request.** The verification results and Windows build below describe the earlier prototype and do not validate or contain these new changes.

Implemented in the user's existing project on **11 December 2026**. Unity **6000.3.13f1**. Initial repository commit: `001dbf8`. The initial Assets directory was empty; no existing gameplay or art was replaced.

## Delivered systems

- One wired scene with normal main-menu launch, mage/difficulty selection and first-choice confirmation, combat, physical Gimsgil city, automatic shop, pause/settings, boss rewards, victory/Endless choice, defeat and local records.
- DSP beat clock with stable action ordering, low-frame-rate catch-up, fractional category cooldowns, timestamped Input System casting, signed latency correction, streak and recurring non-stacking Overdrive.
- Sixteen functional spells, all twelve directional reactions, four statuses, affinity tiers, five mage mechanics/weaknesses, bounded reaction/proc work and pooled actor generation checks.
- Pooled enemies and feedback; twenty seeded handcrafted waves; four bosses including destructible Colossus projectiles; fixed boss affinities, reduced control and reinforcements; increasing Endless tempo/HP/count with editable safeguards.
- Forty upgrades, additive stat aggregation and caps, five rarity tiers, eligible weighted offers, locks, rerolls, fixed trade-offs and chosen elements, paid partial/full repairs, performance rewards and free boss choices.
- Separate atomic profile/run files and backups, stable IDs, wave-start restarts, saved offers/build/charge/rhythm/random state, checkpoint commit IDs, ended-run markers, achievements, sequential difficulty unlocks and standard/Endless records.
- 101 populated ScriptableObject content assets; four prefabs; Input Actions; TMP essentials; simple square/test-tone placeholders. Built-in renderer retained. No downloaded artwork, music, paid assets or third-party runtime framework.
- README, practical Inspector index, EditMode/PlayMode tests, a development-only debug component and an opt-in standalone smoke harness.

## Actual verification

| Check | Evidence / result |
|---|---|
| Unity import and compilation | Passed in installed Unity 6000.3.13f1; `Validation/setup-final.log` |
| Content counts/references | EditMode test verifies 16 spells, 12 reaction pairs, 5 mages, 40 upgrades, 12 ordinary/greater enemies, 4 bosses, 20 waves, 10 difficulties and required content refs |
| EditMode suite | **17 passed, 0 failed**; `Validation/editmode.xml` |
| PlayMode suite | **15 passed, 0 failed**; `Validation/playmode.xml` |
| Spell/reaction behavior | All 16 combinations exercised for actual damage/control/shield/obstacle effects; each of 12 reactions exercised; same-status refresh; Chain Lightning distinct-target limit |
| Rhythm rules | Exact ±60/±150 ms boundaries, expanded window separation, beat-aligned delays at 100/160 BPM, deterministic catch-up, phase-preserving pause, Chronomancer crossings/active threshold consumption, signed calibration |
| Damage safety | All affinity tiers, actual-HP charge/no overkill, ultimate charge exclusion, stale pooled target rejection, boss stun recovery, shared mage hooks and projectile interception |
| Economy and restart | Purchase, locked reroll, paid repair and wave-start save reload tested using isolated save folders |
| Full game flow | Accelerated functional simulation clears all twenty compositions, selects boss rewards, reaches victory, continues into wave 21 at 102 BPM and defeats the wall. Actors are manually removed by the test: this is **not a balance playthrough** |
| Inspector changes | Test changes asset instances for spell damage, grading/streak, status, reaction multiplier, mage passive, enemy HP, boss projectile data, wave counts, difficulty HP, charge, upgrade/rarity, shop prices/reward, score and achievement triggers; restores original serialized values in `finally`. Some fields are covered as data/next-action checks rather than manual Inspector interactions |
| Setup preservation | EditMode rerun test changes spell damage, reruns setup, verifies edited damage, GUID and scene bytes are preserved, then restores the value |
| UI input filtering | Actual uGUI raycasts tested for mouse/touch pointer IDs against rendered buttons and empty battlefield. Batch Test Runner has no rendered Game view, so this test renders the same Canvas through the camera |
| Windows build/player | **Passed**, development Windows x64 player at `Builds/Windows/Beat Wizards.exe`; `Validation/windows-build.log`. Standalone smoke exits 0, accepts a cast, exercises menu/shop/combat/pause and a 252-actor scene with no logged exceptions/errors/warnings |
| Android / iOS | Not built: Android/iOS modules and target devices unavailable; iOS additionally requires Apple tooling/signing |

Logs are intentionally ignored by the existing repository `.gitignore`; XML test results and this report remain reviewable. Initial failures and fixes: placeholder importer used empty multi-sprite mode (fixed to Single with missing-reference repair); two test-harness assumptions about serialized null offers/camera transition frames were corrected; the headless UI test was given an actual rendered Canvas. No failing tests were disabled.

Rendered player captures are in `Validation/PlayerSmoke/01-menu.png` through `05-crowded.png`. Menu, city shop, battlefield and pause captures were visually inspected. This inspection found and fixed the menu paragraph container's missing width control. Shop stat labels were also made readable and cooldown reductions show a negative duration percentage. The harness explicitly renders the same scene/Canvas into a texture because Windows skips normal rendering for a hidden window. This is a rendering/layout check, not manual mouse playtesting. The recorded hidden-window update timings in `player-smoke.txt` **are not rendered FPS** and do not establish PC/mobile performance.

## Reproduce

With Unity closed, use the installed editor executable and this project path:

```text
Unity.exe -batchmode -nographics -quit -projectPath <project> -executeMethod BeatWizards.Editor.PrototypeSetup.CreateMissing -logFile <project>/Validation/setup.log
Unity.exe -batchmode -nographics -projectPath <project> -runTests -testPlatform EditMode -testResults <project>/Validation/editmode.xml -logFile <project>/Validation/editmode.log
Unity.exe -batchmode -projectPath <project> -runTests -testPlatform PlayMode -testResults <project>/Validation/playmode.xml -logFile <project>/Validation/playmode.log
Unity.exe -batchmode -nographics -quit -projectPath <project> -executeMethod BeatWizards.Editor.PrototypeSetup.BuildWindows -logFile <project>/Validation/windows-build.log
```

The development player accepts `-bw-smoke <absolute-output-folder>` to run a menu/shop/combat/pause/crowd capture sequence with isolated saves and no records. Normal launches do not run this harness.

## Assumptions and remaining validation

- Balance remains the requested seed baseline. The 2–4-purchases-per-visit target, repair economy and full difficulty progression need a human playthrough; no values were secretly tuned around the automated tests.
- Final boss uses fixed Fire affinity and editable fire-imp reinforcements. The original town name remains Gimsgil. Interest is disabled. Normal waves end only after scheduled/living actors and outstanding boss projectiles are gone.
- Exact hardware audio latency, hearing the synchronized stems, keyboard remapping on physical hardware, sustained multitouch and an actual mobile safe-area layout have not been manually verified. Automated raycasts do not substitute for a device test.
- No final art, authored animation clips or music stems are supplied. Placeholder feedback uses shapes/bob/lines and optional replaceable VFX slots. Custom optional VFX prefabs instantiate per effect; built-in placeholder feedback is pooled.
- Inspector acceptance is automated asset mutation/behavior validation, not a click-by-click manual edit of every field. Every individual balance coefficient has not been separately tested. Presentation and content references require normal Unity assignment when replacing assets.
- Test coverage is functional, not a proof of every possible reaction cascade, extreme Endless numerical limit, filesystem failure timing or save corruption shape. Save files are local JSON, not tamper-proof.
- No online services, monetization, publishing, final boss lore, cosmetics or final content are included, as requested.

## Changes and rollback

New gameplay/content lives under `Assets/BeatWizards`; TMP default resources are under `Assets/TextMesh Pro`. `Docs/AI/UnityProjectContext.md` records onboarding. `CHANGED_FILES.txt` lists added and modified files, including `.meta` files.

Changed existing configuration: `Packages/manifest.json`, `Packages/packages-lock.json`, `ProjectSettings/EditorBuildSettings.asset` and `ProjectSettings/ProjectSettings.asset`. Required changes add Input System/uGUI/Test Framework, make the prototype the build scene, enable Input System, set product title to **Beat Wizards**, and disable portrait rotation. Unity also normalizes several formerly blank platform defaults when saving PlayerSettings; see the Git diff. `ProjectSettings/SceneTemplateSettings.json` is editor-generated.

No commit, push or publication was performed. Existing Git history provides the baseline; no existing assets or GUIDs were replaced.
