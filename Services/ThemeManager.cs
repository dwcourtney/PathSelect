using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using PathSelect.Configuration;
using PathSelect.Logging;

namespace PathSelect.Services
{
    public sealed class ThemeManager
    {
        private const string CommonDictionaryName = "Common";
        private const string BuiltInDefaultResource =
            "pack://application:,,,/PathSelect;component/Themes/BuiltInDefault.xaml";

        private static readonly IReadOnlyList<ThemeResourceRequirement> RequiredResources =
            new[]
            {
                new ThemeResourceRequirement("InvisibleControlOpacity", typeof(double)),
                new ThemeResourceRequirement("WindowBackgroundBrush", typeof(Brush)),
                new ThemeResourceRequirement("PanelBackgroundBrush", typeof(Brush)),
                new ThemeResourceRequirement("CardBackgroundBrush", typeof(Brush)),
                new ThemeResourceRequirement("ActiveCardBackgroundBrush", typeof(Brush)),
                new ThemeResourceRequirement("DialogBackgroundBrush", typeof(Brush)),
                new ThemeResourceRequirement("DialogPanelBackgroundBrush", typeof(Brush)),
                new ThemeResourceRequirement("InputBackgroundBrush", typeof(Brush)),
                new ThemeResourceRequirement("PanelBorderBrush", typeof(Brush)),
                new ThemeResourceRequirement("DialogBorderBrush", typeof(Brush)),
                new ThemeResourceRequirement("InputBorderBrush", typeof(Brush)),
                new ThemeResourceRequirement("PrimaryTextBrush", typeof(Brush)),
                new ThemeResourceRequirement("SecondaryTextBrush", typeof(Brush)),
                new ThemeResourceRequirement("MutedTextBrush", typeof(Brush)),
                new ThemeResourceRequirement("StatusTextBrush", typeof(Brush)),
                new ThemeResourceRequirement("AccentBrush", typeof(Brush)),
                new ThemeResourceRequirement("AccentForegroundBrush", typeof(Brush)),
                new ThemeResourceRequirement("InputSelectionBrush", typeof(Brush)),
                new ThemeResourceRequirement("PrimaryButtonBackgroundBrush", typeof(Brush)),
                new ThemeResourceRequirement("PrimaryButtonTextBrush", typeof(Brush)),
                new ThemeResourceRequirement("PrimaryButtonBorderBrush", typeof(Brush)),
                new ThemeResourceRequirement("PrimaryButtonHoverBrush", typeof(Brush)),
                new ThemeResourceRequirement("PrimaryButtonPressedBrush", typeof(Brush)),
                new ThemeResourceRequirement("PrimaryButtonPressedBorderBrush", typeof(Brush)),
                new ThemeResourceRequirement("ButtonDisabledBackgroundBrush", typeof(Brush)),
                new ThemeResourceRequirement("ButtonDisabledTextBrush", typeof(Brush)),
                new ThemeResourceRequirement("ButtonDisabledBorderBrush", typeof(Brush)),
                new ThemeResourceRequirement("DisabledBackgroundBrush", typeof(Brush)),
                new ThemeResourceRequirement("DisabledTextBrush", typeof(Brush)),
                new ThemeResourceRequirement("DisabledBorderBrush", typeof(Brush)),
                new ThemeResourceRequirement("ButtonFocusBorderBrush", typeof(Brush)),
                new ThemeResourceRequirement("ValidationTextBrush", typeof(Brush)),
                new ThemeResourceRequirement("StatusGoodBrush", typeof(Brush)),
                new ThemeResourceRequirement("StatusWarningBrush", typeof(Brush)),
                new ThemeResourceRequirement("StatusWarningBackgroundBrush", typeof(Brush)),
                new ThemeResourceRequirement("StatusWarningBorderBrush", typeof(Brush)),
                new ThemeResourceRequirement("StatusWarningForegroundBrush", typeof(Brush)),
                new ThemeResourceRequirement("StatusErrorBrush", typeof(Brush)),
                new ThemeResourceRequirement("DialogInformationBrush", typeof(Brush)),
                new ThemeResourceRequirement("DialogWarningBrush", typeof(Brush)),
                new ThemeResourceRequirement("DialogErrorBrush", typeof(Brush)),
                new ThemeResourceRequirement("DialogConfirmationBrush", typeof(Brush))
            };

        private readonly LoggingService _loggingService;
        private ResourceDictionary _activeDictionary;

        public ThemeManager(LoggingService loggingService)
        {
            _loggingService = loggingService ?? throw new ArgumentNullException(nameof(loggingService));
        }

        public string ThemeDirectory => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Themes");

        public IReadOnlyList<ThemeOption> GetAvailableThemes()
        {
            var themes = new List<ThemeOption> { CreateBuiltInDefaultOption() };
            themes.AddRange(DiscoverExternalThemes()
                .OrderBy(theme => theme.DisplayName, StringComparer.OrdinalIgnoreCase));
            return themes;
        }

        public string ApplyOrDefault(string requestedTheme)
        {
            if (string.IsNullOrWhiteSpace(requestedTheme) || IsDefaultName(requestedTheme))
            {
                ApplyBuiltInDefault();
                return AppearanceConfiguration.DefaultTheme;
            }

            ThemeOption selected = DiscoverExternalThemes().FirstOrDefault(theme =>
                theme.IsValid && theme.Matches(requestedTheme));
            if (selected == null)
            {
                ApplyBuiltInDefault();
                return AppearanceConfiguration.DefaultTheme;
            }

            Apply(selected);
            return selected.ConfigurationName;
        }

