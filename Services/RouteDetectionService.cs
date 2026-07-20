using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using PathSelect.Models;

namespace PathSelect.Services
{
    public sealed class RouteDetectionService
    {
        private readonly InterfaceMetricService _interfaceMetricService;

        public RouteDetectionService(InterfaceMetricService interfaceMetricService)
        {
            _interfaceMetricService = interfaceMetricService ?? throw new ArgumentNullException(nameof(interfaceMetricService));
        }

        public NetworkAdapterSnapshot DetectCurrentPath(
            NetworkAdapterSnapshot pathA,
            NetworkAdapterSnapshot pathB)
        {
            IReadOnlyList<DefaultRouteSnapshot> routes = GetDefaultRoutes();
            if (routes.Count == 0) return null;

            ulong lowestMetric = routes.Min(route => route.EffectiveMetric);
            int[] activeIndexes = routes
                .Where(route => route.EffectiveMetric == lowestMetric)
                .Select(route => route.InterfaceIndex)
                .Distinct()
                .ToArray();

            if (activeIndexes.Length != 1) return null;

            int activeIndex = activeIndexes[0];
            bool pathAMatches = IsUsableMatch(pathA, activeIndex);
            bool pathBMatches = IsUsableMatch(pathB, activeIndex);
            return pathAMatches == pathBMatches ? null : pathAMatches ? pathA : pathB;
        }

        public IReadOnlyList<DefaultRouteSnapshot> GetDefaultRoutes()
        {
            var routes = new List<DefaultRouteSnapshot>();
            var scope = new ManagementScope(@"\\.\root\StandardCimv2");
            scope.Connect();
            var query = new ObjectQuery(
                "SELECT InterfaceIndex, RouteMetric FROM MSFT_NetRoute " +
                "WHERE AddressFamily = 2 AND DestinationPrefix = '0.0.0.0/0'");
            using (var searcher = new ManagementObjectSearcher(scope, query))
            using (ManagementObjectCollection results = searcher.Get())
            {
                foreach (ManagementObject result in results)
                using (result)
                {
                    int interfaceIndex = Convert.ToInt32(result["InterfaceIndex"]);
                    uint routeMetric = Convert.ToUInt32(result["RouteMetric"]);
                    InterfaceMetricState metric = _interfaceMetricService.GetMetric(interfaceIndex);
                    routes.Add(new DefaultRouteSnapshot(interfaceIndex, routeMetric, metric.Metric));
                }
            }

            return routes;
        }

        private static bool IsUsableMatch(NetworkAdapterSnapshot snapshot, int interfaceIndex) =>
            snapshot != null && snapshot.Exists && snapshot.IsEnabled != false &&
            snapshot.IsLinkUp && snapshot.InterfaceIndex == interfaceIndex;

    }
}
