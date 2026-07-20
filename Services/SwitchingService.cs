using System;
using System.Diagnostics;
using System.Management;
using System.Linq;
using System.Net.NetworkInformation;
using System.Security.Principal;
using System.Threading.Tasks;
using PathSelect.Logging;
using PathSelect.Models;

namespace PathSelect.Services
{
    public sealed class SwitchingService
    {
        private readonly NetworkAdapterService _networkAdapterService;
        private readonly LoggingService _loggingService;
        private readonly InterfaceMetricService _interfaceMetricService;
        private readonly RouteDetectionService _routeDetectionService;

        public SwitchingService(
            NetworkAdapterService networkAdapterService,
            LoggingService loggingService,
            InterfaceMetricService interfaceMetricService,
            RouteDetectionService routeDetectionService)
        {
            _networkAdapterService = networkAdapterService ?? throw new ArgumentNullException(nameof(networkAdapterService));
            _loggingService = loggingService ?? throw new ArgumentNullException(nameof(loggingService));
            _interfaceMetricService = interfaceMetricService ?? throw new ArgumentNullException(nameof(interfaceMetricService));
            _routeDetectionService = routeDetectionService ?? throw new ArgumentNullException(nameof(routeDetectionService));
        }

        public bool IsAdministrator()
        {
            using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
            {
                return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
            }
        }

        public async Task<SwitchOperationResult> SwitchAdapterControlAsync(
            string targetGuid,
            string targetName,
            string previousGuid,
            string previousName,
            int timeoutSeconds,
            IProgress<string> progress)
        {
            var stopwatch = Stopwatch.StartNew();
            bool destinationReady = false;
            _loggingService.Information("Switch requested. Target path: " + targetName + ".");

            try
            {
                if (!IsAdministrator())
                {
                    throw new SwitchingException(
                        "Administrator privileges are required to enable or disable network adapters. " +
                        "Close PathSelect, run it as administrator, and try again.");
                }

                if (!Guid.TryParse(targetGuid, out Guid targetInterfaceGuid))
                {
                    throw new SwitchingException(targetName + " does not have a valid configured adapter GUID.");
                }

                if (!Guid.TryParse(previousGuid, out Guid previousInterfaceGuid))
                {
                    throw new SwitchingException(previousName + " does not have a valid configured adapter GUID.");
                }

                if (targetInterfaceGuid == previousInterfaceGuid)
                {
                    throw new SwitchingException("Both paths are configured to use the same adapter.");
                }

                int effectiveTimeout = Math.Max(1, timeoutSeconds);
                TimeSpan timeout = TimeSpan.FromSeconds(effectiveTimeout);
                NetworkAdapterSnapshot target = _networkAdapterService.Discover(targetGuid);
                EnsureAdapterExists(target, targetName);

                if (target.IsEnabled != true)
                {
                    Report(progress, "Enabling " + targetName + " adapter...");
                    _loggingService.Information("Enable requested for " + targetName + " (" + targetGuid + ").");
                    SetAdapterEnabled(targetInterfaceGuid, true);
                }
                else
                {
                    _loggingService.Information(targetName + " adapter is already enabled.");
                }

                Report(progress, "Waiting for adapter to become enabled...");
                target = await WaitForAsync(
                    targetGuid,
                    snapshot => snapshot.IsEnabled == true,
                    timeout,
                    targetName + " did not become enabled within " + effectiveTimeout + " seconds.")
                    .ConfigureAwait(false);
                _loggingService.Information(targetName + " adapter enabled.");

                Report(progress, "Waiting for link...");
                target = await WaitForAsync(
                    targetGuid,
                    snapshot => snapshot.IsLinkUp,
                    timeout,
                    "No link was detected for " + targetName + " within " + effectiveTimeout +
                    " seconds. Check the cable or network connection.")
                    .ConfigureAwait(false);
                _loggingService.Information("Link detected for " + targetName + ".");

                if (target.IsDhcpEnabled == true)
                {
                    Report(progress, "Waiting for IPv4 assignment...");
                    target = await WaitForAsync(
                        targetGuid,
                        snapshot => snapshot.HasIPv4Address,
                        timeout,
                        targetName + " did not receive an IPv4 address within " + effectiveTimeout + " seconds.")
                        .ConfigureAwait(false);
                    _loggingService.Information("IPv4 assigned for " + targetName + ": " + target.IPv4Address + ".");
                }
                else
                {
                    _loggingService.Information(targetName + " does not require a DHCP IPv4 wait.");
                }

                Report(progress, "Refreshing destination adapter information...");
                target = _networkAdapterService.Discover(targetGuid);
                EnsureDestinationReady(target, targetName);
                EnsureInterfaceIndex(target, targetName);
                _interfaceMetricService.SetAutomaticMetric(target.InterfaceIndex.Value);
                _loggingService.Information("Automatic metric restored for " + targetName + ".");
                destinationReady = true;

                NetworkAdapterSnapshot previous = _networkAdapterService.Discover(previousGuid);
                if (!previous.Exists)
                {
                    _loggingService.Warning(previousName + " adapter was not found; there is no previous adapter to disable.");
                }
                else if (previous.IsEnabled == false)
                {
                    _loggingService.Information(previousName + " adapter is already disabled.");
                }
                else
                {
                    EnsureInterfaceIndex(previous, previousName);
                    _interfaceMetricService.SetAutomaticMetric(previous.InterfaceIndex.Value);
                    _loggingService.Information("Automatic metric restored for " + previousName + ".");
                    Report(progress, "Disabling " + previousName + " adapter...");
                    _loggingService.Information("Disable requested for " + previousName + " (" + previousGuid + ").");
                    SetAdapterEnabled(previousInterfaceGuid, false);
                    await WaitForAsync(
                        previousGuid,
                        snapshot => snapshot.IsEnabled == false,
                        timeout,
                        previousName + " did not become disabled within " + effectiveTimeout + " seconds.")
                        .ConfigureAwait(false);
                    _loggingService.Information("Previous adapter disabled: " + previousName + ".");
                }

                Report(progress, "Refresh complete.");
                stopwatch.Stop();
                _loggingService.Information(
                    "Switch completed. Target path: " + targetName + ". Elapsed time: " +
                    stopwatch.Elapsed.TotalSeconds.ToString("0.0") + " seconds.");
                return new SwitchOperationResult();
            }
            catch (SwitchingException ex)
            {
                stopwatch.Stop();
                string safety = destinationReady
                    ? " The destination adapter remains online; the previous adapter may also still be enabled."
                    : " The previous adapter was not disabled.";
                _loggingService.Error(
                    "Switch failed. Target path: " + targetName + ". Elapsed time: " +
                    stopwatch.Elapsed.TotalSeconds.ToString("0.0") + " seconds. " + ex.Message);
                throw new SwitchingException(ex.Message + safety, ex);
            }
            catch (Exception ex) when (ex is ManagementException ||
                                       ex is UnauthorizedAccessException ||
                                       ex is InvalidOperationException)
            {
                stopwatch.Stop();
                string safety = destinationReady
                    ? "The destination adapter remains online; the previous adapter may also still be enabled."
                    : "The previous adapter was not disabled.";
                _loggingService.Error(
                    "Switch failed. Target path: " + targetName + ". Elapsed time: " +
                    stopwatch.Elapsed.TotalSeconds.ToString("0.0") + " seconds. " + ex.Message);
                throw new SwitchingException(
                    "Windows could not change the network adapter state. " + ex.Message + " " + safety,
                    ex);
            }
        }

