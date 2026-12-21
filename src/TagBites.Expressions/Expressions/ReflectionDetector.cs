using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace TagBites.Expressions;

internal class ReflectionDetector(bool trackAllNodes) : ExpressionVisitor
{
    private const int UntrackedVisitCount = 256;

    private HashSet<Expression>? _checkedNodes;
    private int _visitCount = trackAllNodes ? UntrackedVisitCount : 0;

    public bool IsFound { get; private set; }


    public override Expression? Visit(Expression? node)
    {
        if (IsFound || node == null || IsChecked(node))
            return node;

        RuntimeHelpers.EnsureSufficientExecutionStack();

        return base.Visit(node);
    }
    public void Skip(Expression node) => (_checkedNodes ??= []).Add(node);

    protected override Expression VisitMember(MemberExpression node)
    {
        if (IsReflectionMember(node.Member, node.Expression) && !IsAllowedMember(node.Member))
            IsFound = true;

        return base.VisitMember(node);
    }
    protected override Expression VisitMethodCall(MethodCallExpression node)
    {
        if (IsReflectionMember(node.Method, node.Object) && !IsAllowedMethod(node.Method) || IsCreateDelegate(node.Method))
            IsFound = true;

        return base.VisitMethodCall(node);
    }
    protected override Expression VisitNew(NewExpression node)
    {
        if (IsReflectionType(node.Type))
            IsFound = true;

        return base.VisitNew(node);
    }

    private bool IsChecked(Expression node)
    {
        // The builder shares nodes, so visiting each occurrence takes exponential time in a large tree
        return ++_visitCount > UntrackedVisitCount && !(_checkedNodes ??= []).Add(node);
    }

    private static bool IsReflectionMember(MemberInfo member, Expression? instance)
    {
        return IsReflectionType(member.DeclaringType) || IsReflectionType(instance?.Type);
    }
    private static bool IsReflectionType(Type? type)
    {
        if (type == null || type.IsArray || type.IsEnum || typeof(Exception).IsAssignableFrom(type))
            return false;

        return typeof(MemberInfo).IsAssignableFrom(type)
               || type.Namespace is { } ns && (ns == "System.Reflection" || ns.StartsWith("System.Reflection.", StringComparison.Ordinal));
    }
    private static bool IsAllowedMember(MemberInfo member) => member.Name is nameof(MemberInfo.Name) or nameof(Type.IsValueType);
    private static bool IsAllowedMethod(MethodInfo method)
    {
        return typeof(Type).IsAssignableFrom(method.DeclaringType) && method.Name == nameof(Type.IsAssignableFrom)
               || method.DeclaringType == typeof(object) && method.Name == nameof(object.GetType)
               || method.Name == nameof(ToString) && method.GetParameters().Length == 0;
    }
    private static bool IsCreateDelegate(MethodInfo method) => method.DeclaringType == typeof(Delegate) && method.Name == nameof(Delegate.CreateDelegate);
}
