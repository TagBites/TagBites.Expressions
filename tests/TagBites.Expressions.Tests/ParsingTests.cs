using TagBites.Expressions.Tests.Models;

namespace TagBites.Expressions.Tests;

public class ParsingTests : ExpressionTestBase
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("1 + * 2")]
    [InlineData("list[]")]
    [InlineData("list[")]
    [InlineData("1 + (")]
    [InlineData("{ 1 }")]
    [InlineData("( 1")]
    [InlineData("list.Func_abs()")]
    [InlineData("list.Min(")]
    [InlineData("list.Min(x=>y)")]
    [InlineData("abc")]
    [InlineData("v + abs")]
    [InlineData("1 switch { \"a\" => 2, _ => 0 }")]
    [InlineData("1 switch { 1 => \"a\", _ => 0 }")]
    [InlineData("1 switch { 1 => 'a', _ => \"a\" }")]
    [InlineData("2d == 2m")]
    [InlineData("2d + 2m")]
    [InlineData("new()")]
    [InlineData(@"""a"" < ""b""")]
    [InlineData(@"""a"" <= ""b""")]
    [InlineData(@"""a"" > ""b""")]
    [InlineData(@"""a"" >= ""b""")]
    public void InvalidSyntax(string? script)
    {
        var options = new ExpressionParserOptions
        {
            Parameters =
            {
                (typeof(TestModel), "this"),
                (typeof(TestModel), "m"),
                (typeof(IList<int>), "list"),
                (typeof(int), "v")
            },
            UseFirstParameterAsThis = true,
        };

        Assert.ThrowsAny<Exception>(() => ExpressionParser.Parse(script!, options));
    }

    [Theory]
    [InlineData("1..2")]
    [InlineData("arr[1..^1]")]
    public void UnsupportedButValidCSharpSyntax(string script)
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof(int[]), "arr") } };

        var ex = Assert.Throws<ExpressionParserException>(() => ExpressionParser.Parse(script, options));
        Assert.Contains("Unsupported expression", ex.Message);
    }

    [Fact]
    public void ConditionalAccessCallInstanceOnce()
    {
        var hitCount = 0;

        ExpressionParser.Invoke<string>("GetValue()?.ToString()", ("GetValue", (Func<object>)GetValue));

        Assert.Equal(1, hitCount);

        object GetValue()
        {
            ++hitCount;
            return new object();
        }
    }

    [Theory]
    [InlineData("1 switch { 1 => new [] { 1, 2, 3 }.Select(x => (x, x + 1).Item2).Sum() }", 9)]
    public void ComplexExpressions(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData("n", " + n")]
    [InlineData("n", ".ToString().Length")]
    [InlineData("n is 1", " or 1")]
    public void TooComplexExpression(string script, string suffix)
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof(int), "n") } };
        var nested = script + string.Concat(Enumerable.Repeat(suffix, 20_000));

        Assert.False(ExpressionParser.TryParse(nested, options, out _, out var errorMessage));
        Assert.Equal("The expression is too long or complex to parse.", errorMessage);
    }

    [Theory]
    [InlineData("@n + 1", 6)]
    [InlineData("nameof(@n)", "n")]
    [InlineData("new { @Name = 1 }.Name", 1)]
    [InlineData("new { Name = 1 }.@Name", 1)]
    [InlineData("new[] { 1, 2 }.Select(@x => @x * 2).Sum()", 6)]
    [InlineData("(@n, 2).Item1", 5)]
    [InlineData("(@Size: 3, Fill: 'x').Size", 3)]
    [InlineData("@n is > 1", true)]
    [InlineData("@n.@ToString()", "5")]
    [InlineData("@n switch { 5 => \"five\", _ => \"other\" }", "five")]
    public void VerbatimIdentifier(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof(int), "n") } };
        ExecuteAndTest(script, options, expectedResult, 5);
    }
}
