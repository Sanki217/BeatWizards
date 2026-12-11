using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace BeatWizards.Editor
{
    // Seed values are used ONLY when an asset is missing. Runtime reads the saved asset.
    internal static class ContentSeeds
    {
        internal const string Root = "Assets/BeatWizards";
        internal static T Asset<T>(string relative, Action<T> seed) where T : ScriptableObject
        {
            string path = Root + "/Data/" + relative + ".asset";
            T existing = AssetDatabase.LoadAssetAtPath<T>(path); if (existing) return existing;
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            T asset = ScriptableObject.CreateInstance<T>(); seed(asset); AssetDatabase.CreateAsset(asset, path); return asset;
        }
        internal static GameConfig Create(Enemy enemyPrefab, Sprite square)
        {
            SpellData[] spells = Spells(); ReactionData reactions = Reactions(); MageData[] mages = Mages();
            UpgradeData[] upgrades = Upgrades(); EnemyData[] enemies = Enemies(enemyPrefab, square); EnemyData[] bosses = Bosses(enemyPrefab, square, enemies);
            WaveData[] waves = Waves(enemies, bosses);
            DifficultyData difficulties = Asset<DifficultyData>("DifficultyData", asset =>
            {
                double[] bpm = { 100,105,110,115,120,125,130,140,150,160 }, hp = { 1,1.2,1.45,1.7,2,2.35,2.75,3.25,4,5 };
                for (int i = 0; i < bpm.Length; i++) asset.entries.Add(new DifficultyEntry { bpm = bpm[i], enemyHpMultiplier = hp[i] });
            });
            AchievementData achievements = Asset<AchievementData>("AchievementData", asset =>
            {
                AddAchievement(asset,"first-wave","Defend the first wave",AchievementTrigger.Waves,1);
                AddAchievement(asset,"wave-10","Clear wave 10",AchievementTrigger.Waves,10,"cryomancer");
                AddAchievement(asset,"victory","Save Gimsgil",AchievementTrigger.Victory,1);
                AddAchievement(asset,"streak-100","Reach a 100 streak",AchievementTrigger.Streak,100,"chronomancer");
                AddAchievement(asset,"streak-250","Reach a 250 streak",AchievementTrigger.Streak,250);
                AddAchievement(asset,"reactions-100","Trigger 100 reactions in a run",AchievementTrigger.Reactions,100,"stormcaller");
                AddAchievement(asset,"chain-25","Trigger a 25-reaction chain",AchievementTrigger.Chain,25);
                AddAchievement(asset,"healthy-victory","Win with every wave ending at 75% wall HP or better",AchievementTrigger.HealthyVictory,.75,"geomancer");
                AddAchievement(asset,"difficulty-10","Win difficulty 10",AchievementTrigger.DifficultyVictory,10);
                AddAchievement(asset,"rank-splus","Earn an S+ rank",AchievementTrigger.Rank,98);
                AddAchievement(asset,"fire-100k","Deal 100,000 cumulative Fire damage",AchievementTrigger.FireDamage,100000,"pyromancer");
            });
            GameConfig config = Asset<GameConfig>("GameConfig", asset =>
            {
                string[] names = { "Common","Uncommon","Rare","Epic","Legendary" };
                int[] scales = { 1,2,3,5,8 }, prices = { 50,100,200,350,600 }, initial = {42,30,18,8,2}, final = {25,30,25,15,5};
                for (int i=0;i<5;i++) asset.economy.rarities.Add(new RaritySettings { name=names[i], multiplier=scales[i], price=prices[i], initialWeight=initial[i], finalWeight=final[i] });
            });
            // Fill references only. Existing content arrays and all designer values win.
            if (config.spells == null || config.spells.Length == 0) config.spells = spells;
            if (!config.reactions) config.reactions = reactions;
            if (config.mages == null || config.mages.Length == 0) config.mages = mages;
            if (config.upgrades == null || config.upgrades.Length == 0) config.upgrades = upgrades;
            if (config.enemies == null || config.enemies.Length == 0) config.enemies = enemies;
            if (config.bosses == null || config.bosses.Length == 0) config.bosses = bosses;
            if (config.waves == null || config.waves.Length == 0) config.waves = waves;
            if (!config.difficulties) config.difficulties = difficulties;
            if (!config.achievements) config.achievements = achievements;
            if (config.endless.pool == null || config.endless.pool.Length == 0) config.endless.pool = enemies;
            if (config.endless.bossRotation == null || config.endless.bossRotation.Length == 0) config.endless.bossRotation = bosses;
            EditorUtility.SetDirty(config); return config;
        }
        private static void AddAchievement(AchievementData data,string id,string label,AchievementTrigger trigger,double target,string mage="")
        { data.entries.Add(new AchievementEntry { id=id,label=label,trigger=trigger,target=target,unlockMageId=mage }); }
        private static SpellData[] Spells()
        {
            string[] names = { "Fireball","Meteorite","Fire Wall","Flame Channel","Ice Bolt","Ice Rain","Ice Barrier","Blizzard","Lightning Strike","Chain Lightning","Wind Blast","Thunderstorm","Stone Pillar","Rolling Boulder","Stone Wall","Pillar Eruption" };
            double[] damage = {100,55,25,600,85,30,0,36,95,55,0,700,90,60,0,475};
            float[] radius = {.8f,2,0,0,.8f,2.4f,0,0,.8f,0,0,2.4f,.9f,1.4f,1.5f,1.8f};
            float[] travel = {.225f,1,0,0,.21875f,0,0,0,0,0,0,0,.2f,0,0,0};
            float[] duration = {0,0,5,5,0,5,6,5,0,0,3,5,0,0,5,5};
            SpellData[] result = new SpellData[16];
            for (int i=0;i<16;i++)
            {
                int index=i;
                result[i]=Asset<SpellData>("Spells/"+names[i].Replace(" ",""), spell=>
                {
                    spell.id="spell-"+index.ToString("00"); spell.displayName=names[index]; spell.element=(Element)(index/4); spell.category=(Category)(index%4);
                    spell.stretchTravelToBeat=index!=0&&index!=4;spell.damage=damage[index]; spell.radius=radius[index]; spell.minimumTravelSeconds=travel[index]; spell.durationSeconds=duration[index];
                    spell.status=index/4==0?Status.Burn:index/4==1?Status.Freeze:index/4==2?Status.Shock:Status.Stun;
                    if(index==6||index==10||index==11||index==14)spell.status=Status.None;
                    switch(index)
                    {
                        case 1:spell.secondaryCount=3;spell.secondaryDamage=20;spell.secondaryRadius=.75f;spell.secondaryOffset=1.5f;break;
                        case 2:spell.width=1.5f;break;
                        case 3:spell.width=3;spell.ignoreAffinity=true;break;
                        case 6:spell.shieldHp=250;break;
                        case 9:spell.secondaryCount=10;spell.chainStartRadius=1.5f;spell.chainJumpRadius=2.5f;spell.chainDelayBeats=1;break;
                        case 10:spell.knockback=12;break;
                        case 11:spell.executeOrdinary=true;spell.secondaryCount=3;spell.occupiedTargetChance=1;break;
                        case 12:spell.knockback=1.5f;break;
                        case 13:spell.speed=7;spell.finalRadius=.5f;break;
                        case 14:spell.width=.7f;break;
                        case 15:spell.secondaryCount=4;spell.knockback=1.5f;spell.occupiedTargetChance=1;break;
                    }
                    spell.tuningNotes="Damage is raw HP, or HP/sec for Fire Wall, Flame Channel, Ice Rain and Blizzard. Radius is center distance. Secondary fields apply to Meteorite, Chain Lightning, Thunderstorm and Pillar Eruption. Thunderstorm and Pillar Eruption use Secondary Count for strikes per beat. Shield HP applies only to Ice Barrier; final radius/speed only to Rolling Boulder. Width applies to fire fields/beam and Stone Wall. Other zero fields are unused. Category cooldown is in GameConfig.";
                    if(index==9)spell.tuningNotes="Chain Delay Beats is the minimum wait from the input timestamp, rounded up to a whole beat. All chain hits, lightning lines and impact audio resolve together on that beat. Secondary Count limits distinct targets; Chain Start Radius and Chain Jump Radius control targeting at impact. Damage is raw HP per target.";
                    if(index==10)spell.tuningNotes="Knockback is total outward displacement over Duration Seconds, before upgrades and boss resistance. The sustained gust has no distance falloff and affects enemies entering the field while active. Enemy movement and the field boundary affect net travel. Knockback damage settles each beat and on gust expiry.";
                });
            }
            return result;
        }
        private static ReactionData Reactions()
        {
            return Asset<ReactionData>("ReactionData", data=>
            {
                Rule(data,"Thermal Shock",Status.Freeze,Element.Fire,Status.None,2);
                Rule(data,"Wildfire",Status.Shock,Element.Fire,Status.Burn,0,1,1,2);
                Rule(data,"Triple Burn",Status.Stun,Element.Fire,Status.Burn,0,1,3);
                Rule(data,"Deep Freeze",Status.Burn,Element.Water,Status.Freeze,0,1,1,1,true);
                Rule(data,"Spreading Frost",Status.Shock,Element.Water,Status.Freeze,0,2);
                Rule(data,"Extended Stun",Status.Stun,Element.Water,Status.Stun,0,2);
                Rule(data,"Fire Explosion",Status.Burn,Element.Wind,Status.Burn,.5);
                Rule(data,"Ice Explosion",Status.Freeze,Element.Wind,Status.Freeze,.5);
                Rule(data,"Earth Explosion",Status.Stun,Element.Wind,Status.Stun,.5);
                Rule(data,"Spreading Burn",Status.Burn,Element.Earth,Status.Burn,0,1,1.5);
                Rule(data,"Shatter",Status.Freeze,Element.Earth,Status.None,2);
                Rule(data,"Extended Stun",Status.Shock,Element.Earth,Status.Stun,0,2);
            });
        }
        private static void Rule(ReactionData data,string label,Status old,Element incoming,Status result,double damage,double duration=1,double strength=1,double ticks=1,bool full=false)
        {data.pairs.Add(new ReactionRule{label=label,existingStatus=old,incomingElement=incoming,resultStatus=result,damageMultiplier=damage,durationMultiplier=duration,strengthMultiplier=strength,tickMultiplier=ticks,fullFreeze=full});}
        private static MageData[] Mages()
        {
            string[] ids={"pyromancer","cryomancer","stormcaller","geomancer","chronomancer"};
            string[] unlocks={"fire-100k","wave-10","reactions-100","healthy-victory","streak-100"};
            string[] descriptions={
                "Living Flame: burning enemies explode on death (15% max HP, radius 1.5).\nInferno: +15% Fire damage against burning enemies.\nFuel the Fire: Burn reactions generate +25% charge.\nWeakness: −10% Water damage.",
                "Absolute Zero: Freeze progressively immobilizes.\nBrittle Ice: +25% Freeze-consuming reaction damage.\nFrozen Fortress: Ice Barrier absorbs twice as much.\nWeakness: −10% Fire damage.",
                "Conductivity: hitting Shocked enemies releases lightning nearby (25% raw hit).\nEye of the Storm: Shock no longer accelerates enemies.\nThunderous Tempo: Perfect Wind casts reduce other regular cooldowns by one beat.\nWeakness: −10% Earth damage.",
                "Seismic Force: +15 raw damage per actual unit of knockback.\nAftershock: Earth hits on Stunned enemies cause a shockwave (25% raw hit).\nMountain’s Blessing: +25% wall HP.\nWeakness: −10% Wind damage.",
                "Perfect Harmony: alternate elements on Perfect casts for two streak points.\nAcceleration: Overdrive every 20 points.\nEternal Rhythm: Overdrive lasts 24 beats.\nWeakness: base spell damage ×0.85."};
            MageData[] result=new MageData[5];
            for(int i=0;i<5;i++){int index=i;result[i]=Asset<MageData>("Mages/"+((MageKind)i),mage=>
            {
                mage.id=ids[index];mage.kind=(MageKind)index;mage.displayName=mage.kind.ToString();mage.unlockAchievement=unlocks[index];mage.description=descriptions[index];
                mage.weakElement=index==0?Element.Water:index==1?Element.Fire:index==2?Element.Earth:index==3?Element.Wind:Element.Neutral;mage.weakness=index<4?-.1:0;
                switch(index){case 0:mage.deathExplosionHpFraction=.15;mage.deathExplosionRadius=1.5f;mage.burningTargetBonus=.15;mage.burnReactionChargeBonus=.25;break;
                case 1:mage.progressiveFreeze=true;mage.freezeReactionBonus=.25;mage.shieldMultiplier=2;break;
                case 2:mage.conductivityRawFraction=.25;mage.conductivityRadius=2.5f;mage.conductivityTargets=1;mage.removeShockSpeed=true;mage.perfectCooldownReductionBeats=1;break;
                case 3:mage.knockbackDamagePerUnit=15;mage.aftershockRawFraction=.25;mage.aftershockRadius=1.3f;mage.wallHealthBonus=.25;break;
                case 4:mage.alternatePerfectPoints=2;mage.overdriveThreshold=20;mage.overdriveDurationBeats=24;mage.baseDamageMultiplier=.85;break;}
            });}return result;
        }
        private static UpgradeData[] Upgrades()
        {
            string[] names={"Arcane Power","Precision","Devastation","Destruction","Expansion","Quickcasting","Bombardment","Resourcefulness","Pyromancy","Wildfire","Cryomancy","Winter's Grasp","Aeromancy","Gale Force","Geomancy","Unbreakable Stone","Combustion","Eternal Flame","Permafrost","Endless Winter","Overcharge","Static Charge","Concussion","Elemental Chaos","Perfect Pitch","Good Vibrations","Metronome","Crescendo","Resonance","Amplification","Reinforcement","Fortification","Regeneration","Prosperity","Bargaining","Glass Cannon","Elemental Obsession","Perfectionist","Time Distortion","Cataclysm"};
            double[] amounts={.05,.10,.10,.10,.05,.03,.03,.05,.10,.10,.10,.10,.10,.10,.10,.10,.15,.10,.10,.10,.10,.10,.10,.10,.10,.10,.05,.10,.10,.10,.10,.03,.001,.05,.05};
            UpgradeData[] result=new UpgradeData[40];
            for(int i=0;i<40;i++){int index=i;result[i]=Asset<UpgradeData>("Upgrades/"+(i+1).ToString("00")+"_"+names[i].Replace(" ",""),upgrade=>
            {
                upgrade.id="upgrade-"+(index+1).ToString("00");upgrade.displayName=names[index];
                if(index<35)upgrade.modifiers.Add(new Modifier{stat=(Stat)index,amount=amounts[index]});
                else {upgrade.fixedTradeoff=true;upgrade.minimumRarity=2;switch(index){
                case 35:AddModifiers(upgrade,Stat.Damage,.4,Stat.WallHealth,-.2);upgrade.unlockAchievement="wave-10";break;
                case 36:AddModifiers(upgrade,Stat.Damage,.5,Stat.OtherElementDamage,-.15);upgrade.chooseElement=true;break;
                case 37:AddModifiers(upgrade,Stat.PerfectDamage,.4,Stat.OffbeatDamage,-.25);upgrade.unlockAchievement="streak-100";break;
                case 38:AddModifiers(upgrade,Stat.AllCooldown,.25,Stat.Damage,-.2);break;
                case 39:AddModifiers(upgrade,Stat.Radius,.5,Stat.DirectDamage,-.25);upgrade.unlockAchievement="victory";break;}}
                upgrade.description="Effects shown in the shop are calculated from these modifiers and the central rarity scale. Values are fractions; cooldown stats are reduction, WallReduction is percentage points, Regeneration is max-HP fraction per beat. Trade-off effects do not scale with rarity.";
            });}return result;
        }
        private static void AddModifiers(UpgradeData data,Stat first,double a,Stat second,double b){data.modifiers.Add(new Modifier{stat=first,amount=a});data.modifiers.Add(new Modifier{stat=second,amount=b});}
        private static EnemyData[] Enemies(Enemy prefab,Sprite sprite)
        {
            string[] names={"Goblin","Rat","Ogre","Bat","FireImp","IceElemental","StormSpirit","StoneGolem"};
            double[] hp={360,180,1560,270,510,900,510,1800},attack={12,6,45,9,16,25,14,45},interval={2,1,4,2,2,4,2,4};
            float[] speed={.7f,1.4f,.325f,1.05f,.85f,.45f,.95f,.275f},range={.6f,.5f,.9f,.7f,.6f,4,3.5f,.9f},size={.8f,.5f,1.3f,.6f,.8f,1,.75f,1.3f};
            Color[] colors={new Color(.4f,.7f,.3f),new Color(.6f,.5f,.5f),new Color(.4f,.5f,.3f),new Color(.6f,.3f,.7f),new Color(1,.3f,.15f),new Color(.3f,.7f,1),new Color(1,.85f,.2f),new Color(.6f,.4f,.2f)};
            EnemyData[] result=new EnemyData[12];
            for(int i=0;i<12;i++){int index=i,baseIndex=i>=8?i-4:i;result[i]=Asset<EnemyData>("Enemies/"+(i>=8?"Greater":"")+names[baseIndex],enemy=>
            {
                enemy.id=(index>=8?"greater-":"")+names[baseIndex].ToLowerInvariant();enemy.displayName=(index>=8?"Greater ":"")+names[baseIndex];
                enemy.health=hp[baseIndex]*(index>=8?2.2:1);enemy.attackDamage=attack[baseIndex]*(index>=8?1.4:1);enemy.speed=speed[baseIndex];enemy.attackRange=range[baseIndex];enemy.attackIntervalBeats=interval[baseIndex];
                enemy.flying=baseIndex==3||baseIndex==6;enemy.ranged=baseIndex==5||baseIndex==6;enemy.element=baseIndex>=4?(Element)(baseIndex-4):Element.Neutral;enemy.greaterAffinity=index>=8;
                enemy.prefab=prefab;enemy.sprite=sprite;enemy.visualSize=Vector2.one*size[baseIndex];enemy.hitboxRadius=size[baseIndex]/2;enemy.tint=index>=8?Color.Lerp(colors[baseIndex],Color.white,.3f):colors[baseIndex];
            });}return result;
        }
        private static EnemyData[] Bosses(Enemy prefab,Sprite sprite,EnemyData[] enemies)
        {
            string[] names={"GiantGoblin","ElementalColossus","AncientDragon","GreaterElemental"};
            double[] hp={9000,18000,30000,51000},attack={90,80,100,140};float[] speed={.225f,.15f,.2f,.175f};
            EnemyData[] result=new EnemyData[4];
            for(int i=0;i<4;i++){int index=i;result[i]=Asset<EnemyData>("Bosses/"+names[i],enemy=>
            {
                enemy.id=names[index].ToLowerInvariant();enemy.displayName=names[index];enemy.health=hp[index];enemy.attackDamage=attack[index];enemy.speed=speed[index];enemy.attackIntervalBeats=4;enemy.attackRange=index==0?1:4;
                enemy.boss=(BossKind)(index+1);enemy.majorBoss=index==1||index==3;enemy.element=index==1?Element.Earth:index==3?Element.Fire:Element.Neutral;enemy.greaterAffinity=enemy.majorBoss;enemy.flying=index==2;enemy.ranged=index!=0;
                enemy.prefab=prefab;enemy.sprite=sprite;enemy.visualSize=index==2?new Vector2(3,1.4f):new Vector2(2,2.5f);enemy.hitboxRadius=1;enemy.tint=index==1?new Color(.65f,.4f,.2f):index==3?new Color(1,.3f,.15f):new Color(.55f,.4f,.55f);enemy.telegraphBeats=index==0?0:2;
                if(index==1){enemy.projectileIntervalBeats=8;enemy.projectileTravelBeats=4;enemy.projectileHp=180;enemy.projectileDamage=160;}
                if(index==3){enemy.reinforcement=enemies[4];enemy.reinforcementCount=3;enemy.reinforcementIntervalBeats=16;}
            });}return result;
        }
        private static WaveData[] Waves(EnemyData[] enemies,EnemyData[] bosses)
        {
            int[][] counts={new[]{36,0,0,0,0,0,0,0,0,0,0,0},new[]{18,42,0,0,0,0,0,0,0,0,0,0},new[]{39,0,9,0,0,0,0,0,0,0,0,0},new[]{30,45,8,0,0,0,0,0,0,0,0,0},new[]{33,18,0,0,0,0,0,0,0,0,0,0},new[]{36,0,8,33,0,0,0,0,0,0,0,0},new[]{23,22,0,0,45,0,0,0,0,0,0,0},new[]{36,0,12,0,0,36,0,0,0,0,0,0},new[]{23,0,0,22,38,37,0,0,0,0,0,0},new[]{0,0,12,0,33,33,0,0,0,0,0,0},new[]{45,0,0,27,0,0,0,27,0,0,0,0},new[]{0,38,0,0,0,0,42,18,0,0,0,0},new[]{0,0,15,38,0,36,36,0,0,0,0,0},new[]{38,0,0,0,0,0,0,0,18,18,18,12},new[]{0,0,15,48,0,0,33,0,0,0,0,0},new[]{75,68,22,38,0,0,0,0,0,0,0,0},new[]{0,0,0,0,0,0,0,0,30,30,30,18},new[]{0,0,0,60,38,30,37,30,0,0,0,0},new[]{0,38,24,0,0,0,0,0,36,36,36,24},new[]{45,0,0,0,0,0,0,0,30,30,30,21}};
            int[] seconds={42,44,46,48,50,52,54,56,58,60,62,65,68,72,75,75,79,83,87,90};
            WaveData[] result=new WaveData[20];
            for(int i=0;i<20;i++){int index=i;result[i]=Asset<WaveData>("Waves/Wave"+(i+1).ToString("00"),wave=>
            {wave.id="wave-"+(index+1).ToString("00");wave.nominalSeconds=seconds[index];for(int j=0;j<12;j++)if(counts[index][j]>0)wave.entries.Add(new WaveEntry{enemy=enemies[j],count=counts[index][j]});if((index+1)%5==0)wave.boss=bosses[index/5];});}return result;
        }
    }
}
