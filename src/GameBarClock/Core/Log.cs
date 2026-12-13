using System;
using System.Diagnostics;
using System.IO;
using Windows.Storage;

namespace GameBarClock
{
    /// <summary>
    /// Tiny file logger. Writes to %LOCALAPPDATA%\Packages\GameBarClock_*\LocalState\widget.log
    /// and rotates to widget.log.old once the file passes 512 KB.
    /// </summary>
    public static class Log
    {
        private const long MaxBytes = 512 * 1024;
        private static readonly object Gate = new object();
        private static string path;

        public static string FilePath
        {
            get
            {
                if (path == null)
                {
                    path = Path.Combine(ApplicationData.Current.LocalFolder.Path, "widget.log");
                }
                return path;
            }
        }

        public static void Info(string message)
        {
            Write("INFO", message);
        }

        public static void Error(string message, Exception ex)
        {
            Write("ERROR", ex == null ? message : message + " | " + ex.GetType().Name + ": " + ex.Message + Environment.NewLine + ex.StackTrace);
        }

        private static void Write(string level, string message)
        {
            string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " [" + level + "] " + message;
            Debug.WriteLine(line);
            try
            {
                lock (Gate)
                {
                    var file = new FileInfo(FilePath);
                    if (file.Exists && file.Length > MaxBytes)
                    {
                        string old = FilePath + ".old";
                        if (File.Exists(old))
                        {
                            File.Delete(old);
                        }
                        File.Move(FilePath, old);
                    }
                    File.AppendAllText(FilePath, line + Environment.NewLine);
                }
            }
            catch
            {
                // Logging must never take the widget down.
            }
        }
    }
}
