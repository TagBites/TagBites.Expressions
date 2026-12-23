using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using TagBites.Expressions.Tests.Models;

namespace TagBites.Expressions.Tests;

public class MethodCallTests : ExpressionTestBase
{
    [Theory]
    [InlineData(@"new DateTime(2021, 8, 14).ToString(""yyyy"")", "2021")]
    [InlineData(@"new DateTime(2021, 8, 14).ToString(""yyyy"").Length", 4)]
    public void MethodInvocation(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData("1L.Equals(1)", true)]
    [InlineData("1.0.Equals(1)", true)]
    [InlineData("1.Equals((short)1)", true)]
    [InlineData("1.Equals(1L)", false)]
    [InlineData("1m.Equals(1)", true)]
    public void NumericOverloadOverObject(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData("Array.Exists(new[] { 1, 2 }, x => x > 1)", true)]
    [InlineData("Array.Find(new[] { 1, 2, 3 }, x => x % 2 == 0)", 2)]
    [InlineData("Array.FindIndex(new[] { 1, 2, 3 }, x => x > 2)", 2)]
    [InlineData("Array.TrueForAll(new[] { 1, 2 }, x => x > 0)", true)]
    [InlineData("Array.ConvertAll(new[] { 1, 2 }, x => x * 2)[1]", 4)]
    [InlineData("Array.IndexOf(new[] { 1, 2, 3 }, 2)", 1)]
    public void GenericMethodsWithArrayParameter(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions { IncludedTypes = { typeof(Array) } };
        ExecuteAndTest(script, options, expectedResult);
    }

    [Theory]
    [InlineData("v", 10)]
    [InlineData("v + v", 20)]
    [InlineData(@"v.ToString() + ""-"" + t", "10-ten")]
    [InlineData("int.Parse(v.ToString().Substring(0,1))", 1)]
    [InlineData("m.ChildTimesTen.Value + m.Value", 11)]
    public void MethodArguments(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions
        {
            Parameters =
            {
                (typeof(int), "v"),
                (typeof(string), "t"),
                (typeof(TestModel), "m")
            }
        };

        ExecuteAndTest(script, options, expectedResult, 10, "ten", new TestModel());
    }

