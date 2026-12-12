// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Shouldly;
using Xunit;

namespace SharpKind.Analyzers.Tests;

public class RequiredSettingsAnalyzerTests
{
    private const string Source = "internal static class Sample { }";

    private static readonly string[] Rules = ["S907", "MA0051", "IDE0059", "IDE0044", "CA1051", "S1450", "IDE0058", "CA1806", "CA1062"];

    [Fact]
    public async Task RequiredSettingsAreNotReported()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(FileOptions(), GlobalOptions(), CompilationOptions());

        diagnostics.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("MA0051", "SK0004")]
    [InlineData("IDE0059", "SK0006")]
    [InlineData("S1450", "SK0006")]
    [InlineData("IDE0058", "SK0007")]
    [InlineData("CA1062", "SK0007")]
    public async Task ARuleThatIsNotAnErrorIsReported(string rule, string expected)
    {
        Dictionary<string, string> fileOptions = FileOptions();
        fileOptions[$"dotnet_diagnostic.{rule}.severity"] = "none";

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(fileOptions, GlobalOptions(), CompilationOptions());

        Diagnostic diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe(expected);
        diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).ShouldStartWith(rule);
    }

    [Fact]
    public async Task ARuleTurnedOffInTheProjectIsReported()
    {
        CSharpCompilationOptions options = CompilationOptions().WithSpecificDiagnosticOptions([new("CA1806", ReportDiagnostic.Suppress)]);

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(FileOptions(), GlobalOptions(), options);

        diagnostics.ShouldHaveSingleItem().Id.ShouldBe("SK0007");
    }

    [Fact]
    public async Task ALongerFunctionLimitIsReported()
    {
        Dictionary<string, string> fileOptions = FileOptions();
        fileOptions["MA0051.maximum_lines_per_method"] = "80";

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(fileOptions, GlobalOptions(), CompilationOptions());

        diagnostics.ShouldHaveSingleItem().Id.ShouldBe("SK0004");
    }

    [Fact]
    public async Task UnsafeCodeIsReported()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            FileOptions(),
            GlobalOptions(),
            CompilationOptions().WithAllowUnsafe(enabled: true));

        diagnostics.ShouldHaveSingleItem().Id.ShouldBe("SK0009");
    }

    [Fact]
    public async Task WarningsThatAreNotErrorsAreReported()
    {
        CSharpCompilationOptions options = CompilationOptions()
            .WithGeneralDiagnosticOption(ReportDiagnostic.Default)
            .WithNullableContextOptions(NullableContextOptions.Disable)
            .WithSpecificDiagnosticOptions([new("CS0168", ReportDiagnostic.Warn)]);
        Dictionary<string, string> globalOptions = GlobalOptions();
        globalOptions["build_property.AnalysisMode"] = "Recommended";
        _ = globalOptions.Remove("build_property.EnforceCodeStyleInBuild");

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(FileOptions(), globalOptions, options);

        diagnostics.Length.ShouldBe(5);
        diagnostics.ShouldAllBe(d => d.Id == "SK0010");
    }

    [Fact]
    public async Task GeneratedFilesAreNotChecked()
    {
        Dictionary<string, string> fileOptions = FileOptions();
        fileOptions["dotnet_diagnostic.CA1062.severity"] = "none";
        fileOptions["generated_code"] = "true";

        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(fileOptions, GlobalOptions(), CompilationOptions());

        diagnostics.ShouldBeEmpty();
    }

    private static Dictionary<string, string> FileOptions()
        => Rules.ToDictionary(rule => $"dotnet_diagnostic.{rule}.severity", _ => "error", StringComparer.Ordinal);

    private static Dictionary<string, string> GlobalOptions()
        => new(StringComparer.Ordinal)
        {
            ["build_property.AnalysisMode"] = "All",
            ["build_property.EnforceCodeStyleInBuild"] = "true",
        };

    private static CSharpCompilationOptions CompilationOptions()
        => new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
            .WithGeneralDiagnosticOption(ReportDiagnostic.Error)
            .WithNullableContextOptions(NullableContextOptions.Enable);

    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(
        Dictionary<string, string> fileOptions, Dictionary<string, string> globalOptions, CSharpCompilationOptions options)
        => await SampleCompilation.AnalyzeAsync(Source, new RequiredSettingsAnalyzer(), fileOptions, globalOptions, options)
            .ConfigureAwait(false);
}
