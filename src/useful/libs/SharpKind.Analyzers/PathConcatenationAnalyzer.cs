// 'SharpKind Libraries' - Andy Hawkins 2023-2026.

using System.Collections.Immutable;
using System.Resources;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace SharpKind.Analyzers;

/// <summary>
/// SK0011: file paths are built with <c language="csharp">Path.Combine</c>, never by joining strings.
/// </summary>
/// <remarks>
/// Reports string concatenation and interpolation in two cases:
/// the result is passed to a path parameter of a <c language="csharp">System.IO</c> API and a constant part
/// contains a slash or a backslash, or one of the parts is a directory separator from <c language="csharp">System.IO.Path</c>.
/// </remarks>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PathConcatenationAnalyzer : DiagnosticAnalyzer
{
    private const string Id = "SK0011";

    private static readonly ResourceManager Resources = new("SharpKind.Analyzers.Resources", typeof(PathConcatenationAnalyzer).Assembly);

    private static readonly DiagnosticDescriptor Rule = new(
        Id,
        title: Localizable("Sk0011Title"),
        messageFormat: Localizable("Sk0011MessageFormat"),
        category: "Portability",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: Localizable("Sk0011Description"),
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
        context.RegisterOperationAction(AnalyzeArgument, OperationKind.Argument);
        context.RegisterOperationAction(AnalyzeSeparatorReference, OperationKind.FieldReference);
    }

    private static void AnalyzeArgument(OperationAnalysisContext context)
    {
        IArgumentOperation argument = (IArgumentOperation)context.Operation;
        IParameterSymbol? parameter = argument.Parameter;
        if (parameter is null
            || parameter.Type.SpecialType != SpecialType.System_String
            || !IsPathParameterName(parameter.Name)
            || !IsInSystemIO(parameter.ContainingType))
        {
            return;
        }

        IOperation value = Unwrap(argument.Value);
        if (IsJoinedString(value))
        {
            context.ReportDiagnostic(Diagnostic.Create(Rule, value.Syntax.GetLocation()));
        }
    }

    private static void AnalyzeSeparatorReference(OperationAnalysisContext context)
    {
        IFieldReferenceOperation reference = (IFieldReferenceOperation)context.Operation;
        IFieldSymbol field = reference.Field;
        if (!(IsName(field.Name, "DirectorySeparatorChar") || IsName(field.Name, "AltDirectorySeparatorChar"))
            || !IsName(field.ContainingType.Name, "Path")
            || !IsInSystemIO(field.ContainingType))
        {
            return;
        }

        // Walk up through conversions and calls such as ToString() to the expression the separator is part of.
        IOperation? parent = reference.Parent;
        while (parent is IConversionOperation or IInvocationOperation or IArgumentOperation)
        {
            parent = parent.Parent;
        }

        if (parent is IInterpolationOperation
            || (parent is IBinaryOperation binary && IsStringConcatenation(binary)))
        {
            context.ReportDiagnostic(Diagnostic.Create(Rule, parent.Syntax.GetLocation()));
        }
    }

    // A joined string counts as a hand-built path only when one of its constant parts holds a
    // directory separator. Adding an extension or a suffix to a file name is allowed.
    private static bool IsJoinedString(IOperation operation)
        => operation switch
        {
            IBinaryOperation binary => IsStringConcatenation(binary) && ContainsSeparator(binary),
            IInterpolatedStringOperation interpolated => HasInterpolation(interpolated) && ContainsSeparator(interpolated),
            _ => false,
        };

    private static bool ContainsSeparator(IOperation operation)
        => operation.ConstantValue.HasValue
            ? operation.ConstantValue.Value switch
            {
                string text => text.IndexOf('/') >= 0 || text.IndexOf('\\') >= 0,
                char character => character is '/' or '\\',
                _ => false,
            }
            : operation.ChildOperations.Any(ContainsSeparator);

    private static bool IsStringConcatenation(IBinaryOperation binary)
        => binary.OperatorKind == BinaryOperatorKind.Add
            && binary.Type?.SpecialType == SpecialType.System_String
            && !binary.ConstantValue.HasValue;

    private static bool HasInterpolation(IInterpolatedStringOperation interpolated)
        => interpolated.Parts.Any(part => part is IInterpolationOperation);

    private static bool IsName(string actual, string expected)
        => string.Equals(actual, expected, StringComparison.Ordinal);

    private static IOperation Unwrap(IOperation operation)
    {
        IOperation current = operation;
        while (true)
        {
            switch (current)
            {
                case IConversionOperation conversion:
                    current = conversion.Operand;
                    break;
                case IParenthesizedOperation parenthesized:
                    current = parenthesized.Operand;
                    break;
                default:
                    return current;
            }
        }
    }

    private static LocalizableResourceString Localizable(string name)
        => new(name, Resources, typeof(PathConcatenationAnalyzer));

    private static bool IsPathParameterName(string name)
        => name.IndexOf("path", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("fileName", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("directory", StringComparison.OrdinalIgnoreCase) >= 0;

    private static bool IsInSystemIO(INamedTypeSymbol? type)
    {
        for (INamespaceSymbol? ns = type?.ContainingNamespace; ns is { IsGlobalNamespace: false }; ns = ns.ContainingNamespace)
        {
            if (IsName(ns.Name, "IO")
                && ns.ContainingNamespace is { ContainingNamespace.IsGlobalNamespace: true } parent
                && IsName(parent.Name, "System"))
            {
                return true;
            }
        }

        return false;
    }
}