        public async Task<SwitchOperationResult> PrioritizeAsync(
            string preferredGuid,
            string preferredName,
            string secondaryGuid,
            string secondaryName,
            int preferredMetric,
            int secondaryMetric,
            int timeoutSeconds,
            IProgress<string> progress)
        {
            var stopwatch = Stopwatch.StartNew();
            InterfaceMetricState originalPreferred = null;
            InterfaceMetricState originalSecondary = null;
            bool metricsChanged = false;
            _loggingService.Information("Priority routing requested. Preferred path: " + preferredName + ".");

            try
            {
                if (!IsAdministrator()) throw new SwitchingException("Administrator privileges are required to change interface metrics.");
                if (!Guid.TryParse(preferredGuid, out _) || !Guid.TryParse(secondaryGuid, out _))
                    throw new SwitchingException("Both paths must have valid configured adapter GUIDs.");
                if (preferredGuid.Equals(secondaryGuid, StringComparison.OrdinalIgnoreCase))
                    throw new SwitchingException("Both paths are configured to use the same adapter.");
                if (preferredMetric <= 0 || secondaryMetric <= preferredMetric)
                    throw new SwitchingException("Preferred metric must be positive and lower than secondary metric.");

                TimeSpan timeout = TimeSpan.FromSeconds(Math.Max(1, timeoutSeconds));
                NetworkAdapterSnapshot preferred = await EnsureOnlineAsync(
                    preferredGuid, preferredName, timeout, progress).ConfigureAwait(false);
                NetworkAdapterSnapshot secondary = await EnsureOnlineAsync(
                    secondaryGuid, secondaryName, timeout, progress).ConfigureAwait(false);
                EnsureInterfaceIndex(preferred, preferredName);
                EnsureInterfaceIndex(secondary, secondaryName);

                originalPreferred = _interfaceMetricService.GetMetric(preferred.InterfaceIndex.Value);
                originalSecondary = _interfaceMetricService.GetMetric(secondary.InterfaceIndex.Value);

                Report(progress, "Applying priority metrics...");
                _interfaceMetricService.SetManualMetric(secondary.InterfaceIndex.Value, (uint)secondaryMetric);
                _loggingService.Information(
                    "Manual interface metric applied to " + secondaryName + ": " + secondaryMetric + ".");
                metricsChanged = true;
                _interfaceMetricService.SetManualMetric(preferred.InterfaceIndex.Value, (uint)preferredMetric);
                _loggingService.Information(
                    "Manual interface metric applied to " + preferredName + ": " + preferredMetric + ".");

                InterfaceMetricState verifiedPreferred = _interfaceMetricService.GetMetric(preferred.InterfaceIndex.Value);
                InterfaceMetricState verifiedSecondary = _interfaceMetricService.GetMetric(secondary.InterfaceIndex.Value);
                if (verifiedPreferred.IsAutomatic || verifiedSecondary.IsAutomatic ||
                    verifiedPreferred.Metric != preferredMetric || verifiedSecondary.Metric != secondaryMetric)
                {
                    throw new SwitchingException("Windows did not retain the requested interface metrics.");
                }

                string warning = GetRouteConflictWarning(
                    preferred.InterfaceIndex.Value,
                    secondary.InterfaceIndex.Value,
                    preferredName);
                stopwatch.Stop();
                _loggingService.Information(
                    "Priority routing completed. Preferred path: " + preferredName +
                    ". Metrics: " + preferredMetric + "/" + secondaryMetric +
                    ". Elapsed time: " + stopwatch.Elapsed.TotalSeconds.ToString("0.0") + " seconds.");
                if (!string.IsNullOrEmpty(warning)) _loggingService.Warning(warning);
                Report(progress, "Refresh complete.");
                return new SwitchOperationResult(warning);
            }
            catch (Exception ex) when (ex is SwitchingException || ex is ManagementException ||
                                       ex is UnauthorizedAccessException || ex is InvalidOperationException ||
                                       ex is System.ComponentModel.Win32Exception)
            {
                if (metricsChanged)
                {
                    try
                    {
                        _interfaceMetricService.RestoreMetric(originalSecondary);
                        _interfaceMetricService.RestoreMetric(originalPreferred);
                    }
                    catch (Exception rollbackException)
                    {
                        _loggingService.Error("Metric rollback failed: " + rollbackException.Message);
                    }
                }

                stopwatch.Stop();
                _loggingService.Error("Priority routing failed. Elapsed time: " +
                    stopwatch.Elapsed.TotalSeconds.ToString("0.0") + " seconds. " + ex.Message);
                if (ex is SwitchingException switchingException) throw switchingException;
                throw new SwitchingException("Windows could not apply priority routing. " + ex.Message, ex);
            }
        }

