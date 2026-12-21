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
