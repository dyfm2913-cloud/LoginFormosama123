using System;
using System.IO;
using System.Threading;

namespace Utilities
{
    public static class Logger
    {
        private static readonly string LogDirectory = "Logs";
        private static readonly ReaderWriterLockSlim Lock = new ReaderWriterLockSlim();

        static Logger()
        {
            if (!Directory.Exists(LogDirectory))
            {
                Directory.CreateDirectory(LogDirectory);
            }
        }

        public static void LogInfo(string message)
        {
            Log("INFO", message);
        }

        public static void LogWarning(string message)
        {
            Log("WARNING", message);
        }

        public static void LogError(string message, Exception ex = null)
        {
            string errorMessage = message;
            if (ex != null)
            {
                errorMessage += $"\nException: {ex.Message}\nStack Trace: {ex.StackTrace}";
            }
            Log("ERROR", errorMessage);
        }

        public static void LogDebug(string message)
        {
            Log("DEBUG", message);
        }

        private static void Log(string level, string message)
        {
            try
            {
                Lock.EnterWriteLock();
                
                string logFile = Path.Combine(LogDirectory, $"log_{DateTime.Now:yyyyMMdd}.txt");
                string logMessage = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}";

                File.AppendAllText(logFile, logMessage + Environment.NewLine);

                // Also output to console for debugging
                Console.WriteLine(logMessage);
            }
            catch (Exception ex)
            {
                // Fallback logging
                try
                {
                    File.AppendAllText("fallback_log.txt", 
                        $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [LOGGER_ERROR] {ex.Message}{Environment.NewLine}");
                }
                catch
                {
                    // Last resort - ignore
                }
            }
            finally
            {
                Lock.ExitWriteLock();
            }
        }

        public static void CleanOldLogs(int daysToKeep = 30)
        {
            try
            {
                if (!Directory.Exists(LogDirectory))
                    return;

                var cutoffDate = DateTime.Now.AddDays(-daysToKeep);
                var logFiles = Directory.GetFiles(LogDirectory, "log_*.txt");

                foreach (var logFile in logFiles)
                {
                    var fileInfo = new FileInfo(logFile);
                    if (fileInfo.CreationTime < cutoffDate)
                    {
                        fileInfo.Delete();
                    }
                }
            }
            catch (Exception ex)
            {
                LogError("Error cleaning old logs", ex);
            }
        }
    }
}