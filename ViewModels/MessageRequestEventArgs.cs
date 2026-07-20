using System;

namespace PathSelect.ViewModels
{
    public sealed class MessageRequestEventArgs : EventArgs
    {
        public MessageRequestEventArgs(string title, string message, bool isWarning = false)
        {
            Title = title;
            Message = message;
            IsWarning = isWarning;
        }

        public string Title { get; }
        public string Message { get; }
        public bool IsWarning { get; }
    }
}
