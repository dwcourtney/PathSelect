using System;

namespace PathSelect.Configuration
{
    public sealed class ConfigurationException : Exception
    {
        public ConfigurationException(string message, Exception innerException = null)
            : base(message, innerException)
        {
        }
    }
}
