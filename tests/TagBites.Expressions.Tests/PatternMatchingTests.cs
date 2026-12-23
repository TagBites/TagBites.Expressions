using System.Data.SqlTypes;
using System.Linq.Expressions;
using TagBites.Expressions.Tests.Models;

namespace TagBites.Expressions.Tests;

public class PatternMatchingTests : ExpressionTestBase
{
    [Theory]
    [InlineData("1 switch { 1 => 10, 2 => 20, _ => 0 }", 10)]
    [InlineData("2 switch { 1 => 10, 2 => 20, _ => 0 }", 20)]
    [InlineData("3 switch { 1 => 10, 2 => 20, _ => 0 }", 0)]
    [InlineData("n switch { 1 => 10, 2 => 20, _ => 0 }", 10)]
    [InlineData("5 switch { > 3 => 1, _ => 0 }", 1)]
    [InlineData("5 switch { > 3 and < 10 => 1, _ => 0 }", 1)]
    [InlineData("5 switch { 1 or 5 => 1, _ => 0 }", 1)]
    [InlineData("5 switch { not 5 => 0, _ => 1 }", 1)]
    [InlineData("5 switch { 5 when 1 > 2 => 1, 5 => 2, _ => 0 }", 2)]
    [InlineData("n switch { int a => a + 1 }", 2)]
    [InlineData("1 switch { 1 => 1, _ => 2L }", 1L)]
    [InlineData("n switch { int a when a > 5 => a, int a => a * 10 }", 10)]
    [InlineData("n switch { 1 => 1, int a when a > 0 => a, int a => -a }", 1)]
    [InlineData("((object)5) switch { 5 => 1, _ => 0 }", 1)]
    [InlineData("((object)5) switch { 4 => 1, _ => 0 }", 0)]
    [InlineData("((object)5) switch { 5L => 1, _ => 0 }", 0)]
    [InlineData("((object)DayOfWeek.Monday) switch { DayOfWeek.Monday => 1, _ => 0 }", 1)]
    [InlineData("((object)DayOfWeek.Monday) switch { System.DayOfWeek.Monday => 1, _ => 0 }", 1)]
    [InlineData("((object)DayOfWeek.Monday) switch { DayOfWeek.Friday => 1, _ => 0 }", 0)]
    [InlineData("((object)\"ab\") switch { \"ab\" => 1, _ => 0 }", 1)]
    public void Switch(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions
        {
            Parameters =
            {
                (typeof(int), "n"),
            }
        };

        ExecuteAndTest(script, options, expectedResult, 1);
    }

    [Theory]
    [InlineData("nv switch { null => -1, _ => 1 }", -1, null)]
    [InlineData("nv switch { null => -1, int a => a * 2 }", 14, 7)]
    [InlineData("nv switch { > 5 => 1, _ => 0 }", 1, 7)]
    public void SwitchOnNullable(string script, object expectedResult, int? value)
    {
        var options = new ExpressionParserOptions
        {
            Parameters = { (typeof(int?), "nv") }
        };

        ExecuteAndTest(script, options, expectedResult, value);
    }

