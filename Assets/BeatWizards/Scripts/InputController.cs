using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.InputSystem.LowLevel;
namespace BeatWizards
{
    public sealed class InputController : MonoBehaviour
    {
        [SerializeField] public GameFlow flow;
        [SerializeField] public InputActionAsset actions;
        [SerializeField] public EventSystem eventSystem;
        private InputActionAsset instance;
        private InputActionRebindingExtensions.RebindingOperation rebinding;
        private struct CastInput { public Vector2 screen; public double dsp; public int pointer; }
        private readonly Queue<CastInput> casts = new Queue<CastInput>();
        private readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        private readonly List<double> calibration = new List<double>();
        private bool calibrating;
        public bool Calibrating => calibrating;
        private double inputDspOffset;
        public void Initialize()
        {
            instance = Instantiate(actions);
            inputDspOffset = AudioSettings.dspTime - InputState.currentTime;
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                instance.FindAction("Element" + i).performed += _ => flow.caster.SelectElement(index);
                instance.FindAction("Category" + i).performed += _ => flow.caster.SelectCategory(index);
            }
            instance.FindAction("Cast").performed += OnMouse;
            instance.FindAction("Pause").performed += _ => flow.PauseToggle();
            instance.FindAction("Calibrate").performed += context => TapCalibration(context.time + inputDspOffset);
            EnhancedTouchSupport.Enable(); UnityEngine.InputSystem.EnhancedTouch.Touch.onFingerDown += OnFinger;
            ApplyBindings(); instance.Enable();
        }
        public void ApplyBindings()
        { if (instance != null && !string.IsNullOrEmpty(flow.profile.settings.bindings)) instance.LoadBindingOverridesFromJson(flow.profile.settings.bindings); }
        private void OnMouse(InputAction.CallbackContext context)
        { if (Mouse.current != null) casts.Enqueue(new CastInput { screen = Mouse.current.position.ReadValue(), dsp = context.time + inputDspOffset, pointer = -1 }); }
        private void OnFinger(Finger finger)
        { casts.Enqueue(new CastInput { screen = finger.screenPosition, dsp = finger.currentTouch.startTime + inputDspOffset, pointer = finger.index }); }
        public bool OverUI(Vector2 screen, int pointer)
        {
            PointerEventData pointerData = new PointerEventData(eventSystem) { position = screen, pointerId = pointer };
            uiHits.Clear(); eventSystem.RaycastAll(pointerData, uiHits); return uiHits.Count > 0;
        }
        public void Process()
        {
            if (instance == null) return;
            inputDspOffset = AudioSettings.dspTime - InputState.currentTime;
            while (casts.Count > 0)
            {
                CastInput cast = casts.Dequeue();
                if (calibrating) { TapCalibration(cast.dsp); continue; }
                if (rebinding != null || OverUI(cast.screen, cast.pointer)) continue;
                Vector3 point = flow.gameCamera.ScreenToWorldPoint(new Vector3(cast.screen.x, cast.screen.y, -flow.gameCamera.transform.position.z));
                flow.caster.TryCast(point, cast.dsp);
            }
            if (flow.caster.aimMarker)
            {
                bool show = flow.InputReady && flow.caster.SelectedElement >= 0 && flow.caster.SelectedCategory >= 0 && Mouse.current != null;
                Vector2 screen = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
                Vector3 point = flow.gameCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -flow.gameCamera.transform.position.z));
                show &= flow.config.field.bounds.Contains(point) && !OverUI(screen, -1);
                flow.caster.aimMarker.enabled = show;
                if (show) { flow.caster.aimMarker.transform.position = new Vector3(point.x, point.y, 0); flow.caster.aimMarker.color = flow.config.presentation.elementColors[flow.caster.SelectedElement]; }
            }
        }
        public string Binding(string action) => instance.FindAction(action).GetBindingDisplayString();
        public void Rebind(string name)
        {
            if (rebinding != null) return;
            InputAction action = instance.FindAction(name); action.Disable(); flow.Notify("Press a key; Escape cancels.");
            rebinding = action.PerformInteractiveRebinding(0).WithControlsHavingToMatchPath("<Keyboard>").WithCancelingThrough("<Keyboard>/escape")
                .OnCancel(_ => FinishRebind(action, false)).OnComplete(_ => FinishRebind(action, true)).Start();
        }
        private void FinishRebind(InputAction action, bool save)
        { rebinding.Dispose(); rebinding = null; action.Enable(); if (save) { flow.profile.settings.bindings = instance.SaveBindingOverridesAsJson(); flow.SaveProfile(); } }
        public void StartCalibration()
        {
            if (flow.State == FlowState.Wave) return;
            calibration.Clear(); calibrating = true;
            flow.clock.StartClock(flow.music.baseBpm, AudioSettings.dspTime + flow.config.rhythm.audioStartLeadSeconds);
            flow.music.StartCombat(); flow.Notify("Tap Space with each click. Positive latency means your input arrives late.");
        }
        private void TapCalibration(double dsp)
        {
            if (!calibrating) return;
            double beat = flow.clock.DspToBeat(dsp); calibration.Add((beat - Math.Round(beat)) * flow.clock.Period * 1000);
            if (calibration.Count < flow.config.rhythm.calibrationTaps) { flow.Notify($"Calibration {calibration.Count}/{flow.config.rhythm.calibrationTaps}"); return; }
            calibration.Sort(); int middle = calibration.Count / 2;
            flow.profile.settings.latencyMilliseconds = calibration.Count % 2 == 0 ? (calibration[middle - 1] + calibration[middle]) / 2 : calibration[middle];
            calibrating = false; flow.clock.Pause(); flow.music.StopCombat(); flow.SaveProfile(); flow.Notify("Calibration saved. Late input offset is subtracted before grading.");
        }
        private void OnDestroy()
        {
            UnityEngine.InputSystem.EnhancedTouch.Touch.onFingerDown -= OnFinger;
            if (rebinding != null) rebinding.Dispose();
            if (instance) { instance.Disable(); Destroy(instance); }
            EnhancedTouchSupport.Disable();
        }
    }
}
