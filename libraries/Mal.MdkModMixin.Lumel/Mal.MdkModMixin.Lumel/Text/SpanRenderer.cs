using System.Text;
using Lumel.Drawing;
using VRageMath;

namespace Lumel.Text
{
    /// <summary>
    ///     Measures and draws the words of a span in place of the rich text that lays them out, for a span of a class whose
    ///     look names it.
    /// </summary>
    /// <remarks>
    ///     The rich text breaks a span at its spaces, and only where <see cref="KeepsWhole" /> is false. It measures a piece
    ///     for every word it tries on a line, so <see cref="Measure" /> runs often while laying out, and never while
    ///     drawing; <see cref="Draw" /> runs every frame.
    /// </remarks>
    public abstract class SpanRenderer
    {
        /// <summary>Gets whether a span is laid out as one piece, never broken across lines.</summary>
        public virtual bool KeepsWhole => false;

        /// <summary>
        ///     Returns the room <paramref name="words" /> take when drawn as <paramref name="piece" />, everything drawn
        ///     beside them included: its width, and how far it reaches above and below the line, which the line makes room
        ///     for.
        /// </summary>
        public abstract SpanSize Measure(IGraphics g, StringBuilder words, SpanPiece piece);

        /// <summary>
        ///     Draws <paramref name="words" /> as <paramref name="piece" /> in <paramref name="box" />, as wide as
        ///     <see cref="Measure" /> returned and as tall as a line of the piece's size, with the room it reaches above and
        ///     below kept clear, where <paramref name="ink" /> is the
        ///     color the words would have.
        /// </summary>
        public abstract void Draw(IGraphics g, string words, SpanPiece piece, RectangleF box, Color ink);
    }
}
