using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ShatterlightStudios.Marketing
{
    /// <summary>
    ///  Particle systems don't run in edit mode, so edit-mode captures show them empty. While this is alive, every active
    /// root particle system is fast-forwarded by a fixed time; disposing clears them again. Wrap a whole capture in one so
    /// the beauty and cutout passes see the same particles. Does nothing in play mode, where they're already live.
    /// </summary>
    public sealed class ParticleFreeze : IDisposable
    {
        private readonly List<ParticleSystem> _systems = new List<ParticleSystem>();

        public ParticleFreeze(float seconds)
        {
            if (Application.isPlaying || seconds <= 0f)
                return;

            foreach (var system in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
            {
                if (!IsRoot(system))
                    continue;

                system.Simulate(seconds, true, true, true);
                _systems.Add(system);
            }
        }

        public void Dispose()
        {
            foreach (var system in _systems)
            {
                if (system != null)
                    system.Clear(true);
            }
        }

        // Children are simulated with their root
        private static bool IsRoot(ParticleSystem system)
        {
            var parent = system.transform.parent;
            return parent == null || parent.GetComponentInParent<ParticleSystem>() == null;
        }
    }
}
