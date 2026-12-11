using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace BeatWizards
{
    public sealed class GameUI : MonoBehaviour
    {
        [SerializeField] public GameFlow flow;
        [Header("Scene UI references")]
        public RectTransform safeArea;
        public GameObject modal, shopPanel, combatPanel, settingsPanel;
        public TMP_Text heading, body, hud, notification, shopHeading, shopStats;
        public Button[] actionButtons; public TMP_Text[] actionLabels;
        public Button[] elementButtons, categoryButtons; public TMP_Text[] elementLabels, categoryLabels;
        public Button[] buyButtons, lockButtons; public TMP_Text[] offerLabels, buyLabels, lockLabels;
        public Button startWave, reroll, repairPartial, repairFull, pause;
        public TMP_Text rerollLabel;
        public Slider masterSlider, musicSlider, effectsSlider, latencySlider;
        public Toggle flashesToggle, shakeToggle, numbersToggle, metronomeToggle;
        public TMP_Text latencyLabel;
        public RectTransform[] beatTicks;
        public Image overdriveTint;
        [Header("Presentation tuning")]
        public float beatTickSpacing = 70, selectedScale = 1.08f;
        public float manualLatencyRangeMs = 250;
        private string panel = "";
        private string renderedKey;
        private double nextRefresh;
        private string chosenMage;
        private int chosenDifficulty;
        private Rect lastSafe;
        private bool updatingSettings;
        public void Initialize()
        {
            for (int i = 0; i < 4; i++)
            {
                int index = i; elementButtons[i].onClick.AddListener(() => flow.caster.SelectElement(index));
                categoryButtons[i].onClick.AddListener(() => flow.caster.SelectCategory(index));
            }
            for (int i = 0; i < buyButtons.Length; i++)
            {
                int index = i; buyButtons[i].onClick.AddListener(() => { flow.shop.Buy(index); Invalidate(); });
                lockButtons[i].onClick.AddListener(() => { flow.shop.ToggleLock(index); Invalidate(); });
            }
            startWave.onClick.AddListener(flow.StartNextWave);
            reroll.onClick.AddListener(() => { flow.shop.Reroll(); Invalidate(); });
            repairPartial.onClick.AddListener(() => { flow.shop.Repair(false); Invalidate(); });
            repairFull.onClick.AddListener(() => { flow.shop.Repair(true); Invalidate(); });
            pause.onClick.AddListener(flow.PauseToggle);
            masterSlider.onValueChanged.AddListener(value => ChangeSetting(() => flow.profile.settings.master = value));
            musicSlider.onValueChanged.AddListener(value => ChangeSetting(() => flow.profile.settings.music = value));
            effectsSlider.onValueChanged.AddListener(value => ChangeSetting(() => flow.profile.settings.effects = value));
            latencySlider.minValue = -manualLatencyRangeMs; latencySlider.maxValue = manualLatencyRangeMs;
            latencySlider.onValueChanged.AddListener(value => ChangeSetting(() => flow.profile.settings.latencyMilliseconds = value));
            flashesToggle.onValueChanged.AddListener(value => ChangeSetting(() => flow.profile.settings.flashes = value));
            shakeToggle.onValueChanged.AddListener(value => ChangeSetting(() => flow.profile.settings.shake = value));
            numbersToggle.onValueChanged.AddListener(value => ChangeSetting(() => flow.profile.settings.damageNumbers = value));
            metronomeToggle.onValueChanged.AddListener(value => ChangeSetting(() => flow.profile.settings.metronome = value));
            Invalidate();
        }
        private void ChangeSetting(Action change) { if (updatingSettings) return; change(); flow.SaveProfile(); }
        private void Invalidate() { renderedKey = null; nextRefresh = 0; }
        public void ClosePanel() { panel = ""; Invalidate(); }
        public void ShowSelection() { panel = "mages"; Invalidate(); }
        private void Open(string name) { panel = name; Invalidate(); }
        public void Refresh()
        {
            if (flow.profile == null) return;
            if (lastSafe != Screen.safeArea)
            {
                lastSafe = Screen.safeArea; safeArea.anchorMin = new Vector2(lastSafe.xMin / Screen.width, lastSafe.yMin / Screen.height);
                safeArea.anchorMax = new Vector2(lastSafe.xMax / Screen.width, lastSafe.yMax / Screen.height);
            }
            double beat = flow.clock.Bpm > 0 ? (flow.Playing || flow.input.Calibrating ? flow.clock.DspToBeat(AudioSettings.dspTime - flow.profile.settings.latencyMilliseconds / 1000) : flow.clock.Beat) : 0;
            for (int i = 0; i < beatTicks.Length; i++) beatTicks[i].anchoredPosition = new Vector2((i - beatTicks.Length / 2 - (float)(beat - Math.Floor(beat))) * beatTickSpacing, 0);
            float pulse = 1 + flow.config.presentation.beatPulse * (float)Math.Pow(1 - (beat - Math.Floor(beat)), 2);
            for (int i = 0; i < 4; i++)
            {
                elementButtons[i].transform.localScale = Vector3.one * pulse * (flow.caster.SelectedElement == i ? selectedScale : 1);
                categoryButtons[i].transform.localScale = Vector3.one * pulse * (flow.caster.SelectedCategory == i ? selectedScale : 1);
            }
            Color tint = overdriveTint.color; tint.a = flow.Playing && flow.rhythm.Overdrive && flow.profile.settings.flashes ? flow.config.presentation.overdriveFlashOpacity : 0; overdriveTint.color = tint;
            if (Time.unscaledTimeAsDouble < nextRefresh) return;
            nextRefresh = Time.unscaledTimeAsDouble + flow.config.presentation.hudRefreshSeconds;
            notification.text = flow.Notification ?? "";
            combatPanel.SetActive(flow.State == FlowState.Wave && !flow.Paused);
            pause.gameObject.SetActive(flow.State == FlowState.Wave || flow.State == FlowState.City);
            bool city = flow.State == FlowState.City && !flow.Paused && panel == "" && flow.run.bossOffers.Count == 0;
            shopPanel.SetActive(city);
            if (flow.run != null)
            {
                hud.text = $"BEAT WIZARDS    Wave {flow.run.wave}{(flow.run.endless ? " · ENDLESS" : "")}    {flow.run.gold} G    Wall {flow.wall.Health:0}/{flow.stats.MaximumWall:0}    Shield {flow.wall.Shield:0}\nUltimate {flow.caster.Charge:0}/{flow.config.rhythm.chargeCapacity:0}    Streak {flow.rhythm.Streak}    {flow.rhythm.LastGrade}    {(flow.rhythm.Overdrive ? "OVERDRIVE " + Math.Max(0, flow.rhythm.OverdriveEnd - flow.clock.Beat).ToString("0.0") + " beats" : "")}    Remaining {flow.waves.Living + flow.waves.Pending}";
                for (int i = 0; i < 4; i++)
                {
                    elementLabels[i].text = ((Element)i) + "\n" + flow.input.Binding("Element" + i);
                    double cooldownSeconds = i < 3 ? flow.caster.Remaining(i) * flow.clock.Period : 0;
                    categoryLabels[i].text = ((Category)i) + "\n" + (i == 3 ? (flow.caster.Charge >= flow.config.rhythm.chargeCapacity ? "READY" : flow.caster.Charge.ToString("0") + "%") : cooldownSeconds > 1e-9 ? Math.Ceiling(cooldownSeconds).ToString("0") + " s" : flow.input.Binding("Category" + i));
                    categoryButtons[i].image.color = i == flow.caster.SelectedCategory ? new Color(.3f,.6f,.7f) : new Color(.15f,.2f,.3f);
                }
                if (city) RenderShop();
            }
            else hud.text = "BEAT WIZARDS · Defend Gimsgil to the beat";
            string key = flow.State + ":" + flow.Paused + ":" + flow.CameraReady + ":" + panel + ":" + (flow.run?.bossOffers.Count ?? 0);
            if (key != renderedKey) { renderedKey = key; RenderModal(); }
            latencyLabel.text = $"Latency: {flow.profile.settings.latencyMilliseconds:+0;-0;0} ms (subtract late input)";
        }
        private void RenderShop()
        {
            shopHeading.text = $"GIMSGIL · Prepare for wave {flow.run.wave} · {flow.run.gold} G";
            shopStats.text = (flow.run.rewardBreakdown ?? "Choose upgrades, then start the next wave.") + "\n" + flow.stats.Summary();
            for (int i = 0; i < buyButtons.Length; i++)
            {
                Offer offer = i < flow.run.offers.Count ? flow.run.offers[i] : null;
                bool exists = offer != null && !string.IsNullOrEmpty(offer.upgradeId);
                offerLabels[i].text = flow.shop.Description(offer);
                buyLabels[i].text = exists ? "Buy · " + flow.shop.Price(offer) + " G" : "Sold";
                lockLabels[i].text = exists && offer.locked ? "Locked ✓" : "Lock";
                buyButtons[i].interactable = flow.CityReady && exists && flow.run.gold >= flow.shop.Price(offer);
                lockButtons[i].interactable = flow.CityReady && exists;
            }
            rerollLabel.text = "Reroll · " + flow.shop.RerollPrice() + " G";
            reroll.interactable = flow.shop.CanReroll;
            startWave.interactable = repairPartial.interactable = repairFull.interactable = flow.CityReady;
        }
        private int actionIndex;
        private void Begin(string title, string text)
        {
            modal.SetActive(true); settingsPanel.SetActive(false); heading.text = title; body.text = text; actionIndex = 0;
            foreach (Button button in actionButtons) { button.gameObject.SetActive(false); button.onClick.RemoveAllListeners(); button.interactable = true; }
        }
        private void Action(string label, UnityEngine.Events.UnityAction action, bool enabled = true)
        {
            int i = actionIndex++; if (i >= actionButtons.Length) return;
            actionButtons[i].gameObject.SetActive(true); actionButtons[i].interactable = enabled; actionLabels[i].text = label;
            actionButtons[i].onClick.AddListener(action);
        }
        private void RenderModal()
        {
            modal.SetActive(false); settingsPanel.SetActive(false);
            if (panel == "achievements")
            {
                StringBuilder text = new StringBuilder(); foreach (AchievementEntry a in flow.config.achievements.entries) text.Append(flow.profile.achievements.Contains(a.id) ? "✓ " : "○ ").Append(a.label).Append('\n');
                Begin("Achievements", text.ToString()); Action("Back", ClosePanel); return;
            }
            if (panel == "records")
            {
                StringBuilder text = new StringBuilder(); foreach (Record r in flow.profile.records) text.Append($"{r.mageId} · difficulty {r.difficulty + 1} · {(r.endless ? "Endless" : "Standard")} · {r.rank} {r.score:0}\nWave {r.wave} · streak {r.streak} · max hit {r.maxHit:0} · damage {r.damage:0}\n\n");
                Begin("Local records", text.Length > 0 ? text.ToString() : "Your completed runs will appear here."); Action("Back", ClosePanel); return;
            }
            if (panel == "settings")
            {
                Begin("Settings", "Use Space to tap along during calibration. Latency correction affects input grading and the beat marker. Rebinding applies to keyboard selection and pause.");
                settingsPanel.SetActive(true); updatingSettings = true;
                SettingsData s = flow.profile.settings; masterSlider.value = s.master; musicSlider.value = s.music; effectsSlider.value = s.effects; latencySlider.value = (float)s.latencyMilliseconds;
                flashesToggle.isOn = s.flashes; shakeToggle.isOn = s.shake; numbersToggle.isOn = s.damageNumbers; metronomeToggle.isOn = s.metronome; updatingSettings = false;
                Action("Calibrate (Space)", flow.input.StartCalibration, flow.State != FlowState.Wave); Action("Rebind keys", () => Open("rebind")); Action("Back", ClosePanel); return;
            }
            if (panel == "rebind")
            {
                Begin("Rebind keyboard", "Choose an action, then press the replacement key. Escape cancels.");
                for (int i = 0; i < 4; i++) { int index = i; Action(((Element)i) + " · " + flow.input.Binding("Element" + i), () => flow.input.Rebind("Element" + index)); }
                for (int i = 0; i < 4; i++) { int index = i; Action(((Category)i) + " · " + flow.input.Binding("Category" + i), () => flow.input.Rebind("Category" + index)); }
                Action("Pause · " + flow.input.Binding("Pause"), () => flow.input.Rebind("Pause")); Action("Back", () => Open("settings")); return;
            }
            if (panel == "confirmNew")
            { Begin("Replace active run?", "Starting a new run replaces your current restart snapshot. Your unlocks and records are kept."); Action("Replace and choose mage", () => { ClosePanel(); flow.ShowSelection(); }); Action("Cancel", ClosePanel); return; }
            if (panel == "mages")
            {
                Begin("Choose your mage", string.IsNullOrEmpty(flow.profile.firstMage) ? "Your first confirmed choice unlocks that mage permanently. The others unlock through achievements." : "All mages share the same sixteen spells.");
                foreach (MageData mage in flow.config.mages)
                {
                    MageData choice = mage; bool unlocked = string.IsNullOrEmpty(flow.profile.firstMage) || flow.profile.mages.Contains(mage.id);
                    Action(mage.displayName + (unlocked ? "" : " · " + mage.unlockAchievement), () => { chosenMage = choice.id; Open("mageDetails"); }, unlocked);
                }
                Action("Back to menu", flow.ReturnToMenu); return;
            }
            if (panel == "mageDetails")
            { MageData mage = flow.config.Mage(chosenMage); Begin(mage.displayName, mage.description); Action("Choose difficulty", () => Open("difficulty")); Action("Back", () => Open("mages")); return; }
            if (panel == "difficulty")
            {
                Begin("Choose difficulty", "Enemy counts stay fixed. Higher tempo shortens attacks and cooldowns; enemies gain health.");
                for (int i = 0; i < flow.config.difficulties.entries.Count; i++) { int index = i; DifficultyEntry entry = flow.config.difficulties.entries[i]; Action($"{i + 1} · {entry.bpm} BPM · {entry.enemyHpMultiplier:0.##}× HP", () => { chosenDifficulty = index; Open("confirmMage"); }, i < flow.profile.unlockedDifficulty); }
                Action("Back", () => Open("mages")); return;
            }
            if (panel == "confirmMage")
            { Begin("Ready to defend Gimsgil?", flow.config.Mage(chosenMage).displayName + " · difficulty " + (chosenDifficulty + 1) + (string.IsNullOrEmpty(flow.profile.firstMage) ? "\nThis confirms your permanent first mage unlock." : "")); Action("Start run", () => { ClosePanel(); flow.NewRun(chosenMage, chosenDifficulty); }); Action("Back", () => Open("difficulty")); return; }
            if (flow.Paused)
            { Begin("Paused", flow.stats.Summary()); Action("Resume", flow.PauseToggle); Action("Settings", () => Open("settings")); Action("Save & main menu", flow.ReturnToMenu); return; }
            switch (flow.State)
            {
                case FlowState.MainMenu:
                    Begin("BEAT WIZARDS", "Learn the elements. Master the beat. Defend Gimsgil.\n\nChoose an element and category in either order, then click the battlefield. Perfect timing strengthens your spells.");
                    Action("New run", () => { if (flow.HasContinue) Open("confirmNew"); else flow.ShowSelection(); });
                    Action("Continue", () => { ClosePanel(); flow.Continue(); }, flow.HasContinue);
                    Action("Achievements", () => Open("achievements")); Action("Records", () => Open("records")); Action("Settings", () => Open("settings")); Action("Quit", Application.Quit); break;
                case FlowState.City:
                case FlowState.VictoryChoice:
                    if (flow.run.bossOffers.Count > 0)
                    {
                        StringBuilder choices = new StringBuilder("One upgrade, applied immediately. Your choices are saved.\n\n");
                        foreach (Offer offer in flow.run.bossOffers) choices.Append(flow.shop.Description(offer)).Append("\n\n");
                        Begin("Choose a free boss reward", choices.ToString());
                        for (int i = 0; i < flow.run.bossOffers.Count; i++) { int index = i; Action(flow.config.Upgrade(flow.run.bossOffers[i].upgradeId).displayName, () => { flow.shop.ChooseBoss(index); Invalidate(); }, flow.CityReady); }
                    }
                    else if (flow.State == FlowState.VictoryChoice)
                    { Begin("Gimsgil is saved", Results()); Action("Continue into Endless", () => flow.ChooseEndless(true), flow.CityReady); Action("Finish victorious", () => flow.ChooseEndless(false), flow.CityReady); }
                    break;
                case FlowState.Results: Begin(flow.ResultTitle ?? "Run complete", Results()); Action("Main menu", flow.ReturnToMenu); Action("Records", () => Open("records")); break;
            }
        }
        private string Results()
        {
            Metrics m = flow.run.endless ? flow.run.endlessMetrics : flow.run.metrics;
            double normalized = Progress.Normalized(flow.config, m, flow.progress.NormalEnemyCount(), flow.run.endless);
            StringBuilder result = new StringBuilder($"{flow.progress.Rank(normalized)} · {normalized:0.0}% · Score {normalized * flow.config.scoring.numericScale * (1 + flow.config.scoring.difficultyIncrement * flow.run.difficulty):0}\nWaves {m.completedWaves} · {m.duration:0}s combat · Kills {m.kills}\nPerfect {m.grades[0]} · Good {m.grades[1]} · Offbeat {m.grades[2]} · Accuracy {m.Accuracy(flow.config.economy.goodAccuracyWeight):P1}\nReactions {m.reactions} · Chain {m.longestChain} · Streak {m.highestStreak}\nGold earned {m.goldEarned} · spent {m.goldSpent} · upgrades {m.purchases}\n");
            for (int i = 0; i < 4; i++) result.Append($"{(Element)i}: {m.damage[i]:0} HP removed\n");
            for (int i = 0; i < 16; i++) if (m.spellCasts[i] > 0) result.Append($"{(Element)(i / 4)} {(Category)(i % 4)}: {m.spellCasts[i]} casts\n");
            return result.ToString();
        }
    }
}
