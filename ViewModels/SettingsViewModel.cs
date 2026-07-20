using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Windows.Input;
using PathSelect.Configuration;
using PathSelect.Logging;
using PathSelect.Models;
using PathSelect.Services;

namespace PathSelect.ViewModels
{
    public sealed class SettingsViewModel : ViewModelBase
    {
        private const int MinimumTimeoutSeconds = 1;
        private const int MaximumTimeoutSeconds = 300;
        private static readonly Regex HostNamePattern = new Regex(
            @"^(?=.{1,253}$)(?:[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?\.)*[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?$",
            RegexOptions.Compiled);

        private readonly ConfigurationService _configurationService;
        private readonly NetworkAdapterService _networkAdapterService;
        private readonly LoggingService _loggingService;
        private readonly ThemeManager _themeManager;
        private readonly Action<ApplicationConfiguration> _saved;
        private readonly Func<bool> _confirmDiscard;
        private bool _loading;
        private bool _hasUnsavedChanges;
        private string _pathADisplayName;
        private NetworkAdapterOption _selectedPathAAdapter;
        private string _pathAGatewayOverride;
        private string _pathBDisplayName;
        private NetworkAdapterOption _selectedPathBAdapter;
        private string _pathBGatewayOverride;
        private string _internetPingTarget;
        private string _dnsLookupHost;
        private string _adapterTimeoutText;
        private string _preferredMetricText;
        private string _secondaryMetricText;
        private ThemeOption _selectedTheme;
        private bool _enableLogging;
        private string _originalTheme;
        private string _lastSelectedMethod;
        private string _lastSelectedPath;
        private string _validationMessage;
        private bool _pathAConfiguredAdapterMissing;
        private bool _pathBConfiguredAdapterMissing;

        public SettingsViewModel(
            ConfigurationService configurationService,
            NetworkAdapterService networkAdapterService,
            LoggingService loggingService,
            ThemeManager themeManager,
            Action<ApplicationConfiguration> saved,
            Action cancelled,
            Func<bool> confirmDiscard)
        {
            _configurationService = configurationService;
            _networkAdapterService = networkAdapterService;
            _loggingService = loggingService;
            _themeManager = themeManager;
            _saved = saved;
            _confirmDiscard = confirmDiscard;
            Cancelled = cancelled;
            SaveCommand = new RelayCommand(Save);
            CancelCommand = new RelayCommand(Cancel);
            Themes = new ObservableCollection<ThemeOption>(_themeManager.GetAvailableThemes());
        }

        private Action Cancelled { get; }
        public ObservableCollection<NetworkAdapterOption> Adapters { get; } =
            new ObservableCollection<NetworkAdapterOption>();
        public ObservableCollection<ThemeOption> Themes { get; }

        public string PathADisplayName { get => _pathADisplayName; set => SetEditable(ref _pathADisplayName, value); }
        public NetworkAdapterOption SelectedPathAAdapter
        {
            get => _selectedPathAAdapter;
            set
            {
                if (!SetEditable(ref _selectedPathAAdapter, value)) return;
                OnPropertyChanged(nameof(IsPathAAdapterSelected));
            }
        }
        public string PathAGatewayOverride { get => _pathAGatewayOverride; set => SetEditable(ref _pathAGatewayOverride, value); }
        public string PathBDisplayName { get => _pathBDisplayName; set => SetEditable(ref _pathBDisplayName, value); }
        public NetworkAdapterOption SelectedPathBAdapter
        {
            get => _selectedPathBAdapter;
            set
            {
                if (!SetEditable(ref _selectedPathBAdapter, value)) return;
                OnPropertyChanged(nameof(IsPathBAdapterSelected));
            }
        }
        public string PathBGatewayOverride { get => _pathBGatewayOverride; set => SetEditable(ref _pathBGatewayOverride, value); }
        public string InternetPingTarget { get => _internetPingTarget; set => SetEditable(ref _internetPingTarget, value); }
        public string DnsLookupHost { get => _dnsLookupHost; set => SetEditable(ref _dnsLookupHost, value); }
        public string AdapterTimeoutText { get => _adapterTimeoutText; set => SetEditable(ref _adapterTimeoutText, value); }
        public string PreferredMetricText { get => _preferredMetricText; set => SetEditable(ref _preferredMetricText, value); }
        public string SecondaryMetricText { get => _secondaryMetricText; set => SetEditable(ref _secondaryMetricText, value); }
        public bool EnableLogging { get => _enableLogging; set => SetEditable(ref _enableLogging, value); }
        public ThemeOption SelectedTheme
        {
            get => _selectedTheme;
            set
            {
                if (!SetEditable(ref _selectedTheme, value) || _loading || value == null || !value.IsValid) return;
                _themeManager.Apply(value);
            }
        }
        public string ValidationMessage { get => _validationMessage; private set => SetProperty(ref _validationMessage, value); }
        public bool HasUnsavedChanges { get => _hasUnsavedChanges; private set => SetProperty(ref _hasUnsavedChanges, value); }
        public bool IsPathAAdapterSelected => SelectedPathAAdapter != null;
        public bool IsPathBAdapterSelected => SelectedPathBAdapter != null;
        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }

