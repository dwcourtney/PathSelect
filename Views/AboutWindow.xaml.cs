using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using PathSelect.Dialogs;

namespace PathSelect.Views
{
    public partial class AboutWindow : Window
    {
        public AboutWindow()
        {
            InitializeComponent();
            BuildText.Text = "Build: " + GetBuildText();
            SourceInitialized += AboutWindow_SourceInitialized;
        }

        private void AboutWindow_SourceInitialized(object sender, EventArgs e) =>
            DialogWindowBehavior.ApplyFixedDialogBehavior(this);

        private void Close_Click(object sender, RoutedEventArgs e) => Close();

        private static string GetBuildText()
        {
            try
            {
                string executablePath = Process.GetCurrentProcess().MainModule?.FileName;
                if (string.IsNullOrWhiteSpace(executablePath))
                {
                    return "Unknown";
                }

                DateTime buildTimestamp = File.GetLastWriteTime(executablePath);
                return buildTimestamp.ToString("dd MMMM yyyy HH:mm", CultureInfo.InvariantCulture) +
                    " " +
                    GetLocalTimeZoneAbbreviation(buildTimestamp);
            }
            catch
            {
                return "Unknown";
            }
        }

        private static string GetLocalTimeZoneAbbreviation(DateTime localTimestamp)
        {
            TimeZoneInfo localTimeZone = TimeZoneInfo.Local;
            string timeZoneName = localTimeZone.IsDaylightSavingTime(localTimestamp)
                ? localTimeZone.DaylightName
                : localTimeZone.StandardName;

            return string.Concat(timeZoneName
                .Split(new[] { ' ', '-', '_' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(part => char.IsLetter(part[0]))
                .Select(part => char.ToUpperInvariant(part[0])));
        }
    }
}
