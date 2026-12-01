#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ShatterlightStudios.Marketing.EditorTools
{
    /// <summary>
    ///  Resizes PNG/JPG files from disk. Reads the raw file (import settings like Max Size and compression don't
    /// apply) and downscales on the GPU by successive halving, then one bilinear pass, so big shrinks don't alias.
    /// </summary>
    public static class ImageResizer
    {
        private static readonly string[] Extensions = { ".png", ".jpg", ".jpeg" };

        public static bool IsSupported(string path) =>
            Array.IndexOf(Extensions, Path.GetExtension(path).ToLowerInvariant()) >= 0;

        public static Vector2Int ReadSize(string path)
        {
            var texture = Load(path);
            if (texture == null)
                return Vector2Int.zero;

            var size = new Vector2Int(texture.width, texture.height);
            Object.DestroyImmediate(texture);
            return size;
        }

        /// <summary>Writes the resized copy and returns its path, or null if the source couldn't be read.</summary>
        public static string Resize(string sourcePath, ImageResizeSettings settings)
        {
            var source = Load(sourcePath);
            if (source == null)
                return null;

            var size = settings.TargetSize(source.width, source.height);
            var result = Scale(source, size.x, size.y);
            Object.DestroyImmediate(source);

            string outputPath = OutputPath(sourcePath, settings);
            File.WriteAllBytes(outputPath, settings.format == ResizeFormat.PNG
                ? result.EncodeToPNG()
                : result.EncodeToJPG(Mathf.Clamp(settings.jpgQuality, 1, 100)));
            Object.DestroyImmediate(result);
            return outputPath;
        }

        public static string OutputFolder(string sourcePath, ImageResizeSettings settings)
        {
            if (settings.nextToSource)
                return Path.GetDirectoryName(sourcePath);
            return string.IsNullOrEmpty(settings.outputFolder) ? MarketingPaths.Resized : settings.outputFolder;
        }

        private static string OutputPath(string sourcePath, ImageResizeSettings settings)
        {
            string folder = OutputFolder(sourcePath, settings);
            Directory.CreateDirectory(folder);
            string extension = settings.format == ResizeFormat.PNG ? ".png" : ".jpg";
            return Path.Combine(folder, Path.GetFileNameWithoutExtension(sourcePath) + settings.suffix + extension);
        }

        private static Texture2D Load(string path)
        {
            if (!File.Exists(path))
                return null;

            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (texture.LoadImage(File.ReadAllBytes(path)))
                return texture;

            Object.DestroyImmediate(texture);
            return null;
        }

        private static Texture2D Scale(Texture2D source, int width, int height)
        {
            source.filterMode = FilterMode.Bilinear;
            Texture current = source;
            RenderTexture step = null;
            int w = source.width, h = source.height;

            while (w / 2 >= width && h / 2 >= height)
            {
                w /= 2;
                h /= 2;
                var next = Blit(current, w, h);
                if (step != null)
                    RenderTexture.ReleaseTemporary(step);
                step = next;
                current = step;
            }

            var final = Blit(current, width, height);
            if (step != null)
                RenderTexture.ReleaseTemporary(step);

            var previous = RenderTexture.active;
            RenderTexture.active = final;
            var output = new Texture2D(width, height, TextureFormat.RGBA32, false);
            output.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            output.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(final);
            return output;
        }

        private static RenderTexture Blit(Texture source, int width, int height)
        {
            var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            target.filterMode = FilterMode.Bilinear;
            Graphics.Blit(source, target);
            return target;
        }
    }
}
#endif
