using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security;
using System.Text;
using System.Xml;
using PathSelect.Configuration;
using PathSelect.Logging;
using PathSelect.Models;
using PathSelect.Utilities;

namespace PathSelect.Services
{
    public sealed class ConfigurationService
    {
        private readonly string _filePath;
        private readonly LoggingService _loggingService;
        private readonly DataContractJsonSerializer _serializer =
            new DataContractJsonSerializer(typeof(ApplicationConfiguration));

        public ConfigurationService(LoggingService loggingService, string filePath = null)
        {
            _loggingService = loggingService ?? throw new ArgumentNullException(nameof(loggingService));
            _filePath = filePath ?? ApplicationPaths.ConfigurationFile;
        }

        public string FilePath => _filePath;

        public ApplicationConfiguration LoadOrCreate()
        {
            if (!File.Exists(_filePath))
            {
                ApplicationConfiguration defaults = CreateDefault();
                SaveWithFriendlyError(defaults, "Configuration created.");
                return defaults;
            }

            try
            {
                using (var stream = new FileStream(_filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    var configuration = (ApplicationConfiguration)_serializer.ReadObject(stream);
                    Normalize(configuration);
                    _loggingService.Information("Configuration loaded.");
                    return configuration;
                }
            }
            catch (Exception ex) when (ex is SerializationException || ex is XmlException ||
                                       ex is IOException || ex is UnauthorizedAccessException ||
                                       ex is SecurityException ||
                                       ex is InvalidCastException || ex is NullReferenceException)
            {
                _loggingService.Error("Configuration could not be loaded: " + ex.Message);
                throw new ConfigurationException(
                    "PathSelect.json could not be loaded. The file may be malformed, incomplete, or inaccessible.",
                    ex);
            }
        }

        public ApplicationConfiguration RecreateDefaults()
        {
            ApplicationConfiguration defaults = CreateDefault();
            SaveWithFriendlyError(defaults, "Configuration recreated with default settings.");
            return defaults;
        }

        public void Save(ApplicationConfiguration configuration)
        {
            if (configuration == null) throw new ArgumentNullException(nameof(configuration));

            SaveWithFriendlyError(configuration, "Configuration saved.");
        }

        public static ApplicationConfiguration CreateDefault() => new ApplicationConfiguration();

        private void SaveCore(ApplicationConfiguration configuration)
        {
            string directory = Path.GetDirectoryName(_filePath);
            if (string.IsNullOrWhiteSpace(directory))
            {
                throw new IOException("The configuration directory could not be determined.");
            }

            Directory.CreateDirectory(directory);
            string temporaryPath = _filePath + "." + Guid.NewGuid().ToString("N") + ".tmp";

            try
            {
                using (var stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
                using (XmlDictionaryWriter writer = JsonReaderWriterFactory.CreateJsonWriter(
                    stream,
                    new UTF8Encoding(false),
                    false,
                    true,
                    "  "))
                {
                    _serializer.WriteObject(writer, configuration);
                    writer.Flush();
                    stream.Flush(true);
                }

                if (File.Exists(_filePath))
                {
                    File.Replace(temporaryPath, _filePath, null, true);
                }
                else
                {
                    File.Move(temporaryPath, _filePath);
                }
            }
            finally
            {
                try
                {
                    if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
                }
                catch
                {
                    // A stale temporary file does not invalidate the original configuration.
                }
            }
        }

        private void SaveWithFriendlyError(ApplicationConfiguration configuration, string successMessage)
        {
            try
            {
                SaveCore(configuration);
                _loggingService.Information(successMessage);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                                       ex is SecurityException || ex is SerializationException ||
                                       ex is XmlException)
            {
                _loggingService.Error("Configuration could not be written: " + ex.Message);
                throw new ConfigurationException(
                    "PathSelect.json could not be saved. Confirm that the application folder is writable and try again.",
                    ex);
            }
        }

        private static void Normalize(ApplicationConfiguration configuration)
        {
            if (configuration == null)
            {
                throw new SerializationException("The configuration document is empty.");
            }

            configuration.Paths = configuration.Paths ?? new PathsConfiguration();
            configuration.Paths.PathA = configuration.Paths.PathA ?? new PathConfiguration();
            configuration.Paths.PathB = configuration.Paths.PathB ?? new PathConfiguration();
            configuration.Diagnostics = configuration.Diagnostics ?? new DiagnosticConfiguration();
            configuration.Timeouts = configuration.Timeouts ?? new TimeoutConfiguration();
            configuration.Switching = configuration.Switching ?? new SwitchingConfiguration();
            configuration.Appearance = configuration.Appearance ?? new AppearanceConfiguration();

            Normalize(configuration.Paths.PathA);
            Normalize(configuration.Paths.PathB);

            configuration.Diagnostics.InternetPingTarget =
                configuration.Diagnostics.InternetPingTarget ?? string.Empty;
            configuration.Diagnostics.DnsLookupHost =
                configuration.Diagnostics.DnsLookupHost ?? string.Empty;
            if (string.IsNullOrWhiteSpace(configuration.Appearance.Theme))
                configuration.Appearance.Theme = AppearanceConfiguration.DefaultTheme;

            if (configuration.Switching.PreferredMetric <= 0 ||
                configuration.Switching.SecondaryMetric <= 0 ||
                configuration.Switching.PreferredMetric >= configuration.Switching.SecondaryMetric)
            {
                configuration.Switching.PreferredMetric = SwitchingConfiguration.DefaultPreferredMetric;
                configuration.Switching.SecondaryMetric = SwitchingConfiguration.DefaultSecondaryMetric;
            }

            if (configuration.Switching.LastSelectedMethod != SwitchingConfiguration.AdapterControlMethod &&
                configuration.Switching.LastSelectedMethod != SwitchingConfiguration.PriorityRoutingMethod)
            {
                configuration.Switching.LastSelectedMethod = SwitchingConfiguration.AdapterControlMethod;
            }

            if (configuration.Switching.LastSelectedPath != SwitchingConfiguration.PathASelection &&
                configuration.Switching.LastSelectedPath != SwitchingConfiguration.PathBSelection)
            {
                configuration.Switching.LastSelectedPath = SwitchingConfiguration.PathASelection;
            }
        }

        private static void Normalize(PathConfiguration path)
        {
            path.DisplayName = path.DisplayName ?? string.Empty;
            path.AdapterGuid = path.AdapterGuid ?? string.Empty;
            path.GatewayOverride = path.GatewayOverride ?? string.Empty;
        }
    }
}
