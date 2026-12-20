using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace ModernWpf.Native
{
    internal partial class Uxtheme
    {
        public enum PreferredAppMode
        {
            Default,
            AllowDark,
            ForceDark,
            ForceLight,
            Max
        };

        [LibraryImport("uxtheme.dll", EntryPoint = "#135")]
        public static partial IntPtr SetPreferredAppMode(PreferredAppMode preferredAppMode);

        [LibraryImport("uxtheme.dll", EntryPoint = "#136")]
        public static partial IntPtr FlushMenuThemes();
    }
}
