using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShatterlightStudios.Marketing
{
    /// <summary>
    ///  Swaps the game's main camera for a marketing camera that copies its settings (URP post, AA, renderer, volumes).
    /// The game's camera is frozen in place, not moved: its Cinemachine brain (found by name, any version) and the
    /// camera itself are disabled until Release. Games often turn the player to face the main camera, so moving it
    /// would turn the player too. The marketing camera is tagged MainCamera so Camera.main keeps working.
    /// </summary>
    public sealed class MainCameraLease
    {
        private static readonly FieldInfo RendererIndexField =
            typeof(UniversalAdditionalCameraData).GetField("m_RendererIndex", BindingFlags.Instance | BindingFlags.NonPublic);

        private readonly Camera _main;
        private readonly bool _mainWasEnabled;
        private readonly Behaviour _brain;
        private readonly bool _brainWasEnabled;

        public Camera Camera { get; }

        private MainCameraLease(Camera main)
        {
            _main = main;
            Camera = CreateCamera(main);
            if (main == null)
                return;

            _brain = FindBrain(main);
            if (_brain != null)
            {
                _brainWasEnabled = _brain.enabled;
                _brain.enabled = false;
            }

            _mainWasEnabled = main.enabled;
            main.enabled = false;
        }

        public static MainCameraLease Take() => new MainCameraLease(Camera.main);

        public void Release()
        {
            if (Camera != null)
                Object.Destroy(Camera.gameObject);
            if (_main != null)
                _main.enabled = _mainWasEnabled;
            if (_brain != null)
                _brain.enabled = _brainWasEnabled;
        }

        private static Camera CreateCamera(Camera template)
        {
            var go = new GameObject("Marketing Camera");
            Object.DontDestroyOnLoad(go);
            var camera = go.AddComponent<Camera>();
            var data = camera.GetUniversalAdditionalCameraData();

            if (template != null)
            {
                camera.CopyFrom(template); // Settings plus position and rotation
                camera.targetTexture = null;
                CopyUrp(template.GetUniversalAdditionalCameraData(), data);
            }
            else
            {
                camera.nearClipPlane = 0.05f;
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                data.antialiasingQuality = AntialiasingQuality.High;
            }

            go.tag = "MainCamera";
            return camera;
        }

        private static void CopyUrp(UniversalAdditionalCameraData source, UniversalAdditionalCameraData target)
        {
            target.renderPostProcessing = source.renderPostProcessing;
            target.antialiasing = source.antialiasing;
            target.antialiasingQuality = source.antialiasingQuality;
            target.volumeLayerMask = source.volumeLayerMask;
            target.renderShadows = source.renderShadows;
            target.requiresColorOption = source.requiresColorOption;
            target.requiresDepthOption = source.requiresDepthOption;
            target.stopNaN = source.stopNaN;
            target.dithering = source.dithering;

            // The renderer index isn't public; without it a game's custom renderer (features, fog) would be lost
            if (RendererIndexField != null && RendererIndexField.GetValue(source) is int index && index >= 0)
                target.SetRenderer(index);
        }

        private static Behaviour FindBrain(Camera camera)
        {
            foreach (var behaviour in camera.GetComponents<Behaviour>())
            {
                if (behaviour != null && behaviour.GetType().Name == "CinemachineBrain")
                    return behaviour;
            }

            return null;
        }
    }
}
