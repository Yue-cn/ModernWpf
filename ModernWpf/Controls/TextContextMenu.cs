using ModernWpf.Controls.Primitives;
using System;
using System.Linq;
using System.Reflection.Metadata;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Dwm;
using Windows.Win32.UI.Controls;

namespace ModernWpf.Controls
{
    /// <summary>
    /// 表示一个专用的上下文菜单，其中包含用于编辑文本的命令。
    /// </summary>
    public class TextContextMenu : ContextMenu
    {
        private static readonly ResourceAccessor ResourceAccessor = new ResourceAccessor(typeof(TextContextMenu));

        private static readonly CommandBinding _selectAllBinding;
        private static readonly CommandBinding _undoBinding;
        private static readonly CommandBinding _redoBinding;

        private readonly MenuItem _proofingMenuItem;

        static TextContextMenu()
        {
            DefaultStyleKeyProperty.OverrideMetadata(
                typeof(TextContextMenu),
                new FrameworkPropertyMetadata(typeof(TextContextMenu)));

            _selectAllBinding = new CommandBinding(ApplicationCommands.SelectAll);
            _selectAllBinding.PreviewCanExecute += OnSelectAllPreviewCanExecute;

            _undoBinding = new CommandBinding(ApplicationCommands.Undo);
            _undoBinding.PreviewCanExecute += OnUndoRedoPreviewCanExecute;

            _redoBinding = new CommandBinding(ApplicationCommands.Redo);
            _redoBinding.PreviewCanExecute += OnUndoRedoPreviewCanExecute;
        }

        /// <summary>
        /// 初始化 <see cref="TextContextMenu"/> 类的新实例，并预置剪切、复制、粘贴、
        /// 撤销、重做、全选等菜单项。
        /// </summary>
        public TextContextMenu()
        {
            // 拼写建议项始终占位在首项，无拼写错误时折叠，避免菜单项数量动态变化导致位置跳动。
            _proofingMenuItem = new MenuItem();

            Items.Add(_proofingMenuItem);
            Items.Add(new MenuItem
            {
                Command = ApplicationCommands.Cut,
                Icon = new FontIcon { Glyph = "\uE8C6" }
            });
            Items.Add(new MenuItem
            {
                Command = ApplicationCommands.Copy,
                Icon = new FontIcon { Glyph = "\uE8C8" }
            });
            Items.Add(new MenuItem
            {
                Command = ApplicationCommands.Paste,
                Icon = new FontIcon { Glyph = "\uE77F" }
            });
            Items.Add(new MenuItem
            {
                Command = ApplicationCommands.Undo,
                Icon = new FontIcon { Glyph = "\uE7A7" }
            });
            Items.Add(new MenuItem
            {
                Command = ApplicationCommands.Redo,
                Icon = new FontIcon { Glyph = "\uE7A6" }
            });
            Items.Add(new MenuItem
            {
                Command = ApplicationCommands.SelectAll
            });
        }


        #region UsingTextContextMenu

        /// <summary>
        /// 标识 UsingTextContextMenu 附加属性。
        /// 设为 true 后，文本控件会挂载 <see cref="TextContextMenu"/> 所需的命令绑定，
        /// 并在菜单打开时按控件当前状态刷新菜单项的可见性与目标控件。
        /// </summary>
        public static readonly DependencyProperty UsingTextContextMenuProperty =
            DependencyProperty.RegisterAttached(
                "UsingTextContextMenu",
                typeof(bool),
                typeof(TextContextMenu),
                new PropertyMetadata(false, OnUsingTextContextMenuChanged));

        /// <summary>
        /// 读取指定控件是否启用了 <see cref="TextContextMenu"/> 的配套支持。
        /// </summary>
        /// <param name="textControl">要读取属性值的控件。</param>
        /// <returns>为 true 表示已启用配套的文本编辑菜单支持。</returns>
        public static bool GetUsingTextContextMenu(Control textControl)
        {
            return (bool)textControl.GetValue(UsingTextContextMenuProperty);
        }

        /// <summary>
        /// 设置指定控件是否启用 <see cref="TextContextMenu"/> 的配套支持。
        /// </summary>
        /// <param name="textControl">要设置附加属性的控件。</param>
        /// <param name="value">是否启用配套支持。</param>
        public static void SetUsingTextContextMenu(Control textControl, bool value)
        {
            textControl.SetValue(UsingTextContextMenuProperty, value);
        }

        private static void OnUsingTextContextMenuChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var textControl = (Control)d;

            if ((bool)e.NewValue)
            {
                textControl.CommandBindings.Add(_selectAllBinding);
                textControl.CommandBindings.Add(_undoBinding);
                textControl.CommandBindings.Add(_redoBinding);
                textControl.ContextMenuOpening += OnContextMenuOpening;
            }
            else
            {
                textControl.CommandBindings.Remove(_selectAllBinding);
                textControl.CommandBindings.Remove(_undoBinding);
                textControl.CommandBindings.Remove(_redoBinding);
                textControl.ContextMenuOpening -= OnContextMenuOpening;
            }
        }

