// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Shouldly;
using Xunit;

namespace SharpKind.Analyzers.Tests;

public class AssertionDensityAnalyzerTests
{
    [Fact]
    public async Task TwoAssertionsPerMethodOnAverageAreNotReported()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            """
            using System;

            internal static class Sample
            {
                internal static int Checked(string text, int count)
                {
                    ArgumentNullException.ThrowIfNull(text);
                    ArgumentOutOfRangeException.ThrowIfNegative(count);
                    if (count > text.Length)
                    {
                        throw new ArgumentException("Too many.", nameof(count));
                    }

                    return count;
                }

                internal static int Unchecked(int count)
                {
                    if (count == 0) throw new InvalidOperationException();
                    return count;
                }
            }
            """);

        diagnostics.ShouldBeEmpty();
    }

    [Fact]
    public async Task FewerThanTwoAssertionsPerMethodAreReportedOnceWithTheCounts()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            """
            using System;

            internal static class Sample
            {
                internal static int First(string text)
                {
                    ArgumentNullException.ThrowIfNull(text);
                    return text.Length;
                }

                internal static int Second(int count)
                    => count;
            }
            """);

        Diagnostic diagnostic = diagnostics.ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe(AssertionDensityAnalyzer.DiagnosticId);
        diagnostic.Severity.ShouldBe(DiagnosticSeverity.Error);
        diagnostic.GetMessage(CultureInfo.InvariantCulture).ShouldStartWith("The project has 1 assertions in 2 methods, 0.50 a method");
    }

    [Fact]
    public async Task ChecksThatDoNotOnlyThrowAreNotAssertions()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            """
            using System;
            using System.Diagnostics;

            internal static class Sample
            {
                internal static int Value(int count)
                {
                    Debug.Assert(count > 0);
                    if (count > 1)
                    {
                        count--;
                        throw new InvalidOperationException();
                    }

                    if (count == 0) throw new InvalidOperationException(); else count++;
                    return count;
                }
            }
            """);

        diagnostics.ShouldHaveSingleItem().GetMessage(CultureInfo.InvariantCulture)
            .ShouldStartWith("The project has 0 assertions in 1 methods");
    }

    [Fact]
    public async Task AssertionsInLambdasAndLocalFunctionsCountForTheirMethod()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            """
            using System;

            internal static class Sample
            {
                internal static Func<string, int> Length()
                {
                    return text =>
                    {
                        ArgumentNullException.ThrowIfNull(text);
                        return Check(text.Length);
                    };

                    static int Check(int length)
                        => length < 0 ? throw new InvalidOperationException() : ThrowIfNegative(length);
                }

                private static int ThrowIfNegative(int length)
                {
                    ArgumentOutOfRangeException.ThrowIfNegative(length);
                    ArgumentOutOfRangeException.ThrowIfGreaterThan(length, 100);
                    return length;
                }
            }
            """);

        diagnostics.ShouldHaveSingleItem().GetMessage(CultureInfo.InvariantCulture)
            .ShouldStartWith("The project has 3 assertions in 2 methods");
    }

    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string source)
        => await SampleCompilation.AnalyzeAsync(source, new AssertionDensityAnalyzer()).ConfigureAwait(false);
}
