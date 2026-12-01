using Sandbox.Definitions;
using VRage.Game;
using VRage.Game.Definitions;

namespace Lumel.Drawing
{
    /// <summary>
    ///     The fonts the game has loaded, its own and those of the mods in the world, by the names of their
    ///     definitions.
    /// </summary>
    public static class GameFonts
    {
        /// <summary>
        ///     The game's own font for its screen text, which is used to draw text in a font the game has not loaded.
        /// </summary>
        public const string Default = "White";

        /// <summary>The game's own fixed-width font.</summary>
        public const string Monospace = "Monospace";

        /// <summary>The fixed-width font of the Maltek Mono mod, cut to the line and baseline of the game's own fonts.</summary>
        public const string MaltekMono = "MaltekMono";

        // Chosen by eye from pictures of the two side by side in code's box: at one size Monospace's letters are wider
        // and taller than Maltek Mono's, and shrunk they sit low in their line.
        static readonly FontStandIn MonospaceForMaltekMono = new FontStandIn(Monospace, 0.8f, 0.07f);

        /// <summary>Returns true if the game has loaded a font named <paramref name="font" />.</summary>
        public static bool Exists(string font)
        {
            var definitions = MyDefinitionManager.Static;
            return definitions != null && definitions.GetDefinition(
                new MyDefinitionId(typeof(MyObjectBuilder_FontDefinition), font)) is MyFontDefinition;
        }

        /// <summary>
        ///     Returns the face drawn in place of <paramref name="font" /> where the game has not loaded it, or null to
        ///     draw <see cref="Default" /> at the size asked for.
        /// </summary>
        public static FontStandIn StandInFor(string font)
        {
            return font == MaltekMono ? MonospaceForMaltekMono : null;
        }
    }
}
