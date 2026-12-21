using System.Linq.Expressions;
using System.Runtime.CompilerServices;

namespace TagBites.Expressions.Extensions;

internal sealed class ReplaceExpressionVisitor(Expression source, Expression replacement) : ExpressionVisitor
{
    public int ReplacedCount { get; private set; }


    public override Expression? Visit(Expression? node)
    {
        if (node == null)
            return null;

        RuntimeHelpers.EnsureSufficientExecutionStack();

        if (!ReferenceEquals(node, source))
            return base.Visit(node);

        ++ReplacedCount;
        return replacement;
    }
    protected override Expression VisitExtension(Expression node) => node.CanReduce ? base.VisitExtension(node) : node;
}
