using Lumel.Images;
using Lumel.Styling;
using Lumel.Text;

namespace Lumel.Windows
{
    /// <summary>
    ///     The look of a coach mark in one state, adding the widest it grows, the style of its text and its close mark to
    ///     what any popup has; the popup's gap is the length of its tail.
    /// </summary>
    public class CoachMarkLook : PopupLook
    {
        IStyle<RichText> _bodyStyle;
        float? _maxWidth;
        IStyle<Glyph> _closeStyle;
        string _closeSymbol;
        float? _closeSize;
        float? _closeSpacing;
        float? _closeInset;

        /// <summary>
        ///     Gets or sets the widest the coach mark grows in UI units before its text wraps, or null to use the
        ///     underlying looks.
        /// </summary>
        public float? MaxWidth
        {
            get { return _maxWidth; }
            set
            {
                _maxWidth = value;
                OnChanged();
            }
        }

        /// <summary>Gets or sets the style of the coach mark's text, or null to use the underlying looks.</summary>
        public IStyle<RichText> BodyStyle
        {
            get { return _bodyStyle; }
            set
            {
                _bodyStyle = value;
                OnChanged();
            }
        }

        /// <summary>Gets or sets the style of the close mark, or null to use the underlying looks.</summary>
        public IStyle<Glyph> CloseStyle
        {
            get { return _closeStyle; }
            set
            {
                _closeStyle = value;
                OnChanged();
            }
        }

        /// <summary>Gets or sets the symbol of the close mark, or null to use the underlying looks.</summary>
        public string CloseSymbol
        {
            get { return _closeSymbol; }
            set
            {
                _closeSymbol = value;
                OnChanged();
            }
        }

        /// <summary>Gets or sets the width and height of the close mark in UI units, or null to use the underlying looks.</summary>
        public float? CloseSize
        {
            get { return _closeSize; }
            set
            {
                _closeSize = value;
                OnChanged();
            }
        }

        /// <summary>
        ///     Gets or sets the distance from the coach mark's top and right edges to its close mark in UI units, or null to
        ///     use the underlying looks.
        /// </summary>
        public float? CloseInset
        {
            get { return _closeInset; }
            set
            {
                _closeInset = value;
                OnChanged();
            }
        }

        /// <summary>Gets or sets the least space between the text and the close mark in UI units, or null to use the underlying looks.</summary>
        public float? CloseSpacing
        {
            get { return _closeSpacing; }
            set
            {
                _closeSpacing = value;
                OnChanged();
            }
        }

        /// <inheritdoc />
        public override void Merge(ElementLook over)
        {
            base.Merge(over);
            var look = over as CoachMarkLook;
            if (look == null)
                return;

            _maxWidth = look._maxWidth ?? _maxWidth;
            _bodyStyle = look._bodyStyle ?? _bodyStyle;
            _closeStyle = look._closeStyle ?? _closeStyle;
            _closeSymbol = look._closeSymbol ?? _closeSymbol;
            _closeSize = look._closeSize ?? _closeSize;
            _closeSpacing = look._closeSpacing ?? _closeSpacing;
            _closeInset = look._closeInset ?? _closeInset;
        }

        /// <inheritdoc />
        public override void Clear()
        {
            base.Clear();
            _maxWidth = null;
            _bodyStyle = null;
            _closeStyle = null;
            _closeSymbol = null;
            _closeSize = null;
            _closeSpacing = null;
            _closeInset = null;
        }
    }
}
