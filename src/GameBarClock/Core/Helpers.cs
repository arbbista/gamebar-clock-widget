using System;
using System.Collections.Generic;
using System.Globalization;
using Windows.System;
using Windows.UI;
using Windows.UI.Text;
using Windows.UI.Xaml.Media;

namespace GameBarClock
{
    public static class FontCatalog
    {
        public static readonly string[] Names =
        {
            "Bahnschrift",
            "Bahnschrift condensed",
            "Segoe UI Variable",
            "Consolas",
            "Lucida Console",
            "Trebuchet MS",
            "Arial Black",
            "Impact",
            "Orbitron",
            "Rajdhani",
            "JetBrains Mono",
            "Share Tech Mono",
        };

        public static readonly string[] WeightNames = { "Light", "Regular", "Semibold", "Bold" };
        public static readonly int[] WeightValues = { 300, 400, 600, 700 };

        public static bool Contains(string name)
        {
            return Array.IndexOf(Names, name) >= 0;
        }

        public static FontFamily Resolve(ClockSettings s, out FontStretch stretch)
        {
            stretch = FontStretch.Normal;
            if (!string.IsNullOrWhiteSpace(s.CustomFont))
            {
                return new FontFamily(s.CustomFont.Trim() + ", Segoe UI");
            }
            switch (s.FontName)
            {
                case "Bahnschrift condensed":
                    stretch = FontStretch.Condensed;
                    return new FontFamily("Bahnschrift");
                case "Segoe UI Variable":
                    return new FontFamily("Segoe UI Variable Display, Segoe UI");
                case "Orbitron":
                    return Bundled("Orbitron.ttf", "Orbitron");
                case "JetBrains Mono":
                    return Bundled("JetBrainsMono.ttf", "JetBrains Mono");
                case "Share Tech Mono":
                    return Bundled("ShareTechMono-Regular.ttf", "Share Tech Mono");
                case "Rajdhani":
                    // Rajdhani ships as one static file per weight.
                    string file = s.Weight <= 300 ? "Rajdhani-Light.ttf"
                        : s.Weight <= 400 ? "Rajdhani-Regular.ttf"
                        : s.Weight <= 600 ? "Rajdhani-SemiBold.ttf"
                        : "Rajdhani-Bold.ttf";
                    string uri = "ms-appx:///Assets/Fonts/" + file;
                    return new FontFamily(uri + "#Rajdhani, " + uri + "#" + file.Replace("Rajdhani-", "Rajdhani ").Replace(".ttf", "") + ", Segoe UI");
                default:
                    return new FontFamily(s.FontName + ", Segoe UI");
            }
        }

        private static FontFamily Bundled(string file, string family)
        {
            return new FontFamily("ms-appx:///Assets/Fonts/" + file + "#" + family + ", Segoe UI");
        }
    }

    public static class ColorUtil
    {
        public static readonly string[] Swatches = { "#FFFFFF", "#FFC857", "#5CE1E6", "#7CFC8A", "#FF6B6B" };

        public static bool TryParse(string hex, out Color color)
        {
            color = Colors.White;
            if (string.IsNullOrWhiteSpace(hex))
            {
                return false;
            }
            string h = hex.Trim().TrimStart('#');
            uint value;
            if (h.Length != 6 || !uint.TryParse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out value))
            {
                return false;
            }
            color = Color.FromArgb(255, (byte)(value >> 16), (byte)(value >> 8), (byte)value);
            return true;
        }
    }

    public static class HotkeyUtil
    {
        public static readonly string[] ModifierSets = { "Ctrl+Alt", "Ctrl+Shift", "Alt+Shift", "Ctrl+Alt+Shift" };
        public static readonly string[] KeyNames = BuildKeyNames();

        private static string[] BuildKeyNames()
        {
            var keys = new List<string>();
            for (char c = 'A'; c <= 'Z'; c++) keys.Add(c.ToString());
            for (char c = '0'; c <= '9'; c++) keys.Add(c.ToString());
            for (int i = 1; i <= 12; i++) keys.Add("F" + i);
            return keys.ToArray();
        }

        public static List<VirtualKey> ParseModifiers(string modifiers)
        {
            var list = new List<VirtualKey>();
            foreach (string part in (modifiers ?? "").Split('+'))
            {
                switch (part.Trim().ToLowerInvariant())
                {
                    case "ctrl": list.Add(VirtualKey.Control); break;
                    case "alt": list.Add(VirtualKey.Menu); break;
                    case "shift": list.Add(VirtualKey.Shift); break;
                }
            }
            return list;
        }

        public static bool TryParseKey(string name, out VirtualKey key)
        {
            key = VirtualKey.None;
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }
            if (name.Length == 1 && char.IsDigit(name[0]))
            {
                name = "Number" + name;
            }
            return Enum.TryParse(name, out key);
        }
    }
}
