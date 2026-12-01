namespace Lumel.Text
{
    /// <summary>
    ///     The room a piece of a span takes as a <see cref="SpanRenderer" /> measures it: its width, and how far it reaches
    ///     above and below its line, which the line makes room for.
    /// </summary>
    public struct SpanSize
    {
        /// <summary>Creates a size <paramref name="width" /> wide that stays within its line.</summary>
        public SpanSize(float width)
            : this(width, 0f, 0f)
        {
        }

        /// <summary>
        ///     Creates a size <paramref name="width" /> wide that reaches <paramref name="above" /> above its line and
        ///     <paramref name="below" /> below it.
        /// </summary>
        public SpanSize(float width, float above, float below)
        {
            Width = width;
            Above = above;
            Below = below;
        }

        /// <summary>Gets the width, in UI units.</summary>
        public float Width { get; }

        /// <summary>Gets how far the piece reaches above the top of its line, in UI units.</summary>
        public float Above { get; }

        /// <summary>Gets how far the piece reaches below the bottom of its line, in UI units.</summary>
        public float Below { get; }
    }
}
