using System;
using System.Windows;
using PathSelect.Configuration;

namespace PathSelect.Services
{
    public sealed class ThemeOption
    {
        internal ThemeOption(
            string fileName,
            string filePath,
            bool isBuiltIn,
            ResourceDictionary dictionary,
            ThemeValidationResult validation)
        {
            FileName = fileName ?? string.Empty;
            FilePath = filePath;
            IsBuiltIn = isBuiltIn;
            Dictionary = dictionary;
            Validation = validation ?? throw new ArgumentNullException(nameof(validation));
        }

        internal string FileName { get; }
        internal string FilePath { get; }
        internal bool IsBuiltIn { get; }
        internal ResourceDictionary Dictionary { get; }
        internal ThemeValidationResult Validation { get; }

        public string DisplayName => Validation.DisplayName;
        public bool IsValid => Validation.IsValid;
        public string ListDisplayName => IsValid ? DisplayName : DisplayName + " (Invalid)";
        public string ConfigurationName => IsBuiltIn ? AppearanceConfiguration.DefaultTheme : DisplayName;

        public override string ToString() => ListDisplayName;

        internal bool Matches(string name) =>
            FileName.Equals(name ?? string.Empty, StringComparison.OrdinalIgnoreCase) ||
            DisplayName.Equals(name ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }
}
