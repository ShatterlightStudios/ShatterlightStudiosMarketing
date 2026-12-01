using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace ShatterlightStudios.Marketing
{
    /// <summary>
    ///  Flies the leased main camera on unscaled time, so it works while the game is paused. Input moves a target
    /// pose; the camera eases towards it (Tab switches to slow cinematic easing for recorded fly-throughs).
    /// </summary>
    public class FreeCamModule : MarketingModule
    {
        private MainCameraLease _lease;
        private Vector3 _position;
        private float _yaw;
        private float _pitch;
        private float _roll;
        private float _fieldOfView;
        private float _speed;
        private bool _cinematic;

        /// <summary>Ignores mouse and keys while true (batch capture).</summary>
        public bool Locked { get; set; }
        public Camera Camera => _lease != null ? _lease.Camera : null;
        public Vector3 TargetPosition => _position;
        public Quaternion TargetRotation => Quaternion.Euler(_pitch, _yaw, _roll);
        public float TargetFieldOfView => _fieldOfView;

        public override void Enter()
        {
            _lease = MainCameraLease.Take();
            _speed = Settings.moveSpeed;
            _cinematic = false;
            var transform = Camera.transform;
            SetPose(transform.position, transform.rotation, Camera.fieldOfView);
        }

        public override void Exit()
        {
            _lease?.Release();
            _lease = null;
        }

        /// <summary>Moves the camera; snap skips the easing.</summary>
        public void SetPose(Vector3 position, Quaternion rotation, float fieldOfView, bool snap = true)
        {
            var euler = rotation.eulerAngles;
            _position = position;
            _pitch = Signed(euler.x);
            _yaw = euler.y;
            _roll = Signed(euler.z);
            _fieldOfView = fieldOfView;
            if (snap)
                Apply(1f);
        }

        public override void Tick(Keyboard keyboard, Mouse mouse)
        {
            if (Camera == null)
                return;

            float dt = Time.unscaledDeltaTime;
            if (!Locked)
            {
                if (keyboard.tabKey.wasPressedThisFrame)
                {
                    _cinematic = !_cinematic;
                    Mode.Toast(_cinematic ? "Cinematic camera (slow easing)" : "Responsive camera");
                }

                Look(keyboard, mouse, dt);
                Move(keyboard, dt);
            }

            float smoothing = _cinematic ? Settings.cinematicSmoothing : Settings.smoothing;
            Apply(smoothing <= 0.0001f ? 1f : 1f - Mathf.Exp(-dt / smoothing));
        }

        private void Look(Keyboard keyboard, Mouse mouse, float dt)
        {
            Vector2 delta = mouse.delta.ReadValue() * Settings.lookSensitivity;
            _yaw += delta.x;
            _pitch = Mathf.Clamp(_pitch - delta.y, -89f, 89f);
            _roll += (Hold(keyboard.zKey) - Hold(keyboard.xKey)) * Settings.rollSpeed * dt;
            if (keyboard.rKey.wasPressedThisFrame)
                _roll = 0f;

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Approximately(scroll, 0f))
                return;

            if (keyboard.altKey.isPressed)
            {
                _fieldOfView = Mathf.Clamp(_fieldOfView - Mathf.Sign(scroll) * 2f, 10f, 120f);
                Mode.Toast($"FOV {_fieldOfView:0}");
            }
            else
            {
                _speed = Mathf.Clamp(_speed * (scroll > 0f ? 1.25f : 0.8f), 0.1f, 60f);
                Mode.Toast($"Speed {_speed:0.0} m/s");
            }
        }

        private void Move(Keyboard keyboard, float dt)
        {
            var input = new Vector3(
                Hold(keyboard.dKey) - Hold(keyboard.aKey),
                Hold(keyboard.eKey) - Hold(keyboard.qKey),
                Hold(keyboard.wKey) - Hold(keyboard.sKey));

            float speed = _speed;
            if (keyboard.shiftKey.isPressed)
                speed *= Settings.fastMultiplier;
            if (keyboard.ctrlKey.isPressed)
                speed *= Settings.slowMultiplier;

            _position += Quaternion.Euler(_pitch, _yaw, 0f) * input * (speed * dt);
        }

        private void Apply(float blend)
        {
            var transform = Camera.transform;
            transform.SetPositionAndRotation(
                Vector3.Lerp(transform.position, _position, blend),
                Quaternion.Slerp(transform.rotation, TargetRotation, blend));
            Camera.fieldOfView = Mathf.Lerp(Camera.fieldOfView, _fieldOfView, blend);
        }

        private static float Hold(KeyControl key) => key.isPressed ? 1f : 0f;
        private static float Signed(float angle) => angle > 180f ? angle - 360f : angle;

        public override void Status(StringBuilder text)
        {
            text.Append($"speed {_speed:0.0} · FOV {_fieldOfView:0}");
            if (!Mathf.Approximately(_roll, 0f))
                text.Append($" · roll {_roll:0}");
            if (_cinematic)
                text.Append(" · cinematic");
        }

        public override void Help(StringBuilder text)
        {
            text.Append("<b>Camera</b>  WASD move · Q/E down/up · Shift fast · Ctrl slow · Scroll speed · Alt+Scroll FOV · Z/X roll · R level · Tab cinematic easing");
        }
    }
}
