using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
namespace BeatWizards
{
    public sealed class Effects : MonoBehaviour
    {
        [SerializeField] public GameFlow flow;
        [SerializeField] public SpriteRenderer shapePrefab;
        [SerializeField] public TextMeshPro textPrefab;
        private sealed class Shape { public SpriteRenderer renderer; public double start, end, arrival; public Vector2 from, to; public bool travel; public Color color; }
        private sealed class Number { public TextMeshPro text; public double start, end; public Vector3 origin; }
        private readonly List<Shape> shapes = new List<Shape>();
        private readonly List<Number> numbers = new List<Number>();
        private readonly Dictionary<int, SpriteRenderer> rolling = new Dictionary<int, SpriteRenderer>();
        private readonly List<GameObject> customVisuals = new List<GameObject>();
        public void Initialize()
        {
            for (int i = 0; i < flow.config.presentation.effectPool; i++) AddShape();
            for (int i = 0; i < flow.config.presentation.textPool; i++) { TextMeshPro text = Instantiate(textPrefab, transform); text.gameObject.SetActive(false); numbers.Add(new Number { text = text }); }
        }
        private Shape AddShape() { SpriteRenderer renderer = Instantiate(shapePrefab, transform); renderer.gameObject.SetActive(false); Shape shape = new Shape { renderer = renderer }; shapes.Add(shape); return shape; }
        private Shape Get(Color color, double seconds)
        {
            Shape shape = null; foreach (Shape item in shapes) if (!item.renderer.gameObject.activeSelf) { shape = item; break; }
            if (shape == null) shape = AddShape();
            shape.renderer.gameObject.SetActive(true); shape.renderer.transform.rotation = Quaternion.identity;
            shape.color = color; shape.start = flow.clock.Beat; shape.end = shape.start + seconds / flow.clock.Period;
            shape.travel = false; shape.renderer.color = color; return shape;
        }
        public void Flash(Vector2 point, float radius, Color color, float seconds)
        {
            Shape shape = Get(color, seconds); shape.renderer.transform.position = point;
            shape.renderer.transform.localScale = new Vector3(radius * 2, radius * 2, 1);
        }
        public void Travel(Vector2 from, Vector2 to, Color color, double start, double end, float radius, double arrival)
        {
            Shape shape = Get(color, (end - start) * flow.clock.Period); shape.start = start; shape.end = end;
            shape.from = from; shape.to = to; shape.travel = true; shape.arrival = arrival;
            shape.renderer.transform.position = from; shape.renderer.transform.localScale = Vector3.one * radius;
        }
        public void Line(Vector2 from, Vector2 to, Color color, float width = 0)
        {
            Shape shape = Get(color, flow.config.presentation.effectSeconds);
            shape.renderer.transform.position = (from + to) / 2;
            Vector2 delta = to - from;
            shape.renderer.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            shape.renderer.transform.localScale = new Vector3(delta.magnitude, width > 0 ? width : flow.config.presentation.beamVisualWidth, 1);
        }
        public void Boulder(Vector2 point, float radius, Color color, int index)
        {
            if (!rolling.TryGetValue(index, out SpriteRenderer renderer)) { renderer = Instantiate(shapePrefab, transform); rolling.Add(index, renderer); }
            renderer.gameObject.SetActive(true); renderer.transform.position = point; renderer.transform.localScale = Vector3.one * radius * 2; renderer.color = color;
        }
        public void DamageText(Vector2 point, double amount, Color color)
        {
            if (!flow.profile.settings.damageNumbers || amount <= 0) return;
            foreach (Number number in numbers)
            {
                if (number.text.gameObject.activeSelf && number.end > flow.clock.Beat) continue;
                Vector3 origin = DamageNumberOrigin(point);
                number.start = flow.clock.Beat; number.end = number.start + flow.config.presentation.damageTextSeconds / flow.clock.Period;
                number.origin = origin; number.text.gameObject.SetActive(true); number.text.color = color;
                number.text.text = amount.ToString("0"); number.text.transform.position = origin; return;
            }
        }
        private Vector3 DamageNumberOrigin(Vector2 point)
        {
            PresentationSettings settings = flow.config.presentation;
            float heightStep = Mathf.Max(.1f, settings.damageTextHeightStep);
            float width = Mathf.Max(.1f, settings.damageTextHorizontalSpacing);
            Vector3 best = (Vector3)point + Vector3.up * settings.damageTextBaseHeight;
            int fewestOverlaps = int.MaxValue;
            // Prefer different heights; use adjacent columns only when the nearby height slots are busy.
            for (int column = 0; column < 3; column++)
            for (int lane = 0; lane < Math.Max(1, settings.damageTextHeightSlots); lane++)
            {
                float x = column == 0 ? 0 : column == 1 ? -width : width;
                Vector3 candidate = (Vector3)point + new Vector3(x, settings.damageTextBaseHeight + lane * heightStep, 0);
                int overlaps = 0;
                foreach (Number active in numbers)
                {
                    if (!active.text.gameObject.activeSelf || active.end <= flow.clock.Beat) continue;
                    Vector3 position = NumberPosition(active, flow.clock.Beat);
                    if (Mathf.Abs(candidate.x - position.x) < width && Mathf.Abs(candidate.y - position.y) < heightStep - .001f) overlaps++;
                }
                if (overlaps == 0) return candidate;
                if (overlaps < fewestOverlaps) { fewestOverlaps = overlaps; best = candidate; }
            }
            return best;
        }
        private Vector3 NumberPosition(Number number, double beat)
        {
            float fraction = Mathf.Clamp01((float)((beat - number.start) / Math.Max(1e-9, number.end - number.start)));
            return number.origin + Vector3.up * fraction * flow.config.presentation.damageTextRise;
        }
        public void EndBoulder(int index) { if (rolling.TryGetValue(index, out SpriteRenderer renderer)) renderer.gameObject.SetActive(false); }
        public void Custom(GameObject prefab, Vector2 position, float seconds)
        {
            if (!prefab) return;
            GameObject visual = Instantiate(prefab, position, Quaternion.identity, transform); customVisuals.Add(visual);
            flow.clock.Schedule(flow.clock.Beat + seconds / flow.clock.Period, () => { if (visual) Destroy(visual); customVisuals.Remove(visual); });
        }
        private void LateUpdate()
        {
            if (flow.profile == null) return;
            double beat = flow.clock.Beat;
            foreach (Shape shape in shapes)
            {
                if (!shape.renderer.gameObject.activeSelf) continue;
                if (beat >= shape.end) { shape.renderer.gameObject.SetActive(false); continue; }
                float fraction = (float)((beat - shape.start) / Math.Max(1e-9, shape.end - shape.start));
                if (shape.travel) shape.renderer.transform.position = Vector2.Lerp(shape.from, shape.to, (float)((beat - shape.start) / Math.Max(1e-9, shape.arrival - shape.start)));
                Color color = shape.color; color.a = flow.config.presentation.effectOpacity * (shape.travel ? 1 : 1 - fraction); shape.renderer.color = color;
            }
            foreach (Number number in numbers)
            {
                if (!number.text.gameObject.activeSelf) continue;
                if (beat >= number.end) { number.text.gameObject.SetActive(false); continue; }
                number.text.transform.position = NumberPosition(number, beat);
            }
        }
        public void Clear()
        { foreach (Shape shape in shapes) shape.renderer.gameObject.SetActive(false); foreach (Number number in numbers) number.text.gameObject.SetActive(false); foreach (SpriteRenderer renderer in rolling.Values) renderer.gameObject.SetActive(false); foreach (GameObject visual in customVisuals) if (visual) Destroy(visual); customVisuals.Clear(); }
    }
}