        private async Task<NetworkAdapterSnapshot> EnsureOnlineAsync(
            string adapterGuid,
            string name,
            TimeSpan timeout,
            IProgress<string> progress)
        {
            NetworkAdapterSnapshot snapshot = _networkAdapterService.Discover(adapterGuid);
            EnsureAdapterExists(snapshot, name);
            if (snapshot.IsEnabled != true)
            {
                Report(progress, "Enabling " + name + " adapter...");
                _loggingService.Information("Enable requested for " + name + " (" + adapterGuid + ").");
                SetAdapterEnabled(Guid.Parse(adapterGuid), true);
            }

            snapshot = await WaitForAsync(adapterGuid, item => item.IsEnabled == true, timeout,
                name + " did not become enabled within the configured timeout.").ConfigureAwait(false);
            Report(progress, "Waiting for " + name + " link...");
            snapshot = await WaitForAsync(adapterGuid, item => item.IsLinkUp, timeout,
                "No link was detected for " + name + ".").ConfigureAwait(false);
            if (snapshot.IsDhcpEnabled == true)
            {
                Report(progress, "Waiting for " + name + " IPv4 assignment...");
                snapshot = await WaitForAsync(adapterGuid, item => item.HasIPv4Address, timeout,
                    name + " did not receive an IPv4 address.").ConfigureAwait(false);
            }
            return snapshot;
        }

