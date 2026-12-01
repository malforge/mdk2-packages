using Lumel.Drawing;
using Lumel.Layout;
using Lumel.Sim;
using Lumel.Text;
using Xunit;

namespace Lumel.Tests;

/// <summary>Words in a font the game has not loaded, drawn in the game's own face instead.</summary>
public class FontFallbackTests
{
    /// <summary>A font the game has is drawn in as it is named.</summary>
    [Fact]
    public void ALoadedFontIsDrawnIn()
    {
        var easel = new Easel(new VStack { Children = { new Label { Base = { Font = "SpaceEngineersBold" }, Text = "Strong" } } }, 400f, 100f);

        easel.Draw(400f, 100f);

        Assert.Equal("SpaceEngineersBold", easel.Written.Single().Font);
    }

    /// <summary>A font the game has not loaded, such as one whose mod is missing, is drawn in the game's own face.</summary>
    [Fact]
    public void AMissingFontFallsBackToTheGamesFace()
    {
        var column = new VStack();
        var easel = new Easel(column, 400f, 100f);
        easel.MissingFonts.Add("SpaceEngineersBold");
        column.Children.Add(new Label { Base = { Font = "SpaceEngineersBold" }, Text = "Strong" });

        easel.Draw(400f, 100f);

        Assert.Equal("White", easel.Written.Single().Font);
    }

    /// <summary>The simulated screen has the game's own fonts and its mods', and lacks a font no mod declares.</summary>
    [Fact]
    public void TheSimulatedScreenHasOnlyTheFontsDeclared()
    {
        var has = new bool[3];

        // A surface is a WPF element, made only on a single-threaded apartment.
        var thread = new Thread(() =>
        {
            var device = new Surface(LumelContent.Instance).Device;
            has[0] = device.HasFont(GameFonts.Default);
            has[1] = device.HasFont(GameFonts.Monospace);
            has[2] = device.HasFont(GameFonts.MaltekMono);
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        Assert.Equal(new[] { true, true, false }, has);
    }

    /// <summary>
    ///     Maltek Mono, where its mod is missing, is drawn in the game's own fixed-width face at its stand-in's share of
    ///     the size, moved down, in a line as tall as the size asked for.
    /// </summary>
    [Fact]
    public void MissingMaltekMonoIsDrawnInTheGamesFixedWidthFaceShrunk()
    {
        var row = new HStack();
        var easel = new Easel(row, 400f, 100f);
        easel.MissingFonts.Add(GameFonts.MaltekMono);
        var standIn = new Label { Base = { Font = GameFonts.MaltekMono }, Text = "Code" };
        var plain = new Label { Base = { Font = GameFonts.Monospace }, Text = "Code" };
        row.Children.Add(standIn);
        row.Children.Add(plain);

        easel.Draw(400f, 100f);

        var drawn = easel.Written.ToList();
        var rule = GameFonts.StandInFor(GameFonts.MaltekMono)!;
        Assert.Equal(GameFonts.Monospace, drawn[0].Font);
        Assert.Equal(plain.Bounds.Height, standIn.Bounds.Height);
        Assert.Equal(drawn[1].Scale * rule.Scale, drawn[0].Scale, 3);
        Assert.True(drawn[0].Position.Y > drawn[1].Position.Y, "the stand-in is not moved down");
        Assert.Equal(plain.Bounds.Width * rule.Scale, standIn.Bounds.Width, 1f);
    }
}
