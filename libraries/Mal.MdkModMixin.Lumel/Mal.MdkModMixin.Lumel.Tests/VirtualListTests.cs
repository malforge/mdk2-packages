using System.Diagnostics;
using Lumel.Controls;
using Lumel.Input;
using Lumel.Layout;
using Lumel.Screens;
using Lumel.Text;
using Lumel.Viewing;
using VRageMath;
using Xunit;

namespace Lumel.Tests;

/// <summary>
///     A virtual list holds rows only for the keys in view, reuses them as it scrolls, and costs what the rows in view
///     cost however many keys it shows, with rows of any height.
/// </summary>
public class VirtualListTests
{
    const float Wide = 300f;
    const float High = 200f;

    /// <summary>A list of a hundred rows twenty high makes and draws only the rows its view shows, and one past it.</summary>
    [Fact]
    public void ItMakesAndDrawsOnlyTheRowsInView()
    {
        var scene = new Scene(100, _ => 20f);

        Assert.Equal(Enumerable.Range(0, 10).Select(Name), scene.Easel.Written.OrderBy(c => c.Position.Y).Select(c => c.Text));
        Assert.Equal(11, scene.Made);
        Assert.Equal(100 * 20f, scene.List.Bounds.Height);
    }

    /// <summary>Scrolled down, it shows the keys there in the rows it already made.</summary>
    [Fact]
    public void ScrolledItReusesItsRows()
    {
        var scene = new Scene(100, _ => 20f);
        var made = scene.Made;

        scene.View.ScrollBy(1000f);
        scene.Draw();

        Assert.Equal(Enumerable.Range(50, 10).Select(Name), scene.Easel.Written.OrderBy(c => c.Position.Y).Select(c => c.Text));
        Assert.Equal(made + 1, scene.Made);
        Assert.Null(scene.List[0]);
        Assert.NotNull(scene.List[55]);
    }

    /// <summary>
    ///     Rows of different heights stand one under the other with no gap and no overlap, all the way down, and the
    ///     last ends where the scroll ends.
    /// </summary>
    [Fact]
    public void RowsOfDifferentHeightsStandEdgeToEdge()
    {
        var scene = new Scene(500, Varied);

        while (scene.View.CanScroll && scene.View.VerticalOffset < scene.List.Bounds.Height)
        {
            AssertEdgeToEdge(scene);
            var before = scene.View.VerticalOffset;
            scene.View.ScrollBy(70f);
            scene.Draw();
            scene.Draw();
            if (scene.View.VerticalOffset == before)
                break;
        }

        AssertEdgeToEdge(scene);
        var last = scene.List[499]!;
        Assert.Equal(scene.View.ContentBounds.Bottom, last.Bounds.Bottom, 3);
        Assert.Equal(Enumerable.Range(0, 500).Sum(Varied), scene.List.Bounds.Height, 1);
    }

    /// <summary>
    ///     Jumped into the middle and scrolled back up, the row at the top of the view moves only by the scroll, as the
    ///     rows above it come into view and turn out other than estimated.
    /// </summary>
    [Fact]
    public void ScrollingUpIntoUnseenRowsMovesOnlyByTheScroll()
    {
        var scene = new Scene(2000, Varied);

        scene.View.ScrollToVerticalOffset(30000f);
        scene.Draw();
        scene.Draw();

        for (var step = 0; step < 40; step++)
        {
            var key = TopKey(scene);
            var y = scene.List[key]!.Bounds.Y;

            scene.View.ScrollBy(-25f);
            scene.Draw();
            scene.Draw();

            Assert.Equal(y + 25f, scene.List[key]!.Bounds.Y, 2);
            AssertEdgeToEdge(scene);
        }
    }

    /// <summary>Shown new keys, a key still shown keeps its row and is filled again, and a key gone gives its row up.</summary>
    [Fact]
    public void AKeyStillShownKeepsItsRow()
    {
        var scene = new Scene(100, _ => 20f);
        var kept = scene.List[3];
        var fills = scene.Fills;

        scene.List.Show(new[] { 3, 1000, 1001 });
        scene.Draw();

        Assert.Same(kept, scene.List[3]);
        Assert.True(scene.Fills > fills);
        Assert.Null(scene.List[0]);
        Assert.Equal(new[] { Name(3), Name(1000), Name(1001) }, scene.Easel.Written.OrderBy(c => c.Position.Y).Select(c => c.Text));
        Assert.Equal(60f, scene.List.Bounds.Height);
    }

