using ModernWpf.Controls.Primitives;
using System.Windows;
using System.Windows.Media;
using Windows.Win32;

namespace ModernWpf.Controls
{
    public static class TitleBar
    {
        private const string StylePropertyName = "Style";
        private const string ButtonStylePropertyName = "ButtonStyle";

        public static uint HT_CLIENT { get; } = PInvoke.HTCLIENT;

        public static uint HT_SYSMENU { get; } = PInvoke.HTSYSMENU;

        public static uint HT_CAPTION { get; } = PInvoke.HTCAPTION;

        public static uint HT_MINBUTTON { get; } = PInvoke.HTMINBUTTON;

        public static uint HT_MAXBUTTON { get; } = PInvoke.HTMAXBUTTON;

        public static uint HT_CLOSE { get; } = PInvoke.HTCLOSE;

        public static uint HTBOTTOMRIGHT { get; } = PInvoke.HTBOTTOMRIGHT;

        public static uint HTBOTTOMLEFT { get; } = PInvoke.HTBOTTOMLEFT;

        public static uint HTBOTTOM { get; } = PInvoke.HTBOTTOM;

        public static uint HTRIGHT { get; } = PInvoke.HTRIGHT;

        public static uint HTLEFT { get; } = PInvoke.HTLEFT;

        public static ComponentResourceKey HeightKey { get; } = new ComponentResourceKey(typeof(TitleBar), nameof(HeightKey));

        #region Background

        public static readonly DependencyProperty BackgroundProperty =
            DependencyProperty.RegisterAttached(
                "Background",
                typeof(Brush),
                typeof(TitleBar));

        public static Brush GetBackground(Window window)
        {
            return (Brush)window.GetValue(BackgroundProperty);
        }

        public static void SetBackground(Window window, Brush value)
        {
            window.SetValue(BackgroundProperty, value);
        }

        #endregion

        #region Foreground

        public static readonly DependencyProperty ForegroundProperty =
            DependencyProperty.RegisterAttached(
                "Foreground",
                typeof(Brush),
                typeof(TitleBar));

        public static Brush GetForeground(Window window)
        {
            return (Brush)window.GetValue(ForegroundProperty);
        }

        public static void SetForeground(Window window, Brush value)
        {
            window.SetValue(ForegroundProperty, value);
        }

        #endregion

        #region InactiveBackground

        public static readonly DependencyProperty InactiveBackgroundProperty =
            DependencyProperty.RegisterAttached(
                "InactiveBackground",
                typeof(Brush),
                typeof(TitleBar));

        public static Brush GetInactiveBackground(Window window)
        {
            return (Brush)window.GetValue(InactiveBackgroundProperty);
        }

        public static void SetInactiveBackground(Window window, Brush value)
        {
            window.SetValue(InactiveBackgroundProperty, value);
        }

        #endregion

        #region InactiveForeground

        public static readonly DependencyProperty InactiveForegroundProperty =
            DependencyProperty.RegisterAttached(
                "InactiveForeground",
                typeof(Brush),
                typeof(TitleBar));

        public static Brush GetInactiveForeground(Window window)
        {
            return (Brush)window.GetValue(InactiveForegroundProperty);
        }

        public static void SetInactiveForeground(Window window, Brush value)
        {
            window.SetValue(InactiveForegroundProperty, value);
        }

        #endregion

        #region Style

        public static readonly DependencyProperty StyleProperty =
            DependencyProperty.RegisterAttached(
                StylePropertyName,
                typeof(Style),
                typeof(TitleBar));

        public static Style GetStyle(Window window)
        {
            return (Style)window.GetValue(StyleProperty);
        }

        public static void SetStyle(Window window, Style value)
        {
            window.SetValue(StyleProperty, value);
        }

        #endregion

        #region ButtonStyle

        public static readonly DependencyProperty ButtonStyleProperty =
            DependencyProperty.RegisterAttached(
                ButtonStylePropertyName,
                typeof(Style),
                typeof(TitleBar));

        public static Style GetButtonStyle(Window window)
        {
            return (Style)window.GetValue(ButtonStyleProperty);
        }

        public static void SetButtonStyle(Window window, Style value)
        {
            window.SetValue(ButtonStyleProperty, value);
        }

        #endregion

        #region IsIconVisible

        public static readonly DependencyProperty IsIconVisibleProperty =
            DependencyProperty.RegisterAttached(
                "IsIconVisible",
                typeof(bool),
                typeof(TitleBar),
                new PropertyMetadata(false));

        public static bool GetIsIconVisible(Window window)
        {
            return (bool)window.GetValue(IsIconVisibleProperty);
        }

