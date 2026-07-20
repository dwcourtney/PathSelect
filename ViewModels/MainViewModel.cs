using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using PathSelect.Configuration;
using PathSelect.Logging;
using PathSelect.Models;
using PathSelect.Services;

namespace PathSelect.ViewModels
{
    public sealed class MainViewModel : ViewModelBase
    {
        private readonly NetworkAdapterService _networkAdapterService;
        private readonly RouteDetectionService _routeDetectionService;
        private readonly SwitchingService _switchingService;
        private readonly InterfaceMetricService _interfaceMetricService;
        private readonly ConfigurationService _configurationService;
        private readonly LoggingService _loggingService;
        private readonly Action<string> _reportStatus;
        private readonly Action<string, string, bool> _showMessage;
        private readonly RelayCommand _usePathACommand;
        private readonly RelayCommand _usePathBCommand;
        private bool _isSwitching;
        private ApplicationConfiguration _configuration;
        private string _currentPathValue = "Unknown";
        private string _currentPathDetail = "No configured adapter owns the active default route.";
        private string _connectionStatusValue = "Unknown";
        private string _connectionStatusDetail = "Refresh to read the current Windows network state.";
        private string _pathATitle;
        private string _pathAStatus;
        private string _pathADetails;
        private string _pathBTitle;
        private string _pathBStatus;
        private string _pathBDetails;
        private string _currentPathLabel = "Current Path";
        private string _switchingMethodStatus = "Adapter Control";
        private string _metricStatus = "Metrics unavailable";
        private string _secondaryPathLabel = "Standby Path";
        private string _secondaryPathValue = "Unknown";
        private string _networkStatusValue = "Unknown";
        private string _pathAActionText = "Use Path A";
        private string _pathBActionText = "Use Path B";
        private bool _isPathASelected;
        private bool _isPathBSelected;
        private bool _isPathAPreferred;
        private bool _isPathBPreferred;

        public MainViewModel(
            NetworkAdapterService networkAdapterService,
            RouteDetectionService routeDetectionService,
            SwitchingService switchingService,
            InterfaceMetricService interfaceMetricService,
            ConfigurationService configurationService,
            LoggingService loggingService,
            Action<string> reportStatus,
            Action<string, string, bool> showMessage)
        {
            _networkAdapterService = networkAdapterService ?? throw new ArgumentNullException(nameof(networkAdapterService));
            _routeDetectionService = routeDetectionService ?? throw new ArgumentNullException(nameof(routeDetectionService));
            _switchingService = switchingService ?? throw new ArgumentNullException(nameof(switchingService));
            _interfaceMetricService = interfaceMetricService ?? throw new ArgumentNullException(nameof(interfaceMetricService));
            _configurationService = configurationService ?? throw new ArgumentNullException(nameof(configurationService));
            _loggingService = loggingService ?? throw new ArgumentNullException(nameof(loggingService));
            _reportStatus = reportStatus ?? throw new ArgumentNullException(nameof(reportStatus));
            _showMessage = showMessage ?? throw new ArgumentNullException(nameof(showMessage));
            RefreshCommand = new RelayCommand(Refresh, () => !IsSwitching);
            _usePathACommand = new RelayCommand(() => BeginSwitch(true));
            _usePathBCommand = new RelayCommand(() => BeginSwitch(false));
        }