    [Theory]
    [InlineData("m is TestModel", true)]
    [InlineData("m is object", true)]
    [InlineData("!(m is TestModel)", false)]
    [InlineData("m as TestModel != null", true)]
    [InlineData("(int?)1 is int", true)]
    [InlineData("(int?)null is int", false)]
    [InlineData("(int?)1 as int?", 1)]
    [InlineData("(int?)null as int?", null)]
    [InlineData("((ITestModel)m) as TestModel != null", true)]
    [InlineData("new[] { 1, 2, 3 }.ToList() is List<int>", true)]
    [InlineData("((object)\"x\") is List<int>", false)]
    [InlineData("new[] { 1 } is int[]", true)]
    [InlineData("((object)new List<int> { 1 }) as List<int> != null", true)]
    [InlineData("((object)5) as List<int> == null", true)]
    [InlineData("5 as int?", 5)]
    [InlineData("(200 as long?) == null", true)]
    [InlineData("200 as long? ?? -1", -1L)]
    [InlineData("(2.5 as decimal?) == null", true)]
    [InlineData("((long)5 as int?) ?? -1", -1)]
    [InlineData("((int?)5 as long?) == null", true)]
    [InlineData("((object)5 as int?) ?? -1", 5)]
    [InlineData("m is TagBites.Expressions.Tests.Models.TestModel", true)]
    [InlineData("m is not TagBites.Expressions.Tests.Models.ITestModel", false)]
    [InlineData("m as TagBites.Expressions.Tests.Models.TestModel != null", true)]
    [InlineData("((object)5) is System.Int32", true)]
    [InlineData("((object)5) is System.Int64", false)]
    [InlineData("((object)5) as System.Collections.Generic.List<int> == null", true)]
    [InlineData("DayOfWeek.Monday is System.DayOfWeek.Monday", true)]
    [InlineData("DayOfWeek.Monday is System.DayOfWeek.Friday", false)]
    [InlineData("((object)DayOfWeek.Monday) is DayOfWeek.Monday", true)]
    [InlineData("((object)DayOfWeek.Monday) is DayOfWeek.Friday", false)]
    [InlineData("((object)DayOfWeek.Monday) is System.DayOfWeek.Monday", true)]
    [InlineData("((object)1) is DayOfWeek.Monday", false)]
    [InlineData("((object)null) is DayOfWeek.Monday", false)]
    public void IsAndAsOperators(string script, object? expectedResult)
    {
        var options = new ExpressionParserOptions
        {
            IncludedTypes =
            {
                typeof(ITestModel)
            },
            Parameters =
            {
                (typeof(TestModel), "m"),
                (typeof(int?), "nv"),
            }
        };

        ExecuteAndTest(script, options, expectedResult, new TestModel(), 5);
    }

    [Theory]
    [InlineData("(int?)null is null", true)]
    [InlineData("(int?)1 is null", false)]
    [InlineData("(int?)1 is not null", true)]
    [InlineData("(int?)null is not null", false)]
    [InlineData("(int?)1 is { }", true)]
    [InlineData("(int?)null is { }", false)]
    [InlineData("(int?)1 is not { }", false)]
    [InlineData("(int?)null is not  { }", true)]
    [InlineData("5 is { }", true)]
    [InlineData("2.5m is { }", true)]
    [InlineData("DayOfWeek.Friday is { }", true)]
    [InlineData("(1, 2) is { }", true)]
    public void PatternNullCheck(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData("5 is not { }")]
    [InlineData("2.5m is not { }")]
    [InlineData("DayOfWeek.Friday is not { }")]
    [InlineData("5 switch { { } => 1, _ => 0 }")]
    [InlineData("5 switch { int a => a, _ => 0 }")]
    [InlineData("DayOfWeek.Friday is not DayOfWeek")]
    [InlineData("5 is not object")]
    [InlineData("new[] { (1, (2, 3)) }.First() is not (_, (var a, var b))")]
    public void AlwaysMatchingPattern_Throws(string script) => Assert.ThrowsAny<Exception>(() => ExpressionParser.Parse(script));

    [Theory]
    [InlineData("5 is null")]
    [InlineData("5 is not null")]
    [InlineData("2.5m is null")]
    [InlineData("DayOfWeek.Friday is not null")]
    [InlineData("5?.ToString()")]
    [InlineData("2.5m?.ToString()")]
    [InlineData("DayOfWeek.Friday?.ToString()")]
    [InlineData("5 ?? 0")]
    [InlineData("2.5m ?? 1m")]
    [InlineData("\"a\".Length ?? 0")]
    public void NullOperationOnNonNullableValueType_Throws(string script)
    {
        var options = new ExpressionParserOptions { IncludedTypes = { typeof(DayOfWeek) } };
        Assert.ThrowsAny<Exception>(() => ExpressionParser.Parse(script, options));
    }

