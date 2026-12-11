using System;
using System.Collections.Generic;
using UnityEngine;
namespace BeatWizards
{
    public sealed class BeatClock : MonoBehaviour
    {
        private struct Scheduled { public double beat; public long order; public Action action; }
        private readonly List<Scheduled> scheduled = new List<Scheduled>();
        private double anchorDsp, anchorBeat, processedBeat, nextBeat;
        private long sequence;
        public double Bpm { get; private set; }
        public double Beat { get; private set; }
        public double Period => 60 / Bpm;
        public bool Running { get; private set; }
        public Action<double> AdvanceSeconds;
        public Action<long> OnBeat;
        public void StartClock(double bpm, double dsp, double beat = 0)
        {
            Bpm = bpm; anchorDsp = dsp; anchorBeat = processedBeat = Beat = beat;
            nextBeat = Math.Floor(beat) + 1; Running = true;
        }
        public double DspToBeat(double dsp) => anchorBeat + (dsp - anchorDsp) / Period;
        public double BeatToDsp(double beat) => anchorDsp + (beat - anchorBeat) * Period;
        public static double Align(double beat, double minimumSeconds, double period) => Math.Ceiling(beat + minimumSeconds / period - 1e-9);
        public void Schedule(double beat, Action action)
        {
            scheduled.Add(new Scheduled { beat = Math.Max(Beat, beat), order = sequence++, action = action });
            scheduled.Sort((a, b) => { int c = a.beat.CompareTo(b.beat); return c != 0 ? c : a.order.CompareTo(b.order); });
        }
        public void Tick(double dsp)
        {
            if (!Running) return;
            double target = Math.Max(processedBeat, DspToBeat(dsp));
            while (Running)
            {
                double due = scheduled.Count > 0 ? Math.Min(nextBeat, scheduled[0].beat) : nextBeat;
                if (due > target + 1e-9) break;
                AdvanceTo(due);
                if (!Running) break;
                // Beat callbacks precede actions at an identical timestamp, consistently at every FPS.
                if (nextBeat <= due + 1e-9) { long index = (long)nextBeat; nextBeat++; OnBeat?.Invoke(index); }
                while (Running && scheduled.Count > 0 && scheduled[0].beat <= due + 1e-9)
                { Action action = scheduled[0].action; scheduled.RemoveAt(0); action(); }
            }
            if (Running) AdvanceTo(target);
        }
        private void AdvanceTo(double beat)
        {
            double seconds = Math.Max(0, beat - processedBeat) * Period;
            Beat = processedBeat = beat;
            if (seconds > 0) AdvanceSeconds?.Invoke(seconds);
        }
        public void Pause() { Running = false; }
        public void Resume(double dsp) { anchorBeat = Beat; anchorDsp = dsp; Running = true; }
        public void Clear() { scheduled.Clear(); Running = false; }
    }
}
