using System;
using System.Collections.Generic;
using System.Text;

namespace JEO3.Contracts
{
    public interface IWmiMonitorStore
    {
        public IWmiMonitorSnapshot Current { get; }

        public event Action? Changed;
    }
}