    [Theory]
    [InlineData("(int?)1 is int", true)]
    [InlineData("(int?)null is int", false)]
    [InlineData("true is int", false)]
    public void PatternTypeCheck(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData("1 is 1", true)]
    [InlineData("1 is 0", false)]
    [InlineData("1 is (0 or 1)", true)]
    [InlineData("1 is not 0", true)]
    [InlineData("2 is not (0 or 1)", true)]
    [InlineData("(int?)1 is 1", true)]
    [InlineData("(int?)1 is 1 or 2", true)]
    [InlineData("(int?)1 is 0", false)]
    [InlineData("DayOfWeek.Wednesday is DayOfWeek.Wednesday", true)]
    [InlineData("DayOfWeek.Monday is DayOfWeek.Wednesday", false)]
    [InlineData("(DayOfWeek)3 is DayOfWeek.Wednesday", true)]
    [InlineData("(DayOfWeek)1 is DayOfWeek.Wednesday or DayOfWeek.Monday", true)]
    [InlineData("(DayOfWeek)1 is (DayOfWeek.Wednesday or DayOfWeek.Monday)", true)]
    [InlineData("(DayOfWeek)1 is not DayOfWeek.Wednesday", true)]
    [InlineData("(DayOfWeek)2 is not (DayOfWeek.Wednesday or DayOfWeek.Monday)", true)]
    public void PatternConstCheck(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData("1 is 1", true)]
    [InlineData("1 is 0 or 1", true)]
    [InlineData("1 is 1 and > 0", true)]
    [InlineData("((object)7) is int and > 5", true)]
    [InlineData("((object)3) is int and > 5", false)]
    [InlineData("((object)7) is int and (> 5 and < 10)", true)]
    [InlineData("((object)\"ab\") is string and { Length: 2 }", true)]
    [InlineData("((object)7) switch { int and > 5 => \"big\", int => \"int\", _ => \"other\" }", "big")]
    [InlineData("((object)2) switch { int and > 5 => \"big\", int => \"int\", _ => \"other\" }", "int")]
    public void PatternOrAnd(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData("1 is > 0", true)]
    [InlineData("1 is >= 0", true)]
    [InlineData("1 is < 0", false)]
    [InlineData("1 is <= 0", false)]
    [InlineData("DayOfWeek.Wednesday is >= DayOfWeek.Monday", true)]
    [InlineData("DayOfWeek.Sunday is < DayOfWeek.Monday", true)]
    [InlineData("DayOfWeek.Wednesday is >= DayOfWeek.Monday and <= DayOfWeek.Friday", true)]
    [InlineData("DayOfWeek.Saturday switch { >= DayOfWeek.Monday and <= DayOfWeek.Friday => \"weekday\", _ => \"weekend\" }", "weekend")]
    public void PatternRelation(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData("1 is not 0", true)]
    public void PatternUnaryOperator(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData("'B' is > 3")]
    [InlineData("'B' is 5")]
    [InlineData("'B' is 4 or 5")]
    [InlineData("'B' is > 0 and < 10")]
    [InlineData("5 is > 3f")]
    [InlineData("5L is < 3.5")]
    [InlineData("(int?)4 is > 3f")]
    [InlineData("5 is 5L")]
    public void CharPatternWithIntConstant_Throws(string script) => Assert.ThrowsAny<Exception>(() => ExpressionParser.Parse(script));