        public void BeginEdit(ApplicationConfiguration configuration)
        {
            _loading = true;
            ValidationMessage = string.Empty;
            Adapters.Clear();
            Themes.Clear();
            foreach (ThemeOption theme in _themeManager.GetAvailableThemes()) Themes.Add(theme);

            try
            {
                foreach (NetworkAdapterOption adapter in _networkAdapterService.GetInstalledAdapters())
                {
                    Adapters.Add(adapter);
                }
            }
            catch (Exception ex)
            {
                ValidationMessage = "Installed network adapters could not be listed: " + ex.Message;
                _loggingService.Error("Adapter enumeration failed while opening Settings: " + ex.Message);
            }

            PathADisplayName = configuration.Paths.PathA.DisplayName;
            PathAGatewayOverride = configuration.Paths.PathA.GatewayOverride;
            PathBDisplayName = configuration.Paths.PathB.DisplayName;
            PathBGatewayOverride = configuration.Paths.PathB.GatewayOverride;
            InternetPingTarget = configuration.Diagnostics.InternetPingTarget;
            DnsLookupHost = configuration.Diagnostics.DnsLookupHost;
            AdapterTimeoutText = configuration.Timeouts.AdapterSeconds.ToString(CultureInfo.InvariantCulture);
            PreferredMetricText = configuration.Switching.PreferredMetric.ToString(CultureInfo.InvariantCulture);
            SecondaryMetricText = configuration.Switching.SecondaryMetric.ToString(CultureInfo.InvariantCulture);
            EnableLogging = configuration.EnableLogging;
            _originalTheme = configuration.Appearance.Theme;
            ThemeOption configuredTheme = Themes.FirstOrDefault(theme =>
                theme.IsValid && theme.Matches(configuration.Appearance.Theme));
            SelectedTheme = configuredTheme ?? Themes.First(theme => theme.IsValid);
            if (configuredTheme == null)
            {
                _themeManager.Apply(SelectedTheme);
                _originalTheme = AppearanceConfiguration.DefaultTheme;
                configuration.Appearance.Theme = AppearanceConfiguration.DefaultTheme;
            }
            _lastSelectedMethod = configuration.Switching.LastSelectedMethod;
            _lastSelectedPath = configuration.Switching.LastSelectedPath;
            SelectedPathAAdapter = FindConfiguredAdapter(
                configuration.Paths.PathA,
                "Path A",
                out _pathAConfiguredAdapterMissing);
            SelectedPathBAdapter = FindConfiguredAdapter(
                configuration.Paths.PathB,
                "Path B",
                out _pathBConfiguredAdapterMissing);

            string missingAdapterMessage = GetMissingAdapterMessage(configuration);
            if (!string.IsNullOrEmpty(missingAdapterMessage)) ValidationMessage = missingAdapterMessage;

            HasUnsavedChanges = false;
            _loading = false;
        }

        private void Save()
        {
            if (!TryBuildConfiguration(out ApplicationConfiguration configuration, out string validationMessage))
            {
                ValidationMessage = validationMessage;
                _loggingService.Warning("Configuration validation failed: " + validationMessage);
                return;
            }

            bool previousLoggingState = _loggingService.IsEnabled;
            try
            {
                _loggingService.IsEnabled = configuration.EnableLogging;
                _configurationService.Save(configuration);
                HasUnsavedChanges = false;
                ValidationMessage = string.Empty;
                _saved(configuration);
            }
            catch (ConfigurationException ex)
            {
                _loggingService.IsEnabled = previousLoggingState;
                ValidationMessage = ex.Message;
            }
        }

        private void Cancel()
        {
            if (HasUnsavedChanges && !_confirmDiscard()) return;
            _themeManager.ApplyOrDefault(_originalTheme);
            HasUnsavedChanges = false;
            ValidationMessage = string.Empty;
            Cancelled();
        }

        private bool TryBuildConfiguration(
            out ApplicationConfiguration configuration,
            out string validationMessage)
        {
            configuration = null;
            validationMessage = Validate();
            if (!string.IsNullOrEmpty(validationMessage)) return false;

            int timeoutSeconds = int.Parse(AdapterTimeoutText, CultureInfo.InvariantCulture);
            int preferredMetric = int.Parse(PreferredMetricText, CultureInfo.InvariantCulture);
            int secondaryMetric = int.Parse(SecondaryMetricText, CultureInfo.InvariantCulture);
            configuration = new ApplicationConfiguration
            {
                Paths = new PathsConfiguration
                {
                    PathA = new PathConfiguration
                    {
                        DisplayName = PathADisplayName.Trim(),
                        AdapterGuid = SelectedPathAAdapter.InterfaceGuid,
                        GatewayOverride = PathAGatewayOverride.Trim()
                    },
                    PathB = new PathConfiguration
                    {
                        DisplayName = PathBDisplayName.Trim(),
                        AdapterGuid = SelectedPathBAdapter.InterfaceGuid,
                        GatewayOverride = PathBGatewayOverride.Trim()
                    }
                },
                Diagnostics = new DiagnosticConfiguration
                {
                    InternetPingTarget = InternetPingTarget.Trim(),
                    DnsLookupHost = DnsLookupHost.Trim()
                },
                Timeouts = new TimeoutConfiguration { AdapterSeconds = timeoutSeconds },
                Switching = new SwitchingConfiguration
                {
                    PreferredMetric = preferredMetric,
                    SecondaryMetric = secondaryMetric,
                    LastSelectedMethod = _lastSelectedMethod,
                    LastSelectedPath = _lastSelectedPath
                },
                Appearance = new AppearanceConfiguration { Theme = SelectedTheme.ConfigurationName },
                EnableLogging = EnableLogging
            };
            return true;
        }

