using Lumel.Styling;

namespace Lumel.Controls
{
    /// <summary>The style of a split button: its main part's text and box, its end part's style, and its divider.</summary>
    public class SplitButtonStyle : Style<SplitButton, SplitButtonLook>
    {
        /// <summary>Creates a style that sets nothing, leaving the split button at its neutral values.</summary>
        public SplitButtonStyle()
        {
        }

        /// <summary>
        ///     Creates a style that includes everything in <paramref name="basedOn" />, with whatever this style sets
        ///     layered over it.
        /// </summary>
        public SplitButtonStyle(IStyle<Button> basedOn) : base(basedOn)
        {
        }

        /// <summary>Gets the look changes applied while the pointer is pressed on the main part.</summary>
        public SplitButtonLook Pressed => this[Button.Pressed];
    }
}
