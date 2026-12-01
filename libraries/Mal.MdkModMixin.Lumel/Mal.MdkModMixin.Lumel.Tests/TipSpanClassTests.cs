using Lumel.Text;
using Xunit;

namespace Lumel.Tests;

/// <summary>A tip that reads span classes where it is made to, and reads them as words otherwise.</summary>
public class TipSpanClassTests
{
    const string Named = "Runs [Airlock]{.system}";

    /// <summary>A tip made to read span classes gives a span its class; one made without reads the span as words.</summary>
    [Fact]
    public void ATipReadsClassesOnlyWhereMadeTo()
    {
        Assert.Equal("system", Assert.Single(new Tip(Named, true).Document.Blocks[0].Runs, run => run.Text == "Airlock").Class);
        Assert.All(new Tip(Named).Document.Blocks[0].Runs, run => Assert.Null(run.Class));
    }

    /// <summary>A template tip made to read span classes gives a slot inside a span its class.</summary>
    [Fact]
    public void ATemplateTipReadsClassesWhereMadeTo()
    {
        var arguments = new Arguments();
        var tip = new Tip("Runs [{name}]{.system}", arguments, true);

        Assert.Equal("system", Assert.Single(tip.Document.Blocks[0].Runs, run => run.Slot == "name").Class);
    }

    /// <summary>A tip is kept for the same words only where they were read the same way.</summary>
    [Fact]
    public void ATipIsKeptOnlyWhenReadTheSameWay()
    {
        var plain = Tip.For(null, Named);
        var classed = Tip.For(plain, Named, true);

        Assert.NotSame(plain, classed);
        Assert.True(classed.ReadsSpanClasses);
        Assert.Same(classed, Tip.For(classed, Named, true));
    }

    /// <summary>A codex tip reads span classes where made to, and is kept only when read the same way.</summary>
    [Fact]
    public void ACodexTipReadsClassesWhereMadeTo()
    {
        var classed = CodexTip.For(null, Named, true);

        Assert.Equal("system", Assert.Single(classed.Document.Blocks[0].Runs, run => run.Text == "Airlock").Class);
        Assert.Same(classed, CodexTip.For(classed, Named, true));
        Assert.NotSame(classed, CodexTip.For(classed, Named));
    }
}
