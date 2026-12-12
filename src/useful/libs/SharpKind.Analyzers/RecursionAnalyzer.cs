// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Resources;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace SharpKind.Analyzers;

/// <summary>
/// SK0001: no goto and no direct or indirect recursion (Power of 10, rule 1).
/// </summary>
/// <remarks>
/// Builds the call graph of the project from calls, constructor calls, property accesses and method group
/// references, and reports each call that is part of a cycle. Calls through interfaces, virtual methods and
/// delegates go to the declared method only, so recursion through them isn't found.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class RecursionAnalyzer : DiagnosticAnalyzer
{
    private const string Id = "SK0001";

    // The cycles are known only when the whole project is analysed.
    private static readonly string[] CustomTags = ["SharpKind", WellKnownDiagnosticTags.CompilationEnd];

    private static readonly ResourceManager Resources = new("SharpKind.Analyzers.Resources", typeof(RecursionAnalyzer).Assembly);

    private static readonly DiagnosticDescriptor Rule = new(
        Id,
        title: Localizable("Sk0001Title"),
        messageFormat: Localizable("Sk0001MessageFormat"),
        category: "Reliability",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: Localizable("Sk0001Description"),
        helpLinkUri: "https://github.com/aphawkins/the-sharp-kind/blob/main/src/useful/libs/SharpKind.Analyzers/README.md",
        customTags: CustomTags);

    private static readonly DiagnosticDescriptor GotoRule = new(
        Id,
        title: Localizable("Sk0001Title"),
        messageFormat: Localizable("RequiredRuleMessageFormat"),
        category: "Reliability",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: Localizable("Sk0001Description"),
        helpLinkUri: "https://github.com/aphawkins/the-sharp-kind/blob/main/src/useful/libs/SharpKind.Analyzers/README.md",
        customTags: CustomTags);

    public static string DiagnosticId
        => Id;

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = [Rule, GotoRule];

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
        IAssemblySymbol assembly = context.Compilation.Assembly;
        ConcurrentBag<Call> calls = [];
        context.RegisterOperationAction(
            operationContext => AddCalls(operationContext, assembly, calls),
            OperationKind.Invocation,
            OperationKind.ObjectCreation,
            OperationKind.MethodReference,
            OperationKind.PropertyReference);
        context.RegisterCompilationEndAction(endContext => ReportCycles(endContext, calls));
    }

    private static void AddCalls(in OperationAnalysisContext context, IAssemblySymbol assembly, ConcurrentBag<Call> calls)
    {
        IMethodSymbol? caller = FindCaller(context.Operation, context.ContainingSymbol);
        if (caller is null)
        {
            return;
        }

        foreach (IMethodSymbol? callee in Callees(context.Operation))
        {
            if (callee is not null && SymbolEqualityComparer.Default.Equals(callee.ContainingAssembly, assembly))
            {
                calls.Add(new Call(caller.OriginalDefinition, callee.OriginalDefinition, context.Operation.Syntax.GetLocation()));
            }
        }
    }

    // A call inside a local function belongs to that local function. A call inside a lambda belongs
    // to the method that declares the lambda, because the lambda can run while that method runs.
    private static IMethodSymbol? FindCaller(IOperation operation, ISymbol containingSymbol)
    {
        for (IOperation? parent = operation.Parent; parent is not null; parent = parent.Parent)
        {
            if (parent is ILocalFunctionOperation localFunction)
            {
                return localFunction.Symbol;
            }
        }

        return containingSymbol as IMethodSymbol;
    }

    private static IEnumerable<IMethodSymbol?> Callees(IOperation operation)
        => operation switch
        {
            IInvocationOperation invocation => [invocation.TargetMethod],
            IObjectCreationOperation creation => [creation.Constructor],
            IMethodReferenceOperation reference => [reference.Method],
            IPropertyReferenceOperation property => Accessors(property),
            _ => [],
        };

    // An assignment calls the setter, a compound assignment or an increment calls both, anything else the getter.
    private static IEnumerable<IMethodSymbol?> Accessors(IPropertyReferenceOperation reference)
    {
        IPropertySymbol property = reference.Property;
        return reference.Parent switch
        {
            ISimpleAssignmentOperation assignment when assignment.Target == reference => [property.SetMethod],
            ICompoundAssignmentOperation or IIncrementOrDecrementOperation => [property.GetMethod, property.SetMethod],
            _ => [property.GetMethod],
        };
    }

    private static void ReportCycles(in CompilationAnalysisContext context, ConcurrentBag<Call> calls)
    {
        // Sonar's S907 reports goto, the other half of rule 1.
        RequiredRules.ReportUnlessErrors(context, GotoRule, "S907");

        CallGraph graph = new(calls);
        int[] components = graph.FindStronglyConnectedComponents();
        foreach (Call call in calls)
        {
            if (components[graph.IndexOf(call.Caller)] == components[graph.IndexOf(call.Callee)])
            {
                context.ReportDiagnostic(
                    Diagnostic.Create(Rule, call.Location, call.Callee.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat)));
            }
        }
    }

    private static LocalizableResourceString Localizable(string name)
        => new(name, Resources, typeof(RecursionAnalyzer));

    private sealed class Call(IMethodSymbol caller, IMethodSymbol callee, Location location)
    {
        public IMethodSymbol Caller { get; } = caller;

        public IMethodSymbol Callee { get; } = callee;

        public Location Location { get; } = location;
    }

    private sealed class CallGraph
    {
        private readonly Dictionary<IMethodSymbol, int> _indexes = [with(SymbolEqualityComparer.Default)];
        private readonly List<List<int>> _forward = [];
        private readonly List<List<int>> _backward = [];

        public CallGraph(IEnumerable<Call> calls)
        {
            foreach (Call call in calls)
            {
                int caller = Add(call.Caller);
                int callee = Add(call.Callee);
                _forward[caller].Add(callee);
                _backward[callee].Add(caller);
            }
        }

        public int IndexOf(IMethodSymbol method)
            => _indexes[method];

        // Kosaraju's algorithm, with explicit stacks: one pass on the graph for the finish order,
        // then one pass on the reversed graph in reverse finish order. Each pass visits each edge once.
        public int[] FindStronglyConnectedComponents()
        {
            int count = _forward.Count;
            List<int> finishOrder = [with(count)];
            bool[] visited = new bool[count];
            for (int start = 0; start < count; start++)
            {
                if (!visited[start])
                {
                    AddFinishOrder(start, visited, finishOrder);
                }
            }

            int[] components = [.. Enumerable.Repeat(-1, count)];
            for (int i = count - 1; i >= 0; i--)
            {
                int start = finishOrder[i];
                if (components[start] < 0)
                {
                    MarkComponent(start, start, components);
                }
            }

            return components;
        }

        private int Add(IMethodSymbol method)
        {
            if (!_indexes.TryGetValue(method, out int index))
            {
                index = _forward.Count;
                _indexes.Add(method, index);
                _forward.Add([]);
                _backward.Add([]);
            }

            return index;
        }

        private void AddFinishOrder(int start, bool[] visited, List<int> finishOrder)
        {
            Stack<(int Node, int NextEdge)> stack = new();
            stack.Push((start, 0));
            visited[start] = true;
            while (stack.Count > 0)
            {
                (int node, int nextEdge) = stack.Pop();
                if (nextEdge < _forward[node].Count)
                {
                    stack.Push((node, nextEdge + 1));
                    int next = _forward[node][nextEdge];
                    if (!visited[next])
                    {
                        visited[next] = true;
                        stack.Push((next, 0));
                    }
                }
                else
                {
                    finishOrder.Add(node);
                }
            }
        }

        private void MarkComponent(int start, int component, int[] components)
        {
            Stack<int> stack = new();
            stack.Push(start);
            components[start] = component;
            while (stack.Count > 0)
            {
                int node = stack.Pop();
                foreach (int previous in _backward[node])
                {
                    if (components[previous] < 0)
                    {
                        components[previous] = component;
                        stack.Push(previous);
                    }
                }
            }
        }
    }
}
