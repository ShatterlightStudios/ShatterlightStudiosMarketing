using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ShatterlightStudios.Marketing
{
    /// <summary>
    ///  Steam Library Logo: the UI canvases alone on transparent, trimmed to the logo's pixels and sized to fit
    /// maxWidth x maxHeight touching one side (Steam: 1280 wide and/or 720 tall). Canvases are laid out as if the screen
    /// were maxWidth x maxHeight, so design the logo canvas in a Game view of that size. The layout is re-rendered at
    /// the scale that lands the logo on the final size, so text stays sharp instead of being resampled.
    /// </summary>
    public static class LogoCapture
    {
        private const int MaxPasses = 4;
        private const float AlphaCutoff = 1f / 255f;

        /// <summary>Writes folder/name_WxH.png and returns its path, or null when the canvases draw nothing.</summary>
        public static string Capture(Camera camera, int maxWidth, int maxHeight, string folder, string name, int supersample = 1,
            IList<Canvas> uiCanvases = null)
        {
            float scale = 1f;
            float maxScale = (float)SystemInfo.maxTextureSize / (Mathf.Max(maxWidth, maxHeight) * Mathf.Max(1, supersample));
            Texture2D ui = null;
            Color[] pixels = null;
            RectInt bounds = default;

            for (int pass = 0; pass < MaxPasses; pass++)
            {
                if (ui != null)
                    Object.DestroyImmediate(ui);

                ui = ShotCapture.RenderUi(camera, maxWidth, maxHeight, supersample, uiCanvases, scale);
                if (ui == null)
                {
                    Debug.LogWarning($"[Marketing] {name}: no UI canvas to render. Add your logo canvas to its UI Canvases.");
                    return null;
                }

                pixels = ui.GetPixels();
                if (!TryAlphaBounds(pixels, ui.width, ui.height, out bounds))
                {
                    Debug.LogWarning($"[Marketing] {name}: the UI canvases drew nothing.");
                    Object.DestroyImmediate(ui);
                    return null;
                }

                if (Fits(bounds, maxWidth, maxHeight) || scale >= maxScale)
                    break;

                float fit = Mathf.Min((float)maxWidth / bounds.width, (float)maxHeight / bounds.height);
                scale = Mathf.Min(scale * fit, maxScale);
            }

            if (!Fits(bounds, maxWidth, maxHeight))
                Debug.LogWarning($"[Marketing] {name}: logo came out {bounds.width}x{bounds.height}, not touching {maxWidth}x{maxHeight}. " +
                                 "Make it bigger in its canvas.");

            var logo = Crop(pixels, ui.width, ui.height, bounds, maxWidth, maxHeight);
            Object.DestroyImmediate(ui);

            var layer = ShotCapture.UiToStraightAlpha(logo);
            string path = MarketingPaths.PathFor(folder, $"{name}_{logo.width}x{logo.height}", false);
            File.WriteAllBytes(path, layer.EncodeToPNG());
            Object.DestroyImmediate(logo);
            Object.DestroyImmediate(layer);
            return path;
        }

        /// <summary>The untrimmed layout at previewWidth, straight alpha, for the rig inspector (the caller destroys it).</summary>
        public static Texture2D Preview(Camera camera, int maxWidth, int maxHeight, int previewWidth, IList<Canvas> uiCanvases = null)
        {
            var ui = ShotCapture.RenderUi(camera, maxWidth, maxHeight, 1, uiCanvases, (float)previewWidth / maxWidth);
            if (ui == null)
                return null;

            var layer = ShotCapture.UiToStraightAlpha(ui);
            Object.DestroyImmediate(ui);
            return layer;
        }

        // Within the box, and touching it on one side (1 px of rounding allowed)
        private static bool Fits(RectInt b, int maxWidth, int maxHeight) =>
            b.width <= maxWidth && b.height <= maxHeight && (b.width >= maxWidth - 1 || b.height >= maxHeight - 1);

        private static bool TryAlphaBounds(Color[] pixels, int width, int height, out RectInt bounds)
        {
            int minX = width, minY = height, maxX = -1, maxY = -1;
            for (int y = 0; y < height; y++)
            {
                int row = y * width;
                for (int x = 0; x < width; x++)
                {
                    if (pixels[row + x].a <= AlphaCutoff)
                        continue;

                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }

            bounds = maxX >= 0 ? new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1) : default;
            return maxX >= 0;
        }

        /// <summary>
        ///  Cuts the logo out centred on its bounds, snapping the long side to exactly maxWidth or maxHeight
        /// (pads with transparent, or trims the faint 1 px edge rounding can leave).
        /// </summary>
        private static Texture2D Crop(Color[] pixels, int width, int height, RectInt bounds, int maxWidth, int maxHeight)
        {
            bool wide = (float)bounds.width / maxWidth >= (float)bounds.height / maxHeight;
            int outWidth = wide ? maxWidth : Mathf.Min(bounds.width, maxWidth);
            int outHeight = wide ? Mathf.Min(bounds.height, maxHeight) : maxHeight;
            int x0 = bounds.x + (bounds.width - outWidth) / 2;
            int y0 = bounds.y + (bounds.height - outHeight) / 2;

            var cropped = new Color[outWidth * outHeight];
            for (int y = 0; y < outHeight; y++)
            {
                int sy = y0 + y;
                if (sy < 0 || sy >= height)
                    continue;

                for (int x = 0; x < outWidth; x++)
                {
                    int sx = x0 + x;
                    if (sx >= 0 && sx < width)
                        cropped[y * outWidth + x] = pixels[sy * width + sx];
                }
            }

            var texture = new Texture2D(outWidth, outHeight, TextureFormat.RGBAHalf, false, true);
            texture.SetPixels(cropped);
            texture.Apply(false);
            return texture;
        }
    }
}
