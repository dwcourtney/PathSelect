using PathSelect.Models;
using System.Runtime.Serialization;

namespace PathSelect.Configuration
{
    [DataContract]
    public sealed class ApplicationConfiguration
    {
        [DataMember(Order = 1)]
        public PathsConfiguration Paths { get; set; } = new PathsConfiguration();

        [DataMember(Order = 2)]
        public DiagnosticConfiguration Diagnostics { get; set; } = new DiagnosticConfiguration();

        [DataMember(Order = 3)]
        public TimeoutConfiguration Timeouts { get; set; } = new TimeoutConfiguration();

        [DataMember(Order = 4)]
        public SwitchingConfiguration Switching { get; set; } = new SwitchingConfiguration();

        [DataMember(Order = 5)]
        public AppearanceConfiguration Appearance { get; set; } = new AppearanceConfiguration();

        [DataMember(Order = 6)]
        public bool EnableLogging { get; set; }

        public ApplicationConfiguration Copy() => new ApplicationConfiguration
        {
            Paths = Paths.Copy(),
            Diagnostics = Diagnostics.Copy(),
            Timeouts = Timeouts.Copy(),
            Switching = Switching.Copy(),
            Appearance = Appearance.Copy(),
            EnableLogging = EnableLogging
        };
    }
}
