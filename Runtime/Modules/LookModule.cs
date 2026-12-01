using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ShatterlightStudios.Marketing
{
    /// <summary>
    ///  Marketing-only lighting on top of the level's own: an exposure offset (dark levels read as black rectangles in
    /// store thumbnails), a fog multiplier, bokeh depth of field and a soft light on the camera.
    /// A top-priority global volume carries the post changes; the exposure offset is added to whatever the level's
    /// volumes give, and fog follows the level if it changes it meanwhile.
    /// </summary>
    public class LookModule : MarketingModule
    {
        private const float FocusRange = 300f;

        private GameObject _volumeObject;
        private ColorAdjustments _color;
        private DepthOfField _depthOfField;
        private Light _light;
        private float _exposureOffset;
        private float _baseExposure;
        private float _fogScale = 1f;
        private float _baseFog;
        private float _appliedFog;

        public LookState State => new LookState
        {
            exposureOffset = _exposureOffset,
            fogScale = _fogScale,
            depthOfField = _depthOfField != null && _depthOfField.active,
            focusDistance = _depthOfField != null ? _depthOfField.focusDistance.value : 10f,
            cameraLight = _light != null && _light.enabled
        };

        public override void Enter()
        {
            _volumeObject = new GameObject("Marketing Volume");
            _volumeObject.transform.SetParent(transform, false);
            var volume = _volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10000f;
            volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();

            _color = volume.profile.Add<ColorAdjustments>();
            _depthOfField = volume.profile.Add<DepthOfField>();
            _depthOfField.mode.Override(DepthOfFieldMode.Bokeh);
            _depthOfField.focusDistance.Override(10f);
            _depthOfField.aperture.Override(Settings.aperture);
            _depthOfField.focalLength.Override(Settings.focalLength);
            _depthOfField.active = false;

            _exposureOffset = 0f;
            _fogScale = 1f;
            _baseExposure = CurrentExposure();
            _baseFog = _appliedFog = RenderSettings.fogDensity;
            CreateLight();
        }

        public override void Exit()
        {
            RenderSettings.fogDensity = _baseFog;
            if (_volumeObject != null)
            {
                var volume = _volumeObject.GetComponent<Volume>();
                if (volume != null && volume.profile != null)
                    Destroy(volume.profile);
                Destroy(_volumeObject);
            }

            if (_light != null)
                Destroy(_light.gameObject);
        }

        public void Apply(LookState state)
        {
            _exposureOffset = state.exposureOffset;
            _fogScale = state.fogScale <= 0f ? 1f : state.fogScale;
            _depthOfField.active = state.depthOfField;
            _depthOfField.focusDistance.value = state.focusDistance;
            if (_light != null)
                _light.enabled = state.cameraLight;
        }

        public override void Tick(Keyboard keyboard, Mouse mouse)
        {
            if (keyboard.equalsKey.wasPressedThisFrame || keyboard.numpadPlusKey.wasPressedThisFrame)
                ChangeExposure(Settings.exposureStep);
            if (keyboard.minusKey.wasPressedThisFrame || keyboard.numpadMinusKey.wasPressedThisFrame)
                ChangeExposure(-Settings.exposureStep);
            if (keyboard.rightBracketKey.wasPressedThisFrame)
                ChangeFog(Settings.fogStep);
            if (keyboard.leftBracketKey.wasPressedThisFrame)
                ChangeFog(1f / Settings.fogStep);

            if (keyboard.digit0Key.wasPressedThisFrame)
            {
                _exposureOffset = 0f;
                _fogScale = 1f;
                Mode.Toast("Exposure and fog reset");
            }

            if (keyboard.gKey.wasPressedThisFrame)
            {
                _depthOfField.active = !_depthOfField.active;
                Mode.Toast(_depthOfField.active ? "Depth of field on (F to focus)" : "Depth of field off");
            }

            if (keyboard.fKey.wasPressedThisFrame)
                Focus();

            if (keyboard.lKey.wasPressedThisFrame && _light != null)
                _light.enabled = !_light.enabled;

            UpdateExposure();
            UpdateFog();
        }

        private void ChangeExposure(float step)
        {
            _exposureOffset += step;
            Mode.Toast($"Exposure {_exposureOffset:+0.00;-0.00;0}");
        }

        private void ChangeFog(float factor)
        {
            _fogScale = Mathf.Clamp(_fogScale * factor, 0.01f, 10f);
            Mode.Toast($"Fog x{_fogScale:0.00}");
        }

        // The offset is off at 0, so the stack then shows the level's own value to build on
        private void UpdateExposure()
        {
            bool overriding = !Mathf.Approximately(_exposureOffset, 0f);
            if (!overriding)
                _baseExposure = CurrentExposure();

            _color.postExposure.overrideState = overriding;
            _color.postExposure.value = _baseExposure + _exposureOffset;
        }

        private void UpdateFog()
        {
            if (!Mathf.Approximately(RenderSettings.fogDensity, _appliedFog))
                _baseFog = RenderSettings.fogDensity;

            _appliedFog = _baseFog * _fogScale;
            RenderSettings.fogDensity = _appliedFog;
        }

        private void Focus()
        {
            var camera = Mode.FreeCam.Camera;
            if (camera == null)
                return;

            var ray = new Ray(camera.transform.position, camera.transform.forward);
            float distance = FocusRange;
            if (Physics.Raycast(ray, out var hit, FocusRange, ~0, QueryTriggerInteraction.Ignore))
                distance = hit.distance;

            // Puppets have no colliders
            foreach (var puppet in SceneQuery.All<MarketingPuppet>())
            {
                if (puppet.Bounds.IntersectRay(ray, out float d) && d < distance)
                    distance = d;
            }

            _depthOfField.focusDistance.value = distance;
            _depthOfField.active = true;
            Mode.Toast($"Focus {distance:0.0} m");
        }

        private void CreateLight()
        {
            var camera = Mode.FreeCam.Camera;
            if (camera == null)
                return;

            var go = new GameObject("Marketing Camera Light");
            go.transform.SetParent(camera.transform, false);
            go.transform.localPosition = new Vector3(0.3f, 0.2f, 0f);
            _light = go.AddComponent<Light>();
            _light.type = LightType.Spot;
            _light.color = Settings.lightColor;
            _light.intensity = Settings.lightIntensity;
            _light.range = Settings.lightRange;
            _light.spotAngle = Settings.lightAngle;
            _light.innerSpotAngle = Settings.lightAngle * 0.35f;
            _light.shadows = LightShadows.Soft;
            _light.enabled = false;
        }

        private static float CurrentExposure()
        {
            var stack = VolumeManager.instance.stack;
            var color = stack != null ? stack.GetComponent<ColorAdjustments>() : null;
            return color != null ? color.postExposure.value : 0f;
        }

        public override void Status(StringBuilder text)
        {
            if (!Mathf.Approximately(_exposureOffset, 0f))
                text.Append($" · exposure {_exposureOffset:+0.00;-0.00}");
            if (!Mathf.Approximately(_fogScale, 1f))
                text.Append($" · fog x{_fogScale:0.00}");
            if (_depthOfField != null && _depthOfField.active)
                text.Append($" · DOF {_depthOfField.focusDistance.value:0.0} m");
            if (_light != null && _light.enabled)
                text.Append(" · cam light");
        }

        public override void Help(StringBuilder text)
        {
            text.Append("<b>Look</b>  -/= exposure · [ ] fog · 0 reset · L camera light · G depth of field · F focus on centre");
        }
    }

    [System.Serializable]
    public struct LookState
    {
        public float exposureOffset;
        public float fogScale;
        public bool depthOfField;
        public float focusDistance;
        public bool cameraLight;
    }
}