    /// <summary>In a column with other things above it, inside the scroll view, it shows the keys the view reaches.</summary>
    [Fact]
    public void InAColumnWithOthersItShowsWhatTheViewReaches()
    {
        var list = Scene.MakeList(_ => 20f, () => { }, () => { });
        list.Show(Enumerable.Range(0, 100).ToList());
        var view = new ScrollView
        {
            Content = new VStack
            {
                Children =
                {
                    new Label { Text = "Above", Placement = FixedSize.Height(150f) },
                    list,
                    new Label { Text = "Below" }
                }
            }
        };
        var easel = new Easel(view, Wide, High);

        Assert.Equal(new[] { "Above", Name(0), Name(1), Name(2) }, easel.Written.OrderBy(c => c.Position.Y).Select(c => c.Text));

        view.ScrollBy(150f + 20f * 40f);
        easel.Draw(Wide, High);

        Assert.Equal(Enumerable.Range(40, 10).Select(Name), easel.Written.OrderBy(c => c.Position.Y).Select(c => c.Text));
    }

    /// <summary>A row holding keyboard focus keeps its key while it is scrolled out of view.</summary>
    [Fact]
    public void ARowWithFocusKeepsItsKeyOutOfView()
    {
        var scene = new Scene(100, _ => 20f, focusable: true);
        var focused = scene.List[2]!;
        scene.Input.Focus(focused);

        scene.View.ScrollBy(1000f);
        scene.Draw();

        Assert.Same(focused, scene.List[2]);
        int key;
        Assert.True(scene.List.TryGetKey(focused, out key));
        Assert.Equal(2, key);
    }

    /// <summary>
    ///     A million keys cost the same rows, drawing and measuring a frame as a hundred, at the top and scrolled deep
    ///     into the list.
    /// </summary>
    [Fact]
    public void AMillionKeysCostWhatAHundredCost()
    {
        var small = new Scene(100, Varied);
        var huge = new Scene(1000000, Varied);

        Assert.Equal(small.Made, huge.Made);
        Assert.Equal(small.Easel.Commands.Count, huge.Easel.Commands.Count);

        huge.View.ScrollToVerticalOffset(huge.List.Bounds.Height / 2f);
        huge.Draw();
        huge.Draw();
        var measured = huge.Easel.Measured;
        var made = huge.Made;

        huge.View.ScrollBy(10f);
        huge.Draw();
        huge.Draw();

        Assert.True(huge.Made <= made + 1);
        Assert.True(huge.Easel.Measured - measured < 100);
        Assert.InRange(huge.Easel.Written.Count(), 1, 20);
    }

    /// <summary>
    ///     A million keys are shown, laid out and scrolled through in time a frame can afford: showing them anew, and each
    ///     frame of a scroll that jumps across the whole list.
    /// </summary>
    [Fact]
    public void AMillionKeysAreQuickToShowAndToScroll()
    {
        var keys = Enumerable.Range(0, 1000000).ToList();
        var scene = new Scene(100, Varied);

        var clock = Stopwatch.StartNew();
        scene.List.Show(keys);
        scene.Draw();
        var shown = clock.Elapsed.TotalMilliseconds;

        var slowest = 0.0;
        for (var jump = 0; jump < 50; jump++)
        {
            scene.View.ScrollToVerticalOffset(scene.List.Bounds.Height * jump / 50f);
            clock.Restart();
            scene.Draw();
            scene.Draw();
            slowest = Math.Max(slowest, clock.Elapsed.TotalMilliseconds);
        }

        Assert.True(shown < 500.0, "Showing a million keys took " + shown + " ms.");
        Assert.True(slowest < 50.0, "The slowest two frames of a jump took " + slowest + " ms.");
    }

    /// <summary>
    ///     The Down arrow walks focus row by row through three hundred rows of different heights, the view following,
    ///     on the rows first made.
    /// </summary>
    [Fact]
    public void FocusWalksDownThroughTheWholeList()
    {
        var scene = new Scene(300, Varied, focusable: true);
        scene.Input.Focus(scene.List[0]!);
        var made = scene.Made;

        for (var key = 1; key < 300; key++)
        {
            Assert.True(scene.Input.FocusToward(Intent.Down));
            scene.Draw();

            int focused;
            Assert.True(scene.List.TryGetKey((VStack)scene.Input.Focused, out focused));
            Assert.Equal(key, focused);

            var row = scene.Input.Focused.Bounds;
            Assert.True(row.Y >= scene.View.ContentBounds.Y - 0.01f && row.Bottom <= scene.View.ContentBounds.Bottom + 0.01f);
        }

        Assert.True(scene.Made <= made + 2);
    }

