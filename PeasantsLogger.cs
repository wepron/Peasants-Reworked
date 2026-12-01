using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using TaleWorlds.Library;

namespace Peasants
{
    public static class PeasantsLogger
    {
        private static readonly object _lock = new object();
        private static string _lastCleanupDate = string.Empty;

        private class PendingSettingChange
        {
            public string OldValue;
            public string NewValue;
            public Timer DebounceTimer;
        }

        private static readonly Dictionary<string, PendingSettingChange> _pendingSettings =
            new Dictionary<string, PendingSettingChange>();

        private static string LogDirectory
        {
            get
            {
                string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                return Path.Combine(docs, "Mount and Blade II Bannerlord", "Configs", "Peasants", "Logs");
            }
        }

        private static bool IsFileLoggingEnabled
        {
            get
            {
                try
                {
                    return PeasantsSettings.Instance != null && PeasantsSettings.Instance.EnableLogging;
                }
                catch
                {
                    return false;
                }
            }
        }

        private static bool IsChatMessagesEnabled
        {
            get
            {
                try
                {
                    return PeasantsSettings.Instance != null && PeasantsSettings.Instance.ShowChatMessages;
                }
                catch
                {
                    return false;
                }
            }
        }

        /// <summary>
        /// Группирует быстрые изменения ползунков в MCM и записывает одну итоговую строку "было -> стало"
        /// спустя 700 мс после окончания перетаскивания.
        /// </summary>
        public static void LogSettingChange(string settingName, object oldValue, object newValue)
        {
            if (!IsFileLoggingEnabled) return;

            string oldStr = oldValue?.ToString() ?? "NULL";
            string newStr = newValue?.ToString() ?? "NULL";

            lock (_lock)
            {
                if (_pendingSettings.TryGetValue(settingName, out PendingSettingChange pending))
                {
                    pending.NewValue = newStr;
                    pending.DebounceTimer?.Change(700, Timeout.Infinite);
                }
                else
                {
                    PendingSettingChange entry = new PendingSettingChange
                    {
                        OldValue = oldStr,
                        NewValue = newStr
                    };

                    entry.DebounceTimer = new Timer(_ => FlushSettingChange(settingName), null, 700, Timeout.Infinite);
                    _pendingSettings[settingName] = entry;
                }
            }
        }

        private static void FlushSettingChange(string settingName)
        {
            string oldStr = null;
            string newStr = null;

            lock (_lock)
            {
                if (_pendingSettings.TryGetValue(settingName, out PendingSettingChange pending))
                {
                    oldStr = pending.OldValue;
                    newStr = pending.NewValue;
                    pending.DebounceTimer?.Dispose();
                    _pendingSettings.Remove(settingName);
                }
            }

            if (oldStr != null && oldStr != newStr)
            {
                WriteToFile("INFO", $"Setting changed: {settingName}: {oldStr} -> {newStr}");
            }
        }

        public static void Chat(string message, Color color)
        {
            if (IsFileLoggingEnabled)
            {
                WriteToFile("CHAT", message);
            }

            if (!IsChatMessagesEnabled) return;

            try
            {
                InformationManager.DisplayMessage(new InformationMessage(message, color));
            }
            catch { }
        }

        public static void Info(string message)
        {
            if (!IsFileLoggingEnabled) return;
            WriteToFile("INFO", message);
        }

        public static void Warn(string message)
        {
            if (!IsFileLoggingEnabled) return;
            WriteToFile("WARN", message);
        }

        public static void Error(string context, Exception ex)
        {
            if (!IsFileLoggingEnabled) return;
            string details = ex != null ? $"{ex.Message}\n{ex.StackTrace}" : "Unknown exception";
            WriteToFile("ERROR", $"[{context}] {details}");
        }

        public static void Error(string message)
        {
            if (!IsFileLoggingEnabled) return;
            WriteToFile("ERROR", message);
        }

        private static void WriteToFile(string level, string message)
        {
            lock (_lock)
            {
                try
                {
                    string dir = LogDirectory;
                    if (!Directory.Exists(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }

                    DateTime now = DateTime.Now;
                    string todayStr = now.ToString("yyyy-MM-dd");

                    if (_lastCleanupDate != todayStr)
                    {
                        CleanupOldLogs(dir, now);
                        _lastCleanupDate = todayStr;
                    }

                    string filePath = Path.Combine(dir, $"Peasants_{todayStr}.log");
                    string line = $"[{now:HH:mm:ss.fff}] [{level}] {message}{Environment.NewLine}";

                    File.AppendAllText(filePath, line);
                }
                catch { }
            }
        }

        private static void CleanupOldLogs(string dir, DateTime now)
        {
            try
            {
                if (!Directory.Exists(dir)) return;

                DateTime cutoff = now.Date.AddDays(-5);
                string[] files = Directory.GetFiles(dir, "Peasants_*.log");

                foreach (string file in files)
                {
                    try
                    {
                        FileInfo fi = new FileInfo(file);
                        if (fi.LastWriteTime < cutoff)
                        {
                            fi.Delete();
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }
    }
}
