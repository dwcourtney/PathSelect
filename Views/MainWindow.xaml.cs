using System;
using System.Windows;
using PathSelect.Dialogs;
using PathSelect.Configuration;
using PathSelect.Logging;
using PathSelect.Services;
using PathSelect.ViewModels;

namespace PathSelect.Views
{
    public partial class MainWindow : Window
    {
        private readonly ShellViewModel _viewModel;

        public MainWindow(
            ApplicationConfiguration configuration,
            ConfigurationService configurationService,
            NetworkAdapterService networkAdapterService,
            RouteDetectionService routeDetectionService,
            SwitchingService switchingService,
            InterfaceMetricService interfaceMetricService,
            LoggingService loggingService,
            ThemeManager themeManager)
        {
            InitializeComponent();
            _viewModel = new ShellViewModel(
                configuration,
                configurationService,
                networkAdapterService,
                routeDetectionService,
                switchingService,
                interfaceMetricService,
                loggingService,
                themeManager);
            _viewModel.AboutRequested += ShowAbout;
            _viewModel.MessageRequested += ShowMessage;
            _viewModel.ConfirmationRequested += Confirm;
            DataContext = _viewModel;
        }

        private void ShowAbout(object sender, EventArgs e) => DialogService.ShowAbout();

        private void ShowMessage(object sender, MessageRequestEventArgs e) => DialogService.Show(
            this,
            e.Title,
            e.Message,
            e.IsWarning ? ThemedDialogKind.Warning : ThemedDialogKind.Error,
            ThemedDialogButtons.Ok);

        private void Confirm(object sender, ConfirmationRequestEventArgs e)
        {
            e.Confirmed = DialogService.Show(
                this,
                "PathSelect",
                e.Message,
                ThemedDialogKind.Confirmation,
                ThemedDialogButtons.YesNo) == ThemedDialogResult.Yes;
        }
    }
}
