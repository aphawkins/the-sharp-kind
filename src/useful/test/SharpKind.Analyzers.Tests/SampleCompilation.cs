// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Shouldly;
using Xunit;

namespace SharpKind.Analyzers.Tests;

/// <summary>
/// Compiles a sample and runs one analyser on it.
/// </summary>
internal static class SampleCompilation
{
    public static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string source, DiagnosticAnalyzer analyzer)
    {
        CSharpCompilation compilation = Compile(source);

        return await compilation
            .WithAnalyzers([analyzer])
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>Runs the analyser with .editorconfig options for the file, build properties and compiler options.</summary>
    /// <param name="source">The source of the one file.</param>
    /// <param name="analyzer">The analyser.</param>
    /// <param name="fileOptions">The file's .editorconfig options, such as dotnet_diagnostic.CA1062.severity.</param>
    /// <param name="globalOptions">The global options, such as build_property.AnalysisMode.</param>
    /// <param name="compilationOptions">The compiler options.</param>
    /// <returns>The diagnostics.</returns>
    public static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(
        string source,
        DiagnosticAnalyzer analyzer,
        IReadOnlyDictionary<string, string> fileOptions,
        IReadOnlyDictionary<string, string> globalOptions,
        CSharpCompilationOptions compilationOptions)
    {
        CSharpCompilation compilation = Compile(source);
        compilation = compilation.WithOptions(compilationOptions.WithSyntaxTreeOptionsProvider(new TreeOptions(fileOptions)));
        AnalyzerOptions options = new([], new ConfigOptionsProvider(fileOptions, globalOptions));

        return await compilation
            .WithAnalyzers([analyzer], options)
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken)
            .ConfigureAwait(false);
    }

    private static CSharpCompilation Compile(string source)
    {
        string runtimeDirectory = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        MetadataReference[] references =
        [
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
            MetadataReference.CreateFromFile(Path.Combine(runtimeDirectory, "System.Runtime.dll")),
            MetadataReference.CreateFromFile(typeof(File).Assembly.Location),
        ];

        CSharpCompilation compilation = CSharpCompilation.Create(
            "Sample",
            [CSharpSyntaxTree.ParseText(source, cancellationToken: TestContext.Current.CancellationToken)],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        compilation.GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty("the sample must compile");

        return compilation;
    }

    // The severities that dotnet_diagnostic.<id>.severity options give, as the compiler reads them from .editorconfig.
    private sealed class TreeOptions(IReadOnlyDictionary<string, string> fileOptions) : SyntaxTreeOptionsProvider
    {
        public override GeneratedKind IsGenerated(SyntaxTree tree, CancellationToken cancellationToken)
            => GeneratedKind.NotGenerated;

        public override bool TryGetDiagnosticValue(
            SyntaxTree tree,
            string diagnosticId,
            CancellationToken cancellationToken,
            out ReportDiagnostic severity)
        {
            severity = ReportDiagnostic.Default;
            if (!fileOptions.TryGetValue($"dotnet_diagnostic.{diagnosticId}.severity", out string? value))
            {
                return false;
            }

            severity = value switch
            {
                "error" => ReportDiagnostic.Error,
                "warning" => ReportDiagnostic.Warn,
                "suggestion" => ReportDiagnostic.Info,
                "none" => ReportDiagnostic.Suppress,
                _ => ReportDiagnostic.Default,
            };
            return true;
        }

        public override bool TryGetGlobalDiagnosticValue(
            string diagnosticId,
            CancellationToken cancellationToken,
            out ReportDiagnostic severity)
        {
            severity = ReportDiagnostic.Default;
            return false;
        }
    }

    private sealed class ConfigOptions(IReadOnlyDictionary<string, string> values) : AnalyzerConfigOptions
    {
        public override IEnumerable<string> Keys
            => values.Keys;

        public override bool TryGetValue(string key, [NotNullWhen(true)] out string? value)
            => values.TryGetValue(key, out value);
    }

    private sealed class ConfigOptionsProvider(
        IReadOnlyDictionary<string, string> fileOptions,
        IReadOnlyDictionary<string, string> globalOptions)
        : AnalyzerConfigOptionsProvider
    {
        public override AnalyzerConfigOptions GlobalOptions { get; } = new ConfigOptions(globalOptions);

        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree)
            => new ConfigOptions(fileOptions);

        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile)
            => new ConfigOptions(new Dictionary<string, string>(StringComparer.Ordinal));
    }
}
