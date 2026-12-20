using System;
using System.Diagnostics;
using System.Runtime.Intrinsics.Arm;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using Windows.Win32;
using Windows.Win32.Foundation;

namespace ModernWpf.Controls.Primitives
{
    [TemplatePart(Name = MinimizeButtonName, Type = typeof(TitleBarButton))]
    [TemplatePart(Name = MaximizeButtonName, Type = typeof(TitleBarButton))]
    [TemplatePart(Name = CloseButtonName, Type = typeof(TitleBarButton))]
    [TemplatePart(Name = LeftSystemOverlayName, Type = typeof(FrameworkElement))]
    [TemplatePart(Name = RightSystemOverlayName, Type = typeof(FrameworkElement))]
    [StyleTypedProperty(Property = nameof(ButtonStyle), StyleTargetType = typeof(TitleBarButton))]
    public class TitleBarControl : Control
    {
        private const string MinimizeButtonName = "MinimizeButton";
        private const string MaximizeButtonName = "MaximizeRestoreButton";
        private const string CloseButtonName = "CloseButton";

        private const string LeftSystemOverlayName = "PART_LeftSystemOverlay";
        private const string RightSystemOverlayName = "PART_RightSystemOverlay";

        /// <summary>
        /// 关联的宿主窗口，用于订阅 SourceInitialized 事件获取 HWND。
        /// </summary>
        private Window? _parentWindow;

        /// <summary>
        /// 指向宿主窗口的 HwndSource，用于挂接消息钩子。
        /// </summary>
        private HwndSource? _hwndSource;

