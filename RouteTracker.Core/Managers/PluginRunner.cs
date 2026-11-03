using Route_Plugin_Base;

namespace RouteTracker.Managers
{
    /// <summary>
    ///  Calls <see cref="IPluginBase.Tick"/> on a background thread a couple of times a second and tells the UI
    ///  after each tick. The route lock is held during the tick, so the UI never sees a half updated route.
    /// </summary>
    public sealed class PluginRunner(LoggingManager log, SynchronizationContext? uiContext) : IDisposable
    {
        private static readonly TimeSpan TickInterval = TimeSpan.FromMilliseconds(500);

        private CancellationTokenSource? _cancellation;
        private Task? _loop;

        /// <summary>Raised on the UI thread after every tick.</summary>
        public event Action? Ticked;

        public bool IsRunning => _loop is { IsCompleted: false };

        public void Start(IPluginBase plugin)
        {
            if (IsRunning)
                throw new InvalidOperationException("The runner is already running. Call StopAsync first.");

            _cancellation = new CancellationTokenSource();
            CancellationToken token = _cancellation.Token;
            _loop = Task.Run(() => RunAsync(plugin, token), token);
        }

        public async Task StopAsync()
        {
            if (_cancellation == null || _loop == null)
                return;

            _cancellation.Cancel();
            try
            {
                // ConfigureAwait(false): Shutdown() waits for this on the UI thread, so it must not resume there.
                await _loop.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }

            _cancellation.Dispose();
            _cancellation = null;
            _loop = null;
        }

        private async Task RunAsync(IPluginBase plugin, CancellationToken token)
        {
            using PeriodicTimer timer = new(TickInterval);
            string? lastError = null;

            try
            {
                do
                {
                    try
                    {
                        lock (plugin.RouteLock)
                            plugin.Tick();
                        lastError = null;
                    }
                    catch (Exception ex)
                    {
                        // Log a repeating failure once instead of twice a second.
                        if (ex.Message != lastError)
                            log.Error($"Plugin '{plugin.Name}' failed during Tick.", ex);
                        lastError = ex.Message;
                    }

                    RaiseTicked();
                }
                while (await timer.WaitForNextTickAsync(token));
            }
            catch (OperationCanceledException)
            {
            }
        }

        private void RaiseTicked()
        {
            if (uiContext != null)
                uiContext.Post(_ => Ticked?.Invoke(), null);
            else
                Ticked?.Invoke();
        }

        public void Dispose()
        {
            _cancellation?.Cancel();
            _cancellation?.Dispose();
            _cancellation = null;
        }
    }
}
