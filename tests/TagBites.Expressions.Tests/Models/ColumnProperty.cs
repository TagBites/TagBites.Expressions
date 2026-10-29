using System.Globalization;
using System.Reflection;

namespace TagBites.Expressions.Tests.Models;

public class ColumnProperty : PropertyInfo
{
    public override PropertyAttributes Attributes => PropertyAttributes.None;
    public override bool CanRead => true;
    public override bool CanWrite => false;
    public override Type? DeclaringType => typeof(Row);
    public override string Name => "Name";
    public override Type PropertyType => typeof(string);
    public override Type? ReflectedType => typeof(Row);


    public override MethodInfo[] GetAccessors(bool nonPublic) => [];
    public override MethodInfo? GetGetMethod(bool nonPublic) => null;
    public override MethodInfo? GetSetMethod(bool nonPublic) => null;
    public override ParameterInfo[] GetIndexParameters() => [];
    public override object? GetValue(object? obj, object?[]? index) => null;
    public override object? GetValue(object? obj, BindingFlags invokeAttr, Binder? binder, object?[]? index, CultureInfo? culture) => null;
    public override void SetValue(object? obj, object? value, BindingFlags invokeAttr, Binder? binder, object?[]? index, CultureInfo? culture) { }
    public override object[] GetCustomAttributes(bool inherit) => [];
    public override object[] GetCustomAttributes(Type attributeType, bool inherit) => [];
    public override bool IsDefined(Type attributeType, bool inherit) => false;
}
