using System;
using System.Diagnostics;
using Route_Plugin_Base;

namespace Route_Tracker
{
    // ==========FORMAL COMMENT=========
    // Responsible for loading route data from TSV files
    // Parses file content into structured RouteEntry objects
    // Provides access to available route files in the Routes directory
    // ==========MY NOTES==============
    // This loads the route files and converts them to route entries
    // Handles reading the TSV format and finding available route files
    public class RouteLoader
    {
        // ==========FORMAL COMMENT=========
        // Loads and parses a specific route file into RouteEntry objects
        // Processes tab-delimited data with display text, collectible type, and condition values
        // Validates entries and logs diagnostic information during loading
        // ==========MY NOTES==============
        // Reads a TSV file and creates RouteEntry objects from each line
        // Expects each line to have at least 3 columns with the right data
        // Logs diagnostic info to help troubleshoot issues
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Interoperability", "CA1822",
        Justification = "it breaks everything")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Interoperability", "IDE0079:Remove unnecessary suppression",
        Justification = "it breaks everything")]
        public List<RouteEntry> LoadRoute(string filename)
        {
            List<RouteEntry> entries = [];
            string routePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Routes", filename);

            try
            {
                if (File.Exists(routePath))
                {
                    LoggingSystem.LogInfo($"Loading route file: {filename}");

                    var lines = File.ReadAllLines(routePath);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string rawLine = lines[i];

                        // Skip blank lines
                        if (string.IsNullOrWhiteSpace(rawLine))
                            continue;

                        // We'll allow merging multiple physical lines into one logical record
                        // if the initial split doesn't produce enough columns.
                        string buffer = rawLine;
                        string[] parts = buffer.Split('\t');

                        // Determine expected columns for this file type
                        bool isAc4File = filename.Contains("AC4", StringComparison.OrdinalIgnoreCase);
                        int expectedCols = isAc4File ? 6 : 3;

                        // Safety: limit how many physical lines we will merge to avoid runaway reads
                        int mergeCount = 0;
                        const int mergeLimit = 50;

                        while (parts.Length < expectedCols && i + 1 < lines.Length && mergeCount < mergeLimit)
                        {
                            // Append next physical line as part of this logical entry (preserve newline)
                            i++;
                            mergeCount++;
                            buffer = buffer + Environment.NewLine + lines[i];
                            parts = buffer.Split('\t');
                        }

                        if (parts.Length < expectedCols)
                        {
                            LoggingSystem.LogWarning($"Skipping malformed route starting at line {i - mergeCount + 1}: insufficient columns after merging {mergeCount} lines. Buffer: {buffer}");
                            continue;
                        }

                        try
                        {
                            if (isAc4File)
                            {
                                // AC4 route format requires 6 columns (Name, Type, Condition, Coordinates, Location, Location Condition)
                                string displayText = parts[0].Trim();
                                if (string.IsNullOrEmpty(displayText))
                                {
                                    LoggingSystem.LogWarning($"Skipping AC4 route entry (empty display text). Buffer start line: {i - mergeCount + 1}");
                                    continue;
                                }

                                string collectibleType = parts[1].Trim();
                                if (!int.TryParse(parts[2].Trim(), out int conditionValue))
                                {
                                    LoggingSystem.LogWarning($"Invalid condition value on buffer starting line {i - mergeCount + 1}: '{parts[2]}'. Buffer: {buffer}");
                                    continue;
                                }

                                string coordinates = parts[3].Trim();
                                string location = parts[4].Trim();

                                if (!int.TryParse(parts[5].Trim(), out int locationCondition))
                                {
                                    LoggingSystem.LogWarning($"Invalid location condition on buffer starting line {i - mergeCount + 1}: '{parts[5]}'. Buffer: {buffer}");
                                    continue;
                                }

                                var entry = new RouteEntry(displayText, collectibleType, conditionValue, location, locationCondition);

                                if (!string.IsNullOrWhiteSpace(coordinates))
                                {
                                    entry.Coordinates = coordinates;
                                }

                                entries.Add(entry);

                                if (mergeCount > 0)
                                    LoggingSystem.LogInfo($"Merged {mergeCount + 1} lines into one AC4 entry starting at line {i - mergeCount + 1}");
                            }
                            else
                            {
                                // Generic TSV with at least 3 columns: Name, Type, Condition
                                string firstCell = parts[0].Trim();
                                if (string.Equals(firstCell, "Name", StringComparison.OrdinalIgnoreCase))
                                {
                                    continue; // skip header
                                }

                                string displayText = firstCell;
                                if (string.IsNullOrEmpty(displayText))
                                {
                                    LoggingSystem.LogWarning($"Skipping route entry with empty name. Buffer start line: {i - mergeCount + 1}");
                                    continue;
                                }

                                string collectibleType = parts.Length > 1 ? parts[1].Trim() : string.Empty;
                                string conditionRaw = parts.Length > 2 ? parts[2].Trim() : string.Empty;

                                if (int.TryParse(conditionRaw, out int conditionValue))
                                {
                                    var entry = new RouteEntry(displayText, collectibleType, conditionValue);
                                    entries.Add(entry);
                                }
                                else
                                {
                                    var entry = new RouteEntry(displayText, collectibleType, conditionRaw);
                                    entries.Add(entry);
                                }

                                if (mergeCount > 0)
                                    LoggingSystem.LogInfo($"Merged {mergeCount + 1} lines into one generic entry starting at line {i - mergeCount + 1}");
                            }
                        }
                        catch (Exception exLine)
                        {
                            LoggingSystem.LogWarning($"Error parsing merged buffer starting at line {i - mergeCount + 1}: {exLine.Message}. Buffer: {buffer}");
                            continue;
                        }
                    }

                    LoggingSystem.LogInfo($"Successfully loaded {entries.Count} route entries from {filename}");
                }
                else
                {
                    LoggingSystem.LogError($"Route file not found: {routePath}");
                }
            }
            catch (Exception ex)
            {
                LoggingSystem.LogError($"Error loading route file {filename}", ex);
            }

            return entries;
        }

        // ==========FORMAL COMMENT=========
        // Retrieves a list of available route files in the Routes directory
        // Returns filenames of all TSV files that can be loaded as routes
        // Handles missing directories and access errors gracefully
        // ==========MY NOTES==============
        // Finds all the TSV files in the Routes folder
        // Returns just the filenames without the full path
        // Returns an empty array if the folder doesn't exist or can't be accessed
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Interoperability", "IDE0305",
        Justification = "it breaks everything")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Interoperability", "IDE0079:Remove unnecessary suppression",
        Justification = "it breaks everything")]
        public static string[] GetAvailableRoutes()
        {
            string routeDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Routes");

            if (!Directory.Exists(routeDirectory))
                return [];

            try
            {
                return Directory.GetFiles(routeDirectory, "*.tsv")
       .Select(path => Path.GetFileName(path) ?? string.Empty)
       .ToArray();
            }
            catch
            {
                return [];
            }
        }
    }
}