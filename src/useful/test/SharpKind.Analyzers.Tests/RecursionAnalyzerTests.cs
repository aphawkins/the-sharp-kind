// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Shouldly;
using Xunit;

namespace SharpKind.Analyzers.Tests;

public class RecursionAnalyzerTests
{
    [Theory]
    [InlineData("void M() { M(); }", 1)]
    [InlineData("void A() { B(); } void B() { C(); } void C() { A(); }", 3)]
    [InlineData("void M() { F(); void F() { F(); } }", 1)]
    [InlineData("void M() { System.Action action = M; }", 1)]
    [InlineData("void M() { System.Action action = () => M(); }", 1)]
    [InlineData("Sample() { _ = new Sample(); }", 1)]
    [InlineData("int P => P;", 1)]
    [InlineData("int p; int P { get => p; set => P = value; }", 1)]
    public async Task RecursiveCallIsReported(string members, int expected)
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(members);

        diagnostics.Length.ShouldBe(expected);
        diagnostics.ShouldAllBe(d => d.Id == RecursionAnalyzer.DiagnosticId && d.Severity == DiagnosticSeverity.Error);
    }

    [Theory]
    [InlineData("void A() { B(); } void B() { }")]
    [InlineData("void M() { F(); void F() { } }")]
    [InlineData("int M(string text) => text.GetHashCode();")]
    [InlineData("int p; int P { get => p; set { p = value; Changed(); } } void Changed() { _ = P; }")]
    [InlineData("Sample() : this(1) { } Sample(int value) { }")]
    public async Task OtherCallsAreNotReported(string members)
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(members);

        diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task RecursionThroughAnInterfaceIsNotFound()
    {
        ImmutableArray<Diagnostic> diagnostics = await SampleCompilation.AnalyzeAsync(
            "internal interface IRun { void Run(); } internal sealed class Sample : IRun { public void Run() { ((IRun)this).Run(); } }",
            new RecursionAnalyzer());

        diagnostics.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("error", 0)]
    [InlineData("none", 1)]
    public async Task GotoRuleMustBeAnError(string severity, int expected)
    {
        ImmutableArray<Diagnostic> diagnostics = await SampleCompilation.AnalyzeAsync(
            "internal static class Sample { }",
            new RecursionAnalyzer(),
            new Dictionary<string, string>(StringComparer.Ordinal) { ["dotnet_diagnostic.S907.severity"] = severity },
            new Dictionary<string, string>(StringComparer.Ordinal),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        diagnostics.Length.ShouldBe(expected);
        diagnostics.ShouldAllBe(d => d.Id == RecursionAnalyzer.DiagnosticId);
    }

    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string members)
    {
        string source =
            $$"""internal sealed class Sample { {{members}} }""";

        return await SampleCompilation.AnalyzeAsync(source, new RecursionAnalyzer()).ConfigureAwait(false);
    }
}
