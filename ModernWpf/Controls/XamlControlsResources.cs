using System.Windows;

namespace ModernWpf.Controls
{
#nullable disable
    /// <summary>
    /// Default styles for controls.
    /// </summary>
    public class XamlControlsResources : ResourceDictionary
    {
        /// <summary>
        /// Initializes a new instance of the XamlControlsResources class.
        /// </summary>
        public XamlControlsResources()
        {
            MergedDictionaries.Add(ThemeResources);
            MergedDictionaries.Add(ControlsResources);
            MergedDictionaries.Add(UISettingsResources);
        }



        internal static ResourceDictionary ThemeResources
        {
            get
            {
                if (_themeResources == null)
                {
                    _themeResources = new ResourceDictionary { Source = PackUriHelper.GetAbsoluteUri("Themes/ThemeResources/ThemeResources.xaml") };
                }
                return _themeResources;
            }
        }

        internal static ResourceDictionary ControlsResources
        {
            get
            {
                if (_controlsResources == null)
                {
                    _controlsResources = new ResourceDictionary { Source = PackUriHelper.GetAbsoluteUri("ControlsResources.xaml") };
                }
                return _controlsResources;
            }
        }


        internal static ResourceDictionary UISettingsResources
        {
            get
            {
                return _uiSettingsResources ??= new UISettingsResources();
            }
        }

        private static ResourceDictionary _themeResources;
        private static ResourceDictionary _controlsResources;

        private static ResourceDictionary _uiSettingsResources;

    }
#nullable restore
}
