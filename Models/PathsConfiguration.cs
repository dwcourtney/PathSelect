using System.Runtime.Serialization;

namespace PathSelect.Models
{
    [DataContract]
    public sealed class PathsConfiguration
    {
        [DataMember(Order = 1)]
        public PathConfiguration PathA { get; set; } = new PathConfiguration();

        [DataMember(Order = 2)]
        public PathConfiguration PathB { get; set; } = new PathConfiguration();

        public PathsConfiguration Copy() => new PathsConfiguration
        {
            PathA = PathA.Copy(),
            PathB = PathB.Copy()
        };
    }
}
