using UnityEngine;

namespace ShatterlightStudios.Marketing
{
    /// <summary>
    ///  Steam's capsule sizes (Steamworks > Graphical Assets, current since Aug 2024; Steam rejects anything off by a
    /// pixel). The capsule rig makes one camera per entry. Ui = whether new rigs tick Include UI (off where Steam wants no
    /// text). Logo = a transparent, trimmed render of the UI canvases alone that fits Width x Height touching one side
    /// (Library Logo: 1280 wide and/or 720 tall).
    /// </summary>
    public static class SteamFormats
    {
        public readonly struct Format
        {
            public readonly string Name;
            public readonly int Width;
            public readonly int Height;
            public readonly Vector2 SafeArea;
            public readonly bool Cutout;
            public readonly bool Ui;
            public readonly bool Logo;

            public Format(string name, int width, int height, bool cutout = true, Vector2 safeArea = default, bool ui = true,
                bool logo = false)
            {
                Ui = ui;
                Logo = logo;
                Name = name;
                Width = width;
                Height = height;
                Cutout = cutout;
                SafeArea = safeArea;
            }
        }

        public static readonly Format[] Capsules =
        {
            new Format("KeyArt_Master", 3840, 2160),
            new Format("Header", 920, 430),
            new Format("Small", 462, 174),
            new Format("Main", 1232, 706),
            new Format("Vertical", 748, 896),
            new Format("Library_Capsule", 600, 900),
            new Format("Library_Header", 920, 430),
            new Format("Library_Hero", 3840, 1240, true, new Vector2(860f / 3840f, 380f / 1240f), ui: false),
            new Format("Library_Logo", 1280, 720, false, logo: true),
            new Format("Page_Background", 1438, 810, false, ui: false),
            new Format("Event_Cover", 800, 450),
            new Format("Event_Header", 1920, 622)
        };
    }
}
