using System.Net.NetworkInformation;

namespace PathSelect.Models
{
    public sealed class NetworkAdapterSnapshot
    {
        public string InterfaceGuid { get; set; } = string.Empty;
        public bool IsConfigured { get; set; }
        public bool Exists { get; set; }
        public bool? IsEnabled { get; set; }
        public bool? IsDhcpEnabled { get; set; }
        public bool IsLinkUp { get; set; }
        public string IPv4Address { get; set; } = string.Empty;
        public string SubnetMask { get; set; } = string.Empty;
        public string DefaultGateway { get; set; } = string.Empty;
        public string IPv6Address { get; set; } = string.Empty;
        public string MacAddress { get; set; } = string.Empty;
        public string WindowsAdapterName { get; set; } = string.Empty;
        public string HardwareDescription { get; set; } = string.Empty;
        public string InterfaceType { get; set; } = string.Empty;
        public long LinkSpeed { get; set; }
        public int? InterfaceIndex { get; set; }
        public bool? UsesAutomaticMetric { get; set; }
        public uint? InterfaceMetric { get; set; }
        public uint? DefaultRouteMetric { get; set; }
        public ulong? EffectiveDefaultRouteMetric { get; set; }
        public OperationalStatus OperationalStatus { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;

        public bool HasIPv4Address => !string.IsNullOrWhiteSpace(IPv4Address);
        public bool HasDefaultGateway => !string.IsNullOrWhiteSpace(DefaultGateway);
    }
}
