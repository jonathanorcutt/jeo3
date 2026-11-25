using JEO3.Contracts;

namespace JEO3.Wmi
{
    public sealed class WmiMonitorStore : IWmiMonitorStore
    {
        private readonly object _lock = new();

        private IWmiMonitorSnapshot _current = new WmiMonitorSnapshot();

        public IWmiMonitorSnapshot Current
        {
            get
            {
                lock (_lock)
                    return _current;
            }
        }

        public event Action? Changed;

        public void Update(IWmiMonitorSnapshot snapshot)
        {
            lock (_lock)
                _current = snapshot;

            Changed?.Invoke();
        }
    }
}
