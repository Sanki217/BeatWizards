using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace BeatWizards.Tests
{
    public sealed class GameplayTests
    {
        private GameFlow flow;
        private readonly List<UnityEngine.Object> temporary=new List<UnityEngine.Object>();
        [UnitySetUp]public IEnumerator Setup()
        {
            yield return SceneManager.LoadSceneAsync("BeatWizards");yield return null;
            flow=UnityEngine.Object.FindFirstObjectByType<GameFlow>();Assert.NotNull(flow);
            flow.SetSaveFolderForTests(Path.Combine(Path.GetTempPath(),"BeatWizardsPlayTests",Guid.NewGuid().ToString("N")));
            flow.NewRun(flow.config.mages[0].id,0,true);flow.StartNextWave();flow.gameCamera.transform.position=flow.config.presentation.combatCamera;
            yield return null;yield return null;
            Assert.IsTrue(flow.Playing);flow.enabled=false;ResetCombat();
        }
        [UnityTearDown]public IEnumerator TearDown()
        {
            if(flow){flow.ReturnToMenu();flow.enabled=false;}
            foreach(UnityEngine.Object item in temporary)if(item)UnityEngine.Object.Destroy(item);temporary.Clear();yield return null;
        }
        private void ResetCombat()
        {
            flow.clock.Clear();flow.clock.StartClock(100,AudioSettings.dspTime);flow.waves.Clear();flow.combat.Clear();flow.caster.Clear();
            flow.run.streak=0;flow.run.previousElement=-1;flow.run.overdriveRemaining=0;flow.run.charge=flow.config.rhythm.chargeCapacity;flow.run.cooldownRemaining=new double[3];
            flow.rhythm.Restore(flow.run);flow.caster.Restore(flow.run);
        }
        private Enemy Target(float x=8,float y=.5f,double hp=10000,EnemyData definition=null)
        {
            EnemyData data=UnityEngine.Object.Instantiate(definition?definition:flow.config.enemies[0]);temporary.Add(data);data.health=hp;data.speed=0;data.attackDamage=0;data.reinforcement=null;data.projectileIntervalBeats=0;
            Enemy enemy=flow.waves.Spawn(data,y);enemy.transform.position=new Vector3(x,y,0);return enemy;
        }
        private CastContext Context(Element element=Element.Fire,Category category=Category.Single)
        {return new CastContext{element=element,category=category,ultimate=category==Category.Ultimate,mage=flow.stats.Mage,stats=flow.stats.Snapshot(),elements=flow.stats.ElementSnapshot(),rhythmMultiplier=1,chargeMultiplier=1};}
        private void Step(double seconds){flow.clock.Tick(flow.clock.BeatToDsp(flow.clock.Beat)+seconds);}
        [Test]public void FailedCastsPreserveSelectionAndSuccessfulCastClearsBoth()
        {
            flow.caster.SelectCategory(0);flow.caster.SelectElement(0);
            Assert.IsFalse(flow.caster.TryCast(new Vector2(-1,0),flow.clock.BeatToDsp(0)));Assert.AreEqual(0,flow.caster.SelectedElement);
            Assert.IsTrue(flow.caster.TryCast(new Vector2(8,.5f),flow.clock.BeatToDsp(0)));Assert.AreEqual(-1,flow.caster.SelectedCategory);Assert.AreEqual(1,flow.rhythm.Streak);
            flow.caster.SelectElement(1);flow.caster.SelectCategory(0);Assert.IsFalse(flow.caster.TryCast(new Vector2(8,.5f),flow.clock.BeatToDsp(0)));Assert.AreEqual(1,flow.caster.SelectedElement);Assert.AreEqual(1,flow.rhythm.Streak);
        }
        [Test]public void AllSixteenSpellsHaveObservableGameplayEffects()
        {
            foreach(SpellData spell in flow.config.spells)
            {
                ResetCombat();Enemy enemy=Target();Vector2 original=enemy.Position;
                flow.caster.SelectElement((int)spell.element);flow.caster.SelectCategory((int)spell.category);
                Assert.IsTrue(flow.caster.TryCast(original,flow.clock.BeatToDsp(0)),spell.displayName);
                if(spell.element==Element.Water&&spell.category==Category.Utility){Assert.Greater(flow.wall.Shield,0);continue;}
                if(spell.element==Element.Earth&&spell.category==Category.Utility){Assert.IsTrue(flow.caster.ObstacleActive);continue;}
                if(spell.element==Element.Wind&&spell.category==Category.Utility){Assert.Greater(enemy.Position.x,original.x);continue;}
                Step(6);Assert.Less(enemy.Health,enemy.MaximumHealth,spell.displayName);
            }
        }
        [Test]public void ChainLightningHitsAtMostTenDistinctEnemies()
        {
            List<Enemy> enemies=new List<Enemy>();for(int i=0;i<12;i++)enemies.Add(Target(6+i*.1f));
            flow.caster.SelectElement((int)Element.Wind);flow.caster.SelectCategory((int)Category.Area);flow.caster.TryCast(new Vector2(6,.5f),flow.clock.BeatToDsp(0));
            int hit=0;foreach(Enemy enemy in enemies)if(enemy.Health<enemy.MaximumHealth)hit++;Assert.AreEqual(10,hit);
        }
        [Test]public void AllDirectionalReactionsAndSameStatusRefresh()
        {
            foreach(ReactionRule rule in flow.config.reactions.pairs)
            {
                ResetCombat();Enemy enemy=Target();Enemy neighbor=Target(8.5f);
                CastContext old=Context(Combat.StatusElement(rule.existingStatus));Hit apply=flow.combat.MakeHit(enemy,old,100,rule.existingStatus);flow.combat.ApplyStatus(enemy,apply);
                int reactions=flow.run.metrics.reactions;CastContext incoming=Context(rule.incomingElement);
                Status status=rule.incomingElement==Element.Fire?Status.Burn:rule.incomingElement==Element.Water?Status.Freeze:rule.incomingElement==Element.Wind?Status.Shock:Status.Stun;
                Hit hit=flow.combat.MakeHit(enemy,incoming,100,status);flow.combat.Submit(hit);
                Assert.AreEqual(reactions+1,flow.run.metrics.reactions,rule.label);
                bool wind=rule.incomingElement==Element.Wind;
                Assert.AreEqual(wind?Status.None:rule.resultStatus,enemy.status,rule.label);
                if(wind){Step(.6);Assert.AreEqual(rule.resultStatus,neighbor.status,rule.label);}
                if(rule.fullFreeze)Assert.IsTrue(enemy.fullFreeze);
                if(rule.resultStatus==Status.Burn&&!wind)Assert.AreEqual(100*flow.config.combat.burnRawDpsFraction*rule.strengthMultiplier*rule.tickMultiplier,enemy.statusRawDps,1e-8);
            }
            ResetCombat();Enemy refreshed=Target();CastContext context=Context();Hit burn=flow.combat.MakeHit(refreshed,context,100,Status.Burn);flow.combat.Submit(burn);int before=flow.run.metrics.reactions;Step(.6);flow.combat.Submit(burn);Assert.AreEqual(before,flow.run.metrics.reactions);Assert.AreEqual(flow.clock.Beat+flow.config.combat.burnSeconds/flow.clock.Period,refreshed.statusEnd,1e-8);
        }
        [Test]public void OverkillDoesNotChargeAndUltimateNeverCharges()
        {
            flow.run.charge=0;flow.caster.Restore(flow.run);Enemy enemy=Target(hp:10);flow.combat.Submit(flow.combat.MakeHit(enemy,Context(),1000,Status.None));Assert.AreEqual(.5,flow.caster.Charge,1e-8);
            Enemy second=Target(hp:10);flow.combat.Submit(flow.combat.MakeHit(second,Context(Element.Fire,Category.Ultimate),1000,Status.None));Assert.AreEqual(.5,flow.caster.Charge,1e-8);Assert.AreEqual(20,flow.run.metrics.damage[0],1e-8);
        }
        [Test]public void StalePooledHitCannotDamageReusedActor()
        {
            Enemy enemy=Target(hp:10);Hit delayed=flow.combat.MakeHit(enemy,Context(),5,Status.None);enemy.Die();Enemy reused=Target(hp:100);Assert.AreSame(enemy,reused);flow.combat.Submit(delayed);Assert.AreEqual(100,reused.Health);
        }
        [Test]public void ResistanceAndMajorBossStunRecovery()
        {
            Assert.AreEqual(.1,flow.combat.Resistance(Element.Fire,Element.Fire,true));Assert.AreEqual(.55,flow.combat.Resistance(Element.Fire,Element.Fire,false));Assert.AreEqual(1,flow.combat.Resistance(Element.Wind,Element.Fire,false));Assert.AreEqual(1.45,flow.combat.Resistance(Element.Water,Element.Fire,false));Assert.AreEqual(2,flow.combat.Resistance(Element.Water,Element.Fire,true));
            Enemy boss=Target(definition:flow.config.bosses[1]);Hit stun=flow.combat.MakeHit(boss,Context(Element.Earth),0,Status.Stun);flow.combat.ApplyStatus(boss,stun);double end=boss.statusEnd;Step(.1);flow.combat.ApplyStatus(boss,stun);Assert.AreEqual(end,boss.statusEnd);Step(.15);Assert.AreEqual(Status.None,boss.status);flow.combat.ApplyStatus(boss,stun);Assert.AreEqual(Status.None,boss.status);Step(.7);flow.combat.ApplyStatus(boss,stun);Assert.AreEqual(Status.Stun,boss.status);
        }
        [Test]public void RecurringOverdriveAndChronomancerCrossings()
        {
            flow.run.mageId="chronomancer";flow.stats.Rebuild(flow.run);flow.run.streak=19;flow.run.previousElement=(int)Element.Water;flow.rhythm.Restore(flow.run);
            CastContext trigger=flow.rhythm.Accept(flow.config.Spell(Element.Fire,Category.Single),flow.clock.BeatToDsp(0),0);Assert.AreEqual(21,flow.rhythm.Streak);Assert.IsTrue(flow.rhythm.Overdrive);Assert.AreEqual(24,flow.rhythm.OverdriveEnd);Assert.AreEqual(1.5,trigger.chargeMultiplier);
            double end=flow.rhythm.OverdriveEnd;for(int i=0;i<25;i++)flow.rhythm.Accept(flow.config.Spell(i%2==0?Element.Water:Element.Fire,Category.Single),flow.clock.BeatToDsp(0),0);Assert.AreEqual(end,flow.rhythm.OverdriveEnd);int streak=flow.rhythm.Streak;Step(15);Assert.IsFalse(flow.rhythm.Overdrive);Assert.AreEqual(streak,flow.rhythm.Streak);
        }
        [Test]public void MagePassivesUseSharedDamageAndControl()
        {
            Enemy enemy=Target(),neighbor=Target(8.5f);flow.combat.ApplyStatus(enemy,flow.combat.MakeHit(enemy,Context(),100,Status.Burn));double hp=enemy.Health;flow.combat.Submit(flow.combat.MakeHit(enemy,Context(),100,Status.None));Assert.AreEqual(115,hp-enemy.Health,1e-6);
            flow.run.mageId="cryomancer";flow.stats.Rebuild(flow.run);CastContext cryo=Context(Element.Water);flow.combat.ApplyStatus(neighbor,flow.combat.MakeHit(neighbor,cryo,1,Status.Freeze));Assert.IsTrue(neighbor.progressiveFreeze);Assert.AreEqual(2,cryo.mage.shieldMultiplier);
            flow.run.mageId="stormcaller";flow.stats.Rebuild(flow.run);flow.combat.ApplyStatus(enemy,flow.combat.MakeHit(enemy,Context(Element.Wind),100,Status.Shock));hp=neighbor.Health;flow.combat.Submit(flow.combat.MakeHit(enemy,Context(Element.Fire),100,Status.None));Assert.Less(neighbor.Health,hp);Assert.IsTrue(flow.stats.Mage.removeShockSpeed);
            flow.run.mageId="geomancer";flow.stats.Rebuild(flow.run);Assert.AreEqual(1250,flow.stats.MaximumWall);hp=neighbor.Health;flow.combat.Knockback(neighbor,1,false,Context(Element.Earth),new ReactionChain());Assert.Less(neighbor.Health,hp);
        }
        [UnityTest]public IEnumerator ShopLocksRepairsPurchasesAndSavedRestart()
        {
            flow.ReturnToMenu();flow.enabled=true;yield return null;
            flow.NewRun("pyromancer",0);flow.run.gold=10000;flow.gameCamera.transform.position=flow.config.presentation.cityCamera;yield return null;
            Assert.IsTrue(flow.CityReady);Offer first=flow.run.offers[0];flow.shop.ToggleLock(0);string id=first.upgradeId;int rarity=first.rarity;
            flow.shop.Reroll();Assert.AreEqual(id,flow.run.offers[0].upgradeId);Assert.AreEqual(rarity,flow.run.offers[0].rarity);Assert.IsTrue(flow.run.offers[0].locked);
            Assert.IsTrue(flow.shop.Buy(1));Assert.IsTrue(flow.run.offers[1]==null||string.IsNullOrEmpty(flow.run.offers[1].upgradeId));Assert.AreEqual(1,flow.run.purchases.Count);
            flow.wall.Restore(500);long gold=flow.run.gold;flow.shop.Repair(false);Assert.AreEqual(600,flow.wall.Health,1e-6);Assert.AreEqual(gold-10,flow.run.gold);
            flow.StartNextWave();RunData snapshot=flow.saves.LoadRun();flow.gameCamera.transform.position=flow.config.presentation.combatCamera;yield return null;flow.enabled=false;Step(3);flow.run.gold+=999;flow.wall.Restore(100);flow.ReturnToMenu();flow.Continue();Assert.AreEqual(snapshot.gold,flow.run.gold);Assert.AreEqual(snapshot.wallHealth,flow.wall.Health);Assert.AreEqual(snapshot.randomState,flow.random.state);
            flow.run.debug=true;
        }
        [UnityTest]public IEnumerator AcceleratedFullVictoryEndlessAndDefeatFlow()
        {
            // Functional transition test: manually remove actors, not a balance or manual-play claim.
            for(int wave=1;wave<=20;wave++)
            {
                if(wave>1)
                {
                    flow.enabled=true;flow.gameCamera.transform.position=flow.config.presentation.cityCamera;yield return new WaitUntil(()=>flow.CityReady);
                    if(flow.run.bossOffers.Count>0)flow.shop.ChooseBoss(0);
                    flow.StartNextWave();flow.gameCamera.transform.position=flow.config.presentation.combatCamera;yield return new WaitUntil(()=>flow.Playing);flow.enabled=false;
                }
                flow.clock.Clear();flow.clock.StartClock(100,AudioSettings.dspTime);flow.waves.Begin();
                for(int beat=0;beat<2000&&flow.State==FlowState.Wave;beat++)
                {
                    Step(flow.clock.Period);
                    foreach(Enemy enemy in flow.waves.Actors)if(enemy.Alive){enemy.Die();flow.RecordKill();}
                    flow.waves.CheckComplete();
                }
                Assert.AreEqual(wave,flow.run.metrics.completedWaves,"Wave "+wave);
                Assert.Greater(flow.wall.Health,0);
            }
            Assert.AreEqual(FlowState.VictoryChoice,flow.State);flow.enabled=true;flow.gameCamera.transform.position=flow.config.presentation.cityCamera;yield return new WaitUntil(()=>flow.CityReady);
            if(flow.run.bossOffers.Count>0)flow.shop.ChooseBoss(0);flow.ChooseEndless(true);Assert.IsTrue(flow.run.endless);Assert.AreEqual(21,flow.run.wave);
            flow.StartNextWave();flow.gameCamera.transform.position=flow.config.presentation.combatCamera;yield return new WaitUntil(()=>flow.Playing);flow.enabled=false;
            Assert.AreEqual(102,flow.clock.Bpm);flow.wall.Damage(flow.stats.MaximumWall*100);Assert.AreEqual(FlowState.Results,flow.State);Assert.IsTrue(flow.run.ended);
        }
        [Test]public void BossProjectileCanBeInterceptedWithoutChargeOrDoubleWallHit()
        {
            Enemy boss=Target(definition:flow.config.bosses[1]);flow.waves.LaunchBossProjectile(boss);
            double wall=flow.wall.Health,charge=flow.caster.Charge;
            flow.waves.HitProjectiles(boss.Position,5,Context(Element.Wind),100000,false);Step(3);Assert.AreEqual(wall,flow.wall.Health);Assert.AreEqual(charge,flow.caster.Charge);
        }
        [Test]public void InspectorEditsChangeNextActionWithoutRegeneration()
        {
            GameConfig config=flow.config;SpellData spell=config.spells[0];ReactionData reactions=config.reactions;MageData mage=config.mages[0];EnemyData enemyData=config.enemies[0],boss=config.bosses[1];WaveData wave=config.waves[0];UpgradeData upgrade=config.upgrades[0];DifficultyData difficulty=config.difficulties;AchievementData achievements=config.achievements;
            UnityEngine.Object[] assets={config,spell,reactions,mage,enemyData,boss,wave,upgrade,difficulty,achievements};string[] original=new string[assets.Length];for(int i=0;i<assets.Length;i++)original[i]=JsonUtility.ToJson(assets[i]);
            try
            {
                spell.damage=137;config.rhythm.perfectDamage=2;config.rhythm.streakCoefficient=.1;flow.run.streak=1;flow.rhythm.Restore(flow.run);
                CastContext cast=flow.rhythm.Accept(spell,flow.clock.BeatToDsp(0),0);Assert.AreEqual(2*(1+.1*Math.Sqrt(2)),cast.rhythmMultiplier,1e-9);
                Enemy enemy=Target();double hp=enemy.Health;flow.combat.Submit(flow.combat.MakeHit(enemy,Context(),spell.damage,Status.None));Assert.AreEqual(137,hp-enemy.Health,1e-6);
                config.combat.freezeSeconds=7;flow.combat.ApplyStatus(enemy,flow.combat.MakeHit(enemy,Context(Element.Water),1,Status.Freeze));Assert.AreEqual(7,(enemy.statusEnd-flow.clock.Beat)*flow.clock.Period,1e-6);
                ReactionRule shatter=reactions.Find(Status.Freeze,Element.Earth);shatter.damageMultiplier=3;hp=enemy.Health;flow.combat.Submit(flow.combat.MakeHit(enemy,Context(Element.Earth),10,Status.Stun));Assert.AreEqual(40,hp-enemy.Health,1e-6);
                mage.burningTargetBonus=.5;flow.combat.ApplyStatus(enemy,flow.combat.MakeHit(enemy,Context(),1,Status.Burn));hp=enemy.Health;flow.combat.Submit(flow.combat.MakeHit(enemy,Context(),10,Status.None));Assert.AreEqual(15,hp-enemy.Health,1e-6);
                enemyData.health=321;Enemy newEnemy=flow.waves.Spawn(enemyData,.5f);Assert.AreEqual(321,newEnemy.MaximumHealth);
                boss.projectileHp=999;Assert.AreEqual(999,boss.projectileHp);flow.waves.LaunchBossProjectile(Target(definition:boss));
                wave.entries[0].count=3;Assert.AreEqual(3,WaveManager.MakeSchedule(wave,new RunRandom(1),.6,config.field).Count);
                difficulty.entries[0].enemyHpMultiplier=3;flow.waves.Begin();Assert.AreEqual(3,flow.waves.HealthScale);
                config.rhythm.chargePerHp=.2;flow.run.charge=0;flow.caster.Restore(flow.run);Enemy chargeTarget=Target(hp:10);flow.combat.Submit(flow.combat.MakeHit(chargeTarget,Context(),100,Status.None));Assert.AreEqual(chargeTarget.MaximumHealth*.2,flow.caster.Charge,1e-6);
                upgrade.modifiers[0].amount=.7;config.economy.rarities[0].multiplier=2;flow.run.purchases.Add(new Purchase{upgradeId=upgrade.id,rarity=0});flow.stats.Rebuild(flow.run);Assert.AreEqual(1.4,flow.stats.Get(Stat.Damage),1e-6);
                config.economy.rarities[0].price=73;config.economy.inflationPerWave=.2;flow.run.wave=2;Assert.AreEqual(88,flow.shop.Price(new Offer{upgradeId=upgrade.id,rarity=0}));
                config.economy.baseBudget=100;config.economy.budgetPerWave=0;config.economy.repairGoldPerPercent=3;long before=flow.run.gold;flow.shop.Reward(wave,1,1,new[]{1,0,0});Assert.AreEqual(105,flow.run.gold-before);
                config.scoring.reactionTarget=1;Metrics m=new Metrics{completedWaves=20,reactions=1};Assert.AreEqual(config.scoring.reactionWeight,Progress.Normalized(config,m,1,false));
                achievements.entries[0].target=0;flow.run.debug=false;flow.progress.Commit("inspector",false,false);Assert.Contains(achievements.entries[0].id,flow.profile.achievements);flow.run.debug=true;
                config.endless.bpmPerWave=7;config.rhythm.overdriveThreshold=2;flow.run.streak=1;flow.run.overdriveRemaining=0;flow.rhythm.Restore(flow.run);flow.rhythm.Accept(spell,flow.clock.BeatToDsp(0),0);Assert.IsTrue(flow.rhythm.Overdrive);
            }
            finally{for(int i=0;i<assets.Length;i++)JsonUtility.FromJsonOverwrite(original[i],assets[i]);flow.run.debug=true;flow.stats.Rebuild(flow.run);}
        }
        [UnityTest]public IEnumerator UiRaycastsBlockCastButtonsButNotBattlefield()
        {
            yield return new WaitForSecondsRealtime(.15f);flow.ui.Refresh();
            // Batch Test Runner has no rendered Game view. Render this same Canvas through the camera
            // so uGUI assigns graphic depths before testing its actual raycaster.
            Canvas canvas=flow.ui.safeArea.GetComponentInParent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=flow.gameCamera;canvas.planeDistance=1;
            yield return null;
            Canvas.ForceUpdateCanvases();
            flow.gameCamera.Render();
            RectTransform button=flow.ui.elementButtons[0].GetComponent<RectTransform>();Vector2 screen=RectTransformUtility.WorldToScreenPoint(flow.gameCamera,button.position);
            Assert.IsTrue(flow.input.OverUI(screen,-1),$"Screen {Screen.width}x{Screen.height}, safe {Screen.safeArea}, button screen {screen}, rect {button.rect}, active {button.gameObject.activeInHierarchy}, panel {flow.ui.combatPanel.activeSelf}");Assert.IsTrue(flow.input.OverUI(screen,3));
            Vector2 battlefield=flow.gameCamera.WorldToScreenPoint(new Vector3(8,1,0));Assert.IsFalse(flow.input.OverUI(battlefield,-1));
        }
        [Test]public void CalibrationSubtractsSignedLateOffset()
        {
            SpellData spell=flow.config.spells[0];flow.rhythm.Accept(spell,flow.clock.BeatToDsp(0)+.16,0);Assert.AreEqual(Grade.Offbeat,flow.rhythm.LastGrade);
            flow.rhythm.Accept(spell,flow.clock.BeatToDsp(0)+.16,160);Assert.AreEqual(Grade.Perfect,flow.rhythm.LastGrade);
        }
    }
}
