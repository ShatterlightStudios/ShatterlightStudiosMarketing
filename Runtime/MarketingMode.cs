using System;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace ShatterlightStudios.Marketing
{
    /// <summary>
    ///  Photo/trailer mode: F8 takes over the main camera with a free camera, freezes gameplay input and hides the HUD;
    /// the modules add look controls, shot bookmarks and hi-res capture. Exists in the editor and development builds,
    /// or any build started with <c>-marketing</c>. Inert until F8.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public class MarketingMode : MonoBehaviour
    {
        private const float ToastSeconds = 2.5f;

        private readonly StringBuilder _text = new StringBuilder(512);
        private MarketingModule[] _modules;
        private int _overlay; // 0 help, 1 status, 2 hidden
        private string _toast;
        private float _toastUntil;
        private CursorLockMode _cursorLock;
        private bool _cursorVisible;
        private GUIStyle _style;

        public static MarketingMode Instance { get; private set; }
        public bool Active { get; private set; }
        public MarketingSettings Settings { get; private set; }
        public FreeCamModule FreeCam { get; private set; }
        public LookModule Look { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            bool allowed = Application.isEditor || Debug.isDebugBuild || Environment.GetCommandLineArgs().Contains("-marketing");
            if (!allowed || Application.isBatchMode || Instance != null)
                return;

            var go = new GameObject("[Marketing]");
            DontDestroyOnLoad(go);
            go.AddComponent<MarketingMode>();
        }

        private void Awake()
        {
            Instance = this;
            Settings = MarketingSettings.Load();

            FreeCam = gameObject.AddComponent<FreeCamModule>();
            Look = gameObject.AddComponent<LookModule>();
            _modules = new MarketingModule[]
            {
                FreeCam,
                gameObject.AddComponent<PresentationModule>(),
                Look,
                gameObject.AddComponent<ShotModule>()
            };

            foreach (var module in _modules)
                module.Bind(this);

            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Active)
                Exit();
            if (Instance == this)
                Instance = null;
        }

        private void LateUpdate()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || mouse == null)
                return;

            if (keyboard.f8Key.wasPressedThisFrame)
            {
                if (Active)
                    Exit();
                else
                    Enter();
            }

            if (!Active)
                return;

            if (keyboard.f1Key.wasPressedThisFrame)
                _overlay = (_overlay + 1) % 3;

            foreach (var module in _modules)
                module.Tick(keyboard, mouse);

            // Menus and the game re-free the cursor; keep it for mouse look
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public void Toast(string message)
        {
            _toast = message;
            _toastUntil = Time.realtimeSinceStartup + ToastSeconds;
            Debug.Log($"[Marketing] {message}");
        }

        private void Enter()
        {
            _cursorLock = Cursor.lockState;
            _cursorVisible = Cursor.visible;
            Active = true;
            foreach (var module in _modules)
                module.Enter();
            MarketingHooks.RaiseEntered();
            Toast("Marketing mode on. F1 for keys.");
        }

        private void Exit()
        {
            for (int i = _modules.Length - 1; i >= 0; i--)
                _modules[i].Exit();
            Active = false;
            Cursor.lockState = _cursorLock;
            Cursor.visible = _cursorVisible;
            MarketingHooks.RaiseExited();
        }

        // The main camera belongs to the old scene; hand everything back rather than hold a dead camera
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Active && mode == LoadSceneMode.Single)
                Exit();
        }

        private void OnGUI()
        {
            if (!Active || _overlay == 2)
                return;

            _text.Clear();
            _text.Append("<b>MARKETING</b>   F8 exit · F1 ").Append(_overlay == 0 ? "status only" : "hide all").Append('\n');
            foreach (var module in _modules)
                module.Status(_text);

            if (_overlay == 0)
            {
                _text.Append('\n');
                foreach (var module in _modules)
                {
                    _text.Append('\n');
                    module.Help(_text);
                }
            }

            if (Time.realtimeSinceStartup < _toastUntil)
                _text.Append("\n<color=#9BE15D>").Append(_toast).Append("</color>");

            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.UpperLeft,
                    richText = true,
                    fontSize = 14,
                    wordWrap = false,
                    padding = new RectOffset(10, 10, 8, 8)
                };
            }

            var content = new GUIContent(_text.ToString());
            var size = _style.CalcSize(content);
            GUI.Box(new Rect(12f, 12f, size.x, size.y), content, _style);
        }
    }
}
