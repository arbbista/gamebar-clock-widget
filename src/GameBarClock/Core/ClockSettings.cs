using System;
using Windows.Foundation.Collections;
using Windows.Storage;

namespace GameBarClock
{
    /// <summary>All user-tunable options. Defaults match the design picked before the build.</summary>
    public sealed class ClockSettings
    {
        public string FontName = "Bahnschrift";
        public string CustomFont = "";
        public int Weight = 600;
        public double ClockSize = 56;
        public double TimerSize = 30;
        public string Color = "#FFFFFF";
        public int BackgroundOpacity = 35;
        public bool Use24h = true;
        public bool ShowSeconds = false;
        public bool StopwatchEnabled = true;
        public bool ShowTenths = false;
        public bool ButtonsBeside = true;
        public bool HideButtonsWhilePlaying = true;
        public bool HotkeysEnabled = true;
        public string HotkeyModifiers = "Ctrl+Alt";
        public string StartPauseKey = "S";
        public string ResetKey = "R";

        // Center dot (shown by the separate "Center dot" widget)
        public bool DotEnabled = true;
        public double DotSize = 4;
        public bool DotOutline = true;
        public int DotOffsetX = 0;
        public int DotOffsetY = 0;

        public ClockSettings Clone()
        {
            return (ClockSettings)MemberwiseClone();
        }

        public string Describe()
        {
            return "font=" + (string.IsNullOrWhiteSpace(CustomFont) ? FontName : "custom:" + CustomFont)
                + " weight=" + Weight + " clock=" + ClockSize + " timer=" + TimerSize
                + " color=" + Color + " bg=" + BackgroundOpacity + "% 24h=" + Use24h
                + " secs=" + ShowSeconds + " stopwatch=" + StopwatchEnabled + " tenths=" + ShowTenths + " beside=" + ButtonsBeside
                + " hideBtns=" + HideButtonsWhilePlaying + " hotkeys=" + HotkeysEnabled
                + " " + HotkeyModifiers + "+" + StartPauseKey + "/" + ResetKey
                + " dot=" + DotEnabled + " size=" + DotSize + " outline=" + DotOutline
                + " offset=" + DotOffsetX + "," + DotOffsetY;
        }
    }

    /// <summary>
    /// Loads and saves settings in LocalSettings. The widget and its settings window run in the
    /// same process (on different UI threads), so a static event is enough to push changes live.
    /// </summary>
    public static class SettingsStore
    {
        private const string Prefix = "s.";
        private static readonly object Gate = new object();
        private static ClockSettings current;

        public static event EventHandler Changed;

        public static ClockSettings Current
        {
            get
            {
                lock (Gate)
                {
                    if (current == null)
                    {
                        current = Load();
                    }
                    return current.Clone();
                }
            }
        }

        public static void Save(ClockSettings settings)
        {
            lock (Gate)
            {
                current = settings.Clone();
                try
                {
                    Write(current);
                }
                catch (Exception ex)
                {
                    Log.Error("Saving settings failed", ex);
                }
            }
            Log.Info("Settings saved: " + settings.Describe());
            var handler = Changed;
            if (handler != null)
            {
                handler(null, EventArgs.Empty);
            }
        }

        private static ClockSettings Load()
        {
            var s = new ClockSettings();
            try
            {
                IPropertySet v = ApplicationData.Current.LocalSettings.Values;
                s.FontName = Get(v, "FontName", s.FontName);
                s.CustomFont = Get(v, "CustomFont", s.CustomFont);
                s.Weight = Get(v, "Weight", s.Weight);
                s.ClockSize = Get(v, "ClockSize", s.ClockSize);
                s.TimerSize = Get(v, "TimerSize", s.TimerSize);
                s.Color = Get(v, "Color", s.Color);
                s.BackgroundOpacity = Get(v, "BackgroundOpacity", s.BackgroundOpacity);
                s.Use24h = Get(v, "Use24h", s.Use24h);
                s.ShowSeconds = Get(v, "ShowSeconds", s.ShowSeconds);
                s.StopwatchEnabled = Get(v, "StopwatchEnabled", s.StopwatchEnabled);
                s.ShowTenths = Get(v, "ShowTenths", s.ShowTenths);
                s.ButtonsBeside = Get(v, "ButtonsBeside", s.ButtonsBeside);
                s.HideButtonsWhilePlaying = Get(v, "HideButtonsWhilePlaying", s.HideButtonsWhilePlaying);
                s.HotkeysEnabled = Get(v, "HotkeysEnabled", s.HotkeysEnabled);
                s.HotkeyModifiers = Get(v, "HotkeyModifiers", s.HotkeyModifiers);
                s.StartPauseKey = Get(v, "StartPauseKey", s.StartPauseKey);
                s.ResetKey = Get(v, "ResetKey", s.ResetKey);
                s.DotEnabled = Get(v, "DotEnabled", s.DotEnabled);
                s.DotSize = Get(v, "DotSize", s.DotSize);
                s.DotOutline = Get(v, "DotOutline", s.DotOutline);
                s.DotOffsetX = Get(v, "DotOffsetX", s.DotOffsetX);
                s.DotOffsetY = Get(v, "DotOffsetY", s.DotOffsetY);
                Log.Info("Settings loaded: " + s.Describe());
            }
            catch (Exception ex)
            {
                Log.Error("Loading settings failed, using defaults", ex);
            }
            return s;
        }

        private static void Write(ClockSettings s)
        {
            IPropertySet v = ApplicationData.Current.LocalSettings.Values;
            v[Prefix + "FontName"] = s.FontName;
            v[Prefix + "CustomFont"] = s.CustomFont ?? "";
            v[Prefix + "Weight"] = s.Weight;
            v[Prefix + "ClockSize"] = s.ClockSize;
            v[Prefix + "TimerSize"] = s.TimerSize;
            v[Prefix + "Color"] = s.Color;
            v[Prefix + "BackgroundOpacity"] = s.BackgroundOpacity;
            v[Prefix + "Use24h"] = s.Use24h;
            v[Prefix + "ShowSeconds"] = s.ShowSeconds;
            v[Prefix + "StopwatchEnabled"] = s.StopwatchEnabled;
            v[Prefix + "ShowTenths"] = s.ShowTenths;
            v[Prefix + "ButtonsBeside"] = s.ButtonsBeside;
            v[Prefix + "HideButtonsWhilePlaying"] = s.HideButtonsWhilePlaying;
            v[Prefix + "HotkeysEnabled"] = s.HotkeysEnabled;
            v[Prefix + "HotkeyModifiers"] = s.HotkeyModifiers;
            v[Prefix + "StartPauseKey"] = s.StartPauseKey;
            v[Prefix + "ResetKey"] = s.ResetKey;
            v[Prefix + "DotEnabled"] = s.DotEnabled;
            v[Prefix + "DotSize"] = s.DotSize;
            v[Prefix + "DotOutline"] = s.DotOutline;
            v[Prefix + "DotOffsetX"] = s.DotOffsetX;
            v[Prefix + "DotOffsetY"] = s.DotOffsetY;
        }

        private static T Get<T>(IPropertySet values, string key, T fallback)
        {
            object raw;
            if (values.TryGetValue(Prefix + key, out raw) && raw is T)
            {
                return (T)raw;
            }
            return fallback;
        }
    }
}