        public string CurrentPathValue { get => _currentPathValue; private set => SetProperty(ref _currentPathValue, value); }
        public string CurrentPathDetail { get => _currentPathDetail; private set => SetProperty(ref _currentPathDetail, value); }
        public string ConnectionStatusValue { get => _connectionStatusValue; private set => SetProperty(ref _connectionStatusValue, value); }
        public string ConnectionStatusDetail { get => _connectionStatusDetail; private set => SetProperty(ref _connectionStatusDetail, value); }
        public string PathATitle { get => _pathATitle; private set => SetProperty(ref _pathATitle, value); }
        public string PathAStatus { get => _pathAStatus; private set => SetProperty(ref _pathAStatus, value); }
        public string PathADetails { get => _pathADetails; private set => SetProperty(ref _pathADetails, value); }
        public string PathBTitle { get => _pathBTitle; private set => SetProperty(ref _pathBTitle, value); }
        public string PathBStatus { get => _pathBStatus; private set => SetProperty(ref _pathBStatus, value); }
        public string PathBDetails { get => _pathBDetails; private set => SetProperty(ref _pathBDetails, value); }
        public string CurrentPathLabel { get => _currentPathLabel; private set => SetProperty(ref _currentPathLabel, value); }
        public string SwitchingMethodStatus { get => _switchingMethodStatus; private set => SetProperty(ref _switchingMethodStatus, value); }
        public string MetricStatus { get => _metricStatus; private set => SetProperty(ref _metricStatus, value); }
        public string SecondaryPathLabel { get => _secondaryPathLabel; private set => SetProperty(ref _secondaryPathLabel, value); }
        public string SecondaryPathValue { get => _secondaryPathValue; private set => SetProperty(ref _secondaryPathValue, value); }
        public string NetworkStatusValue { get => _networkStatusValue; private set => SetProperty(ref _networkStatusValue, value); }
        public string PathAActionText { get => _pathAActionText; private set => SetProperty(ref _pathAActionText, value); }
        public string PathBActionText { get => _pathBActionText; private set => SetProperty(ref _pathBActionText, value); }
        public bool IsPathASelected
        {
            get => _isPathASelected;
            private set
            {
                if (!SetProperty(ref _isPathASelected, value)) return;
                UpdatePathActionText();
                OnPropertyChanged(nameof(IsPathAButtonEnabled));
                OnPropertyChanged(nameof(IsPathACardSelected));
                OnPropertyChanged(nameof(PathACardStateText));
            }
        }
        public bool IsPathBSelected
        {
            get => _isPathBSelected;
            private set
            {
                if (!SetProperty(ref _isPathBSelected, value)) return;
                UpdatePathActionText();
                OnPropertyChanged(nameof(IsPathBButtonEnabled));
                OnPropertyChanged(nameof(IsPathBCardSelected));
                OnPropertyChanged(nameof(PathBCardStateText));
            }
        }
        public bool IsAdapterControlSelected
        {
            get => _configuration?.Switching.LastSelectedMethod != SwitchingConfiguration.PriorityRoutingMethod;
            set { if (value) BeginSwitchingMethodTransition(SwitchingConfiguration.AdapterControlMethod); }
        }
        public bool IsPriorityRoutingSelected
        {
            get => _configuration?.Switching.LastSelectedMethod == SwitchingConfiguration.PriorityRoutingMethod;
            set { if (value) BeginSwitchingMethodTransition(SwitchingConfiguration.PriorityRoutingMethod); }
        }
        public bool IsSwitching
        {
            get => _isSwitching;
            private set
            {
                if (!SetProperty(ref _isSwitching, value)) return;
                ((RelayCommand)RefreshCommand).RaiseCanExecuteChanged();
                OnPropertyChanged(nameof(IsPathAButtonEnabled));
                OnPropertyChanged(nameof(IsPathBButtonEnabled));
                OnPropertyChanged(nameof(IsNotSwitching));
            }
        }
        public bool IsNotSwitching => !IsSwitching;
        public bool IsPathAButtonEnabled => !IsSwitching &&
            !(IsPriorityRoutingSelected ? _isPathAPreferred : IsPathASelected);
        public bool IsPathBButtonEnabled => !IsSwitching &&
            !(IsPriorityRoutingSelected ? _isPathBPreferred : IsPathBSelected);
        public bool IsPathACardSelected => IsPriorityRoutingSelected ? _isPathAPreferred : IsPathASelected;
        public bool IsPathBCardSelected => IsPriorityRoutingSelected ? _isPathBPreferred : IsPathBSelected;
        public string PathACardStateText => IsPriorityRoutingSelected
            ? IsPathACardSelected ? "★ PRIMARY" : "SECONDARY"
            : IsPathACardSelected ? "● ACTIVE" : "○ DISABLED";
        public string PathBCardStateText => IsPriorityRoutingSelected
            ? IsPathBCardSelected ? "★ PRIMARY" : "SECONDARY"
            : IsPathBCardSelected ? "● ACTIVE" : "○ DISABLED";
        public ICommand RefreshCommand { get; }
        public ICommand UsePathACommand => _usePathACommand;
        public ICommand UsePathBCommand => _usePathBCommand;

