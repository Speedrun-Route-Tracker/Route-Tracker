using System.Diagnostics;

namespace Route_Plugin_Base.Utils
{
    /// <summary>
    ///  Finds a game process by name and keeps a <see cref="MemoryHandler"/> attached to it.
    ///  Call <see cref="EnsureConnected"/> at the start of every tick; it reconnects after the game restarts.
    /// </summary>
    public sealed class GameConnection(string processName) : IDisposable
    {
        private string _status = $"Waiting for {processName}.exe";

        /// <summary>The attached memory handler, or null while the game is not running.</summary>
        public MemoryHandler? Memory { get; private set; }

        public bool IsConnected => Memory != null;

        /// <summary>Short human readable state, suitable for a status bar.</summary>
        public string Status => _status;

        /// <summary>Raised when the state changes (attached, game closed, attach failed). Meant for logging.</summary>
        public event Action<string>? Log;

        /// <summary>Raised after the game process was lost or the connection was closed.</summary>
        public event Action? Disconnected;

        /// <summary>
        ///  Attach to the game if it is running and not attached yet. Returns true when memory can be read.
        /// </summary>
        public bool EnsureConnected()
        {
            if (Memory != null && !Memory.IsProcessRunning)
            {
                Disconnect();
                SetStatus($"Waiting for {processName}.exe", "Game closed");
            }

            if (Memory != null)
                return true;

            Process[] processes = Process.GetProcessesByName(processName);
            if (processes.Length == 0)
            {
                SetStatus($"Waiting for {processName}.exe", null);
                return false;
            }

            Process target = processes[0];
            for (int i = 1; i < processes.Length; i++)
                processes[i].Dispose();

            try
            {
                Memory = new MemoryHandler(target);
                SetStatus("Connected", $"Connected to {processName}.exe (pid {target.Id}, {Memory.PointerSize * 8} bit)");
                return true;
            }
            catch (Exception ex)
            {
                target.Dispose();
                SetStatus("Game found but cannot be read. Run Route Tracker as administrator.", $"Could not attach to {processName}.exe: {ex.Message}");
                return false;
            }
        }

        /// <summary>Close the connection. The next <see cref="EnsureConnected"/> will attach again.</summary>
        public void Disconnect()
        {
            if (Memory == null)
                return;

            Memory.Dispose();
            Memory = null;
            Disconnected?.Invoke();
        }

        public void Dispose() => Disconnect();

        // Only writes to the log when the status text actually changes, so a waiting plugin does not spam it every tick.
        private void SetStatus(string status, string? logMessage)
        {
            if (_status == status)
                return;

            _status = status;
            if (logMessage != null)
                Log?.Invoke(logMessage);
        }
    }
}
