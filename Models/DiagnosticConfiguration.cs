using System.Runtime.Serialization;

namespace PathSelect.Models
{
    [DataContract]
    public sealed class DiagnosticConfiguration
    {
        public const string DefaultInternetPingTarget = "1.1.1.1";
        public const string DefaultDnsLookupHost = "google.com";

        [DataMember(Order = 1)]
        public string InternetPingTarget { get; set; } = DefaultInternetPingTarget;

        [DataMember(Order = 2)]
        public string DnsLookupHost { get; set; } = DefaultDnsLookupHost;

        public DiagnosticConfiguration Copy() => new DiagnosticConfiguration
        {
            InternetPingTarget = InternetPingTarget,
            DnsLookupHost = DnsLookupHost
        };
    }
}