        public void ApplyConfiguration(ApplicationConfiguration configuration)
        {
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            SetPreferredPathState(
                configuration.Switching.LastSelectedPath != SwitchingConfiguration.PathBSelection);
            PathATitle = GetTitle(configuration.Paths.PathA, "Path A");
            PathBTitle = GetTitle(configuration.Paths.PathB, "Path B");
            OnPropertyChanged(nameof(IsAdapterControlSelected));
            OnPropertyChanged(nameof(IsPriorityRoutingSelected));
            UpdateMethodPresentation();
            Refresh();
        }

        public void Refresh()
        {
            RefreshCore(true);
        }

        private void RefreshCore(bool reportStatus)
        {
            if (_configuration == null) return;

            _loggingService.Information("Network discovery refresh started.");
            if (reportStatus) _reportStatus("Refreshing network state...");

            try
            {
                NetworkAdapterSnapshot pathA = Discover(_configuration.Paths.PathA, "Path A");
                NetworkAdapterSnapshot pathB = Discover(_configuration.Paths.PathB, "Path B");
                ApplyMetricState(pathA);
                ApplyMetricState(pathB);

                ApplySnapshot(pathA, out string pathAStatus, out string pathADetails);
                ApplySnapshot(pathB, out string pathBStatus, out string pathBDetails);
                PathAStatus = pathAStatus;
                PathADetails = pathADetails;
                PathBStatus = pathBStatus;
                PathBDetails = pathBDetails;

                NetworkAdapterSnapshot current = null;
                try
                {
                    current = _routeDetectionService.DetectCurrentPath(pathA, pathB);
                }
                catch (Exception ex) when (ex is InvalidOperationException ||
                                           ex is System.ComponentModel.Win32Exception)
                {
                    _loggingService.Warning("Current path could not be determined: " + ex.Message);
                }

                ApplyCurrentPath(current, pathA, pathB);
                ApplyPreferredPathState(pathA, pathB);
                ApplySelectionState(current, pathA, pathB);
                _loggingService.Information("Network discovery refresh completed.");
                if (reportStatus) _reportStatus("Network state refreshed");
            }
            catch (Exception ex)
            {
                CurrentPathValue = "Unknown";
                CurrentPathDetail = "Windows network information could not be read.";
                ConnectionStatusValue = "Unavailable";
                ConnectionStatusDetail = ex.Message;
                SecondaryPathValue = "Unknown";
                NetworkStatusValue = "Network state unavailable";
                _loggingService.Error("Network discovery refresh failed: " + ex.Message);
                if (reportStatus) _reportStatus("Network state could not be refreshed");
            }
        }

        private async void BeginSwitch(bool usePathA)
        {
            if (IsSwitching || _configuration == null) return;

            PathConfiguration target = usePathA ? _configuration.Paths.PathA : _configuration.Paths.PathB;
            PathConfiguration previous = usePathA ? _configuration.Paths.PathB : _configuration.Paths.PathA;
            string targetName = usePathA ? PathATitle : PathBTitle;
            string previousName = usePathA ? PathBTitle : PathATitle;

            if (DeterminePreferredPathA() == usePathA)
            {
                RefreshCore(false);
                string role = IsPriorityRoutingSelected ? "preferred" : "active";
                _reportStatus(targetName + " is already the " + role + " path");
                _loggingService.Information(
                    "No-op path request: " + targetName + " is already the " + role + " path.");
                return;
            }

            IsSwitching = true;
            _reportStatus("Switching to " + targetName + "...");

            try
            {
                var progress = new Progress<string>(_reportStatus);
                SwitchOperationResult result;
                if (IsPriorityRoutingSelected)
                {
                    result = await Task.Run(() => _switchingService.PrioritizeAsync(
                        target.AdapterGuid, targetName, previous.AdapterGuid, previousName,
                        _configuration.Switching.PreferredMetric,
                        _configuration.Switching.SecondaryMetric,
                        _configuration.Timeouts.AdapterSeconds, progress));
                }
                else
                {
                    result = await Task.Run(() => _switchingService.SwitchAdapterControlAsync(
                        target.AdapterGuid, targetName, previous.AdapterGuid, previousName,
                        _configuration.Timeouts.AdapterSeconds, progress));
                }

                _configuration.Switching.LastSelectedPath = usePathA
                    ? SwitchingConfiguration.PathASelection
                    : SwitchingConfiguration.PathBSelection;
                SetPreferredPathState(usePathA);
                _configurationService.Save(_configuration);
                RefreshCore(false);
                _reportStatus("Switch to " + targetName + " complete");
                if (result.HasWarning) _showMessage("PathSelect Routing Warning", result.Warning, true);
            }
            catch (SwitchingException ex)
            {
                RefreshCore(false);
                _reportStatus("Switch to " + targetName + " failed");
                _showMessage("PathSelect Switch Failed", ex.Message, false);
            }
            catch (Exception ex)
            {
                RefreshCore(false);
                _loggingService.Error("Unexpected switching failure: " + ex.Message);
                _reportStatus("Switch to " + targetName + " failed");
                _showMessage(
                    "PathSelect Switch Failed",
                    "An unexpected error prevented the network path from being switched. " + ex.Message,
                    false);
            }
            finally
            {
                IsSwitching = false;
            }
        }

