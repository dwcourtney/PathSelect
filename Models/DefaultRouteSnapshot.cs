namespace PathSelect.Models
{
    public sealed class DefaultRouteSnapshot
    {
        public DefaultRouteSnapshot(int interfaceIndex, uint routeMetric, uint interfaceMetric)
        {
            InterfaceIndex = interfaceIndex;
            RouteMetric = routeMetric;
            InterfaceMetric = interfaceMetric;
            EffectiveMetric = (ulong)routeMetric + interfaceMetric;
        }

        public int InterfaceIndex { get; }
        public uint RouteMetric { get; }
        public uint InterfaceMetric { get; }
        public ulong EffectiveMetric { get; }
    }
}
