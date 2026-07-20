using System.Runtime.Serialization;

namespace PathSelect.Models
{
    [DataContract]
    public sealed class TimeoutConfiguration
    {
        public const int DefaultAdapterSeconds = 15;

        [DataMember(Order = 1)]
        public int AdapterSeconds { get; set; } = DefaultAdapterSeconds;

        public TimeoutConfiguration Copy() => new TimeoutConfiguration
        {
            AdapterSeconds = AdapterSeconds
        };
    }
}