        private NetworkAdapterSnapshot Discover(PathConfiguration path, string fallbackName)
        {
            string displayName = GetTitle(path, fallbackName);
            NetworkAdapterSnapshot snapshot = _networkAdapterService.Discover(path.AdapterGuid);

            if (!snapshot.IsConfigured)
            {
                _loggingService.Warning(displayName + ": configuration GUID not found.");
            }
            else if (!snapshot.Exists)
            {
                _loggingService.Warning(displayName + ": configured adapter missing (" + path.AdapterGuid + ").");
            }
            else
            {
                _loggingService.Information(displayName + ": adapter discovered (" + path.AdapterGuid + ").");
            }

            return snapshot;
        }

        private async void BeginSwitchingMethodTransition(string method)
        {
            if (_configuration == null || IsSwitching ||
                _configuration.Switching.LastSelectedMethod == method) return;

            string previous = _configuration.Switching.LastSelectedMethod;
            bool usePathA = DeterminePreferredPathA();
            string targetName = usePathA ? PathATitle : PathBTitle;
            string secondaryName = usePathA ? PathBTitle : PathATitle;
            PathConfiguration target = usePathA ? _configuration.Paths.PathA : _configuration.Paths.PathB;
            PathConfiguration secondary = usePathA ? _configuration.Paths.PathB : _configuration.Paths.PathA;
            bool priority = method == SwitchingConfiguration.PriorityRoutingMethod;
            IsSwitching = true;
            _reportStatus("Switching to " + (priority ? "Priority Routing" : "Adapter Control") + "...");
            _loggingService.Information("Switching method change requested: " +
                (priority ? "Priority Routing" : "Adapter Control") + ".");

            try
            {
                var progress = new Progress<string>(_reportStatus);
                SwitchOperationResult result;
                if (priority)
                {
                    result = await Task.Run(() => _switchingService.PrioritizeAsync(
                        target.AdapterGuid, targetName, secondary.AdapterGuid, secondaryName,
                        _configuration.Switching.PreferredMetric,
                        _configuration.Switching.SecondaryMetric,
                        _configuration.Timeouts.AdapterSeconds, progress));
                }
                else
                {
                    _reportStatus("Using " + targetName + " as the active path...");
                    result = await Task.Run(() => _switchingService.SwitchAdapterControlAsync(
                        target.AdapterGuid, targetName, secondary.AdapterGuid, secondaryName,
                        _configuration.Timeouts.AdapterSeconds, progress));
                }

                _configuration.Switching.LastSelectedMethod = method;
                _configuration.Switching.LastSelectedPath = usePathA
                    ? SwitchingConfiguration.PathASelection
                    : SwitchingConfiguration.PathBSelection;
                SetPreferredPathState(usePathA);
                _configurationService.Save(_configuration);
                OnPropertyChanged(nameof(IsAdapterControlSelected));
                OnPropertyChanged(nameof(IsPriorityRoutingSelected));
                UpdateMethodPresentation();
                RefreshCore(false);
                _reportStatus(priority ? "Priority Routing enabled" : "Adapter Control enabled");
                _loggingService.Information("Switching method changed to " + SwitchingMethodStatus +
                    ". Selected path: " + targetName + ".");
                if (result.HasWarning) _showMessage("PathSelect Routing Warning", result.Warning, true);
            }
            catch (Exception ex)
            {
                _configuration.Switching.LastSelectedMethod = previous;
                OnPropertyChanged(nameof(IsAdapterControlSelected));
                OnPropertyChanged(nameof(IsPriorityRoutingSelected));
                RefreshCore(false);
                _reportStatus("Switching method change failed");
                _loggingService.Error("Switching method change failed: " + ex.Message);
                _showMessage("PathSelect Method Change Failed", ex.Message, false);
            }
            finally
            {
                IsSwitching = false;
            }
        }