    [Theory]
    [InlineData("2.5 is > 3f", false)]
    [InlineData("2.5m is > 3", false)]
    [InlineData("2.5f is < 3", true)]
    [InlineData("5L is > 3", true)]
    [InlineData("(byte)5 is 5", true)]
    [InlineData("5 is 'B'", false)]
    [InlineData("66 is 'B'", true)]
    [InlineData("5u is >= 'a'", false)]
    public void PatternConstantConversion(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData("(0.0/0.0) is double.NaN", true)]
    [InlineData("(0.0/0.0) is not double.NaN", false)]
    [InlineData("5.0 is double.NaN", false)]
    [InlineData("((double?)(0.0/0.0)) is double.NaN", true)]
    [InlineData("((double?)null) is double.NaN", false)]
    [InlineData("((object)(0.0/0.0)) is double.NaN", true)]
    [InlineData("(0.0f/0.0f) is float.NaN", true)]
    [InlineData("(0.0/0.0) switch { double.NaN => 1, _ => 0 }", 1)]
    [InlineData("5.0 switch { double.NaN => 1, _ => 0 }", 0)]
    [InlineData("(0.0/0.0) == double.NaN", false)]
    [InlineData("(1.0/0.0) is double.PositiveInfinity", true)]
    public void NaNPattern(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData("TimeSpan.FromDays(1) is TimeSpan.Zero")]
    [InlineData("TimeSpan.FromDays(1) is > TimeSpan.Zero")]
    [InlineData("TimeSpan.FromDays(1) switch { TimeSpan.Zero => 1, _ => 0 }")]
    [InlineData("\"ab\" is string.Empty")]
    [InlineData("DateTime.Now is DateTime.MinValue")]
    [InlineData("5 is m")]
    public void NonConstantPattern_Throws(string script)
    {
        var options = new ExpressionParserOptions
        {
            Parameters = { (typeof(TestModel), "m") }
        };

        Assert.ThrowsAny<Exception>(() => ExpressionParser.Parse(script, options));
    }

    [Theory]
    [InlineData("5 is 5 + 3", false)]
    [InlineData("8 is 5 + 3", true)]
    [InlineData("5 is (int)5.0", true)]
    [InlineData("2147483647 is int.MaxValue", true)]
    [InlineData("1m is decimal.One", true)]
    [InlineData("2.5m is decimal.One", false)]
    public void ConstantPatternExpression(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData("m is TestModel", true)]
    [InlineData("m is not TestModel", false)]
    [InlineData("m is ITestModel", true)]
    [InlineData("m is not ITestModel", false)]
    [InlineData("m is TestModel and { Value: 1 }", true)]
    [InlineData("m switch { TestModel => 1, _ => 0 }", 1)]
    [InlineData("m switch { ITestModel => 1, _ => 0 }", 1)]
    [InlineData("m switch { not null => 1, _ => 0 }", 1)]
    [InlineData("((object)m) switch { TestModel and { Value: 1 } => 1, _ => 0 }", 1)]
    [InlineData("((object)m) is TestModel and { Value: 1 }", true)]
    [InlineData("((object)m) is TestModel and { Value: 2 }", false)]
    [InlineData("((object)m) is TagBites.Expressions.Tests.Models.TestModel and { Value: 1 }", true)]
    [InlineData("((object)m) is TagBites.Expressions.Tests.Models.TestModel and { Value: 2 }", false)]
    [InlineData("((object)m) switch { TagBites.Expressions.Tests.Models.TestModel and { Value: 1 } => 1, _ => 0 }", 1)]
    [InlineData("((object)1) is System.Int32 and > 0", true)]
    public void TypePatternByName(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions
        {
            Parameters = { (typeof(TestModel), "m") },
            IncludedTypes = { typeof(TestModel), typeof(ITestModel) }
        };

        ExecuteAndTest(script, options, expectedResult, new TestModel());
    }

    [Theory]
    [InlineData("m is not string")]
    [InlineData("m is TestModel or string")]
    [InlineData("m is string or TestModel")]
    [InlineData("m switch { string => 1, TestModel => 2, _ => 0 }")]
    [InlineData("m switch { TestModel or string => 1, _ => 0 }")]
    [InlineData("m is not int")]
    [InlineData("m is string s")]
    public void ImpossibleTypePattern_Throws(string script)
    {
        var options = new ExpressionParserOptions
        {
            Parameters = { (typeof(TestModel), "m") },
            IncludedTypes = { typeof(TestModel), typeof(ITestModel) }
        };

        Assert.ThrowsAny<Exception>(() => ExpressionParser.Parse(script, options));
    }

