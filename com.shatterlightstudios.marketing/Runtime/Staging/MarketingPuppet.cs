using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;

namespace ShatterlightStudios.Marketing
{
    /// <summary>
    ///  A posed, non-networked stand-in for staged shots (key art, capsules, Timeline trailer shots). Made by
    /// Tools > Shatterlight > Marketing > Make Puppet From Selected Prefab, which strips the gameplay scripts.
    /// Holds one frame of a clip in edit and play mode; leave Pose empty when a Timeline animates it.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [MovedFrom(true, "ProfitOrPeril.Marketing", "ProfitOrPeril")]
    public class MarketingPuppet : MonoBehaviour
    {
        /// <summary>Tints handed out when a source has no palette of its own.</summary>
        public static readonly Color[] DefaultPalette =
        {
            new Color(1f, 0.93f, 0.22f),
            new Color(1f, 0.45f, 0.12f),
            new Color(0.3f, 0.62f, 1f),
            new Color(0.42f, 0.86f, 0.32f)
        };

        [Header("Tint")]
        [Tooltip("Renderer whose material slots take the tint (a player's suit or team colour). Empty = no tint.")]
        [FormerlySerializedAs("suit")] [SerializeField] private Renderer tintRenderer;
        [FormerlySerializedAs("suitSlots")] [SerializeField] private int[] tintSlots = new int[0];
        [FormerlySerializedAs("suitColor")] [SerializeField] private Color tintColor = Color.white;
        [Tooltip("Shader colour property the tint sets (_BaseColor for URP Lit).")]
        [SerializeField] private string colorProperty = "_BaseColor";

        [Header("Pose")]
        [Tooltip("Any clip for this rig. Empty = leave the bones alone.")]
        [SerializeField] private AnimationClip pose;
        [Range(0f, 1f)] [SerializeField] private float poseTime;

        [Header("Lights")]
        [Tooltip("Turns on lights inside the puppet, such as the rig's flashlight.")]
        [SerializeField] private bool lightsOn = true;

        private Animator _animator;
        private PlayableGraph _graph;
        private AnimationClipPlayable _playable;
        private AnimationClip _graphClip;

        public Bounds Bounds
        {
            get
            {
                var renderers = GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0)
                    return new Bounds(transform.position, Vector3.one);

                var bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                    bounds.Encapsulate(renderers[i].bounds);
                return bounds;
            }
        }

        public void Configure(Renderer renderer, int[] slots, Color color, string property = null)
        {
            tintRenderer = renderer;
            tintSlots = slots ?? new int[0];
            tintColor = color;
            if (!string.IsNullOrEmpty(property))
                colorProperty = property;
            Refresh();
        }

        private void OnEnable() => Refresh();

        private void OnDisable() => DestroyGraph();

        private void OnValidate()
        {
#if UNITY_EDITOR
            // Bones can't move inside OnValidate
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this != null)
                    Refresh();
            };
#endif
        }

        private void LateUpdate()
        {
            if (Application.isPlaying && pose != null)
                HoldPose();
        }

        public void Refresh()
        {
            ApplyTint();
            ApplyLights();
            HoldPose();
        }

        private void ApplyTint()
        {
            if (tintRenderer == null || tintSlots == null || string.IsNullOrEmpty(colorProperty))
                return;

            int property = Shader.PropertyToID(colorProperty);
            var block = new MaterialPropertyBlock();
            foreach (int slot in tintSlots)
            {
                if (slot < 0 || slot >= tintRenderer.sharedMaterials.Length)
                    continue;

                tintRenderer.GetPropertyBlock(block, slot);
                block.SetColor(property, tintColor);
                tintRenderer.SetPropertyBlock(block, slot);
            }
        }

        private void ApplyLights()
        {
            foreach (var light in GetComponentsInChildren<Light>(true))
                light.enabled = lightsOn;
        }

        private void HoldPose()
        {
            if (pose == null)
            {
                DestroyGraph();
                return;
            }

            if (_animator == null)
                _animator = GetComponentInChildren<Animator>();
            if (_animator == null)
                return;

            if (!_graph.IsValid() || _graphClip != pose)
                BuildGraph();

            _playable.SetTime(pose.length * poseTime);
            _graph.Evaluate();
        }

        private void BuildGraph()
        {
            DestroyGraph();
            _graph = PlayableGraph.Create($"{name} Pose");
            _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            _playable = AnimationClipPlayable.Create(_graph, pose);
            _playable.SetApplyFootIK(false);
            AnimationPlayableOutput.Create(_graph, "Pose", _animator).SetSourcePlayable(_playable);
            _graphClip = pose;
        }

        private void DestroyGraph()
        {
            if (_graph.IsValid())
                _graph.Destroy();
            _graphClip = null;
        }
    }
}