        static TitleBarControl()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(TitleBarControl),
                new FrameworkPropertyMetadata(typeof(TitleBarControl)));
        }

        public TitleBarControl()
        {
            CommandBindings.Add(new CommandBinding(SystemCommands.MinimizeWindowCommand, MinimizeWindow));
            CommandBindings.Add(new CommandBinding(SystemCommands.MaximizeWindowCommand, MaximizeWindow));
            CommandBindings.Add(new CommandBinding(SystemCommands.RestoreWindowCommand, RestoreWindow));
            CommandBindings.Add(new CommandBinding(SystemCommands.CloseWindowCommand, CloseWindow));

            SetInsideTitleBar(this, true);
        }

        #region IsActive

        public static readonly DependencyProperty IsActiveProperty =
            DependencyProperty.Register(
                nameof(IsActive),
                typeof(bool),
                typeof(TitleBarControl),
                new PropertyMetadata(false));

        public bool IsActive
        {
            get => (bool)GetValue(IsActiveProperty);
            set => SetValue(IsActiveProperty, value);
        }

        #endregion

        #region InactiveBackground

        public static readonly DependencyProperty InactiveBackgroundProperty =
            TitleBar.InactiveBackgroundProperty.AddOwner(typeof(TitleBarControl));

        public Brush InactiveBackground
        {
            get => (Brush)GetValue(InactiveBackgroundProperty);
            set => SetValue(InactiveBackgroundProperty, value);
        }

        #endregion

        #region InactiveForeground

        public static readonly DependencyProperty InactiveForegroundProperty =
            TitleBar.InactiveForegroundProperty.AddOwner(typeof(TitleBarControl));

        public Brush InactiveForeground
        {
            get => (Brush)GetValue(InactiveForegroundProperty);
            set => SetValue(InactiveForegroundProperty, value);
        }

        #endregion

        #region ButtonStyle

        public static readonly DependencyProperty ButtonStyleProperty =
            TitleBar.ButtonStyleProperty.AddOwner(typeof(TitleBarControl));

        public Style ButtonStyle
        {
            get => (Style)GetValue(ButtonStyleProperty);
            set => SetValue(ButtonStyleProperty, value);
        }

        #endregion

        #region Title

        public static readonly DependencyProperty TitleProperty =
            DependencyProperty.Register(
                nameof(Title),
                typeof(string),
                typeof(TitleBarControl),
                new PropertyMetadata(string.Empty));

        public string Title
        {
            get => (string)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        #endregion

        #region Icon

        public static readonly DependencyProperty IconProperty =
            DependencyProperty.Register(
                nameof(Icon),
                typeof(ImageSource),
                typeof(TitleBarControl),
                new PropertyMetadata(OnIconChanged));

        public ImageSource Icon
        {
            get => (ImageSource)GetValue(IconProperty);
            set => SetValue(IconProperty, value);
        }

        private static void OnIconChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((TitleBarControl)d).UpdateActualIcon();
        }

        #endregion

        #region ActualIcon

        private static readonly DependencyPropertyKey ActualIconPropertyKey =
            DependencyProperty.RegisterReadOnly(
                nameof(ActualIcon),
                typeof(ImageSource),
                typeof(TitleBarControl),
                null);

        public static readonly DependencyProperty ActualIconProperty =
            ActualIconPropertyKey.DependencyProperty;

        public ImageSource ActualIcon
        {
            get => (ImageSource)GetValue(ActualIconProperty);
            private set => SetValue(ActualIconPropertyKey, value);
        }

        private void UpdateActualIcon()
        {
            if (Icon != null)
            {
                ActualIcon = Icon;
            }
            else
            {
                ImageSource? actualIcon = null;

                var smallIconHandle = new IntPtr[1];
                IconHelper.GetDefaultIconHandles(null!, smallIconHandle);
                var smallIcon = smallIconHandle[0];
                if (smallIcon != IntPtr.Zero)
                {
                    try
                    {
                        actualIcon = Imaging.CreateBitmapSourceFromHIcon(smallIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    }
                    finally
                    {
                        IconHelper.DestroyIcon(smallIcon);
                    }
                }

                if (actualIcon is null)
                {
                    return;
                }
                ActualIcon = actualIcon;
            }
        }

        #endregion

        #region IsIconVisible

        public static readonly DependencyProperty IsIconVisibleProperty =
            TitleBar.IsIconVisibleProperty.AddOwner(typeof(TitleBarControl));

        public bool IsIconVisible
        {
            get => (bool)GetValue(IsIconVisibleProperty);
            set => SetValue(IsIconVisibleProperty, value);
        }

        #endregion

        #region ExtendViewIntoTitleBar

        public static readonly DependencyProperty ExtendViewIntoTitleBarProperty =
            TitleBar.ExtendViewIntoTitleBarProperty.AddOwner(typeof(TitleBarControl));

        public bool ExtendViewIntoTitleBar
        {
            get => (bool)GetValue(ExtendViewIntoTitleBarProperty);
            set => SetValue(ExtendViewIntoTitleBarProperty, value);
        }

        #endregion

        #region InsideTitleBar

        internal static readonly DependencyProperty InsideTitleBarProperty =
            DependencyProperty.RegisterAttached(
                "InsideTitleBar",
                typeof(bool),
                typeof(TitleBarControl),
                new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

        internal static bool GetInsideTitleBar(UIElement element)
        {
            return (bool)element.GetValue(InsideTitleBarProperty);
        }

        internal static void SetInsideTitleBar(UIElement element, bool value)
        {
            element.SetValue(InsideTitleBarProperty, value);
        }

        #endregion

        private FrameworkElement? LeftSystemOverlay { get; set; }

        private FrameworkElement? RightSystemOverlay { get; set; }

        /// <summary>
        /// 标题栏的最小化按钮，取自模板中名为 MinimizeButton 的部件。
        /// </summary>
        private TitleBarButton? MinimizeButton { get; set; }

        /// <summary>
        /// 标题栏的最大化/还原切换按钮，取自模板中名为 MaximizeRestoreButton 的部件。
        /// </summary>
        private TitleBarButton? MaximizeRestoreButton { get; set; }

        /// <summary>
        /// 标题栏的关闭按钮，取自模板中名为 CloseButton 的部件。
        /// </summary>
        private TitleBarButton? CloseButton { get; set; }

        public override void OnApplyTemplate()
        {

            if (MaximizeRestoreButton != null)
            {
                MaximizeRestoreButton.IsEnabledChanged -= MaximizeRestoreButton_IsEnabledChanged;
            }

            if (MinimizeButton != null)
            {
                MinimizeButton.IsEnabledChanged -= MinimizeButton_IsEnabledChanged;
            }

            if (LeftSystemOverlay != null)
            {
                LeftSystemOverlay.SizeChanged -= OnLeftSystemOverlaySizeChanged;
            }

            if (RightSystemOverlay != null)
            {
                RightSystemOverlay.SizeChanged -= OnRightSystemOverlaySizeChanged;
            }

            base.OnApplyTemplate();

            
            LeftSystemOverlay = GetTemplateChild(LeftSystemOverlayName) as FrameworkElement;
            RightSystemOverlay = GetTemplateChild(RightSystemOverlayName) as FrameworkElement;

            // 三个窗口控制按钮，模板中分别命名为 MinimizeButton / MaximizeRestoreButton / CloseButton
            MinimizeButton = GetTemplateChild(MinimizeButtonName) as TitleBarButton;
            MaximizeRestoreButton = GetTemplateChild(MaximizeButtonName) as TitleBarButton;
            CloseButton = GetTemplateChild(CloseButtonName) as TitleBarButton;

            if (MaximizeRestoreButton != null)
            {
                MaximizeRestoreButton.IsEnabledChanged += MaximizeRestoreButton_IsEnabledChanged;
                UpdateWindowMaximizeAbility(_parentWindow?.ResizeMode is ResizeMode.CanResize or ResizeMode.CanResizeWithGrip);
            }

            if (MinimizeButton != null)
            {
                MinimizeButton.IsEnabledChanged += MinimizeButton_IsEnabledChanged;
                UpdateWindowMinimizeAbility(MinimizeButton.IsEnabled);
            }

            if (LeftSystemOverlay != null)
            {
                LeftSystemOverlay.SizeChanged += OnLeftSystemOverlaySizeChanged;
                UpdateSystemOverlayLeftInset(LeftSystemOverlay.ActualWidth);
            }

            if (RightSystemOverlay != null)
            {
                RightSystemOverlay.SizeChanged += OnRightSystemOverlaySizeChanged;
                UpdateSystemOverlayRightInset(RightSystemOverlay.ActualWidth);
            }
        }

        private void MaximizeRestoreButton_IsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (_parentWindow is null)
                return;

            UpdateWindowMaximizeAbility(e.NewValue is true);
        }

        private void MinimizeButton_IsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (_parentWindow is null)
                return;

            UpdateWindowMinimizeAbility(e.NewValue is true);
        }

        protected override void OnInitialized(EventArgs e)
        {
            UpdateActualIcon();
            base.OnInitialized(e);
        }

        protected override void OnVisualParentChanged(DependencyObject oldParent)
        {
            base.OnVisualParentChanged(oldParent);

            var newWindow = TemplatedParent as Window;
            if (_parentWindow != newWindow)
            {
                UnsetWindow();
                _parentWindow = newWindow;
                SetWindow(newWindow);
            }
        }

        /// <summary>
        /// 为自身创建 HwndSource 并挂接到宿主窗口的消息循环。
        /// </summary>
        /// <param name="window">宿主窗口，可为 null。</param>
        private void SetWindow(Window? window)
        {
            if (window == null)
            {
                return;
            }

            // 窗口尚未创建句柄时延迟到 SourceInitialized 再挂接
            var hwnd = new WindowInteropHelper(window).Handle;

            if (hwnd != IntPtr.Zero)
            {
                AttachHwndSource(hwnd);
            }
            else
            {
                window.SourceInitialized += OnWindowSourceInitialized;
            }
        }

        /// <summary>
        /// 解除窗口订阅并释放当前的 HwndSource。
        /// </summary>
        private void UnsetWindow()
        {
            if (_parentWindow != null)
            {
                _parentWindow.SourceInitialized -= OnWindowSourceInitialized;
            }

            if (_hwndSource != null)
            {
                _hwndSource.RemoveHook(new HwndSourceHook(WindowFilterMessage));
                _hwndSource.Dispose();
                _hwndSource = null;
            }
        }

        private void OnWindowSourceInitialized(object? sender, EventArgs e)
        {
            if (_parentWindow == null)
            {
                return;
            }

            _parentWindow.SourceInitialized -= OnWindowSourceInitialized;
            AttachHwndSource(new WindowInteropHelper(_parentWindow).Handle);
        }

        /// <summary>
        /// 依据窗口句柄建立 HwndSource 并添加消息钩子。
        /// </summary>
        /// <param name="hwnd">宿主窗口句柄。</param>
        private void AttachHwndSource(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero)
            {
                return;
            }

            _hwndSource = HwndSource.FromHwnd(hwnd);
            if (_hwndSource != null)
            {
                _hwndSource.AddHook(new HwndSourceHook(WindowFilterMessage));
            }
        }


        private bool lastAt_SYSMenu = false;
        private TitleBarButton? lastHoverButton;

        /// <summary>
        /// 宿主窗口的消息钩子，供后续处理标题栏相关消息扩展。
        /// </summary>
        /// <param name="hwnd">窗口句柄。</param>
        /// <param name="msg">消息编号。</param>
        /// <param name="wParam">消息参数。</param>
        /// <param name="lParam">消息参数。</param>
        /// <param name="handled">是否已处理。</param>
        /// <returns>消息处理结果。</returns>
        private unsafe IntPtr WindowFilterMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            switch ((uint)msg)
            {
                case PInvoke.WM_SYSCOMMAND when VisualTreeHelper.GetDpi(_parentWindow) is var dp:
                    {
                        uint subMsg = (uint)(wParam & 0xFFF0);

                        if (subMsg is not (PInvoke.SC_KEYMENU or PInvoke.SC_MOUSEMENU))
                            break;

                        int positionX = (int)(_parentWindow!.Left * dp.DpiScaleX) + 12;
                        int positionY = (int)(_parentWindow!.Top * dp.DpiScaleY) + 12;

                        if (subMsg is PInvoke.SC_MOUSEMENU)
                        {
                            positionX = PInvoke.GET_X_LPARAM(lParam);
                            positionY = PInvoke.GET_Y_LPARAM(lParam);
                        }

                        var menu = PInvoke.GetSystemMenu(new HWND(hwnd), false);

                        nint cmd = PInvoke.TrackPopupMenu(menu,
                            uFlags: Windows.Win32.UI.WindowsAndMessaging.TRACK_POPUP_MENU_FLAGS.TPM_LEFTALIGN |
                            Windows.Win32.UI.WindowsAndMessaging.TRACK_POPUP_MENU_FLAGS.TPM_RIGHTBUTTON |
                            Windows.Win32.UI.WindowsAndMessaging.TRACK_POPUP_MENU_FLAGS.TPM_RETURNCMD,
                            x: positionX,
                            y: positionY,
                            nReserved: 0,
                            hWnd: new HWND(hwnd));

                        PInvoke.PostMessage(new HWND(hwnd), PInvoke.WM_SYSCOMMAND, new WPARAM((nuint)cmd), new LPARAM());
                        handled = true;
                    }
                    ;break;
                case PInvoke.WM_NCMOUSELEAVE:
                    {
                        lastHoverButton?.SetValue(TitleBar.HitMouseOverProperty, false);
                        lastHoverButton = null;
                        lastAt_SYSMenu = false;
                    }
                    ;break;
                case PInvoke.WM_NCLBUTTONUP:
                    {
                        if (lastHoverButton != null)
                        { 
                            if (lastHoverButton is FrameworkElement fe &&
                                UIElementAutomationPeer.CreatePeerForElement(fe) is { } controlPeer)
                            {
                                // 借助自动化 Peer 触发点击，与辅助功能路径保持一致
                                if (controlPeer.IsEnabled() &&
                                    controlPeer.GetPattern(PatternInterface.Invoke) is IInvokeProvider invokeProvider)
                                {
                                    invokeProvider.Invoke();
                                    handled = true;
                                    goto case PInvoke.WM_NCMOUSELEAVE;
                                }
                            }
                        }
                    }
                    break;
                case PInvoke.WM_NCLBUTTONDOWN:
                    if (lastHoverButton != null)
                    {
                        lastHoverButton.SetValue(TitleBar.HitPressedProperty, true);
                        handled = true;
                        return new IntPtr((uint)lastHoverButton.GetValue(TitleBar.HitResultProperty));
                    }
                    break;
                case PInvoke.WM_NCRBUTTONUP:
                    if (lastAt_SYSMenu)
                    {
                        int positionX = PInvoke.GET_X_LPARAM(lParam);
                        int positionY = PInvoke.GET_Y_LPARAM(lParam);

                        var menu = PInvoke.GetSystemMenu(new HWND(hwnd), false);

                        nint puk = PInvoke.TrackPopupMenu(menu,
                            uFlags: Windows.Win32.UI.WindowsAndMessaging.TRACK_POPUP_MENU_FLAGS.TPM_LEFTALIGN |
                            Windows.Win32.UI.WindowsAndMessaging.TRACK_POPUP_MENU_FLAGS.TPM_RIGHTBUTTON |
                            Windows.Win32.UI.WindowsAndMessaging.TRACK_POPUP_MENU_FLAGS.TPM_RETURNCMD,
                            x: positionX,
                            y: positionY,
                            nReserved: 0,
                            hWnd: new HWND(hwnd));

                        PInvoke.PostMessage(new HWND(hwnd), PInvoke.WM_SYSCOMMAND, new WPARAM((nuint)puk), new LPARAM());
                        handled = true;
                    }
                    ;break;
                case PInvoke.WM_NCHITTEST:
                    {
                        var control = GetUnderMouseControl(lParam);

                        if (control != null)
                        {
                            var hitResult = (uint)control.GetValue(TitleBar.HitResultProperty);

                            if (IsActionButton(hitResult))
                            {
                                control = GetActionButton(hitResult);

                                if (lastHoverButton != control)
                                {
                                    control?.SetValue(TitleBar.HitMouseOverProperty, true);
                                    lastHoverButton?.SetValue(TitleBar.HitMouseOverProperty, false);
                                    lastHoverButton = control as TitleBarButton;
                                }

                                lastAt_SYSMenu = false;

                                handled = true;
                                return new IntPtr(hitResult);
                            }
                            else 
                            {
                                if (lastHoverButton != null)
                                {
                                    lastHoverButton?.SetValue(TitleBar.HitMouseOverProperty, false);
                                    lastHoverButton = null;
                                }
                                lastAt_SYSMenu = hitResult is PInvoke.HTSYSMENU;

                                handled = true;
                                return new IntPtr(hitResult);
                            }
                        }
                        break;
                    }
            }
            
            return IntPtr.Zero;
        }

        private TitleBarButton? GetActionButton(uint ht)
        {
            switch (ht)
            {
                case PInvoke.HTMAXBUTTON:
                    return MaximizeRestoreButton;
                case PInvoke.HTMINBUTTON:
                    return MinimizeButton;
                case PInvoke.HTCLOSE:
                    return CloseButton;
            }
            return default;
        }

        private bool IsActionButton(uint ht) => ht is (PInvoke.HTMAXBUTTON or PInvoke.HTCLOSE or PInvoke.HTMINBUTTON);

        private DependencyObject? GetUnderMouseControl(IntPtr lParam)
        {
            int positionX = PInvoke.GET_X_LPARAM(lParam);
            int positionY = PInvoke.GET_Y_LPARAM(lParam);

            // 屏幕坐标先转换到本控件的坐标空间
            var point = PointFromScreen(new Point(positionX, positionY));

            // 命中判定限定在本控件范围内，落在范围外则交还系统默认处理
            if (point.X >= 0 && point.X <= ActualWidth &&
                point.Y >= 0 && point.Y <= ActualHeight)
            {
                if (_parentWindow?.InputHitTest(point) is not DependencyObject control)
                {
                    return null;
                }

                return control;
            }
            return null;
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);

            Debug.Assert(TemplatedParent is Window);
            if (TemplatedParent is Window window)
            {
                TitleBar.SetHeight(window, sizeInfo.NewSize.Height);
            }
        }

        private void OnLeftSystemOverlaySizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateSystemOverlayLeftInset(e.NewSize.Width);
        }

        private void OnRightSystemOverlaySizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateSystemOverlayRightInset(e.NewSize.Width);
        }

        private void UpdateSystemOverlayLeftInset(double value)
        {
            Debug.Assert(TemplatedParent is Window);
            if (TemplatedParent is Window window)
            {
                TitleBar.SetSystemOverlayLeftInset(window, value);
            }
        }

        private void UpdateSystemOverlayRightInset(double value)
        {
            Debug.Assert(TemplatedParent is Window);
            if (TemplatedParent is Window window)
            {
                TitleBar.SetSystemOverlayRightInset(window, value);
            }
        }

        private void UpdateWindowMaximizeAbility(bool value)
        {
            var hwnd = new WindowInteropHelper(_parentWindow).EnsureHandle();

            int style = PInvoke.GetWindowLong(new HWND(hwnd), Windows.Win32.UI.WindowsAndMessaging.WINDOW_LONG_PTR_INDEX.GWL_STYLE);

            // WS_MAXIMIZEBOX(0x00010000)：只改动这一位，其余样式位必须保持原值，
            // 否则会连带抹掉 WS_CAPTION 等样式，窗口边框与标题区会整体失效。
            if (value)
            {
                style |= (0x00010000 | 0x00040000);
            }
            else
            {
                style &= ~0x00010000;
                style &= ~0x00040000;
            }
            PInvoke.SetWindowLong(new HWND(hwnd), Windows.Win32.UI.WindowsAndMessaging.WINDOW_LONG_PTR_INDEX.GWL_STYLE, style);

            var menu = PInvoke.GetSystemMenu(new HWND(hwnd), false);

            PInvoke.EnableMenuItem(menu, PInvoke.SC_SIZE, value ?
              Windows.Win32.UI.WindowsAndMessaging.MENU_ITEM_FLAGS.MF_ENABLED :
              Windows.Win32.UI.WindowsAndMessaging.MENU_ITEM_FLAGS.MF_DISABLED);

            PInvoke.EnableMenuItem(menu, PInvoke.SC_MAXIMIZE, value ?
                Windows.Win32.UI.WindowsAndMessaging.MENU_ITEM_FLAGS.MF_ENABLED :
                Windows.Win32.UI.WindowsAndMessaging.MENU_ITEM_FLAGS.MF_DISABLED);

            var wc = (WindowChrome)WindowChrome.GetWindowChrome(_parentWindow).Clone();

            wc.ResizeBorderThickness = new Thickness(value ? 4d : 0d);

            WindowChrome.SetWindowChrome(_parentWindow, wc);
        }

        /// <summary>
        /// 切换窗口的最小化能力：同步 WS_MINIMIZEBOX 样式位与系统菜单中的「最小化」项。
        /// </summary>
        /// <param name="value">true 允许最小化；false 禁止最小化。</param>
        private void UpdateWindowMinimizeAbility(bool value)
        {
            var hwnd = new WindowInteropHelper(_parentWindow).EnsureHandle();

            int style = PInvoke.GetWindowLong(new HWND(hwnd), Windows.Win32.UI.WindowsAndMessaging.WINDOW_LONG_PTR_INDEX.GWL_STYLE);

            // WS_MINIMIZEBOX(0x00020000)：只改动这一位，其余样式位必须保持原值，
            // 否则会连带抹掉 WS_CAPTION 等样式，窗口边框与标题区会整体失效。
            if (value)
            {
                style |= 0x00020000;
            }
            else
            {
                style &= ~0x00020000;
            }
            PInvoke.SetWindowLong(new HWND(hwnd), Windows.Win32.UI.WindowsAndMessaging.WINDOW_LONG_PTR_INDEX.GWL_STYLE, style);

            var menu = PInvoke.GetSystemMenu(new HWND(hwnd), false);

            PInvoke.EnableMenuItem(menu, PInvoke.SC_MINIMIZE, value ?
                Windows.Win32.UI.WindowsAndMessaging.MENU_ITEM_FLAGS.MF_ENABLED :
                Windows.Win32.UI.WindowsAndMessaging.MENU_ITEM_FLAGS.MF_DISABLED);
        }

        private void MinimizeWindow(object sender, ExecutedRoutedEventArgs e)
        {
            if (TemplatedParent is Window window)
            {
                SystemCommands.MinimizeWindow(window);
            }
        }

        private void MaximizeWindow(object sender, ExecutedRoutedEventArgs e)
        {
            if (TemplatedParent is Window window)
            {
                SystemCommands.MaximizeWindow(window);
            }
        }

        private void RestoreWindow(object sender, ExecutedRoutedEventArgs e)
        {
            if (TemplatedParent is Window window)
            {
                SystemCommands.RestoreWindow(window);
            }
        }

        private void CloseWindow(object sender, ExecutedRoutedEventArgs e)
        {
            if (TemplatedParent is Window window)
            {
                SystemCommands.CloseWindow(window);
            }
        }

    }
}