    [Theory]
    [InlineData("i.ToString().Length > 0", true)]
    [InlineData("i.GetType() == typeof(TestModel)", true)]
    [InlineData("i.Equals(i)", true)]
    [InlineData("i.GetHashCode() == i.GetHashCode()", true)]
    [InlineData("(i as TestModel) != null", true)]
    [InlineData("(i as ParamsModel) == null", true)]
    [InlineData("i is TestModel", true)]
    public void ObjectMembersOnInterfaceReceiver(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions
        {
            Parameters = { (typeof(ITestModel), "i") },
            IncludedTypes = { typeof(TestModel), typeof(ParamsModel) },
            AllowReflection = true
        };

        ExecuteAndTest(script, options, expectedResult, new TestModel());
    }

    [Theory]
    [InlineData("5 is object", true)]
    [InlineData("2.5 is object", true)]
    [InlineData("DayOfWeek.Friday is object", true)]
    [InlineData("(1, 2) is object", true)]
    [InlineData("5 is IComparable", true)]
    [InlineData("5 is ValueType", true)]
    [InlineData("5 is int", true)]
    [InlineData("5 is long", false)]
    public void ValueTypeIsBaseType(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions { IncludedTypes = { typeof(DayOfWeek), typeof(IComparable), typeof(ValueType) } };
        ExecuteAndTest(script, options, expectedResult);
    }

    [Theory]
    [InlineData("((object)5) is > 3", true)]
    [InlineData("((object)2) is > 3", false)]
    [InlineData("((object)5L) is > 3", false)]
    [InlineData("((object)2.5) is < 3.5", true)]
    [InlineData("((object)5) is 5", true)]
    [InlineData("((object)5L) is 5", false)]
    [InlineData("((object)5) is 3 or > 4", true)]
    [InlineData("((object)null) is null or > 3", true)]
    [InlineData("((object)'c') is >= 'a'", true)]
    [InlineData("((object)5) is not 5", false)]
    public void PatternOnObjectInput(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData("1 is (1)", true)]
    [InlineData("1 is (2 or 1)", true)]
    [InlineData("1 is (1 or 2)", true)]
    [InlineData("1 is not 0 and (1 or 2)", true)]
    [InlineData("1 is not (1 or 2)", false)]
    [InlineData("1 is not (1 or 2 or not 3)", false)]
    [InlineData("(int?)1 is not (null)", true)]
    [InlineData("(int?)1 is (null)", false)]
    [InlineData("(int?)1 is (null or 1)", true)]
    public void PatternParenthesized(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData("(int?)1 is { } a", true)]
    [InlineData("(int?)1 is int a && a == 1", true)]
    [InlineData("(int?)1 is not int a && a == 1", false)]
    [InlineData("(int?)1 is not int a || a == 1", true)]
    [InlineData("(int?)1 is int a && list.Sum(x => x + a) == 9", true)]
    [InlineData("(int?)1 is int a && list.Sum(x => x is int x2 ? x2 + a : 0) == 9", true)]
    public void PatternVar(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions
        {
            IncludedTypes =
            {
                typeof(ITestModel)
            },
            Parameters =
            {
                (typeof(IList<int>), "list"),
                (typeof(TestModel), "m"),
                (typeof(int?), "nv"),
            }
        };

        ExecuteAndTest(script, options, expectedResult, new List<int> { 1, 2, 3 }, new TestModel(), 5);
    }

