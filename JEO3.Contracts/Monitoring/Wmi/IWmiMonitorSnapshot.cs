using System;
using System.Collections.Generic;
using System.Text;

namespace JEO3.Contracts
{
    public interface IWmiMonitorSnapshot
    {
        DateTime SampledAtUtc { get; init; }

        Dictionary<string, List<object?>> Exceptions { get; }
        Dictionary<string, List<object?>> Memory { get; }
        Dictionary<string, List<object?>> Locks { get; }
        Dictionary<string, List<object?>> Databases { get; }
        Dictionary<string, List<object?>> QueryStore { get; }
        Dictionary<string, List<object?>> WebService { get; }

        Dictionary<string, List<object?>> Processor { get; }
        Dictionary<string, List<object?>> ProcessorInformation { get; }
        Dictionary<string, List<object?>> Process { get; }
        Dictionary<string, List<object?>> ProcessV2 { get; }
        Dictionary<string, List<object?>> Thread { get; }
        Dictionary<string, List<object?>> System { get; }
        Dictionary<string, List<object?>> SystemMemory { get; }

        Dictionary<string, List<object?>> LogicalDisk { get; }
        Dictionary<string, List<object?>> PhysicalDisk { get; }
        Dictionary<string, List<object?>> PagingFile { get; }
        Dictionary<string, List<object?>> Cache { get; }

        Dictionary<string, List<object?>> NetworkInterface { get; }
        Dictionary<string, List<object?>> TCPv4 { get; }
        Dictionary<string, List<object?>> TCPv6 { get; }
        Dictionary<string, List<object?>> UDPv4 { get; }
        Dictionary<string, List<object?>> UDPv6 { get; }

        Dictionary<string, List<object?>> Server { get; }
        Dictionary<string, List<object?>> ServerWorkQueues { get; }
        Dictionary<string, List<object?>> Redirector { get; }

        Dictionary<string, List<object?>> SMBServerShares { get; }
        Dictionary<string, List<object?>> SMBServerSessions { get; }
        Dictionary<string, List<object?>> SMBClientShares { get; }
        Dictionary<string, List<object?>> SMBClientSessions { get; }

        Dictionary<string, List<object?>> HTTPService { get; }
        Dictionary<string, List<object?>> HTTPServiceRequestQueues { get; }

        Dictionary<string, List<object?>> NETCLRJIT { get; }
        Dictionary<string, List<object?>> NETCLRLoading { get; }
        Dictionary<string, List<object?>> NETCLRLocksAndThreads { get; }
        Dictionary<string, List<object?>> NETCLRRemoting { get; }
        Dictionary<string, List<object?>> NETCLRSecurity { get; }
        Dictionary<string, List<object?>> NETCLRInterop { get; }

        Dictionary<string, List<object?>> ASPNET { get; }
        Dictionary<string, List<object?>> ASPNETApplications { get; }

        Dictionary<string, List<object?>> TerminalServices { get; }
        Dictionary<string, List<object?>> TerminalServicesSession { get; }

        Dictionary<string, List<object?>> DNSClient { get; }
        Dictionary<string, List<object?>> DNS { get; }

        Dictionary<string, List<object?>> IPv4 { get; }
        Dictionary<string, List<object?>> IPv6 { get; }

        Dictionary<string, List<object?>> WFPv4 { get; }
        Dictionary<string, List<object?>> WFPv6 { get; }

        Dictionary<string, List<object?>> Service { get; }
        Dictionary<string, List<object?>> Objects { get; }

        Dictionary<string, List<object?>> JobObject { get; }
        Dictionary<string, List<object?>> Registry { get; }

        Dictionary<string, List<object?>> HyperVHypervisorLogicalProcessor { get; }
        Dictionary<string, List<object?>> HyperVHypervisorVirtualProcessor { get; }
        Dictionary<string, List<object?>> HyperVDynamicMemoryVM { get; }
        Dictionary<string, List<object?>> HyperVVirtualMachineSummary { get; }
        Dictionary<string, List<object?>> HyperVVirtualSwitch { get; }
        Dictionary<string, List<object?>> HyperVVirtualNetworkAdapter { get; }

        Dictionary<string, List<object?>> PrintQueue { get; }
        Dictionary<string, List<object?>> WindowsSearchIndexer { get; }

        Dictionary<string, List<object?>> DFSReplication { get; }
        Dictionary<string, List<object?>> DFSNamespace { get; }

        Dictionary<string, List<object?>> ClusterNode { get; }
        Dictionary<string, List<object?>> ClusterNetwork { get; }
        Dictionary<string, List<object?>> ClusterNetworkInterface { get; }
    }
}