        private void UpdateMethodPresentation()
        {
            bool priority = IsPriorityRoutingSelected;
            SwitchingMethodStatus = priority ? "Priority Routing" : "Adapter Control";
            CurrentPathLabel = priority ? "Preferred Path" : "Current Path";
            SecondaryPathLabel = priority ? "Secondary Path" : "Standby Path";
            UpdatePathActionText();
            OnPropertyChanged(nameof(IsPathAButtonEnabled));
            OnPropertyChanged(nameof(IsPathBButtonEnabled));
            OnPropertyChanged(nameof(IsPathACardSelected));
            OnPropertyChanged(nameof(IsPathBCardSelected));
            OnPropertyChanged(nameof(PathACardStateText));
            OnPropertyChanged(nameof(PathBCardStateText));
        }

        private void UpdatePathActionText()
        {
            if (IsPriorityRoutingSelected)
            {
                PathAActionText = "Prioritize " + PathATitle;
                PathBActionText = "Prioritize " + PathBTitle;
                return;
            }

            PathAActionText = (IsPathASelected ? "Using " : "Use ") + PathATitle;
            PathBActionText = (IsPathBSelected ? "Using " : "Use ") + PathBTitle;
        }

        private bool DeterminePreferredPathA()
        {
            if (_configuration == null) return true;

            try
            {
                NetworkAdapterSnapshot pathA = Discover(_configuration.Paths.PathA, "Path A");
                NetworkAdapterSnapshot pathB = Discover(_configuration.Paths.PathB, "Path B");
                return DeterminePreferredPathA(pathA, pathB);
            }
            catch (Exception ex)
            {
                _loggingService.Warning("Preferred route could not be read: " + ex.Message);
            }

            return _configuration.Switching.LastSelectedPath != SwitchingConfiguration.PathBSelection;
        }

        private bool DeterminePreferredPathA(
            NetworkAdapterSnapshot pathA,
            NetworkAdapterSnapshot pathB)
        {
            try
            {
                IReadOnlyList<DefaultRouteSnapshot> routes = _routeDetectionService.GetDefaultRoutes();
                ulong? pathAMetric = GetLowestEffectiveMetric(routes, pathA);
                ulong? pathBMetric = GetLowestEffectiveMetric(routes, pathB);

                if (pathAMetric.HasValue && pathBMetric.HasValue && pathAMetric.Value != pathBMetric.Value)
                    return pathAMetric.Value < pathBMetric.Value;
                if (pathAMetric.HasValue != pathBMetric.HasValue) return pathAMetric.HasValue;
            }
            catch (Exception ex)
            {
                _loggingService.Warning("Preferred route could not be read: " + ex.Message);
            }

            return _configuration.Switching.LastSelectedPath != SwitchingConfiguration.PathBSelection;
        }

        private void ApplyPreferredPathState(
            NetworkAdapterSnapshot pathA,
            NetworkAdapterSnapshot pathB)
        {
            if (!IsPriorityRoutingSelected) return;

            SetPreferredPathState(DeterminePreferredPathA(pathA, pathB));
        }

        private void SetPreferredPathState(bool pathAPreferred)
        {
            if (_isPathAPreferred != pathAPreferred)
            {
                _isPathAPreferred = pathAPreferred;
                OnPropertyChanged(nameof(IsPathAButtonEnabled));
                OnPropertyChanged(nameof(IsPathACardSelected));
                OnPropertyChanged(nameof(PathACardStateText));
            }

            bool pathBPreferred = !pathAPreferred;
            if (_isPathBPreferred != pathBPreferred)
            {
                _isPathBPreferred = pathBPreferred;
                OnPropertyChanged(nameof(IsPathBButtonEnabled));
                OnPropertyChanged(nameof(IsPathBCardSelected));
                OnPropertyChanged(nameof(PathBCardStateText));
            }
        }

