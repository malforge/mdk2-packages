using Lumel.Layout;
using Lumel.Text;
using Xunit;

namespace Lumel.Tests;

/// <summary>Tests for a placement that lets an element be as large as it asks, up to a limit.</summary>
public class MaxSizeTests
{
    const float Limit = 200f;

    /// <summary>A panel whose content asks for less than its limit is as wide as its content.</summary>
    [Fact]
    public void ItIsAsWideAsItsContentAsks()
    {
        Label words;
        VStack panel;
        var row = new HStack
        {
            Children = { new VStack { Placement = MaxSize.Width(Limit), Children = { new Label { Text = "Hold" }.As(out words) } }.As(out panel) }
        };

        _ = new Easel(row, 1000f, 400f);

        Assert.True(words.DesiredSize.X < Limit);
        Assert.Equal(words.DesiredSize.X, panel.Bounds.Width, 1);
    }

    /// <summary>Words that would run wider than the limit wrap at it, and the panel is as wide as their longest line.</summary>
    [Fact]
    public void WordsThatRunWiderWrapAtTheLimit()
    {
        Label words;
        VStack panel;
        var row = new HStack
        {
            Children =
            {
                new VStack
                {
                    Placement = MaxSize.Width(Limit),
                    Children =
                    {
                        new Label
                        {
                            Text = "A refusal long enough to run well past the limit, so it has to wrap onto further lines",
                            TextWrapping = TextWrapping.Wrap
                        }.As(out words)
                    }
                }.As(out panel)
            }
        };

        var easel = new Easel(row, 1000f, 400f);

        Assert.True(panel.Bounds.Width <= Limit);
        Assert.Equal(words.DesiredSize.X, panel.Bounds.Width, 1);
        Assert.True(words.Bounds.Height > easel.LineHeight * 1.5f);
    }

    /// <summary>A holder that would stretch it gives it no more than its limit.</summary>
    [Fact]
    public void AStretchingHolderGivesItNoMoreThanItsLimit()
    {
        VStack panel;
        var column = new VStack
        {
            Children = { new VStack { Placement = MaxSize.Width(Limit), Children = { new Label { Text = "Hold" } } }.As(out panel) }
        };

        _ = new Easel(column, 1000f, 400f);

        Assert.Equal(Limit, panel.Bounds.Width, 1);
    }

    /// <summary>Content that cannot wrap and runs wider than the limit still leaves the element no wider than it.</summary>
    [Fact]
    public void ContentThatCannotWrapLeavesItNoWiderThanItsLimit()
    {
        VStack panel;
        var row = new HStack
        {
            Children =
            {
                new VStack
                {
                    Placement = MaxSize.Width(Limit),
                    Children = { new Label { Text = "Words that run far wider than the limit on one line", TextWrapping = TextWrapping.NoWrap } }
                }.As(out panel)
            }
        };

        _ = new Easel(row, 1000f, 400f);

        Assert.Equal(Limit, panel.DesiredSize.X, 1);
        Assert.Equal(Limit, panel.Bounds.Width, 1);
    }

    /// <summary>A height limit holds an element taller content would stretch, in a holder that would stretch it too.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AHeightLimitHoldsItsHeight(bool stretched)
    {
        VStack panel;
        var column = new VStack { Placement = stretched ? MaxSize.Size(Limit, 100f) : MaxSize.Height(100f), Align = stretched ? Align.FillHeight : Align.Default };
        for (var i = 0; i < 20; i++)
            column.Children.Add(new Label { Text = "Line" });

        var row = new HStack { Children = { column.As(out panel) } };

        _ = new Easel(row, 1000f, 400f);

        Assert.Equal(100f, panel.DesiredSize.Y, 1);
        Assert.Equal(100f, panel.Bounds.Height, 1);
        if (stretched)
            Assert.True(panel.Bounds.Width <= Limit);
    }
}
