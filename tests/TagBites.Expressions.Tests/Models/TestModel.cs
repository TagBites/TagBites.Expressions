// ReSharper disable UnusedMember.Global
#pragma warning disable CA1822
namespace TagBites.Expressions.Tests.Models;

internal class TestModel(int value = 1) : ITestModel
{
    public int Value { get; } = value;
    public int Property1 { get; set; }
    public int Property2 { get; set; }
    public double Ratio { get; set; }
    public decimal Total { get; set; }
    public int? Optional { get; set; }

    public TestModel? ChildNull => null;
    public TestModel ChildTimesTen => field ??= new TestModel(Value * 10);


    public object? GetValue(string member)
    {
        return member switch
        {
            "TimesTwo" => Value * 2,
            "ChildTimesTen" => ChildTimesTen,
            _ => null
        };
    }

    public int Sum(int a, int b) => a + b;
    public int Subtract(int a, int b) => a - b;
    public string Concat3(string a, string b = "-", string c = "!") => a + b + c;
    public string Echo(string s) => s ?? "<null>";

    public string Overloaded(int a) => "int";
    public string Overloaded(string a) => "string";

    public int TakeProperty1(TestModel other) => other?.Property1 ?? -1;
    public string Pick(object o) => "object";
    public string Pick(TestModel m) => "model";

    public string Widen(int a, int b) => "int";
    public string Widen(long a, long b) => "long";

    public string SelectKey(Func<int, int?> selector) => "int?";
    public string SelectKey(Func<int, IComparable> selector) => "IComparable";
    public string ConvertValue<T>(T value, Func<T, T> converter) => typeof(T).Name;
    public string ConvertValue<T>(T value, Func<T, int> converter) => "int";

    public T ReturnArgument<T>(T value) => value;
    public TResult ConvertArgument<T, TResult>(T value) => (TResult)Convert.ChangeType(value!, typeof(TResult));
    public T? ReturnArgumentExactTypeOrNull<T>(object v) => v is T v1 ? v1 : default;
    public T? ReturnArgumentExactTypeOrDefault<T>(object v, T? defaultValue = default) => v is T v1 ? v1 : defaultValue;

    public static void StaticVoidMethod(object _) { }
}
