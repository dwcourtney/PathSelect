using System;
using System.Management;
using PathSelect.Models;

namespace PathSelect.Services
{
    public sealed class InterfaceMetricService
    {
        private const string NamespacePath = @"\\.\root\StandardCimv2";

        public InterfaceMetricState GetMetric(int interfaceIndex)
        {
            using (ManagementObject ipInterface = FindInterface(interfaceIndex))
            {
                bool automatic = Convert.ToByte(ipInterface["AutomaticMetric"]) != 0;
                uint metric = Convert.ToUInt32(ipInterface["InterfaceMetric"]);
                return new InterfaceMetricState(interfaceIndex, automatic, metric);
            }
        }

        public void SetAutomaticMetric(int interfaceIndex)
        {
            SetMetric(interfaceIndex, true, null);
        }

        public void SetManualMetric(int interfaceIndex, uint metric)
        {
            if (metric == 0 || metric > 9999) throw new ArgumentOutOfRangeException(nameof(metric));
            SetMetric(interfaceIndex, false, metric);
        }

        public void RestoreMetric(InterfaceMetricState state)
        {
            if (state == null) return;
            if (state.IsAutomatic) SetAutomaticMetric(state.InterfaceIndex);
            else SetManualMetric(state.InterfaceIndex, state.Metric);
        }

        private static void SetMetric(int interfaceIndex, bool automatic, uint? metric)
        {
            using (ManagementObject ipInterface = FindInterface(interfaceIndex))
            {
                ipInterface["AutomaticMetric"] = automatic ? (byte)1 : (byte)0;
                if (metric.HasValue) ipInterface["InterfaceMetric"] = metric.Value;
                ipInterface.Put();
                ipInterface.Get();

                bool actualAutomatic = Convert.ToByte(ipInterface["AutomaticMetric"]) != 0;
                uint actualMetric = Convert.ToUInt32(ipInterface["InterfaceMetric"]);
                if (actualAutomatic != automatic || (!automatic && actualMetric != metric.Value))
                {
                    throw new InvalidOperationException("Windows did not retain the requested IPv4 interface metric setting.");
                }
            }
        }

        private static ManagementObject FindInterface(int interfaceIndex)
        {
            var scope = new ManagementScope(NamespacePath);
            scope.Connect();
            var query = new ObjectQuery(
                "SELECT * FROM MSFT_NetIPInterface WHERE AddressFamily = 2 AND InterfaceIndex = " + interfaceIndex);
            using (var searcher = new ManagementObjectSearcher(scope, query))
            using (ManagementObjectCollection results = searcher.Get())
            {
                foreach (ManagementObject result in results)
                {
                    return result;
                }
            }

            throw new InvalidOperationException("Windows did not provide IPv4 metric settings for interface " + interfaceIndex + ".");
        }
    }
}
