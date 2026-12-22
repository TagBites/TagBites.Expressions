namespace TagBites.Expressions.Tests.Models;

public static class StaticTestClass
{
    public const string? NullText = null;

    public static int Value => 100;


    public static object? GetValue(string a) => -1;
}