    [Theory]
    [InlineData("\"a\" is { Length: > 0 }", true)]
    [InlineData("\"a\" is { Length: < 0 }", false)]
    [InlineData("s is { X: 1 }", true)]
    [InlineData("s is { X: 1, Y: 2 }", true)]
    [InlineData("s is { X: 1, Y: 3 }", false)]
    [InlineData("s is { X: 3, Y: 2 }", false)]
    [InlineData("s is TestStruct { X: 1, Y: 2 } a && a.X + a.Y == 3", true)]
    [InlineData("m is { ChildNull: null }", true)]
    [InlineData("m is { ChildNull: not null }", false)]
    [InlineData("m is { ChildNull: not { } }", true)]
    [InlineData("m is { ChildNull: { } }", false)]
    [InlineData("m is { ChildNull: null, ChildTimesTen: { } }", true)]
    [InlineData("m is { ChildNull: null, ChildTimesTen: not { } }", false)]
    [InlineData("m is TestModel { ChildNull: null, ChildTimesTen: { } } a && a.ChildTimesTen.Value == 10", true)]
    [InlineData("m is { ChildTimesTen.Value: 10 }", true)]
    [InlineData("m is { ChildTimesTen.Value: 11 }", false)]
    [InlineData("m is { ChildNull.Value: 1 }", false)]
    [InlineData("s is { X: 1, Y: 2 } && \"ab\" is { Length: 2 }", true)]
    public void PatternProperty(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions
        {
            Parameters =
            {
                (typeof(TestStruct), "s"),
                (typeof(TestModel), "m")
            }
        };
        ExecuteAndTest(script, options, expectedResult, new TestStruct { X = 1, Y = 2 }, new TestModel());
    }

