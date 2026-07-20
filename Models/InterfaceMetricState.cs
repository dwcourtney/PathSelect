namespace PathSelect.Models
{
    public sealed class InterfaceMetricState
    {
        public InterfaceMetricState(int interfaceIndex, bool automatic, uint metric)
        {
            InterfaceIndex = interfaceIndex;
            IsAutomatic = automatic;
            Metric = metric;
        }

        public int InterfaceIndex { get; }
        public bool IsAutomatic { get; }
        public uint Metric { get; }
    }
}
