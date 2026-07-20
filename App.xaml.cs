using System.Windows;
using PathSelect.Configuration;
using PathSelect.Dialogs;
using PathSelect.Logging;
using PathSelect.Services;
using PathSelect.Views;

namespace PathSelect
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var loggingService = new LoggingService();
            var configurationService = new ConfigurationService(loggingService);
            var themeManager = new ThemeManager(loggingService);
            themeManager.Apply(AppearanceConfiguration.DefaultTheme);
            ApplicationConfiguration configuration;

            try
            {
                configuration = configurationService.LoadOrCreate();
            }
            catch (ConfigurationException ex)
            {
                ThemedDialogResult result = DialogService.Show(
                    null,
                    "PathSelect Configuration Error",
                    ex.Message + "\n\nWould you like to replace it with default settings?",
                    ThemedDialogKind.Error,
                    ThemedDialogButtons.YesNo);

                if (result != ThemedDialogResult.Yes)
                {
                    Shutdown();
                    return;
                }

                try
                {
                    configuration = configurationService.RecreateDefaults();
                }
                catch (ConfigurationException recreateException)
                {
                    DialogService.Show(
                        null,
                        "PathSelect Configuration Error",
                        recreateException.Message,
                        ThemedDialogKind.Error,
                        ThemedDialogButtons.Ok);
                    Shutdown();
                    return;
                }
            }

            loggingService.IsEnabled = configuration.EnableLogging;
            loggingService.Information("Configuration loaded.");
            configuration.Appearance.Theme = themeManager.ApplyOrDefault(configuration.Appearance.Theme);

            var networkAdapterService = new NetworkAdapterService();
            var interfaceMetricService = new InterfaceMetricService();
            var routeDetectionService = new RouteDetectionService(interfaceMetricService);
            var window = new MainWindow(
                configuration,
                configurationService,
                networkAdapterService,
                routeDetectionService,
                new SwitchingService(
                    networkAdapterService,
                    loggingService,
                    interfaceMetricService,
                    routeDetectionService),
                interfaceMetricService,
                loggingService,
                themeManager);
            MainWindow = window;
            window.Show();
        }
    }
}
