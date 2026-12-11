using Lumel.Styling;

namespace Lumel.Layout
{
    /// <summary>The style for a virtual list: its box and the space between its rows.</summary>
    public class VirtualListStyle : Style<VirtualList, StackLook>
    {
        /// <summary>Creates a style that sets nothing, leaving the list at its neutral values.</summary>
        public VirtualListStyle()
        {
        }

        /// <summary>
        ///     Creates a style that includes everything in <paramref name="basedOn" />, with whatever this style sets
        ///     applied on top.
        /// </summary>
        public VirtualListStyle(IStyle<Element> basedOn) : base(basedOn)
        {
        }
    }
}
