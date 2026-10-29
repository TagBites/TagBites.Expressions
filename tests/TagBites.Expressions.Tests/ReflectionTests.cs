using System.Linq.Expressions;
using System.Reflection;
using TagBites.Expressions.Tests.Models;

namespace TagBites.Expressions.Tests;

public class ReflectionTests : ExpressionTestBase
{
    [Theory]
    [InlineData("2.GetType().Name", "Int32", false)]
    [InlineData("2.GetType().IsValueType", true, false)]
    [InlineData("2.GetType().IsAssignableFrom(2.GetType())", true, false)]
    [InlineData("2.GetType().FullName", null, false)]
    [InlineData("2.GetType().Assembly", null, false)]
    [InlineData(@"""a"".GetType().GetProperties().Length > 0", null, false)]
    [InlineData("2.GetType().FullName", "System.Int32", true)]
    [InlineData(@"""a"".GetType().GetProperties().Length > 0", true, true)]
    [InlineData("typeof(int).Name", "Int32", false)]
    [InlineData("typeof(int).IsValueType", true, false)]
    [InlineData("typeof(List<int>).IsGenericType", null, false)]
    [InlineData("typeof(List<int>).IsGenericType", true, true)]
    [InlineData("typeof(int).FullName", null, false)]
    [InlineData("typeof(int).FullName", "System.Int32", true)]
    [InlineData("2.GetType() == typeof(int)", true, false)]
    [InlineData("typeof(int) is object", true, false)]
    [InlineData("2.GetType() is { Name: var n } ? n : null", "Int32", false)]
    [InlineData("2.GetType() is { FullName: var n } ? n : null", null, false)]
    [InlineData("2.GetType() is { FullName: var n } ? n : null", "System.Int32", true)]
    [InlineData("2.GetType() is { Assembly: var a } ? a.FullName : null", null, false)]
    [InlineData("2.GetType() is { Assembly.Location: var l } ? l : null", null, false)]
    [InlineData("2.GetType() switch { { Module: var m } => m.Name, _ => null }", null, false)]
    [InlineData("new[] { 2.GetType() }.Select(t => t.FullName).First()", null, false)]
    [InlineData("\"t: \" + 2.GetType()", "t: System.Int32", false)]
    [InlineData("2.GetType().ToString()", "System.Int32", false)]
    [InlineData("$\"{2.GetType().Name}\"", "Int32", false)]
    [InlineData("$\"{2.GetType()}\"", "System.Int32", true)]
    [InlineData("2.GetType()", typeof(int), false)]
    [InlineData("2.GetType() ?? typeof(long)", typeof(int), false)]
    [InlineData("Convert.ChangeType(2, typeof(long))", 2L, false)]
    [InlineData("2.GetType() is var t && t == typeof(int)", true, false)]
    [InlineData("2.GetType() switch { var t when t == typeof(int) => t.Name, _ => null }", "Int32", false)]
    [InlineData("new { T = 2.GetType() }.T.FullName", null, false)]
    public void ReflectionCall(string script, object? expectedResult, bool allowReflection)
    {
        var options = new ExpressionParserOptions { AllowReflection = allowReflection };
        var shouldParse = expectedResult is not null;

        Assert.Equal(shouldParse, ExpressionParser.TryParse(script, options, out var expression, out _));

        if (expectedResult != null)
        {
            var result = expression!.Compile().DynamicInvoke();
            Assert.Equal(expectedResult, result);
        }
    }

    [Theory]
    [InlineData("asm.FullName", false)]
    [InlineData("asm.FullName", true)]
    [InlineData("asm.ManifestModule.Name", false)]
    [InlineData("asm.ManifestModule.Name", true)]
    [InlineData("Type.GetType(\"System.Int32\")", false)]
    [InlineData("Type.GetType(\"System.Int32\")", true)]
    public void ReflectionObjectMember(string script, bool allowReflection)
    {
        var options = new ExpressionParserOptions { AllowReflection = allowReflection, Parameters = { (typeof(Assembly), "asm") }, IncludedTypes = { typeof(Type) } };

        Assert.Equal(allowReflection, ExpressionParser.TryParse(script, options, out _, out _));
    }

    [Theory]
    [InlineData("types[0].Name", true)]
    [InlineData("array[0].Name", true)]
    [InlineData("describe(2.GetType())", true)]
    [InlineData("types.Any(t => t.Name == \"Int32\")", true)]
    [InlineData("types[0].FullName", false)]
    [InlineData("array[0].Assembly", false)]
    [InlineData("properties.Length", true)]
    [InlineData("properties[0].Name", true)]
    [InlineData("properties[0].GetValue(null)", false)]
    public void ReflectionHostValue(string script, bool shouldParse)
    {
        Func<Type, string> describe = type => type.Name;
        var options = new ExpressionParserOptions
        {
            Parameters = { (typeof(List<Type>), "types"), (typeof(Type[]), "array"), (typeof(PropertyInfo[]), "properties") },
            GlobalMembers = { ["describe"] = (typeof(Func<Type, string>), describe) }
        };

        Assert.Equal(shouldParse, ExpressionParser.TryParse(script, options, out _, out _));
    }

    [Theory]
    [InlineData("error is TargetInvocationException { InnerException: { } inner } ? inner.Message : null", true)]
    [InlineData("error is TargetInvocationException { TargetSite: { Module: var m } } ? m : null", false)]
    public void ReflectionException(string script, bool shouldParse)
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof(Exception), "error") }, IncludedTypes = { typeof(TargetInvocationException) } };
        Assert.Equal(shouldParse, ExpressionParser.TryParse(script, options, out _, out _));
    }

    [Fact]
    public void ReflectionParameterName()
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof(ParameterInfo), "parameter") } };

        Assert.True(ExpressionParser.TryParse("parameter.Name", options, out _, out _));
        Assert.False(ExpressionParser.TryParse("parameter.Member", options, out _, out _));
    }

    [Fact]
    public void ReflectionEnum()
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof(BindingFlags), "flags") }, IncludedTypes = { typeof(BindingFlags) } };

        Assert.True(ExpressionParser.TryParse("flags.HasFlag(BindingFlags.Public)", options, out _, out _));
    }

    [Theory]
    [InlineData("property.Name", true)]
    [InlineData("typeInfo.IsAssignableFrom(typeInfo)", true)]
    [InlineData("property.PropertyType", false)]
    [InlineData("typeInfo.FullName", false)]
    public void ReflectionRuntimeType(string script, bool shouldParse)
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof(TypeInfo), "typeInfo") }, GlobalMembers = { ["property"] = (null, typeof(string).GetProperty("Length")) } };

        Assert.Equal(shouldParse, ExpressionParser.TryParse(script, options, out _, out _));
    }

    [Theory]
    [InlineData("column.Name", true)]
    [InlineData("column.GetValue(row, null)", false)]
    [InlineData("column.PropertyType", false)]
    public void ReflectionHostSubclass(string script, bool shouldParse)
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof(ColumnProperty), "column"), (typeof(object), "row") } };

        Assert.Equal(shouldParse, ExpressionParser.TryParse(script, options, out _, out _));
    }

    [Theory]
    [InlineData("Action.CreateDelegate(typeof(Action), row, \"Clear\")", false)]
    [InlineData("Action.CreateDelegate(typeof(Action), row, \"Clear\")", true)]
    [InlineData("Action.CreateDelegate(typeof(Action), row, \"Clear\").DynamicInvoke()", false)]
    public void ReflectionCreateDelegate(string script, bool allowReflection)
    {
        var options = new ExpressionParserOptions { AllowReflection = allowReflection, Parameters = { (typeof(Action), "action"), (typeof(object), "row") } };

        Assert.Equal(allowReflection, ExpressionParser.TryParse(script, options, out _, out _));
    }

    [Theory]
    [InlineData("", "text", " as string")]
    [InlineData("(", "text", " ?? text)")]
    public void ReflectionInSharedNodes(string prefix, string script, string suffix)
    {
        var options = new ExpressionParserOptions { Parameters = { (typeof(string), "text") } };
        var nested = string.Concat(Enumerable.Repeat(prefix, 60)) + script + string.Concat(Enumerable.Repeat(suffix, 60));

        Assert.True(ExpressionParser.TryParse(nested, options, out _, out _));
    }

    [Theory]
    [InlineData("row.Name", "Ala")]
    [InlineData("row.Child.Name", "Ola")]
    [InlineData("row?.Child?.Name", "Ola")]
    [InlineData("row is { Name: var n } ? n : null", "Ala")]
    [InlineData("rows.Select(r => r.Name).First()", "Ala")]
    public void ReflectionInCustomPropertyResolver(string script, object expectedResult)
    {
        var row = new Row { Name = "Ala", Child = new Row { Name = "Ola" } };
        var expression = ExpressionParser.Parse(script, CreateRowResolverOptions());

        Assert.Equal(expectedResult, expression.Compile().DynamicInvoke(row, new List<object> { row }));
    }

    [Theory]
    [InlineData("row.Self")]
    [InlineData("2.GetType().Assembly.Self")]
    [InlineData("(2.GetType() is { Assembly: var a } ? a : null).Self")]
    [InlineData("((object)2.GetType().Assembly).Unwrap")]
    [InlineData("((object)2.GetType().Assembly)?.Unwrap")]
    [InlineData("((object)2.GetType().Assembly) is { Unwrap: var a } ? a : null")]
    [InlineData("((object)2.GetType().Assembly) switch { { Unwrap: var a } => a, _ => null }")]
    public void ReflectionInCustomPropertyResolverInstance(string script) => Assert.Equal(script == "row.Self", ExpressionParser.TryParse(script, CreateRowResolverOptions(), out _, out _));

    [Fact]
    public void ReflectionInCustomPropertyResolverInstancePart() => Assert.Equal("Ala", ExpressionParser.Invoke<object>("((object)\"Ala\").Unwrap", CreateRowResolverOptions(), null, null));

    [Fact]
    public void ReflectionInCustomPropertyResolverNestedConditionalAccess()
    {
        var script = string.Concat(Enumerable.Repeat("(", 30)) + "row" + string.Concat(Enumerable.Repeat("?.Child)", 30));

        Assert.True(ExpressionParser.TryParse(script, CreateRowResolverOptions(), out _, out _));
    }

    [Theory]
    [InlineData("row.Wrap", true)]
    [InlineData("row.Wrap.Unwrap", true)]
    [InlineData("row.Column.Raw", true)]
    [InlineData("((object)2.GetType().Assembly).Wrap", false)]
    [InlineData("((object)2.GetType().Assembly).Wrap.Unwrap", false)]
    [InlineData("((object)2.GetType().Assembly).Wrap?.Unwrap", false)]
    [InlineData("((object)2.GetType().Assembly).Wrap is { Unwrap: var a } ? a : null", false)]
    [InlineData("((object)2.GetType().Assembly).Column.Raw.Unwrap", false)]
    public void ReflectionInCustomPropertyResolverHiddenInstance(string script, bool shouldParse)
    {
        var options = new ExpressionParserOptions
        {
            Parameters = { (typeof(object), "row") },
            CustomPropertyResolver = context => context.MemberName switch
            {
                "Wrap" => new HiddenExpression(context.Instance),
                "Unwrap" => (context.Instance as HiddenExpression)?.Inner,
                "Column" => Expression.Convert(new HiddenExpression(context.Instance), typeof(object)),
                "Raw" => (context.Instance as UnaryExpression)?.Operand,
                _ => null
            }
        };

        Assert.Equal(shouldParse, ExpressionParser.TryParse(script, options, out _, out var errorMessage));
        Assert.Equal(shouldParse ? null : "Reflection is not allowed.", errorMessage);
    }

    [Theory]
    [InlineData("values.Where(row.Filter).Count()", true)]
    [InlineData("values.FindAll(row.Filter).Count", true)]
    [InlineData("values.FindAll(x => x > 1).Count", true)]
    [InlineData("values.FindAll(x => 2.GetType().Assembly != null).Count", false)]
    public void ReflectionInCustomPropertyResolverLambda(string script, bool shouldParse)
    {
        Expression<Func<int, bool>> filter = x => typeof(int).FullName!.Length > x;
        var options = new ExpressionParserOptions
        {
            Parameters = { (typeof(object), "row"), (typeof(List<int>), "values") },
            CustomPropertyResolver = context => context.MemberName == "Filter" ? filter : null
        };

        Assert.Equal(shouldParse, ExpressionParser.TryParse(script, options, out _, out _));
    }

    [Fact]
    public void ReflectionInCustomPropertyResolverRepeatedInstance()
    {
        var options = new ExpressionParserOptions
        {
            Parameters = { (typeof(object), "row") },
            CustomPropertyResolver = context => Expression.Condition(Expression.Equal(context.Instance, Expression.Constant(null)), Expression.Constant(null), context.Instance)
        };
        var script = "row" + string.Concat(Enumerable.Repeat("?.Child", 40));

        Assert.True(ExpressionParser.TryParse(script, options, out _, out _));
    }

    private static ExpressionParserOptions CreateRowResolverOptions()
    {
        return new ExpressionParserOptions
        {
            Parameters = { (typeof(object), "row"), (typeof(IList<object>), "rows") },
            CustomPropertyResolver = context =>
            {
                if (context.MemberName == "Self")
                    return Expression.Convert(context.Instance, typeof(object));

                if (context.MemberName == "Unwrap" && context.Instance is UnaryExpression unary)
                    return unary.Operand;

                return context.Instance.Type == typeof(object) && typeof(Row).GetProperty(context.MemberName) is { } property
                    ? Expression.Call(Expression.Constant(property), nameof(PropertyInfo.GetValue), null, context.Instance)
                    : null;
            }
        };
    }

    private class HiddenExpression(Expression inner) : Expression
    {
        public Expression Inner { get; } = inner;
        public override Type Type => typeof(object);
        public override ExpressionType NodeType => ExpressionType.Extension;
    }
}
