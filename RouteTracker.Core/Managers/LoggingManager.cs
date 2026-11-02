using System.Text;
using RouteTracker.Util;

namespace RouteTracker.Managers
{
    public enum LogType
    {
        INFO,
        WARNING,
        ERROR
    }

    /// <summary>
    ///  Writes one log file per run into the Logs folder. Safe to call from any thread.
    /// </summary>
    public sealed class LoggingManager
    {
        private const int LogsToKeep = 10;

        private readonly object _gate = new();
        private readonly string _currentLogFilePath;

        public LoggingManager()
        {
            Directory.CreateDirectory(AppPaths.LogsDirectory);
            DeleteOldLogs();
            _currentLogFilePath = Path.Combine(AppPaths.LogsDirectory, $"{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.log");
        }

        public string LogsFolder => AppPaths.LogsDirectory;

        public void Info(string message) => Log(LogType.INFO, message);
        public void Warning(string message) => Log(LogType.WARNING, message);
        public void Error(string message, Exception? exception = null) => Log(LogType.ERROR, message, exception);

        public void Log(LogType logType, string message, Exception? exception = null)
        {
            if (exception != null)
                logType = LogType.ERROR;

            StringBuilder entry = new();
            entry.Append('[').Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")).Append("] ").Append(logType).Append(": ").AppendLine(message);
            if (exception != null)
                entry.AppendLine(exception.ToString());

            try
            {
                lock (_gate)
                    File.AppendAllText(_currentLogFilePath, entry.ToString(), Encoding.UTF8);
            }
            catch (IOException)
            {
                // Logging must never take the app down.
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        private static void DeleteOldLogs()
        {
            try
            {
                foreach (FileInfo old in new DirectoryInfo(AppPaths.LogsDirectory)
                    .GetFiles("*.log")
                    .OrderByDescending(f => f.LastWriteTimeUtc)
                    .Skip(LogsToKeep - 1))
                {
                    old.Delete();
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
