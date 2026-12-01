using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace ShatterlightStudios.Marketing
{
    /// <summary>
    ///  Tuning for marketing mode and the capsule rig. Loaded from Resources/Marketing/MarketingSettings
    /// (Tools > Shatterlight > Marketing > Setup makes it); defaults are used if it's missing.
    /// </summary>
    [MovedFrom(true, "ProfitOrPeril.Marketing", "ProfitOrPeril")]
    [CreateAssetMenu(menuName = "Shatterlight/Marketing/Settings", fileName = "MarketingSettings")]
    public class MarketingSettings : ScriptableObject
    {
        public const string ResourcePath = "Marketing/MarketingSettings";
        public const string ActorLayer = "MarketingActor";

        [Header("Capture")]
        public int screenshotWidth = 3840;
        public int screenshotHeight = 2160;
        [Tooltip("2 renders at double size and downsamples: cleaner edges, slower.")]
        [Range(1, 2)] public int supersample = 1;
        [Tooltip("Layers drawn into the *_actors.png cutout. Empty = the MarketingActor layer.")]
        public LayerMask actorLayers;
        [Tooltip("Frames to wait after jumping to a shot before capturing it (lets LODs, shadows and streaming settle).")]
        public int settleFrames = 8;

        [Header("Shots")]
        [Tooltip("The shot list number keys save to and jump through. Keep one per location and swap it here.")]
        public ShotList shotList;

        [Header("Free camera")]
        public float moveSpeed = 3f;
        public float fastMultiplier = 4f;
        public float slowMultiplier = 0.25f;
        public float lookSensitivity = 0.08f;
        public float rollSpeed = 30f;
        [Tooltip("Seconds the camera takes to catch up with input. Tab switches to the cinematic value.")]
        public float smoothing = 0.05f;
        public float cinematicSmoothing = 0.6f;

        [Header("Look")]
        public float exposureStep = 0.25f;
        [Tooltip("Fog density is multiplied or divided by this per press.")]
        public float fogStep = 1.25f;
        public float aperture = 2.8f;
        public float focalLength = 50f;

        [Header("Camera light")]
        public Color lightColor = new Color(1f, 0.92f, 0.82f);
        public float lightIntensity = 2f;
        public float lightRange = 18f;
        public float lightAngle = 75f;

        private static MarketingSettings _instance;

        public int ActorMask => actorLayers.value != 0 ? actorLayers.value : LayerMask.GetMask(ActorLayer);

        public static MarketingSettings Load()
        {
            if (_instance == null)
                _instance = Resources.Load<MarketingSettings>(ResourcePath);
            if (_instance == null)
                _instance = CreateInstance<MarketingSettings>();
            return _instance;
        }
    }
}
