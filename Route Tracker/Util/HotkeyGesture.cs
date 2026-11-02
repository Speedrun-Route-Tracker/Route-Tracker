using System.Windows.Input;

namespace RouteTracker.Util
{
    /// <summary>Converts key combinations to and from the text stored in settings, e.g. "Ctrl+Shift+C".</summary>
    public static class HotkeyGesture
    {
        public static string Format(ModifierKeys modifiers, Key key)
        {
            List<string> parts = [];
            if (modifiers.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
            if (modifiers.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
            if (modifiers.HasFlag(ModifierKeys.Shift)) parts.Add("Shift");
            if (modifiers.HasFlag(ModifierKeys.Windows)) parts.Add("Win");
            parts.Add(key.ToString());
            return string.Join("+", parts);
        }

        public static bool TryParse(string? text, out ModifierKeys modifiers, out Key key)
        {
            modifiers = ModifierKeys.None;
            key = Key.None;

            if (string.IsNullOrWhiteSpace(text))
                return false;

            string[] parts = text.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                return false;

            foreach (string modifier in parts[..^1])
            {
                switch (modifier.ToLowerInvariant())
                {
                    case "ctrl" or "control": modifiers |= ModifierKeys.Control; break;
                    case "alt": modifiers |= ModifierKeys.Alt; break;
                    case "shift": modifiers |= ModifierKeys.Shift; break;
                    case "win" or "windows": modifiers |= ModifierKeys.Windows; break;
                    default: return false;
                }
            }

            return Enum.TryParse(parts[^1], ignoreCase: true, out key) && key != Key.None;
        }

        /// <summary>True for keys that are only a modifier and cannot be a hotkey on their own.</summary>
        public static bool IsModifierKey(Key key) => key is
            Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or
            Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin or
            Key.System or Key.DeadCharProcessed or Key.None;
    }
}
