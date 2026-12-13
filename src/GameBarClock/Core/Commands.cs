using System;
using System.Threading;

namespace GameBarClock
{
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
