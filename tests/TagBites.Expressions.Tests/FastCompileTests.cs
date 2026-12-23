using FastExpressionCompiler;
using TagBites.Expressions.Tests.Models;

namespace TagBites.Expressions.Tests;

public class FastCompileTests
{
    [Theory]
    [InlineData("count ?? 1", 3)]
    [InlineData("count ?? 1L", 3L)]
    [InlineData("count ?? 2.5", 3.0)]
    [InlineData("count ?? (object)1", 3)]
    [InlineData("name ?? \"none\"", "open")]
    [InlineData("(count ?? 0).ToString()", "3")]
    [InlineData("(number as object).ToString()", "5")]
    [InlineData("(number as IFormattable).ToString(\"000\", null)", "005")]
    [InlineData("(Next(number) ?? 0).ToString()", "6")]
    [InlineData("count as object", 3)]
    [InlineData("name as object", "open")]
    [InlineData("model?.Optional as long?", null)]
    public void CoalesceAndAs(string script, object? expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData("count is int", true)]
    [InlineData("count is long", false)]
    [InlineData("count is IComparable", true)]
    [InlineData("(model is { Optional: 2 }) is { }", true)]
    [InlineData("count is int v && v == 3", true)]
    [InlineData("(count as object).ToString()", "3")]
    [InlineData("(number > 1 ? Next(number) : count) is int", true)]
    [InlineData("(number > 1 ? Next(number) : count) is int { }", true)]
    [InlineData("(number > 9 ? count : (int?)null) is int", false)]
    [InlineData("(number > 9 ? count : (int?)null) is null", true)]
    [InlineData("(number > 9 ? count : (int?)null) switch { int => 1, _ => 2 }", 2)]
    [InlineData("name.Trim() is \"open\" or \"ready\"", true)]
    [InlineData("(name.Trim() is \"open\" or \"ready\" ? (1, 2) : (3, 4)).Item1", 1)]
    [InlineData("(name.IndexOf('p') is 1 or 2 ? (1, 2) : (3, 4)).Item1", 1)]
    [InlineData("(name.IndexOf('p') switch { 1 or 2 => (1, 2), _ => (3, 4) }).Item1", 1)]
    [InlineData("name.Trim() switch { \"ready\" => 1, \"open\" => 2, _ => 3 }", 2)]
    public void IsAndSwitch(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData("(discount ?? price).Item1", 5)]
    [InlineData("(discount ?? price).Item2", "open")]
    [InlineData("(discount ?? price).ToString()", "(5, open)")]
    [InlineData("(discount ?? price) + \"!\"", "(5, open)!")]
    [InlineData("(discount ?? price) == (5, \"open\")", true)]
    [InlineData("(discount ?? price) is (5, _)", true)]
    [InlineData("new[] { (1, price) }[^1].Item2.Item1", 7)]
    [InlineData("discount.Value.Item1.ToString()", "5")]
    public void MemberOfConditional(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof((int, string)?), "discount"), (typeof((int, string)), "price") } };
        var function = ExpressionParser.Parse(script, options).CompileFast(ifFastFailedReturnNull: true);

        Assert.NotNull(function);
        Assert.Equal(expectedResult, function.DynamicInvoke((5, "open"), (7, "ready")));
    }

    [Theory]
    [InlineData("(isOpen ? first : second).Value", 2)]
    [InlineData("(isOpen ? first : second).GetValue(\"TimesTwo\")", 4)]
    [InlineData("(first is var x && isOpen ? first : second).Value", 2)]
    [InlineData("((ValueTuple<int, string>)(isOpen ? (1, \"open\") : order.Item2)).Item2", "ready")]
    [InlineData("1 + order.Item2.Item1", 8)]
    [InlineData("order is var x ? 1 + order.Item2.Item1 : 0", 8)]
    [InlineData("counts[^1] + 1", 5)]
    [InlineData("(counts[0] == counts[^1] ? first : second).Value", 2)]
    public void MisreadReceivers(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions
        {
            Parameters = { (typeof(bool), "isOpen"), (typeof(TestModel), "first"), (typeof(TestModel), "second"), (typeof((int, (int, string))), "order"), (typeof(int?[]), "counts") },
            IncludedTypes = { typeof(ValueTuple<,>) }
        };
        var function = ExpressionParser.Parse(script, options).CompileFast(ifFastFailedReturnNull: true);

        Assert.NotNull(function);
        Assert.Equal(expectedResult, function.DynamicInvoke(false, new TestModel(1), new TestModel(2), (3, (7, "ready")), new int?[] { null, 4 }));
    }

    private static void ExecuteAndTest(string script, object? expectedResult)
    {
        var options = new ExpressionParserOptions
        {
            Parameters = { (typeof(int?), "count"), (typeof(string), "name"), (typeof(int), "number"), (typeof(TestModel), "model") },
            GlobalMembers = { ["Next"] = (null, (int x) => (int?)(x + 1)) },
            IncludedTypes = { typeof(IComparable), typeof(IFormattable) }
        };
        var function = ExpressionParser.Parse(script, options).CompileFast(ifFastFailedReturnNull: true);

        Assert.NotNull(function);
        Assert.Equal(expectedResult, function.DynamicInvoke(3, "open", 5, new TestModel { Optional = 2 }));
    }
}
