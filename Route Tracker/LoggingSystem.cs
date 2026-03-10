using System.Net;
using System.Net.Mail;
using System.Text;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Route_Tracker
{
    // ==========FORMAL COMMENT=========
    // Comprehensive logging system for error tracking and developer feedback
    // Handles local file logging, email delivery, and user consent management
    // Provides easy-to-use methods for replacing existing error handling
    // ==========MY NOTES==============
    // This is the main logging system that handles everything from writing logs
    // to sending them via email when the app closes
    public class LoggingSystem
    {
        #region Constants and Configuration
        private static readonly string LogsFolder;
        private static readonly string CurrentLogFile;
        private static readonly string LastVersionFile;
        private static readonly string discordTag = "NotTpRedNinja\r\ntprednlnja";
        private static readonly string serverInvite = "https://discord.gg/ncBSpUS8De";

        // Developer device detection
        private static readonly string[] DeveloperDeviceNames = ["TpRedNinja"];

        static LoggingSystem()
        {
            LogsFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "RouteTracker",
                "Route Tracker json files");

            try
            {
                Directory.CreateDirectory(LogsFolder);
            }
            catch
            {
                // best-effort, later writes will catch errors
            }

            CurrentLogFile = Path.Combine(LogsFolder, $"RouteTracker_v{AppTheme.Version}_Log.txt");
            LastVersionFile = Path.Combine(LogsFolder, "LastVersion.txt");

            InitializeLogFile();
        }
        #endregion

        #region Log File Management
        // ==========MY NOTES==============
        // Sets up the log file for the current session
        // Creates new file if version changed, adds date separator if needed
        private static void InitializeLogFile()
        {
            try
            {
                bool isNewVersion = CheckForVersionChange();
                bool needsDateSeparator = CheckForDateChange();

                if (isNewVersion)
                {
                    // Create new log file for new version
                    if (File.Exists(CurrentLogFile))
                    {
                        string backupFile = Path.Combine(LogsFolder, 
                            $"RouteTracker_v{GetLastVersion()}_Log_Backup_{DateTime.Now:yyyyMMdd_HHmmss}.txt");
                        File.Move(CurrentLogFile, backupFile);
                    }
                }
                else if (needsDateSeparator && File.Exists(CurrentLogFile))
                {
                    // Add date separator for new day
                    File.AppendAllText(CurrentLogFile, $"\n--------\n");
                }

                // Log session start
                string sessionStart = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] === Route Tracker {AppTheme.Version} Session Started ===\n";
                File.AppendAllText(CurrentLogFile, sessionStart);
                
                // Update version tracking
                File.WriteAllText(LastVersionFile, AppTheme.Version);
            }
            catch (Exception ex)
            {
                // Fallback: write to console if logging fails
                System.Diagnostics.Debug.WriteLine($"Failed to initialize log file: {ex.Message}");
            }
        }

        // ==========MY NOTES==============
        // Checks if the app version has changed since last run
        private static bool CheckForVersionChange()
        {
            if (!File.Exists(LastVersionFile))
                return true;

            try
            {
                string lastVersion = File.ReadAllText(LastVersionFile).Trim();
                return lastVersion != AppTheme.Version;
            }
            catch
            {
                return true;
            }
        }

        // ==========MY NOTES==============
        // Gets the last known version from file
        private static string GetLastVersion()
        {
            try
            {
                if (File.Exists(LastVersionFile))
                    return File.ReadAllText(LastVersionFile).Trim();
            }
            catch { }
            return "Unknown";
        }

        // ==========MY NOTES==============
        // Checks if we need to add a date separator
        private static bool CheckForDateChange()
        {
            if (!File.Exists(CurrentLogFile))
                return false;

            try
            {
                var fileInfo = new FileInfo(CurrentLogFile);
                return fileInfo.LastWriteTime.Date != DateTime.Now.Date;
            }
            catch
            {
                return false;
            }
        }
        #endregion

        #region Public Logging Methods
        // ==========MY NOTES==============
        // Main logging method for errors - replaces Debug.WriteLine calls
        public static void LogError(string message, Exception? exception = null)
        {
            LogMessage("ERROR", message, exception);
        }

        // ==========MY NOTES==============
        // Logs important events and information
        public static void LogInfo(string message)
        {
            LogMessage("INFO", message);
        }

        // ==========MY NOTES==============
        // Logs warnings that aren't errors but are noteworthy
        public static void LogWarning(string message)
        {
            LogMessage("WARNING", message);
        }

        // ==========MY NOTES==============
        // Core logging method that writes to the log file
        private static void LogMessage(string level, string message, Exception? exception = null)
        {
            try
            {
                var logEntry = new StringBuilder();
                logEntry.AppendLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {level}: {message}");
                
                if (exception != null)
                {
                    logEntry.AppendLine($"Exception Type: {exception.GetType().Name}");
                    logEntry.AppendLine($"Exception Message: {exception.Message}");
                    logEntry.AppendLine($"Stack Trace: {exception.StackTrace}");
                    if (exception.InnerException != null)
                    {
                        logEntry.AppendLine($"Inner Exception: {exception.InnerException.Message}");
                    }
                }
                
                File.AppendAllText(CurrentLogFile, logEntry.ToString());
            }
            catch
            {
                // If logging fails, there's nothing we can do
            }
        }
        #endregion

        #region Exit / Reporting Flow (email removed)
        // Called on application exit. Instead of emailing logs, prompt user with Discord/server info
        public static async Task HandleApplicationExit()
        {
            try
            {
                if (!HasLogContent())
                {
                    LogInfo("No significant log content - skipping exit prompt");
                    return;
                }

                // If developer device, skip prompting users
                if (IsRunningOnDeveloperDevice())
                {
                    LogInfo("Developer device detected - skipping user prompt on exit");
                    return;
                }

                // Non-blocking UI prompt: advise user to report via Discord and offer to open logs folder
                var prompt = $"Route Tracker detected diagnostic logs that may help with issues.\n\n" +
                             $"If you'd like to report a problem, please contact me on Discord: {discordTag}\n" +
                             $"Or join my server: {serverInvite}\n\n" +
                             "Would you like to open the logs folder so you can attach the log file when reporting?";

                var result = MessageBox.Show(prompt, "Report an Issue", MessageBoxButtons.YesNo, MessageBoxIcon.Information);

                if (result == DialogResult.Yes)
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = LogsFolder,
                            UseShellExecute = true
                        });
                        LogInfo("User opened logs folder from exit prompt");
                    }
                    catch (Exception ex)
                    {
                        LogWarning($"Failed to open logs folder: {ex.Message}");
                        MessageBox.Show($"Could not open logs folder: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }

                var prompt2 = "Would you like to clear the log file?";
                var result2 = MessageBox.Show(prompt2, "Clear log file?", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                if (result2 == DialogResult.Yes)
                {
                    ClearLogFile();
                }
            }
            catch (Exception ex)
            {
                LogError("Failed during application exit handling", ex);
            }

            await Task.CompletedTask;
        }

        private static bool HasLogContent()
        {
            try
            {
                if (!File.Exists(CurrentLogFile)) return false;
                string content = File.ReadAllText(CurrentLogFile);
                return content.Contains("ERROR:") || content.Contains("WARNING:") || content.Length > 500;
            }
            catch
            {
                return false;
            }
        }
        #endregion

        #region Misc Helpers
        private static bool IsRunningOnDeveloperDevice()
        {
            try
            {
                string currentDeviceName = Environment.MachineName;
                foreach (var devName in DeveloperDeviceNames)
                {
                    if (string.Equals(currentDeviceName, devName, StringComparison.OrdinalIgnoreCase))
                    {
                        LogInfo($"Developer device detected: {currentDeviceName}");
                        return true;
                    }
                }
                return false;
            }
            catch (Exception ex)
            {
                LogError("Failed to detect device name", ex);
                return false;
            }
        }


        // ==========MY NOTES==============
        // Clears the current log file
        private static void ClearLogFile()
        {
            try
            {
                File.WriteAllText(CurrentLogFile, 
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Log file cleared\n");
                LogInfo("Log file cleared at user request");
            }
            catch (Exception ex)
            {
                LogError("Failed to clear log file", ex);
            }
        }

        // ==========MY NOTES==============
        // Shows manual contact information when email fails
        private static void ShowManualContactDialog()
        {
            var prompt = $"Please send the log file manually to me on Discord. @ {discordTag}\n" +
                "Send a friend request first, then try to send the log file.\n\n" +
                $"Alternatively, you can join my server and @ me and share the log file in their: {serverInvite}\n\n" +
                $"Log file location:\n{CurrentLogFile}";

            MessageBox.Show(prompt, "Report an Issue", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
        }
        #endregion

        #region Manual Send Option
        // ==========MY NOTES==============
        // Manual send option for UI - just shows contact info
        public static void ShowManualSendOption()
        {
            ShowManualContactDialog();
        }
        #endregion
    }
}