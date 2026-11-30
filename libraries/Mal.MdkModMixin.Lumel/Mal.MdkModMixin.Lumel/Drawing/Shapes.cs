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
            var end = Math.Min(box.Height, box.Width) * 0.5f;
            if (end <= 0f)
                return;

            if (g.SupportsSourceRectangles)
            {
                g.DrawSprite(LumelMaterials.Disc, new RectangleF(box.X, box.Y, end, box.Height), new Rectangle(0, 0, DiscTexels / 2, DiscTexels), color);
                g.DrawSprite(LumelMaterials.Disc, new RectangleF(box.Right - end, box.Y, end, box.Height),
                    new Rectangle(DiscTexels / 2, 0, DiscTexels / 2, DiscTexels), color);
            }
            else
            {
                var side = new Vector2(end * 2f, box.Height);
                var middle = box.Y + (box.Height - side.Y) * 0.5f;
                g.DrawSprite(PanelHalfCircle, new RectangleF(new Vector2(box.X, middle), side), color, -MathHelper.PiOver2);
                g.DrawSprite(PanelHalfCircle, new RectangleF(new Vector2(box.Right - side.X, middle), side), color, MathHelper.PiOver2);
            }

            if (box.Width > end * 2f)
                g.Fill(new RectangleF(box.X + end, box.Y, box.Width - end * 2f, box.Height), color);
        }
    }
}
