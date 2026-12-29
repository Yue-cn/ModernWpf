using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace ModernWpf.Controls.Primitives
{
    public class PopupChrome
    {
        private readonly Popup _popup;

        private FrameworkElement? _popupRoot;

        public PopupChrome(Popup popup)
        {
            _popup = popup;
        }

        public unsafe void Attach()
        {
            var hwndSrc = (HwndSource)HwndSource.FromVisual(_popup.Child);

            if (hwndSrc is null)
                throw new InvalidOperationException("Cannot apply when popup is not loaded");

           
            hwndSrc.CompositionTarget.BackgroundColor = Colors.Transparent;

            _popupRoot = (FrameworkElement)hwndSrc.RootVisual;

            var hWnd = new HWND(hwndSrc.Handle);

            if (!OSVersionHelper.IsWindows11OrGreater)
            {
                hwndSrc.SizeToContent = SizeToContent.Manual;

                hwndSrc.RemoveHook(WindowStyleWndProc);
                hwndSrc.AddHook(WindowStyleWndProc);

                _popupRoot.SizeChanged -= _popup_SizeChanged;
                _popupRoot.SizeChanged += _popup_SizeChanged;

                _popupRoot.VerticalAlignment = VerticalAlignment.Top;
                _popupRoot.HorizontalAlignment = HorizontalAlignment.Left;

                _popupRoot.Dispatcher.BeginInvoke(
                    DispatcherPriority.Background,
                    new Action(() =>
                    {
                        int style = PInvoke.GetWindowLong(hWnd, WINDOW_LONG_PTR_INDEX.GWL_STYLE);

                        style |= (0x00C00000);

                        _ = PInvoke.SetWindowLong(hWnd, WINDOW_LONG_PTR_INDEX.GWL_STYLE, style);

                        PInvoke.SetWindowPos(
                            hWnd,
                            HWND.Null,
                            0, 0, 0, 0,
                            SET_WINDOW_POS_FLAGS.SWP_NOSIZE |
                            SET_WINDOW_POS_FLAGS.SWP_NOMOVE |
                            SET_WINDOW_POS_FLAGS.SWP_NOZORDER |
                            SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE |
                            SET_WINDOW_POS_FLAGS.SWP_FRAMECHANGED);

                        UpdatePopupSize();
                    }));
            }
            else
            {
                uint cornerPreference = 2;

                PInvoke.DwmSetWindowAttribute(hWnd, Windows.Win32.Graphics.Dwm.DWMWINDOWATTRIBUTE.DWMWA_WINDOW_CORNER_PREFERENCE,
                    &cornerPreference, (uint)Marshal.SizeOf<uint>());
            }

            var backColor = ThemeManager.GetActualTheme(_popup) == ElementTheme.Dark ?
                   Color.FromArgb(145, 0, 0, 0) : Color.FromArgb(175, 255, 255, 255);

            ACCENT_POLICY accentPolicy = new ACCENT_POLICY
            {
                AccentState = OSVersionHelper.IsWindows10OrGreater ? ACCENT_STATE.ACCENT_ENABLE_ACRYLICBLURBEHIND
                    : ACCENT_STATE.ACCENT_ENABLE_BLURBEHIND,
                GradientColor = (uint)ColorToDouble(backColor, 0.8)
            };

            int accentStructSize = Marshal.SizeOf(accentPolicy);

            IntPtr accentPtr = Marshal.AllocHGlobal(accentStructSize);

            int result = -1;

            try
            {
                Marshal.StructureToPtr(accentPolicy, accentPtr, false);

                WINCOMPATTRDATA data = new WINCOMPATTRDATA
                {
                    Attribute = WINCOMPATTR.WCA_ACCENT_POLICY,
                    SizeOfData = accentStructSize,
                    Data = accentPtr
                };

                result = SetWindowCompositionAttribute(hWnd, ref data);
            }
            finally
            {
                Marshal.FreeHGlobal(accentPtr);
            }

            if (_popup.Child is FrameworkElement tcm)
            {
                if ((result & 0x01) == 1 && ColorsHelper.Current.AdvancedEffectsEnabled)
                {
                    tcm.SetValue(ContextMenu.BackgroundProperty, null);
                }
                else
                {
                    tcm.SetResourceReference(ContextMenu.BackgroundProperty, "MenuFlyoutPresenterBackground");
                }

                if (SystemParameters.MenuFade && SystemParameters.MenuAnimation)
                {
                    var op = new DoubleAnimation()
                    {
                        Duration = TimeSpan.FromMilliseconds(250),
                        To = 1,
                        From = 0,
                        EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                    };

                    tcm.BeginAnimation(ContextMenu.OpacityProperty, op);
                }
            }
        }

        private int ColorToDouble(Color value, double scale = 1)
        {
            return
            // Red
            value.R << 0 |
            // Green
            value.G << 8 |
            // Blue
            value.B << 16 |
            // Alpha
            (int)(value.A * scale) << 24;
        }

        private void UpdatePopupSize()
        {
            if (_popupRoot is null)
                return;
            var hwndSrc = (HwndSource)HwndSource.FromVisual(_popupRoot);

            if (hwndSrc is null)
                return;

            var hWnd = new HWND(hwndSrc.Handle);

            GetWindowSize(out int width, out int height);

            PInvoke.SetWindowPos(hWnd, HWND.Null, 0, 0, width, height, SET_WINDOW_POS_FLAGS.SWP_NOMOVE | SET_WINDOW_POS_FLAGS.SWP_NOZORDER | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE | SET_WINDOW_POS_FLAGS.SWP_FRAMECHANGED);
        }

        private void _popup_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdatePopupSize();
        }

        private void GetWindowSize(out int width, out int height)
        {
            if (_popupRoot is null)
                throw new InvalidOperationException();

            DpiScale dpiScale = VisualTreeHelper.GetDpi(_popupRoot);
            double borderWidth = SystemParameters.BorderWidth;
            width = (int)((_popupRoot.ActualWidth + borderWidth * 2) * dpiScale.DpiScaleX + 0.5);
            height = (int)((_popupRoot.ActualHeight + borderWidth * 2) * dpiScale.DpiScaleY + 0.5);
        }

        public unsafe IntPtr WindowStyleWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            switch ((uint)msg)
            {
                case PInvoke.WM_NCCALCSIZE:
                    handled = true;
                    if (wParam == 1)
                    {
                        NCCALCSIZE_PARAMS* param = (NCCALCSIZE_PARAMS*)lParam;
                        double borderWidth = SystemParameters.BorderWidth;
                        DpiScale dpiScale = VisualTreeHelper.GetDpi(_popup);
                        param->rgrc._0.left += (int)(borderWidth * dpiScale.DpiScaleX + 0.5);
                        param->rgrc._0.top += (int)(borderWidth * dpiScale.DpiScaleY + 0.5);
                        return 0;
                        //return 0x0030;
                    }
                    break;
                default:
                    break;
            }
            return nint.Zero;
        }
        /// <summary>
        /// DWM window accent state.
        /// </summary>
        private enum ACCENT_STATE
        {
            ACCENT_DISABLED = 0,
            ACCENT_ENABLE_GRADIENT = 1,
            ACCENT_ENABLE_TRANSPARENTGRADIENT = 2,
            ACCENT_ENABLE_BLURBEHIND = 3,
            ACCENT_ENABLE_ACRYLICBLURBEHIND = 4,
            ACCENT_INVALID_STATE = 5
        }

        /// <summary>
        /// DWM window attributes.
        /// </summary>
        private enum WINCOMPATTR
        {
            WCA_UNDEFINED = 0,
            WCA_NCRENDERING_ENABLED = 1,
            WCA_NCRENDERING_POLICY = 2,
            WCA_TRANSITIONS_FORCEDISABLED = 3,
            WCA_ALLOW_NCPAINT = 4,
            WCA_CAPTION_BUTTON_BOUNDS = 5,
            WCA_NONCLIENT_RTL_LAYOUT = 6,
            WCA_FORCE_ICONIC_REPRESENTATION = 7,
            WCA_EXTENDED_FRAME_BOUNDS = 8,
            WCA_HAS_ICONIC_BITMAP = 9,
            WCA_THEME_ATTRIBUTES = 10,
            WCA_NCRENDERING_EXILED = 11,
            WCA_NCADORNMENTINFO = 12,
            WCA_EXCLUDED_FROM_LIVEPREVIEW = 13,
            WCA_VIDEO_OVERLAY_ACTIVE = 14,
            WCA_FORCE_ACTIVEWINDOW_APPEARANCE = 15,
            WCA_DISALLOW_PEEK = 16,
            WCA_CLOAK = 17,
            WCA_CLOAKED = 18,
            WCA_ACCENT_POLICY = 19,
            WCA_FREEZE_REPRESENTATION = 20,
            WCA_EVER_UNCLOAKED = 21,
            WCA_VISUAL_OWNER = 22,
            WCA_HOLOGRAPHIC = 23,
            WCA_EXCLUDED_FROM_DDA = 24,
            WCA_PASSIVEUPDATEMODE = 25,
            WCA_USEDARKMODECOLORS = 26,
            WCA_CORNER_STYLE = 27,
            WCA_PART_COLOR = 28,
            WCA_DISABLE_MOVESIZE_FEEDBACK = 29,
            WCA_LAST = 30
        }

        /// <summary>
        /// DWM window accent policy.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct ACCENT_POLICY
        {
            public ACCENT_STATE AccentState;
            public uint AccentFlags;
            public uint GradientColor;
            public uint AnimationId;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WINCOMPATTRDATA
        {
            public WINCOMPATTR Attribute;
            public IntPtr Data;
            public int SizeOfData;
        }

        /// <summary>
        /// Sets various information regarding DWM window attributes.
        /// </summary>
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int SetWindowCompositionAttribute(IntPtr hWnd, ref WINCOMPATTRDATA data);
    }
}
