using Lumel.Images;
using Lumel.Layout;
using Lumel.Text;
using VRage.Utils;
using VRageMath;
using Xunit;

namespace Lumel.Tests;

/// <summary>Rich text trimmed to one line, cut short with an ellipsis where it is too wide.</summary>
public class RichTextTrimTests
{
    const float Wide = 200f;

    /// <summary>Trimmed text that fits shows all its words on one line, with no ellipsis.</summary>
    [Fact]
    public void TextThatFitsIsShownWhole()
    {
        var (easel, text) = Laid("Short **name**");

        Assert.Equal(new[] { "Short ", "name" }, easel.Written.Select(w => w.Text));
        Assert.Equal(20f, text.Bounds.Height, 1f);
    }

    /// <summary>
    ///     Trimmed text too wide for its width is one line, ending in an ellipsis within the width, the cut word in its
    ///     own face.
    /// </summary>
    [Fact]
    public void TextTooWideEndsInAnEllipsisOnOneLine()
    {
        var (easel, text) = Laid("A **name that runs on far longer than the width it is given** here");

        var last = easel.Written.Last();
        Assert.EndsWith("…", last.Text);
        Assert.Equal("Bold", last.Font);
        Assert.Single(easel.Written.Select(w => w.Position.Y).Distinct());
        Assert.Equal(20f, text.Bounds.Height, 1f);
        Assert.True(last.Position.X + easel.WidthOf(last.Text!) <= (text.Bounds.X + Wide) * easel.Pixels + 1f, "the ellipsis runs past the width");
    }

    /// <summary>A word too wide for the width on its own is cut inside the word.</summary>
    [Fact]
    public void AWordTooWideOnItsOwnIsCutInside()
    {
        var (easel, _) = Laid("Supercalifragilisticexpialidocious_and_then_some_more_letters");

        var only = Assert.Single(easel.Written);
        Assert.StartsWith("Super", only.Text);
        Assert.EndsWith("…", only.Text);
    }

    /// <summary>Trimmed text shows only the first line of its first block: nothing after a line break or in the next block.</summary>
    [Fact]
    public void OnlyTheFirstLineIsShown()
    {
        var (easel, text) = Laid("First\nSecond\n\nNext block");

        Assert.Equal(new[] { "First" }, easel.Written.Select(w => w.Text));
        Assert.Equal(20f, text.Bounds.Height, 1f);
    }

    /// <summary>
    ///     A picture held to a strong name by a no-break space stays on the line, and the name after it is cut short;
    ///     a picture past the width is left off for an ellipsis.
    /// </summary>
    [Fact]
    public void APictureStaysAndTheNameAfterItIsCut()
    {
        var (easel, _) = Laid("![](Mark =20)&nbsp;**A name far longer than the width it is given**", new Pictures());
        Assert.Single(easel.Sprites, sprite => sprite.Material.String == "Mark");
        Assert.EndsWith("…", easel.Written.Last().Text);

        var (late, _) = Laid("A sentence that fills the line ![](Mark =20)", new Pictures());
        Assert.DoesNotContain(late.Sprites, sprite => sprite.Material.String == "Mark");
        Assert.EndsWith("…", late.Written.Last().Text);
    }

    static (Easel, RichText) Laid(string markdown, IImageCatalog? images = null)
    {
        var text = new RichText
        {
            Document = Markdown.Parse(markdown),
            TextWrapping = TextWrapping.Trim,
            Base = { FontSize = 20f, StrongFont = "Bold" },
            Placement = FixedSize.Width(Wide)
        };

        var column = new VStack { Children = { text } };
        return (images == null ? new Easel(column, 1920f, 1080f) : new Easel(column, 1920f, 1080f, images), text);
    }

    /// <summary>An <see cref="IImageCatalog" /> that resolves the locator <c>Mark</c> to a square picture.</summary>
    sealed class Pictures : IImageCatalog
    {
        static readonly Sprite Mark = new Sprite(MyStringId.GetOrCompute("Mark"), new Vector2(64f, 64f));

        public IImageSource? Find(string locator) => locator == "Mark" ? Mark : null;
    }
}