        #endregion

        /// <summary>
        /// 菜单打开后，若拼写建议项可见则自动展开其子菜单。
        /// </summary>
        /// <param name="e">事件数据。</param>
        protected unsafe override void OnOpened(RoutedEventArgs e)
        {
            this.AddHandler(MenuItem.SubmenuOpenedEvent, new RoutedEventHandler(Item_SubmenuOpened));

            base.OnOpened(e);

            if (_proofingMenuItem.IsVisible)
            {
                _proofingMenuItem.IsSubmenuOpen = true;
            }

            if (Parent is Popup popup)
            {
                var hwndSource = (HwndSource)HwndSource.FromVisual(popup.Child);

                if (hwndSource != null)
                {
                    this.HasDropShadow = !OSVersionHelper.IsWindows11OrGreater;

                    ApplyEffectForSubstance(popup, hwndSource.Handle);
                }
            }

        }

        private void Item_SubmenuOpened(object sender, RoutedEventArgs e)
        {
            if (e.Source is not MenuItem item)
                return;

            if (GetSubmenuPopup(item) is not Popup sub_popup)
            {
                item.IsSubmenuOpen = false;
                return;
            }

            sub_popup.Opened += Popup_Opened;

            if (item.IsSubmenuOpen)
            {
                var hwndSource_sub = (HwndSource)HwndSource.FromVisual(sub_popup.Child);

                if (hwndSource_sub != null)
                {
                    ApplyEffectForSubstance(sub_popup, hwndSource_sub.Handle);
                }
            }
            e.Handled = true;
        }

        private static Popup? GetSubmenuPopup(MenuItem item) => item.GetTemplateChild<Popup>("PART_Popup");

        private void Popup_Opened(object? sender, EventArgs e)
        {
            if (sender is not Popup popup)
                return;

            var hwndSource = (HwndSource)HwndSource.FromVisual(popup.Child);

            if (hwndSource != null)
            {
                ApplyEffectForSubstance(popup, hwndSource.Handle);
            }
        }

        private static unsafe void ApplyEffectForSubstance(Popup popup,nint hWnd)
        {
            var target = popup.Child;

            if (target is FrameworkElement fe)
            {
                if (OSVersionHelper.IsWindows11OrGreater)
                {
                    uint roundType = 0x02;

                    PInvoke.DwmSetWindowAttribute(new HWND(hWnd),
                        dwAttribute: Windows.Win32.Graphics.Dwm.DWMWINDOWATTRIBUTE.DWMWA_WINDOW_CORNER_PREFERENCE,
                        &roundType,
                        (uint)Marshal.SizeOf<uint>());
                }
                else
                {
                    if (target is Border br)
                    {
                        br.SetCurrentValue(Border.CornerRadiusProperty, new CornerRadius());
                    }
                    fe.SetResourceReference(BackgroundProperty, "MenuFlyoutPresenterBackground");
                    return;
                }

                if (ThemeManager.Current.AdvancedEffectsEnabled)
                {
                    target.SetCurrentValue(BackgroundProperty, null);
                    if (ThemeManager.GetActualTheme(fe) == ElementTheme.Dark)
                    {
                        TextOptions.SetTextRenderingMode(target, TextRenderingMode.Aliased);
                        AcrylicHelper.TryApplyAcrylic(hWnd, Color.FromArgb(200, 0, 0, 0));
                    }
                    else
                    {
                        TextOptions.SetTextRenderingMode(target, TextRenderingMode.Auto);
                        AcrylicHelper.TryApplyAcrylic(hWnd, Color.FromArgb(180, 255, 255, 255));
                    }
                }
                else
                {
                    fe.SetResourceReference(BackgroundProperty, "MenuFlyoutPresenterBackground");
                }
            }
        }

        /// <summary>
        /// 菜单关闭后清空拼写建议子项，并重置各菜单项的命令目标，
        /// 避免菜单被多个控件复用时残留上一次的目标控件。
        /// </summary>
        /// <param name="e">事件数据。</param>
        protected override void OnClosed(RoutedEventArgs e)
        {
            base.OnClosed(e);

            if (!IsOpen)
            {
                _proofingMenuItem.Items.Clear();

                foreach (MenuItem menuItem in Items)
                {
                    menuItem.ClearValue(MenuItem.CommandTargetProperty);
                }
            }
        }

        private static void OnSelectAllPreviewCanExecute(object sender, CanExecuteRoutedEventArgs e)
        {
            // 内容为空时没有任何可选文本，此时不显示「全选」菜单项。
            if (sender is TextBox textBox && string.IsNullOrEmpty(textBox.Text))
            {
                e.CanExecute = false;
                e.Handled = true;
            }
            else if (sender is PasswordBox passwordBox && string.IsNullOrEmpty(passwordBox.Password))
            {
                e.CanExecute = false;
                e.Handled = true;
            }
        }

