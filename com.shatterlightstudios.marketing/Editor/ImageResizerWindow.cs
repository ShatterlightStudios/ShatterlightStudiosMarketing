#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShatterlightStudios.Marketing.EditorTools
{
    /// <summary>
    ///  Tools > Shatterlight > Marketing > Image Resizer. Batch-resizes images, keeping aspect ratio.
    /// </summary>
    public class ImageResizerWindow : EditorWindow
    {
        private const string PrefsKey = "Shatterlight.Marketing.ImageResizer";

        private readonly ImageResizeSettings _settings = new ImageResizeSettings();
        private readonly List<string> _files = new List<string>();
        private readonly Dictionary<string, Vector2Int> _sizes = new Dictionary<string, Vector2Int>();
        private Vector2 _scroll;

        public static void Open() => GetWindow<ImageResizerWindow>("Image Resizer").minSize = new Vector2(400, 440);

        private void OnEnable()
        {
            string json = EditorPrefs.GetString(PrefsKey, "");
            if (!string.IsNullOrEmpty(json))
                JsonUtility.FromJsonOverwrite(json, _settings);
        }

        private void OnDisable() => EditorPrefs.SetString(PrefsKey, JsonUtility.ToJson(_settings));

        private void OnGUI()
        {
            DrawSizeSettings();
            EditorGUILayout.Space();
            DrawOutputSettings();
            EditorGUILayout.Space();
            DrawAddButtons();
            DrawDropArea();
            DrawFileList();
            DrawResizeButton();
        }

        private void DrawSizeSettings()
        {
            EditorGUILayout.LabelField("Size", EditorStyles.boldLabel);
            _settings.mode = (ResizeMode)EditorGUILayout.EnumPopup("Mode", _settings.mode);

            switch (_settings.mode)
            {
                case ResizeMode.Percentage:
                    _settings.percentage = EditorGUILayout.Slider("Percent", _settings.percentage, 1f, 400f);
                    break;
                case ResizeMode.Width:
                    _settings.width = Mathf.Max(1, EditorGUILayout.IntField("Width", _settings.width));
                    break;
                case ResizeMode.Height:
                    _settings.height = Mathf.Max(1, EditorGUILayout.IntField("Height", _settings.height));
                    break;
                case ResizeMode.FitWithin:
                    _settings.width = Mathf.Max(1, EditorGUILayout.IntField("Max Width", _settings.width));
                    _settings.height = Mathf.Max(1, EditorGUILayout.IntField("Max Height", _settings.height));
                    break;
            }

            _settings.allowUpscale = EditorGUILayout.Toggle("Allow Upscale", _settings.allowUpscale);
        }

        private void DrawOutputSettings()
        {
            EditorGUILayout.LabelField("Output", EditorStyles.boldLabel);
            _settings.format = (ResizeFormat)EditorGUILayout.EnumPopup("Format", _settings.format);
            if (_settings.format == ResizeFormat.JPG)
                _settings.jpgQuality = EditorGUILayout.IntSlider("JPG Quality", _settings.jpgQuality, 1, 100);
            _settings.suffix = EditorGUILayout.TextField("File Suffix", _settings.suffix);
            _settings.nextToSource = EditorGUILayout.Toggle("Next To Source", _settings.nextToSource);

            using (new EditorGUI.DisabledScope(_settings.nextToSource))
            using (new EditorGUILayout.HorizontalScope())
            {
                string shown = string.IsNullOrEmpty(_settings.outputFolder) ? "Marketing/Resized (default)" : _settings.outputFolder;
                EditorGUILayout.LabelField("Output Folder", shown);
                if (GUILayout.Button("...", GUILayout.Width(28)))
                {
                    string picked = EditorUtility.OpenFolderPanel("Output Folder", _settings.outputFolder, "");
                    if (!string.IsNullOrEmpty(picked))
                        _settings.outputFolder = picked;
                }
                if (GUILayout.Button("Reset", GUILayout.Width(48)))
                    _settings.outputFolder = "";
            }

            if (GUILayout.Button("Open Output Folder"))
                EditorUtility.RevealInFinder(string.IsNullOrEmpty(_settings.outputFolder) ? MarketingPaths.Resized : _settings.outputFolder);

            if (_settings.nextToSource && string.IsNullOrEmpty(_settings.suffix))
                EditorGUILayout.HelpBox("Next To Source with no suffix overwrites the originals.", MessageType.Warning);
        }

        private void DrawAddButtons()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Add File"))
                    AddFile();
                if (GUILayout.Button("Add Folder"))
                    AddFolder();
                if (GUILayout.Button("Add Selection"))
                    AddSelection();
                if (GUILayout.Button("Clear"))
                {
                    _files.Clear();
                    _sizes.Clear();
                }
            }
        }

        private void DrawDropArea()
        {
            var rect = GUILayoutUtility.GetRect(0, 40, GUILayout.ExpandWidth(true));
            GUI.Box(rect, "Drag images here (Project window or File Explorer)", EditorStyles.helpBox);

            var evt = Event.current;
            if (!rect.Contains(evt.mousePosition) || (evt.type != EventType.DragUpdated && evt.type != EventType.DragPerform))
                return;

            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            if (evt.type == EventType.DragPerform)
            {
                DragAndDrop.AcceptDrag();
                foreach (string path in DragAndDrop.paths)
                    AddPath(path);
            }
            evt.Use();
        }

        private void DrawFileList()
        {
            EditorGUILayout.LabelField($"Files ({_files.Count})", EditorStyles.boldLabel);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            for (int i = _files.Count - 1; i >= 0; i--)
            {
                string path = _files[i];
                var source = _sizes[path];
                var target = _settings.TargetSize(source.x, source.y);

                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(new GUIContent(Path.GetFileName(path), path), GUILayout.MinWidth(120));
                    EditorGUILayout.LabelField($"{source.x}x{source.y} → {target.x}x{target.y}", GUILayout.Width(180));
                    if (GUILayout.Button("-", GUILayout.Width(22)))
                    {
                        _files.RemoveAt(i);
                        _sizes.Remove(path);
                    }
                }
            }
            EditorGUILayout.EndScrollView();
        }

        private void DrawResizeButton()
        {
            using (new EditorGUI.DisabledScope(_files.Count == 0))
            {
                if (GUILayout.Button("Resize", GUILayout.Height(30)))
                    ResizeAll();
            }
        }

        private void ResizeAll()
        {
            int done = 0;
            try
            {
                for (int i = 0; i < _files.Count; i++)
                {
                    if (EditorUtility.DisplayCancelableProgressBar("Resizing", Path.GetFileName(_files[i]), (float)i / _files.Count))
                        break;
                    if (ImageResizer.Resize(_files[i], _settings) != null)
                        done++;
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            AssetDatabase.Refresh();
            Debug.Log($"[Marketing] Resized {done}/{_files.Count} image(s) to {ImageResizer.OutputFolder(_files[0], _settings)}.");
        }

        private void AddFile()
        {
            string path = EditorUtility.OpenFilePanelWithFilters("Add Image", "", new[] { "Images", "png,jpg,jpeg" });
            if (!string.IsNullOrEmpty(path))
                AddPath(path);
        }

        private void AddFolder()
        {
            string folder = EditorUtility.OpenFolderPanel("Add Folder", "", "");
            if (string.IsNullOrEmpty(folder))
                return;
            foreach (string file in Directory.GetFiles(folder).Where(ImageResizer.IsSupported))
                AddPath(file);
        }

        private void AddSelection()
        {
            foreach (var texture in Selection.objects.OfType<Texture2D>())
                AddPath(AssetDatabase.GetAssetPath(texture));
        }

        private void AddPath(string path)
        {
            if (string.IsNullOrEmpty(path))
                return;

            string full = Path.GetFullPath(path).Replace('\\', '/');
            if (!ImageResizer.IsSupported(full) || _files.Contains(full))
                return;

            var size = ImageResizer.ReadSize(full);
            if (size == Vector2Int.zero)
                return;

            _files.Add(full);
            _sizes[full] = size;
        }
    }
}
#endif
