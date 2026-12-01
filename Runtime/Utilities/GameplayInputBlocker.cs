using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShatterlightStudios.Marketing
{
    /// <summary>
    ///  Disables every enabled input action (player, UI) so flying the camera doesn't drive the game, and re-enables
    /// exactly those on Restore. Cinemachine look components are paused too: they can re-enable their own actions,
    /// and would otherwise keep turning the game's camera (found by name, so Cinemachine isn't a dependency).
    /// Marketing mode reads devices directly, so it isn't affected.
    /// </summary>
    public static class GameplayInputBlocker
    {
        private static readonly string[] LookComponents = { "CinemachineInputAxisController", "CinemachineInputProvider" };

        private static readonly List<InputAction> Blocked = new List<InputAction>();
        private static readonly List<Behaviour> Paused = new List<Behaviour>();

        public static void Block()
        {
            Restore();
            Blocked.AddRange(InputSystem.ListEnabledActions());
            foreach (var action in Blocked)
                action.Disable();

            foreach (var behaviour in SceneQuery.All<Behaviour>())
            {
                if (!behaviour.enabled || Array.IndexOf(LookComponents, behaviour.GetType().Name) < 0)
                    continue;

                behaviour.enabled = false;
                Paused.Add(behaviour);
            }
        }

        public static void Restore()
        {
            foreach (var action in Blocked)
            {
                if (action != null)
                    action.Enable();
            }

            foreach (var behaviour in Paused)
            {
                if (behaviour != null)
                    behaviour.enabled = true;
            }

            Blocked.Clear();
            Paused.Clear();
        }
    }
}
