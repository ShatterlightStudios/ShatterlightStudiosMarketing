using System;
using System.Collections.Generic;
using System.Linq;
using ShatterlightStudios.Marketing;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace ShatterlightStudios.Marketing.EditorTools
{
    /// <summary>
    ///  Copies a prefab or scene object into a <see cref="MarketingPuppet"/>: unpacked, every gameplay/network/physics
    /// script and nameplate removed, only meshes, bones, animator, lights and render components kept, put on the
    /// MarketingActor layer. Works on players, enemies and props. Games add <see cref="TintReaders"/> to carry their
    /// player colours over (read before anything is stripped).
    /// </summary>
    public static class PuppetMaker
    {
        private static readonly string[] KeptNamespaces = { "UnityEngine.Rendering", "ShatterlightStudios.Marketing" };

        /// <summary>
        ///  Game hooks that find a tintable renderer on the copy, e.g. from an [InitializeOnLoad] editor class.
        /// The first one that returns true wins.
        /// </summary>
        public static readonly List<TryReadTint> TintReaders = new List<TryReadTint>();

        public delegate bool TryReadTint(GameObject root, out PuppetTint tint);

        public static void MakeFromSelection()
        {
            var source = Selection.activeGameObject;
            if (source == null)
                return;

            var puppet = EditorUtility.IsPersistent(source)
                ? (GameObject)PrefabUtility.InstantiatePrefab(source)
                : Object.Instantiate(source);
            Undo.RegisterCreatedObjectUndo(puppet, "Make Marketing Puppet");

            if (PrefabUtility.IsPartOfPrefabInstance(puppet))
                PrefabUtility.UnpackPrefabInstance(puppet, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            puppet.name = source.name + " (Puppet)";
            if (EditorUtility.IsPersistent(source) && SceneView.lastActiveSceneView != null)
                puppet.transform.position = SceneView.lastActiveSceneView.pivot;

            var tint = ReadTint(puppet);
            Strip(puppet);

            int layer = MarketingMenu.EnsureLayer(MarketingSettings.ActorLayer);
            if (layer >= 0)
            {
                foreach (var t in puppet.GetComponentsInChildren<Transform>(true))
                    t.gameObject.layer = layer;
            }

            var animator = puppet.GetComponentInChildren<Animator>();
            if (animator != null)
            {
                animator.runtimeAnimatorController = null;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            int count = SceneQuery.All<MarketingPuppet>().Count();
            var component = Undo.AddComponent<MarketingPuppet>(puppet);
            var palette = tint.palette != null && tint.palette.Length > 0 ? tint.palette : MarketingPuppet.DefaultPalette;
            component.Configure(tint.renderer, tint.slots, palette[count % palette.Length], tint.colorProperty);

            Selection.activeGameObject = puppet;
            Debug.Log($"[Marketing] Puppet made: {puppet.name}. Pick a Pose clip on MarketingPuppet.", puppet);
        }

        private static PuppetTint ReadTint(GameObject root)
        {
            foreach (var reader in TintReaders)
            {
                try
                {
                    if (reader(root, out var tint))
                        return tint;
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }

            return default;
        }

        private static void Strip(GameObject root)
        {
            // Nameplates and other world text (TextMesh Pro, found by name so TMP isn't a dependency)
            foreach (var text in root.GetComponentsInChildren<Component>(true).Where(IsWorldText).ToArray())
            {
                if (text != null && text.gameObject != root)
                    Undo.DestroyObjectImmediate(text.gameObject);
            }

            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);

            // Scripts first, then whatever they required; anything still required by a kept component stays
            RemovePasses(root, c => c is MonoBehaviour);
            RemovePasses(root, c => true);
        }

        private static void RemovePasses(GameObject root, Func<Component, bool> filter)
        {
            for (int pass = 0; pass < 8; pass++)
            {
                bool removed = false;
                foreach (var component in root.GetComponentsInChildren<Component>(true))
                {
                    if (component == null || Keep(component) || !filter(component) || IsRequired(component))
                        continue;

                    Undo.DestroyObjectImmediate(component);
                    removed = true;
                }

                if (!removed)
                    return;
            }
        }

        private static bool IsWorldText(Component component)
        {
            for (var type = component != null ? component.GetType() : null; type != null; type = type.BaseType)
            {
                if (type.FullName == "TMPro.TMP_Text" || type == typeof(TextMesh))
                    return true;
            }

            return false;
        }

        private static bool Keep(Component component)
        {
            if (component is Transform || component is Renderer || component is MeshFilter || component is Animator ||
                component is Light || component is LODGroup || component is ParticleSystem || component is Cloth)
                return true;

            // Its camera has to go, or the puppet's first-person camera would keep rendering
            if (component is UniversalAdditionalCameraData)
                return false;

            string space = component.GetType().Namespace ?? string.Empty;
            return component is MonoBehaviour && KeptNamespaces.Any(ns => space.StartsWith(ns));
        }

        private static bool IsRequired(Component component)
        {
            foreach (var other in component.GetComponents<Component>())
            {
                if (other == null || other == component)
                    continue;

                foreach (RequireComponent require in other.GetType().GetCustomAttributes(typeof(RequireComponent), true))
                {
                    if (Requires(require.m_Type0, component) || Requires(require.m_Type1, component) || Requires(require.m_Type2, component))
                        return true;
                }
            }

            return false;
        }

        private static bool Requires(Type type, Component component) => type != null && type.IsInstanceOfType(component);
    }

    /// <summary>What a game's tint reader found: the renderer and slots to colour, its palette, the shader property.</summary>
    public struct PuppetTint
    {
        public Renderer renderer;
        public int[] slots;
        public Color[] palette;
        public string colorProperty;
    }
}
