using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using PathSelect.Models;

namespace PathSelect.Services
{
    public sealed class NetworkAdapterService
    {
        public IReadOnlyList<NetworkAdapterOption> GetInstalledAdapters()
        {
            return NetworkInterface.GetAllNetworkInterfaces()
                .Select(CreateOption)
                .Where(option => option != null)
                .OrderBy(option => option.DisplayText, StringComparer.CurrentCultureIgnoreCase)
                .ToArray();
        }

        public NetworkAdapterSnapshot Discover(string adapterGuid)
        {
            var snapshot = new NetworkAdapterSnapshot
            {
                InterfaceGuid = adapterGuid ?? string.Empty,
                IsConfigured = !string.IsNullOrWhiteSpace(adapterGuid)
            };

            if (!snapshot.IsConfigured)
            {
                snapshot.ErrorMessage = "No adapter is configured.";
                return snapshot;
            }

            if (!Guid.TryParse(adapterGuid, out Guid configuredGuid))
            {
                snapshot.ErrorMessage = "The configured adapter GUID is invalid.";
                return snapshot;
            }

            try
            {
                WmiAdapterState wmiState = null;
                try
                {
                    wmiState = ReadWmiState(configuredGuid);
                }
                catch (Exception ex) when (ex is ManagementException ||
                                           ex is UnauthorizedAccessException ||
                                           ex is InvalidOperationException)
                {
                    snapshot.ErrorMessage = "Enabled state unavailable: " + ex.Message;
                }

                NetworkInterface adapter = NetworkInterface.GetAllNetworkInterfaces()
                    .FirstOrDefault(candidate =>
                        Guid.TryParse(candidate.Id, out Guid candidateGuid) &&
                        candidateGuid == configuredGuid);

                if (adapter == null)
                {
                    if (wmiState != null)
                    {
                        ApplyWmiState(snapshot, wmiState);
                        return snapshot;
                    }

                    snapshot.ErrorMessage = "Configured adapter not found.";
                    return snapshot;
                }

                snapshot.Exists = true;
                snapshot.IsEnabled = wmiState?.IsEnabled;
                snapshot.OperationalStatus = adapter.OperationalStatus;
                snapshot.IsLinkUp = adapter.OperationalStatus == OperationalStatus.Up;
                snapshot.WindowsAdapterName = adapter.Name ?? string.Empty;
                snapshot.HardwareDescription = adapter.Description ?? string.Empty;
                snapshot.InterfaceType = FormatInterfaceType(adapter.NetworkInterfaceType);
                snapshot.LinkSpeed = adapter.Speed;
                snapshot.MacAddress = FormatMacAddress(adapter.GetPhysicalAddress());

                IPInterfaceProperties properties = adapter.GetIPProperties();
                IPv4InterfaceProperties ipv4Properties = properties.GetIPv4Properties();
                snapshot.InterfaceIndex = ipv4Properties?.Index;
                snapshot.IsDhcpEnabled = ipv4Properties?.IsDhcpEnabled;

                UnicastIPAddressInformation ipv4 = properties.UnicastAddresses
                    .Where(address => address.Address.AddressFamily == AddressFamily.InterNetwork)
                    .OrderByDescending(address => address.IsDnsEligible)
                    .FirstOrDefault();
                snapshot.IPv4Address = ipv4?.Address?.ToString() ?? string.Empty;
                snapshot.SubnetMask = ipv4?.IPv4Mask?.ToString() ?? string.Empty;

                snapshot.DefaultGateway = properties.GatewayAddresses
                    .Select(gateway => gateway.Address)
                    .FirstOrDefault(address =>
                        address.AddressFamily == AddressFamily.InterNetwork &&
                        !address.Equals(IPAddress.Any))
                    ?.ToString() ?? string.Empty;

                snapshot.IPv6Address = properties.UnicastAddresses
                    .Select(address => address.Address)
                    .Where(address => address.AddressFamily == AddressFamily.InterNetworkV6)
                    .OrderBy(address => address.IsIPv6LinkLocal)
                    .FirstOrDefault()
                    ?.ToString() ?? string.Empty;

                return snapshot;
            }
            catch (Exception ex) when (ex is NetworkInformationException ||
                                       ex is UnauthorizedAccessException ||
                                       ex is InvalidOperationException)
            {
                snapshot.ErrorMessage = "Adapter information could not be read: " + ex.Message;
                return snapshot;
            }
        }