        private static void OnUndoRedoPreviewCanExecute(object sender, CanExecuteRoutedEventArgs e)
        {
            // 只读状态下不允许撤销/重做，直接禁用对应菜单项。
            if (sender is TextBoxBase textBoxBase && textBoxBase.IsReadOnly)
            {
                e.CanExecute = false;
                e.Handled = true;
            }
        }

        private static void OnContextMenuOpening(object sender, ContextMenuEventArgs e)
        {
            var textControl = (Control)sender;

            if (textControl.ContextMenu is TextContextMenu contextMenu)
            {
                // 密码框处于明文显示时，右键命中的其实是内部的 TextBox，
                // 此时命令必须指向该文本框，否则复制/剪切拿不到内容。
                Control target = textControl;
                //if (textControl is PasswordBox passwordBox &&
                //    passwordBox_contextMenuTarget(e.Source, passwordBox) is TextBox innerTextBox)
                //{
                //    target = innerTextBox;
                //}
                //else
                //{
                //    target = textControl;
                //}

                contextMenu.UpdateItems(target);

                bool hasVisibleItems = contextMenu.Items.OfType<MenuItem>().Any(mi => mi.Visibility == Visibility.Visible);
                if (!hasVisibleItems)
                {
                    // 所有菜单项均不可见时取消弹出，避免展示空菜单。
                    e.Handled = true;
                }
            }
        }

        private void UpdateProofingMenuItem(Control target)
        {
            _proofingMenuItem.Header = ResourceAccessor.GetLocalizedStringResource(ResourceAccessor.SR_ProofingMenuItemLabel);
            _proofingMenuItem.Items.Clear();

            SpellingError? spellingError = null;

            if (target is TextBox textBox)
            {
                spellingError = textBox.GetSpellingError(textBox.CaretIndex);
            }
            else if (target is RichTextBox richTextBox)
            {
                spellingError = richTextBox.GetSpellingError(richTextBox.CaretPosition);
            }

            if (spellingError != null)
            {
                foreach (string suggestion in spellingError.Suggestions)
                {
                    var menuItem = new MenuItem
                    {
                        Header = suggestion,
                        Command = EditingCommands.CorrectSpellingError,
                        CommandParameter = suggestion,
                        CommandTarget = target
                    };
                    _proofingMenuItem.Items.Add(menuItem);
                }

                if (_proofingMenuItem.HasItems)
                {
                    _proofingMenuItem.Items.Add(new Separator());
                }

                _proofingMenuItem.Items.Add(new MenuItem
                {
                    Header = ResourceAccessor.GetLocalizedStringResource(ResourceAccessor.SR_ProofingIgnoreMenuItemLabel),
                    Command = EditingCommands.IgnoreSpellingError,
                    CommandTarget = target
                });

                _proofingMenuItem.Visibility = Visibility.Visible;
            }
            else
            {
                _proofingMenuItem.Visibility = Visibility.Collapsed;
            }
        }

        private void UpdateItems(Control target)
        {
            UpdateProofingMenuItem(target);

            foreach (MenuItem menuItem in Items)
            {
                if (menuItem.Command is RoutedUICommand command)
                {
                    if (command == ApplicationCommands.Cut)
                    {
                        menuItem.Header = ResourceAccessor.GetLocalizedStringResource(ResourceAccessor.SR_TextCommandLabelCut);
                    }
                    else if (command == ApplicationCommands.Copy)
                    {
                        menuItem.Header = ResourceAccessor.GetLocalizedStringResource(ResourceAccessor.SR_TextCommandLabelCopy);
                    }
                    else if (command == ApplicationCommands.Paste)
                    {
                        menuItem.Header = ResourceAccessor.GetLocalizedStringResource(ResourceAccessor.SR_TextCommandLabelPaste);
                    }
                    else if (command == ApplicationCommands.Undo)
                    {
                        menuItem.Header = ResourceAccessor.GetLocalizedStringResource(ResourceAccessor.SR_TextCommandLabelUndo);
                    }
                    else if (command == ApplicationCommands.Redo)
                    {
                        menuItem.Header = ResourceAccessor.GetLocalizedStringResource(ResourceAccessor.SR_TextCommandLabelRedo);
                    }
                    else if (command == ApplicationCommands.SelectAll)
                    {
                        menuItem.Header = ResourceAccessor.GetLocalizedStringResource(ResourceAccessor.SR_TextCommandLabelSelectAll);
                    }

                    menuItem.CommandTarget = target;
                    menuItem.Visibility = command.CanExecute(null, target) ? Visibility.Visible : Visibility.Collapsed;
                }
            }
        }
    }
}
