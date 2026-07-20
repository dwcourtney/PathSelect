using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Media;
using PathSelect.Dialogs;

namespace PathSelect.Views
{
    public partial class ThemedDialogWindow : Window
    {
        private readonly ThemedDialogButtons _buttons;

        public ThemedDialogWindow(
            string title,
            string message,
            ThemedDialogKind kind,
            ThemedDialogButtons buttons)
        {
            InitializeComponent();
            _buttons = buttons;
            Title = title;
            MessageText.Text = message;
            HeadingText.Text = HeadingFor(kind);
            DialogAccent.Background = (Brush)FindResource(AccentResourceFor(kind));
            ConfigureButtons(buttons);
            SourceInitialized += Dialog_SourceInitialized;
        }

        public ThemedDialogResult Result { get; private set; } = ThemedDialogResult.None;

        private void Dialog_SourceInitialized(object sender, EventArgs e) =>
            DialogWindowBehavior.ApplyFixedDialogBehavior(this);

        private void ConfigureButtons(ThemedDialogButtons buttons)
        {
            SecondaryButton.Visibility = buttons == ThemedDialogButtons.Ok
                ? Visibility.Collapsed
                : Visibility.Visible;

            switch (buttons)
            {
                case ThemedDialogButtons.YesNo:
                    PrimaryButton.Content = "Yes";
                    SecondaryButton.Content = "No";
                    PrimaryButton.IsDefault = true;
                    SecondaryButton.IsCancel = true;
                    break;
                case ThemedDialogButtons.OkCancel:
                    PrimaryButton.Content = "OK";
                    SecondaryButton.Content = "Cancel";
                    PrimaryButton.IsDefault = true;
                    SecondaryButton.IsCancel = true;
                    break;
                default:
                    PrimaryButton.Content = "OK";
                    PrimaryButton.IsDefault = true;
                    PrimaryButton.IsCancel = true;
                    break;
            }
        }

        private void Primary_Click(object sender, RoutedEventArgs e)
        {
            Result = _buttons == ThemedDialogButtons.YesNo
                ? ThemedDialogResult.Yes
                : ThemedDialogResult.Ok;
            Close();
        }

        private void Secondary_Click(object sender, RoutedEventArgs e)
        {
            Result = _buttons == ThemedDialogButtons.YesNo
                ? ThemedDialogResult.No
                : ThemedDialogResult.Cancel;
            Close();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (Result == ThemedDialogResult.None)
            {
                Result = _buttons == ThemedDialogButtons.YesNo
                    ? ThemedDialogResult.No
                    : _buttons == ThemedDialogButtons.OkCancel
                        ? ThemedDialogResult.Cancel
                        : ThemedDialogResult.Ok;
            }

            base.OnClosing(e);
        }

        private static string HeadingFor(ThemedDialogKind kind)
        {
            switch (kind)
            {
                case ThemedDialogKind.Warning: return "Warning";
                case ThemedDialogKind.Error: return "Error";
                case ThemedDialogKind.Confirmation: return "Confirmation";
                default: return "Information";
            }
        }

        private static string AccentResourceFor(ThemedDialogKind kind)
        {
            switch (kind)
            {
                case ThemedDialogKind.Warning: return "DialogWarningBrush";
                case ThemedDialogKind.Error: return "DialogErrorBrush";
                case ThemedDialogKind.Confirmation: return "DialogConfirmationBrush";
                default: return "DialogInformationBrush";
            }
        }
    }
}