        private string GetRouteConflictWarning(int preferredIndex, int secondaryIndex, string preferredName)
        {
            var routes = _routeDetectionService.GetDefaultRoutes();
            DefaultRouteSnapshot preferredRoute = routes
                .Where(route => route.InterfaceIndex == preferredIndex)
                .OrderBy(route => route.EffectiveMetric)
                .FirstOrDefault();
            if (preferredRoute == null)
                return preferredName + " has no usable IPv4 default route, so it cannot become the preferred route.";

            DefaultRouteSnapshot competitor = routes
                .Where(route => route.InterfaceIndex != preferredIndex)
                .OrderBy(route => route.EffectiveMetric)
                .FirstOrDefault();
            if (competitor == null || competitor.EffectiveMetric > preferredRoute.EffectiveMetric) return string.Empty;
            string comparison = competitor.EffectiveMetric == preferredRoute.EffectiveMetric ? "the same" : "a lower";
            if (competitor.InterfaceIndex == secondaryIndex)
                return "The secondary path still has " + comparison +
                    " effective route metric because Windows also adds each default route's metric offset.";

            string name = GetInterfaceName(competitor.InterfaceIndex);
            return "Another active adapter (" + name + ") has " + comparison +
                " effective default-route metric, so the selected path is not uniquely preferred. PathSelect did not modify it.";
        }

        private static string GetInterfaceName(int interfaceIndex)
        {
            foreach (NetworkInterface adapter in NetworkInterface.GetAllNetworkInterfaces())
            {
                try
                {
                    if (adapter.GetIPProperties().GetIPv4Properties()?.Index == interfaceIndex)
                        return string.IsNullOrWhiteSpace(adapter.Name) ? "interface " + interfaceIndex : adapter.Name;
                }
                catch (NetworkInformationException) { }
            }
            return "interface " + interfaceIndex;
        }

        private static void EnsureInterfaceIndex(NetworkAdapterSnapshot snapshot, string name)
        {
            if (!snapshot.InterfaceIndex.HasValue)
                throw new SwitchingException("Windows did not provide an IPv4 interface index for " + name + ".");
        }

        private async Task<NetworkAdapterSnapshot> WaitForAsync(
            string adapterGuid,
            Func<NetworkAdapterSnapshot, bool> condition,
            TimeSpan timeout,
            string timeoutMessage)
        {
            var stopwatch = Stopwatch.StartNew();
            NetworkAdapterSnapshot snapshot;

            do
            {
                snapshot = _networkAdapterService.Discover(adapterGuid);
                if (condition(snapshot)) return snapshot;
                await Task.Delay(500).ConfigureAwait(false);
            }
            while (stopwatch.Elapsed < timeout);

            throw new SwitchingException(timeoutMessage);
        }

        private static void EnsureAdapterExists(NetworkAdapterSnapshot snapshot, string name)
        {
            if (!snapshot.IsConfigured)
            {
                throw new SwitchingException(name + " does not have a configured adapter.");
            }

            if (!snapshot.Exists)
            {
                throw new SwitchingException(name + ": configured adapter not found.");
            }
        }

        private static void EnsureDestinationReady(NetworkAdapterSnapshot snapshot, string name)
        {
            EnsureAdapterExists(snapshot, name);
            if (snapshot.IsEnabled != true) throw new SwitchingException(name + " is not enabled.");
            if (!snapshot.IsLinkUp) throw new SwitchingException(name + " lost its network link before the switch completed.");
            if (snapshot.IsDhcpEnabled == true && !snapshot.HasIPv4Address)
            {
                throw new SwitchingException(name + " lost its IPv4 address before the switch completed.");
            }
        }

        private static void SetAdapterEnabled(Guid interfaceGuid, bool enabled)
        {
            string guid = interfaceGuid.ToString("B").Replace("'", "''");
            using (var searcher = new ManagementObjectSearcher(
                "SELECT * FROM Win32_NetworkAdapter WHERE GUID = '" + guid + "'"))
            using (ManagementObjectCollection results = searcher.Get())
            {
                foreach (ManagementObject adapter in results)
                using (adapter)
                {
                    object result = adapter.InvokeMethod(enabled ? "Enable" : "Disable", null);
                    uint returnCode = result == null ? uint.MaxValue : Convert.ToUInt32(result);
                    if (returnCode != 0)
                    {
                        throw new SwitchingException(
                            (enabled ? "Enabling" : "Disabling") +
                            " the adapter failed: " + DescribeReturnCode(returnCode) + ".");
                    }

                    return;
                }
            }

            throw new SwitchingException("Configured adapter not found.");
        }

        private static string DescribeReturnCode(uint returnCode)
        {
            switch (returnCode)
            {
                case 1: return "operation not supported";
                case 2: return "unspecified Windows error";
                case 3: return "operation could not be completed";
                case 4: return "invalid adapter configuration";
                case 5: return "invalid parameter";
                case 6: return "invalid parameter type";
                case 7: return "required profile not found";
                case 8: return "adapter not found";
                case 9: return "access denied";
                case 10: return "operation timed out";
                default: return "Windows error " + returnCode;
            }
        }

        private static void Report(IProgress<string> progress, string message)
        {
            progress?.Report(message);
        }
    }

    public sealed class SwitchingException : Exception
    {
        public SwitchingException(string message) : base(message) { }
        public SwitchingException(string message, Exception innerException) : base(message, innerException) { }
    }
}
