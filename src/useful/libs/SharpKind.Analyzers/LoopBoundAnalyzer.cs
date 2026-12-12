// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using System.Collections.Immutable;
using System.Resources;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace SharpKind.Analyzers;

/// <summary>
/// SK0002: every loop has a fixed upper bound (Power of 10, rule 2).
/// </summary>
/// <remarks>
/// A <c language="csharp">foreach</c> loop is bounded by its collection. A <c language="csharp">for</c> loop is bounded
/// when its condition, or one operand of an <c language="csharp">&amp;&amp;</c> in it, compares a counter declared by
/// the loop with a bound, the incrementer moves the counter towards the bound, and nothing else writes the counter.
/// A loop with a constant <c language="csharp">true</c> condition, no condition, or the condition
/// <c language="csharp">!token.IsCancellationRequested</c>, and no <c language="csharp">break</c> or
/// <c language="csharp">return</c>, is meant to run until it is stopped and is allowed. Any other loop is reported.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class LoopBoundAnalyzer : DiagnosticAnalyzer
{
    private const string Id = "SK0002";

    private static readonly ResourceManager Resources = new("SharpKind.Analyzers.Resources", typeof(LoopBoundAnalyzer).Assembly);

    private static readonly DiagnosticDescriptor Rule = new(
        Id,
        title: Localizable("Sk0002Title"),
        messageFormat: Localizable("Sk0002MessageFormat"),
        category: "Reliability",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: Localizable("Sk0002Description"),
        helpLinkUri: "https://github.com/aphawkins/the-sharp-kind/blob/main/src/useful/libs/SharpKind.Analyzers/README.md",
        customTags: "SharpKind");

    private enum Direction
    {
        None = 0,
        Up = 1,
        Down = 2,
    }

    public static string DiagnosticId
        => Id;

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [Rule];

    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterOperationAction(AnalyzeLoop, OperationKind.Loop);
    }

    private static void AnalyzeLoop(OperationAnalysisContext context)
    {
        bool bounded = context.Operation switch
        {
            IForEachLoopOperation => true,
            IForLoopOperation loop => IsUntilStopped(loop.Condition) ? RunsForever(loop) : HasCounterBound(loop),
            IWhileLoopOperation loop => IsUntilStopped(loop.Condition) && RunsForever(loop),
            _ => false,
        };

        if (!bounded)
        {
            context.ReportDiagnostic(Diagnostic.Create(Rule, context.Operation.Syntax.GetFirstToken().GetLocation()));
        }
    }

    // No condition, a constant true, or "!token.IsCancellationRequested" for a CancellationToken.
    private static bool IsUntilStopped(IOperation? condition)
        => condition switch
        {
            null => true,
            { ConstantValue: { HasValue: true, Value: true } } => true,
            IUnaryOperation { OperatorKind: UnaryOperatorKind.Not, Operand: IPropertyReferenceOperation reference }
                => IsName(reference.Property.Name, "IsCancellationRequested")
                    && IsName(reference.Property.ContainingType.Name, "CancellationToken")
                    && IsName(reference.Property.ContainingType.ContainingNamespace.Name, "Threading"),
            _ => false,
        };

    // A loop that never leaves by break or return ends only when it is stopped or by an exception.
    private static bool RunsForever(ILoopOperation loop)
        => !loop.Body.DescendantsAndSelf().Any(operation => operation switch
        {
            IBranchOperation branch => SymbolEqualityComparer.Default.Equals(branch.Target, loop.ExitLabel),
            IReturnOperation { Kind: OperationKind.Return or OperationKind.YieldBreak } exit => !IsInFunction(exit, loop),
            _ => false,
        });

    private static bool IsInFunction(IOperation operation, ILoopOperation loop)
    {
        for (IOperation? parent = operation.Parent; parent is not null && parent != loop; parent = parent.Parent)
        {
            if (parent is IAnonymousFunctionOperation or ILocalFunctionOperation)
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasCounterBound(IForLoopOperation loop)
        => Conjuncts(loop.Condition!).Any(conjunct =>
        {
            (ILocalSymbol? counter, Direction direction) = Comparison(conjunct, loop);
            return counter is not null
                && Steps(loop, counter) == direction
                && !loop.Body.DescendantsAndSelf().Any(operation => IsWriteTo(operation, counter));
        });

    private static IEnumerable<IOperation> Conjuncts(IOperation condition)
    {
        Stack<IOperation> pending = new();
        pending.Push(condition);
        while (pending.Count > 0)
        {
            IOperation operation = pending.Pop();
            if (operation is IBinaryOperation { OperatorKind: BinaryOperatorKind.ConditionalAnd } and)
            {
                pending.Push(and.LeftOperand);
                pending.Push(and.RightOperand);
            }
            else
            {
                yield return operation;
            }
        }
    }

    // The counter and the way it must move: up for "counter < bound", down for "counter > bound".
    private static (ILocalSymbol? Counter, Direction Direction) Comparison(IOperation operation, IForLoopOperation loop)
    {
        if (operation is not IBinaryOperation binary)
        {
            return (null, Direction.None);
        }

        Direction direction = binary.OperatorKind switch
        {
            BinaryOperatorKind.LessThan or BinaryOperatorKind.LessThanOrEqual => Direction.Up,
            BinaryOperatorKind.GreaterThan or BinaryOperatorKind.GreaterThanOrEqual => Direction.Down,
            _ => Direction.None,
        };

        if (LoopLocal(binary.LeftOperand, loop) is { } left)
        {
            return (left, direction);
        }

        if (LoopLocal(binary.RightOperand, loop) is { } right)
        {
            return (right, direction == Direction.Up ? Direction.Down : direction == Direction.Down ? Direction.Up : Direction.None);
        }

        return (null, Direction.None);
    }

    private static ILocalSymbol? LoopLocal(IOperation operation, IForLoopOperation loop)
    {
        IOperation current = operation;
        while (current is IConversionOperation conversion)
        {
            current = conversion.Operand;
        }

        return current is ILocalReferenceOperation reference && loop.Locals.Contains(reference.Local, SymbolEqualityComparer.Default)
            ? reference.Local
            : null;
    }

    // The direction the incrementer moves the counter, or None if it doesn't, or moves it more than one way.
    private static Direction Steps(IForLoopOperation loop, ILocalSymbol counter)
    {
        Direction found = Direction.None;
        foreach (IOperation statement in loop.AtLoopBottom)
        {
            IOperation step = statement is IExpressionStatementOperation expression ? expression.Operation : statement;
            Direction? direction = step switch
            {
                IIncrementOrDecrementOperation change when IsLocal(change.Target, counter)
                    => change.Kind == OperationKind.Increment ? Direction.Up : Direction.Down,
                ICompoundAssignmentOperation { OperatorKind: BinaryOperatorKind.Add } change when IsLocal(
                    change.Target,
                    counter) => Direction.Up,
                ICompoundAssignmentOperation { OperatorKind: BinaryOperatorKind.Subtract } change when IsLocal(
                    change.Target,
                    counter) => Direction.Down,
                _ when step.DescendantsAndSelf().Any(operation => IsWriteTo(operation, counter)) => Direction.None,
                _ => null,
            };

            if (direction is null)
            {
                continue;
            }

            if (direction == Direction.None || (found != Direction.None && found != direction))
            {
                return Direction.None;
            }

            found = direction.Value;
        }

        return found;
    }

    private static bool IsWriteTo(IOperation operation, ILocalSymbol counter)
        => operation switch
        {
            IAssignmentOperation assignment => IsLocal(assignment.Target, counter),
            IIncrementOrDecrementOperation change => IsLocal(change.Target, counter),
            IArgumentOperation { Parameter.RefKind: RefKind.Ref or RefKind.Out } argument => IsLocal(argument.Value, counter),
            _ => false,
        };

    private static bool IsLocal(IOperation operation, ILocalSymbol local)
        => operation is ILocalReferenceOperation reference && SymbolEqualityComparer.Default.Equals(reference.Local, local);

    private static bool IsName(string actual, string expected)
        => string.Equals(actual, expected, StringComparison.Ordinal);

    private static LocalizableResourceString Localizable(string name)
        => new(name, Resources, typeof(LoopBoundAnalyzer));
}
