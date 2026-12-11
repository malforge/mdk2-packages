using Lumel.Styling;

namespace Lumel.Layout
{
    /// <summary>
    ///     A column of rows, one per item, that holds rows only for the items in view: what a virtual list of any kind of
    ///     key and row has, its spacing and its looks.
    /// </summary>
    public abstract class VirtualList : Element
    {
        float _spacing;

        /// <summary>Gets or sets the style of this list, or null to use the theme's default style for virtual lists.</summary>
        public new IStyle<VirtualList> Style
        {
            get { return (IStyle<VirtualList>)StyleSet; }
            set { SetStyle(value); }
        }

        /// <summary>Gets this list's own look, applied in every state on top of its style's.</summary>
        public new StackLook Base => (StackLook)base.Base;

        /// <summary>Gets this list's own look for when it is hovered, applied on top of its style's.</summary>
        public new StackLook PointerOver => (StackLook)base.PointerOver;

        /// <summary>Gets this list's own look for when it is disabled, applied on top of its style's.</summary>
        public new StackLook Disabled => (StackLook)base.Disabled;

        /// <summary>
        ///     Gets this list's own look for <paramref name="state" />, or for every state that includes it, applied on
        ///     top of its style's.
        /// </summary>
        public new StackLook this[State state] => (StackLook)base[state];

        /// <summary>Gets the blank space between one row and the next.</summary>
        /// <remarks>Set by this list's looks.</remarks>
        public float Spacing
        {
            get { return _spacing; }
            private set
            {
                if (_spacing == value)
                    return;

                _spacing = value;
                OnSpacingChanged();
            }
        }

        /// <summary>Called when <see cref="Spacing" /> has changed.</summary>
        protected abstract void OnSpacingChanged();

        /// <inheritdoc />
        protected override bool Fits(IStyle style)
        {
            return style is IStyle<VirtualList>;
        }

        /// <inheritdoc />
        protected override ElementLook NewLook()
        {
            return new StackLook();
        }

        /// <inheritdoc />
        protected override void Apply(ElementLook look)
        {
            base.Apply(look);
            Spacing = ((StackLook)look).Spacing ?? 0f;
        }
    }
}
