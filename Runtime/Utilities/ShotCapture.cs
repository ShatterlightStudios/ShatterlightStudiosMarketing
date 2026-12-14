using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace ShatterlightStudios.Marketing
{
    /// <summary>
    ///  Renders a camera straight to PNG at any size, independent of the Game view, in play or edit mode.
    /// Supersample 2 renders at double size and downsamples for clean edges.
    /// With an actor mask it also writes name_actors.png: the beauty pass with an alpha channel cut from a second
    /// render that only draws those layers, for putting a logo or text behind the characters.
    /// With includeUi, screen-space canvases (e.g. a logo) are rendered in their own pass without post-processing,
    /// composited over the beauty, and also written as name_ui.png. The _actors.png never carries UI.
    /// </summary>
    public static class ShotCapture
    {
        public static string Capture(Camera camera, int width, int height, string path, int supersample = 1, int actorMask = 0,
            bool includeUi = false, IList<Canvas> uiCanvases = null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string folder = Path.GetDirectoryName(path);
            string stem = Path.GetFileNameWithoutExtension(path);
            var beauty = Render(camera, width, height, supersample);

            if (actorMask != 0)
            {
                var mask = Render(camera, width, height, supersample, actorMask);
                var pixels = beauty.GetPixels32();
                var alpha = mask.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                    pixels[i].a = alpha[i].a;

                var cutout = new Texture2D(width, height, TextureFormat.RGBA32, false);
                cutout.SetPixels32(pixels);
                File.WriteAllBytes(Path.Combine(folder, stem + "_actors.png"), cutout.EncodeToPNG());
                Object.DestroyImmediate(cutout);
                Object.DestroyImmediate(mask);
            }

            if (includeUi)
            {
                var ui = RenderUi(camera, width, height, supersample, uiCanvases);
                if (ui != null)
                {
                    var layer = UiToStraightAlpha(ui);
                    File.WriteAllBytes(Path.Combine(folder, stem + "_ui.png"), layer.EncodeToPNG());
                    Object.DestroyImmediate(layer);
                    Composite(beauty, ui);
                    Object.DestroyImmediate(ui);
                }
            }

            File.WriteAllBytes(path, beauty.EncodeToPNG());
            Object.DestroyImmediate(beauty);
            return path;
        }

        /// <summary>Beauty pass with screen-space UI composited on top when includeUi is set (for previews).</summary>
        public static Texture2D RenderWithUi(Camera camera, int width, int height, int supersample, bool includeUi,
            IList<Canvas> uiCanvases = null)
        {
            var beauty = Render(camera, width, height, supersample);
            if (!includeUi)
                return beauty;

            var ui = RenderUi(camera, width, height, supersample, uiCanvases);
            if (ui != null)
            {
                Composite(beauty, ui);
                Object.DestroyImmediate(ui);
            }
            return beauty;
        }

        /// <summary>
        ///  The camera's view as a readable RGBA texture (the caller destroys it). A non-zero mask renders only those
        /// layers over a transparent background, without HDR or post, for the alpha cut.
        /// </summary>
        public static Texture2D Render(Camera camera, int width, int height, int supersample = 1, int mask = 0)
        {
            supersample = ClampSupersample(width, height, supersample);
            var full = RenderTexture.GetTemporary(width * supersample, height * supersample, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            full.filterMode = FilterMode.Bilinear;
            using (new CameraOverride(camera, (float)width / height, mask))
                Submit(camera, full);

            return ReadBack(full, width, height, supersample, TextureFormat.RGBA32, false);
        }

        /// <summary>
        ///  Screen-space canvases only (or just uiCanvases), laid out for width x height, over transparent, no post,
        /// as premultiplied linear colour in a half-float texture. Null when there is no canvas to draw.
        /// pixelScale renders the same layout bigger or smaller (output is width x height times pixelScale).
        /// </summary>
        public static Texture2D RenderUi(Camera camera, int width, int height, int supersample = 1, IList<Canvas> uiCanvases = null,
            float pixelScale = 1f)
        {
            if (!OverlayUiCapture.HasCanvases(uiCanvases))
                return null;

            int outWidth = Mathf.Max(1, Mathf.RoundToInt(width * pixelScale));
            int outHeight = Mathf.Max(1, Mathf.RoundToInt(height * pixelScale));
            supersample = ClampSupersample(outWidth, outHeight, supersample);
            var full = RenderTexture.GetTemporary(outWidth * supersample, outHeight * supersample, 24, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear);
            full.filterMode = FilterMode.Bilinear;
            using (var ui = new OverlayUiCapture(camera, width, height, uiCanvases))
            using (new CameraOverride(camera, (float)width / height, ui.LayerMask))
                Submit(camera, full);

            return ReadBack(full, outWidth, outHeight, supersample, TextureFormat.RGBAHalf, true);
        }

        private static int ClampSupersample(int width, int height, int supersample)
        {
            supersample = Mathf.Clamp(supersample, 1, 2);
            return Mathf.Max(width, height) * supersample > SystemInfo.maxTextureSize ? 1 : supersample;
        }

        private static Texture2D ReadBack(RenderTexture full, int width, int height, int supersample, TextureFormat format, bool linear)
        {
            var source = full;
            RenderTexture small = null;
            if (supersample > 1)
            {
                // Bilinear at half size averages each 2x2 block
                small = RenderTexture.GetTemporary(width, height, 0, full.format, linear ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB);
                Graphics.Blit(full, small);
                source = small;
            }

            var texture = new Texture2D(width, height, format, false, linear);
            var previous = RenderTexture.active;
            RenderTexture.active = source;
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
            texture.Apply(false);
            RenderTexture.active = previous;

            RenderTexture.ReleaseTemporary(full);
            if (small != null)
                RenderTexture.ReleaseTemporary(small);
            return texture;
        }

        // Over operator in linear space; ui is premultiplied linear, beauty is sRGB-encoded
        private static void Composite(Texture2D beauty, Texture2D ui)
        {
            bool gamma = QualitySettings.activeColorSpace == ColorSpace.Gamma;
            var b = beauty.GetPixels();
            var u = ui.GetPixels();
            for (int i = 0; i < b.Length; i++)
            {
                float a = Mathf.Clamp01(u[i].a);
                if (a <= 0f)
                    continue;

                var bg = gamma ? b[i] : b[i].linear;
                var c = new Color(bg.r * (1f - a) + u[i].r, bg.g * (1f - a) + u[i].g, bg.b * (1f - a) + u[i].b, 1f);
                b[i] = gamma ? c : c.gamma;
                b[i].a = 1f;
            }

            beauty.SetPixels(b);
            beauty.Apply(false);
        }

        /// <summary>A RenderUi texture as a straight-alpha, sRGB-encoded RGBA32 texture ready for PNG (the caller destroys it).</summary>
        internal static Texture2D UiToStraightAlpha(Texture2D ui)
        {
            bool gamma = QualitySettings.activeColorSpace == ColorSpace.Gamma;
            var u = ui.GetPixels();
            for (int i = 0; i < u.Length; i++)
            {
                float a = Mathf.Clamp01(u[i].a);
                var c = a > 0f ? new Color(u[i].r / a, u[i].g / a, u[i].b / a) : Color.clear;
                u[i] = gamma ? c : c.gamma;
                u[i].a = a;
            }

            var layer = new Texture2D(ui.width, ui.height, TextureFormat.RGBA32, false);
            layer.SetPixels(u);
            layer.Apply(false);
            return layer;
        }

        private static void Submit(Camera camera, RenderTexture target)
        {
            var request = new RenderPipeline.StandardRequest { destination = target };
            if (RenderPipeline.SupportsRenderRequest(camera, request))
            {
                RenderPipeline.SubmitRenderRequest(camera, request);
                return;
            }

            var previous = camera.targetTexture;
            camera.targetTexture = target;
            camera.Render();
            camera.targetTexture = previous;
        }

        /// <summary>
        ///  Temporary camera changes for one render. TAA is swapped for SMAA because a one-off render has no history.
        /// </summary>
        private sealed class CameraOverride : IDisposable
        {
            private readonly Camera _camera;
            private readonly UniversalAdditionalCameraData _data;
            private readonly bool _enabled;
            private readonly bool _hdr;
            private readonly bool _post;
            private readonly CameraClearFlags _clear;
            private readonly Color _background;
            private readonly int _cullingMask;
            private readonly AntialiasingMode _antialiasing;

            public CameraOverride(Camera camera, float aspect, int mask)
            {
                _camera = camera;
                _data = camera.GetUniversalAdditionalCameraData();
                _enabled = camera.enabled;
                _hdr = camera.allowHDR;
                _clear = camera.clearFlags;
                _background = camera.backgroundColor;
                _cullingMask = camera.cullingMask;
                _post = _data.renderPostProcessing;
                _antialiasing = _data.antialiasing;

                camera.enabled = true;
                camera.aspect = aspect;
                if (_antialiasing == AntialiasingMode.TemporalAntiAliasing)
                    _data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

                if (mask == 0)
                    return;

                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.clear;
                camera.cullingMask = mask;
                camera.allowHDR = false;
                _data.renderPostProcessing = false;
            }

            public void Dispose()
            {
                _camera.clearFlags = _clear;
                _camera.backgroundColor = _background;
                _camera.cullingMask = _cullingMask;
                _camera.allowHDR = _hdr;
                _data.renderPostProcessing = _post;
                _data.antialiasing = _antialiasing;
                _camera.ResetAspect();
                _camera.enabled = _enabled;
            }
        }
    }
}
