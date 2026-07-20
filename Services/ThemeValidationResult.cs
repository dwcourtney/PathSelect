using System;
using System.Collections.Generic;

namespace PathSelect.Services
{
    public sealed class ThemeValidationResult
    {
        public ThemeValidationResult(string displayName, IReadOnlyList<string> validationErrors)
        {
            DisplayName = displayName ?? string.Empty;
            ValidationErrors = validationErrors ?? Array.Empty<string>();
        }

        public bool IsValid => ValidationErrors.Count == 0;
        public string DisplayName { get; }
        public IReadOnlyList<string> ValidationErrors { get; }
    }
}
