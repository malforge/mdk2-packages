using System;
using Lumel.Drawing;
using Lumel.Images;
using Lumel.Input;
using Lumel.Styling;
using Lumel.Text;
using VRageMath;

namespace Lumel.Controls
{
    /// <summary>
    ///     A box for what to look for: a field to type into, and at its right end a cross that empties it, shown while it
    ///     holds anything, in room the box makes for it while it shows.
    /// </summary>
    public class SearchBox : Element, IPadded
    {
        readonly TextBox _box;
        readonly Glyph _clear;
        Thickness _padding;
        float _clearSize;
        float _clearSpacing;

        /// <summary>
        ///     Creates an empty search box, using the look from the host's theme for a search box until it is given a style.
        /// </summary>
        public SearchBox()
        {
            var children = CreateChildren();
            children.Add(new TextBox { Focusable = true }.As(out _box));
            children.Add(new Glyph { IsVisible = false, FocusTarget = _box, Command = new RelayCommand(Empty) }.As(out _clear));
            _box.Edited += OnEdited;
            _box.GotFocus += () => OnFocusChanged(true);
            _box.LostFocus += () => OnFocusChanged(false);
            FocusTarget = _box;
        }

        /// <summary>Raised when the player changes the text, by typing or with the cross, but not when <see cref="Text" /> is set.</summary>
        public event Action Edited;

        /// <summary>
        ///     Gets or sets the style of this search box, or null to use the default its host's theme holds for a search box.
        /// </summary>
        public new IStyle<SearchBox> Style
        {
            get { return (IStyle<SearchBox>)StyleSet; }
            set { SetStyle(value); }
        }

        /// <summary>Gets this search box's own look, applied in every state on top of the style's look.</summary>
        public new SearchBoxLook Base => (SearchBoxLook)base.Base;

        /// <summary>Gets this search box's own look when hovered, applied on top of the style's look.</summary>
        public new SearchBoxLook PointerOver => (SearchBoxLook)base.PointerOver;

        /// <summary>Gets this search box's own look when disabled, applied on top of the style's look.</summary>
        public new SearchBoxLook Disabled => (SearchBoxLook)base.Disabled;

        /// <summary>
        ///     Gets this search box's own look for <paramref name="state" />, or for every state that includes it, applied on
        ///     top of the style's look.
        /// </summary>
        public new SearchBoxLook this[State state] => (SearchBoxLook)base[state];

        /// <summary>Gets or sets what is being looked for.</summary>
        public string Text
        {
            get { return _box.Text; }
            set
            {
                _box.Text = value;
                ShowCross();
            }
        }

        /// <summary>Gets or sets the words shown while the box is empty and does not hold the keyboard, or null for none.</summary>
        public string Hint
        {
            get { return _box.Hint; }
            set { _box.Hint = value; }
        }

        /// <summary>Gets the element that takes the keyboard for this search box.</summary>
        public Element Keyboard => _box;

        /// <summary>Gets the space between the edge of the box and its field and cross.</summary>
        /// <remarks>Set by this search box's looks.</remarks>
        public Thickness Padding => _padding;

        /// <summary>Gets the width and height of the cross, in UI units.</summary>
        /// <remarks>Set by this search box's looks.</remarks>
        public float ClearSize => _clearSize;

        /// <summary>Gets the space between the field and the cross, in UI units.</summary>
        /// <remarks>Set by this search box's looks.</remarks>
        public float ClearSpacing => _clearSpacing;

        /// <inheritdoc />
        protected override Thickness Inset => _padding;

        /// <inheritdoc />
        void IPadded.Pad(Thickness padding)
        {
            if (_padding == padding)
                return;

            _padding = padding;
            InvalidateMeasure();
        }

        /// <inheritdoc />
        protected override bool Fits(IStyle style)
        {
            return style is IStyle<SearchBox>;
        }

        /// <inheritdoc />
        protected override ElementLook NewLook()
        {
            return new SearchBoxLook();
        }

