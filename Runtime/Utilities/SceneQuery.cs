using System.Collections.Generic;
using UnityEngine;

namespace ShatterlightStudios.Marketing
{
    /// <summary>
    ///  Components in loaded scenes (including DontDestroyOnLoad and inactive objects), without
    /// FindObjectsByType, whose overloads differ across Unity 6 versions.
    /// </summary>
    public static class SceneQuery
    {
        public static IEnumerable<T> All<T>() where T : Component
        {
            foreach (var component in Resources.FindObjectsOfTypeAll<T>())
            {
                if (component != null && component.gameObject.scene.IsValid() && (component.hideFlags & HideFlags.HideAndDontSave) == 0)
                    yield return component;
            }
        }
    }
}