    /// <summary>Deep in a million keys, a press reaches the row drawn under it.</summary>
    [Fact]
    public void APressDeepInAMillionKeysReachesTheRowUnderIt()
    {
        var scene = new Scene(1000000, Varied, focusable: true);
        scene.View.ScrollToVerticalOffset(scene.List.Bounds.Height * 0.73f);
        scene.Draw();

        var inView = scene.Shown().Where(pair => pair.Row.Bounds.Y >= 0f && pair.Row.Bounds.Bottom <= High).ToList();
        Assert.NotEmpty(inView);
        foreach (var (key, row) in inView)
        {
            var hit = scene.View.HitTest(new Vector2(Wide / 2f, row.Bounds.Y + row.Bounds.Height / 2f));
            Assert.Same(row, hit);
            int reached;
            Assert.True(scene.List.TryGetKey((VStack)hit!, out reached));
            Assert.Equal(key, reached);
        }
    }

    /// <summary>
    ///     Narrowed while scrolled, to some, to none and back to all, it shows what the view reaches each time, edge to
    ///     edge, on the rows first made.
    /// </summary>
    [Fact]
    public void NarrowedWhileScrolledItKeepsUp()
    {
        var scene = new Scene(5000, Varied);
        scene.View.ScrollToVerticalOffset(40000f);
        scene.Draw();
        var made = scene.Made;

        scene.List.Show(Enumerable.Range(0, 5000).Where(key => key % 7 == 0).ToList());
        scene.Draw();
        AssertEdgeToEdgeOnScreen(scene);
        Assert.NotEmpty(scene.Easel.Written);

        scene.List.Show(new int[0]);
        scene.Draw();
        Assert.Empty(scene.Easel.Written);
        Assert.Equal(0f, scene.List.Bounds.Height);

        scene.List.Show(Enumerable.Range(0, 5000).ToList());
        scene.Draw();
        // Rows 0 to 3 are 20, 80, 64 and 48 high, so the fourth runs past the foot of the view.
        Assert.Equal(Enumerable.Range(0, 4).Select(Name), scene.Easel.Written.OrderBy(c => c.Position.Y).Select(c => c.Text));
        Assert.True(scene.Made <= made + 2);
    }

    /// <summary>Made narrower, rows whose words wrap grow taller and still stand edge to edge, scrolled deep or not.</summary>
    [Fact]
    public void NarrowerRowsWrapTallerAndStillStandEdgeToEdge()
    {
        var list = new VirtualList<int, Label>
        {
            FnMakeRow = () => new Label { TextWrapping = TextWrapping.Wrap },
            FnShowRow = (row, key) => row.Text = string.Join(" ", Enumerable.Repeat("word", 1 + key % 9))
        };
        list.Show(Enumerable.Range(0, 2000).ToList());
        var view = new ScrollView { Content = list };
        var easel = new Easel(view, Wide, High);
        view.ScrollToVerticalOffset(5000f);
        easel.Draw(Wide, High);
        var wide = list.Bounds.Height;

        easel.Draw(120f, High);
        easel.Draw(120f, High);

        Assert.True(list.Bounds.Height > wide);
        var shown = Enumerable.Range(0, list.VisualChildCount).Select(i => (Label)list.GetVisualChild(i)).Where(row => row.IsVisible).ToList();
        Assert.NotEmpty(shown);
        var keyed = shown.Select(row => { int key; list.TryGetKey(row, out key); return (Key: key, Row: row); }).OrderBy(pair => pair.Key).ToList();
        for (var i = 1; i < keyed.Count; i++)
            Assert.Equal(keyed[i - 1].Row.Bounds.Bottom, keyed[i].Row.Bounds.Y, 2);
    }

    /// <summary>Scrolled to the end of a hundred thousand rows of different heights, the last row ends where the view ends.</summary>
    [Fact]
    public void TheEndOfAHundredThousandRowsIsWhereTheViewEnds()
    {
        var scene = new Scene(100000, Varied);

        for (var round = 0; round < 4; round++)
        {
            scene.View.ScrollToVerticalOffset(float.MaxValue);
            scene.Draw();
        }

        var last = scene.List[99999]!;
        Assert.Equal(scene.View.ContentBounds.Bottom, last.Bounds.Bottom, 0);
        AssertEdgeToEdge(scene);
    }

    static void AssertEdgeToEdgeOnScreen(Scene scene)
    {
        var rows = scene.Shown().OrderBy(pair => pair.Row.Bounds.Y).ToList();
        Assert.NotEmpty(rows);
        for (var i = 1; i < rows.Count; i++)
            Assert.Equal(rows[i - 1].Row.Bounds.Bottom, rows[i].Row.Bounds.Y, 2);
    }

