using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Dwm;
using Windows.Win32.Graphics.Gdi;
using Windows.Win32.UI.WindowsAndMessaging;

namespace ModernWpf.Controls.Primitives
{
    public class WpfChrome : IDisposable
    {
        public unsafe WpfChrome(Window window)
        {
            this.window = window;

            var hwndSrc = (HwndSource)HwndSource.FromVisual(window);

            if (hwndSrc is null)
                throw new InvalidOperationException("Please set after loaded");

            hwndSrc.CompositionTarget.BackgroundColor = Colors.Transparent;

            var hWnd = new HWND(hwndSrc.Handle);

            hwndSrc.AddHook(WindowStyleWndProc);

            int style = PInvoke.GetWindowLong(hWnd, WINDOW_LONG_PTR_INDEX.GWL_STYLE);

            style &= ~(0x00080000);

            PInvoke.SetWindowLong(hWnd, WINDOW_LONG_PTR_INDEX.GWL_STYLE, style);

            DpiScale dpiScale = VisualTreeHelper.GetDpi(window);
            double borderWidth = SystemParameters.BorderWidth;
            var width = (int)((window.ActualWidth + borderWidth * 2) * dpiScale.DpiScaleX + 0.5);
            var height = (int)((window.ActualHeight + borderWidth * 2) * dpiScale.DpiScaleY + 0.5);

            PInvoke.SetWindowPos(hWnd, HWND.Null, 0, 0, width, height, SET_WINDOW_POS_FLAGS.SWP_NOMOVE | SET_WINDOW_POS_FLAGS.SWP_NOZORDER | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE | SET_WINDOW_POS_FLAGS.SWP_FRAMECHANGED);

            if (OSVersionHelper.IsWindows11OrGreater)
            {
                COLORREF captionColor = new COLORREF(0xFFFFFFFE);

                PInvoke.DwmSetWindowAttribute(hWnd, Windows.Win32.Graphics.Dwm.DWMWINDOWATTRIBUTE.DWMWA_CAPTION_COLOR,
                    &captionColor,
                    (uint)Marshal.SizeOf<COLORREF>());
            }
        }

        private readonly Window window;

        public unsafe IntPtr WindowStyleWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            switch ((uint)msg)
            {
                case PInvoke.WM_SIZE:
                    {
                        var menu = PInvoke.GetSystemMenu(new HWND(hwnd), false);
                        var canResize = window.ResizeMode is ResizeMode.CanResize or ResizeMode.CanResizeWithGrip;

                        if (menu.IsNull)
                            break;

                        switch ((uint)wParam)
                        {
                            case 0:
                                PInvoke.EnableMenuItem(menu,
                                    PInvoke.SC_RESTORE,
                                    MENU_ITEM_FLAGS.MF_DISABLED);
                                PInvoke.EnableMenuItem(menu,
                                    PInvoke.SC_MAXIMIZE,
                                    canResize ? MENU_ITEM_FLAGS.MF_ENABLED : MENU_ITEM_FLAGS.MF_DISABLED);
                                break;
                            case 2:
                                PInvoke.EnableMenuItem(menu,
                                     PInvoke.SC_MAXIMIZE,
                                     MENU_ITEM_FLAGS.MF_DISABLED);
                                PInvoke.EnableMenuItem(menu,
                                    PInvoke.SC_RESTORE,
                                    canResize ? MENU_ITEM_FLAGS.MF_ENABLED : MENU_ITEM_FLAGS.MF_DISABLED);
                                break;
                        }
                    }
                    break;
                case PInvoke.WM_SYSCOMMAND:
                    {
                        DpiScale dpiScale = VisualTreeHelper.GetDpi(window);

                        uint subMsg = (uint)(wParam & 0xFFF0);

                        if (subMsg is not (PInvoke.SC_KEYMENU or PInvoke.SC_MOUSEMENU))
                            break;

                        var HWND = new HWND(hwnd);

                        int positionX = (int)(window.Left * dpiScale.DpiScaleX) + 12;
                        int positionY = (int)(window.Top * dpiScale.DpiScaleY) + 12;

                        if (subMsg is PInvoke.SC_MOUSEMENU)
                        {
                            positionX = PInvoke.GET_X_LPARAM(lParam) + 4;
                            positionY = PInvoke.GET_Y_LPARAM(lParam) + 4;
                        }
                        else if (PInvoke.IsZoomed(HWND))
                        {
                            var moniter = PInvoke.MonitorFromWindow(HWND, MONITOR_FROM_FLAGS.MONITOR_DEFAULTTONEAREST);

                            var mi = new MONITORINFO
                            {
                                cbSize = (uint)Marshal.SizeOf<MONITORINFO>()
                            };

                            if (PInvoke.GetMonitorInfo(moniter, ref mi))
                            {
                                positionX = mi.rcWork.left + 12;
                                positionY = mi.rcWork.top + 12;
                            }
                        }

                        var menu = PInvoke.GetSystemMenu(HWND, false);

                        nint cmd = PInvoke.TrackPopupMenu(menu,
                            uFlags: Windows.Win32.UI.WindowsAndMessaging.TRACK_POPUP_MENU_FLAGS.TPM_LEFTALIGN |
                            Windows.Win32.UI.WindowsAndMessaging.TRACK_POPUP_MENU_FLAGS.TPM_RIGHTBUTTON |
                            Windows.Win32.UI.WindowsAndMessaging.TRACK_POPUP_MENU_FLAGS.TPM_RETURNCMD,
                            x: positionX,
                            y: positionY,
                            nReserved: 0,
                            hWnd: HWND);

                        PInvoke.PostMessage(HWND, PInvoke.WM_SYSCOMMAND, new WPARAM((nuint)cmd), new LPARAM());
                        handled = true;
                    }
                    ; break;
                case PInvoke.WM_NCCALCSIZE:
                    handled = true;
                    if (wParam == 1)
                    {
                        double borderWidth = SystemParameters.BorderWidth;
                        DpiScale dpiScale = VisualTreeHelper.GetDpi(window);

                        NCCALCSIZE_PARAMS* param = (NCCALCSIZE_PARAMS*)lParam;

                        if (!PInvoke.IsZoomed(new HWND(hwnd)))
                        {
                            param->rgrc._0.left += (int)(borderWidth * dpiScale.DpiScaleX + 0.5);
                            param->rgrc._0.top += (int)(borderWidth * dpiScale.DpiScaleY + 0.5);
                            param->rgrc._0.right -= (int)(borderWidth * dpiScale.DpiScaleX + 0.5);
                            param->rgrc._0.bottom -= (int)(borderWidth * dpiScale.DpiScaleY + 0.5);

                            return new nint(PInvoke.WVR_REDRAW);
                        }
                        else
                        {
                            var moniter = PInvoke.MonitorFromRect(param->rgrc._0, MONITOR_FROM_FLAGS.MONITOR_DEFAULTTONEAREST);

                            var mi = new MONITORINFO
                            {
                                cbSize = (uint)Marshal.SizeOf<MONITORINFO>()
                            };

                            if (!PInvoke.GetMonitorInfo(moniter, ref mi))
                            {
                                break;
                            }

                            RECT rECT = mi.rcWork;
                            {
                                rECT.left += (int)(borderWidth * dpiScale.DpiScaleX + 0.5);
                                rECT.top += (int)(borderWidth * dpiScale.DpiScaleY + 0.5);
                                rECT.right -= (int)(borderWidth * dpiScale.DpiScaleX + 0.5);
                                rECT.bottom -= (int)(borderWidth * dpiScale.DpiScaleY + 0.5);
                            }
                            param->rgrc._0 = rECT;

                            return nint.Zero;
                        }
                    }
                    break;
                case PInvoke.WM_NCHITTEST:
                    uint ht = WindowHitNCResizeBorder(hwnd, lParam);
                    if (ht != 0)
                    {
                        handled = true;
                        return new nint(ht);
                    }
                    break;
            }
            return nint.Zero;
        }

