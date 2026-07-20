namespace PathSelect.Models
{
    public sealed class SwitchOperationResult
    {
        public SwitchOperationResult(string warning = null)
        {
            Warning = warning ?? string.Empty;
        }

        public string Warning { get; }
        public bool HasWarning => !string.IsNullOrWhiteSpace(Warning);
    }
}