    /// <summary>
    ///     Shown the keys it already shows, it fills the rows in view again, so changed data shows, and spends little on
    ///     a million keys doing it.
    /// </summary>
    [Fact]
    public void ShownTheSameKeysItRefillsTheRowsInViewCheaply()
    {
        var suffix = "";
        // The suffix stands for the data a row shows, which changes between the two showings on purpose.
        // ReSharper disable once AccessToModifiedClosure
        var list = new VirtualList<int, Label> { FnMakeRow = () => new Label(), FnShowRow = (row, key) => row.Text = Name(key) + suffix };
        var keys = Enumerable.Range(0, 1000000).ToList();
        list.Show(keys);
        var easel = new Easel(new ScrollView { Content = list }, Wide, High);

        suffix = " chosen";
        var clock = Stopwatch.StartNew();
        list.Show(keys);
        var shown = clock.Elapsed.TotalMilliseconds;
        easel.Draw(Wide, High);

        Assert.Contains(Name(0) + " chosen", easel.Written.Select(c => c.Text));
        Assert.True(shown < 30.0, "Showing the same million keys again took " + shown + " ms.");
    }

    /// <summary>
    ///     Scrolled near and far under a resting pointer, only the row under the pointer is lit, and a row reused for
    ///     another key never shows lit for it.
    /// </summary>
    [Fact]
    public void UnderARestingPointerOnlyTheRowUnderItIsLit()
    {
        var area = new RectangleF(0f, 0f, Wide, High);
        var list = new VirtualList<int, Button>
        {
            FnMakeRow = () => new Button { Command = new RelayCommand(() => { }), Placement = FixedSize.Height(20f) },
            FnShowRow = (row, key) => row.Text = Name(key)
        };

        list.Show(Enumerable.Range(0, 5000).ToList());
        var view = new ScrollView { Content = list };
        var workspace = new Workspace().With(view);
        workspace.DrawScreen(new Recording(area), area);
        var rested = list[3]!;
        workspace.Pointer = new Vector2(rested.Bounds.X + 10f, rested.Bounds.Y + 10f);
        workspace.DrawScreen(new Recording(area), area);
        Assert.True(rested.IsPointerOver);

        foreach (var offset in new[] { 40f, 80f, 3080f, 60000f, 0f })
        {
            view.ScrollToVerticalOffset(offset);
            workspace.DrawScreen(new Recording(area), area);

            var lit = new List<int>();
            for (var i = 0; i < list.VisualChildCount; i++)
            {
                var row = (Button)list.GetVisualChild(i);
                int key;
                if (row.IsPointerOver && list.TryGetKey(row, out key))
                    lit.Add(key);
            }

            var under = (int)((workspace.Pointer.Y - view.Bounds.Y + view.VerticalOffset) / 20f);
            Assert.Equal(new[] { under }, lit);
        }
    }

    /// <summary>A row the pointer rests on keeps its key while scrolled out of view, so it never comes back lit for another key.</summary>
    [Fact]
    public void ARowThePointerRestsOnKeepsItsKeyOutOfView()
    {
        var scene = new Scene(5000, Varied);
        scene.Draw();
        var rested = scene.List[2]!;
        ((IInputTarget)rested).IsPointerOver = true;

        scene.View.ScrollToVerticalOffset(20000f);
        scene.Draw();

        Assert.Same(rested, scene.List[2]);
    }

    /// <summary>A row with a press under way keeps its key while scrolled out of view, and gives it up at the next scroll once released.</summary>
    [Fact]
    public void APressedRowKeepsItsKeyOutOfView()
    {
        var scene = new Scene(5000, Varied);
        scene.Draw();
        var pressed = scene.List[2]!;
        scene.Input.PointerDown(pressed, new Vector2(pressed.Bounds.X + 4f, pressed.Bounds.Y + 4f), PointerButton.Left, 1, false, false);

        scene.View.ScrollToVerticalOffset(20000f);
        scene.Draw();
        Assert.Same(pressed, scene.List[2]);

        scene.Input.PointerUp(new Vector2(-1f), PointerButton.Left);
        scene.View.ScrollToVerticalOffset(20004f);
        scene.Draw();
        Assert.Null(scene.List[2]);
    }

