using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ModernWpf.Controls.Primitives
{
    public static class TextBlockHelper
    {
        #region IsEnabled

        public static bool GetIsEnabled(TextBlock element)
        {
            return (bool)element.GetValue(IsEnabledProperty);
        }

        public static void SetIsEnabled(TextBlock element, bool value)
        {
            element.SetValue(IsEnabledProperty, value);
        }

        public static readonly DependencyProperty IsEnabledProperty =
            DependencyProperty.RegisterAttached(
                "IsEnabled",
                typeof(bool),
                typeof(TextBlockHelper),
                new PropertyMetadata(OnIsEnabledChanged));

        private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var element = (TextBlock)d;
            if ((bool)e.NewValue)
            {
                element.SizeChanged += OnSizeChanged;
                UpdateTextTrimmed(element);
            }
            else
            {
                element.SizeChanged -= OnSizeChanged;
            }
        }

        #endregion

        #region IsTextTrimmed

        public static bool GetIsTextTrimmed(TextBlock element)
        {
            return (bool)element.GetValue(IsTextTrimmedProperty);
        }

        private static void SetIsTextTrimmed(TextBlock element, bool value)
        {
            element.SetValue(IsTextTrimmedPropertyKey, value);
        }

        private static readonly DependencyPropertyKey IsTextTrimmedPropertyKey =
            DependencyProperty.RegisterAttachedReadOnly(
                "IsTextTrimmed",
                typeof(bool),
                typeof(TextBlockHelper),
                null);

        public static readonly DependencyProperty IsTextTrimmedProperty =
            IsTextTrimmedPropertyKey.DependencyProperty;

        #endregion

        private static void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateTextTrimmed((TextBlock)sender);
        }

        private static void UpdateTextTrimmed(TextBlock textBlock)
        {
            if (!textBlock.IsLoaded) { return; }

            // 单行被截断时 WPF 会置 IsLineCountVisible 暴露的 LineCount 无法反映裁剪，
            // 这里通过 TextTrimming 与 DesiredSize 的对比判定：布局所需宽度超过可用宽度即视为被裁剪。
            // 用 Measure 得到的 DesiredSize 与 ActualWidth 比较，避免使用已过时的 FormattedText 构造重载。
            var availableWidth = textBlock.ActualWidth;
            if (double.IsNaN(availableWidth) || availableWidth <= 0)
            {
                SetIsTextTrimmed(textBlock, false);
                return;
            }

            bool isTrimmed;

            if (textBlock.TextTrimming == TextTrimming.None)
            {
                isTrimmed = false;
            }
            else
            {
                // 文本容器宽度受限时，Measure 后的 DesiredSize.Width 会被裁剪到可用宽度，
                // 因此改用 TextBlock.ComputeTextWidth（内部同样基于 GlyphRun，但用法已不过时）。
                var typeface = new Typeface(
                    textBlock.FontFamily,
                    textBlock.FontStyle,
                    textBlock.FontWeight,
                    textBlock.FontStretch);

                var isSingleLine = textBlock.TextWrapping == TextWrapping.NoWrap;

                isTrimmed = isSingleLine
                    ? MeasureSingleLineOverflow(textBlock, typeface, availableWidth)
                    : MeasureMultiLineOverflow(textBlock, availableWidth);
            }

            SetIsTextTrimmed(textBlock, isTrimmed);
        }

        private static bool MeasureSingleLineOverflow(TextBlock textBlock, Typeface typeface, double availableWidth)
        {
            var text = textBlock.Text;
            if (string.IsNullOrEmpty(text)) { return false; }

            var formattedText = new FormattedText(
                text,
                Thread.CurrentThread.CurrentCulture,
                textBlock.FlowDirection,
                typeface,
                textBlock.FontSize,
                textBlock.Foreground,
                VisualTreeHelper.GetDpi(textBlock).PixelsPerDip);

            return formattedText.WidthIncludingTrailingWhitespace > availableWidth;
        }

        private static bool MeasureMultiLineOverflow(TextBlock textBlock, double availableWidth)
        {
            var text = textBlock.Text;
            if (string.IsNullOrEmpty(text)) { return false; }

            // 多行场景下，如果没有被裁剪，排版高度不会超过 TextBlock 的可视高度。
            // 用带约束的 Measure 与无约束 Measure 比较，能判断换行后是否发生纵向溢出。
            textBlock.Measure(new Size(availableWidth, double.PositiveInfinity));
            var desiredHeight = textBlock.DesiredSize.Height;

            return desiredHeight > textBlock.ActualHeight && textBlock.ActualHeight > 0;
        }
    }
}
