using System;
using System.Resources;

namespace ModernWpf
{
    internal class ResourceAccessor
    {
        #region Resource Keys
        public const string SR_TextCommandLabelCut = "TextCommandLabelCut";
        public const string SR_TextCommandLabelCopy = "TextCommandLabelCopy";
        public const string SR_TextCommandLabelPaste = "TextCommandLabelPaste";
        public const string SR_TextCommandLabelSelectAll = "TextCommandLabelSelectAll";
        public const string SR_TextCommandLabelBold = "TextCommandLabelBold";
        public const string SR_TextCommandLabelItalic = "TextCommandLabelItalic";
        public const string SR_TextCommandLabelUnderline = "TextCommandLabelUnderline";
        public const string SR_TextCommandLabelUndo = "TextCommandLabelUndo";
        public const string SR_TextCommandLabelRedo = "TextCommandLabelRedo";
        public const string SR_TextCommandDescriptionCut = "TextCommandDescriptionCut";
        public const string SR_TextCommandDescriptionCopy = "TextCommandDescriptionCopy";
        public const string SR_TextCommandDescriptionPaste = "TextCommandDescriptionPaste";
        public const string SR_TextCommandDescriptionSelectAll = "TextCommandDescriptionSelectAll";
        public const string SR_TextCommandDescriptionBold = "TextCommandDescriptionBold";
        public const string SR_TextCommandDescriptionItalic = "TextCommandDescriptionItalic";
        public const string SR_TextCommandDescriptionUnderline = "TextCommandDescriptionUnderline";
        public const string SR_TextCommandDescriptionUndo = "TextCommandDescriptionUndo";
        public const string SR_TextCommandDescriptionRedo = "TextCommandDescriptionRedo";
        public const string SR_TextCommandKeyboardAcceleratorKeyCut = "TextCommandKeyboardAcceleratorKeyCut";
        public const string SR_TextCommandKeyboardAcceleratorKeyCopy = "TextCommandKeyboardAcceleratorKeyCopy";
        public const string SR_TextCommandKeyboardAcceleratorKeyPaste = "TextCommandKeyboardAcceleratorKeyPaste";
        public const string SR_TextCommandKeyboardAcceleratorKeySelectAll = "TextCommandKeyboardAcceleratorKeySelectAll";
        public const string SR_TextCommandKeyboardAcceleratorKeyBold = "TextCommandKeyboardAcceleratorKeyBold";
        public const string SR_TextCommandKeyboardAcceleratorKeyItalic = "TextCommandKeyboardAcceleratorKeyItalic";
        public const string SR_TextCommandKeyboardAcceleratorKeyUnderline = "TextCommandKeyboardAcceleratorKeyUnderline";
        public const string SR_TextCommandKeyboardAcceleratorKeyUndo = "TextCommandKeyboardAcceleratorKeyUndo";
        public const string SR_TextCommandKeyboardAcceleratorKeyRedo = "TextCommandKeyboardAcceleratorKeyRedo";

        public const string SR_ProofingIgnoreMenuItemLabel = "ProofingIgnoreMenuItemLabel";
        public const string SR_ProofingMenuItemLabel = "ProofingMenuItemLabel";


        public const string IR_NoiseAsset_256X256_PNG = "NoiseAsset_256X256_PNG";

        #endregion

        private readonly Type _controlType;
        private ResourceManager? _resourceManager;

        public ResourceAccessor(Type controlType)
        {
            _controlType = controlType ?? throw new ArgumentNullException(nameof(controlType));
        }

        public string GetLocalizedStringResource(string resourceName)
        {
            if (_resourceManager is null)
            {
                var assembly = _controlType.Assembly;
                var assemblyName = assembly.GetName().Name;
                var controlName = _controlType.Name;
                var baseName = $"{assemblyName}.Controls.{controlName}.Resources";
                _resourceManager = new ResourceManager(baseName, assembly);
            }

            return _resourceManager?.GetString(resourceName) ?? resourceName;
        }
    }
}
