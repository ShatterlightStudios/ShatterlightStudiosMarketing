using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace ShatterlightStudios.Marketing
{
    /// <summary>
    ///  One disabled camera per Steam capsule, aimed at the same staged scene so each format gets its own framing
    /// instead of a crop. Renders in edit mode from the inspector (Tools > Shatterlight > Marketing > Create Capsule
    /// Rig makes it). Each camera can be framed from the Scene view or the Game view, and can include screen-space UI. Files go to Marketing/Capsules/&lt;time&gt;/Name_WxH.png, plus _actors.png cutouts.
    /// Logo-only targets (Library Logo) write a trimmed transparent logo instead (<see cref="LogoCapture"/>).
    /// </summary>
    [MovedFrom(true, "ProfitOrPeril.Marketing", "ProfitOrPeril")]
    public class CapsuleRig : MonoBehaviour
    {
        [Serializable]
        public class Target
        {
            public string name;
            public int width;
            public int height;
            public Camera camera;
            [Tooltip("Ticked targets are rendered by Render All.")]
            public bool include = true;
            [Tooltip("Also write an _actors.png with the puppets cut out.")]
            public bool actorCutout = true;
            [Tooltip("Render screen-space UI (e.g. a logo canvas) on top, without post-processing. Also writes _ui.png. " +
                     "Steam wants no text on the Library Hero.")]
            public bool includeUi;
            [Tooltip("Canvases to draw for this format (inactive ones are switched on just for the render). " +
                     "Empty = every active screen-space canvas. Use it to give a format its own logo layout.")]
            public List<Canvas> uiCanvases = new List<Canvas>();
            [Tooltip("Centre area Steam keeps clear of UI, as a fraction of the frame (0 = none). Drawn in the Scene view.")]
            public Vector2 safeArea;
            [Tooltip("Library Logo: render only the UI Canvases on transparent, trimmed to the logo and sized to fit " +
                     "width x height touching one side. Design the canvas in a Game view of width x height.")]
            public bool logoOnly;

            public float Aspect => height > 0 ? (float)width / height : 1f;
        }

        /// <summary>How a camera of one shape is fitted into a format of another.</summary>
        public enum Fit { Contain, MatchHeight, MatchWidth }

        [Range(1, 2)] public int supersample = 2;
        [Tooltip("How Frame From Game View fits the Game view into formats of a different shape. " +
                 "Contain keeps everything the Game view shows (taller formats gain headroom, wider ones gain sides).")]
        public Fit gameViewFit = Fit.Contain;
        [Tooltip("Layers for the cutouts. Empty = the MarketingActor layer.")]
        public LayerMask actorLayers;
        [Tooltip("Edit mode only: fast-forward particle systems (fire, smoke, embers) this many seconds before each render " +
                 "and preview, since they don't run outside play mode. 0 = off.")]
        [Min(0f)] public float particleTime = 2f;
        public List<Target> targets = new List<Target>();

        private int ActorMask => actorLayers.value != 0 ? actorLayers.value : LayerMask.GetMask(MarketingSettings.ActorLayer);

        public string Render(Target target, string folder)
        {
            if (target.camera == null)
                return null;

            if (target.logoOnly)
                return LogoCapture.Capture(target.camera, target.width, target.height, folder, target.name, supersample, target.uiCanvases);

            string path = MarketingPaths.PathFor(folder, $"{target.name}_{target.width}x{target.height}", false);
            using (new ParticleFreeze(particleTime))
                return ShotCapture.Capture(target.camera, target.width, target.height, path, supersample, target.actorCutout ? ActorMask : 0,
                    target.includeUi, target.uiCanvases);
        }

        public string RenderAll()
        {
            string folder = MarketingPaths.NewCapsuleFolder();
            foreach (var target in targets)
            {
                if (target.include)
                    Render(target, folder);
            }

            return folder;
        }

        public Texture2D Preview(Target target, int width)
        {
            if (target.camera == null)
                return null;

            if (target.logoOnly)
                return LogoCapture.Preview(target.camera, target.width, target.height, width, target.uiCanvases);

            int height = Mathf.Max(1, Mathf.RoundToInt(width / target.Aspect));
            using (new ParticleFreeze(particleTime))
                return ShotCapture.RenderWithUi(target.camera, width, height, 1, target.includeUi, target.uiCanvases);
        }

        /// <summary>Vertical FOV that shows a source camera's view in a target of another aspect.</summary>
        public static float FitFieldOfView(float sourceFov, float sourceAspect, float targetAspect, Fit fit)
        {
            bool matchWidth = fit == Fit.MatchWidth || (fit == Fit.Contain && targetAspect < sourceAspect);
            if (!matchWidth || targetAspect <= 0f)
                return sourceFov;

            float halfTan = Mathf.Tan(sourceFov * 0.5f * Mathf.Deg2Rad) * sourceAspect / targetAspect;
            return Mathf.Clamp(2f * Mathf.Atan(halfTan) * Mathf.Rad2Deg, 1f, 179f);
        }

        private void OnDrawGizmosSelected()
        {
            foreach (var target in targets)
            {
                if (target.camera == null)
                    continue;

                Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.8f);
                Gizmos.matrix = target.camera.transform.localToWorldMatrix;
                Gizmos.DrawFrustum(Vector3.zero, target.camera.fieldOfView, 4f, target.camera.nearClipPlane, target.Aspect);

                if (target.safeArea.x > 0f && target.safeArea.y > 0f)
                    DrawSafeArea(target, 4f);
            }

            Gizmos.matrix = Matrix4x4.identity;
        }

        private static void DrawSafeArea(Target target, float distance)
        {
            float halfHeight = Mathf.Tan(target.camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * distance * target.safeArea.y;
            float halfWidth = Mathf.Tan(target.camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * distance * target.Aspect * target.safeArea.x;
            Gizmos.color = Color.red;
            Gizmos.DrawWireCube(new Vector3(0f, 0f, distance), new Vector3(halfWidth * 2f, halfHeight * 2f, 0f));
        }
    }
}
