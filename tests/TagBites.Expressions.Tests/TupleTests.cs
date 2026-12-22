namespace TagBites.Expressions.Tests;

public class TupleTests : ExpressionTestBase
{
    private const string SeqLoHi = "Enumerable.Range(1, 2).Select(i => (Lo: i, Hi: i * 10))";
    private const string SeqXy = "Enumerable.Range(1, 2).Select(i => (X: i, Y: i * 100))";
    private const string SeqLoY = "Enumerable.Range(1, 2).Select(i => (Lo: i, Y: i * 5))";
    private const string SeqUnnamed = "Enumerable.Range(1, 2).Select(i => (i, i * 100))";

    [Theory]
    [InlineData("(1, 2).Item1", 1)]
    [InlineData("(1, 2).Item2", 2)]
    [InlineData("(n, n).Item1", 1)]
    [InlineData("(n: n, n).n", 1)]
    [InlineData("(n, n + 1, a + a).Item1", 1)]
    [InlineData("(n, n + 1, a + a).n", 1)]
    [InlineData("(n, n + 1, a + a).Item2", 2)]
    [InlineData("(n, n + 1, a + a).Item3", "aa")]
    [InlineData("(A: 1, B: 2).Item1", 1)]
    [InlineData("(A: 1, B: 2).Item2", 2)]
    [InlineData("(A: 1, B: 2).A", 1)]
    [InlineData("(A: 1, B: 2).B", 2)]
    [InlineData("(A: n, B: n + 1, C: a + a).A", 1)]
    [InlineData("(A: n, B: n + 1, C: a + a).C", "aa")]
    [InlineData("(1, B: 2).B", 2)]
    [InlineData("(A: 1, B: 2).A + (A: 1, B: 2).B", 3)]
    public void Tuple(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions
        {
            Parameters = {
                (typeof(int), "n"),
                (typeof(string), "a")
            }
        };

        ExecuteAndTest(script, options, expectedResult, 1, "a");
    }

    [Theory]
    [InlineData("(n, n + 1).n", 1)]
    [InlineData("(d.Day, 5).Day", 15)]
    [InlineData("(d.Day, d.Month).Month", 7)]
    [InlineData("((1, 2, 3).Item2, 5, 6).Item2", 5)]
    public void TupleImplicitNames(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions
        {
            Parameters = { (typeof(int), "n"), (typeof(DateTime), "d") }
        };

        ExecuteAndTest(script, options, expectedResult, 1, new DateTime(2020, 7, 15));
    }

    [Theory]
    [InlineData("(d.Day, d.Day).Day")]
    [InlineData("(n, n).n")]
    public void TupleImplicitNames_DroppedOnDuplicate(string script)
    {
        var options = new ExpressionParserOptions
        {
            Parameters = { (typeof(int), "n"), (typeof(DateTime), "d") }
        };

        Assert.False(ExpressionParser.TryParse(script, options, out _, out var error));
        Assert.Contains("Unknown member", error);
    }

    [Theory]
    [InlineData("(Item1: 1, 2)", true)]
    [InlineData("(1, Item2: 2)", true)]
    [InlineData("(Item2: 1, 2)", false)]
    [InlineData("(1, Item1: 2)", false)]
    [InlineData("(Rest: 1, 2)", false)]
    [InlineData("(ToString: 1, 2)", false)]
    public void TupleExplicitReservedNames(string script, bool valid)
    {
        Assert.Equal(valid, ExpressionParser.TryParse(script, null, out _, out _));
    }

    [Theory]
    [InlineData("(1, 2) == (1, 2)", true)]
    [InlineData("(1, 2) == (1, 3)", false)]
    [InlineData("(1, 2) != (1, 3)", true)]
    [InlineData("""("a", 1) == ("a", 1)""", true)]
    [InlineData("(1, 2, 3) == (1, 2, 3)", true)]
    [InlineData("(1, 2) == (1L, 2L)", true)]
    [InlineData("(1L, 2L) == (1, 3)", false)]
    [InlineData("(1, 2) != (1L, 3L)", true)]
    [InlineData("(1, 2.0) == (1, 2)", true)]
    [InlineData("""(1, "a") == (1L, "a")""", true)]
    [InlineData("(1, (2, 3)) == (1L, (2L, 3L))", true)]
    public void TupleEquality(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData("(1, 2) == (1, 2, 3)")]
    [InlineData("""(1, "a") == (1, 2)""")]
    public void TupleEquality_Invalid(string script) => Assert.ThrowsAny<Exception>(() => ExpressionParser.Parse(script));

