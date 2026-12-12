// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using System.Collections.Immutable;
using System.Globalization;
using System.Resources;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace SharpKind.Analyzers;

/// <summary>
/// SK0005: at least two assertions per method, on average over the project (Power of 10, rule 5).
/// </summary>
/// <remarks>
/// An assertion is a check that throws: a static <c language="csharp">ThrowIf…</c> method of an exception type, such
/// as <c language="csharp">ArgumentNullException.ThrowIfNull</c>, or an <c language="csharp">if</c> statement with no
/// <c language="csharp">else</c> whose only action is <c language="csharp">throw</c>. A Shouldly assertion counts too.
/// A method is each method, constructor, accessor and operator body in source. Lambdas and local functions count
/// with the method they are in.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class AssertionDensityAnalyzer : DiagnosticAnalyzer
{
    private const string Id = "SK0005";

    // The fewest assertions per method, on average (Power of 10, rule 5).
    private const int MinAssertionsPerMethod = 2;

    // The density is known only when the whole project is analysed.
    private static readonly string[] CustomTags = ["SharpKind", WellKnownDiagnosticTags.CompilationEnd];

    private static readonly ResourceManager Resources = new("SharpKind.Analyzers.Resources", typeof(AssertionDensityAnalyzer).Assembly);

    private static readonly DiagnosticDescriptor Rule = new(
        Id,
        title: Localizable("Sk0005Title"),
        messageFormat: Localizable("Sk0005MessageFormat"),
        category: "Reliability",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: Localizable("Sk0005Description"),
        helpLinkUri: "https://github.com/aphawkins/the-sharp-kind/blob/main/src/useful/libs/SharpKind.Analyzers/README.md",
        customTags: CustomTags);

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
        context.RegisterCompilationStartAction(StartCompilation);
    }

    private static void StartCompilation(CompilationStartAnalysisContext context)
    {
        Counts counts = new();
        context.RegisterOperationBlockAction(blockContext => CountBlock(blockContext, counts));
        context.RegisterCompilationEndAction(endContext => Report(endContext, counts));
    }

    private static void CountBlock(in OperationBlockAnalysisContext context, Counts counts)
    {
        if (context.OwningSymbol is not IMethodSymbol { IsImplicitlyDeclared: false })
        {
            return;
        }

        int assertions = context.OperationBlocks.Sum(block => block.DescendantsAndSelf().Count(IsAssertion));
        counts.Add(assertions);
    }

    private static void Report(in CompilationAnalysisContext context, Counts counts)
    {
        (int methods, int assertions) = counts.Totals;
        if (methods > 0 && assertions < MinAssertionsPerMethod * methods)
        {
            double average = (double)assertions / methods;
            context.ReportDiagnostic(Diagnostic.Create(
                Rule,
                Location.None,
                assertions.ToString(CultureInfo.InvariantCulture),
                methods.ToString(CultureInfo.InvariantCulture),
                average.ToString("0.00", CultureInfo.InvariantCulture)));
        }
    }

    private static bool IsAssertion(IOperation operation)
        => operation switch
        {
            IInvocationOperation invocation => IsThrowHelper(invocation.TargetMethod) || IsShouldly(invocation.TargetMethod),
            IConditionalOperation { WhenFalse: null } condition when condition.Type is null => OnlyThrows(condition.WhenTrue),
            _ => false,
        };

    private static bool IsThrowHelper(IMethodSymbol method)
        => method.IsStatic && method.Name.StartsWith("ThrowIf", StringComparison.Ordinal) && IsException(method.ContainingType);

    private static bool IsShouldly(IMethodSymbol method)
        => method.ContainingNamespace is { Name: var name, ContainingNamespace.IsGlobalNamespace: true }
            && string.Equals(name, "Shouldly", StringComparison.Ordinal);

    private static bool IsException(INamedTypeSymbol? type)
    {
        for (INamedTypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            if (string.Equals(current.Name, "Exception", StringComparison.Ordinal)
                && current.ContainingNamespace is { ContainingNamespace.IsGlobalNamespace: true } ns
                && string.Equals(ns.Name, "System", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    // A throw, alone or in nested blocks that hold nothing else. Blocks nest only as deep as the source does.
    private static bool OnlyThrows(IOperation operation)
    {
        IOperation current = operation;
        while (current is IBlockOperation { Operations.Length: 1 } block)
        {
            current = block.Operations[0];
        }

        return current is IThrowOperation or IExpressionStatementOperation { Operation: IThrowOperation };
    }

    private static LocalizableResourceString Localizable(string name)
        => new(name, Resources, typeof(AssertionDensityAnalyzer));

    // The number of methods and of the assertions in them, added to from many threads.
    private sealed class Counts
    {
        private int _methods;
        private int _assertions;

        public (int Methods, int Assertions) Totals
            => (Volatile.Read(ref _methods), Volatile.Read(ref _assertions));

        public void Add(int assertions)
        {
            _ = Interlocked.Increment(ref _methods);
            _ = Interlocked.Add(ref _assertions, assertions);
        }
    }
}