        public static void SetIsIconVisible(Window window, bool value)
        {
            window.SetValue(IsIconVisibleProperty, value);
        }

        #endregion

        #region ExtendViewIntoTitleBar

        public static readonly DependencyProperty ExtendViewIntoTitleBarProperty =
            DependencyProperty.RegisterAttached(
                "ExtendViewIntoTitleBar",
                typeof(bool),
                typeof(TitleBar),
                new PropertyMetadata(false));

        public static bool GetExtendViewIntoTitleBar(Window window)
        {
            return (bool)window.GetValue(ExtendViewIntoTitleBarProperty);
        }

        public static void SetExtendViewIntoTitleBar(Window window, bool value)
        {
            window.SetValue(ExtendViewIntoTitleBarProperty, value);
        }

        #endregion

        #region SystemOverlayLeftInset

        internal static readonly DependencyPropertyKey SystemOverlayLeftInsetPropertyKey =
            DependencyProperty.RegisterAttachedReadOnly(
                "SystemOverlayLeftInset",
                typeof(double),
                typeof(TitleBar),
                new PropertyMetadata(0d));

        public static readonly DependencyProperty SystemOverlayLeftInsetProperty =
            SystemOverlayLeftInsetPropertyKey.DependencyProperty;

        public static double GetSystemOverlayLeftInset(Window window)
        {
            return (double)window.GetValue(SystemOverlayLeftInsetProperty);
        }

        internal static void SetSystemOverlayLeftInset(Window window, double value)
        {
            window.SetValue(SystemOverlayLeftInsetPropertyKey, value);
        }

        #endregion

        #region SystemOverlayRightInset

        internal static readonly DependencyPropertyKey SystemOverlayRightInsetPropertyKey =
            DependencyProperty.RegisterAttachedReadOnly(
                "SystemOverlayRightInset",
                typeof(double),
                typeof(TitleBar),
                new PropertyMetadata(0d));

        public static readonly DependencyProperty SystemOverlayRightInsetProperty =
            SystemOverlayRightInsetPropertyKey.DependencyProperty;

        public static double GetSystemOverlayRightInset(Window window)
        {
            return (double)window.GetValue(SystemOverlayRightInsetProperty);
        }

        internal static void SetSystemOverlayRightInset(Window window, double value)
        {
            window.SetValue(SystemOverlayRightInsetPropertyKey, value);
        }

        #endregion

        #region Height

        internal static readonly DependencyProperty HeightProperty =
            DependencyProperty.RegisterAttached(
                "Height",
                typeof(double),
                typeof(TitleBar),
                new PropertyMetadata(32d));

        public static double GetHeight(Window window)
        {
            return (double)window.GetValue(HeightProperty);
        }

        public static void SetHeight(Window window, double value)
        {
            window.SetValue(HeightProperty, value);
        }

        #endregion

        #region HitResult

        internal static readonly DependencyProperty HitResultProperty =
            DependencyProperty.RegisterAttached(
                "HitResult",
                typeof(uint),
                typeof(TitleBar),
                new FrameworkPropertyMetadata(0u,FrameworkPropertyMetadataOptions.Inherits));

        public static uint GetHitResult(UIElement window)
        {
            return (uint)window.GetValue(HitResultProperty);
        }

        public static void SetHitResult(UIElement window, uint value)
        {
            window.SetValue(HitResultProperty, value);
        }

        #endregion

        #region HitMouseOver
        internal static readonly DependencyProperty HitMouseOverProperty =
           DependencyProperty.RegisterAttached(
               "HitMouseOver",
               typeof(bool),
               typeof(TitleBar),
               new FrameworkPropertyMetadata(false, OnHitMouseOverChanged));

        public static void OnHitMouseOverChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (e.NewValue is false)
            {
                if (d is Primitives.TitleBarButton tb)
                {
                    tb.SetValue(HitPressedProperty, false);
                }
            }
        }

        public static bool GetHitMouseOver(TitleBarButton window)
        {
            return (bool)window.GetValue(HitMouseOverProperty);
        }

        public static void SetHitMouseOver(TitleBarButton window, bool value)
        {
            window.SetValue(HitMouseOverProperty, value);
        }
        #endregion

        #region HitPressed
        internal static readonly DependencyProperty HitPressedProperty =
           DependencyProperty.RegisterAttached(
               "HitPressed",
               typeof(bool),
               typeof(TitleBar),
               new FrameworkPropertyMetadata(false));

        public static bool GetHitPressed(Primitives.TitleBarButton window)
        {
            return (bool)window.GetValue(HitPressedProperty);
        }

        public static void SetHitPressed(Primitives.TitleBarButton window, bool value)
        {
            window.SetValue(HitPressedProperty, value);
        }
        #endregion
    }
}
