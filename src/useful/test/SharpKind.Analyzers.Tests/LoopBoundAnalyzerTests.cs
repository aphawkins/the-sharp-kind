// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Shouldly;
using Xunit;

namespace SharpKind.Analyzers.Tests;

public class LoopBoundAnalyzerTests
{
    [Theory]
    [InlineData("while (n > 0) { n--; }")]
    [InlineData("do { n--; } while (n > 0);")]
    [InlineData("while (true) { if (n > 0) { break; } }")]
    [InlineData("while (true) { if (n > 0) { return; } }")]
    [InlineData("for (;;) { break; }")]
    [InlineData("while (!token.IsCancellationRequested) { break; }")]
    [InlineData("while (token.IsCancellationRequested) { }")]
    [InlineData("for (int i = 0; i != n; i++) { }")]
    [InlineData("for (int i = 0; i < n; i--) { }")]
    [InlineData("for (int i = n; i > 0; i++) { }")]
    [InlineData("for (int i = 0; i < n; i++) { i = 0; }")]
    [InlineData("for (int i = 0; i < n; i++) { Reset(ref i); }")]
    [InlineData("for (int i = 0; i < n; ) { }")]
    [InlineData("for (int i = 0; i < n || n > 1; i++) { }")]
    [InlineData("int j = 0; for (; j < n; j++) { }")]
    public async Task UnboundedLoopIsReported(string statement)
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(statement);

        Diagnostic diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe(LoopBoundAnalyzer.DiagnosticId);
        diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    }

    [Theory]
    [InlineData("foreach (int item in items) { }")]
    [InlineData("for (int i = 0; i < n; i++) { }")]
    [InlineData("for (int i = 0; i <= n; i += 2) { }")]
    [InlineData("for (int i = n; i > 0; i--) { }")]
    [InlineData("for (int i = n; 0 < i; i--) { }")]
    [InlineData("for (int i = 0; i < 10 && n > 0; i++) { n--; }")]
    [InlineData("for (int i = 0, j = 0; i < n; i++, j += 3) { }")]
    [InlineData("while (true) { n++; }")]
    [InlineData("while (true) { System.Func<int> f = () => { return n; }; }")]
    [InlineData("for (;;) { n++; }")]
    [InlineData("while (!token.IsCancellationRequested) { n++; }")]
    public async Task BoundedLoopIsNotReported(string statement)
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(statement);

        diagnostics.ShouldBeEmpty();
    }

    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string statement)
    {
        string source =
            $$"""
                using System.Threading;
                internal static class Sample
                {
                    internal static void Run(int n, int[] items, CancellationToken token) { {{statement}} }
                    private static void Reset(ref int value)
                        => value = 0;
                }
                """;

        return await SampleCompilation.AnalyzeAsync(source, new LoopBoundAnalyzer()).ConfigureAwait(false);
    }
}
