using System.Text;
using System.Text.RegularExpressions;

namespace Route_Plugin_Base.Utils
{
    /// <summary>What <see cref="RouteFileParser"/> found in a route file.</summary>
    public sealed class RouteFileResult
    {
        /// <summary>The route entries, in file order, numbered 1..n.</summary>
        public List<RoutePart> Parts { get; } = [];

        /// <summary>Rows that were skipped and why. The rest of the file is still usable.</summary>
        public List<string> Warnings { get; } = [];

        /// <summary>Set when the file cannot be used at all (missing, no Name column, no entries).</summary>
        public string? Error { get; set; }

        public bool Success => Error == null;
    }

    /// <summary>
    ///  Reads a route from a TSV or CSV file. Route files always start with the same two columns, so the first column is the
    ///  entry's <b>Name</b> and the second is its <b>Type</b>. A header row (a first row whose first cell is "Name") is skipped.
    ///  Columns after that are ignored, except <c>Location</c> and <c>Coordinates</c> columns, which are picked up by their header
    ///  name when present. Plugins can use this too if their route is a plain list of entries.
    /// </summary>
    public static class RouteFileParser
    {
        // Header names that are recognized (case-insensitive). Used to skip the header row and to find optional columns.
        private static readonly string[] NameHeaders = ["name", "entry", "title"];
        private static readonly string[] TypeHeaders = ["type", "category"];
        private static readonly string[] LocationHeaders = ["location", "area", "region"];
        private static readonly string[] CoordinateHeaders = ["coordinates", "coordinate", "coords"];

        // How many lines an unquoted name may be spread over (some route files have line breaks inside names).
        private const int MaxMergedLines = 50;

        /// <summary>Read the file at <paramref name="path"/>. Never throws for bad content, check <see cref="RouteFileResult.Error"/>.</summary>
        public static RouteFileResult Load(string path)
        {
            try
            {
                if (!File.Exists(path))
                    return new RouteFileResult { Error = $"The file was not found:\n{path}" };

                return Parse(Decode(File.ReadAllBytes(path)), Path.GetExtension(path));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return new RouteFileResult { Error = $"The file could not be read: {ex.Message}" };
            }
        }

        /// <summary>Parse route text. <paramref name="fileExtension"/> (".tsv", ".csv", ...) only decides ties when guessing the separator.</summary>
        public static RouteFileResult Parse(string text, string? fileExtension = null)
        {
            RouteFileResult result = new();
            char delimiter = DetectDelimiter(text, fileExtension);
            int position = 0;

            // The first non-empty row is either a header or the first entry.
            List<string>? first = null;
            while (ReadRecord(text, ref position, delimiter, mergeColumn: -1, columnCount: 0) is { } record)
            {
                if (!IsBlank(record))
                {
                    first = record;
                    break;
                }
            }

            if (first == null)
            {
                result.Error = "The file is empty.";
                return result;
            }

            // Name is the first column and Type the second, unless a header row says otherwise.
            int nameColumn = 0;
            int typeColumn = first.Count >= 2 ? 1 : -1;
            int locationColumn = -1, coordinateColumn = -1;
            List<string>? header = null;

            int namedColumn = IndexOfHeader(first, NameHeaders);
            if (namedColumn >= 0)
            {
                header = first;
                nameColumn = namedColumn;
                locationColumn = IndexOfHeader(header, LocationHeaders);
                coordinateColumn = IndexOfHeader(header, CoordinateHeaders);

                int namedType = IndexOfHeader(header, TypeHeaders);
                if (namedType >= 0)
                    typeColumn = namedType;
                else
                    typeColumn = nameColumn == 0 && first.Count >= 2 && locationColumn != 1 && coordinateColumn != 1 ? 1 : -1;
            }

            int columnCount = new[] { nameColumn, typeColumn, locationColumn, coordinateColumn }.Max() + 1;
            int rowNumber = 0;

            // A first row that is not a header is the first entry, so process it like the rest.
            List<string>? pending = header == null ? first : null;
            if (header != null)
                rowNumber = 1;

            while (true)
            {
                List<string>? record = pending;
                pending = null;
                record ??= ReadRecord(text, ref position, delimiter, nameColumn, columnCount);
                if (record == null)
                    break;

                rowNumber++;
                if (IsBlank(record))
                    continue;

                // A repeated header row (for example from pasting two sheets together) is not an entry.
                if (header != null && IsHeaderRow(record, header))
                    continue;

                string name = Cell(record, nameColumn);
                if (name.Length == 0)
                {
                    AddWarning(result, $"Row {rowNumber} was skipped because its name is empty.");
                    continue;
                }

                result.Parts.Add(new RoutePart
                {
                    Name = name,
                    IsCompleted = false,
                    Id = result.Parts.Count + 1,
                    Type = Cell(record, typeColumn),
                    Location = Cell(record, locationColumn),
                    Coordinates = Cell(record, coordinateColumn)
                });
            }

            if (result.Parts.Count == 0)
                result.Error = "The file has no entries. Put each entry on its own row: the name in the first column and the type in the second.";

            return result;
        }

