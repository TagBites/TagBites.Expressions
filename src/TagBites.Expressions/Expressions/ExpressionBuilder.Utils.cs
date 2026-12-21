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
            return Expression.MakeMemberAccess(expression, expression.Type.GetProperty(nameof(Nullable<>.HasValue))!);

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
            ? Expression.Call(instance, method)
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
        // FastExpressionCompiler misreads a block under a member access and a discarded conditional, unless a call separates them
        return CanBeTypeArgument(expression.Type) ? Expression.Call(s_isolate.MakeGenericMethod(expression.Type), expression) : expression;
    }
    private static T Isolate<T>(T value) => value;
    private static bool CanBeTypeArgument(Type type)
    {
        if (type.IsPrimitive || !type.IsValueType)
            return true;

        return type != typeof(void)
               && type.GetCustomAttributesData().All(x => x.AttributeType.FullName != "System.Runtime.CompilerServices.IsByRefLikeAttribute");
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
