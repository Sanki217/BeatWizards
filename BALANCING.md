# Inspector balancing index

All paths below are under `Assets/BeatWizards/`. Select `.asset` files in Project view. Values are fractions (`0.10 = 10%`) unless explicitly noted. Definitions are read into new casts, waves or runs; changes do not retroactively alter already snapshotted hits. Asset seeds are creation defaults only.

| Domain | Exact asset / scene component | Inspector group and units |
|---|---|---|
| Content list | `Data/GameConfig.asset` | Content: direct arrays of spells, enemies, bosses, waves, mages, upgrades; reaction/difficulty/achievement references |
| Opening flow | GameConfig | Economy → Pre Wave Shop is disabled: a new run enters wave 1 directly; the shop opens after wave 1 |
| Grading | GameConfig | Rhythm: Perfect/Good Seconds, Minimum Window Gap Seconds, grade damage multipliers; timing upgrade width is relative |
| Streak | GameConfig | Rhythm → Streak Coefficient, used in `1 + coefficient × sqrt(streak) × (1 + upgrade)` |
| Overdrive | GameConfig | Rhythm → threshold points, duration beats, damage/charge/cooldown multipliers |
| Cooldowns | GameConfig | Rhythm → Single/Area/Utility Cooldown Beats, Minimum Cooldown Beats, Maximum Cooldown Reduction; floor precedes Overdrive. HUD converts remaining beats to seconds and rounds up to whole seconds |
| Ultimate | GameConfig | Rhythm → Charge Capacity, Charge Per Hp (actual HP removed), Initial Charge, Ultimate Damage Charges. Defaults: 100 capacity / 0.005 per HP = 20,000 damage before charge bonuses |
| Affinity | GameConfig | Combat → five damage-taken multipliers, same/opposing lesser/greater and neutral |
| Status | GameConfig | Combat → Burn/Freeze/Shock/Stun Seconds, raw Burn DPS fraction, slow/amp/move fractions, standard Freeze cap |
| Boss control | GameConfig | Combat → Mini/Major Slow, Stun and Knockback multipliers; Major Stun Recovery Beats |
| Chain guard | GameConfig | Combat → Maximum Chain Depth / Events; emergency bounds warn rather than hang |
| Wall | GameConfig | Combat → Wall Max Hp, starting fraction, minimum max HP and mitigation cap; regen amount comes from upgrade 33 |
| Individual spells | `Data/Spells/*.asset` (16) | Raw Damage is HP or DPS; Radius/Width/Range in world units; Minimum Travel Seconds, Duration Seconds, Speed in units/s, knockback world units, status |
| Spell special cases | Same assets | Secondary Count/Damage/Radius/Offset/Delay Beats, Chain Start/Jump Radius, Final Radius, Shield Hp, Ignore Affinity, Execute Ordinary, Occupied Target Chance. Tuning Notes documents applicability |
| Wind area timing | `Data/Spells/ChainLightning.asset` | Chain Delay Beats = 1. Wait at least one beat from input, then resolve the full chain on a whole beat. A cast at beat 4 hits at 5; a cast at 4.2 hits at 6. Cooldown starts on cast |
| Reactions | `Data/ReactionData.asset` | Twelve Pairs: Existing Status + Incoming Element, Result Status, damage/duration/strength/tick multipliers, radius world units, impact count, delay beats, full Freeze, VFX/audio |
| Enemy baseline | `Data/Enemies/*.asset` (12) | HP, Speed units/s, raw Attack Damage, Attack Range world units, Attack Interval Beats, Flying/Ranged, Element and Greater Affinity |
| Enemy appearance | Same assets; `Prefabs/Enemy.prefab` | Sprite, Visual Size, Tint, optional animation/audio; Hitbox Radius is independent. Status changes body color; the legacy overhead marker is disabled |
| Status VFX | GameConfig | Presentation → Status Visual Prefabs: optional looping prefabs in Burn / Freeze / Shock / Stun order. Attached to the enemy visual, cached per pooled enemy, disabled on status removal, death or reuse. Slots are empty until art is supplied |
| Damage numbers | GameConfig | Presentation → Damage Text Base Height, Height Step, Horizontal Spacing, Height Slots, Seconds and Rise. Prefer free vertical slots near each hit, then adjacent columns |
| Bosses | `Data/Bosses/*.asset` (4) | Same enemy fields plus boss identity, Major Boss, telegraph beats, projectile interval/travel beats/HP/damage/radius, reinforcement data/count/interval beats |
| Waves | `Data/Waves/Wave01.asset` through `Wave20.asset` | Nominal Seconds, enemy/count Entries, boss reference and time fraction, Burst Minimum/Maximum/Every Seconds, Shuffle, HP multiplier, optional Reward Override (negative uses shared budget) |
| Difficulty | `Data/DifficultyData.asset` | Ten Entries: BPM and enemy HP multiplier; no separate runtime table |
| Mage mechanics | `Data/Mages/{Pyromancer,Cryomancer,Stormcaller,Geomancer,Chronomancer}.asset` | Per-mage passive groups, weakness element/fraction, base damage multiplier, override thresholds/durations, unlock achievement ID, sprite/icon/theme slots |
| Upgrades | `Data/Upgrades/01_ArcanePower.asset` through `40_Cataclysm.asset` | Modifiers enum + Amount, Fixed Tradeoff, Choose Element, min/max rarity indices, Stack Limit (zero unlimited), Unlock Achievement. Descriptions shown in shop are computed from applied values |
| Rarity | GameConfig | Economy → Rarities: multiplier, initial/final weights and base gold price; Rarity Final Wave controls interpolation |
| Starting shop | GameConfig | Economy → Starting Gold, Pre Wave Shop, Offer Count (supplied UI has four slots), Boss Choice Count |
| Rewards | GameConfig | Economy → Base Budget, Budget Per Wave, Completion/Kill/Wall/Rhythm Shares, Good Accuracy Weight; Prosperity multiplies once |
| Prices | GameConfig | Economy → Inflation Per Wave, Maximum Discount, Minimum Price; locked offers reprice at the upcoming wave |
| Rerolls | GameConfig | Economy → Reroll Base/Increment, Minimum Reroll Price, Discount Rerolls toggle. Price scales by remaining items / total slots; no purchase surcharge. First reroll: 20/15/10/5/5 G with 4/3/2/1/0 items |
| Repairs | GameConfig | Economy → Repair Gold Per Percent (1 means 1 G per 1% max HP), Repair Button Fraction; full/partial buttons cap to missing HP and funds |
| Boss rewards | GameConfig | Economy → Boss Reward Rarities (zero-based indices), Boss Choice Count; generated choices persist until selected |
| Interest | GameConfig | Economy → Interest Enabled and Interest Fraction; disabled by default |
| Score/rank | GameConfig | Scoring → weights, reaction/streak targets, maximum normalized score, numeric scale, difficulty increment, rank thresholds/labels |
| Achievements | `Data/AchievementData.asset` | Entries: ID, label, trigger, numeric target, mage unlock ID; upgrade unlock IDs live on UpgradeData |
| Endless | GameConfig | Endless → BPM increment/cap, HP/count geometric multipliers, starting/count safety cap, duration seconds range, boss cadence/rotation, enemy pool, burst settings and boss time fraction |
| Field | GameConfig | Field → Bounds, ground/flying heights, spawn/wall X in world units, initial enemy pool size |
| UI/VFX readability | GameConfig | Presentation → element colors, camera speed/positions/size, pulse/bob/flash, effect/text/lift times, pool sizes, beam width, opacity and HUD refresh |
| Audio | Scene `Beat Wizards` → MusicController | Sources/clips, Base BPM, Fade Seconds, layer/click volume, wave-tier entry points, accent cadence and DSP scheduling lead. Click Volume now 0.9; scheduling lookahead 0.5 seconds; preloaded PCM test tones |
| Input | `Data/Controls.inputactions`; scene InputController | Action bindings, explicit EventSystem reference; runtime rebindings saved in profile |
| Safe area/UI | Scene `UI/Safe Area`; `Beat Wizards` → GameUI | All TMP/button/slider refs, tick spacing, selection scale and manual latency range; Canvas Scaler reference 1600×900 |
| City ambience | Scene `Gimsgil Townsfolk` → CityAmbient | Speech lines, talk seconds, bob speed/height, people and label references |

