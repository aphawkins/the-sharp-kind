// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace SharpKind.Analyzers;

/// <summary>
/// Checks that a rule another analyser enforces for us is an error in every source file, so a Power of 10 rule can't
/// be turned off by the configuration.
/// </summary>
internal static class RequiredRules
{
    /// <summary>Reports each rule that isn't an error in every source file.</summary>
    /// <param name="context">The compilation end context.</param>
    /// <param name="descriptor">The descriptor, with the rule ID and the file as its arguments.</param>
    /// <param name="ruleIds">The rules that must be errors.</param>
    public static void ReportUnlessErrors(in CompilationAnalysisContext context, DiagnosticDescriptor descriptor, params string[] ruleIds)
    {
        foreach (string ruleId in ruleIds)
        {
            string? where = FirstPlaceNotError(context, ruleId);
            if (where is not null)
            {
                context.ReportDiagnostic(Diagnostic.Create(descriptor, Location.None, ruleId, where));
            }
        }
    }

    /// <summary>Gets an option for each source file that sets it.</summary>
    /// <param name="context">The compilation end context.</param>
    /// <param name="key">The option's key.</param>
    /// <returns>The file and the option's value, for each source file that sets it.</returns>
    public static IEnumerable<(string File, string Value)> Options(CompilationAnalysisContext context, string key)
    {
        foreach (SyntaxTree tree in SourceTrees(context))
        {
            if (context.Options.AnalyzerConfigOptionsProvider.GetOptions(tree).TryGetValue(key, out string? value))
            {
                yield return (tree.FilePath, value);
            }
        }
    }

    /// <summary>Gets an MSBuild property that the build makes visible to the compiler.</summary>
    /// <param name="context">The compilation end context.</param>
    /// <param name="name">The property's name.</param>
    /// <returns>The value, or null if it isn't set.</returns>
    public static string? BuildProperty(in CompilationAnalysisContext context, string name)
        => context.Options.AnalyzerConfigOptionsProvider.GlobalOptions.TryGetValue("build_property." + name, out string? value)
            && value.Length > 0
                ? value
                : null;

    // The project file wins over the .editorconfig files, so a NoWarn or WarningsNotAsErrors entry counts too.
    private static string? FirstPlaceNotError(in CompilationAnalysisContext context, string ruleId)
    {
        if (context.Compilation.Options.SpecificDiagnosticOptions.TryGetValue(ruleId, out ReportDiagnostic project)
            && project != ReportDiagnostic.Error)
        {
            return string.Format(CultureInfo.InvariantCulture, "the project ({0})", project);
        }

        SyntaxTreeOptionsProvider? provider = context.Compilation.Options.SyntaxTreeOptionsProvider;
        foreach (SyntaxTree tree in SourceTrees(context))
        {
            if (provider is null
                || !provider.TryGetDiagnosticValue(tree, ruleId, context.CancellationToken, out ReportDiagnostic severity)
                || severity != ReportDiagnostic.Error)
            {
                return tree.FilePath;
            }
        }

        return null;
    }

    // Files of the repository that aren't generated. Files from packages, such as a test framework's runner, have
    // none of the repository's .editorconfig options. The compiler takes the severities out of the options, so the
    // check looks for the code style options instead.
    private static IEnumerable<SyntaxTree> SourceTrees(CompilationAnalysisContext context)
    {
        foreach (SyntaxTree tree in context.Compilation.SyntaxTrees)
        {
            AnalyzerConfigOptions options = context.Options.AnalyzerConfigOptionsProvider.GetOptions(tree);
            bool generated = (options.TryGetValue("generated_code", out string? flag)
                && string.Equals(flag, "true", StringComparison.OrdinalIgnoreCase))
                || HasGeneratedName(tree.FilePath)
                || HasGeneratedHeader(tree, context.CancellationToken);
            if (!generated && options.Keys.Any(IsEditorConfigOption))
            {
                yield return tree;
            }
        }
    }

    private static bool IsEditorConfigOption(string key)
        => key.StartsWith("csharp_", StringComparison.Ordinal) || key.StartsWith("dotnet_", StringComparison.Ordinal);

    private static bool HasGeneratedName(string path)
        => path.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".generated.cs", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".designer.cs", StringComparison.OrdinalIgnoreCase);

    private static bool HasGeneratedHeader(SyntaxTree tree, CancellationToken cancellationToken)
        => tree.GetRoot(cancellationToken).GetLeadingTrivia()
            .Any(trivia => trivia.ToString().IndexOf("<auto-generated", StringComparison.OrdinalIgnoreCase) >= 0);
}
