using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace ModernWpf.Controls
{
    public class TextBoxHelper
    {
        private const string ButtonStatesGroup = "ButtonStates";
        private const string ButtonVisibleState = "ButtonVisible";
        private const string ButtonCollapsedState = "ButtonCollapsed";

        #region IsEnabled

        /// <summary>
        /// 标识 IsEnabled 附加属性。
        /// 设为 true 后，文本控件会挂载 <see cref="TextBoxHelper"/> 所需的命令绑定，
        /// 并在菜单打开时按控件当前状态刷新菜单项的可见性与目标控件。
        /// </summary>
        public static readonly DependencyProperty IsEnabledProperty =
            DependencyProperty.RegisterAttached(
                "IsEnabled",
                typeof(bool),
                typeof(TextBoxHelper),
                new PropertyMetadata(false, OnIsEnabledChanged));

        /// <summary>
        /// 读取指定控件是否启用了 <see cref="TextContextMenu"/> 的配套支持。
        /// </summary>
        /// <param name="textControl">要读取属性值的控件。</param>
        /// <returns>为 true 表示已启用配套的文本编辑菜单支持。</returns>
        public static bool GetIsEnabled(TextBox textControl)
        {
            return (bool)textControl.GetValue(IsEnabledProperty);
        }

        /// <summary>
        /// 设置指定控件是否启用 <see cref="TextContextMenu"/> 的配套支持。
        /// </summary>
        /// <param name="textControl">要设置附加属性的控件。</param>
        /// <param name="value">是否启用配套支持。</param>
        public static void SetIsEnabled(TextBox textControl, bool value)
        {
            textControl.SetValue(IsEnabledProperty, value);
        }

        private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var textControl = (TextBox)d;
            var value = (bool)e.NewValue;

            if (value)
            {
                textControl.Loaded += OnTextControlLoaded;
                textControl.TextChanged += OnTextChanged;

                // 初次启用时同步一次当前文本状态，避免初始有内容却未更新
                SetHasText(textControl, !string.IsNullOrWhiteSpace(textControl.Text));
            }
            else
            {
                textControl.Loaded -= OnTextControlLoaded;
                textControl.TextChanged -= OnTextChanged;

                SetHasText(textControl, false);

                if (textControl.GetTemplateChild<UIElement>("DeleteButton") is Button btn)
                {
                    btn.Click -= DeleteButtonClick;
                }
            }
        }

        private static void OnTextControlLoaded(object sender, RoutedEventArgs e)
        {
            var textControl = (TextBox)sender;

            if (textControl.GetTemplateChild<UIElement>("DeleteButton") is Button btn)
            {
                btn.Click += DeleteButtonClick;
            }
        }

        private static void DeleteButtonClick(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn)
            {
                if (btn.TemplatedParent is TextBox box)
                {
                    box.SetCurrentValue(TextBox.TextProperty, string.Empty);
                }
            }
        }

        #endregion

        #region HasText

        /// <summary>
        /// 标识 HasText 只读附加属性。
        /// 值为 true 表示目标文本框当前含有非空文本，供样式/触发器使用。
        /// </summary>
        private static readonly DependencyPropertyKey HasTextPropertyKey =
            DependencyProperty.RegisterAttachedReadOnly(
                "HasText",
                typeof(bool),
                typeof(TextBoxHelper),
                new PropertyMetadata(false));

        /// <summary>
        /// 标识 HasText 只读附加属性。
        /// 供 XAML 中以 {x:Static} 或依赖属性查找方式引用。
        /// </summary>
        public static readonly DependencyProperty HasTextProperty = HasTextPropertyKey.DependencyProperty;

        /// <summary>
        /// 读取指定文本框当前是否含有非空文本。
        /// </summary>
        /// <param name="textControl">要读取属性值的文本框。</param>
        /// <returns>为 true 表示文本框当前文本非空。</returns>
        public static bool GetHasText(TextBox textControl)
        {
            return (bool)textControl.GetValue(HasTextProperty);
        }

        private static void SetHasText(TextBox textControl, bool value)
        {
            textControl.SetValue(HasTextPropertyKey, value);
        }

        private static void OnTextChanged(object sender, TextChangedEventArgs e)
        {
            var textControl = (TextBox)sender;
            var hasText = !string.IsNullOrWhiteSpace(textControl.Text);

            // 空字符串与纯空白都视为无文本，避免样式误判
            SetHasText(textControl, hasText);

            if (textControl.GetTemplateChild<UIElement>("DeleteButton") is Button btn)
            {
                VisualStateManager.GoToState(textControl, hasText ? ButtonVisibleState : ButtonCollapsedState, true);
            }
        }

        #endregion
    }
}