    /// <summary>A row's placement may fix its height, which the list keeps to; one that fixes its width is refused.</summary>
    [Fact]
    public void ARowsPlacementMayFixItsHeightAlone()
    {
        var list = new VirtualList<int, Label>
        {
            FnMakeRow = () => new Label { Placement = FixedSize.Height(28f) },
            FnShowRow = (row, key) => row.Text = Name(key)
        };

        list.Show(Enumerable.Range(0, 100).ToList());
        var easel = new Easel(new ScrollView { Content = list }, Wide, High);
        easel.Draw(Wide, High);

        Assert.Equal(28f, list[0]!.Bounds.Height);
        Assert.Equal(28f, list[1]!.Bounds.Y - list[0]!.Bounds.Y);
        Assert.Throws<InvalidOperationException>(() => list[0]!.Placement = FixedSize.Size(100f, 28f));
    }

    /// <summary>Its scroll view grown taller, alone or with the list in a column, it fills the view to its new bottom.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GrownTallerItFillsTheView(bool inColumn)
    {
        var list = Scene.MakeList(_ => 20f, () => { }, () => { });
        list.Show(Enumerable.Range(0, 100).ToList());
        var view = new ScrollView { Content = inColumn ? new VStack { Children = { new Label { Text = "Above", Placement = FixedSize.Height(20f) }, list } } : list };
        var easel = new Easel(view, Wide, 200f);

        easel.Draw(Wide, 400f);

        Assert.Equal(400f, view.Bounds.Height);
        Assert.Contains(Name(inColumn ? 18 : 19), easel.Written.Select(c => c.Text));
    }

    /// <summary>A key taken away while its row has the keyboard or a press never has that row given to another key while it does.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ARowInUseIsNeverGivenAnotherKey(bool pressed)
    {
        var scene = new Scene(100, _ => 20f, true);
        scene.Draw();
        var used = scene.List[2]!;
        if (pressed)
            scene.Input.PointerDown(used, new Vector2(used.Bounds.X + 4f, used.Bounds.Y + 4f), PointerButton.Left, 1, false, false);
        else
            scene.Input.Focus(used);

        scene.List.Show(Enumerable.Range(0, 100).Where(key => key != 2).ToList());
        scene.Draw();

        Assert.False(scene.List.TryGetKey(used, out _));
        Assert.False(used.IsVisible);
    }

    static string Name(int key) => "Row " + key;

    /// <summary>Heights from 20 to 92, in no order a list could guess.</summary>
    static float Varied(int key) => 20f + (long)key * 7919 % 19 * 4f;

    /// <summary>The key of the first row whose top is in view.</summary>
    static int TopKey(Scene scene)
    {
        var top = scene.View.ContentBounds.Y;
        return scene.Shown().Where(pair => pair.Row.Bounds.Y >= top).OrderBy(pair => pair.Row.Bounds.Y).First().Key;
    }

    static void AssertEdgeToEdge(Scene scene)
    {
        var rows = scene.Shown().OrderBy(pair => pair.Key).ToList();
        for (var i = 1; i < rows.Count; i++)
        {
            Assert.Equal(rows[i - 1].Key + 1, rows[i].Key);
            Assert.Equal(rows[i - 1].Row.Bounds.Bottom, rows[i].Row.Bounds.Y, 2);
            Assert.True(Varied(rows[i].Key) == rows[i].Row.Bounds.Height || rows[i].Row.Bounds.Height == 20f);
        }
    }

    sealed class Scene
    {
        public Scene(int count, Func<int, float> heightOf, bool focusable = false)
        {
            List = MakeList(heightOf, () => Made++, () => Fills++, focusable);
            List.Show(Enumerable.Range(0, count).ToList());
            View = new ScrollView { Content = List };
            Easel = new Easel(View, Wide, High);
            Input = new InputRoot(View);
        }

        public VirtualList<int, VStack> List { get; }

        public ScrollView View { get; }

        public Easel Easel { get; }

        public InputRoot Input { get; }

        public int Made { get; private set; }

        public int Fills { get; private set; }

        public void Draw()
        {
            Easel.Draw(Wide, High);
        }

        public IEnumerable<(int Key, VStack Row)> Shown()
        {
            for (var i = 0; i < List.VisualChildCount; i++)
            {
                var row = (VStack)List.GetVisualChild(i);
                int key;
                if (row.IsVisible && List.TryGetKey(row, out key))
                    yield return (key, row);
            }
        }

        public static VirtualList<int, VStack> MakeList(Func<int, float> heightOf, Action made, Action filled, bool focusable = false)
        {
            return new VirtualList<int, VStack>
            {
                FnMakeRow = () =>
                {
                    made();
                    return new VStack { Focusable = focusable, Children = { new Label() } };
                },
                FnShowRow = (row, key) =>
                {
                    filled();
                    var label = (Label)row.Children[0];
                    label.Text = Name(key);
                    label.Placement = FixedSize.Height(heightOf(key));
                }
            };
        }
    }
}