        public void Apply(string themeName)
        {
            if (IsDefaultName(themeName))
            {
                ApplyBuiltInDefault();
                return;
            }

            ThemeOption selected = DiscoverExternalThemes().FirstOrDefault(theme =>
                theme.IsValid && theme.Matches(themeName));
            if (selected == null)
                throw new InvalidOperationException("The selected theme is not available: " + themeName + ".");

            Apply(selected);
        }

        public void Apply(ThemeOption theme)
        {
            if (theme == null) throw new ArgumentNullException(nameof(theme));
            if (!theme.IsValid)
                throw new InvalidOperationException("The selected theme is invalid: " + theme.DisplayName + ".");

            if (theme.IsBuiltIn)
            {
                ApplyBuiltInDefault();
                return;
            }

            if (theme.Dictionary == null)
                throw new InvalidOperationException("The selected theme could not be loaded: " + theme.DisplayName + ".");

            SetActiveDictionary(theme.Dictionary);
            _loggingService.Information("Theme applied: " + theme.DisplayName + ".");
        }

        private void ApplyBuiltInDefault()
        {
            var dictionary = new ResourceDictionary
            {
                Source = new Uri(BuiltInDefaultResource, UriKind.Absolute)
            };
            SetActiveDictionary(dictionary);
            _loggingService.Information("Theme applied: " + AppearanceConfiguration.DefaultTheme + ".");
        }

        private void SetActiveDictionary(ResourceDictionary dictionary)
        {
            var dictionaries = Application.Current.Resources.MergedDictionaries;
            dictionaries.Add(dictionary);
            if (_activeDictionary != null) dictionaries.Remove(_activeDictionary);
            _activeDictionary = dictionary;
        }

        private IReadOnlyList<ThemeOption> DiscoverExternalThemes()
        {
            string[] paths;
            try
            {
                if (!Directory.Exists(ThemeDirectory)) return Array.Empty<ThemeOption>();
                paths = Directory.GetFiles(ThemeDirectory, "*.xaml", SearchOption.TopDirectoryOnly);
            }
            catch (Exception ex)
            {
                _loggingService.Warning("External themes could not be discovered: " + GetErrorMessage(ex));
                return Array.Empty<ThemeOption>();
            }

            var themes = new List<ThemeOption>();
            foreach (string path in paths)
            {
                string fileName = Path.GetFileNameWithoutExtension(path);
                if (fileName.Equals(CommonDictionaryName, StringComparison.OrdinalIgnoreCase) ||
                    fileName.Equals(AppearanceConfiguration.DefaultTheme, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                themes.Add(LoadAndValidateExternalTheme(path, fileName));
            }

            return themes;
        }

        private ThemeOption LoadAndValidateExternalTheme(string path, string fileName)
        {
            ResourceDictionary dictionary = null;
            var errors = new List<string>();
            string displayName = fileName;

            try
            {
                dictionary = new ResourceDictionary { Source = new Uri(path, UriKind.Absolute) };
            }
            catch (Exception ex)
            {
                errors.Add("Failed to load ResourceDictionary: " + GetErrorMessage(ex));
            }

            if (dictionary != null)
            {
                object displayNameValue = GetResource(dictionary, "ThemeDisplayName", errors);
                if (displayNameValue == null)
                {
                    errors.Add("ThemeDisplayName missing");
                }
                else if (!(displayNameValue is string text))
                {
                    errors.Add("ThemeDisplayName is not a String");
                }
                else if (string.IsNullOrWhiteSpace(text))
                {
                    errors.Add("ThemeDisplayName is empty");
                }
                else
                {
                    displayName = text.Trim();
                }

                foreach (ThemeResourceRequirement requirement in RequiredResources)
                {
                    object resource = GetResource(dictionary, requirement.Name, errors);
                    if (resource == null)
                    {
                        errors.Add("Missing resource: " + requirement.Name);
                    }
                    else if (!requirement.ExpectedType.IsInstanceOfType(resource))
                    {
                        errors.Add(requirement.Name + " is not a " + requirement.ExpectedType.Name);
                    }
                }
            }

            var validation = new ThemeValidationResult(displayName, errors.ToArray());
            LogValidationErrors(fileName, validation);
            return new ThemeOption(fileName, path, false, dictionary, validation);
        }

        private static object GetResource(
            ResourceDictionary dictionary,
            string name,
            ICollection<string> errors)
        {
            try
            {
                return dictionary.Contains(name) ? dictionary[name] : null;
            }
            catch (Exception ex)
            {
                errors.Add("Failed to read resource " + name + ": " + GetErrorMessage(ex));
                return null;
            }
        }

        private void LogValidationErrors(string fileName, ThemeValidationResult validation)
        {
            foreach (string error in validation.ValidationErrors)
            {
                _loggingService.Warning("Theme '" + fileName + "' is invalid: " + error + ".");
            }
        }

        private static ThemeOption CreateBuiltInDefaultOption()
        {
            var validation = new ThemeValidationResult(
                AppearanceConfiguration.DefaultTheme,
                Array.Empty<string>());
            return new ThemeOption(
                AppearanceConfiguration.DefaultTheme,
                null,
                true,
                null,
                validation);
        }

        private static bool IsDefaultName(string name) =>
            AppearanceConfiguration.DefaultTheme.Equals(
                name ?? string.Empty,
                StringComparison.OrdinalIgnoreCase);

        private static string GetErrorMessage(Exception exception) =>
            (exception.GetBaseException().Message ?? exception.Message).Trim();

        private sealed class ThemeResourceRequirement
        {
            public ThemeResourceRequirement(string name, Type expectedType)
            {
                Name = name;
                ExpectedType = expectedType;
            }

            public string Name { get; }
            public Type ExpectedType { get; }
        }
    }
}
