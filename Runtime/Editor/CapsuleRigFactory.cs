using System.Collections.Generic;
using ShatterlightStudios.Marketing;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShatterlightStudios.Marketing.EditorTools
{
    /// <summary>
    ///  Builds a <see cref="CapsuleRig"/> at the Scene view camera: one disabled URP camera per Steam format.
    /// </summary>
    public static class CapsuleRigFactory
    {
        private const float DefaultFieldOfView = 40f;

        public static void Create()
        {
            var rig = new GameObject("Capsule Rig");
            Undo.RegisterCreatedObjectUndo(rig, "Create Capsule Rig");

            var view = SceneView.lastActiveSceneView;
            if (view != null)
                rig.transform.SetPositionAndRotation(view.camera.transform.position, view.camera.transform.rotation);

            var component = rig.AddComponent<CapsuleRig>();
            component.actorLayers = MarketingSettings.Load().ActorMask;

            foreach (var format in SteamFormats.Capsules)
                component.targets.Add(CreateTarget(component, format));

            Selection.activeGameObject = rig;
        }

        public static int MissingCount(CapsuleRig rig)
        {
            int count = 0;
            foreach (var format in SteamFormats.Capsules)
            {
                if (!rig.targets.Exists(t => t.name == format.Name))
                    count++;
            }
            return count;
        }

        /// <summary>
        ///  Adds targets for formats the rig doesn't have yet (rigs made before a format existed). A new target copies the
        /// camera pose, FOV and UI settings of an existing target the same size, so Library Header starts as Header.
        /// </summary>
        public static int AddMissing(CapsuleRig rig)
        {
            Undo.RecordObject(rig, "Add Missing Formats");
            int added = 0;
            foreach (var format in SteamFormats.Capsules)
            {
                if (rig.targets.Exists(t => t.name == format.Name))
                    continue;

                var target = CreateTarget(rig, format);
                Undo.RegisterCreatedObjectUndo(target.camera.gameObject, "Add Missing Formats");
                CopyFraming(rig.targets.Find(t => t.width == format.Width && t.height == format.Height && t.camera != null), target);
                rig.targets.Add(target);
                added++;
            }

            if (added > 0)
                EditorUtility.SetDirty(rig);
            return added;
        }

        private static CapsuleRig.Target CreateTarget(CapsuleRig rig, SteamFormats.Format format)
        {
            var go = new GameObject(format.Name);
            go.transform.SetParent(rig.transform, false);
            return new CapsuleRig.Target
            {
                name = format.Name,
                width = format.Width,
                height = format.Height,
                camera = CreateCamera(go),
                actorCutout = format.Cutout,
                includeUi = format.Ui || format.Logo,
                logoOnly = format.Logo,
                safeArea = format.SafeArea
            };
        }

        private static void CopyFraming(CapsuleRig.Target source, CapsuleRig.Target target)
        {
            if (source == null)
                return;

            target.camera.transform.SetPositionAndRotation(source.camera.transform.position, source.camera.transform.rotation);
            target.camera.fieldOfView = source.camera.fieldOfView;
            target.includeUi = source.includeUi;
            target.uiCanvases = new List<Canvas>(source.uiCanvases);
        }

        private static Camera CreateCamera(GameObject go)
        {
            var camera = go.AddComponent<Camera>();
            camera.fieldOfView = DefaultFieldOfView;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 500f;
            camera.allowHDR = true;
            camera.enabled = false;

            var data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            data.volumeLayerMask = ~0;
            return camera;
        }
    }
}
