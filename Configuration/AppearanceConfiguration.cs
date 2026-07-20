using System.Runtime.Serialization;

namespace PathSelect.Configuration
{
    [DataContract]
    public sealed class AppearanceConfiguration
    {
        public const string DefaultTheme = "Default";

        [DataMember(Order = 1)]
        public string Theme { get; set; } = DefaultTheme;

        public AppearanceConfiguration Copy() => new AppearanceConfiguration { Theme = Theme };
    }
}
