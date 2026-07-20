using System;
using System.Windows;
using PathSelect.Views;

namespace PathSelect.Dialogs
{
    public static class DialogService
    {
        public static ThemedDialogResult Show(
            Window owner,
            string title,
            string message,
            ThemedDialogKind kind,
            ThemedDialogButtons buttons)
        {
            var dialog = new ThemedDialogWindow(title, message, kind, buttons);
            if (owner != null)
            {
                dialog.Owner = owner;
                dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
            else
            {
                dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }

            dialog.ShowDialog();
            return dialog.Result;
        }

        public static void ShowNotImplemented(Window owner) => Show(
            owner,
            "PathSelect",
            "Not yet implemented.",
            ThemedDialogKind.Information,
            ThemedDialogButtons.Ok);

        public static bool? ShowAbout()
        {
            Window owner = Application.Current?.MainWindow;
            if (owner == null)
            {
                throw new InvalidOperationException("The application main window is not available.");
            }

            var dialog = new AboutWindow
            {
                Owner = owner,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };

            return dialog.ShowDialog();
        }
    }
}
