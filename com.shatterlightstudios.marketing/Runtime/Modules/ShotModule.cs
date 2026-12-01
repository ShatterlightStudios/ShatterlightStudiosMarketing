using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShatterlightStudios.Marketing
{
    /// <summary>
    ///  Bookmarks and capture: Ctrl+1..9 saves the camera and look into the active <see cref="ShotList"/>, 1..9 jumps
    /// back, F12 saves a screenshot at the settings' size (Shift adds the actor cutout), F11 re-shoots the whole list.
    /// </summary>
    public class ShotModule : MarketingModule
    {
        private ShotList _list;
        private bool _busy;
        private int _captured;

        public override void Enter()
        {
            _list = Settings.shotList;
            if (_list == null)
            {
                _list = ScriptableObject.CreateInstance<ShotList>();
                _list.name = "Unsaved";
                Mode.Toast("No shot list in MarketingSettings: shots last until you stop playing");
            }
        }

        public override void Exit()
        {
            StopAllCoroutines();
            _busy = false;
            Mode.FreeCam.Locked = false;
        }

        public override void Tick(Keyboard keyboard, Mouse mouse)
        {
            if (_busy)
                return;

            for (int slot = 1; slot <= 9; slot++)
            {
                if (!keyboard[(Key)((int)Key.Digit1 + slot - 1)].wasPressedThisFrame)
                    continue;

                if (keyboard.ctrlKey.isPressed)
                    Save(slot);
                else
                    Go(slot);
            }

            if (keyboard.f12Key.wasPressedThisFrame)
            {
                bool cutout = keyboard.shiftKey.isPressed;
                string path = Capture($"{_list.name}_free", cutout, stamp: true);
                Mode.Toast($"Saved {System.IO.Path.GetFileName(path)}{(cutout ? " + actors" : "")}");
            }

            if (keyboard.f11Key.wasPressedThisFrame)
                StartCoroutine(CaptureAll());
        }

        private void Save(int slot)
        {
            var cam = Mode.FreeCam;
            var shot = _list.Set(slot, cam.TargetPosition, cam.TargetRotation, cam.TargetFieldOfView, Mode.Look.State);
            Mode.Toast($"Saved shot {slot}: {shot.name}");
        }

        private bool Go(int slot)
        {
            var shot = _list.Get(slot);
            if (shot == null)
            {
                Mode.Toast($"No shot {slot} in {_list.name}");
                return false;
            }

            Apply(shot);
            Mode.Toast($"Shot {slot}: {shot.name}");
            return true;
        }

        private void Apply(Shot shot)
        {
            Mode.FreeCam.SetPose(shot.position, shot.rotation, shot.fieldOfView);
            Mode.Look.Apply(shot.look);
        }

        private string Capture(string name, bool cutout, bool stamp)
        {
            var camera = Mode.FreeCam.Camera;
            if (camera == null)
                return null;

            string path = MarketingPaths.PathFor(MarketingPaths.Screenshots, name, stamp);
            _captured++;
            return ShotCapture.Capture(camera, Settings.screenshotWidth, Settings.screenshotHeight, path, Settings.supersample,
                cutout ? Settings.ActorMask : 0);
        }

        private IEnumerator CaptureAll()
        {
            _busy = true;
            var cam = Mode.FreeCam;
            cam.Locked = true;
            Vector3 position = cam.TargetPosition;
            Quaternion rotation = cam.TargetRotation;
            float fieldOfView = cam.TargetFieldOfView;
            var look = Mode.Look.State;
            int count = 0;

            foreach (var shot in _list.shots)
            {
                if (!shot.capture)
                    continue;

                Apply(shot);
                for (int i = 0; i < Mathf.Max(1, Settings.settleFrames); i++)
                    yield return null;

                Capture(shot.name, false, stamp: true);
                count++;
            }

            cam.SetPose(position, rotation, fieldOfView);
            cam.Locked = false;
            Mode.Look.Apply(look);
            Mode.Toast($"Captured {count} shots from {_list.name} to Marketing/Screenshots");
            _busy = false;
        }

        public override void Status(StringBuilder text)
        {
            if (_list != null)
                text.Append($"\nshots: {_list.name} ({_list.shots.Count}) · {Settings.screenshotWidth}x{Settings.screenshotHeight}");
            if (_captured > 0)
                text.Append($" · {_captured} captured");
            if (_busy)
                text.Append(" · CAPTURING...");
        }

        public override void Help(StringBuilder text)
        {
            text.Append("<b>Shots</b>  1-9 go · Ctrl+1-9 save · F12 capture · Shift+F12 capture + actor cutout · F11 capture the whole list");
        }
    }
}