        /// <summary>
        /// 命中测试窗口的可缩放边框，返回对应的 HTxxx 命中码。
        /// </summary>
        /// <param name="hwnd">被命中测试的窗口句柄。</param>
        /// <param name="lParam">WM_NCHITTEST 的 lParam，低字为屏幕 X、高字为屏幕 Y。</param>
        /// <returns>边框或角落对应的 HTxxx 值；不在边框区域时返回 0。</returns>
        private uint WindowHitNCResizeBorder(IntPtr hwnd, LPARAM lParam)
        {
            // 最大化或不可缩放时不需要可拖拽边框
            if (PInvoke.IsZoomed(new HWND(hwnd)))
                return 0;

            if (window.ResizeMode is ResizeMode.NoResize or ResizeMode.CanMinimize)
                return 0;

            HWND hWnd = new HWND(hwnd);

            int positionX = PInvoke.GET_X_LPARAM(lParam);
            int positionY = PInvoke.GET_Y_LPARAM(lParam);

            // 屏幕坐标转换为客户区坐标，便于和窗口实际尺寸比较
            var pt = window.PointFromScreen(new Point(positionX, positionY));

            DpiScale dpiScale = VisualTreeHelper.GetDpi(window);

            // 抓取区域至少 8 像素，避免边框过窄导致难以拖拽
            int borderWidthX = Math.Max((int)(SystemParameters.BorderWidth * dpiScale.DpiScaleX + 0.5), 4);
            int borderWidthY = Math.Max((int)(SystemParameters.BorderWidth * dpiScale.DpiScaleY + 0.5), 4);

            int width = (int)(window.ActualWidth);
            int height = (int)(window.ActualHeight);

            bool left = pt.X < borderWidthX;
            bool right = pt.X >= width - borderWidthX;
            bool top = pt.Y < borderWidthY - 2;
            bool bottom = pt.Y >= height - borderWidthY;

            // 角落优先于单边，否则角落会被判定成边而无法斜向拖拽
            if (top && left)
                return PInvoke.HTTOPLEFT;
            if (top && right)
                return PInvoke.HTTOPRIGHT;
            if (bottom && left)
                return PInvoke.HTBOTTOMLEFT;
            if (bottom && right)
                return PInvoke.HTBOTTOMRIGHT;
            if (left)
                return PInvoke.HTLEFT;
            if (right)
                return PInvoke.HTRIGHT;
            if (top)
                return PInvoke.HTTOP;
            if (bottom)
                return PInvoke.HTBOTTOM;

            return 0;
        }

        public void Dispose()
        {
            var hwndSrc = (HwndSource)HwndSource.FromVisual(window);

            if (hwndSrc is null)
                return;

            hwndSrc.CompositionTarget.BackgroundColor = SystemParameters.WindowGlassColor;

            hwndSrc.RemoveHook(WindowStyleWndProc);
        }
    }
}
