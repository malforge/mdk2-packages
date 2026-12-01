using System;
using VRage.Utils;
using VRageMath;

namespace Lumel.Drawing
{
    /// <summary>Filled shapes drawn from the sprites every host has.</summary>
    public static class Shapes
    {
        // The side of Textures\Sprites\Lumel_Disc.dds, in texels.
        const int DiscTexels = 128;

        // A text panel's own sprite: a half circle filling the top half of its square, its flat edge across the middle.
        static readonly MyStringId PanelHalfCircle = MyStringId.GetOrCompute("SemiCircle");

        /// <summary>
        ///     Fills <paramref name="box" /> with <paramref name="color" /> as a pill: a rectangle whose left and right ends
        ///     are half circles as tall as it.
        /// </summary>
        /// <remarks>A box narrower than it is tall has ends as wide as half of it.</remarks>
        public static void FillPill(this IGraphics g, RectangleF box, Color color)
        {
            g.FillPill(box, color, true, true);
        }

        /// <summary>
        ///     Fills <paramref name="box" /> with <paramref name="color" /> as a pill whose left end is a half circle where
        ///     <paramref name="roundLeft" /> is true and square otherwise, and its right end likewise by
        ///     <paramref name="roundRight" />.
        /// </summary>
        /// <remarks>A box narrower than it is tall has round ends as wide as half of it.</remarks>
        public static void FillPill(this IGraphics g, RectangleF box, Color color, bool roundLeft, bool roundRight)
        {
            var end = Math.Min(box.Height, box.Width) * 0.5f;
            if (end <= 0f)
                return;

            var left = roundLeft ? end : 0f;
            var right = roundRight ? end : 0f;
            if (g.SupportsSourceRectangles)
            {
                if (roundLeft)
                    g.DrawSprite(LumelMaterials.Disc, new RectangleF(box.X, box.Y, end, box.Height), new Rectangle(0, 0, DiscTexels / 2, DiscTexels), color);

                if (roundRight)
                {
                    g.DrawSprite(LumelMaterials.Disc, new RectangleF(box.Right - end, box.Y, end, box.Height),
                        new Rectangle(DiscTexels / 2, 0, DiscTexels / 2, DiscTexels), color);
                }
            }
            else
            {
                var side = new Vector2(end * 2f, box.Height);
                if (roundLeft)
                    g.DrawSprite(PanelHalfCircle, new RectangleF(new Vector2(box.X, box.Y), side), color, -MathHelper.PiOver2);

                if (roundRight)
                    g.DrawSprite(PanelHalfCircle, new RectangleF(new Vector2(box.Right - side.X, box.Y), side), color, MathHelper.PiOver2);
            }

            if (box.Width > left + right)
                g.Fill(new RectangleF(box.X + left, box.Y, box.Width - left - right, box.Height), color);
        }
    }
}