Shared status data is canonical; a spell supplies its raw applying damage and status identity. Positive cooldown stats mean reduction. Fortification is **percentage points**; Regeneration is a **fraction of maximum HP per combat beat**. Max-HP changes preserve the current health fraction. Trade-offs have fixed amounts independent of rarity.

After changing data, begin a new run for starting values, start a new wave for wave/enemy composition, or cast again for offensive snapshots. For existing spawned enemies, their HP was fixed at spawn. Run tests after changing safety limits or structural content IDs. Keep stable IDs intact if you want old saves to remain compatible.

Latest tuning: enemy/boss HP ×6 original, movement ×0.5 original. Ordinary wave counts are halved from the preceding revision (approximately ×1.5 original), with odd wave totals rounded up. Wave 1 has 36 enemies. Reinforcements are 3 per summon; Endless Starting Count / Maximum Spawn Count are 150 / 1200. Boss encounters still contain one boss.

Fireball/Ice Bolt Minimum Travel Seconds are 0.225/0.21875. Ice Bolt's previous 0.175 s divided by 0.8 gives its new travel time: 20% less speed, 25% more travel time. **Stretch Travel To Beat** remains disabled on these two assets. Damage still resolves on the aligned beat; other spells retain stretched travel by default.

Wind Blast uses **Knockback = 12** as total outward displacement over **Duration Seconds = 3**, before Wind Knockback upgrades and boss resistance. The continuous gust has no distance falloff and also pushes enemies entering during its lifetime. Normal enemy movement and field boundaries affect net displacement. Knockback damage is accumulated and resolved on beats and at expiry.

Ultimate tuning, all lasting 5 seconds: Blizzard 36 HP/s (−20%); Flame Channel 600 HP/s (×5), width 3; Thunderstorm 700 boss damage per strike (×5), radius 2.4, 3 strikes per beat; Pillar Eruption 475 per hit (×5), radius 1.8, 4 pillars per beat. Thunderstorm retains ordinary-enemy execution. **Secondary Count** controls strikes per beat for Thunderstorm and Pillar Eruption; **Occupied Target Chance** is 1 on both.
