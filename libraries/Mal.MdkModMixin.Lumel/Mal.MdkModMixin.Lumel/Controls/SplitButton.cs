using Lumel.Drawing;
using Lumel.Input;
using Lumel.Styling;
using VRageMath;

namespace Lumel.Controls
{
    /// <summary>
    ///     A button in two parts inside one frame: the button itself, holding its text or content, and an end part at its
    ///     right end, a button of its own past a divider.
    /// </summary>
    /// <remarks>
    ///     Each part has its own command, tip and focus, and lights on its own. With <see cref="End" /> hidden, the split
    ///     button is a plain button of the same size.
    /// </remarks>
    public class SplitButton : Button
    {
        /// <summary>The thickness of the divider in UI units when no look sets it.</summary>
        public const float NeutralDividerThickness = 1f;

        readonly Button _end = new Button();

        /// <summary>
        ///     Creates a split button with no text and an empty end part, using the look from the host's theme for a split
        ///     button until it is given a style.
        /// </summary>
        public SplitButton()
        {
            AddPart(_end);
            InputTransparency = InputTransparency.None;
            DividerColor = Color.White;
            DividerThickness = NeutralDividerThickness;
        }

        /// <summary>
        ///     Gets or sets the style of this split button, or null to use the default from the host's theme for a split
        ///     button.
        /// </summary>
        public new IStyle<SplitButton> Style
        {
            get { return (IStyle<SplitButton>)StyleSet; }
            set { SetStyle(value); }
        }

        /// <summary>Gets this split button's own look, applied in every state and layered over the look from its style.</summary>
        public new SplitButtonLook Base => (SplitButtonLook)base.Base;

        /// <summary>Gets this split button's own look applied on hover, layered over the look from its style.</summary>
        public new SplitButtonLook PointerOver => (SplitButtonLook)base.PointerOver;

        /// <summary>Gets this split button's own look applied when disabled, layered over the look from its style.</summary>
        public new SplitButtonLook Disabled => (SplitButtonLook)base.Disabled;

        /// <summary>
        ///     Gets this split button's own look for <paramref name="state" />, or for every state it joins, layered over
        ///     the look from its style.
        /// </summary>
        public new SplitButtonLook this[State state] => (SplitButtonLook)base[state];

        /// <summary>
        ///     Gets the end part: a button at the right end, given its text or content, command and tip like any button,
        ///     and hidden with <see cref="Element.IsVisible" />.
        /// </summary>
        /// <remarks>Its style is set by this split button's looks.</remarks>
        public Button End => _end;

        /// <summary>Gets the color of the divider between the parts.</summary>
        /// <remarks>Set by this split button's looks.</remarks>
        public Color DividerColor { get; private set; }

        /// <summary>Gets the thickness of the divider between the parts, in UI units.</summary>
        /// <remarks>Set by this split button's looks.</remarks>
        public float DividerThickness { get; private set; }

        /// <inheritdoc />
        protected override bool Fits(IStyle style)
        {
            return style is IStyle<SplitButton>;
        }

        /// <inheritdoc />
        protected override ElementLook NewLook()
        {
            return new SplitButtonLook();
        }

        /// <inheritdoc />
        protected override void Apply(ElementLook look)
        {
            base.Apply(look);

            var split = (SplitButtonLook)look;
            _end.Style = split.EndStyle;
            DividerColor = split.DividerColor ?? Color.White;
            DividerThickness = split.DividerThickness ?? NeutralDividerThickness;
        }

        /// <inheritdoc />
        /// <remarks>As wide as a button holding its content, and the end part's width while the end part shows.</remarks>
        protected override Vector2 MeasureContent(IGraphics g, Vector2 available)
        {
            // Measured while hidden too, which settles it, so a later change to it reaches this split button.
            var inset = Inset;
            _end.Measure(g, new Vector2(available.X, available.Y + inset.Vertical));
            var end = _end.DesiredSize;
            var main = base.MeasureContent(g, new Vector2(MathHelper.Max(0f, available.X - end.X), available.Y));
            return new Vector2(main.X + end.X, MathHelper.Max(main.Y, end.Y - inset.Vertical));
        }

        /// <inheritdoc />
        /// <remarks>
        ///     Lays the content inside the padding of what the end part leaves, and the end part across the full height of
        ///     the right end, over the frame.
        /// </remarks>
        protected override void ArrangeContent(RectangleF bounds)
        {
            if (!_end.IsVisible)
            {
                base.ArrangeContent(bounds);
                return;
            }

            var box = Bounds;
            var wide = MathHelper.Min(_end.DesiredSize.X, box.Width);
            base.ArrangeContent(new RectangleF(bounds.X, bounds.Y, MathHelper.Max(0f, bounds.Width - wide), bounds.Height));
            _end.Arrange(new RectangleF(box.X + box.Width - wide, box.Y, wide, box.Height));
        }

        /// <inheritdoc />
        /// <remarks>Draws the end part over the frame, and the divider along its left edge.</remarks>
        protected override void DrawContent(IGraphics g)
        {
            base.DrawContent(g);
            if (!_end.IsVisible)
                return;

            _end.Draw(g);
            if (DividerColor.A > 0 && DividerThickness > 0f)
                g.Fill(new RectangleF(_end.Bounds.X, Bounds.Y, DividerThickness, Bounds.Height), DividerColor);
        }

        /// <inheritdoc />
        /// <remarks>Only the end part takes presses, where it shows; a press on the content reaches the split button.</remarks>
        protected override Element HitTestContent(Vector2 point)
        {
            return _end.IsVisible && _end.Holds(point) ? _end.HitTest(point) : null;
        }
    }
}
