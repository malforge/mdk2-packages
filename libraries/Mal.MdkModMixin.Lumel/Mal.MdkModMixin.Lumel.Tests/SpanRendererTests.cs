using System.Text;
using Lumel.Drawing;
using Lumel.Text;
using VRageMath;
using Xunit;

namespace Lumel.Tests;

/// <summary>A span whose class's look names a renderer, which measures and draws its words in place of the text.</summary>
public class SpanRendererTests
{
    const float Size = 20f;

    // Recording measures each letter as half the size wide.
    const float Letter = Size * 0.5f;

    /// <summary>The renderer draws the span's words in the box it measured, where the words would start, in their ink.</summary>
    [Fact]
    public void TheRendererDrawsTheSpanInItsBox()
    {
        var tags = new Tags();
        Laid("Hi [Bob]{.tag color=red} there", 400f, tags);

        var drawn = Assert.Single(tags.Drawn);
        Assert.Equal("Bob", drawn.Words);
        Assert.Equal("tag", drawn.Piece.Class);
        Assert.True(drawn.Piece.StartsSpan);
        Assert.True(drawn.Piece.EndsSpan);
        Assert.Equal(3 * Letter, drawn.Box.X, 2);
        Assert.Equal(Tags.Icon + 3 * Letter, drawn.Box.Width, 2);
        Assert.Equal(Size, drawn.Box.Height, 2);
        Assert.Equal(Color.Red, drawn.Ink);
    }

    /// <summary>A span too wide for its line breaks at a space, its pieces told where the break cut it.</summary>
    [Fact]
    public void ASpanBreaksAtItsSpaces()
    {
        var tags = new Tags();
        Laid("[aa bb cc dd]{.tag}", 100f, tags);

        Assert.Equal(new[] { "aa bb cc", "dd" }, tags.Drawn.Select(d => d.Words));
        Assert.Equal(new[] { true, false }, tags.Drawn.Select(d => d.Piece.StartsSpan));
        Assert.Equal(new[] { false, true }, tags.Drawn.Select(d => d.Piece.EndsSpan));
        Assert.Equal(Size, tags.Drawn[1].Box.Y - tags.Drawn[0].Box.Y, 2);
    }

    /// <summary>What the renderer adds to a span counts toward whether its first word fits on the line.</summary>
    [Fact]
    public void WhatTheRendererAddsCountsTowardTheFit()
    {
        var tags = new Tags();
        Laid("abcdefg [ab]{.tag}", 100f, tags);

        var drawn = Assert.Single(tags.Drawn);
        Assert.Equal(0f, drawn.Box.X, 2);
        Assert.Equal(Size, drawn.Box.Y, 2);
    }

    /// <summary>A renderer that keeps its spans whole has a span moved to the next line as one piece.</summary>
    [Fact]
    public void ASpanKeptWholeIsNeverBroken()
    {
        var tags = new Tags { Whole = true };
        Laid("x [aa bb cc dd ee]{.tag}", 100f, tags);

        var drawn = Assert.Single(tags.Drawn);
        Assert.Equal("aa bb cc dd ee", drawn.Words);
        Assert.Equal(Size, drawn.Box.Y, 2);
    }

    /// <summary>Trimmed text cuts a span short with an ellipsis inside the width, and the cut piece ends the span.</summary>
    [Fact]
    public void ATrimmedSpanEndsInAnEllipsis()
    {
        var tags = new Tags();
        var text = Laid("[aa bb cc dd]{.tag}", 100f, tags, TextWrapping.Trim);

        var drawn = Assert.Single(tags.Drawn);
        Assert.EndsWith("…", drawn.Words);
        Assert.True(drawn.Piece.EndsSpan);
        Assert.True(drawn.Box.Right <= text.Bounds.Right + 0.01f, "the cut span runs past the width");
    }

    /// <summary>Two spans of one class side by side are drawn as two spans.</summary>
    [Fact]
    public void NeighboringSpansAreDrawnApart()
    {
        var tags = new Tags();
        Laid("[a]{.tag}[b]{.tag}", 400f, tags);

        Assert.Equal(new[] { "a", "b" }, tags.Drawn.Select(d => d.Words));
        Assert.All(tags.Drawn, d => Assert.True(d.Piece.StartsSpan && d.Piece.EndsSpan));
    }

    /// <summary>Spans are measured while laying out, and drawing them again measures nothing.</summary>
    [Fact]
    public void DrawingMeasuresNothing()
    {
        var tags = new Tags();
        var text = Laid("[aa bb]{.tag} and [cc]{.tag}", 400f, tags);
        var measured = tags.Measured;

        text.Draw(new Recording(new RectangleF(0f, 0f, 400f, 400f)));

        Assert.Equal(measured, tags.Measured);
        Assert.Equal(4, tags.Drawn.Count);
    }

    /// <summary>A span drawn by a code renderer looks exactly like code drawn by the text's own code looks.</summary>
    [Fact]
    public void ACodeRendererOnAClassDrawsCodesPill()
    {
        var padding = new Thickness(8f, 2f);
        var back = new Color(0, 0, 0, 120);

        var builtIn = new Recording(new RectangleF(0f, 0f, 100f, 400f));
        Lay(new RichText
        {
            Base = { FontSize = Size, CodeBackground = back, CodeShape = BoxShape.Pill, CodePadding = padding },
            Document = Markdown.Parse("Run `aa bb cc dd` now")
        }, builtIn);

        var classed = new Recording(new RectangleF(0f, 0f, 100f, 400f));
        Lay(new RichText
        {
            Base =
            {
                FontSize = Size, CodePadding = padding,
                Spans = { ["mono"] = { Renderer = new CodeSpanRenderer { Background = back, Shape = BoxShape.Pill, Padding = padding } } }
            },
            Document = Markdown.Parse("Run [aa bb cc dd]{.mono} now", true)
        }, classed);

        Assert.NotEmpty(builtIn.Pieces);
        Assert.Equal(builtIn.Pieces, classed.Pieces);
        Assert.Equal(builtIn.Fills, classed.Fills);
    }

    static RichText Laid(string markdown, float width, Tags tags, TextWrapping wrapping = TextWrapping.Wrap)
    {
        var text = new RichText
        {
            Base = { FontSize = Size, Spans = { ["tag"] = { Renderer = tags } } },
            TextWrapping = wrapping,
            Document = Markdown.Parse(markdown, true)
        };

        Lay(text, new Recording(new RectangleF(0f, 0f, width, 400f)));
        return text;
    }

    static void Lay(RichText text, Recording g)
    {
        var room = g.ScreenBounds;
        text.Measure(g, new Vector2(room.Width, room.Height));
        text.Arrange(room);
        text.Draw(g);
    }

    /// <summary>A renderer that puts an icon in front of a span's first piece, and writes down what it is asked.</summary>
    sealed class Tags : SpanRenderer
    {
        public const float Icon = 20f;

        public bool Whole { get; set; }

        public int Measured { get; private set; }

        public List<(string Words, SpanPiece Piece, RectangleF Box, Color Ink)> Drawn { get; } = new List<(string, SpanPiece, RectangleF, Color)>();

        public override bool KeepsWhole => Whole;

        public override float Measure(IGraphics g, StringBuilder words, SpanPiece piece)
        {
            Measured++;
            return (piece.StartsSpan ? Icon : 0f) + g.MeasureText(piece.Font, words, piece.Size).X;
        }

        public override void Draw(IGraphics g, string words, SpanPiece piece, RectangleF box, Color ink) => Drawn.Add((words, piece, box, ink));
    }
}
