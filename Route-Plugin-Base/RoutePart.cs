namespace Route_Plugin_Base
{
    /// <summary>
    ///  One step of a route. Plugins may derive from this to carry game specific data
    ///  (for example the condition needed to complete the step).
    /// </summary>
    public class RoutePart
    {
        public required string Name { get; set; } = "";
        public required bool IsCompleted { get; set; } = false;

        /// <summary>
        ///  Stable position of the part in the route file (1-based). Used to save and restore skipped and
        ///  manually completed parts, so it must not change between runs. The host numbers parts for you if you leave this at 0.
        /// </summary>
        public int Id { get; set; }

        /// <summary>Category shown in the type filter, e.g. "Chest" or "Viewpoint".</summary>
        public string Type { get; set; } = "";

        /// <summary>Optional in-game coordinates, shown next to the name. "None" is treated as empty.</summary>
        public string Coordinates { get; set; } = "";

        /// <summary>Optional area name, shown as the "current location" for the next unfinished part.</summary>
        public string Location { get; set; } = "";

        /// <summary>The player chose to skip this part. Skipped parts are hidden and ignored by the game.</summary>
        public bool IsSkipped { get; set; }

        /// <summary>The player completed this part by hand (hotkey or click), so the game must not undo it.</summary>
        public bool IsManuallyCompleted { get; set; }

        /// <summary>Name plus coordinates, as shown in the route list.</summary>
        public string DisplayText =>
            !string.IsNullOrWhiteSpace(Coordinates) && !Coordinates.Equals("None", StringComparison.OrdinalIgnoreCase)
                ? $"{Name}, {Coordinates}"
                : Name;

        /// <summary>
        ///  Plugins call this each tick with the result of their own completion check.
        ///  Skipped and manually completed parts are left alone.
        /// </summary>
        public void ApplyGameCompletion(bool conditionMet)
        {
            if (IsSkipped || IsManuallyCompleted)
                return;
            IsCompleted = conditionMet;
        }
    }
}
