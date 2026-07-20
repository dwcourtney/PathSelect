using System.Runtime.Serialization;

namespace PathSelect.Models
{
    [DataContract]
    public sealed class PathConfiguration
    {
        [DataMember(Order = 1)]
        public string DisplayName { get; set; } = string.Empty;

        [DataMember(Order = 2)]
        public string AdapterGuid { get; set; } = string.Empty;

        [DataMember(Order = 3)]
        public string GatewayOverride { get; set; } = string.Empty;

        public PathConfiguration Copy() => new PathConfiguration
        {
            DisplayName = DisplayName,
            AdapterGuid = AdapterGuid,
            GatewayOverride = GatewayOverride
        };
    }
}
