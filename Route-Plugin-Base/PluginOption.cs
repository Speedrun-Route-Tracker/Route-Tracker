namespace Route_Plugin_Base
{
    /// <summary>The kind of control the host shows for a <see cref="PluginOption"/>.</summary>
    public enum PluginOptionKind
    {
        /// <summary>Pick one of <see cref="PluginOption.Choices"/> from a drop-down. <see cref="PluginOption.Value"/> is the chosen text.</summary>
        Choice,

        /// <summary>Free text.</summary>
        Text,

        /// <summary>A folder path with a Browse button.</summary>
        Folder
    }

    /// <summary>
    ///  One setting a plugin wants the user to be able to change. The host draws the controls, so a plugin does not
    ///  need any UI code. Return these from <see cref="IPluginBase.Options"/>.
    /// </summary>
    public sealed class PluginOption(
        string key,
        string label,
        PluginOptionKind kind,
        string value,
        string description = "",
        IEnumerable<string>? choices = null)
    {
        /// <summary>Stable identifier the plugin uses to find this option again in <see cref="IPluginBase.ApplyOptions"/>.</summary>
        public string Key { get; } = key;

        /// <summary>Short label shown above the control.</summary>
        public string Label { get; } = label;

        /// <summary>Optional explanation shown under the control.</summary>
        public string Description { get; } = description;

        public PluginOptionKind Kind { get; } = kind;

        /// <summary>The entries of a <see cref="PluginOptionKind.Choice"/> option. Empty for the other kinds.</summary>
        public IReadOnlyList<string> Choices { get; } = choices?.ToList() ?? [];

        /// <summary>The current value. The host edits this before calling <see cref="IPluginBase.ApplyOptions"/>.</summary>
        public string Value { get; set; } = value;
    }
}