        private static ulong? GetLowestEffectiveMetric(
            IEnumerable<DefaultRouteSnapshot> routes,
            NetworkAdapterSnapshot snapshot)
        {
            if (snapshot == null || snapshot.IsEnabled == false || !snapshot.InterfaceIndex.HasValue)
                return null;

            DefaultRouteSnapshot route = routes
                .Where(item => item.InterfaceIndex == snapshot.InterfaceIndex.Value)
                .OrderBy(item => item.EffectiveMetric)
                .FirstOrDefault();
            return route?.EffectiveMetric;
        }

        private void ApplyMetricState(NetworkAdapterSnapshot snapshot)
        {
            if (!snapshot.Exists || !snapshot.InterfaceIndex.HasValue || snapshot.IsEnabled == false) return;
            try
            {
                InterfaceMetricState metric = _interfaceMetricService.GetMetric(snapshot.InterfaceIndex.Value);
                snapshot.UsesAutomaticMetric = metric.IsAutomatic;
                snapshot.InterfaceMetric = metric.Metric;
                DefaultRouteSnapshot route = _routeDetectionService.GetDefaultRoutes()
                    .Where(item => item.InterfaceIndex == snapshot.InterfaceIndex.Value)
                    .OrderBy(item => item.EffectiveMetric)
                    .FirstOrDefault();
                if (route != null)
                {
                    snapshot.DefaultRouteMetric = route.RouteMetric;
                    snapshot.EffectiveDefaultRouteMetric = route.EffectiveMetric;
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException ||
                                       ex is System.ComponentModel.Win32Exception)
            {
                _loggingService.Warning("Metric information could not be read: " + ex.Message);
            }
        }

        private void ApplySelectionState(
            NetworkAdapterSnapshot current,
            NetworkAdapterSnapshot pathA,
            NetworkAdapterSnapshot pathB)
        {
            IsPathASelected = ReferenceEquals(current, pathA);
            IsPathBSelected = ReferenceEquals(current, pathB);
            SecondaryPathValue = IsPathASelected ? PathBTitle : IsPathBSelected ? PathATitle : "Unknown";

            if (IsPriorityRoutingSelected)
            {
                NetworkStatusValue = pathA.IsEnabled == true && pathA.IsLinkUp &&
                    pathB.IsEnabled == true && pathB.IsLinkUp
                    ? "Both configured paths are online"
                    : PathATitle + ": " + FormatAdapterState(pathA) +
                      "  •  " + PathBTitle + ": " + FormatAdapterState(pathB);
                MetricStatus = PathATitle + ": " + FormatMetric(pathA) +
                    "  •  " + PathBTitle + ": " + FormatMetric(pathB);
            }
            else
            {
                NetworkStatusValue = current == null ? "No active configured path" : GetStatus(current);
                MetricStatus = "Automatic metric — " + PathATitle + ": " + FormatMetric(pathA) +
                    ", " + PathBTitle + ": " + FormatMetric(pathB);
            }
        }

        private void ApplyCurrentPath(
            NetworkAdapterSnapshot current,
            NetworkAdapterSnapshot pathA,
            NetworkAdapterSnapshot pathB)
        {
            if (current == null)
            {
                CurrentPathValue = "Unknown";
                CurrentPathDetail = "No configured adapter clearly owns the active default route.";
                ConnectionStatusValue = "No active configured path";
                ConnectionStatusDetail = BuildCombinedStatus(pathA, pathB);
                return;
            }

            bool isPathA = ReferenceEquals(current, pathA);
            string name = isPathA ? PathATitle : PathBTitle;
            CurrentPathValue = name;
            CurrentPathDetail = "Active IPv4 default route";
            ConnectionStatusValue = GetStatus(current);
            ConnectionStatusDetail = BuildConnectionChecks(current);
        }

        private static void ApplySnapshot(
            NetworkAdapterSnapshot snapshot,
            out string status,
            out string details)
        {
            status = GetStatus(snapshot);
            if (!snapshot.Exists)
            {
                details = snapshot.ErrorMessage;
                return;
            }

            var lines = new List<string>
            {
                "Enabled: " + FormatEnabled(snapshot.IsEnabled),
                "Link: " + (snapshot.IsLinkUp ? "Up" : "Down"),
                "IPv4 Address: " + ValueOrUnavailable(snapshot.IPv4Address),
                "Subnet Mask: " + ValueOrUnavailable(snapshot.SubnetMask),
                "Default Gateway: " + ValueOrUnavailable(snapshot.DefaultGateway),
                "Link Speed: " + FormatSpeed(snapshot.LinkSpeed),
                "Windows Name: " + ValueOrUnavailable(snapshot.WindowsAdapterName),
                "Hardware: " + ValueOrUnavailable(snapshot.HardwareDescription)
            };

            if (!string.IsNullOrWhiteSpace(snapshot.MacAddress)) lines.Add("MAC Address: " + snapshot.MacAddress);
            if (!string.IsNullOrWhiteSpace(snapshot.IPv6Address)) lines.Add("IPv6 Address: " + snapshot.IPv6Address);
            if (!string.IsNullOrWhiteSpace(snapshot.InterfaceType)) lines.Add("Interface Type: " + snapshot.InterfaceType);
            lines.Add("Metric: " + FormatMetric(snapshot));
            if (!string.IsNullOrWhiteSpace(snapshot.ErrorMessage)) lines.Add(snapshot.ErrorMessage);
            details = string.Join(Environment.NewLine, lines);
        }

        private static string BuildCombinedStatus(NetworkAdapterSnapshot pathA, NetworkAdapterSnapshot pathB) =>
            "Path A: " + GetStatus(pathA) + "  •  Path B: " + GetStatus(pathB);

        private static string BuildConnectionChecks(NetworkAdapterSnapshot snapshot)
        {
            var checks = new List<string>
            {
                snapshot.HasIPv4Address ? "IPv4 Assigned" : "No IPv4 Address",
                snapshot.HasDefaultGateway ? "Default Gateway Present" : "No Default Gateway"
            };
            return string.Join("  •  ", checks);
        }

        private static string GetStatus(NetworkAdapterSnapshot snapshot)
        {
            if (!snapshot.IsConfigured) return "Not configured";
            if (!snapshot.Exists) return string.IsNullOrWhiteSpace(snapshot.ErrorMessage)
                ? "Configured adapter not found"
                : snapshot.ErrorMessage;
            if (snapshot.IsEnabled == false) return "Adapter Disabled";
            if (!snapshot.IsLinkUp) return "No Cable Connected";
            if (!snapshot.HasIPv4Address) return "Link Up — No IPv4 Address";
            if (!snapshot.HasDefaultGateway) return "Link Up — No Default Gateway";
            return "Adapter Enabled — Link Up";
        }

        private static string GetTitle(PathConfiguration path, string fallbackTitle) =>
            string.IsNullOrWhiteSpace(path.DisplayName) ? fallbackTitle : path.DisplayName;

        private static string FormatEnabled(bool? enabled) =>
            enabled == true ? "Yes" : enabled == false ? "No" : "Unavailable";

        private static string ValueOrUnavailable(string value) =>
            string.IsNullOrWhiteSpace(value) ? "Unavailable" : value;

        private static string FormatSpeed(long bitsPerSecond)
        {
            if (bitsPerSecond <= 0) return "Unavailable";
            double megabits = bitsPerSecond / 1000000d;
            return megabits >= 1000
                ? (megabits / 1000d).ToString("0.##", CultureInfo.InvariantCulture) + " Gbps"
                : megabits.ToString("0.##", CultureInfo.InvariantCulture) + " Mbps";
        }

        private static string FormatMetric(NetworkAdapterSnapshot snapshot)
        {
            if (snapshot.IsEnabled == false) return "Unavailable while disabled";
            if (!snapshot.InterfaceMetric.HasValue) return "Unavailable";
            string value = snapshot.UsesAutomaticMetric == true
                ? "Automatic (" + snapshot.InterfaceMetric.Value + ")"
                : snapshot.InterfaceMetric.Value.ToString(CultureInfo.InvariantCulture);
            if (snapshot.DefaultRouteMetric.HasValue && snapshot.EffectiveDefaultRouteMetric.HasValue)
            {
                value += " + route " + snapshot.DefaultRouteMetric.Value +
                    " = " + snapshot.EffectiveDefaultRouteMetric.Value;
            }
            return value;
        }

        private static string FormatAdapterState(NetworkAdapterSnapshot snapshot)
        {
            if (!snapshot.Exists) return "Missing";
            if (snapshot.IsEnabled == false) return "Disabled";
            return snapshot.IsLinkUp ? "Enabled, Link Up" : "Enabled, Link Down";
        }
    }
}
