using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace ModernWpf.Controls.Primitives
{
    /// <summary>
    /// Mixed property
    /// </summary>
    public static class BrushTransitionHelper 
    {
        public static void SetDuration(UIElement dependencyObject, double brush)
           => dependencyObject.SetValue(DurationProperty, brush);

        public static double GetDuration(UIElement dependencyObject)
            => (double)dependencyObject.GetValue(DurationProperty);

        public static readonly DependencyProperty DurationProperty =
            DependencyProperty.RegisterAttached("Duration", typeof(double), typeof(BrushTransitionHelper), new PropertyMetadata(150d));

        /// <summary>
        /// 设置画刷过渡动画使用的缓动函数。未设置时默认使用 QuadraticEase(EaseOut)。
        /// </summary>
        /// <param name="dependencyObject">目标元素。</param>
        /// <param name="easingFunction">缓动函数实例。</param>
        public static void SetEasingFunction(UIElement dependencyObject, IEasingFunction easingFunction)
            => dependencyObject.SetValue(EasingFunctionProperty, easingFunction);

        /// <summary>
        /// 获取画刷过渡动画使用的缓动函数。
        /// </summary>
        /// <param name="dependencyObject">目标元素。</param>
        /// <returns>缓动函数实例；未设置时为 null。</returns>
        public static IEasingFunction GetEasingFunction(UIElement dependencyObject)
            => (IEasingFunction)dependencyObject.GetValue(EasingFunctionProperty);

        /// <summary>
        /// 存储缓动函数的附加属性。
        /// </summary>
        public static readonly DependencyProperty EasingFunctionProperty =
            DependencyProperty.RegisterAttached("EasingFunction", typeof(IEasingFunction), typeof(BrushTransitionHelper), new PropertyMetadata(null));

        /// <summary>
        /// 设置是否启用画刷过渡动画。为 false 时颜色直接切换，不播放动画。
        /// </summary>
        /// <param name="dependencyObject">目标元素。</param>
        /// <param name="isEnabled">true 播放过渡动画；false 立即切换。</param>
        public static void SetIsEnabled(UIElement dependencyObject, bool isEnabled)
            => dependencyObject.SetValue(IsEnabledProperty, isEnabled);

        /// <summary>
        /// 获取是否启用画刷过渡动画。
        /// </summary>
        /// <param name="dependencyObject">目标元素。</param>
        /// <returns>true 播放过渡动画；false 立即切换。</returns>
        public static bool GetIsEnabled(UIElement dependencyObject)
            => (bool)dependencyObject.GetValue(IsEnabledProperty);

        /// <summary>
        /// 存储是否启用过渡动画的附加属性，默认启用。
        /// </summary>
        public static readonly DependencyProperty IsEnabledProperty =
            DependencyProperty.RegisterAttached("IsEnabled", typeof(bool), typeof(BrushTransitionHelper), new PropertyMetadata(true));

        /// <summary>
        /// 按目标元素上的 Duration/EasingFunction/IsEnabled 配置生成颜色过渡动画。
        /// </summary>
        /// <param name="target">提供过渡配置的元素。</param>
        /// <param name="to">目标颜色。</param>
        /// <returns>配置好的动画；<see cref="GetIsEnabled"/> 为 false 时返回 null，表示调用方应直接落值。</returns>
        private static ColorAnimation? CreateTransitionAnimation(UIElement target, Color to)
        {
            // 动画关闭时不创建动画，交由调用方直接设置颜色，避免仍走一次零时长动画
            if (!GetIsEnabled(target) || !SystemParameters.ClientAreaAnimation)
                return null;

            return new ColorAnimation()
            {
                Duration = TimeSpan.FromMilliseconds(GetDuration(target)),
                // 未显式指定缓动时使用 CubicEase(EaseOut)，减速收尾比 QuadraticEase 更柔和
                EasingFunction = GetEasingFunction(target) ?? new CubicEase() { EasingMode = EasingMode.EaseOut },
                To = to,
            };
        }

        /// <summary>
        /// 按目标元素上的 Duration/EasingFunction/IsEnabled 配置生成画刷不透明度过渡动画。
        /// </summary>
        /// <param name="target">提供过渡配置的元素。</param>
        /// <param name="brush">当前正在被修改的本地画刷。</param>
        /// <param name="to">目标不透明度。</param>
        /// <returns>配置好的动画；动画被禁用或无需变化时返回 null，表示调用方应直接落值。</returns>
        private static DoubleAnimation? CreateOpacityTransitionAnimation(UIElement target, SolidColorBrush brush, double to)
        {
            // 动画关闭时不创建动画，交由调用方直接设置不透明度
            if (!GetIsEnabled(target) || !SystemParameters.ClientAreaAnimation)
                return null;

            // 不透明度未变化时跳过，避免每次赋值都重新启动一个完整动画，打断正在播放的颜色过渡
            if (brush.Opacity == to)
                return null;

            return new DoubleAnimation()
            {
                Duration = TimeSpan.FromMilliseconds(GetDuration(target)),
                // 未显式指定缓动时使用 CubicEase(EaseOut)，与颜色过渡保持一致
                EasingFunction = GetEasingFunction(target) ?? new CubicEase() { EasingMode = EasingMode.EaseOut },
                To = to,
            };
        }

        /// <summary>
        /// 将画刷的颜色与不透明度过渡到目标值。两者共用同一套时长与缓动配置；
        /// 动画被禁用时先清除旧动画再直接赋值，避免动画值覆盖本地值。
        /// </summary>
        /// <param name="target">提供过渡配置的元素。</param>
        /// <param name="brush">当前正在被修改的本地画刷，必须可写（非冻结）。</param>
        /// <param name="source">提供目标颜色与目标不透明度的源画刷。</param>
        private static void ApplyTransition(UIElement target, SolidColorBrush brush, SolidColorBrush source)
        {
            var colorAnimation = CreateTransitionAnimation(target, source.Color);
            var opacityAnimation = CreateOpacityTransitionAnimation(target, brush, source.Opacity);

            if (colorAnimation == null)
            {
                // 动画被禁用，直接落颜色值，先清掉可能残留的旧动画
                brush.BeginAnimation(SolidColorBrush.ColorProperty, null);
                brush.Color = source.Color;
            }
            else
            {
                brush.BeginAnimation(SolidColorBrush.ColorProperty, colorAnimation);
            }

            if (opacityAnimation == null)
            {
                // 动画被禁用或透明度未变化：禁用时需落值，未变化时保持现状以免打断正在播放的动画
                if (!GetIsEnabled(target))
                {
                    brush.BeginAnimation(SolidColorBrush.OpacityProperty, null);
                    brush.Opacity = source.Opacity;
                }

                return;
            }

            brush.BeginAnimation(SolidColorBrush.OpacityProperty, opacityAnimation);
        }

        public static void SetBorderBrush(UIElement dependencyObject, Brush brush)
           => dependencyObject.SetValue(BorderBrushProperty, brush);

        public static Brush GetBorderBrush(UIElement dependencyObject)
            => (Brush)dependencyObject.GetValue(BorderBrushProperty);

        public static readonly DependencyProperty BorderBrushProperty =
            DependencyProperty.RegisterAttached("BorderBrush", typeof(Brush), typeof(BrushTransitionHelper), new PropertyMetadata(OnBorderBrushChanged));

        private static void OnBorderBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not Border br)
                throw new NotSupportedException($"Element \"{d}\" is not supported");

            if (br.BorderBrush is not SolidColorBrush brush || brush.IsFrozen)
            {
                br.SetValue(Border.BorderBrushProperty, brush = new SolidColorBrush
                {
                    Color = Colors.Transparent
                });
            }

            SolidColorBrush? nxt = e.NewValue as SolidColorBrush;

            if (nxt == null)
                throw new NotSupportedException();


            var animation = CreateTransitionAnimation(br, nxt.Color);

            // 动画被禁用时直接落值，先清掉可能存在的旧动画再赋值
            if (animation == null)
            {
                brush.BeginAnimation(SolidColorBrush.ColorProperty, null);
                brush.Color = nxt.Color;
                return;
            }

            brush.BeginAnimation(SolidColorBrush.ColorProperty, animation);
        }

        public static void SetBackground(UIElement dependencyObject, Brush brush)
            => dependencyObject.SetValue(BackgroundProperty, brush);

        public static Brush GetBackground(UIElement dependencyObject)
            => (Brush)dependencyObject.GetValue(BackgroundProperty);

        public static readonly DependencyProperty BackgroundProperty =
            DependencyProperty.RegisterAttached("Background", typeof(Brush), typeof(BrushTransitionHelper), new PropertyMetadata(OnBackgroundChanged));

        private static void OnBackgroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not FrameworkElement fe) return;

            if (e.NewValue is null)
            {
                return;
            }

            SolidColorBrush? nxt = e.NewValue as SolidColorBrush;

            if (nxt == null)
                throw new NotSupportedException();

            var bdp = GetBackgroundProperty(fe);

            if (fe.GetValue(bdp) is not SolidColorBrush brush || brush.IsFrozen)
            {
                fe.SetValue(bdp, brush = new SolidColorBrush
                {
                    Color = Colors.Transparent
                });
            }
            // 颜色与不透明度共用同一套过渡配置，统一在 ApplyTransition 中处理
            ApplyTransition(fe, brush, nxt);
        }

        private static DependencyProperty GetBackgroundProperty(UIElement @object)
        {
            return @object switch
            {
                Panel => Panel.BackgroundProperty,
                Border => Border.BackgroundProperty,
                _ => Control.BackgroundProperty
            };
        }

        public static void SetForeground(UIElement dependencyObject, Brush brush)
           => dependencyObject.SetValue(ForegroundProperty, brush);

        public static Brush GetForeground(UIElement dependencyObject)
            => (Brush)dependencyObject.GetValue(ForegroundProperty);

        public static readonly DependencyProperty ForegroundProperty =
            DependencyProperty.RegisterAttached("Foreground", typeof(Brush), typeof(BrushTransitionHelper), new PropertyMetadata(OnForegroundChanged));

        private static void OnForegroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not FrameworkElement fe) return;

            if (e.NewValue is null)
            {
                return;
            }

            SolidColorBrush? nxt = e.NewValue as SolidColorBrush;

            if (nxt == null)
                throw new NotSupportedException();

            var bdp = GetForegroundProperty(fe);

            if (fe.GetValue(bdp) is not SolidColorBrush brush || brush.IsFrozen)
            {
                fe.SetValue(bdp, brush = new SolidColorBrush
                {
                    Color = nxt.Color
                });
                return;
            }




            var animation = CreateTransitionAnimation(fe, nxt.Color);

            // 动画被禁用时直接落值，先清掉可能存在的旧动画再赋值
            if (animation == null)
            {
                brush.BeginAnimation(SolidColorBrush.ColorProperty, null);
                brush.Color = nxt.Color;
                return;
            }

            brush.BeginAnimation(SolidColorBrush.ColorProperty, animation);
        }

        private static DependencyProperty GetForegroundProperty(DependencyObject @object)
        {
            return @object switch
            {
                TextElement => TextElement.ForegroundProperty,
                ContentPresenter => TextElement.ForegroundProperty,
                _ => Control.ForegroundProperty
            };
        }

    }
}
