using Lumel.Controls;
using Lumel.Input;
using Lumel.Layout;
using Lumel.Styling;
using Lumel.Text;
using VRage.Input;
using VRageMath;
using Xunit;

namespace Lumel.Tests;

/// <summary>A button in two parts in one frame, each part pressed, lit, tipped and focused on its own.</summary>
public class SplitButtonTests
{
    const float Wide = 400f;
    const float High = 200f;

    /// <summary>With its end part hidden, a split button is as large as a plain button with the same words.</summary>
    [Fact]
    public void WithItsEndHiddenItIsThePlainButtonsSize()
    {
        var split = new SplitButton { Text = "Thrust" };
        split.End.IsVisible = false;
        var plain = new Button { Text = "Thrust" };
        _ = new Easel(new HStack { Children = { split } }, Wide, High);
        _ = new Easel(new HStack { Children = { plain } }, Wide, High);

        Assert.Equal(plain.DesiredSize, split.DesiredSize);
        Assert.Equal(plain.Bounds.Width, split.Bounds.Width);
    }

    /// <summary>
    ///     The end part widens the split button by its own width, and sits at its right end the full height of the frame.
    /// </summary>
    [Fact]
    public void TheEndPartSitsAtTheRightEndTheFullHeight()
    {
        var split = new SplitButton { Text = "Thrust", End = { Text = "o" } };
        var plain = new Button { Text = "Thrust" };
        _ = new Easel(new HStack { Children = { split } }, Wide, High);
        _ = new Easel(new HStack { Children = { plain } }, Wide, High);

        var box = split.Bounds;
        var end = split.End.Bounds;
        Assert.Equal(plain.Bounds.Width + end.Width, box.Width, 1);
        Assert.Equal(box.X + box.Width, end.X + end.Width, 1);
        Assert.Equal(box.Y, end.Y);
        Assert.Equal(box.Height, end.Height);
    }

    /// <summary>A release on each part carries out that part's command alone.</summary>
    [Fact]
    public void EachPartCarriesOutItsOwnCommand()
    {
        var main = 0;
        var aside = 0;
        var split = new SplitButton { Text = "Thrust", Command = new RelayCommand(() => main++), End = { Text = "o", Command = new RelayCommand(() => aside++) } };
        var input = Laid(split);

        Press(input, Middle(split.End));
        Assert.Equal(0, main);
        Assert.Equal(1, aside);

        Press(input, new Vector2(split.Bounds.X + 4f, Middle(split).Y));
        Assert.Equal(1, main);
        Assert.Equal(1, aside);
    }

    /// <summary>
    ///     The pointer lights what a press would reach: the end part alone over the end part, the split button alone over
    ///     its content, and the end part lit leaves the main part's fill unchanged.
    /// </summary>
    [Fact]
    public void EachPartLightsOnItsOwn()
    {
        var split = new SplitButton { Text = "Thrust", Command = new RelayCommand(() => { }), End = { Text = "o", Command = new RelayCommand(() => { }) } };
        _ = Laid(split);
        var idle = split.Background;

        Assert.Same(split.End, split.Parent!.HitTest(Middle(split.End)));
        Assert.Same(split, split.Parent!.HitTest(Middle(split.Content!)));

        ((IInputTarget)split.End).IsPointerOver = true;
        Assert.True(split.End.Is(State.PointerOver));
        Assert.NotEqual(idle, split.End.Background);
        Assert.Equal(idle, split.Background);
    }

    /// <summary>Each part shows its own tip.</summary>
    [Fact]
    public void EachPartShowsItsOwnTip()
    {
        var split = new SplitButton { Text = "Thrust", Tip = new Tip("Edit"), End = { Text = "o", Tip = new Tip("Source") } };
        _ = new Easel(new HStack { Children = { split } }, Wide, High);

        Assert.Same(split.End, split.TipOwnerAt(Middle(split.End)));
        Assert.Same(split, split.TipOwnerAt(new Vector2(split.Bounds.X + 4f, Middle(split).Y)));
    }

    /// <summary>Tab stops at the main part and then at the end part.</summary>
    [Fact]
    public void TabStopsAtEachPart()
    {
        var split = new SplitButton { Text = "Thrust", Command = new RelayCommand(() => { }), End = { Text = "o", Command = new RelayCommand(() => { }) } };
        var input = Laid(split);

        input.Key(MyKeys.Tab, false, false);
        Assert.Same(split, input.Focused);

        input.Key(MyKeys.Tab, false, false);
        Assert.Same(split.End, input.Focused);
    }

    /// <summary>A hidden end part takes no press: the whole frame is the main part's.</summary>
    [Fact]
    public void AHiddenEndPartTakesNoPress()
    {
        var aside = 0;
        var split = new SplitButton { Text = "Thrust", Command = new RelayCommand(() => { }), End = { Text = "o", Command = new RelayCommand(() => aside++) } };
        var input = Laid(split);
        var spot = Middle(split.End);

        split.End.IsVisible = false;
        _ = new Easel(split.Parent!, Wide, High);
        Assert.Same(split, split.HitTest(new Vector2(split.Bounds.X + split.Bounds.Width - 2f, spot.Y)));
        Press(input, new Vector2(split.Bounds.X + split.Bounds.Width - 2f, spot.Y));
        Assert.Equal(0, aside);
    }

    /// <summary>Content given to a hidden end part, in a split button already laid out, is measured and drawn once the end part shows.</summary>
    [Fact]
    public void ContentGivenToAHiddenEndPartShowsWithIt()
    {
        var split = new SplitButton { Text = "Thrust" };
        split.End.IsVisible = false;
        var easel = new Easel(new HStack { Children = { split } }, Wide, High);
        easel.Draw(Wide, High);

        var mark = new Label { Text = "Source" };
        split.End.Content = mark;
        split.End.IsVisible = true;
        easel.Draw(Wide, High);

        Assert.True(mark.Bounds.Width > 0f, $"the mark is {mark.Bounds.Width} wide");
        Assert.True(split.End.Bounds.Width >= mark.Bounds.Width);
        Assert.Contains(easel.Written, c => c.Text == "Source");
    }

    static InputRoot Laid(Element split)
    {
        var root = new HStack { Children = { split } };
        _ = new Easel(root, Wide, High);
        return new InputRoot(root);
    }

    static void Press(InputRoot input, Vector2 point)
    {
        input.PointerDown(point, PointerButton.Left, 1, false, false);
        input.PointerUp(point, PointerButton.Left);
    }

    static Vector2 Middle(Element element)
    {
        return new Vector2(element.Bounds.X + element.Bounds.Width / 2f, element.Bounds.Y + element.Bounds.Height / 2f);
    }
}
