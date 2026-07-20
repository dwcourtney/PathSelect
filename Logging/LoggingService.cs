using System;
using System.Globalization;
using System.IO;
using System.Text;
using PathSelect.Utilities;

namespace PathSelect.Logging
{
    public sealed class LoggingService
    {
        private readonly string _filePath;
        private volatile bool _isEnabled;

        public LoggingService(string filePath = null)
        {
            _filePath = filePath ?? ApplicationPaths.LogFile;
        }

        public string FilePath => _filePath;
        public bool IsEnabled
        {
            get => _isEnabled;
            set => _isEnabled = value;
        }

        public void Information(string message) => Write("INFO", message);
        public void Warning(string message) => Write("WARN", message);
        public void Error(string message) => Write("ERROR", message);

        private void Write(string level, string message)
        {
            if (!IsEnabled) return;

            try
            {
                string line = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0:yyyy-MM-dd HH:mm:ss} {1,-5} {2}{3}",
                    DateTime.Now,
                    level,
                    message,
                    Environment.NewLine);

                File.AppendAllText(_filePath, line, new UTF8Encoding(false));
            }
            catch
            {
                // Logging must never prevent the application from continuing.
            }
        }
    }
}
