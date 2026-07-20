using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace PathSelect.Dialogs
{
    internal static class DialogWindowBehavior
    {
        private const int GwlStyle = -16;
        private const int WsMinimizeBox = 0x00020000;
        private const int WsMaximizeBox = 0x00010000;
        private const int WmSysCommand = 0x0112;
        private const int WmNcLButtonDown = 0x00A1;
        private const int WmNcLButtonDoubleClick = 0x00A3;
        private const int ScMove = 0xF010;
        private const int HtCaption = 0x0002;

        public static void ApplyFixedDialogBehavior(Window window)
        {
            IntPtr handle = new WindowInteropHelper(window).Handle;
            int style = GetWindowLong(handle, GwlStyle);
            SetWindowLong(handle, GwlStyle, style & ~WsMinimizeBox & ~WsMaximizeBox);

            HwndSource source = HwndSource.FromHwnd(handle);
            source?.AddHook(WindowMessageHook);
        }

        private static IntPtr WindowMessageHook(
            IntPtr windowHandle,
            int message,
            IntPtr parameter,
            IntPtr data,
            ref bool handled)
        {
            if (message == WmSysCommand && (parameter.ToInt32() & 0xFFF0) == ScMove)
            {
                handled = true;
            }
            else if ((message == WmNcLButtonDown || message == WmNcLButtonDoubleClick) &&
                     parameter.ToInt32() == HtCaption)
            {
                handled = true;
            }

            return IntPtr.Zero;
        }

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr windowHandle, int index);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr windowHandle, int index, int newValue);
    }
}
