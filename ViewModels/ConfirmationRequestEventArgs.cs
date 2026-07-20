using System;

namespace PathSelect.ViewModels
{
    public sealed class ConfirmationRequestEventArgs : EventArgs
    {
        public ConfirmationRequestEventArgs(string message)
        {
            Message = message;
        }

        public string Message { get; }
        public bool Confirmed { get; set; }
    }
}
