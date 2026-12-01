using System;
using System.IO;
using UnityEngine;

namespace ShatterlightStudios.Marketing
{
    /// <summary>
    ///  Where captures go: &lt;project&gt;/Marketing in the editor (outside Assets, so nothing gets imported),
    /// persistentDataPath/Marketing in builds.
    /// </summary>
    public static class MarketingPaths
    {
        public static string Root => Application.isEditor
            ? Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Marketing")
            : Path.Combine(Application.persistentDataPath, "Marketing");

        public static string Screenshots => Ensure(Path.Combine(Root, "Screenshots"));
        public static string Capsules => Ensure(Path.Combine(Root, "Capsules"));
        public static string Resized => Ensure(Path.Combine(Root, "Resized"));

        public static string NewCapsuleFolder() => Ensure(Path.Combine(Capsules, DateTime.Now.ToString("yyyyMMdd_HHmmss")));

        public static string PathFor(string folder, string name, bool stamp)
        {
            string file = stamp ? $"{name}_{DateTime.Now:yyyyMMdd_HHmmss_fff}" : name;
            foreach (char c in Path.GetInvalidFileNameChars())
                file = file.Replace(c, '_');
            return Path.Combine(folder, file + ".png");
        }

        private static string Ensure(string path)
        {
            Directory.CreateDirectory(path);
            return path;
        }
    }
}
