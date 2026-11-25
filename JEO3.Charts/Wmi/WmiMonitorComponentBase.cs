using JEO3.Contracts;
using Microsoft.AspNetCore.Components;

namespace JEO3.Charts.Wmi
{
    public abstract class WmiMonitorComponentBase : ComponentBase, IDisposable
    {
        [Inject]
        protected IWmiMonitorStore WmiStore { get; set; } = null!;

        protected IWmiMonitorSnapshot Wmi => WmiStore.Current;

        protected virtual async Task NotifyRefreshed() { }

        protected override void OnInitialized()
        {
            WmiStore.Changed += OnWmiChanged;
        }

        private void OnWmiChanged()
        {
            NotifyRefreshed();
            _ = InvokeAsync(StateHasChanged);
        }

        public void Dispose()
        {
            WmiStore.Changed -= OnWmiChanged;
        }
    }
}