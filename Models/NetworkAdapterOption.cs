namespace PathSelect.Models
{
    public sealed class NetworkAdapterOption
    {
        public NetworkAdapterOption(string interfaceGuid, string displayText)
        {
            InterfaceGuid = interfaceGuid;
            DisplayText = displayText;
        }

        public string InterfaceGuid { get; }
        public string DisplayText { get; }

        public override string ToString() => DisplayText;
    }
}
