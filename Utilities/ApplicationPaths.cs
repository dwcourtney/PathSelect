using System;
using System.IO;

namespace PathSelect.Utilities
{
    public static class ApplicationPaths
    {
        public static string BaseDirectory => AppDomain.CurrentDomain.BaseDirectory;
        public static string ConfigurationFile => Path.Combine(BaseDirectory, "PathSelect.json");
        public static string LogFile => Path.Combine(BaseDirectory, "PathSelect.log");
    }
}
