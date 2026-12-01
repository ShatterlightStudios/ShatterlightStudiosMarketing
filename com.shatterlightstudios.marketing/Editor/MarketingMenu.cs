using ShatterlightStudios.Marketing;
using UnityEditor;
using UnityEngine;

namespace ShatterlightStudios.Marketing.EditorTools
{
    /// <summary>
    ///  Tools > Shatterlight > Marketing. See the package README for the workflow.
    /// Project assets go under Assets/_Project when the project has one (studio layout), otherwise Assets/Marketing.
    /// </summary>
    public static class MarketingMenu
    {
        private const string Root = "Tools/Shatterlight/Marketing/";

        private static string ProjectRoot => AssetDatabase.IsValidFolder("Assets/_Project") ? "Assets/_Project" : "Assets/Marketing";
        private static string SettingsFolder => ProjectRoot + "/Resources/" + System.IO.Path.GetDirectoryName(MarketingSettings.ResourcePath);
        private static string ShotsFolder => ProjectRoot + (ProjectRoot == "Assets/_Project" ? "/ScriptableObjects/Marketing" : "/Shots");

        [MenuItem(Root + "Setup", priority = 0)]
        public static void Setup()
        {
            int layer = EnsureLayer(MarketingSettings.ActorLayer);

            var settings = Resources.Load<MarketingSettings>(MarketingSettings.ResourcePath);
            if (settings == null)
            {
                EnsureFolder(SettingsFolder);
                settings = ScriptableObject.CreateInstance<MarketingSettings>();
                AssetDatabase.CreateAsset(settings, $"{SettingsFolder}/MarketingSettings.asset");
            }

            if (settings.actorLayers.value == 0 && layer >= 0)
                settings.actorLayers = 1 << layer;
            if (settings.shotList == null)
                settings.shotList = CreateShotList("Shots_Hub");

            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Selection.activeObject = settings;
            Debug.Log($"[Marketing] Ready: {AssetDatabase.GetAssetPath(settings)}, layer '{MarketingSettings.ActorLayer}' = {layer}. Press F8 in play mode.", settings);
        }

        [MenuItem(Root + "New Shot List", priority = 1)]
        public static void NewShotList() => Selection.activeObject = CreateShotList("Shots_New");

        [MenuItem(Root + "Make Puppet From Selected Prefab", priority = 20)]
        public static void MakePuppet() => PuppetMaker.MakeFromSelection();

        [MenuItem(Root + "Make Puppet From Selected Prefab", true)]
        private static bool CanMakePuppet() => Selection.activeGameObject != null;

        [MenuItem(Root + "Create Capsule Rig", priority = 21)]
        public static void CreateCapsuleRig() => CapsuleRigFactory.Create();

        [MenuItem(Root + "Image Resizer", priority = 30)]
        public static void OpenImageResizer() => ImageResizerWindow.Open();

        [MenuItem(Root + "Open Output Folder", priority = 40)]
        public static void OpenOutput()
        {
            _ = MarketingPaths.Screenshots;
            _ = MarketingPaths.Capsules;
            EditorUtility.RevealInFinder(MarketingPaths.Screenshots);
        }

        private static ShotList CreateShotList(string name)
        {
            EnsureFolder(ShotsFolder);
            var list = ScriptableObject.CreateInstance<ShotList>();
            AssetDatabase.CreateAsset(list, AssetDatabase.GenerateUniqueAssetPath($"{ShotsFolder}/{name}.asset"));
            AssetDatabase.SaveAssets();
            return list;
        }

        /// <summary>Index of the named layer, adding it to the first free user layer if needed (-1 if full).</summary>
        public static int EnsureLayer(string layerName)
        {
            int existing = LayerMask.NameToLayer(layerName);
            if (existing >= 0)
                return existing;

            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
            {
                var entry = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(entry.stringValue))
                    continue;

                entry.stringValue = layerName;
                tagManager.ApplyModifiedProperties();
                return i;
            }

            Debug.LogError($"[Marketing] No free layer for '{layerName}'.");
            return -1;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            int slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}
