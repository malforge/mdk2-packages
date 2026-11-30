using Lumel.Drawing;
using Lumel.Layout;
using Lumel.Text;
using VRageMath;
using Xunit;

namespace Lumel.Tests;

/// <summary>Blocks of code: read from a fence as written, and laid out on one box in the code face.</summary>
public class CodeBlockTests
{
    static readonly Color Wash = new Color(0, 0, 0, 120);

    /// <summary>A fence's lines are one block of code, taken as written: spaces kept and markdown left as words.</summary>
    [Fact]
    public void AFenceHoldsItsLinesAsWritten()
    {
        var document = Markdown.Parse("Before\n```lua\n# Heading\n  - **item**\n```\nAfter");

        Assert.Equal(new[] { BlockKind.Paragraph, BlockKind.CodeBlock, BlockKind.Paragraph }, document.Blocks.Select(b => b.Kind));
        Assert.Equal(new[] { "# Heading", "  - **item**" }, Lines(document.Blocks[1]));
    }

    /// <summary>A fence of tildes opens a block too, and only a fence of its own mark at least as long closes it.</summary>
    [Fact]
    public void OnlyALongEnoughFenceOfTheSameMarkCloses()
    {
        var document = Markdown.Parse("~~~~\n```\n~~~\n~~~~\nafter");

        Assert.Equal(new[] { "```", "~~~" }, Lines(document.Blocks[0]));
        Assert.Equal(BlockKind.Paragraph, document.Blocks[1].Kind);
    }

    /// <summary>A fence never closed runs to the end of the document.</summary>
    [Fact]
    public void AnUnclosedFenceRunsToTheEnd()
    {
        var document = Markdown.Parse("```\none\n\ntwo");

        Assert.Equal(new[] { "one", "", "two" }, Lines(Assert.Single(document.Blocks)));
    }

    /// <summary>The spaces before an indented fence are taken off each of its lines, and no more.</summary>
    [Fact]
    public void AnIndentedFenceTakesItsIndentOffItsLines()
    {
        var document = Markdown.Parse("  ```\n    deep\n plain\n  ```");

        Assert.Equal(new[] { "  deep", "plain" }, Lines(Assert.Single(document.Blocks)));
    }

    /// <summary>
    ///     A block of code is drawn as one box across the width behind all its lines, each line in the code face with
    ///     its spaces kept, and no pill behind any of them.
    /// </summary>
    [Fact]
    public void ABlockOfCodeIsOneBoxBehindItsLines()
    {
        var easel = Laid("```\nif (open)\n    Close();\n```", 400f);

        var box = Assert.Single(easel.Sprites, sprite => sprite.Color == Wash);
        var lines = easel.Written.ToList();

        Assert.Equal(new[] { "if (open)", "    Close();" }, lines.Select(line => line.Text));
        Assert.All(lines, line => Assert.Equal("Mono", line.Font));
        Assert.Equal(400f * easel.Pixels, box.Destination.Width, 1f);
        Assert.Equal(12f * easel.Pixels, lines[0].Position.X - box.Destination.X, 1f);
        Assert.True(box.Destination.Bottom > lines[1].Position.Y, "the box ends above the last line");
    }

    /// <summary>A line too long for the box is broken at its last space that fits, and carries on under itself.</summary>
    [Fact]
    public void ALongLineBreaksAtASpace()
    {
        var easel = Laid("```\none two three four five six seven eight nine ten eleven twelve\n```", 200f);

        var lines = easel.Written.ToList();

        Assert.True(lines.Count > 1, "the line did not break");
        Assert.All(lines.Take(lines.Count - 1), line => Assert.EndsWith(" ", line.Text));
        Assert.Equal(lines[0].Position.X, lines[1].Position.X);
    }

    static string[] Lines(Block block) => block.Runs.Where(run => !run.IsBreak).Select(run => run.Text).ToArray();

    static Easel Laid(string markdown, float wide)
    {
        var text = new RichText
        {
            Document = Markdown.Parse(markdown),
            Base = { FontSize = 20f, CodeFont = "Mono", CodeBackground = Wash, CodeShape = BoxShape.Pill, CodeBlockPadding = new Thickness(12f, 8f) },
            Placement = FixedSize.Width(wide)
        };

        return new Easel(new VStack { Children = { text } }, 1920f, 1080f);
    }
}
