using System;
using UnityEngine;
namespace BeatWizards
{
    public sealed class MusicController : MonoBehaviour
    {
        [SerializeField] public GameFlow flow;
        [Header("Same-length loop stems, all scheduled to the same DSP start")]
        public AudioSource[] layers;
        public int[] layerStartsAtWave = { 1, 6, 11, 16 };
        public AudioSource bossLayer, overdriveLayer, cityLayer;
        public float baseBpm = 100, fadeSeconds = .4f, layerVolume = .15f;
        [Header("Prototype metronome and SFX")]
        public AudioSource[] clicks;
        public AudioSource effects;
        public AudioClip click, accent;
        public int accentEveryBeats = 4;
        public float scheduleAheadSeconds = .5f;
        [Range(0, 1)] public float clickVolume = .9f;
        private long nextClick;
        private int clickIndex;
        private bool combat;
        public void Initialize()
        {
            combat = false;
            // Short metronome clips must be decoded before their DSP deadlines.
            if (click) click.LoadAudioData();
            if (accent) accent.LoadAudioData();
            foreach (AudioSource source in clicks)
            {
                source.spatialBlend = 0;
                source.dopplerLevel = 0;
                source.playOnAwake = false;
            }
            if (cityLayer.clip) { cityLayer.loop = true; cityLayer.Play(); }
        }
        public void StartCombat()
        {
            combat = true; nextClick = (long)Math.Ceiling(flow.clock.Beat);
            double dsp = flow.clock.BeatToDsp(nextClick);
            foreach (AudioSource source in layers) StartLayer(source, dsp);
            StartLayer(bossLayer, dsp); StartLayer(overdriveLayer, dsp); cityLayer.Stop();
        }
        private void StartLayer(AudioSource source, double dsp)
        { source.Stop(); if (!source.clip) return; source.pitch = (float)(flow.clock.Bpm / baseBpm); source.loop = true; source.PlayScheduled(dsp); }
        public void StopCombat()
        { Pause(); combat = false; if (cityLayer.clip) { cityLayer.loop = true; cityLayer.Play(); } }
        public void Pause()
        { foreach (AudioSource source in clicks) source.Stop(); foreach (AudioSource source in layers) source.Stop(); bossLayer.Stop(); overdriveLayer.Stop(); cityLayer.Pause(); }
        public void Refresh()
        {
            SettingsData settings = flow.profile.settings; AudioListener.volume = settings.master;
            float step = fadeSeconds <= 0 ? 1 : Time.unscaledDeltaTime / fadeSeconds;
            for (int i = 0; i < layers.Length; i++) layers[i].volume = Mathf.MoveTowards(layers[i].volume, combat && flow.run != null && flow.run.wave >= layerStartsAtWave[Math.Min(i, layerStartsAtWave.Length - 1)] ? settings.music * layerVolume : 0, step);
            bossLayer.volume = Mathf.MoveTowards(bossLayer.volume, combat && flow.waves.HasBoss ? settings.music * layerVolume : 0, step);
            overdriveLayer.volume = Mathf.MoveTowards(overdriveLayer.volume, combat && flow.rhythm.Overdrive ? settings.music * layerVolume : 0, step);
            cityLayer.volume = settings.music * layerVolume;
            if (!combat || flow.Paused || !flow.clock.Running) return;
            double now = AudioSettings.dspTime;
            while (flow.clock.BeatToDsp(nextClick) <= now + scheduleAheadSeconds)
            {
                double due = flow.clock.BeatToDsp(nextClick);
                if (due >= now && settings.metronome)
                {
                    AudioSource source = clicks[clickIndex++ % clicks.Length];
                    source.clip = nextClick % accentEveryBeats == 0 ? accent : click;
                    source.pitch = (float)(flow.clock.Bpm / baseBpm); source.volume = settings.music * clickVolume; source.PlayScheduled(due);
                }
                nextClick++;
            }
        }
        public void PlayEffect(AudioClip clip) { if (clip) effects.PlayOneShot(clip, flow.profile.settings.effects); }
    }
}
