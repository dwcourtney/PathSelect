using System;
using System.Windows.Input;
using PathSelect.Configuration;
using PathSelect.Logging;
using PathSelect.Services;

namespace PathSelect.ViewModels
{
    public sealed class ShellViewModel : ViewModelBase
    {
        private readonly MainViewModel _mainViewModel;
        private readonly SettingsViewModel _settingsViewModel;
        private ApplicationConfiguration _configuration;
        private ViewModelBase _currentViewModel;
        private string _statusMessage;

        public ShellViewModel(
            ApplicationConfiguration configuration,
            ConfigurationService configurationService,
            NetworkAdapterService networkAdapterService,
            RouteDetectionService routeDetectionService,
            SwitchingService switchingService,
            InterfaceMetricService interfaceMetricService,
            LoggingService loggingService,
            ThemeManager themeManager)
        {
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            _statusMessage = "Configuration loaded";
            _mainViewModel = new MainViewModel(
                networkAdapterService,
                routeDetectionService,
                switchingService,
                interfaceMetricService,
                configurationService,
                loggingService,
                message => StatusMessage = message,
                (title, message, isWarning) => MessageRequested?.Invoke(
                    this,
                    new MessageRequestEventArgs(title, message, isWarning)));
            _settingsViewModel = new SettingsViewModel(
                configurationService,
                networkAdapterService,
                loggingService,
                themeManager,
                ConfigurationSaved,
                SettingsCancelled,
                ConfirmDiscard);
            _mainViewModel.ApplyConfiguration(_configuration);
            _currentViewModel = _mainViewModel;

            ShowSettingsCommand = new RelayCommand(ShowSettings);
            ShowAboutCommand = new RelayCommand(() => AboutRequested?.Invoke(this, EventArgs.Empty));
        }

        public event EventHandler AboutRequested;
        public event EventHandler<MessageRequestEventArgs> MessageRequested;
        public event EventHandler<ConfirmationRequestEventArgs> ConfirmationRequested;

        public ViewModelBase CurrentViewModel
        {
            get => _currentViewModel;
            private set
            {
                if (ReferenceEquals(_currentViewModel, value)) return;
                _currentViewModel = value;
                OnPropertyChanged();
            }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            private set => SetProperty(ref _statusMessage, value);
        }
        public ICommand ShowSettingsCommand { get; }
        public ICommand ShowAboutCommand { get; }

        private void ShowMain() => CurrentViewModel = _mainViewModel;

        private void ShowSettings()
        {
            _settingsViewModel.BeginEdit(_configuration);
            CurrentViewModel = _settingsViewModel;
            StatusMessage = "Editing settings";
        }

        private void ConfigurationSaved(ApplicationConfiguration configuration)
        {
            _configuration = configuration;
            _mainViewModel.ApplyConfiguration(configuration);
            ShowMain();
            StatusMessage = "Settings saved";
        }

        private void SettingsCancelled()
        {
            ShowMain();
            StatusMessage = "Configuration loaded";
        }

        private bool ConfirmDiscard()
        {
            var request = new ConfirmationRequestEventArgs(
                "Discard the unsaved changes made on the Settings page?");
            ConfirmationRequested?.Invoke(this, request);
            return request.Confirmed;
        }
    }
}
