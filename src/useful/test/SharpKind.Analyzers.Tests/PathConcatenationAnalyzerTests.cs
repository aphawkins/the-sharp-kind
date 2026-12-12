// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Shouldly;
using Xunit;

namespace SharpKind.Analyzers.Tests;

public class PathConcatenationAnalyzerTests
{
    [Theory]
    [InlineData("""File.ReadAllText(dir + "/" + name)""")]
    [InlineData("""File.ReadAllText(dir + "\\" + name)""")]
    [InlineData("File.ReadAllText(dir + '/' + name)")]
    [InlineData("""File.ReadAllText($"{dir}/{name}")""")]
    [InlineData("""File.ReadAllText("imports/" + name)""")]
    [InlineData("""Directory.CreateDirectory((dir + "/out"))""")]
    [InlineData("""new FileInfo($"{dir}\\{name}")""")]
    [InlineData("""Path.GetFullPath(dir + "/" + name)""")]
    [InlineData("_ = dir + Path.DirectorySeparatorChar + name")]
    [InlineData("_ = dir + Path.AltDirectorySeparatorChar.ToString() + name")]
    [InlineData("""_ = $"{dir}{Path.DirectorySeparatorChar}{name}" """)]
    public async Task JoinedPathIsReported(string statement)
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(statement);

        Diagnostic diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe(PathConcatenationAnalyzer.DiagnosticId);
        diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
    }

    [Theory]
    [InlineData("File.ReadAllText(Path.Combine(dir, name))")]
    [InlineData("""File.ReadAllText(Path.Combine(dir, name + ".txt"))""")]
    [InlineData("""File.ReadAllText(Path.Combine(dir, $"{name}.txt"))""")]
    [InlineData("""File.ReadAllText("imports/orders.csv")""")]
    [InlineData("""File.WriteAllText(Path.Combine(dir, name), dir + "/" + name)""")]
    [InlineData("""_ = "https://example.test/" + name""")]
    [InlineData("""_ = $"/api/v1/items/{name}" """)]
    [InlineData("_ = Path.DirectorySeparatorChar")]
    [InlineData("_ = dir.TrimEnd(Path.DirectorySeparatorChar)")]
    public async Task OtherStringsAreNotReported(string statement)
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(statement);

        diagnostics.ShouldBeEmpty();
    }

    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string statement)
    {
        string source =
            $$"""using System.IO; internal static class Sample { internal static void Run(string dir, string name) { {{statement}}; } }""";

        return await SampleCompilation.AnalyzeAsync(source, new PathConcatenationAnalyzer()).ConfigureAwait(false);
    }
}