    [Theory]
    [InlineData(@"string.Format(""{0} {1}"", 1, 2)", "1 2")]
    [InlineData(@"string.Format(""{0}"", 1)", "1")]
    [InlineData(@"string.Format(""{0} {1} {2}"", 1, 2, ""a"")", "1 2 a")]
    [InlineData(@"string.Concat(""a"", ""b"", 1 + 2, ""d"")", "ab3d")]
    [InlineData(@"string.Join("","", new[] { 3, 1, 2 })", "3,1,2")]
    [InlineData(@"string.Join(""-"", new[] { 3, 1, 2 }.OrderBy(x => x))", "1-2-3")]
    [InlineData(@"string.Join("","", new List<int> { 1, 2, 3 })", "1,2,3")]
    [InlineData(@"""a,b;c"".Split(',', ';').Length", 3)]
    [InlineData(@"""a,b;c"".Split(',', ';')[2]", "c")]
    [InlineData(@"""a,b,c"".Split(',', 2).Length", 2)]
    [InlineData(@"""a,b,c"".Split(',', 2)[1]", "b,c")]
    public void ParamsBclMethods(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData("string.IsNullOrEmpty(null)", true)]
    [InlineData(@"string.Concat(null, ""a"")", "a")]
    [InlineData("string.Equals(null, null)", true)]
    [InlineData(@"string.Compare(null, ""a"") < 0", true)]
    public void NullLiteralArgument(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData("p.Sum(1, 2, 3)", 6)]
    [InlineData("p.Sum(1)", 1)]
    [InlineData("p.Sum()", 0)]
    [InlineData("p.SumLong(1, 2, 3)", 6L)]
    [InlineData("p.SumLong(1, 2L)", 3L)]
    [InlineData("p.Sum(new [] { 1, 2, 3 })", 6)]
    [InlineData("p.First(new [] { 5, 6 })", 5)]
    [InlineData("ParamsModel.Join(\"-\", \"a\", \"b\")", "a-b")]
    public void ParamsMethods(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions
        {
            IncludedTypes = { typeof(ParamsModel) },
            Parameters = { (typeof(ParamsModel), "p") }
        };

        ExecuteAndTest(script, options, expectedResult, new ParamsModel());
    }

    [Theory]
    [InlineData(@"p.Describe(""x"")", "x:none")]
    [InlineData(@"p.Describe(""x"", 1)", "x:1")]
    [InlineData(@"p.Describe(""x"", 1, 2)", "x:2")]
    public void ParamsOverloadResolution(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions
        {
            Parameters = { (typeof(ParamsModel), "p") }
        };

        ExecuteAndTest(script, options, expectedResult, new ParamsModel());
    }

    [Theory]
    [InlineData("m.ReturnArgumentExactTypeOrNull<int>(2)", 2)]
    [InlineData("m.ReturnArgumentExactTypeOrNull<int>((object)2)", 2)]
    [InlineData("m.ReturnArgumentExactTypeOrNull<long>(2)", 0L)]
    [InlineData("m.ReturnArgumentExactTypeOrDefault<long>(2)", 0L)]
    [InlineData("m.ReturnArgumentExactTypeOrDefault<long>(2, 1)", 1L)]
    [InlineData("m.ReturnArgumentExactTypeOrDefault<long>(2L)", 2L)]
    [InlineData("m.ReturnArgument(2)", 2)]
    [InlineData("m.ReturnArgument<long>(2)", 2L)]
    [InlineData("m.ConvertArgument<int, string>(2)", "2")]
    [InlineData("m.ConvertArgument<string, long>(\"2\")", 2L)]
    [InlineData("new[] { 1, 2 }.Select<int, string>(x => x.ToString()).First()", "1")]
    [InlineData("new[] { (int?)1, null }.Select<int?, object>(x => x).Count()", 2)]
    [InlineData("new[] { (int?)1, null }.OrderBy<int?, IComparable>(x => x).Last()", 1)]
    [InlineData("new[] { 1, 2 }.Select<int, byte>(x => 1).First()", (byte)1)]
    [InlineData("m.SelectKey(x => (int?)x)", "int?")]
    [InlineData("m.ConvertValue((byte)2, x => 1)", "int")]
    public void GenericMethods(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions
        {
            Parameters = { (typeof(TestModel), "m") },
            IncludedTypes = { typeof(IComparable) }
        };

        ExecuteAndTest(script, options, expectedResult, new TestModel());
    }

    [Theory]
    [InlineData("box.Value.Item2.MoveNext() && box.Value.Item2.MoveNext() ? box.Value.Item2.Current : 0", 2)]
    [InlineData("order.Item2.Item2.MoveNext() && order.Item2.Item2.MoveNext() ? order.Item2.Item2.Current : 0", 2)]
    public void MethodChangingStructInField(string script, object expectedResult)
    {
        var lines = new List<int> { 1, 2, 3 }.GetEnumerator();
        var options = new ExpressionParserOptions
        {
            Parameters = { (typeof(StrongBox<(int, List<int>.Enumerator)>), "box"), (typeof((int, (int, List<int>.Enumerator))), "order") }
        };

        ExecuteAndTest(script, options, expectedResult, new StrongBox<(int, List<int>.Enumerator)>((1, lines)), (1, (2, lines)));
    }

    [Theory]
    [InlineData("m.GetValueExtension(2)", 2)]
    [InlineData("m.GetValueUsingInterfaceExtension(2)", 2)]
    public void ExtensionMethods(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions
        {
            Parameters = { (typeof(TestModel), "m") },
            IncludedTypes = { typeof(TestModelExtensions) }
        };

        ExecuteAndTest(script, options, expectedResult, new TestModel());
    }

    [Theory]
    [InlineData("models.GenericFirstExtension().Value", 10)]
    [InlineData("models.GenericFirstExtension<TestModel>().Value", 10)]
    [InlineData("models.GenericFirstExtension(m).Value", 1)]
    [InlineData("array.GenericFirstExtension().Value", 10)]
    [InlineData("dict.GenericDictionaryExtension().Value", 10)]
    public void GenericExtensionMethodsWithInferredTypeArguments(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions
        {
            Parameters =
            {
                (typeof(TestModel), "m"),
                (typeof(IList<TestModel>), "models"),
                (typeof(TestModel[]), "array"),
                (typeof(IDictionary<string, TestModel>), "dict")
            },
            IncludedTypes = { typeof(TestModelExtensions) }
        };

        ExecuteAndTest(script, options, expectedResult,
            new TestModel(),
            new List<TestModel> { new(10), new(20) },
            new[] { new TestModel(10), new TestModel(20) },
            new Dictionary<string, TestModel> { ["a"] = new(10) });
    }

    [Theory]
    [InlineData("Math.Min(2d, 2m)")]
    [InlineData("Math.Min(2m, 2d)")]
    public void AmbiguousMethodCall(string script) => Assert.ThrowsAny<Exception>(() => ExpressionParser.Parse(script, null));

    [Theory]
    [InlineData(@"new Dictionary<string, int> { [""a""] = 1 }.GetValueOrDefault(""z"", -1)", -1)]
    [InlineData(@"new Dictionary<string, int> { [""a""] = 1 }.GetValueOrDefault(""a"")", 1)]
    public void IncludedExtensionMethods(string script, object expectedResult)
    {
        var options = new ExpressionParserOptions { IncludedTypes = { typeof(CollectionExtensions) } };
        ExecuteAndTest(script, options, expectedResult);
    }

    [Theory]
    [InlineData("Equals(1, 1)", true)]
    [InlineData("Equals(1, 2)", false)]
    [InlineData(@"Equals(""a"", ""a"")", true)]
    [InlineData("ReferenceEquals(1, 1)", false)]
    [InlineData("ReferenceEquals(null, null)", true)]
    public void UnqualifiedObjectStaticCall(string script, object expectedResult) => ExecuteAndTest(script, expectedResult);

    [Theory]
    [InlineData("Equals(1, 2, 3)")]
    [InlineData("ReferenceEquals(1)")]
    [InlineData("ReferenceEquals(1, 2, 3)")]
    public void UnqualifiedObjectStaticCall_WrongArgumentCount_Throws(string script) => Assert.ThrowsAny<Exception>(() => ExpressionParser.Parse(script));

    [Theory]
    [InlineData("account.set_IsAdmin(true)")]
    [InlineData("account.get_IsAdmin()")]
    [InlineData("account.add_Changed(null)")]
    [InlineData("account.remove_Changed(null)")]
    [InlineData("account.get_Item(1)")]
    [InlineData("account.op_AdditionAssignment(1)")]
    [InlineData("contract.set_IsAdmin(true)")]
    [InlineData("contract?.set_IsAdmin(true)")]
    [InlineData("set_IsAdmin(true)")]
    [InlineData("AccountDefaults.set_Limit(1)")]
    [InlineData("set_Limit(1)")]
    [InlineData("CultureInfo.set_DefaultThreadCurrentCulture(new CultureInfo(\"pl-PL\"))")]
    public void AccessorCall_Throws(string script)
    {
        Assert.Throws<ExpressionParserException>(() => ExpressionParser.Parse(script, CreateAccountOptions()));
        Assert.Throws<ExpressionParserException>(() => ExpressionParser.Parse(script, new ExpressionParserOptions(CreateAccountOptions()) { UseMemberCache = true, IgnoreCase = true }));
    }

    [Theory]
    [InlineData("CultureInfo.CurrentCulture.DateTimeFormat.SetAllDateTimePatterns(new[] { \"yyyy\" }, 'd')")]
    [InlineData("CultureInfo.CurrentCulture.ClearCachedData()")]
    public void CultureDataChange_Throws(string script) => Assert.Throws<ExpressionParserException>(() => ExpressionParser.Parse(script));

    [Theory]
    [InlineData("account.set_IsAdmin(true)", "Method 'set_IsAdmin' not found for this arguments. A property or event accessor cannot be called by name.")]
    [InlineData("set_Limit(1)", "Method 'set_Limit' not found for this arguments. A property or event accessor cannot be called by name.")]
    [InlineData("account.get_Total(1)", "Method 'get_Total' not found for this arguments. A property or event accessor cannot be called by name.")]
    [InlineData("account.GetHashCode(1)", "Method 'GetHashCode' not found for this arguments.")]
    [InlineData("account.GetHashCode", "Member 'GetHashCode' is not a field or property.")]
    public void MethodNotFoundMessage(string script, string expectedMessage)
    {
        Assert.False(ExpressionParser.TryParse(script, CreateAccountOptions(), out _, out var errorMessage));
        Assert.StartsWith(expectedMessage + Environment.NewLine, errorMessage);
    }

    [Fact]
    public void AccessorCallOnProxy_Throws()
    {
        var proxy = DispatchProxy.Create<IAccount, AccountProxy>();
        var options = new ExpressionParserOptions { GlobalMembers = { ["account"] = (null, proxy) } };

        Assert.Throws<ExpressionParserException>(() => ExpressionParser.Parse("account.set_IsAdmin(true)", options));
        Assert.NotNull(ExpressionParser.Parse("account.IsAdmin", options));
    }

    [Theory]
    [InlineData(typeof(Account))]
    [InlineData(typeof(IAccount))]
    public void AccessorCallOnProxyWithoutProperty_Throws(Type baseType)
    {
        var proxy = Activator.CreateInstance(CreateProxyTypeWithoutProperty(baseType));
        var options = new ExpressionParserOptions { GlobalMembers = { ["account"] = (null, proxy) } };

        Assert.Throws<ExpressionParserException>(() => ExpressionParser.Parse("account.set_IsAdmin(true)", options));
        Assert.Throws<ExpressionParserException>(() => ExpressionParser.Parse("account.get_IsAdmin()", options));
        Assert.NotNull(ExpressionParser.Parse("account.IsAdmin", options));
    }

    [Theory]
    [InlineData("tariff.get_Price(2024)", true)]
    [InlineData("tariff.set_Price(2024, 1)", false)]
    public void IndexedPropertyAccessor(string script, bool shouldParse)
    {
        var options = new ExpressionParserOptions { Parameters = { (CreateIndexedPropertyType(), "tariff") } };

        Assert.Equal(shouldParse, ExpressionParser.TryParse(script, options, out _, out _));
    }

    [Theory]
    [InlineData("account.IsAdmin", false)]
    [InlineData("account[1]", 2)]
    [InlineData("account.get_Total()", 5)]
    [InlineData("(account + account).Balance", 6)]
    [InlineData("new Account { IsAdmin = true }.IsAdmin", true)]
    public void AccessorSyntax(string script, object expectedResult)
    {
        var account = new Account { Balance = 3 };

        ExecuteAndTest(script, CreateAccountOptions(), expectedResult, account, account, account);
    }

    private static ExpressionParserOptions CreateAccountOptions()
    {
        return new ExpressionParserOptions
        {
            Parameters = { (typeof(Account), "owner"), (typeof(Account), "account"), (typeof(IAccount), "contract") },
            UseFirstParameterAsThis = true,
            IncludedTypes = { typeof(Account), typeof(AccountDefaults) },
            StaticImports = { typeof(AccountDefaults) }
        };
    }

    private static Type CreateProxyTypeWithoutProperty(Type baseType)
    {
        var module = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("AccountProxy"), AssemblyBuilderAccess.Run).DefineDynamicModule("AccountProxy");
        var type = module.DefineType("AccountProxy", TypeAttributes.Public, baseType.IsInterface ? typeof(object) : baseType, baseType.IsInterface ? [baseType] : []);

        foreach (var accessor in baseType.GetProperty(nameof(IAccount.IsAdmin))!.GetAccessors())
        {
            var method = type.DefineMethod(accessor.Name, MethodAttributes.Public | MethodAttributes.Virtual, accessor.ReturnType, accessor.GetParameters().Select(x => x.ParameterType).ToArray());
            var generator = method.GetILGenerator();
            if (accessor.ReturnType != typeof(void))
                generator.Emit(OpCodes.Ldc_I4_0);
            generator.Emit(OpCodes.Ret);
        }

        return type.CreateType();
    }
    private static Type CreateIndexedPropertyType()
    {
        var module = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("IndexedProperty"), AssemblyBuilderAccess.Run).DefineDynamicModule("IndexedProperty");
        var type = module.DefineType("Tariff", TypeAttributes.Public);
        var property = type.DefineProperty("Price", PropertyAttributes.None, typeof(int), [typeof(int)]);

        var getter = type.DefineMethod("get_Price", MethodAttributes.Public | MethodAttributes.SpecialName, typeof(int), [typeof(int)]);
        getter.GetILGenerator().Emit(OpCodes.Ldarg_1);
        getter.GetILGenerator().Emit(OpCodes.Ret);
        property.SetGetMethod(getter);

        var setter = type.DefineMethod("set_Price", MethodAttributes.Public | MethodAttributes.SpecialName, typeof(void), [typeof(int), typeof(int)]);
        setter.GetILGenerator().Emit(OpCodes.Ret);
        property.SetSetMethod(setter);

        return type.CreateType();
    }

    public interface IAccount
    {
        bool IsAdmin { get; set; }
    }

    public static class AccountDefaults
    {
        public static int Limit { get; set; }
    }

    public class Account : IAccount
    {
        public virtual bool IsAdmin { get; set; }
        public int Balance { get; set; }
        public event Action? Changed;

        public int this[int index] => index + 1;


        // ReSharper disable once InconsistentNaming
        public int get_Total() => 5;

        public static Account operator +(Account a, Account b) => new() { Balance = a.Balance + b.Balance, Changed = a.Changed };
        public void operator +=(int amount) => Balance += amount;
    }

    public class AccountProxy : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => false;
    }
}
