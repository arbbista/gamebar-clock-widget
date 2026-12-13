using System;
using Windows.Foundation.Collections;
using Windows.Storage;

namespace GameBarClock
{
    /// <summary>
    /// Stopwatch backed by timestamps, not by a ticking counter, so it stays correct while the
    /// widget is hidden, suspended or restarted. State is persisted in LocalSettings.
    /// </summary>
    public static class StopwatchState
    {
        private static readonly object Gate = new object();
        private static bool loaded;
        private static bool running;
        private static long startUtcTicks;
        private static double accumulatedMs;

        public static event EventHandler Changed;

        public static bool IsRunning
        {
            get
            {
                lock (Gate)
                {
                    EnsureLoaded();
                    return running;
                }
            }
        }

        public static TimeSpan Elapsed
        {
            get
            {
                lock (Gate)
                {
                    EnsureLoaded();
                    double ms = accumulatedMs;
                    if (running)
                    {
                        ms += (DateTime.UtcNow.Ticks - startUtcTicks) / (double)TimeSpan.TicksPerMillisecond;
                    }
                    return TimeSpan.FromMilliseconds(Math.Max(0, ms));
                }
            }
        }

        public static void Toggle()
        {
            lock (Gate)
            {
                EnsureLoaded();
                if (running)
                {
                    accumulatedMs += (DateTime.UtcNow.Ticks - startUtcTicks) / (double)TimeSpan.TicksPerMillisecond;
                    running = false;
                }
                else
                {
                    startUtcTicks = DateTime.UtcNow.Ticks;
                    running = true;
                }
                Persist();
            }
            Log.Info("Stopwatch " + (IsRunning ? "started" : "paused") + " at " + Elapsed);
            Raise();
        }

        public static void Reset()
        {
            lock (Gate)
            {
                EnsureLoaded();
                running = false;
                accumulatedMs = 0;
                startUtcTicks = 0;
                Persist();
            }
            Log.Info("Stopwatch reset");
            Raise();
        }

        private static void Raise()
        {
            var handler = Changed;
            if (handler != null)
            {
                handler(null, EventArgs.Empty);
            }
        }

        private static void EnsureLoaded()
        {
            if (loaded)
            {
                return;
            }
            loaded = true;
            try
            {
                IPropertySet v = ApplicationData.Current.LocalSettings.Values;
                object raw;
                if (v.TryGetValue("sw.running", out raw) && raw is bool) running = (bool)raw;
                if (v.TryGetValue("sw.startTicks", out raw) && raw is long) startUtcTicks = (long)raw;
                if (v.TryGetValue("sw.accMs", out raw) && raw is double) accumulatedMs = (double)raw;
                Log.Info("Stopwatch restored: running=" + running + " accumulatedMs=" + Math.Round(accumulatedMs));
            }
            catch (Exception ex)
            {
                Log.Error("Restoring stopwatch failed", ex);
            }
        }

        private static void Persist()
        {
            try
            {
                IPropertySet v = ApplicationData.Current.LocalSettings.Values;
                v["sw.running"] = running;
                v["sw.startTicks"] = startUtcTicks;
                v["sw.accMs"] = accumulatedMs;
            }
            catch (Exception ex)
            {
                Log.Error("Saving stopwatch failed", ex);
            }
        }
    }
}
