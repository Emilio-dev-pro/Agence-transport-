using System;
using System.Windows.Threading;

namespace AgenceBus.App.Helpers
{
    public class RefreshTimer
    {
        private readonly DispatcherTimer _timer;
        private readonly Action? _onTick;

        public RefreshTimer(Action? onTick = null, int intervalSeconds = 5)
        {
            _onTick = onTick;
            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(intervalSeconds)
            };
            _timer.Tick += (_, _) => _onTick?.Invoke();
        }

        public void Start() => _timer.Start();

        public void Stop() => _timer.Stop();
    }
}