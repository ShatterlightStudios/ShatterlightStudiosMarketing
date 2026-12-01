using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace ShatterlightStudios.Marketing
{
    /// <summary>
    ///  Saved camera shots for one location (the hub, a forest level, a dungeon seed). Ctrl+1..9 in marketing mode
    /// writes slots, 1..9 jumps to them, F11 captures every shot with Capture ticked. Edit names and values here.
    /// </summary>
    [MovedFrom(true, "ProfitOrPeril.Marketing", "ProfitOrPeril")]
    [CreateAssetMenu(menuName = "Shatterlight/Marketing/Shot List", fileName = "Shots_New")]
    public class ShotList : ScriptableObject
    {
        [TextArea] public string notes;
        public List<Shot> shots = new List<Shot>();

        public Shot Get(int slot) => slot > 0 ? shots.Find(s => s.slot == slot) : null;

        public Shot Set(int slot, Vector3 position, Quaternion rotation, float fieldOfView, LookState look)
        {
            var shot = Get(slot);
            if (shot == null)
            {
                shot = new Shot { name = $"{name}_{slot:00}", slot = slot };
                shots.Add(shot);
                shots.Sort((a, b) => a.slot.CompareTo(b.slot));
            }

            shot.position = position;
            shot.rotation = rotation;
            shot.fieldOfView = fieldOfView;
            shot.look = look;
            MarkDirty();
            return shot;
        }

        private void MarkDirty()
        {
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }
    }

    [Serializable]
    public class Shot
    {
        public string name;
        [Tooltip("Number key 1-9. 0 = only captured by F11, no key.")]
        [Range(0, 9)] public int slot;
        [Tooltip("Included when F11 captures the whole list.")]
        public bool capture = true;
        public Vector3 position;
        public Quaternion rotation = Quaternion.identity;
        public float fieldOfView = 60f;
        public LookState look = new LookState { fogScale = 1f, focusDistance = 10f };
    }
}
