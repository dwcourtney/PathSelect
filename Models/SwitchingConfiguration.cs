using System.Runtime.Serialization;

namespace PathSelect.Models
{
    [DataContract]
    public sealed class SwitchingConfiguration
    {
        public const int DefaultPreferredMetric = 10;
        public const int DefaultSecondaryMetric = 20;
        public const string AdapterControlMethod = "AdapterControl";
        public const string PriorityRoutingMethod = "PriorityRouting";
        public const string PathASelection = "PathA";
        public const string PathBSelection = "PathB";

        [DataMember(Order = 1)]
        public int PreferredMetric { get; set; } = DefaultPreferredMetric;

        [DataMember(Order = 2)]
        public int SecondaryMetric { get; set; } = DefaultSecondaryMetric;

        [DataMember(Order = 3)]
        public string LastSelectedMethod { get; set; } = AdapterControlMethod;

        [DataMember(Order = 4)]
        public string LastSelectedPath { get; set; } = PathASelection;

        public SwitchingConfiguration Copy() => new SwitchingConfiguration
        {
            PreferredMetric = PreferredMetric,
            SecondaryMetric = SecondaryMetric,
            LastSelectedMethod = LastSelectedMethod,
            LastSelectedPath = LastSelectedPath
        };
    }
}
