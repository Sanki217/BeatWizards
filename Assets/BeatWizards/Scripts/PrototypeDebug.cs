using UnityEngine;
namespace BeatWizards
{
    public sealed class PrototypeDebug : MonoBehaviour
    {
        public GameFlow flow;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [Header("Debug runs never write profile, active run, achievements or records")]
        public MageKind mage;[Range(1,20)]public int wave=1;public long gold=10000;public double charge=100;public int streak=100;
        public EnemyData enemy; public float simulationSeconds=10;
        [ContextMenu("Start isolated debug run")]
        public void StartDebug(){flow.NewRun(flow.config.mages[(int)mage].id,0,true);flow.run.wave=wave;flow.run.gold=gold;flow.run.streak=streak;flow.run.charge=charge;flow.rhythm.Restore(flow.run);flow.caster.Restore(flow.run);}
        [ContextMenu("Spawn configured enemy")]
        public void Spawn(){if(flow.run!=null&&flow.run.debug&&flow.Playing&&enemy)flow.waves.SpawnReinforcement(enemy);}
        [ContextMenu("Advance debug combat")]
        public void Advance(){if(flow.run!=null&&flow.run.debug&&flow.Playing){double dsp=flow.clock.BeatToDsp(flow.clock.Beat)+simulationSeconds;flow.clock.Tick(dsp);flow.clock.Resume(AudioSettings.dspTime);flow.waves.CheckComplete();}}
#endif
    }
}
