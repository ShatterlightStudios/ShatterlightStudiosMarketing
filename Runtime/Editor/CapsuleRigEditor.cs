using System.Collections.Generic;
using ShatterlightStudios.Marketing;
using UnityEditor;
using UnityEngine;

namespace ShatterlightStudios.Marketing.EditorTools
{
    /// <summary>
    ///  Per-format buttons on the capsule rig: frame from the Scene view or the Game view, look through, preview, render.
    /// </summary>
    [CustomEditor(typeof(CapsuleRig))]
    public class CapsuleRigEditor : Editor
    {
        private const int PreviewWidth = 360;

        private readonly Dictionary<string, Texture2D> _previews = new Dictionary<string, Texture2D>();

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var rig = (CapsuleRig)target;

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("Frame each format on its own (don't crop one render). Render All writes a new folder under Marketing/Capsules. " +
                                    "Library Hero: no text, and keep the subject inside the red safe area. " +
                                    "Library Logo: only the logo canvas, rendered transparent and trimmed to fit 1280 x 720.\n" +
                                    "Frame From Game View copies the Game view camera (in play mode, the marketing fly cam) and refits FOV per format " +
                                    "with Game View Fit. Framing done in play mode is kept when you stop.\n" +
                                    "Include UI renders screen-space canvases (your logo) on top without post, and writes _ui.png.", MessageType.Info);

            int missing = CapsuleRigFactory.MissingCount(rig);
            if (missing > 0 && GUILayout.Button($"Add Missing Formats ({missing})", GUILayout.Height(24)))
                CapsuleRigFactory.AddMissing(rig);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Include UI: All Except Hero/Background"))
                    SetUi(rig, t => t.name != "Library_Hero" && t.name != "Page_Background");
                if (GUILayout.Button("Include UI: None"))
                    SetUi(rig, _ => false);
            }

            var source = GameViewFraming.Source(rig);
            using (new EditorGUI.DisabledScope(source == null))
            {
                string label = source != null ? $"Frame All From Game View ({source.name})" : "Frame All From Game View (no camera)";
                if (GUILayout.Button(label, GUILayout.Height(24)))
                {
                    foreach (var t in rig.targets)
                    {
                        GameViewFraming.Frame(rig, t, source);
                        SetPreview(t.name, rig.Preview(t, PreviewWidth));
                    }
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Render All", GUILayout.Height(28)))
                    EditorUtility.RevealInFinder(rig.RenderAll());
                if (GUILayout.Button("Preview All", GUILayout.Height(28)))
                {
                    foreach (var t in rig.targets)
                        SetPreview(t.name, rig.Preview(t, PreviewWidth));
                }
                if (GUILayout.Button("Open Folder", GUILayout.Height(28)))
                    EditorUtility.RevealInFinder(MarketingPaths.Capsules);
            }

            foreach (var t in rig.targets)
                DrawTarget(rig, t);
        }

