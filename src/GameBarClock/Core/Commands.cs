using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Gaming.XboxGameBar;

namespace GameBarClock
{
    /// <summary>
    /// Opens and closes the Center dot widget. It is hidden from Game Bar's Widgets menu, so the
    /// clock and the settings window open it through Game Bar's widget-control API instead.
    /// Call from the UI thread of the window that owns <paramref name="from"/>.
    /// </summary>
    public static class DotLauncher
    {
        /// <summary>Must match the DotWidget AppExtension Id in Package.appxmanifest.</summary>
        public const string DotWidgetId = "DotWidget";

        public static async Task<bool> OpenAsync(XboxGameBarWidget from, string reason)
        {
            if (from == null)
            {
                Log.Info("Center dot: not opened (" + reason + "), no widget to ask Game Bar with");
                return false;
            }
            try
            {
                Log.Info("Center dot: opening (" + reason + "), open now: " + DotCommands.IsDotOpen);
                await new XboxGameBarWidgetControl(from).ActivateAsync(DotWidgetId);
                Log.Info("Center dot: Game Bar accepted the open request");
                return true;
            }
            catch (Exception ex)
            {
                Log.Error("Center dot: opening failed (" + reason + ")", ex);
                return false;
            }
        }

        public static async Task<bool> CloseAsync(XboxGameBarWidget from, string reason)
        {
            if (from == null)
            {
                Log.Info("Center dot: not closed (" + reason + "), no widget to ask Game Bar with");
                return false;
            }
            try
            {
                Log.Info("Center dot: closing (" + reason + "), open now: " + DotCommands.IsDotOpen);
                await new XboxGameBarWidgetControl(from).CloseAsync(DotWidgetId);
                Log.Info("Center dot: Game Bar accepted the close request");
                return true;
            }
            catch (Exception ex)
            {
                Log.Error("Center dot: closing failed (" + reason + ")", ex);
                return false;
            }
        }
    }

    /// <summary>
    /// Requests the settings window sends to the Center dot widget. Both run in this process on
    /// different UI threads, so subscribers must hop to their own dispatcher.
    /// </summary>
    public static class DotCommands
    {
        private static int openCount;

        public static event EventHandler CenterRequested;

        /// <summary>True while at least one Center dot widget window is open.</summary>
        public static bool IsDotOpen
        {
            get { return Volatile.Read(ref openCount) > 0; }
        }

        public static void DotOpened()
        {
            Log.Info("Center dot widgets open: " + Interlocked.Increment(ref openCount));
        }

        public static void DotClosed()
        {
            int left = Interlocked.Decrement(ref openCount);
            if (left < 0)
            {
                Interlocked.Exchange(ref openCount, 0);
                left = 0;
            }
            Log.Info("Center dot widgets open: " + left);
        }

        public static void RequestCenter()
        {
            Log.Info("Center dot: re-center requested from settings");
            var handler = CenterRequested;
            if (handler != null)
            {
                handler(null, EventArgs.Empty);
            }
        }
    }

    /// <summary>
    /// Lets a widget's gear open the settings window at its own section ("clock" or "dot").
    /// The section is kept until the settings page takes it, because the page may not exist yet.
    /// </summary>
    public static class SettingsNavigation
    {
        public const string Clock = "clock";
        public const string Dot = "dot";

        private static string pending;

        public static event EventHandler SectionRequested;

        public static void Request(string section)
        {
            Interlocked.Exchange(ref pending, section);
            Log.Info("Settings requested at section: " + section);
            var handler = SectionRequested;
            if (handler != null)
            {
                handler(null, EventArgs.Empty);
            }
        }

        public static string TakePending()
        {
            return Interlocked.Exchange(ref pending, null);
        }
    }
}