        #region Reading the text

        // Bytes to text. Handles UTF-8 (with or without BOM), UTF-16 (Excel's "Unicode Text") and old ANSI files.
        private static string Decode(byte[] bytes)
        {
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
                return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
                return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);

            int offset = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? 3 : 0;
            try
            {
                return new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(bytes, offset, bytes.Length - offset);
            }
            catch (DecoderFallbackException)
            {
                return Encoding.Latin1.GetString(bytes, offset, bytes.Length - offset);
            }
        }

        // Tab, comma or semicolon: whichever the first non-empty line uses most. The file extension wins ties.
        private static char DetectDelimiter(string text, string? extension)
        {
            string firstLine = text.Split('\n').Select(l => l.TrimEnd('\r')).FirstOrDefault(l => l.Trim().Length > 0) ?? string.Empty;
            char[] candidates = ['\t', ',', ';'];

            char preferred = extension?.ToLowerInvariant() switch
            {
                ".csv" => ',',
                ".tsv" or ".tab" => '\t',
                _ => '\t'
            };

            char best = preferred;
            int bestCount = firstLine.Count(c => c == preferred);
            foreach (char candidate in candidates)
            {
                int count = firstLine.Count(c => c == candidate);
                if (count > bestCount)
                {
                    best = candidate;
                    bestCount = count;
                }
            }

            return best;
        }

        /// <summary>
        ///  Reads one record (row). Understands "quoted, fields" with doubled quotes. In a row that is not quoted,
        ///  a line break inside the name column is treated as part of the name instead of the end of the row.
        /// </summary>
        private static List<string>? ReadRecord(string text, ref int position, char delimiter, int mergeColumn, int columnCount)
        {
            if (position >= text.Length)
                return null;

            List<string> fields = [];
            StringBuilder field = new();
            bool inQuotes = false;
            bool atFieldStart = true;
            int mergedLines = 0;

            while (position < text.Length)
            {
                char c = text[position];

                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (position + 1 < text.Length && text[position + 1] == '"')
                        {
                            field.Append('"');
                            position += 2;
                            continue;
                        }

                        inQuotes = false;
                    }
                    else
                    {
                        field.Append(c);
                    }

                    position++;
                    continue;
                }

                if (c == '"' && atFieldStart)
                {
                    inQuotes = true;
                    atFieldStart = false;
                    position++;
                    continue;
                }

                if (c == delimiter)
                {
                    fields.Add(field.ToString());
                    field.Clear();
                    atFieldStart = true;
                    position++;
                    continue;
                }

                if (c is '\r' or '\n')
                {
                    int breakLength = c == '\r' && position + 1 < text.Length && text[position + 1] == '\n' ? 2 : 1;
                    bool rowIsEmptySoFar = fields.Count == 0 && field.Length == 0;

                    // Still inside the name column and more columns are needed: the name continues on the next line.
                    bool nameContinues = !rowIsEmptySoFar
                        && mergeColumn >= 0
                        && fields.Count == mergeColumn
                        && columnCount > mergeColumn + 1
                        && mergedLines < MaxMergedLines
                        && position + breakLength < text.Length;

                    position += breakLength;
                    if (nameContinues)
                    {
                        field.Append('\n');
                        mergedLines++;
                        atFieldStart = false;
                        continue;
                    }

                    break;
                }

                field.Append(c);
                atFieldStart = false;
                position++;
            }

            fields.Add(field.ToString());
            return fields;
        }

        #endregion

        #region Helpers

        private static bool IsBlank(List<string> record) => record.All(cell => cell.Trim().Length == 0);

        private static int IndexOfHeader(List<string> record, string[] accepted)
        {
            for (int i = 0; i < record.Count; i++)
            {
                if (accepted.Contains(record[i].Trim(), StringComparer.OrdinalIgnoreCase))
                    return i;
            }

            return -1;
        }

        private static bool IsHeaderRow(List<string> record, List<string> header)
            => record.Count == header.Count
            && record.Zip(header).All(pair => string.Equals(pair.First.Trim(), pair.Second.Trim(), StringComparison.OrdinalIgnoreCase));

        // Cell text with outer spaces removed and line breaks turned into single spaces. Missing columns give "".
        private static string Cell(List<string> record, int column)
            => column < 0 || column >= record.Count
                ? string.Empty
                : Regex.Replace(record[column], @"\s*[\r\n]+\s*", " ").Trim();

        private static void AddWarning(RouteFileResult result, string warning)
        {
            if (result.Warnings.Count < 20)
                result.Warnings.Add(warning);
        }

        #endregion
    }
}
