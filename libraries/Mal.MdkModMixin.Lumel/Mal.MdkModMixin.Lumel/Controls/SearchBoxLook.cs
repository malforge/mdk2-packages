using Lumel.Images;
using Lumel.Styling;
using Lumel.Text;

namespace Lumel.Controls
{
    /// <summary>
    ///     The look of a search box in one state: its box, the style of the field typed into, and the style, symbol, size
    ///     and spacing of the cross at its right end.
    /// </summary>
    public class SearchBoxLook : ElementLook
    {
        IStyle<TextBox> _boxStyle;
        IStyle<Glyph> _clearStyle;
        string _clearSymbol;
        float? _clearSize;
        float? _clearSpacing;

        /// <summary>Gets or sets the style of the text box, or null to use the underlying looks.</summary>
        public IStyle<TextBox> BoxStyle
        {
            get { return _boxStyle; }
            set
            {
                _boxStyle = value;
                OnChanged();
            }
        }

        /// <summary>Gets or sets the style of the cross, or null to use the underlying looks.</summary>
        public IStyle<Glyph> ClearStyle
        {
            get { return _clearStyle; }
            set
            {
                _clearStyle = value;
                OnChanged();
            }
        }

        /// <summary>Gets or sets the symbol of the cross, or null to use the underlying looks.</summary>
        public string ClearSymbol
        {
            get { return _clearSymbol; }
            set
            {
                _clearSymbol = value;
                OnChanged();
            }
        }

        /// <summary>Gets or sets the width and height of the cross, in UI units, or null to use the underlying looks.</summary>
        public float? ClearSize
        {
            get { return _clearSize; }
            set
            {
                _clearSize = value;
                OnChanged();
            }
        }

        /// <summary>Gets or sets the space between the field and the cross, in UI units, or null to use the underlying looks.</summary>
        public float? ClearSpacing
        {
            get { return _clearSpacing; }
            set
            {
                _clearSpacing = value;
                OnChanged();
            }
        }

        /// <inheritdoc />
        public override void Merge(ElementLook over)
        {
            base.Merge(over);
            var look = over as SearchBoxLook;
            if (look == null)
                return;

            _boxStyle = look._boxStyle ?? _boxStyle;
            _clearStyle = look._clearStyle ?? _clearStyle;
            _clearSymbol = look._clearSymbol ?? _clearSymbol;
            _clearSize = look._clearSize ?? _clearSize;
            _clearSpacing = look._clearSpacing ?? _clearSpacing;
        }

        /// <inheritdoc />
        public override void Clear()
        {
            base.Clear();
            _boxStyle = null;
            _clearStyle = null;
            _clearSymbol = null;
            _clearSize = null;
            _clearSpacing = null;
        }
    }
}
