// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using System.Collections.Immutable;
using System.Resources;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace SharpKind.Analyzers;

/// <summary>
/// SK0008: no conditional compilation (Power of 10, rule 8).
/// </summary>
/// <remarks>
/// Reports each <c language="csharp">#if</c> and <c language="csharp">#elif</c> directive. Each combination of
/// symbols is another version of the code to test. Deployment differences belong in configuration and adapters.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ConditionalCompilationAnalyzer : DiagnosticAnalyzer
{
    private const string Id = "SK0008";

    private static readonly ResourceManager Resources = new(
        "SharpKind.Analyzers.Resources",
        typeof(ConditionalCompilationAnalyzer).Assembly);

    private static readonly DiagnosticDescriptor Rule = new(
        Id,
        title: Localizable("Sk0008Title"),
        messageFormat: Localizable("Sk0008MessageFormat"),
        category: "Reliability",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: Localizable("Sk0008Description"),
        helpLinkUri: "https://github.com/aphawkins/the-sharp-kind/blob/main/src/useful/libs/SharpKind.Analyzers/README.md",
        customTags: "SharpKind");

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
        context.RegisterSyntaxTreeAction(AnalyzeTree);
    }

    private static void AnalyzeTree(SyntaxTreeAnalysisContext context)
    {
        SyntaxNode root = context.Tree.GetRoot(context.CancellationToken);
        for (DirectiveTriviaSyntax? directive = root.GetFirstDirective(); directive is not null; directive = directive.GetNextDirective())
        {
            if (directive.IsKind(SyntaxKind.IfDirectiveTrivia) || directive.IsKind(SyntaxKind.ElifDirectiveTrivia))
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, directive.GetLocation()));
            }
        }
    }

    private static LocalizableResourceString Localizable(string name)
        => new(name, Resources, typeof(ConditionalCompilationAnalyzer));
}