    [Theory]
    [InlineData("(1, 2) is (int a, int b) && a < b", true)]
    [InlineData("(1, 2) is (1, 2)", true)]
    [InlineData("(1, 2) is (1, var b) && b == 2", true)]
    [InlineData("(1, 2) is (2, _)", false)]
    [InlineData("(1, 2) is (1, _)", true)]
    [InlineData("(1, 2, 3) is (1, 2, 3)", true)]
    [InlineData("(1, 2, 3) is (1, _, 3)", true)]
    [InlineData("t is (int a, string b) && a == 5 && b == \"x\"", true)]
    [InlineData("(1, 2) is var (a, b) && a < b", true)]
    [InlineData("(1, 2) is var (a, b) && a > b", false)]
    [InlineData("(10, (20, 30)) is var (a, (b, c)) && a + b + c == 60", true)]
    [InlineData("(1, 2) is var (a, _) && a == 1", true)]
    public void PatternTuple(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof((int, string)), "t") } };
        ExecuteAndTest(script, options, expectedResult, (5, "x"));
    }

    [Theory]
    [InlineData("arr is [1, 2, 3]", true)]
    [InlineData("arr is [1, 2]", false)]
    [InlineData("arr is [1, 2, 4]", false)]
    [InlineData("arr is [1, .., 3]", true)]
    [InlineData("arr is [1, 2, .., 3]", true)]
    [InlineData("arr is [.., 3]", true)]
    [InlineData("arr is [1, ..]", true)]
    [InlineData("arr is [..]", true)]
    [InlineData("arr is [var a, var b, var c] && a + b + c == 6", true)]
    [InlineData("arr is [1, 2, 3] r && r.Length == 3", true)]
    [InlineData("arr is [> 0, > 0, > 0]", true)]
    public void PatternList(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof(int[]), "arr") } };
        ExecuteAndTest(script, options, expectedResult, new[] { 1, 2, 3 });
    }

    [Fact]
    public void PatternList_NullArray_DoesNotMatch()
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof(int[]), "arr") } };
        ExecuteAndTest("arr is [1, 2, 3]", options, false, [null]);
    }

    [Fact]
    public void PatternList_OnIListImplementation()
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof(IList<int>), "list") } };
        ExecuteAndTest("list is [1, 2, 3]", options, true, new List<int> { 1, 2, 3 });
    }

    [Theory]
    [InlineData("value?.Value", 4)]
    [InlineData("value is SqlInt32 v ? v.Value : 0", 4)]
    [InlineData("value is null", false)]
    [InlineData("(value ?? value) is null", false)]
    public void NullCheckWithUserDefinedOperator(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof(SqlInt32?), "value") }, IncludedTypes = { typeof(SqlInt32) } };

        ExecuteAndTest(script, options, expectedResult, new SqlInt32(4));
    }

    [Theory]
    [InlineData("order is var (id, name)", true)]
    [InlineData("order is (1, _)", true)]
    [InlineData("order?.Id", 1)]
    [InlineData("(order ?? order).Id", 1)]
    public void NullCheckWithUserDefinedClassOperator(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof(ComparableOrder), "order") } };

        ExecuteAndTest(script, options, expectedResult, new ComparableOrder());
    }

    [Theory]
    [InlineData("next() is string", true)]
    [InlineData("next() is StringSplitOptions.None", false)]
    [InlineData("next() is string v && v.Length == 5", true)]
    [InlineData("next() is \"open\" or \"ready\"", true)]
    [InlineData("next() is string { Length: > 1 and < 9 }", true)]
    [InlineData("next() switch { int => 1, string => 2, _ => 3 }", 2)]
    [InlineData("next() switch { \"open\" => 1, \"ready\" => 2, _ => 3 }", 2)]
    [InlineData("next() switch { null => 1, var v => 2 }", 2)]
    public void OperandEvaluatedOnce(string script, object expectedResult)
    {
        var calls = 0;
        Func<object> next = () =>
        {
            ++calls;
            return "ready";
        };
        var options = new ExpressionParserOptions { GlobalMembers = { ["next"] = (null, next) }, IncludedTypes = { typeof(StringSplitOptions) } };

        ExecuteAndTest(script, options, expectedResult);
        Assert.Equal(1, calls);
    }

    [Theory]
    [InlineData("order is { Status: \"open\" or \"closed\" or \"ready\" }")]
    [InlineData("order is { Status.Length: 5 }")]
    public void ResolvedPropertyEvaluatedOnce(string script)
    {
        var calls = 0;
        Func<string> read = () =>
        {
            ++calls;
            return "ready";
        };
        var options = new ExpressionParserOptions
        {
            Parameters = { (typeof(object), "order") },
            CustomPropertyResolver = context => context.MemberName == "Status" ? Expression.Invoke(Expression.Constant(read)) : null
        };

        ExecuteAndTest(script, options, true, new object());
        Assert.Equal(1, calls);
    }

    [Theory]
    [InlineData("next(number switch { 5 => 1, 6 => 2 }) is int { }", true)]
    [InlineData("next(number switch { 5 => 1, 6 => 2 }) is null", false)]
    public void NullableCallWithSwitchArgument(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof(int), "number") }, GlobalMembers = { ["next"] = (null, (int? x) => x + 1) } };

        ExecuteAndTest(script, options, expectedResult, 5);
    }

    [Theory]
    [InlineData("(", "value", " switch { 1 => 2, 2 => 3, _ => 1 })", 2)]
    [InlineData("((object)", "true", " is bool or string)", true)]
    [InlineData("(", "true", " is true or false)", true)]
    public void NestedPatterns(string prefix, string operand, string suffix, object expectedResult)
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof(int), "value") } };
        var script = string.Concat(Enumerable.Repeat(prefix, 40)) + operand + string.Concat(Enumerable.Repeat(suffix, 40));

        ExecuteAndTest(script, options, expectedResult, 1);
    }

    [Theory]
    [InlineData("value is \"ready\"", true)]
    [InlineData("value is \"open\" or \"ready\"", true)]
    [InlineData("value is not \"ready\"", false)]
    [InlineData("value switch { \"ready\" => 1, _ => 2 }", 1)]
    [InlineData("comparable is \"ready\"", true)]
    [InlineData("number is 5", true)]
    [InlineData("number is > 3", true)]
    [InlineData("number is 5L", false)]
    [InlineData("missing is StaticTestClass.NullText", true)]
    public void ConstantPatternOnBaseType(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof(object), "value"), (typeof(IComparable), "comparable"), (typeof(ValueType), "number"), (typeof(object), "missing") }, IncludedTypes = { typeof(StaticTestClass) } };
        var text = new string("ready".ToCharArray());

        ExecuteAndTest(script, options, expectedResult, text, text, 5, null);
    }

    [Theory]
    [InlineData("count is int { }")]
    [InlineData("count is int { } v && v > 0")]
    [InlineData("order is (1, _)")]
    [InlineData("order is var (id, name)")]
    public void RecursivePatternOnNull(string script)
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof(int?), "count"), (typeof(Order), "order") } };

        ExecuteAndTest(script, options, false, null, null);
    }

    [Fact]
    public void PatternVariableWithCapturedParameter()
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof(int[]), "values"), (typeof(int), "limit") } };

        ExecuteAndTest("values.Where(x => x is var y && y > limit).Count()", options, 2, new[] { 1, 2, 3, 4 }, 2);
    }

    [Theory]
    [InlineData("next() switch { 1 => log(\"a\"), 2 => log(\"b\"), _ => log(\"c\") }", null)]
    [InlineData("(next() switch { 1 => text.AsSpan(), 2 => text.AsSpan(), _ => text.AsSpan() }).Length", 5)]
    public void SwitchResultOutsideOfGenericArgument(string script, object? expectedResult)
    {
        var options = new ExpressionParserOptions
        {
            Parameters = { (typeof(string), "text") },
            GlobalMembers = { ["next"] = (null, () => 2), ["log"] = (null, (string _) => { }) },
            IncludedTypes = { typeof(MemoryExtensions) }
        };

        ExecuteAndTest(script, options, expectedResult, "ready");
    }

    [Theory]
    [InlineData("value is List<>", false)]
    [InlineData("value switch { List<> => 1, _ => 2 }", 2)]
    public void OpenGenericType(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof(object), "value") } };

        ExecuteAndTest(script, options, expectedResult, new List<int>());
    }

    [Fact]
    public void NaNPatternOnString()
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof(string), "text") } };

        Assert.False(ExpressionParser.TryParse("text is double.NaN", options, out _, out _));
    }

    [Theory]
    [InlineData("count + 1 is > 3 and < 9")]
    [InlineData("price * 2m is > 3m and < 9m")]
    [InlineData("name is \"open\" or \"ready\"")]
    [InlineData("name.Length switch { 1 => 1, 2 => 2, _ => 3 }")]
    public void InlineOperand(string script)
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof(int), "count"), (typeof(decimal), "price"), (typeof(string), "name") } };

        Assert.IsNotAssignableFrom<MethodCallExpression>(ExpressionParser.Parse(script, options).Body);
    }

    [Fact]
    public void ResolverWithCustomNode()
    {
        var options = new ExpressionParserOptions
        {
            Parameters = { (typeof(object), "row") },
            CustomPropertyResolver = context => new ColumnExpression(context.MemberName)
        };

        Assert.True(ExpressionParser.TryParse("row.Kind switch { \"a\" => row.Zone, \"b\" => \"z\", _ => \"n\" }", options, out _, out _));
    }

    private class Order
    {
        public void Deconstruct(out int id, out string name) => (id, name) = (1, "open");
    }

    private class ComparableOrder
    {
        public int Id => 1;

        public void Deconstruct(out int id, out string name) => (id, name) = (1, "open");

        public static bool operator ==(ComparableOrder a, ComparableOrder b) => a.Id == b.Id;
        public static bool operator !=(ComparableOrder a, ComparableOrder b) => a.Id != b.Id;
        public override bool Equals(object? obj) => obj is ComparableOrder order && order.Id == Id;
        public override int GetHashCode() => Id;
    }

    private class ColumnExpression(string name) : Expression
    {
        public string Name { get; } = name;
        public override Type Type => typeof(string);
        public override ExpressionType NodeType => ExpressionType.Extension;
    }
}
