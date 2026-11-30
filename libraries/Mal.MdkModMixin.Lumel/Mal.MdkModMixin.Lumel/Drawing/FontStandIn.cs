namespace Lumel.Drawing
{
    /// <summary>
    ///     A face drawn in place of a font the game has not loaded, scaled and moved down to sit where that font's
    ///     letters would.
    /// </summary>
    public sealed class FontStandIn
    {
        /// <summary>
        ///     Creates a stand-in drawn in <paramref name="face" /> at <paramref name="scale" /> of the size asked for,
        ///     moved down by <paramref name="drop" /> of that size.
        /// </summary>
        public FontStandIn(string face, float scale, float drop)
        {
            Face = face;
            Scale = scale;
            Drop = drop;
        }

        /// <summary>Gets the name of the face drawn.</summary>
        public string Face { get; }

        /// <summary>Gets the size the face is drawn at, as a fraction of the size asked for.</summary>
        /// <remarks>Text in it still takes a line of the size asked for.</remarks>
        public float Scale { get; }

        /// <summary>Gets how far the face is moved down, as a fraction of the size asked for.</summary>
        public float Drop { get; }
    }
}
