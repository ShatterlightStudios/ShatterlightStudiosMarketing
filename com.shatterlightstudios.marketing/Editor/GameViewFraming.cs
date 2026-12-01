using System;
using System.Collections.Generic;
using System.Linq;
using ShatterlightStudios.Marketing;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ShatterlightStudios.Marketing.EditorTools
{
    /// <summary>
    ///  Frames capsule cameras from whatever the Game view shows: the main camera in edit mode, or the marketing
    /// fly camera (tagged MainCamera) in play mode. FOV is refitted per format (<see cref="CapsuleRig.Fit"/>).
    /// Framing done in play mode is replayed onto the scene's cameras when play mode stops.
    /// </summary>
    [InitializeOnLoad]
    public static class GameViewFraming
    {
        private const string PendingKey = "Shatterlight.Marketing.PendingCapsuleFrames";

        [Serializable]
        private class Pending
        {
            public string scene;
            public string path;
            public Vector3 position;
            public Quaternion rotation;
            public float fieldOfView;
        }

        [Serializable]
        private class PendingList
        {
            public List<Pending> items = new List<Pending>();
        }

        static GameViewFraming() => EditorApplication.playModeStateChanged += OnPlayModeChanged;

        /// <summary>The camera the Game view is showing, never one of the rig's own cameras.</summary>
        public static Camera Source(CapsuleRig rig)
        {
            bool IsRig(Camera c) => rig.targets.Any(t => t.camera == c);

            var main = Camera.main;
            if (main != null && !IsRig(main))
                return main;

            return Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)
                .Where(c => c.isActiveAndEnabled && c.targetTexture == null && !IsRig(c))
                .OrderByDescending(c => c.depth)
                .FirstOrDefault();
        }

        public static void Frame(CapsuleRig rig, CapsuleRig.Target target, Camera source)
        {
            if (target.camera == null || source == null)
                return;

            var t = source.transform;
            float fov = CapsuleRig.FitFieldOfView(source.fieldOfView, source.aspect, target.Aspect, rig.gameViewFit);

            Undo.RecordObject(target.camera.transform, "Frame Capsule From Game View");
            Undo.RecordObject(target.camera, "Frame Capsule From Game View");
            target.camera.transform.SetPositionAndRotation(t.position, t.rotation);
            target.camera.fieldOfView = fov;

            if (Application.isPlaying)
                Remember(target.camera, t.position, t.rotation, fov);
        }

        private static void Remember(Camera camera, Vector3 position, Quaternion rotation, float fov)
        {
            var list = Load();
            string scene = camera.gameObject.scene.path;
            string path = PathOf(camera.transform);
            list.items.RemoveAll(p => p.scene == scene && p.path == path);
            list.items.Add(new Pending { scene = scene, path = path, position = position, rotation = rotation, fieldOfView = fov });
            SessionState.SetString(PendingKey, JsonUtility.ToJson(list));
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode)
                return;

            var list = Load();
            SessionState.EraseString(PendingKey);
            int applied = 0;
            foreach (var p in list.items)
            {
                var camera = Find(p.scene, p.path);
                if (camera == null)
                    continue;

                Undo.RecordObject(camera.transform, "Keep Play Mode Capsule Framing");
                Undo.RecordObject(camera, "Keep Play Mode Capsule Framing");
                camera.transform.SetPositionAndRotation(p.position, p.rotation);
                camera.fieldOfView = p.fieldOfView;
                EditorSceneManager.MarkSceneDirty(camera.gameObject.scene);
                applied++;
            }

            if (applied > 0)
                Debug.Log($"[Marketing] Kept {applied} capsule framing(s) from play mode. Save the scene to keep them.");
        }

        private static PendingList Load()
        {
            string json = SessionState.GetString(PendingKey, "");
            return string.IsNullOrEmpty(json) ? new PendingList() : JsonUtility.FromJson<PendingList>(json) ?? new PendingList();
        }

        private static string PathOf(Transform t)
        {
            var names = new List<string>();
            for (; t != null; t = t.parent)
                names.Insert(0, t.name);
            return string.Join("/", names);
        }

        private static Camera Find(string scenePath, string path)
        {
            var scene = SceneManager.GetSceneByPath(scenePath);
            if (!scene.IsValid() || !scene.isLoaded)
                return null;

            int slash = path.IndexOf('/');
            string rootName = slash < 0 ? path : path.Substring(0, slash);
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name != rootName)
                    continue;
                var t = slash < 0 ? root.transform : root.transform.Find(path.Substring(slash + 1));
                if (t != null && t.TryGetComponent(out Camera camera))
                    return camera;
            }

            return null;
        }
    }
}
