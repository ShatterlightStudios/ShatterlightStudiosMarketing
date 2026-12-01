#if UNITY_EDITOR
using System;
using UnityEngine;

namespace ShatterlightStudios.Marketing.EditorTools
{
    public enum ResizeMode { Percentage, Width, Height, FitWithin }
    public enum ResizeFormat { PNG, JPG }

    [Serializable]
    public class ImageResizeSettings
    {
        public ResizeMode mode = ResizeMode.FitWithin;
        public float percentage = 50f;
        public int width = 1920;
        public int height = 1080;
        public bool allowUpscale;
        public ResizeFormat format = ResizeFormat.PNG;
        public int jpgQuality = 90;
        public string suffix = "_resized";
        public bool nextToSource;
        public string outputFolder = "";

        /// <summary>Target size with the source's aspect ratio kept. Never upscales unless allowed.</summary>
        public Vector2Int TargetSize(int sourceWidth, int sourceHeight)
        {
            float scale = mode switch
            {
                ResizeMode.Percentage => percentage / 100f,
                ResizeMode.Width => (float)width / sourceWidth,
                ResizeMode.Height => (float)height / sourceHeight,
                _ => Mathf.Min((float)width / sourceWidth, (float)height / sourceHeight)
            };

            if (!allowUpscale)
                scale = Mathf.Min(scale, 1f);

            return new Vector2Int(
                Mathf.Max(1, Mathf.RoundToInt(sourceWidth * scale)),
                Mathf.Max(1, Mathf.RoundToInt(sourceHeight * scale)));
        }
    }
}
#endif
