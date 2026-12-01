using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShatterlightStudios.Marketing
{
    /// <summary>
    ///  Hides every screen-space canvas and UI Toolkit document (HUD, crosshair, console, popups); world-space text
    /// such as nameplates and signs stays. Hide is safe to call repeatedly to catch UI that appeared since.
    /// </summary>
    public static class HudVisibility
    {
        private static readonly List<Canvas> Canvases = new List<Canvas>();
        private static readonly List<UIDocument> Documents = new List<UIDocument>();

        public static bool Hidden { get; private set; }

        public static void Hide()
        {
            Hidden = true;

            foreach (var canvas in SceneQuery.All<Canvas>())
            {
                if (!canvas.isActiveAndEnabled || !canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace)
                    continue;

                canvas.enabled = false;
                Canvases.Add(canvas);
            }

            foreach (var document in SceneQuery.All<UIDocument>())
            {
                var root = document.rootVisualElement;
                if (root == null || root.resolvedStyle.display == DisplayStyle.None)
                    continue;

                root.style.display = DisplayStyle.None;
                Documents.Add(document);
            }
        }

        public static void Show()
        {
            Hidden = false;

            foreach (var canvas in Canvases)
            {
                if (canvas != null)
                    canvas.enabled = true;
            }

            foreach (var document in Documents)
            {
                if (document != null && document.rootVisualElement != null)
                    document.rootVisualElement.style.display = StyleKeyword.Null;
            }

            Canvases.Clear();
            Documents.Clear();
        }
    }
}
