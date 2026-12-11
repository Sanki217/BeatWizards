using System;
using UnityEngine;
namespace BeatWizards
{
    public sealed class GameFlow : MonoBehaviour
    {
        [Header("Explicit scene wiring")]
        public GameConfig config;
        public BeatClock clock;
        public Rhythm rhythm;
        public PlayerStats stats;
        public SpellCaster caster;
        public Combat combat;
        public WaveManager waves;
        public Wall wall;
        public Shop shop;
        public Progress progress;
        public MusicController music;
        public InputController input;
        public GameUI ui;
        public Effects effects;
        public Camera gameCamera;
        public SpriteRenderer mageVisual;
        [NonSerialized] public ProfileData profile;
        [NonSerialized] public RunData run;
        [NonSerialized] public RunRandom random;
        public SaveGame saves { get; private set; }
        public FlowState State { get; private set; } = FlowState.MainMenu;
        public bool Paused { get; private set; }
        public bool CameraReady { get; private set; }
        public bool Playing => State == FlowState.Wave && !Paused && !startingWave;
        public bool InputReady => Playing && CameraReady && clock.Running;
        public bool CityReady => !Paused && CameraReady && (State == FlowState.City || State == FlowState.VictoryChoice);
        public bool HasContinue => savedRun != null && !savedRun.ended;
        public WaveData CurrentWave { get; private set; }
        public string Notification { get; private set; }
        public string ResultTitle { get; private set; }
        private RunData savedRun;
        private bool startingWave;
        private int[] waveGrades = new int[3];
        private Vector3 cameraTarget;
        private Vector3 shakeOffset;
        private double shakeUntil;
        public void Shake(float seconds) { shakeUntil = clock.Beat + seconds / clock.Period; }
        private void Start()
        {
            saves = new SaveGame(System.IO.Path.Combine(Application.persistentDataPath, "BeatWizards"));
            profile = saves.LoadProfile(); savedRun = saves.LoadRun();
            if (savedRun != null && !string.IsNullOrEmpty(savedRun.pendingEvent)) { run = savedRun; CompletePendingEvent(); }
            if (savedRun != null && !ValidContent(savedRun)) { Notify("Saved run references unavailable content; its file has been preserved."); savedRun = null; }
            clock.AdvanceSeconds = Advance; clock.OnBeat = OnBeat;
            cameraTarget = config.presentation.cityCamera; gameCamera.transform.position = cameraTarget; CameraReady = true;
            music.Initialize(); input.Initialize(); effects.Initialize(); waves.WarmPool();
            if (!string.IsNullOrEmpty(saves.Warning)) Notify(saves.Warning);
            ui.Initialize();
        }
        private bool ValidContent(RunData data)
        {
            if (!config.Mage(data.mageId) || data.difficulty >= config.difficulties.entries.Count) return false;
            foreach (Purchase p in data.purchases) if (!config.Upgrade(p.upgradeId) || p.rarity < 0 || p.rarity >= config.economy.rarities.Count) return false;
            return true;
        }
        public void SetSaveFolderForTests(string path)
        { saves = new SaveGame(path); profile = saves.LoadProfile(); savedRun = saves.LoadRun(); input.ApplyBindings(); }
        private void Update()
        {
            if (profile == null) return;
            if (!Paused)
            {
                gameCamera.transform.position = Vector3.MoveTowards(gameCamera.transform.position - shakeOffset, cameraTarget, config.presentation.cameraSpeed * Time.unscaledDeltaTime);
                CameraReady = Vector3.Distance(gameCamera.transform.position, cameraTarget) < 1e-4;
                shakeOffset = Playing && profile.settings.shake && clock.Beat < shakeUntil ? Vector3.up * config.presentation.cameraShake * (float)Math.Sin(clock.Beat * Math.PI * 2) : Vector3.zero;
                gameCamera.transform.position += shakeOffset;
                if (startingWave && CameraReady) BeginWaveNow();
            }
            if (Playing) { clock.Tick(AudioSettings.dspTime); waves.CheckComplete(); }
            input.Process(); music.Refresh(); ui.Refresh();
        }
        private void Advance(double seconds)
        {
            if (!Playing) return;
            run.metrics.duration += seconds; if (run.endless) run.endlessMetrics.duration += seconds;
            wall.Advance(); waves.Advance(seconds); if (Playing) caster.Advance(seconds);
        }
        private void OnBeat(long beat)
        { if (!Playing) return; wall.Beat(); waves.Beat(); }
        public void ShowSelection() { if (State == FlowState.MainMenu) { State = FlowState.Selection; ui.ShowSelection(); } }
        public void NewRun(string mageId, int difficulty, bool debug = false)
        {
            if (difficulty < 0 || difficulty >= config.difficulties.entries.Count || (!debug && difficulty >= profile.unlockedDifficulty)) return;
            MageData mage = config.Mage(mageId); if (!mage) return;
            if (!debug && !string.IsNullOrEmpty(profile.firstMage) && !profile.mages.Contains(mageId)) return;
            if (!debug && string.IsNullOrEmpty(profile.firstMage)) { profile.firstMage = mageId; profile.mages.Add(mageId); SaveProfile(); }
            run = new RunData { id = Guid.NewGuid().ToString("N"), mageId = mageId, difficulty = difficulty,
                randomState = (uint)DateTime.UtcNow.Ticks | 1, gold = config.economy.startingGold, charge = config.rhythm.initialCharge, debug = debug };
            random = new RunRandom(run.randomState); stats.Rebuild(run);
            wall.Restore(stats.MaximumWall * config.combat.wallStartingFraction);
            clock.Clear(); clock.StartClock(config.difficulties.entries[difficulty].bpm, AudioSettings.dspTime); clock.Pause();
            rhythm.Restore(run); caster.Restore(run); if (mage.sprite) mageVisual.sprite = mage.sprite;
            State = FlowState.City; run.state = State; cameraTarget = config.presentation.cityCamera;
            if (config.economy.preWaveShop) { shop.NewVisit(); SaveCheckpoint(); }
            else QueueNextWave();
        }
        public void Continue()
        {
            savedRun = saves.LoadRun(); if (savedRun == null || savedRun.ended || !ValidContent(savedRun)) return;
            run = savedRun; random = new RunRandom(run.randomState); stats.Rebuild(run); wall.Restore(run.wallHealth);
            if (!string.IsNullOrEmpty(run.pendingEvent)) CompletePendingEvent();
            clock.Clear(); clock.StartClock(Bpm(), AudioSettings.dspTime); clock.Pause(); rhythm.Restore(run); caster.Restore(run);
            if (stats.Mage.sprite) mageVisual.sprite = stats.Mage.sprite;
            State = run.state; Paused = false;
            if (State == FlowState.Wave) { cameraTarget = config.presentation.combatCamera; startingWave = true; }
            else cameraTarget = config.presentation.cityCamera;
        }
        public void StartNextWave()
        {
            if (!CityReady || run.bossOffers.Count > 0 || State == FlowState.VictoryChoice) return;
            QueueNextWave();
        }
        private void QueueNextWave()
        {
            rhythm.Capture(run); caster.Capture(run); run.wallHealth = wall.Health;
            run.state = State = FlowState.Wave; startingWave = true;
            cameraTarget = config.presentation.combatCamera; CameraReady = false;
            mageVisual.flipX = false; SaveCheckpoint();
        }
        private double Bpm() => Math.Min(config.endless.maximumBpm, config.difficulties.entries[run.difficulty].bpm + (run.endless ? config.endless.bpmPerWave * (run.wave - config.waves.Length) : 0));
        private void BeginWaveNow()
        {
            startingWave = false; CurrentWave = MakeWave();
            clock.Clear(); clock.StartClock(Bpm(), AudioSettings.dspTime + config.rhythm.audioStartLeadSeconds);
            rhythm.Restore(run); caster.Restore(run); waveGrades = new int[3];
            waves.Begin(); music.StartCombat();
        }
        private WaveData MakeWave()
        {
            if (!run.endless) return config.waves[Math.Min(run.wave - 1, config.waves.Length - 1)];
            WaveData wave = ScriptableObject.CreateInstance<WaveData>(); wave.hideFlags = HideFlags.DontSave;
            RunRandom generator = new RunRandom(run.randomState ^ (uint)run.wave);
            wave.nominalSeconds = generator.Between(config.endless.durationSeconds.x, config.endless.durationSeconds.y);
            wave.burstMinimum = config.endless.burstMinimum; wave.burstMaximum = config.endless.burstMaximum;
            wave.burstEverySeconds = config.endless.burstEverySeconds; wave.bossTimeFraction = config.endless.bossTimeFraction;
            int count = (int)Math.Min(config.endless.maximumSpawnCount, config.endless.startingCount * Math.Pow(config.endless.countPerWave, run.wave - config.waves.Length));
            if (count == config.endless.maximumSpawnCount) Notify("Endless spawn safety limit reached; HP and tempo continue scaling.");
            foreach (EnemyData enemy in config.endless.pool) wave.entries.Add(new WaveEntry { enemy = enemy });
            for (int i = 0; i < count; i++) wave.entries[generator.Range(wave.entries.Count)].count++;
            if (run.wave % config.endless.bossEveryWaves == 0) wave.boss = config.endless.bossRotation[((run.wave - config.waves.Length) / config.endless.bossEveryWaves - 1) % config.endless.bossRotation.Length];
            return wave;
        }
        public void CompleteWave()
        {
            if (!Playing) return;
            CompleteMetrics(run.metrics); if (run.endless) CompleteMetrics(run.endlessMetrics);
            shop.Reward(CurrentWave, waves.Killed, waves.Scheduled, waveGrades);
            bool boss = CurrentWave.boss;
            bool victory = !run.endless && run.wave == config.waves.Length;
            rhythm.Capture(run); caster.Capture(run); StopCombat();
            run.checkpoint++; run.state = State = victory ? FlowState.VictoryChoice : FlowState.City;
            if (victory) run.standardRecorded = true;
            if (!victory) run.wave++;
            cameraTarget = config.presentation.cityCamera; CameraReady = false; mageVisual.flipX = true;
            shop.NewVisit();
            if (boss) shop.MakeBossReward(Math.Max(0, Array.IndexOf(config.bosses, CurrentWave.boss)));
            PersistEvent("wave-" + run.checkpoint, victory, victory);
        }
        private void CompleteMetrics(Metrics metrics)
        { metrics.completedWaves++; metrics.wallFractionSum += wall.Fraction; metrics.minWallFraction = Math.Min(metrics.minWallFraction, wall.Fraction); }
        private void StopCombat()
        { clock.Clear(); caster.Clear(); combat.Clear(); waves.Clear(); effects.Clear(); wall.ClearShield(); music.StopCombat(); }
        public void Defeat()
        {
            if (!Playing) return;
            rhythm.Capture(run); caster.Capture(run); StopCombat(); Paused = false;
            run.ended = true; run.state = State = FlowState.Results; ResultTitle = "Gimsgil has fallen";
            PersistEvent("defeat", false, true); savedRun = null;
        }
        public void ChooseEndless(bool endless)
        {
            if (State != FlowState.VictoryChoice || !CityReady || run.bossOffers.Count > 0) return;
            if (endless) { run.endless = true; run.wave++; run.state = State = FlowState.City; SaveCheckpoint(); }
            else { run.ended = true; run.state = State = FlowState.Results; ResultTitle = "Gimsgil is saved"; SaveCheckpoint(); savedRun = null; }
        }
        public void PauseToggle()
        {
            if (State == FlowState.MainMenu || State == FlowState.Selection || State == FlowState.Results) return;
            Paused = !Paused;
            if (Paused) { if (Playing) clock.Tick(AudioSettings.dspTime); clock.Pause(); music.Pause(); }
            else if (State == FlowState.Wave && !startingWave) { clock.Resume(AudioSettings.dspTime + config.rhythm.audioStartLeadSeconds); music.StartCombat(); }
        }
        public void ReturnToMenu()
        {
            if (run != null && !run.ended && State != FlowState.Wave) SaveCheckpoint();
            StopCombat(); startingWave = false; Paused = false; State = FlowState.MainMenu;
            cameraTarget = config.presentation.cityCamera; savedRun = saves.LoadRun(); ui.ClosePanel();
        }
        public void SaveCheckpoint()
        {
            if (run == null || run.debug) return;
            run.wallHealth = wall.Health; run.randomState = random.state;
            if (State != FlowState.Wave || startingWave) { rhythm.Capture(run); caster.Capture(run); }
            try { saves.WriteRun(run); savedRun = JsonUtility.FromJson<RunData>(JsonUtility.ToJson(run)); }
            catch (Exception exception) { Notify("Save failed: " + exception.Message); Debug.LogException(exception); }
        }
        private void PersistEvent(string id, bool victory, bool record)
        {
            run.pendingEvent = id; run.pendingVictory = victory; run.pendingRecord = record;
            SaveCheckpoint(); CompletePendingEvent();
        }
        private void CompletePendingEvent()
        {
            progress.Commit(run.pendingEvent, run.pendingVictory, run.pendingRecord);
            run.pendingEvent = null;
            if (!run.debug) saves.WriteRun(run);
        }
        public void SaveProfile()
        { try { saves.WriteProfile(profile); } catch (Exception exception) { Notify("Profile save failed: " + exception.Message); Debug.LogException(exception); } }
        public void Notify(string message) { Notification = message; }
        public void AddScheduled(int count) { run.metrics.scheduled += count; if (run.endless) run.endlessMetrics.scheduled += count; }
        public void RecordKill() { waves.KillRecorded(); run.metrics.kills++; if (run.endless) run.endlessMetrics.kills++; }
        public void RecordDamage(double amount, Element element, DamageSource source)
        { DamageMetric(run.metrics, amount, element, source); if (run.endless) DamageMetric(run.endlessMetrics, amount, element, source); }
        private void DamageMetric(Metrics metric, double amount, Element element, DamageSource source)
        { if (element != Element.Neutral) metric.damage[(int)element] += amount; metric.sourceDamage[(int)source] += amount; metric.maxHit = Math.Max(metric.maxHit, amount); }
        public void RecordReaction(int chain)
        { run.metrics.reactions++; run.metrics.longestChain = Math.Max(run.metrics.longestChain, chain); if (run.endless) { run.endlessMetrics.reactions++; run.endlessMetrics.longestChain = Math.Max(run.endlessMetrics.longestChain, chain); } }
        public void RecordCast(SpellData spell, Grade grade)
        {
            int index = (int)spell.element * 4 + (int)spell.category; waveGrades[(int)grade]++;
            CastMetric(run.metrics, index, grade); if (run.endless) CastMetric(run.endlessMetrics, index, grade);
        }
        private void CastMetric(Metrics metric, int spell, Grade grade)
        { metric.grades[(int)grade]++; metric.spellCasts[spell]++; metric.highestStreak = Math.Max(metric.highestStreak, rhythm.Streak); }
        private void OnApplicationPause(bool paused) { if (paused && State == FlowState.Wave && !Paused) PauseToggle(); }
        private void OnApplicationQuit() { if (run != null && !run.ended && State != FlowState.Wave) SaveCheckpoint(); }
    }
}