    [Theory]
    [InlineData("people.Select(x => (Age: x, AgeX2: x * 2)).First().Age", 7)]
    [InlineData("people.Select(x => (Age: x, AgeX2: x * 2)).First().AgeX2", 14)]
    [InlineData("people.Select(x => (Age: x, AgeX2: x * 2)).First().Item1", 7)]
    [InlineData("people.Select(x => (Age: x, AgeX2: x * 2)).Last().Age", 9)]
    [InlineData("people.Select(x => (Age: x, AgeX2: x * 2)).Where(t => t.Age > 7).First().AgeX2", 16)]
    [InlineData("people.Select(x => (Age: x, AgeX2: x * 2)).Select(t => t.Age + t.AgeX2).First()", 21)]
    [InlineData("people.Select(x => (Age: x, AgeX2: x * 2)).OrderBy(t => t.Age).First().Age", 7)]
    [InlineData("people.Select(x => (Age: x, AgeX2: x * 2)).OrderByDescending(t => t.Age).First().Age", 9)]
    [InlineData("people.Select(x => (Age: x, AgeX2: x * 2)).Skip(1).First().Age", 8)]
    [InlineData("people.Select(x => (Age: x, AgeX2: x * 2)).ToList()[0].Age", 7)]
    [InlineData("people.Select(x => (Inner: (A: x, B: x + 1), C: x * 3)).First().Inner.B", 8)]
    [InlineData("people.Select(x => (Obj: new { V = x }, N: x)).First().Obj.V", 7)]
    [InlineData("people.Select(x => new { Pair = (Lo: x, Hi: x * 2) }).First().Pair.Hi", 14)]
    [InlineData("people.Select(x => new { Pair = (Lo: x, Hi: x * 2) }).First().Pair.Item2", 14)]
    public void NamedTupleFlow(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions
        {
            Parameters = { (typeof(IEnumerable<int>), "people") }
        };

        ExecuteAndTest(script, options, expectedResult, new List<int> { 7, 8, 9 });
    }

    [Theory]
    [InlineData("new[] { (Name: \"x\", Val: 1), (Name: \"y\", Val: 2) }.Sum(t => t.Val)", 3)]
    [InlineData("new[] { (Name: \"x\", Val: 1), (Name: \"y\", Val: 3) }.Max(t => t.Val)", 3)]
    [InlineData("new[] { (Name: \"a\", Val: 5), (Name: \"b\", Val: 2) }.Where(t => t.Val > 3).Select(t => t.Name).First()", "a")]
    [InlineData("new[] { (Name: \"x\", Val: 1), (Name: \"y\", Val: 3) }.OrderByDescending(t => t.Val).First().Name", "y")]
    public void NamedTupleArrayFlow(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData("(Name: \"x\", (Inner: 5, 6)).Item2.Inner", 5)]
    [InlineData("((A: 1, B: 2), 3).Item1.B", 2)]
    [InlineData("(1, (2, (Deep: 9, 0))).Item2.Item2.Deep", 9)]
    public void NestedTupleNamesThroughItemAccess(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData("new[] { 10, 20 }.Index().First().Index", 0)]
    [InlineData("new[] { 10, 20 }.Index().Last().Item", 20)]
    [InlineData("new[] { 10, 20 }.Index().Where(t => t.Index > 0).Sum(t => t.Item)", 20)]
    [InlineData("new[] { 1 }.Zip(new[] { 2 }, new[] { 3 }).First().Second", 2)]
    [InlineData("new[] { 1, 2 }.Zip(new[] { \"a\", \"b\" }).Last().Second", "b")]
    public void TupleNamesFromMethodReturnMetadata(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData("(true ? (a: 1, b: 2) : (a: 3, b: 4)).a", 1)]
    [InlineData("(false ? (a: 1, b: 2) : (a: 3, b: 4)).b", 4)]
    [InlineData("(true ? (a: 1, b: 2) : (a: 3, y: 4)).a", 1)]
    [InlineData("(true ? (a: 1, (i: 2, j: 3)) : (a: 4, (i: 5, j: 6))).Item2.i", 2)]
    public void TupleNamesThroughConditional(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Fact]
    public void TupleNamesThroughConditional_DroppedOnMismatch()
    {
        Assert.ThrowsAny<Exception>(() => ExpressionParser.Parse("(true ? (a: 1, b: 2) : (x: 3, y: 4)).a"));
    }

