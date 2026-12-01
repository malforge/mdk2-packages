using System.Text;
using Lumel.Drawing;
using VRageMath;

namespace Lumel.Text
{
    /// <summary>
    ///     Draws a span as code: its words on a box that reaches past them by <see cref="Padding" />, square where a line
    ///     break cuts the span.
    /// </summary>
    /// <remarks>Rich text draws its code with one, set from its code looks.</remarks>
    public class CodeSpanRenderer : SpanRenderer
    {
        /// <summary>Gets or sets how far the box reaches past the words on each side, in UI units.</summary>
        /// <remarks>The top and bottom reach past the line, and neighboring text stays clear of the left and right.</remarks>
        public Thickness Padding { get; set; }

        /// <summary>Gets or sets the color of the box, or null for none.</summary>
        public Color? Background { get; set; }

        /// <summary>Gets or sets the shape of the box.</summary>
        public BoxShape Shape { get; set; }

        /// <inheritdoc />
        public override SpanSize Measure(IGraphics g, StringBuilder words, SpanPiece piece)
        {
            return new SpanSize(Padding.Left + g.MeasureText(piece.Font, words, piece.Size).X + Padding.Right);
        }

        /// <inheritdoc />
        public override void Draw(IGraphics g, string words, SpanPiece piece, RectangleF box, Color ink)
        {
            if (Background.HasValue)
            {
                var back = new RectangleF(box.X, box.Y - Padding.Top, box.Width, box.Height + Padding.Vertical);
                if (Shape == BoxShape.Pill)
                    g.FillPill(back, Background.Value, piece.StartsSpan, piece.EndsSpan);
                else
                    g.Fill(back, Background.Value);
            }

            g.DrawText(piece.Font, words, new Vector2(box.X + Padding.Left, box.Y), piece.Size, ink);
        }
    }
}
