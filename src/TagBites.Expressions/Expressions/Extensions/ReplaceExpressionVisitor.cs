using System.Linq.Expressions;
using System.Runtime.CompilerServices;

namespace TagBites.Expressions.Extensions;

internal sealed class ReplaceExpressionVisitor(Expression source, Expression replacement) : ExpressionVisitor
{
    public override Expression? Visit(Expression? node)
    {
        if (node == null)
            return null;

        RuntimeHelpers.EnsureSufficientExecutionStack();

        return ReferenceEquals(node, source)
            ? replacement
            : base.Visit(node)!;
    }
}