        private void DrawTarget(CapsuleRig rig, CapsuleRig.Target t)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                if (t.logoOnly)
                {
                    DrawLogoTarget(rig, t);
                    return;
                }

                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField($"{t.name}   {t.width} x {t.height}", EditorStyles.boldLabel);
                    EditorGUI.BeginChangeCheck();
                    bool ui = EditorGUILayout.ToggleLeft("Include UI", t.includeUi, GUILayout.Width(90));
                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(rig, "Include UI");
                        t.includeUi = ui;
                        EditorUtility.SetDirty(rig);
                        SetPreview(t.name, rig.Preview(t, PreviewWidth));
                    }
                }
                var view = SceneView.lastActiveSceneView;

                using (new EditorGUI.DisabledScope(t.camera == null))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button("Frame From Scene View") && view != null)
                        {
                            Undo.RecordObject(t.camera.transform, "Frame Capsule Camera");
                            t.camera.transform.SetPositionAndRotation(view.camera.transform.position, view.camera.transform.rotation);
                            SetPreview(t.name, rig.Preview(t, PreviewWidth));
                        }

                        var source = GameViewFraming.Source(rig);
                        using (new EditorGUI.DisabledScope(source == null))
                        {
                            if (GUILayout.Button("Frame From Game View"))
                            {
                                GameViewFraming.Frame(rig, t, source);
                                SetPreview(t.name, rig.Preview(t, PreviewWidth));
                            }
                        }
                    }

                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button("Look Through") && view != null)
                        {
                            view.cameraSettings.fieldOfView = t.camera.fieldOfView;
                            view.AlignViewToObject(t.camera.transform);
                        }

                        if (GUILayout.Button("Preview"))
                            SetPreview(t.name, rig.Preview(t, PreviewWidth));

                        if (GUILayout.Button("Render"))
                            EditorUtility.RevealInFinder(rig.Render(t, MarketingPaths.NewCapsuleFolder()));
                    }
                }

                if (!_previews.TryGetValue(t.name, out var texture) || texture == null)
                    return;

                var rect = GUILayoutUtility.GetAspectRect(t.Aspect, GUILayout.MaxWidth(PreviewWidth));
                EditorGUI.DrawPreviewTexture(rect, texture);
                if (t.safeArea.x > 0f && t.safeArea.y > 0f)
                {
                    var safe = new Rect(0f, 0f, rect.width * t.safeArea.x, rect.height * t.safeArea.y) { center = rect.center };
                    DrawOutline(safe, Color.red);
                }
            }
        }

        // The camera's pose doesn't matter for a logo (the canvas fills its view), so no framing buttons
        private void DrawLogoTarget(CapsuleRig rig, CapsuleRig.Target t)
        {
            EditorGUILayout.LabelField($"{t.name}   fits {t.width} x {t.height}, transparent, trimmed", EditorStyles.boldLabel);
            if (t.uiCanvases.Count == 0)
                EditorGUILayout.HelpBox("No UI Canvases set: every active screen-space canvas (HUD too) goes into the logo. " +
                                        "Add just your logo canvas.", MessageType.Warning);

            using (new EditorGUI.DisabledScope(t.camera == null))
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Preview"))
                    SetPreview(t.name, rig.Preview(t, PreviewWidth));
                if (GUILayout.Button("Render"))
                {
                    string path = rig.Render(t, MarketingPaths.NewCapsuleFolder());
                    if (path != null)
                        EditorUtility.RevealInFinder(path);
                }
            }

            if (!_previews.TryGetValue(t.name, out var texture) || texture == null)
                return;

            var rect = GUILayoutUtility.GetAspectRect(t.Aspect, GUILayout.MaxWidth(PreviewWidth));
            EditorGUI.DrawTextureTransparent(rect, texture);
        }

        private void SetUi(CapsuleRig rig, System.Func<CapsuleRig.Target, bool> include)
        {
            Undo.RecordObject(rig, "Include UI");
            foreach (var t in rig.targets)
                t.includeUi = include(t);
            EditorUtility.SetDirty(rig);
        }

        private static void DrawOutline(Rect rect, Color color)
        {
            EditorGUI.DrawRect(new Rect(rect.xMin, rect.yMin, rect.width, 1f), color);
            EditorGUI.DrawRect(new Rect(rect.xMin, rect.yMax - 1f, rect.width, 1f), color);
            EditorGUI.DrawRect(new Rect(rect.xMin, rect.yMin, 1f, rect.height), color);
            EditorGUI.DrawRect(new Rect(rect.xMax - 1f, rect.yMin, 1f, rect.height), color);
        }

        private void SetPreview(string key, Texture2D texture)
        {
            if (_previews.TryGetValue(key, out var old) && old != null)
                DestroyImmediate(old);
            _previews[key] = texture;
        }

        private void OnDisable()
        {
            foreach (var texture in _previews.Values)
            {
                if (texture != null)
                    DestroyImmediate(texture);
            }

            _previews.Clear();
        }
    }
}