        /// <inheritdoc />
        protected override void Apply(ElementLook look)
        {
            base.Apply(look);

            var search = (SearchBoxLook)look;
            _box.Style = search.BoxStyle;
            _box.IsEnabled = !Is(State.Disabled);
            _clear.Style = search.ClearStyle;
            _clear.Symbol = search.ClearSymbol;
            _clear.IsEnabled = !Is(State.Disabled);

            var clearSize = search.ClearSize ?? 0f;
            var clearSpacing = search.ClearSpacing ?? 0f;
            if (clearSize == _clearSize && clearSpacing == _clearSpacing)
                return;

            _clearSize = clearSize;
            _clearSpacing = clearSpacing;
            InvalidateMeasure();
        }

        /// <inheritdoc />
        /// <remarks>
        ///     As wide as what it shows: the field's words or its hint, and the cross's room while the cross shows.
        /// </remarks>
        protected override Vector2 MeasureContent(IGraphics g, Vector2 available)
        {
            var aside = Aside();
            _box.Measure(g, new Vector2(MathHelper.Max(0f, available.X - aside), available.Y));
            _clear.Measure(g, new Vector2(_clearSize, _clearSize));
            var field = _box.DesiredSize;
            var wide = IsHintShown() ? MathHelper.Max(field.X, _box.HintWidth + _box.Padding.Horizontal) : field.X;
            return new Vector2(wide + aside, MathHelper.Max(field.Y, _clearSize));
        }

        /// <inheritdoc />
        /// <remarks>
        ///     Lays the field across the box, less the cross's room while the cross shows, and the cross at the right end,
        ///     each centered down.
        /// </remarks>
        protected override void ArrangeContent(RectangleF bounds)
        {
            var wide = MathHelper.Max(0f, bounds.Width - Aside());
            var tall = MathHelper.Min(_box.DesiredSize.Y, bounds.Height);
            _box.Arrange(new RectangleF(bounds.X, bounds.Y + (bounds.Height - tall) * 0.5f, wide, tall));
            _clear.Arrange(new RectangleF(bounds.X + bounds.Width - _clearSize, bounds.Y + (bounds.Height - _clearSize) * 0.5f, _clearSize, _clearSize));
        }

        /// <inheritdoc />
        /// <remarks>
        ///     The cross takes every press on the box right of the middle of the space before it while it shows, and the
        ///     field the rest.
        /// </remarks>
        protected override Element HitTestContent(Vector2 point)
        {
            if (!Hits(point))
                return null;

            var field = _box.Bounds;
            if (_clear.IsVisible && point.X >= field.X + field.Width + _clearSpacing * 0.5f)
                return _clear.HitTest(Clamped(point, _clear.Bounds));

            return _box.HitTest(Clamped(point, field));
        }

        /// <inheritdoc />
        protected override void DrawContent(IGraphics g)
        {
            _box.Draw(g);
            if (_clear.IsVisible)
                _clear.Draw(g);
        }

        /// <summary>Returns the width the cross takes at the right while it shows, its spacing included, or 0 otherwise.</summary>
        float Aside()
        {
            return _clear.IsVisible && _clearSize > 0f ? _clearSpacing + _clearSize : 0f;
        }

        /// <summary>Returns <paramref name="point" /> moved to the nearest point of <paramref name="bounds" />.</summary>
        static Vector2 Clamped(Vector2 point, RectangleF bounds)
        {
            return new Vector2(
                MathHelper.Clamp(point.X, bounds.X, bounds.X + bounds.Width),
                MathHelper.Clamp(point.Y, bounds.Y, bounds.Y + bounds.Height));
        }

        /// <summary>Returns true if the field shows its hint: while it is empty and does not hold the keyboard.</summary>
        bool IsHintShown()
        {
            return _box.Length == 0 && !_box.IsFocused;
        }

        /// <summary>Marks the box as holding the keyboard or not, and measures it again, since its hint shows only without.</summary>
        void OnFocusChanged(bool focused)
        {
            Set(State.Focused, focused);
            InvalidateMeasure();
        }

        void OnEdited()
        {
            ShowCross();
            Edited?.Invoke();
        }

        /// <summary>Shows the cross while there is something for it to empty.</summary>
        void ShowCross()
        {
            var shown = _box.Length > 0;
            if (_clear.IsVisible == shown)
                return;

            _clear.IsVisible = shown;
            InvalidateMeasure();
        }

        /// <summary>Empties the box, as the player's edit.</summary>
        void Empty()
        {
            _box.Text = "";
            OnEdited();
        }
    }
}
