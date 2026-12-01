namespace Lumel.Text
{
    /// <summary>The part of a span that one line holds, as a <see cref="SpanRenderer" /> is given it.</summary>
    public struct SpanPiece
    {
        /// <summary>
        ///     Creates a piece of a span of <paramref name="className" /> whose words would be in <paramref name="font" /> at
        ///     <paramref name="size" />, which starts the span where <paramref name="startsSpan" /> is true and ends it where
        ///     <paramref name="endsSpan" /> is true.
        /// </summary>
        public SpanPiece(string className, string font, float size, bool startsSpan, bool endsSpan)
        {
            Class = className;
            Font = font;
            Size = size;
            StartsSpan = startsSpan;
            EndsSpan = endsSpan;
        }

        /// <summary>Gets the class of the span, or null for code.</summary>
        public string Class { get; }

        /// <summary>Gets the font the words would be drawn in.</summary>
        public string Font { get; }

        /// <summary>Gets the font size of the line, in UI units.</summary>
        public float Size { get; }

        /// <summary>Gets whether the piece starts the span, rather than carrying on from the line above.</summary>
        public bool StartsSpan { get; }

        /// <summary>
        ///     Gets whether the piece ends the span, rather than being broken off at the end of its line with the span carrying
        ///     on below.
        /// </summary>
        /// <remarks>A piece cut short with an ellipsis ends the span.</remarks>
        public bool EndsSpan { get; }
    }
}
