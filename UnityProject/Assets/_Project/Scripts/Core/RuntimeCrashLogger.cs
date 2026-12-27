using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace SilenceGun.Core
{
    public static class RuntimeCrashLogger
    {
        private const int MaxBytes = 16 * 1024;
        private static readonly object FileLock = new object();
        private static string _logPath;
        private static bool _hooked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            if (_hooked)
            {
                Application.logMessageReceivedThreaded -= OnLogMessage;
                _hooked = false;
            }
            _logPath = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            if (_hooked) return;
            try
            {
                string dir = Application.persistentDataPath;
                if (!string.IsNullOrEmpty(dir))
                {
                    _logPath = Path.Combine(dir, "silencegun_last_error.txt");
                }
                Application.logMessageReceivedThreaded += OnLogMessage;
                _hooked = true;
            }
            catch
            {
                // Never throw during bootstrap
            }
        }

        private static void OnLogMessage(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
            if (string.IsNullOrEmpty(_logPath)) return;

            try
            {
                lock (FileLock)
                {
                    if (File.Exists(_logPath) && new FileInfo(_logPath).Length >= MaxBytes)
                    {
                        return;
                    }

                    var sb = new StringBuilder(256);
                    sb.Append('[').Append(DateTime.UtcNow.ToString("O")).Append("] [").Append(type).Append("] ");
                    sb.AppendLine(condition ?? string.Empty);
                    if (!string.IsNullOrEmpty(stackTrace))
                    {
                        sb.AppendLine(stackTrace);
                    }
                    sb.AppendLine();

                    byte[] bytes = Encoding.UTF8.GetBytes(sb.ToString());
                    using (var fs = new FileStream(_logPath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite))
                    {
                        int remaining = MaxBytes - (int)fs.Length;
                        if (remaining > 0)
                        {
                            fs.Write(bytes, 0, Math.Min(bytes.Length, remaining));
                        }
                    }
                }
            }
            catch
            {
                // Ignore logging IO errors
            }
        }
    }
}
