using Lumel.Styling;
using VRageMath;

namespace Lumel.Controls
{
    /// <summary>
    ///     The look of a split button in one state: a button's text and box, the style of its end part, and the color and
    ///     thickness of the divider between its parts.
    /// </summary>
    public class SplitButtonLook : TextLook
    {
        IStyle<Button> _endStyle;
        Color? _dividerColor;
        float? _dividerThickness;

        /// <summary>Gets or sets the style of the end part, or null to use the underlying looks.</summary>
        public IStyle<Button> EndStyle
        {
            get { return _endStyle; }
            set
            {
                _endStyle = value;
                OnChanged();
            }
        }

        /// <summary>Gets or sets the color of the divider, or null to use the underlying looks.</summary>
        public Color? DividerColor
        {
            get { return _dividerColor; }
            set
            {
                _dividerColor = value;
                OnChanged();
            }
        }

        /// <summary>Gets or sets the thickness of the divider in UI units, or null to use the underlying looks.</summary>
        public float? DividerThickness
        {
            get { return _dividerThickness; }
            set
            {
                _dividerThickness = value;
                OnChanged();
            }
        }

        /// <inheritdoc />
        public override void Merge(ElementLook over)
        {
            base.Merge(over);
            var look = over as SplitButtonLook;
            if (look == null)
                return;

            _endStyle = look._endStyle ?? _endStyle;
            _dividerColor = look._dividerColor ?? _dividerColor;
            _dividerThickness = look._dividerThickness ?? _dividerThickness;
        }

        /// <inheritdoc />
        public override void Clear()
        {
            base.Clear();
            _endStyle = null;
            _dividerColor = null;
            _dividerThickness = null;
        }
    }
}
