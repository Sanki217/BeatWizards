using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using BeatWizards.Editor;
namespace BeatWizards.Tests
{
    public sealed class RulesTests
    {
        private GameConfig config;
        [SetUp] public void Setup(){config=AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/BeatWizards/Data/GameConfig.asset");Assert.NotNull(config);}
        [Test] public void CompleteContentAndUniqueIds()
        {
            Assert.AreEqual(16,config.spells.Length);Assert.AreEqual(12,config.reactions.pairs.Count);Assert.AreEqual(5,config.mages.Length);Assert.AreEqual(40,config.upgrades.Length);Assert.AreEqual(12,config.enemies.Length);Assert.AreEqual(4,config.bosses.Length);Assert.AreEqual(20,config.waves.Length);Assert.AreEqual(10,config.difficulties.entries.Count);
            HashSet<string> ids=new HashSet<string>();foreach(SpellData spell in config.spells){Assert.NotNull(spell);Assert.IsTrue(ids.Add(spell.id));Assert.AreSame(spell,config.Spell(spell.element,spell.category));}
            ids.Clear();foreach(UpgradeData upgrade in config.upgrades){Assert.IsTrue(ids.Add(upgrade.id));Assert.IsNotEmpty(upgrade.modifiers);}
            ids.Clear();foreach(ReactionRule pair in config.reactions.pairs)Assert.IsTrue(ids.Add(pair.existingStatus+":"+pair.incomingElement));
            foreach(EnemyData enemy in config.enemies){Assert.NotNull(enemy.prefab);Assert.NotNull(enemy.sprite);Assert.Greater(enemy.health,0);}
            foreach(WaveData wave in config.waves)foreach(WaveEntry entry in wave.entries)Assert.NotNull(entry.enemy);
        }
        [TestCase(.060,Grade.Perfect)][TestCase(-.060,Grade.Perfect)][TestCase(.06001,Grade.Good)][TestCase(.150,Grade.Good)][TestCase(-.150,Grade.Good)][TestCase(.15001,Grade.Offbeat)]
        public void ExactTimingEdges(double error,Grade expected){Assert.AreEqual(expected,Rhythm.Judge(error,.6,.06,.15,.01,0));}
        [Test] public void ExpandedWindowsCannotReachAdjacentBeat(){Assert.AreEqual(Grade.Offbeat,Rhythm.Judge(.125,.25,.06,.15,.01,100));Assert.AreEqual(Grade.Good,Rhythm.Judge(.11,.25,.06,.15,.01,100));}
        [TestCase(100)][TestCase(160)]public void DelayedHitsAlignAfterMinimum(double bpm)
        {double period=60/bpm;double beat=2.37;double aligned=BeatClock.Align(beat,.45,period);Assert.AreEqual(Math.Floor(aligned),aligned);Assert.GreaterOrEqual((aligned-beat)*period,.45-1e-9);Assert.Less((aligned-beat)*period,.45+period);}
        [Test]public void ClockCatchesUpInStableOrderAndPausePreservesPhase()
        {
            GameObject go=new GameObject();try{BeatClock clock=go.AddComponent<BeatClock>();List<string> events=new List<string>();double seconds=0;clock.OnBeat=b=>events.Add("b"+b);clock.AdvanceSeconds=s=>seconds+=s;clock.StartClock(100,10);clock.Schedule(2,()=>events.Add("a"));clock.Schedule(2,()=>events.Add("c"));clock.Tick(11.9);CollectionAssert.AreEqual(new[]{"b1","b2","a","c","b3"},events);Assert.AreEqual(1.9,seconds,1e-9);double beat=clock.Beat;clock.Pause();clock.Tick(100);Assert.AreEqual(beat,clock.Beat);clock.Resume(100);clock.Tick(100.3);Assert.AreEqual(beat+.5,clock.Beat,1e-9);clock.Clear();clock.Tick(500);Assert.AreEqual(5,events.Count);}finally{UnityEngine.Object.DestroyImmediate(go);}
        }
        [Test]public void SpawnCountsSeedAndNominalTimesAreTempoIndependent()
        {
            foreach(WaveData wave in config.waves)
            {
                List<SpawnEntry> slow=WaveManager.MakeSchedule(wave,new RunRandom(123),.6,config.field),fast=WaveManager.MakeSchedule(wave,new RunRandom(123),.375,config.field),again=WaveManager.MakeSchedule(wave,new RunRandom(123),.6,config.field);
                Assert.AreEqual(slow.Count,fast.Count);for(int i=0;i<slow.Count;i++){Assert.AreSame(slow[i].enemy,again[i].enemy);Assert.AreEqual(slow[i].height,again[i].height);Assert.AreEqual(slow[i].beat,again[i].beat);Assert.LessOrEqual(slow[i].beat*.6,wave.nominalSeconds+.6);}
                Dictionary<string,int> a=Counts(slow),b=Counts(fast);CollectionAssert.AreEquivalent(a,b);
            }
        }
        private Dictionary<string,int> Counts(List<SpawnEntry> entries){Dictionary<string,int> counts=new Dictionary<string,int>();foreach(SpawnEntry entry in entries){if(!counts.ContainsKey(entry.enemy.id))counts[entry.enemy.id]=0;counts[entry.enemy.id]++;}return counts;}
        [Test]public void CooldownCapFloorAndTradeoffScaling()
        {
            GameObject go=new GameObject();try{PlayerStats stats=go.AddComponent<PlayerStats>();stats.config=config;RunData run=new RunData{mageId=config.mages[0].id};for(int i=0;i<20;i++)run.purchases.Add(new Purchase{upgradeId="upgrade-06",rarity=4});stats.Rebuild(run);Assert.AreEqual(.25,stats.Cooldown(Category.Single,false),1e-9);Assert.AreEqual(.125,stats.Cooldown(Category.Single,true),1e-9);UpgradeData trade=config.Upgrade("upgrade-36");Assert.AreEqual(.4,PlayerStats.Amount(config,trade,trade.modifiers[0],4));}finally{UnityEngine.Object.DestroyImmediate(go);}
        }
        [Test]public void EveryUpgradeChangesAnAppliedStat()
        {
            GameObject go=new GameObject();try{PlayerStats stats=go.AddComponent<PlayerStats>();stats.config=config;foreach(UpgradeData upgrade in config.upgrades){RunData baseline=new RunData{mageId=config.mages[0].id};stats.Rebuild(baseline);double[] before=stats.Snapshot(),elements=stats.ElementSnapshot();baseline.purchases.Add(new Purchase{upgradeId=upgrade.id,rarity=Math.Max(0,upgrade.minimumRarity),element=Element.Fire});stats.Rebuild(baseline);bool changed=false;double[] after=stats.Snapshot(),afterElements=stats.ElementSnapshot();for(int i=0;i<before.Length;i++)changed|=before[i]!=after[i];for(int i=0;i<4;i++)changed|=elements[i]!=afterElements[i];Assert.IsTrue(changed,upgrade.id);}}finally{UnityEngine.Object.DestroyImmediate(go);}
        }
        [Test]public void ShortPerfectRunCannotOutrankFullPerfectRun()
        {Metrics m=new Metrics{completedWaves=1,kills=10,scheduled=200,wallFractionSum=1,reactions=100,highestStreak=100};m.grades[0]=10;double shortScore=Progress.Normalized(config,m,200,false);m.completedWaves=20;m.kills=200;m.wallFractionSum=20;Assert.Less(shortScore,10);Assert.AreEqual(100,Progress.Normalized(config,m,200,false));}
        [Test]public void SaveRoundTripBackupAndCorruptionRecovery()
        {
            string path=Path.Combine(Path.GetTempPath(),"BeatWizardsTests",Guid.NewGuid().ToString("N"));SaveGame save=new SaveGame(path);
            ProfileData profile=new ProfileData();profile.firstMage="pyromancer";profile.mages.Add(profile.firstMage);save.WriteProfile(profile);profile.fireDamage=12;save.WriteProfile(profile);Assert.AreEqual(12,save.LoadProfile().fireDamage);
            File.WriteAllText(Path.Combine(path,"profile.json"),"broken");ProfileData recovered=save.LoadProfile();Assert.AreEqual("pyromancer",recovered.firstMage);save.WriteProfile(recovered);Assert.IsTrue(File.Exists(Path.Combine(path,"profile.json.bak")));
            RunData run=new RunData{id="test",mageId="pyromancer",wallHealth=800,randomState=123,gold=42,streak=73,overdriveRemaining=4.5,charge=99};run.cooldownRemaining[0]=.23;save.WriteRun(run);RunData restored=save.LoadRun();Assert.AreEqual(.23,restored.cooldownRemaining[0]);Assert.AreEqual(123,restored.randomState);Assert.AreEqual(73,restored.streak);
        }
        [Test]public void SetupRerunPreservesEditedAssetsSceneAndGuids()
        {
            double old=config.spells[0].damage;string path=AssetDatabase.GetAssetPath(config.spells[0]);string guid=AssetDatabase.AssetPathToGUID(path);byte[] scene=File.ReadAllBytes(PrototypeSetup.ScenePath);
            try{config.spells[0].damage=137.25;EditorUtility.SetDirty(config.spells[0]);AssetDatabase.SaveAssets();PrototypeSetup.CreateMissing();Assert.AreEqual(137.25,config.spells[0].damage);Assert.AreEqual(guid,AssetDatabase.AssetPathToGUID(path));CollectionAssert.AreEqual(scene,File.ReadAllBytes(PrototypeSetup.ScenePath));}
            finally{config.spells[0].damage=old;EditorUtility.SetDirty(config.spells[0]);AssetDatabase.SaveAssets();}
        }
    }
}
