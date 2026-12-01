using Lumel.Controls;
using Xunit;

namespace Lumel.Tests;

/// <summary>A search box with its cross inside its frame, in room it keeps whether or not the cross shows.</summary>
public class SearchBoxTests
{
    /// <summary>The field keeps its width when the first letter brings the cross, and when emptying the box takes it away.</summary>
    [Fact]
    public void TheFieldKeepsItsWidthAsTheCrossComesAndGoes()
    {
        var search = new SearchBox();
        var easel = new Easel(search, 300f, 60f);
        easel.Draw(300f, 60f);
        var empty = search.Keyboard.Bounds.Width;
        var cross = search.GetVisualChild(1);
        Assert.False(cross.IsVisible);

        search.Text = "air";
        easel.Draw(300f, 60f);
        Assert.True(cross.IsVisible);
        Assert.Equal(empty, search.Keyboard.Bounds.Width);

        search.Text = "";
        easel.Draw(300f, 60f);
        Assert.Equal(empty, search.Keyboard.Bounds.Width);
    }

    /// <summary>The cross sits inside the box's padding at its right end, after the field and clear of it.</summary>
    [Fact]
    public void TheCrossSitsInsideTheBoxAtItsRightEnd()
    {
        var search = new SearchBox { Text = "air" };
        var easel = new Easel(search, 300f, 60f);
        easel.Draw(300f, 60f);

        var box = search.Bounds;
        var field = search.Keyboard.Bounds;
        var cross = search.GetVisualChild(1).Bounds;
        Assert.Equal(box.X + box.Width - search.Padding.Right, cross.X + cross.Width, 1);
        Assert.Equal(search.ClearSize, cross.Width);
        Assert.Equal(field.X + field.Width + search.ClearSpacing, cross.X, 1);
    }

    /// <summary>A box left at its own width is as wide as its hint while it shows it, and as its words once it holds any.</summary>
    [Fact]
    public void ABoxAtItsOwnWidthFitsItsHintOrItsWords()
    {
        var search = new SearchBox { Hint = "Search for a block" };
        var easel = new Easel(search, 1000f, 60f);
        easel.Draw(1000f, 60f);
        var empty = search.DesiredSize.X;
        Assert.True(empty >= easel.WidthOf("Search for a block") + search.ClearSpacing + search.ClearSize + search.Padding.Horizontal, $"the box asks for {empty}");

        search.Text = "air";
        easel.Draw(1000f, 60f);
        Assert.Equal(search.Keyboard.DesiredSize.X + search.ClearSpacing + search.ClearSize + search.Padding.Horizontal, search.DesiredSize.X, 1);
        Assert.True(search.DesiredSize.X < empty);
    }

    /// <summary>A press on the cross's room goes to the cross while it shows, and to the field while the box is empty.</summary>
    [Fact]
    public void TheCrossesRoomIsPressedOnlyWhileItShows()
    {
        var search = new SearchBox();
        var easel = new Easel(search, 300f, 60f);
        easel.Draw(300f, 60f);
        var cross = search.GetVisualChild(1);
        var spot = new VRageMath.Vector2(cross.Bounds.X + cross.Bounds.Width * 0.5f, cross.Bounds.Y + cross.Bounds.Height * 0.5f);

        Assert.Same(search.Keyboard, search.HitTest(spot));

        search.Text = "air";
        easel.Draw(300f, 60f);
        Assert.Same(cross, search.HitTest(spot));
    }
}