        private static WmiAdapterState ReadWmiState(Guid interfaceGuid)
        {
            string guid = interfaceGuid.ToString("B").Replace("'", "''");
            using (var searcher = new ManagementObjectSearcher(
                "SELECT NetEnabled, NetConnectionID, Name, MACAddress, Speed, AdapterType, InterfaceIndex " +
                "FROM Win32_NetworkAdapter WHERE GUID = '" + guid + "'"))
            using (ManagementObjectCollection results = searcher.Get())
            {
                foreach (ManagementObject result in results)
                using (result)
                {
                    object enabled = result["NetEnabled"];
                    object speed = result["Speed"];
                    object interfaceIndex = result["InterfaceIndex"];
                    return new WmiAdapterState
                    {
                        IsEnabled = enabled == null ? (bool?)null : Convert.ToBoolean(enabled),
                        WindowsAdapterName = Convert.ToString(result["NetConnectionID"]) ?? string.Empty,
                        HardwareDescription = Convert.ToString(result["Name"]) ?? string.Empty,
                        MacAddress = Convert.ToString(result["MACAddress"]) ?? string.Empty,
                        LinkSpeed = speed == null ? 0 : Convert.ToInt64(speed),
                        InterfaceType = Convert.ToString(result["AdapterType"]) ?? string.Empty,
                        InterfaceIndex = interfaceIndex == null ? (int?)null : Convert.ToInt32(interfaceIndex)
                    };
                }
            }

            return null;
        }

        private static void ApplyWmiState(NetworkAdapterSnapshot snapshot, WmiAdapterState state)
        {
            snapshot.Exists = true;
            snapshot.IsEnabled = state.IsEnabled;
            snapshot.IsLinkUp = false;
            snapshot.WindowsAdapterName = state.WindowsAdapterName;
            snapshot.HardwareDescription = state.HardwareDescription;
            snapshot.MacAddress = state.MacAddress;
            snapshot.LinkSpeed = state.LinkSpeed;
            snapshot.InterfaceType = state.InterfaceType;
            snapshot.InterfaceIndex = state.InterfaceIndex;
        }

        private sealed class WmiAdapterState
        {
            public bool? IsEnabled { get; set; }
            public string WindowsAdapterName { get; set; }
            public string HardwareDescription { get; set; }
            public string MacAddress { get; set; }
            public long LinkSpeed { get; set; }
            public string InterfaceType { get; set; }
            public int? InterfaceIndex { get; set; }
        }

        private static string FormatMacAddress(PhysicalAddress address)
        {
            byte[] bytes = address?.GetAddressBytes();
            return bytes == null || bytes.Length == 0
                ? string.Empty
                : string.Join(":", bytes.Select(value => value.ToString("X2")));
        }

        private static string FormatInterfaceType(NetworkInterfaceType type) =>
            type.ToString().Replace("GigabitEthernet", "Gigabit Ethernet");

        private static NetworkAdapterOption CreateOption(NetworkInterface adapter)
        {
            if (!Guid.TryParse(adapter.Id, out Guid interfaceGuid)) return null;

            string name = (adapter.Name ?? string.Empty).Trim();
            string description = (adapter.Description ?? string.Empty).Trim();
            string displayText;

            if (string.IsNullOrWhiteSpace(description) ||
                name.Equals(description, StringComparison.CurrentCultureIgnoreCase))
            {
                displayText = string.IsNullOrWhiteSpace(name) ? interfaceGuid.ToString("D") : name;
            }
            else if (string.IsNullOrWhiteSpace(name))
            {
                displayText = description;
            }
            else
            {
                displayText = name + " — " + description;
            }

            return new NetworkAdapterOption(interfaceGuid.ToString("D"), displayText);
        }
    }
}
