using Lumel.Text;
using Lumel.Drawing;
using Lumel.Layout;
using Lumel.Viewing;
using VRage.Game.GUI.TextPanel;
using VRageMath;
using Xunit;

namespace Lumel.Tests;

/// <summary>Inside a clip, an element whose bounds lie wholly outside it is not drawn, its children included.</summary>
public class DrawCullingTests
{
    const float Wide = 300f;
    const float High = 200f;
    const float RowHeight = 20f;
    const int Rows = 100;

    /// <summary>A long list in a scroll view draws only the rows its view shows, at the top and scrolled down.</summary>
    [Fact]
    public void AScrollViewDrawsOnlyTheRowsInView()
    {
        var (view, easel) = List();

        Assert.Equal(Enumerable.Range(0, 10).Select(Name), easel.Written.Select(c => c.Text));

        view.ScrollBy(1010f);
        easel.Draw(Wide, High);

        Assert.Equal(Enumerable.Range(50, 11).Select(Name), easel.Written.Select(c => c.Text));
    }

    /// <summary>The number of draw commands a long list costs is set by its view, whatever its length.</summary>
    [Fact]
    public void AListCostsTheSameDrawingWhateverItsLength()
    {
        var (_, shortList) = List(20);
        var (_, longList) = List(1000);

        Assert.Equal(shortList.Commands.Count, longList.Commands.Count);
    }

    /// <summary>A row its render transform moves into the view is drawn, and one it moves out is not.</summary>
    [Fact]
    public void TheRenderTransformDecidesWhereARowIsSeen()
    {
        var (_, easel, rows) = ListWithRows(Rows);

        rows[50].RenderTransform = RenderTransform.Moved(new Vector2(0f, -900f));
        rows[0].RenderTransform = RenderTransform.Moved(new Vector2(0f, 500f));
        easel.Draw(Wide, High);

        var written = easel.Written.Select(c => c.Text).ToList();
        Assert.Contains(Name(50), written);
        Assert.DoesNotContain(Name(0), written);
    }

    /// <summary>A row only partly in view is drawn.</summary>
    [Fact]
    public void ARowPartlyInViewIsDrawn()
    {
        var (view, easel) = List();

        view.ScrollBy(RowHeight / 2f);
        easel.Draw(Wide, High);

        var written = easel.Written.Select(c => c.Text).ToList();
        Assert.Equal(Name(0), written.First());
        Assert.Equal(Name(10), written.Last());
    }

    /// <summary>With nothing clipping, everything is drawn, out on the screen's edge or past it.</summary>
    [Fact]
    public void WithNothingClippingEverythingIsDrawn()
    {
        var column = new VStack();
        for (var i = 0; i < Rows; i++)
            column.Children.Add(new Label { Text = Name(i), Placement = FixedSize.Height(RowHeight) });

        var easel = new Easel(column, Wide, High);

        Assert.Equal(Rows, easel.Written.Count());
    }

    /// <summary>A clip excludes a rectangle wholly outside it, and only that, and an empty clip excludes everything.</summary>
    [Fact]
    public void AClipExcludesWhatLiesWhollyOutsideIt()
    {
        var clips = new ClipStack();
        Assert.False(clips.Excludes(new RectangleF(-500f, -500f, 10f, 10f)));

        clips.Push(new RectangleF(0f, 0f, 100f, 100f));
        Assert.True(clips.Excludes(new RectangleF(0f, 100f, 100f, 10f)));
        Assert.True(clips.Excludes(new RectangleF(-10f, 0f, 10f, 100f)));
        Assert.True(clips.Excludes(new RectangleF(100f, 0f, 10f, 100f)));
        Assert.True(clips.Excludes(new RectangleF(0f, -10f, 100f, 10f)));
        Assert.False(clips.Excludes(new RectangleF(-10f, -10f, 11f, 11f)));
        Assert.False(clips.Excludes(new RectangleF(50f, 50f, 0f, 0f)));

        clips.Push(new RectangleF(200f, 200f, 10f, 10f));
        Assert.True(clips.Excludes(new RectangleF(0f, 0f, 1000f, 1000f)));
    }

    /// <summary>On a text panel, a rectangle is weighed against the clip where both land on the texture, transforms included.</summary>
    [Fact]
    public void ATextPanelWeighsWhatItDrawsAgainstItsClip()
    {
        var sprites = new List<MySprite>();
        var graphics = new SpriteGraphics(new PanelSurface("White"), sprites, null!, () => 0);
        graphics.Begin();

        Assert.False(graphics.IsClippedAway(new RectangleF(500f, 0f, 10f, 10f)));

        graphics.PushClip(new RectangleF(0f, 0f, 100f, 100f));
        Assert.True(graphics.IsClippedAway(new RectangleF(500f, 0f, 10f, 10f)));
        Assert.False(graphics.IsClippedAway(new RectangleF(50f, 50f, 10f, 10f)));

        graphics.PushTransform(RenderTransform.Moved(new Vector2(-450f, 0f)), Vector2.Zero);
        Assert.False(graphics.IsClippedAway(new RectangleF(500f, 0f, 10f, 10f)));
        graphics.PopTransform();
        graphics.PopClip();
    }

    static string Name(int row) => "Row " + row;

    static (ScrollView View, Easel Easel) List(int rows = Rows)
    {
        var (view, easel, _) = ListWithRows(rows);
        return (view, easel);
    }

    static (ScrollView View, Easel Easel, List<Label> Rows) ListWithRows(int rows)
    {
        var labels = new List<Label>();
        var column = new VStack();
        for (var i = 0; i < rows; i++)
        {
            var label = new Label { Text = Name(i), Placement = FixedSize.Height(RowHeight) };
            labels.Add(label);
            column.Children.Add(label);
        }

        var view = new ScrollView { Content = column };
        return (view, new Easel(view, Wide, High), labels);
    }
}
