// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Shouldly;
using Xunit;

namespace SharpKind.Analyzers.Tests;

public class ConditionalCompilationAnalyzerTests
{
    [Fact]
    public async Task IfAndElifAreReported()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            """
            internal static class Sample
            {
            #if DEBUG
                internal const int Value = 1;
            #elif TRACE
                internal const int Value = 2;
            #else
                internal const int Value = 3;
            #endif
            }
            """);

        diagnostics.Select(d => d.Location.GetLineSpan().StartLinePosition.Line).ShouldBe([2, 4]);
        diagnostics.ShouldAllBe(d => d.Id == ConditionalCompilationAnalyzer.DiagnosticId && d.Severity == DiagnosticSeverity.Error);
    }

    [Fact]
    public async Task OtherDirectivesAreNotReported()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            """
            #nullable enable
            internal static class Sample
            {
            #region Values
            #pragma warning disable CS0414
                private static int value = 1;
            #pragma warning restore CS0414
            #endregion
            }
            """);

        diagnostics.ShouldBeEmpty();
    }

    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string source)
        => await SampleCompilation.AnalyzeAsync(source, new ConditionalCompilationAnalyzer()).ConfigureAwait(false);
}
