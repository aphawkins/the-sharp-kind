// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using System.Collections.Immutable;
using System.Globalization;
using System.Resources;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace SharpKind.Analyzers;

/// <summary>
/// The Power of 10 rules that other analysers or the compiler enforce: SK0004 (short functions), SK0006 (smallest
/// scope), SK0007 (return values and parameters), SK0009 (no pointers) and SK0010 (no warnings).
/// </summary>
/// <remarks>
/// Each rule checks the configuration, not the code: the rules it relies on are errors in every source file, and the
/// build settings are as the package README sets them. An analyser can't see other analysers, so a removed analyser package
/// isn't found.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class RequiredSettingsAnalyzer : DiagnosticAnalyzer
{
    // The longest function, in lines (Power of 10, rule 4).
    private const int MaxLinesPerMethod = 60;

    private const string HelpLink = "https://github.com/aphawkins/the-sharp-kind/blob/main/src/useful/libs/SharpKind.Analyzers/README.md";

    // The rules are checked only when the whole project is known.
    private static readonly string[] CustomTags = ["SharpKind", WellKnownDiagnosticTags.CompilationEnd];

    private static readonly ResourceManager Resources = new("SharpKind.Analyzers.Resources", typeof(RequiredSettingsAnalyzer).Assembly);

    private static readonly DiagnosticDescriptor ShortFunctions = Required("SK0004", "Sk0004");

    private static readonly DiagnosticDescriptor ShortFunctionsLimit = Descriptor("SK0004", "Sk0004", "Sk0004LimitMessageFormat");

    private static readonly DiagnosticDescriptor SmallestScope = Required("SK0006", "Sk0006");

    private static readonly DiagnosticDescriptor CheckedValues = Required("SK0007", "Sk0007");

    private static readonly DiagnosticDescriptor NoPointers = Descriptor("SK0009", "Sk0009", "Sk0009MessageFormat");

    private static readonly DiagnosticDescriptor NoWarnings = Descriptor("SK0010", "Sk0010", "Sk0010MessageFormat");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        [ShortFunctions, ShortFunctionsLimit, SmallestScope, CheckedValues, NoPointers, NoWarnings];

    public override void Initialize(AnalysisContext context)
    {
        if (context is null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationAction(Analyze);
    }

    private static void Analyze(CompilationAnalysisContext context)
    {
        RequiredRules.ReportUnlessErrors(context, ShortFunctions, "MA0051");
        foreach ((string file, string value) in RequiredRules.Options(context, "MA0051.maximum_lines_per_method"))
        {
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int lines) || lines > MaxLinesPerMethod)
            {
                context.ReportDiagnostic(Diagnostic.Create(ShortFunctionsLimit, Location.None, value, file));
            }
        }

        RequiredRules.ReportUnlessErrors(context, SmallestScope, "IDE0059", "IDE0044", "CA1051", "S1450");
        RequiredRules.ReportUnlessErrors(context, CheckedValues, "IDE0058", "CA1806", "CA1062");

        if (context.Compilation.Options is CSharpCompilationOptions { AllowUnsafe: true })
        {
            context.ReportDiagnostic(Diagnostic.Create(NoPointers, Location.None));
        }

        AnalyzeBuild(context);
    }

    private static void AnalyzeBuild(in CompilationAnalysisContext context)
    {
        CompilationOptions options = context.Compilation.Options;
        if (options.GeneralDiagnosticOption != ReportDiagnostic.Error)
        {
            context.ReportDiagnostic(Diagnostic.Create(NoWarnings, Location.None, "TreatWarningsAsErrors set to true"));
        }

        if (options.NullableContextOptions != NullableContextOptions.Enable)
        {
            context.ReportDiagnostic(Diagnostic.Create(NoWarnings, Location.None, "Nullable set to enable"));
        }

        foreach (KeyValuePair<string, ReportDiagnostic> rule in options.SpecificDiagnosticOptions)
        {
            if (rule.Value == ReportDiagnostic.Warn)
            {
                context.ReportDiagnostic(Diagnostic.Create(NoWarnings, Location.None, rule.Key + " as an error, not a warning"));
            }
        }

        foreach ((string name, string expected) in new[] { ("AnalysisMode", "All"), ("EnforceCodeStyleInBuild", "true") })
        {
            if (!string.Equals(RequiredRules.BuildProperty(context, name), expected, StringComparison.OrdinalIgnoreCase))
            {
                context.ReportDiagnostic(Diagnostic.Create(NoWarnings, Location.None, name + " set to " + expected));
            }
        }
    }

    private static DiagnosticDescriptor Required(string id, string name)
        => Descriptor(id, name, "RequiredRuleMessageFormat");

    private static DiagnosticDescriptor Descriptor(string id, string name, string messageFormat)
        => new(
            id,
            title: Localizable(name + "Title"),
            messageFormat: Localizable(messageFormat),
            category: "Reliability",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true,
            description: Localizable(name + "Description"),
            helpLinkUri: HelpLink,
            customTags: CustomTags);

    private static LocalizableResourceString Localizable(string name)
        => new(name, Resources, typeof(RequiredSettingsAnalyzer));
}
