using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using TagBites.Expressions.Extensions;

namespace TagBites.Expressions;

internal partial class ExpressionBuilder
{
    internal static Expression ToIsNotNull(Expression expression)
    {
        if (IsNullableType(expression.Type))
            return Expression.MakeMemberAccess(ToReceiver(expression), expression.Type.GetProperty(nameof(Nullable<>.HasValue))!);

        if (expression.Type.IsValueType)
            return Expression.Constant(true);

        // A user-defined operator can fail on null
        return Expression.ReferenceNotEqual(expression, Expression.Constant(null, expression.Type));
    }
    private static bool IsNullLiteral(Expression expression) => expression is ConstantExpression { Value: null } && expression.Type == typeof(object);

    private static Expression ToCast(Expression expression, Type type) => expression.Type != type ? Expression.Convert(expression, type) : expression;
    private static Expression CallWhenNotNull(Expression instance, MethodInfo method)
    {
        if (Nullable.GetUnderlyingType(instance.Type) is { })
            return new ConditionalAccessExpression(instance, Expression.Call(Expression.MakeMemberAccess(instance, instance.Type.GetProperty("Value")!), method)).Reduce();

        return instance.Type.IsValueType
            ? Expression.Call(ToReceiver(instance, method), method)
            : new ConditionalAccessExpression(instance, Expression.Call(instance, method)).Reduce();
    }

    private Expression EvaluateOnce(Expression operand, Expression expression)
    {
        // Query providers cannot translate a block, and FastExpressionCompiler handles a plain tree better
        if (IsInlineOperand(operand))
            return expression;

        var variable = Expression.Variable(operand.Type, "operand");
        var visitor = new ReplaceExpressionVisitor(operand, variable);
        var body = visitor.Visit(expression)!;

        // FastExpressionCompiler also misreads a nullable value taken straight from a conditional
        if (visitor.ReplacedCount < (IsNullableType(operand.Type) ? 1 : 2))
            return expression;

        var result = ToIsolated(Expression.Block([variable], Expression.Assign(variable, operand), body));
        SkipReflectionCheck(result, operand, expression);
        return result;
    }
    private static Expression ToIsolated(Expression expression)
    {
        // FastExpressionCompiler misreads a block and a conditional under a member access or when discarded, unless a call separates them
        return s_canIsolate && CanBeTypeArgument(expression.Type) ? Expression.Call(s_isolate.MakeGenericMethod(expression.Type), expression) : expression;
    }
    private static Expression ToReceiver(Expression expression, MemberInfo? member = null) => IsMisreadReceiver(expression, member) ? ToIsolated(expression) : expression;
    private static bool IsMisreadReceiver(Expression expression, MemberInfo? member)
    {
        // FastExpressionCompiler loads an address in place of a value in these nodes when they are a receiver
        return expression switch
        {
            ConditionalExpression { Test: BinaryExpression { NodeType: ExpressionType.NotEqual, Right: ConstantExpression { Value: null } } } => expression.Type.IsValueType,
            ConditionalExpression => true,
            BlockExpression => expression.Type.IsValueType,
            UnaryExpression { NodeType: ExpressionType.Convert, Operand: ConditionalExpression or BlockExpression } cast => IsMisreadReceiver(cast.Operand, member),
            MemberExpression { Member: FieldInfo, Expression: { Type.IsValueType: true } owner } when expression.Type.IsValueType => GetStructRoot(owner) switch
            {
                // A member that changes a struct in a parameter cannot get a copy
                ParameterExpression { Type.IsValueType: true } => !CanChangeReceiver(member),
                null or IndexExpression { Indexer: null } or { Type.IsValueType: false } => false,
                _ => true
            },
            _ => false
        };
    }
    private static Expression? GetStructRoot(Expression? expression)
    {
        while (expression is MemberExpression { Member: FieldInfo, Type.IsValueType: true } field)
            expression = field.Expression;

        return expression;
    }
    private static bool CanChangeReceiver(MemberInfo? member)
    {
        return member switch
        {
            MethodInfo => true,
            PropertyInfo property => IsMutableStruct(property.DeclaringType!) && !IsReadOnly(property.GetMethod!),
            FieldInfo field => IsMutableStruct(field.FieldType),
            _ => false
        };
    }
    private static bool IsMutableStruct(Type type) => type is { IsValueType: true, IsPrimitive: false, IsEnum: false } && !IsNullableType(type) && !IsReadOnly(type);
    private static bool IsReadOnly(MemberInfo member)
    {
        try
        {
            return member.GetCustomAttributesData().Any(x => x.AttributeType.FullName == "System.Runtime.CompilerServices.IsReadOnlyAttribute");
        }
        catch (Exception)
        {
            // An assembly with another attribute can be missing
            return false;
        }
    }
    private static T Isolate<T>(T value) => value;
    private static bool IsIsolated(Expression? expression) => expression is MethodCallExpression { Method: { IsGenericMethod: true } method } && method.GetGenericMethodDefinition() == s_isolate;
    private static bool CanBeTypeArgument(Type type)
    {
        return type != typeof(void) && type is { IsByRef: false, IsPointer: false } && s_isByRefLike?.Invoke(type) != true;
    }
    private static bool IsInlineOperand(Expression? expression)
    {
        RuntimeHelpers.EnsureSufficientExecutionStack();

        return expression switch
        {
            null or ParameterExpression or ConstantExpression => true,
            MemberExpression member => IsInlineOperand(member.Expression),
            UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.Negate } unary => IsBuiltInOperator(unary.Method) && IsInlineOperand(unary.Operand),
            BinaryExpression { NodeType: ExpressionType.Add or ExpressionType.Subtract or ExpressionType.Multiply or ExpressionType.Divide or ExpressionType.Modulo } binary
                => IsBuiltInOperator(binary.Method) && IsInlineOperand(binary.Left) && IsInlineOperand(binary.Right),
            _ => false
        };

        static bool IsBuiltInOperator(MethodInfo? method) => method == null || method.DeclaringType == typeof(decimal);
    }
}
