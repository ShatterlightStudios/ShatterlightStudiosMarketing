using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ShatterlightStudios.Marketing
{
    /// <summary>
    ///  Screen-space overlay canvases never reach a camera's target, so for one render this turns each chosen canvas
    /// into a world-space canvas that exactly fills the capture camera's view, laid out as if the screen were the
    /// target's size (its CanvasScaler maths is redone for that size), and puts everything back on dispose.
    /// </summary>
    public sealed class OverlayUiCapture : IDisposable
    {
        private struct Saved
        {
            public Canvas canvas;
            public bool wasActive;
            public RenderMode mode;
            public Camera camera;
            public Vector2 pivot, size;
            public Vector3 position, scale;
            public Quaternion rotation;
            public Behaviour scaler;
        }

        private readonly List<Saved> _saved = new List<Saved>();

        public int LayerMask { get; }

        /// <param name="only">Canvases to render (inactive ones are switched on for the render). Empty = every active screen-space canvas.</param>
        public OverlayUiCapture(Camera camera, int width, int height, IList<Canvas> only = null)
        {
            float distance = Mathf.Max(1f, camera.nearClipPlane * 2f);
            float worldHeight = camera.orthographic
                ? camera.orthographicSize * 2f
                : 2f * distance * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);

            foreach (var canvas in Pick(only))
            {
                var rt = (RectTransform)canvas.transform;
                var scaler = FindScaler(canvas);
                _saved.Add(new Saved
                {
                    canvas = canvas, wasActive = canvas.gameObject.activeSelf, mode = canvas.renderMode, camera = canvas.worldCamera,
                    pivot = rt.pivot, size = rt.sizeDelta, position = rt.position, rotation = rt.rotation, scale = rt.localScale,
                    scaler = scaler != null && scaler.enabled ? scaler : null
                });

                canvas.gameObject.SetActive(true);
                if (scaler != null)
                    scaler.enabled = false;

                float units = ScaleFor(scaler, width, height);
                var canvasSize = new Vector2(width / units, height / units);

                canvas.renderMode = RenderMode.WorldSpace;
                canvas.worldCamera = camera;
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = canvasSize;
                rt.SetPositionAndRotation(camera.transform.position + camera.transform.forward * distance, camera.transform.rotation);
                rt.localScale = Vector3.one * (worldHeight / canvasSize.y);
                LayerMask |= 1 << canvas.gameObject.layer;
            }

            Canvas.ForceUpdateCanvases();
        }

        public static bool HasCanvases(IList<Canvas> only = null)
        {
            foreach (var _ in Pick(only))
                return true;
            return false;
        }

        public void Dispose()
        {
            for (int i = _saved.Count - 1; i >= 0; i--)
            {
                var s = _saved[i];
                if (s.canvas == null)
                    continue;

                var rt = (RectTransform)s.canvas.transform;
                s.canvas.renderMode = s.mode;
                s.canvas.worldCamera = s.camera;
                rt.pivot = s.pivot;
                rt.sizeDelta = s.size;
                rt.SetPositionAndRotation(s.position, s.rotation);
                rt.localScale = s.scale;
                if (s.scaler != null)
                    s.scaler.enabled = true;
                s.canvas.gameObject.SetActive(s.wasActive);
            }

            Canvas.ForceUpdateCanvases();
        }

        private static IEnumerable<Canvas> Pick(IList<Canvas> only)
        {
            if (only != null && only.Count > 0)
            {
                foreach (var canvas in only)
                {
                    if (canvas != null && canvas.isRootCanvas)
                        yield return canvas;
                }
                yield break;
            }

            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (canvas.isRootCanvas && canvas.isActiveAndEnabled && canvas.renderMode != RenderMode.WorldSpace)
                    yield return canvas;
            }
        }

        // CanvasScaler is in the uGUI package; read it by reflection to avoid a hard dependency
        private static Behaviour FindScaler(Canvas canvas)
        {
            foreach (var behaviour in canvas.GetComponents<Behaviour>())
            {
                if (behaviour.GetType().Name == "CanvasScaler")
                    return behaviour;
            }
            return null;
        }

        /// <summary>Pixels per canvas unit a CanvasScaler would use on a screen of this size.</summary>
        private static float ScaleFor(Behaviour scaler, int width, int height)
        {
            if (scaler == null)
                return 1f;

            string mode = Get(scaler, "uiScaleMode")?.ToString();
            if (mode == "ConstantPixelSize")
                return Mathf.Max(0.0001f, Convert.ToSingle(Get(scaler, "scaleFactor") ?? 1f));
            if (mode != "ScaleWithScreenSize")
                return 1f;

            var reference = (Vector2)(Get(scaler, "referenceResolution") ?? new Vector2(1920f, 1080f));
            float sx = width / Mathf.Max(1f, reference.x);
            float sy = height / Mathf.Max(1f, reference.y);
            switch (Get(scaler, "screenMatchMode")?.ToString())
            {
                case "Expand": return Mathf.Min(sx, sy);
                case "Shrink": return Mathf.Max(sx, sy);
                default:
                    float match = Convert.ToSingle(Get(scaler, "matchWidthOrHeight") ?? 0f);
                    return Mathf.Pow(2f, Mathf.Lerp(Mathf.Log(sx, 2f), Mathf.Log(sy, 2f), match));
            }
        }

        private static object Get(object target, string property) =>
            target.GetType().GetProperty(property, BindingFlags.Public | BindingFlags.Instance)?.GetValue(target);
    }
}
