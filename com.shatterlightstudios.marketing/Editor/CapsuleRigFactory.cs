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
            {
                var go = new GameObject(format.Name);
                go.transform.SetParent(rig.transform, false);
                component.targets.Add(new CapsuleRig.Target
                {
                    name = format.Name,
                    width = format.Width,
                    height = format.Height,
                    camera = CreateCamera(go),
                    actorCutout = format.Cutout,
                    includeUi = format.Ui,
                    safeArea = format.SafeArea
                });
            }

            Selection.activeGameObject = rig;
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