        private string Validate()
        {
            if (SelectedPathAAdapter == null) return "Select an installed adapter for Path A.";
            if (string.IsNullOrWhiteSpace(PathADisplayName)) return "Enter a display name for Path A.";
            if (SelectedPathBAdapter == null) return "Select an installed adapter for Path B.";
            if (string.IsNullOrWhiteSpace(PathBDisplayName)) return "Enter a display name for Path B.";
            if (SelectedPathAAdapter.InterfaceGuid.Equals(
                SelectedPathBAdapter.InterfaceGuid,
                StringComparison.OrdinalIgnoreCase))
            {
                return "Path A and Path B must use different adapters.";
            }

            if (!IsOptionalIpAddress(PathAGatewayOverride)) return "Path A gateway override must be a valid IP address or left empty.";
            if (!IsOptionalIpAddress(PathBGatewayOverride)) return "Path B gateway override must be a valid IP address or left empty.";

            if (!IPAddress.TryParse((InternetPingTarget ?? string.Empty).Trim(), out _))
            {
                return "Internet ping target must be a valid IP address.";
            }

            if (!IsValidHostName(DnsLookupHost)) return "Enter a valid DNS lookup host.";

            if (!int.TryParse(AdapterTimeoutText, NumberStyles.None, CultureInfo.InvariantCulture, out int timeout) ||
                timeout < MinimumTimeoutSeconds || timeout > MaximumTimeoutSeconds)
            {
                return "Adapter timeout must be a whole number from 1 to 300 seconds.";
            }

            if (!int.TryParse(PreferredMetricText, NumberStyles.None, CultureInfo.InvariantCulture, out int preferredMetric) ||
                preferredMetric < 1 || preferredMetric > 9999)
            {
                return "Preferred metric must be a whole number from 1 to 9999.";
            }

            if (!int.TryParse(SecondaryMetricText, NumberStyles.None, CultureInfo.InvariantCulture, out int secondaryMetric) ||
                secondaryMetric < 1 || secondaryMetric > 9999)
            {
                return "Secondary metric must be a whole number from 1 to 9999.";
            }

            if (preferredMetric >= secondaryMetric)
            {
                return "Preferred metric must be lower than secondary metric.";
            }

            if (SelectedTheme == null || !SelectedTheme.IsValid || !Themes.Contains(SelectedTheme))
                return "Select an available theme.";

            return string.Empty;
        }

        private NetworkAdapterOption FindAdapter(string interfaceGuid) =>
            Adapters.FirstOrDefault(adapter => adapter.InterfaceGuid.Equals(
                interfaceGuid ?? string.Empty,
                StringComparison.OrdinalIgnoreCase));

        private NetworkAdapterOption FindConfiguredAdapter(
            PathConfiguration path,
            string fallbackName,
            out bool isMissing)
        {
            NetworkAdapterOption adapter = FindAdapter(path.AdapterGuid);
            isMissing = adapter == null && !string.IsNullOrWhiteSpace(path.AdapterGuid);
            if (!isMissing) return adapter;

            string name = string.IsNullOrWhiteSpace(path.DisplayName) ? fallbackName : path.DisplayName;
            var placeholder = new NetworkAdapterOption(
                path.AdapterGuid,
                name + " — configured adapter currently unavailable");
            Adapters.Add(placeholder);
            return placeholder;
        }

        private static bool IsOptionalIpAddress(string value) =>
            string.IsNullOrWhiteSpace(value) || IPAddress.TryParse(value.Trim(), out _);

        private static bool IsValidHostName(string value)
        {
            string host = (value ?? string.Empty).Trim();
            return !string.IsNullOrEmpty(host) && HostNamePattern.IsMatch(host);
        }

        private string GetMissingAdapterMessage(ApplicationConfiguration configuration)
        {
            if (_pathAConfiguredAdapterMissing)
            {
                return "The configured Path A adapter is currently unavailable. Its existing configuration will be preserved unless another adapter is selected.";
            }

            if (_pathBConfiguredAdapterMissing)
            {
                return "The configured Path B adapter is currently unavailable. Its existing configuration will be preserved unless another adapter is selected.";
            }

            return ValidationMessage;
        }

        private bool SetEditable<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (!SetProperty(ref field, value, propertyName)) return false;
            if (!_loading) HasUnsavedChanges = true;
            return true;
        }
    }
}