    [Theory]
    [InlineData("(1, 2, 3, 4, 5, 6, 7, 8, 9).Item9", 9)]
    [InlineData("(1, 2, 3, 4, 5, 6, 7, 8, 9).Item1", 1)]
    [InlineData("(1, 2, 3, 4, 5, 6, 7, 8, 9).Item8", 8)]
    [InlineData("(1, 2, 3, 4, 5, 6, 7, 8, 9).Rest.Item2", 9)]
    [InlineData("(a: 1, b: 2, c: 3, d: 4, e: 5, f: 6, g: 7, h: 8, i: 9).i", 9)]
    [InlineData("(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15).Item15", 15)]
    public void LargeTuples(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData("(A: new { X = 1 }, B: 2).A.X", 1)]
    [InlineData("(A: new { X = 1 }, B: 2).B", 2)]
    [InlineData("new { T = (A: 1, B: 2) }.T.A", 1)]
    [InlineData("new { T = (A: 1, B: 2) }.T.B", 2)]
    [InlineData("new { T = (A: 1, B: 2) }.T.Item1", 1)]
    [InlineData("new { Outer = new { Inner = (A: 1, B: 2) } }.Outer.Inner.B", 2)]
    [InlineData("new { T = (A: 1, B: 2) }.T.A + new { T = (X: 10, Y: 20) }.T.X", 11)]
    public void NamedTupleWithAnonymousObject(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData(true, 2)]
    [InlineData(false, 4)]
    public void NamedTupleInAnonymous_SameShapeAcrossTernaryBranches(bool condition, int expected)
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof(bool), "cond") } };
        ExecuteAndTest("(cond ? new { T = (A: 1, B: 2) } : new { T = (A: 3, B: 4) }).T.B", options, expected, condition);
    }

    [Theory]
    [InlineData(SeqLoHi + ".Concat(" + SeqXy + ").First().Item1", 1)]
    [InlineData(SeqLoHi + ".Concat(" + SeqLoHi + ").First().Lo", 1)]
    [InlineData(SeqLoHi + ".Concat(" + SeqLoHi + ").First().Hi", 10)]
    [InlineData(SeqLoHi + ".Concat(" + SeqLoY + ").First().Lo", 1)]
    public void NamedTupleNameMerge_Kept(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData(SeqLoHi + ".Concat(" + SeqXy + ").First().Lo")]
    [InlineData(SeqLoHi + ".Concat(" + SeqXy + ").First().X")]
    [InlineData(SeqLoHi + ".Concat(" + SeqUnnamed + ").First().Lo")]
    [InlineData(SeqLoHi + ".Concat(" + SeqLoY + ").First().Hi")]
    public void NamedTupleNameMerge_DroppedOnConflict(string script)
    {
        Assert.False(ExpressionParser.TryParse(script, null, out _, out var error));
        Assert.Contains("Unknown member", error);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void NamedTupleNameMerge_RespectsIgnoreCase(bool ignoreCase, bool resolves)
    {
        const string script = SeqLoHi + ".Concat(Enumerable.Range(1, 2).Select(i => (lo: i, hi: i * 100))).First().LO";
        var options = new ExpressionParserOptions { IgnoreCase = ignoreCase };

        if (resolves)
            ExecuteAndTest(script, options, 1);
        else
            Assert.False(ExpressionParser.TryParse(script, options, out _, out _));
    }

    [Fact]
    public void NamedTupleFromOverriddenMethod()
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof(ArchivedReport), "report") } };
        ExecuteAndTest("report.GetPeriod().From", options, 2019, new ArchivedReport());
    }

    private class Report
    {
        public virtual (int From, int To) GetPeriod() => (2025, 2026);
    }
    private class ArchivedReport : Report
    {
        public override (int, int) GetPeriod() => (2019, 2020);
    }
}
